// Supabase Edge Function: delete-account
//
// Permanently deletes the CALLER's GAAPP account. Identity comes ONLY from the verified bearer JWT
// (the gateway verifies it because verify_jwt = true, and it is re-validated here with the Auth
// server). The request body is ignored, so a caller can never target another user.
//
// Order (retry-safe; every step tolerates "already done", success only when all steps completed):
//   1. verify JWT -> auth user id
//   2. preflight: read the REAL foreign keys on public."Users" / auth.users and refuse to run if any
//      ON DELETE rule would delete or modify rows that must be kept (adventures, Completed, ...)
//   3. find the caller's Users rows (Users.SupabaseUserAuth = auth user id)
//   4. remove the caller's Storage objects (owned objects in every bucket, objects under a
//      "<auth user id>/" folder, and the profile picture), then confirm none are left
//   5. delete UserProfiles + Users rows, record the GAAPP IDs in DeletedUserIDs
//   6. delete the Auth user through the admin API
// public."Completed" is never touched. Tokens and emails are never logged.

import { createClient, SupabaseClient } from "jsr:@supabase/supabase-js@2";

const IMAGES_BUCKET = "images";
const IMAGE_FILE_EXTENSION = ".png";
const PUBLIC_SCHEMA = "public";
const USERS_TABLE = "Users";
const USER_PROFILES_TABLE = "UserProfiles";
const DELETED_USER_IDS_TABLE = "DeletedUserIDs";
const ID_COLUMN = "ID";
const AUTH_LINK_COLUMN = "SupabaseUserAuth";
const PROFILE_IMAGE_COLUMN = "ProfileImageID";
const OWNED_OBJECTS_RPC = "account_owned_storage_objects";
const FOREIGN_KEYS_RPC = "account_deletion_foreign_keys";
const PROFILE_IMAGE_ID_SEPARATOR = "-";
const BEARER_PREFIX = /^Bearer\s+/i;
const STORAGE_REMOVE_BATCH_SIZE = 100;
const STORAGE_LIST_LIMIT = 1000;

// ON DELETE rules that change the referencing rows (CASCADE, SET NULL, SET DEFAULT).
const ROW_CHANGING_DELETE_RULES = new Set(["c", "n", "d"]);
// Supabase-internal schemas whose cascades (sessions, identities, ...) are expected.
const INTERNAL_SCHEMAS = new Set(["auth", "storage"]);
// Referencing tables whose rows this function deletes itself, so their rule does not matter.
const TABLES_DELETED_BY_FUNCTION = new Set([`${PUBLIC_SCHEMA}.${USERS_TABLE}`, `${PUBLIC_SCHEMA}.${USER_PROFILES_TABLE}`]);

const HTTP_OK = 200;
const HTTP_UNAUTHORIZED = 401;
const HTTP_METHOD_NOT_ALLOWED = 405;
const HTTP_SERVER_ERROR = 500;
const HTTP_NOT_FOUND = 404;

const NOT_DELETED_MESSAGE = "Your account was not deleted. Please try again in a moment.";
const PARTLY_DELETED_MESSAGE = "Your account was only partly deleted. Please try again in a moment.";
const UNAVAILABLE_MESSAGE = "Account deletion is not available right now. Please contact support.";
const AUTH_NOT_DELETED_MESSAGE =
  "Your profile was removed, but your sign-in could not be deleted yet. Please try again in a moment.";

const corsHeaders = {
  "Access-Control-Allow-Origin": "*",
  "Access-Control-Allow-Headers": "authorization, x-client-info, apikey, content-type",
  "Access-Control-Allow-Methods": "POST, OPTIONS",
};

type FailureStep = "auth" | "config" | "preflight" | "lookup" | "storage" | "database" | "auth_delete";

interface StorageObjectRef {
  bucket_id: string;
  name: string;
}

interface ForeignKeyInfo {
  referencing_schema: string;
  referencing_table: string;
  referencing_column: string;
  referenced_schema: string;
  referenced_table: string;
  referenced_column: string;
  delete_rule: string;
}

/** Builds a JSON response with CORS headers. */
function jsonResponse(status: number, body: Record<string, unknown>): Response {
  return new Response(JSON.stringify(body), {
    status,
    headers: { ...corsHeaders, "Content-Type": "application/json" },
  });
}

/** Failure response: "message" is safe to show to the user; "step" tells which stage failed. */
function failure(status: number, step: FailureStep, message: string): Response {
  return jsonResponse(status, { success: false, step, message });
}

/** Mirrors UserManager.NormalizeImageID: trims and strips a trailing ".png". */
function normalizeImageId(rawImageId: unknown): string | null {
  if (typeof rawImageId !== "string") return null;
  let imageId = rawImageId.trim();
  if (imageId.toLowerCase().endsWith(IMAGE_FILE_EXTENSION)) {
    imageId = imageId.slice(0, -IMAGE_FILE_EXTENSION.length).trim();
  }
  return imageId.length > 0 ? imageId : null;
}

/** Returns the foreign keys whose ON DELETE rule would delete/modify rows that must be kept. */
function findUnsafeForeignKeys(foreignKeys: ForeignKeyInfo[]): ForeignKeyInfo[] {
  return foreignKeys.filter((foreignKey) => {
    if (INTERNAL_SCHEMAS.has(foreignKey.referencing_schema)) return false;
    const referencingTable = `${foreignKey.referencing_schema}.${foreignKey.referencing_table}`;
    if (TABLES_DELETED_BY_FUNCTION.has(referencingTable)) return false;
    return ROW_CHANGING_DELETE_RULES.has(foreignKey.delete_rule);
  });
}

/** Adds an object to the bucket -> names map used for removal. */
function addObject(objectsByBucket: Map<string, Set<string>>, bucketId: string, name: string): void {
  if (!objectsByBucket.has(bucketId)) objectsByBucket.set(bucketId, new Set());
  objectsByBucket.get(bucketId)!.add(name);
}

/** Lists Storage objects owned by the Auth user (owner / owner_id), in every bucket. */
async function listOwnedObjects(admin: SupabaseClient, authUserId: string): Promise<StorageObjectRef[] | null> {
  const { data, error } = await admin.rpc(OWNED_OBJECTS_RPC, { p_uid: authUserId });
  if (error) {
    console.error("delete-account: owned storage lookup failed", error.code);
    return null;
  }
  return (data ?? []) as StorageObjectRef[];
}

/** Adds files stored under a "<auth user id>/" folder in any bucket (common per-user path layout). */
async function collectUserFolderObjects(
  admin: SupabaseClient,
  authUserId: string,
  objectsByBucket: Map<string, Set<string>>,
): Promise<boolean> {
  const { data: buckets, error: bucketsError } = await admin.storage.listBuckets();
  if (bucketsError) {
    console.error("delete-account: bucket listing failed", bucketsError.message);
    return false;
  }
  for (const bucket of buckets ?? []) {
    const { data: files, error: listError } = await admin.storage
      .from(bucket.id)
      .list(authUserId, { limit: STORAGE_LIST_LIMIT });
    if (listError) {
      console.error("delete-account: folder listing failed", bucket.id, listError.message);
      return false;
    }
    for (const file of files ?? []) {
      if (file.id) addObject(objectsByBucket, bucket.id, `${authUserId}/${file.name}`);
    }
  }
  return true;
}

/** Removes the given objects through the Storage API (deletes the files, not just the rows). */
async function removeObjects(admin: SupabaseClient, objectsByBucket: Map<string, Set<string>>): Promise<boolean> {
  for (const [bucketId, names] of objectsByBucket) {
    const allNames = [...names];
    for (let start = 0; start < allNames.length; start += STORAGE_REMOVE_BATCH_SIZE) {
      const batch = allNames.slice(start, start + STORAGE_REMOVE_BATCH_SIZE);
      const { error } = await admin.storage.from(bucketId).remove(batch);
      if (error) {
        console.error("delete-account: storage removal failed", bucketId, error.message);
        return false;
      }
    }
  }
  return true;
}

Deno.serve(async (req: Request): Promise<Response> => {
  if (req.method === "OPTIONS") return new Response("ok", { headers: corsHeaders });
  if (req.method !== "POST") return failure(HTTP_METHOD_NOT_ALLOWED, "auth", "Method not allowed.");

  const accessToken = (req.headers.get("Authorization") ?? "").replace(BEARER_PREFIX, "").trim();
  if (!accessToken) return failure(HTTP_UNAUTHORIZED, "auth", "Please sign in again.");

  const supabaseUrl = Deno.env.get("SUPABASE_URL");
  const serviceRoleKey = Deno.env.get("SUPABASE_SERVICE_ROLE_KEY");
  if (!supabaseUrl || !serviceRoleKey) {
    console.error("delete-account: missing SUPABASE_URL / SUPABASE_SERVICE_ROLE_KEY");
    return failure(HTTP_SERVER_ERROR, "config", UNAVAILABLE_MESSAGE);
  }

  const admin = createClient(supabaseUrl, serviceRoleKey, {
    auth: { persistSession: false, autoRefreshToken: false },
  });

  // 1. The verified JWT is the ONLY source of identity.
  const { data: userData, error: userError } = await admin.auth.getUser(accessToken);
  if (userError || !userData?.user) {
    return failure(HTTP_UNAUTHORIZED, "auth", "Your session has expired. Please sign in again.");
  }
  const authUserId = userData.user.id;

  // 2. Preflight on the real schema: never let a cascade silently delete/modify kept rows.
  const { data: foreignKeyRows, error: foreignKeyError } = await admin.rpc(FOREIGN_KEYS_RPC);
  if (foreignKeyError) {
    console.error("delete-account: foreign key preflight failed", foreignKeyError.code);
    return failure(HTTP_SERVER_ERROR, "preflight", UNAVAILABLE_MESSAGE);
  }
  const unsafeForeignKeys = findUnsafeForeignKeys((foreignKeyRows ?? []) as ForeignKeyInfo[]);
  if (unsafeForeignKeys.length > 0) {
    for (const foreignKey of unsafeForeignKeys) {
      console.error(
        "delete-account: blocked by foreign key",
        `${foreignKey.referencing_schema}.${foreignKey.referencing_table}.${foreignKey.referencing_column}`,
        "->",
        `${foreignKey.referenced_schema}.${foreignKey.referenced_table}.${foreignKey.referenced_column}`,
        "on delete",
        foreignKey.delete_rule,
      );
    }
    return failure(HTTP_SERVER_ERROR, "preflight", UNAVAILABLE_MESSAGE);
  }

  // 3. The caller's GAAPP user rows (none when retrying after the rows were already deleted).
  const { data: userRows, error: lookupError } = await admin
    .from(USERS_TABLE)
    .select(ID_COLUMN)
    .eq(AUTH_LINK_COLUMN, authUserId);
  if (lookupError) {
    console.error("delete-account: user lookup failed", lookupError.code);
    return failure(HTTP_SERVER_ERROR, "lookup", NOT_DELETED_MESSAGE);
  }
  const gaappUserIds: number[] = (userRows ?? []).map((row) => Number(row[ID_COLUMN]));

  // 4. Storage: collect everything that belongs to the caller, remove it, then confirm.
  const objectsByBucket = new Map<string, Set<string>>();
  const ownedObjects = await listOwnedObjects(admin, authUserId);
  if (!ownedObjects) return failure(HTTP_SERVER_ERROR, "storage", NOT_DELETED_MESSAGE);
  for (const storageObject of ownedObjects) addObject(objectsByBucket, storageObject.bucket_id, storageObject.name);

  if (!(await collectUserFolderObjects(admin, authUserId, objectsByBucket))) {
    return failure(HTTP_SERVER_ERROR, "storage", NOT_DELETED_MESSAGE);
  }

  if (gaappUserIds.length > 0) {
    const { data: profiles, error: profileError } = await admin
      .from(USER_PROFILES_TABLE)
      .select(`${ID_COLUMN},${PROFILE_IMAGE_COLUMN}`)
      .in(ID_COLUMN, gaappUserIds);
    if (profileError) {
      console.error("delete-account: profile lookup failed", profileError.code);
      return failure(HTTP_SERVER_ERROR, "lookup", NOT_DELETED_MESSAGE);
    }
    // The profile picture is "<imageID>.png" in the images bucket. It is only removed when it is
    // named for the caller's own GAAPP ID, so a forged ProfileImageID can't delete other files.
    for (const profile of profiles ?? []) {
      const imageId = normalizeImageId(profile[PROFILE_IMAGE_COLUMN]);
      if (!imageId) continue;
      const objectKey = imageId + IMAGE_FILE_EXTENSION;
      if (objectKey.startsWith(String(profile[ID_COLUMN]) + PROFILE_IMAGE_ID_SEPARATOR)) {
        addObject(objectsByBucket, IMAGES_BUCKET, objectKey);
      }
    }
  }

  if (!(await removeObjects(admin, objectsByBucket))) {
    return failure(HTTP_SERVER_ERROR, "storage", NOT_DELETED_MESSAGE);
  }

  const remainingObjects = await listOwnedObjects(admin, authUserId);
  if (!remainingObjects) return failure(HTTP_SERVER_ERROR, "storage", NOT_DELETED_MESSAGE);
  if (remainingObjects.length > 0) {
    console.error("delete-account: owned storage objects remain after removal", remainingObjects.length);
    return failure(HTTP_SERVER_ERROR, "storage", NOT_DELETED_MESSAGE);
  }

  // 5. Database rows. UserProfiles first (explicit, does not rely on a cascade), then Users.
  //    public."Completed" is intentionally untouched (its UserID mapping is not confirmed).
  if (gaappUserIds.length > 0) {
    const { error: profilesDeleteError } = await admin.from(USER_PROFILES_TABLE).delete().in(ID_COLUMN, gaappUserIds);
    if (profilesDeleteError) {
      console.error("delete-account: UserProfiles delete failed", profilesDeleteError.code);
      return failure(HTTP_SERVER_ERROR, "database", PARTLY_DELETED_MESSAGE);
    }

    const { error: usersDeleteError } = await admin.from(USERS_TABLE).delete().in(ID_COLUMN, gaappUserIds);
    if (usersDeleteError) {
      // e.g. 23503 when a NO ACTION/RESTRICT foreign key still references the row.
      console.error("delete-account: Users delete failed", usersDeleteError.code);
      return failure(HTTP_SERVER_ERROR, "database", PARTLY_DELETED_MESSAGE);
    }

    // Non-critical: if this fails the ID is simply not reused.
    const { error: reuseError } = await admin
      .from(DELETED_USER_IDS_TABLE)
      .upsert(gaappUserIds.map((gaappUserId) => ({ [ID_COLUMN]: gaappUserId })), {
        onConflict: ID_COLUMN,
        ignoreDuplicates: true,
      });
    if (reuseError) console.warn("delete-account: could not record reusable IDs", reuseError.code);
  }

  // 6. Auth user (admin API, server-only credentials). 404 = already deleted by an earlier attempt.
  const { error: deleteAuthError } = await admin.auth.admin.deleteUser(authUserId);
  if (deleteAuthError && deleteAuthError.status !== HTTP_NOT_FOUND) {
    console.error("delete-account: auth user deletion failed", deleteAuthError.status, deleteAuthError.code);
    return failure(HTTP_SERVER_ERROR, "auth_delete", AUTH_NOT_DELETED_MESSAGE);
  }

  return jsonResponse(HTTP_OK, { success: true });
});
