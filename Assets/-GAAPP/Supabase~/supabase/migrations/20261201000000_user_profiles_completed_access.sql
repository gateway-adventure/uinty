-- Lets a signed-in user read and update THEIR OWN UserProfiles row, so Unity can upload and download
-- the "Completed" list directly from public."UserProfiles".
-- Ownership: UserProfiles."ID" = Users."ID" where Users."SupabaseUserAuth" = auth.uid().
-- Effects: adds/replaces two permissive policies. Existing policies, columns and rows are unchanged.
--
-- CHECK FIRST (read-only) - the "Completed" column must exist in UserProfiles:
--   select column_name, data_type from information_schema.columns
--   where table_schema = 'public' and table_name = 'UserProfiles' order by ordinal_position;
--   select policyname, cmd, roles, qual, with_check from pg_policies
--   where schemaname = 'public' and tablename = 'UserProfiles';

alter table public."UserProfiles" enable row level security;

drop policy if exists "UserProfiles: owner can read" on public."UserProfiles";
create policy "UserProfiles: owner can read"
on public."UserProfiles"
for select
to authenticated
using (
  exists (
    select 1 from public."Users" u
    where u."ID" = "UserProfiles"."ID"
      and u."SupabaseUserAuth" = (select auth.uid())
  )
);

drop policy if exists "UserProfiles: owner can update" on public."UserProfiles";
create policy "UserProfiles: owner can update"
on public."UserProfiles"
for update
to authenticated
using (
  exists (
    select 1 from public."Users" u
    where u."ID" = "UserProfiles"."ID"
      and u."SupabaseUserAuth" = (select auth.uid())
  )
)
with check (
  exists (
    select 1 from public."Users" u
    where u."ID" = "UserProfiles"."ID"
      and u."SupabaseUserAuth" = (select auth.uid())
  )
);

grant select, update ("Completed") on public."UserProfiles" to authenticated;
