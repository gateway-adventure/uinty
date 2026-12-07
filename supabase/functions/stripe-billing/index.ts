// stripe-billing - GAAPP Stripe TEST MODE helper.
//
// POST /functions/v1/stripe-billing
// Headers: "Authorization: Bearer <user access token>", "apikey: <publishable key>"
// Body:    {"action":"status"} | {"action":"checkout"} | {"action":"portal"}
//
// Success responses:
//   status   -> { "ok": true, "status": "<stripe status | free>", "label": "Free|Premium|Payment Past Due|Canceled", "premium": bool }
//   checkout -> { "ok": true, "url": "<Stripe Checkout URL>" }
//   portal   -> { "ok": true, "url": "<Stripe Customer Portal URL>" }
// Error responses:
//   { "ok": false, "error": "<code>", "message": "<human readable>" }
//
// Identity: JWT -> supabase.auth.getUser(jwt) -> auth user id -> "Users"."SupabaseUserAuth" -> "Users"."ID".
// "Users"."ID" is "Subscriptions".user_id in the database and the gaapp_user_id METADATA value in Stripe
// (gaapp_user_id is NOT a database column). Nothing user-identifying is accepted from the client.
//
// This function never writes to the database. Subscription state is written only by stripe-webhook.
//
// Required secret: STRIPE_SECRET_KEY (sk_test_ / rk_test_ only; live keys are rejected).
// SUPABASE_URL and SUPABASE_SERVICE_ROLE_KEY are provided automatically by Supabase.

import Stripe from "npm:stripe@17";
import { createClient } from "npm:@supabase/supabase-js@2";

// ---- Stripe configuration (existing TEST product / price - never create new ones) ----
const PREMIUM_PRODUCT_ID = "prod_VjPRMtCBm903ON";
const PREMIUM_PRICE_ID = "price_1Uhwcb0uRyVQhCcaYZmra7Yx"; // $10 USD / month
const RETURN_URL = "https://gatewayadventure.app/";
const GAAPP_USER_ID_METADATA_KEY = "gaapp_user_id"; // Stripe metadata key read by stripe-webhook
const TEST_KEY_PREFIXES = ["sk_test_", "rk_test_"];

// ---- CORS: GAAPP WebGL site only (native/editor builds send no Origin and are unaffected) ----
const ALLOWED_ORIGINS = ["https://gatewayadventure.app", "https://www.gatewayadventure.app"];
const CORS_ALLOWED_HEADERS = "authorization, apikey, content-type, x-client-info";
const CORS_ALLOWED_METHODS = "POST, OPTIONS";

// ---- Database schema (exact names) ----
const USERS_TABLE = "Users";
const USERS_ID_COLUMN = "ID";
const USERS_AUTH_COLUMN = "SupabaseUserAuth";

const SUBSCRIPTIONS_TABLE = "Subscriptions";
const SUBSCRIPTIONS_USER_COLUMN = "user_id";
const SUBSCRIPTIONS_STATUS_COLUMN = "status";
const SUBSCRIPTIONS_CUSTOMER_COLUMN = "stripe_customer_id";
const SUBSCRIPTIONS_UPDATED_COLUMN = "updated_at";

// ---- Status policy ----
const FREE_STATUS = "free";
// past_due keeps Premium during payment recovery (existing grace policy).
const PREMIUM_STATUSES = ["active", "trialing", "past_due"];
// When a user has several rows, the most "premium" status wins.
const STATUS_PRIORITY = ["active", "trialing", "past_due", "unpaid", "canceled", "incomplete_expired", "incomplete"];
const STATUS_LABELS: Record<string, string> = {
  active: "Premium",
  trialing: "Premium",
  past_due: "Payment Past Due",
  canceled: "Canceled",
  unpaid: "Canceled",
  incomplete_expired: "Canceled",
};
const FREE_LABEL = "Free";

// ---- Actions ----
const ACTION_STATUS = "status";
const ACTION_CHECKOUT = "checkout";
const ACTION_PORTAL = "portal";

const NUMERIC_ID_PATTERN = /^\d+$/;
const BEARER_PREFIX_PATTERN = /^Bearer\s+/i;

// ---- Clients ----
const stripeSecretKey = Deno.env.get("STRIPE_SECRET_KEY") ?? "";
const isTestKey = TEST_KEY_PREFIXES.some((prefix) => stripeSecretKey.startsWith(prefix));
// The Stripe client is created lazily, only after the key passed the test-mode check (see getStripe).
let stripeClient: Stripe | null = null;
const supabaseAdmin = createClient(
  Deno.env.get("SUPABASE_URL")!,
  Deno.env.get("SUPABASE_SERVICE_ROLE_KEY")!,
  { auth: { persistSession: false, autoRefreshToken: false } },
);

type Caller = { email: string | undefined; gaappUserId: string };
type SubscriptionSummary = { status: string; customerId: string | null };

/** Error that maps directly to a predictable JSON error response. */
class BillingError extends Error {
  constructor(readonly httpStatus: number, readonly code: string, message: string) {
    super(message);
  }
}

/**
 * Returns the Stripe client, creating it on first use. Throws stripe_not_configured (never a startup
 * crash) when STRIPE_SECRET_KEY is missing or is not a sk_test_ / rk_test_ key.
 */
function getStripe(): Stripe {
  if (!isTestKey) {
    throw new BillingError(500, "stripe_not_configured", "Payments are not configured (test mode required).");
  }
  if (!stripeClient) {
    stripeClient = new Stripe(stripeSecretKey, { httpClient: Stripe.createFetchHttpClient() });
  }
  return stripeClient;
}

function corsHeaders(req: Request): Record<string, string> {
  const origin = req.headers.get("Origin") ?? "";
  return {
    "Access-Control-Allow-Origin": ALLOWED_ORIGINS.includes(origin) ? origin : ALLOWED_ORIGINS[0],
    "Access-Control-Allow-Headers": CORS_ALLOWED_HEADERS,
    "Access-Control-Allow-Methods": CORS_ALLOWED_METHODS,
    "Vary": "Origin",
  };
}

function json(req: Request, body: Record<string, unknown>, httpStatus = 200): Response {
  return new Response(JSON.stringify(body), {
    status: httpStatus,
    headers: { ...corsHeaders(req), "Content-Type": "application/json" },
  });
}

function errorResponse(req: Request, httpStatus: number, code: string, message: string): Response {
  return json(req, { ok: false, error: code, message }, httpStatus);
}

/** Verifies the caller's JWT with Supabase Auth and resolves their "Users"."ID". */
async function resolveCaller(req: Request): Promise<Caller> {
  const token = (req.headers.get("Authorization") ?? "").replace(BEARER_PREFIX_PATTERN, "").trim();
  if (!token) throw new BillingError(401, "not_authenticated", "Please sign in first.");

  const { data: authData, error: authError } = await supabaseAdmin.auth.getUser(token);
  if (authError || !authData?.user) throw new BillingError(401, "not_authenticated", "Please sign in again.");

  const { data: userRow, error: userError } = await supabaseAdmin
    .from(USERS_TABLE)
    .select(USERS_ID_COLUMN)
    .eq(USERS_AUTH_COLUMN, authData.user.id)
    .maybeSingle();
  if (userError) throw new Error(`Users lookup failed: ${userError.message}`);
  if (!userRow) throw new BillingError(403, "profile_missing", "No GAAPP profile is linked to this account.");

  const gaappUserId = String(userRow[USERS_ID_COLUMN]);
  if (!NUMERIC_ID_PATTERN.test(gaappUserId)) throw new Error("Unexpected Users.ID format.");

  return { email: authData.user.email, gaappUserId };
}

/** Reads ONLY the caller's own Subscriptions rows (user_id = caller's Users.ID). */
async function readSubscription(gaappUserId: string): Promise<SubscriptionSummary> {
  const { data, error } = await supabaseAdmin
    .from(SUBSCRIPTIONS_TABLE)
    .select(`${SUBSCRIPTIONS_STATUS_COLUMN}, ${SUBSCRIPTIONS_CUSTOMER_COLUMN}`)
    .eq(SUBSCRIPTIONS_USER_COLUMN, gaappUserId) // bigint column; numeric string is cast by PostgREST
    .order(SUBSCRIPTIONS_UPDATED_COLUMN, { ascending: false });
  if (error) throw new Error(`Subscriptions read failed: ${error.message}`);

  const rows = (data ?? []) as Record<string, string | null>[];
  if (rows.length === 0) return { status: FREE_STATUS, customerId: null };

  const statuses = rows.map((row) => String(row[SUBSCRIPTIONS_STATUS_COLUMN] ?? ""));
  const status = STATUS_PRIORITY.find((candidate) => statuses.includes(candidate)) ?? statuses[0] ?? FREE_STATUS;
  // Rows are newest first, so this is the caller's most recent Stripe customer.
  const customerId = rows.map((row) => row[SUBSCRIPTIONS_CUSTOMER_COLUMN]).find((id) => !!id) ?? null;

  return { status, customerId };
}

async function handleStatus(req: Request, caller: Caller): Promise<Response> {
  const { status } = await readSubscription(caller.gaappUserId);
  return json(req, {
    ok: true,
    status,
    label: STATUS_LABELS[status] ?? FREE_LABEL,
    premium: PREMIUM_STATUSES.includes(status),
  });
}

async function handleCheckout(req: Request, caller: Caller): Promise<Response> {
  const subscription = await readSubscription(caller.gaappUserId);
  if (PREMIUM_STATUSES.includes(subscription.status)) {
    throw new BillingError(409, "already_premium", "You already have Premium. Use Manage Subscription.");
  }

  const metadata = { [GAAPP_USER_ID_METADATA_KEY]: caller.gaappUserId };

  const session = await getStripe().checkout.sessions.create({
    mode: "subscription",
    line_items: [{ price: PREMIUM_PRICE_ID, quantity: 1 }],
    client_reference_id: caller.gaappUserId,
    metadata,                        // Checkout Session metadata
    subscription_data: { metadata }, // Subscription metadata (read by stripe-webhook)
    // Reuse only the caller's OWN stored customer; otherwise Stripe creates one from the auth email.
    ...(subscription.customerId
      ? { customer: subscription.customerId }
      : caller.email ? { customer_email: caller.email } : {}),
    success_url: RETURN_URL,
    cancel_url: RETURN_URL,
  });

  if (!session.url) throw new Error("Stripe did not return a Checkout URL.");
  return json(req, { ok: true, url: session.url });
}

async function handlePortal(req: Request, caller: Caller): Promise<Response> {
  const { customerId } = await readSubscription(caller.gaappUserId);
  if (!customerId) {
    throw new BillingError(404, "no_customer", "No subscription found yet. Upgrade to Premium first.");
  }

  const portal = await getStripe().billingPortal.sessions.create({ customer: customerId, return_url: RETURN_URL });
  return json(req, { ok: true, url: portal.url });
}

Deno.serve(async (req) => {
  if (req.method === "OPTIONS") return new Response("ok", { headers: corsHeaders(req) });
  if (req.method !== "POST") return errorResponse(req, 405, "method_not_allowed", "Use POST.");

  if (!isTestKey) {
    console.error(`stripe-billing: STRIPE_SECRET_KEY missing or not a TEST key (product ${PREMIUM_PRODUCT_ID}).`);
    return errorResponse(req, 500, "stripe_not_configured", "Payments are not configured (test mode required).");
  }

  try {
    const caller = await resolveCaller(req);
    const body = await req.json().catch(() => ({}));

    switch (body?.action) {
      case ACTION_STATUS: return await handleStatus(req, caller);
      case ACTION_CHECKOUT: return await handleCheckout(req, caller);
      case ACTION_PORTAL: return await handlePortal(req, caller);
      default: return errorResponse(req, 400, "unknown_action", "Unknown action. Use status, checkout or portal.");
    }
  } catch (error) {
    if (error instanceof BillingError) return errorResponse(req, error.httpStatus, error.code, error.message);
    console.error("stripe-billing error:", error instanceof Error ? error.message : error);
    return errorResponse(req, 500, "server_error", "Something went wrong. Please try again.");
  }
});