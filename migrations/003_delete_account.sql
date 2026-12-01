-- Billow migration 003: lets a signed-in user permanently delete their own account (Settings > Delete account).
-- Identical to the function at the end of schema.sql. Run it once on a database created before account deletion existed;
-- it is safe to re-run (create or replace) and makes no table changes.
--
-- How it works: the function deletes the caller's row from auth.users. subscriptions.user_id references auth.users
-- with "on delete cascade", so every subscription goes with it.
-- Safety:
--   * security definer: runs as the function owner (postgres when created in the SQL Editor), which is what allows
--     deleting from auth.users. It only ever deletes auth.uid(), the caller's own id, so nobody can delete someone else.
--   * set search_path = '': no schema lookups can be hijacked; every name is fully qualified.
--   * execute is revoked from public and anon and granted only to authenticated users.
begin;

create or replace function public.delete_my_account()
returns void
language plpgsql
security definer
set search_path = ''
as $$
begin
  if auth.uid() is null then
    raise exception 'Not signed in' using errcode = '28000';
  end if;
  delete from auth.users where id = auth.uid();
end;
$$;

revoke all on function public.delete_my_account() from public, anon;
grant execute on function public.delete_my_account() to authenticated;

commit;
