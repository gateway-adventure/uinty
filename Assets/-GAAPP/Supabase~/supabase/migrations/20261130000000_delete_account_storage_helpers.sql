-- Helpers used by the "delete-account" Edge Function.
-- Effects: adds two read-only functions. No tables, rows, policies or Storage objects are changed
-- by running this file. Both functions are callable ONLY by service_role (the Edge Function).

-- Drop the earlier draft helper (it detached Storage objects instead of removing them).
drop function if exists public.account_detach_storage_objects(uuid);

-- Lists every Storage object owned by an Auth user, in any bucket (read-only).
create or replace function public.account_owned_storage_objects(p_uid uuid)
returns table (bucket_id text, name text)
language sql
stable
security definer
set search_path = ''
as $$
  select o.bucket_id, o.name
  from storage.objects o
  where o.owner_id = p_uid::text or o.owner = p_uid;
$$;

-- Reports the REAL foreign keys that point at public."Users" or auth.users, with their
-- ON DELETE rule (read-only). The Edge Function refuses to run when a rule would delete or
-- modify rows that must be kept (e.g. public."Completed").
-- delete_rule: a = NO ACTION, r = RESTRICT, c = CASCADE, n = SET NULL, d = SET DEFAULT
create or replace function public.account_deletion_foreign_keys()
returns table (
  referencing_schema text,
  referencing_table text,
  referencing_column text,
  referenced_schema text,
  referenced_table text,
  referenced_column text,
  delete_rule text
)
language sql
stable
security definer
set search_path = ''
as $$
  select src_ns.nspname::text, src.relname::text, src_att.attname::text,
         dst_ns.nspname::text, dst.relname::text, dst_att.attname::text,
         con.confdeltype::text
  from pg_catalog.pg_constraint con
  cross join lateral unnest(con.conkey, con.confkey) as key_pair(src_attnum, dst_attnum)
  join pg_catalog.pg_class src on src.oid = con.conrelid
  join pg_catalog.pg_namespace src_ns on src_ns.oid = src.relnamespace
  join pg_catalog.pg_attribute src_att on src_att.attrelid = con.conrelid and src_att.attnum = key_pair.src_attnum
  join pg_catalog.pg_class dst on dst.oid = con.confrelid
  join pg_catalog.pg_namespace dst_ns on dst_ns.oid = dst.relnamespace
  join pg_catalog.pg_attribute dst_att on dst_att.attrelid = con.confrelid and dst_att.attnum = key_pair.dst_attnum
  where con.contype = 'f'
    and ((dst_ns.nspname = 'public' and dst.relname = 'Users')
      or (dst_ns.nspname = 'auth' and dst.relname = 'users'));
$$;

revoke all on function public.account_owned_storage_objects(uuid) from public, anon, authenticated;
revoke all on function public.account_deletion_foreign_keys() from public, anon, authenticated;
grant execute on function public.account_owned_storage_objects(uuid) to service_role;
grant execute on function public.account_deletion_foreign_keys() to service_role;

-- ---------------------------------------------------------------------------------------------
-- INSPECTION ONLY (run separately in the SQL editor after the functions above exist):
--   select * from public.account_deletion_foreign_keys();
--   select id, public from storage.buckets;
--   select bucket_id, count(*), count(owner_id) as with_owner from storage.objects group by 1;
-- ---------------------------------------------------------------------------------------------
