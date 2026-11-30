-- Billow: run this whole script in the Supabase SQL Editor.
create extension if not exists "pgcrypto";

create table if not exists public.subscriptions (
  id                uuid primary key default gen_random_uuid(),
  user_id           uuid not null references auth.users(id) on delete cascade,
  name              text not null,
  category          text not null
                      check (category in ('Streaming','Software','Membership','Mobile Plan','Other')),
  amount            numeric(10,2) not null check (amount >= 0),
  currency          text not null default 'PHP',
  billing_cycle     text not null check (billing_cycle in ('Weekly','Monthly','Yearly')),
  next_billing_date date not null,
  billing_phase     text not null default 'Paid' check (billing_phase in ('Trial','Paid')),
  trial_end_date    date,
  auto_renew        boolean not null default true,
  billing_anchor    date,
  payment_method    text not null
                      check (payment_method in ('GCash','Maya','Credit/Debit Card','Other')),
  usage_status      text not null default 'Regular'
                      check (usage_status in ('Regular','Rarely Used','Unused')),
  cancel_url        text,
  cancel_guide      text,
  status            text not null default 'Active'
                      check (status in ('Active','Paused','Ended')),
  archived_at       timestamptz,
  created_at        timestamptz not null default now(),
  constraint trial_needs_end_date check (billing_phase = 'Paid' or trial_end_date is not null)
);

create index if not exists subscriptions_user_idx      on public.subscriptions (user_id);
create index if not exists subscriptions_next_bill_idx on public.subscriptions (user_id, next_billing_date);

-- Row Level Security: users only ever see and change their own rows.
alter table public.subscriptions enable row level security;

drop policy if exists "select own subscriptions" on public.subscriptions;
drop policy if exists "insert own subscriptions" on public.subscriptions;
drop policy if exists "update own subscriptions" on public.subscriptions;
drop policy if exists "delete own subscriptions" on public.subscriptions;

create policy "select own subscriptions" on public.subscriptions
  for select to authenticated using ((select auth.uid()) = user_id);
create policy "insert own subscriptions" on public.subscriptions
  for insert to authenticated with check ((select auth.uid()) = user_id);
create policy "update own subscriptions" on public.subscriptions
  for update to authenticated using ((select auth.uid()) = user_id)
  with check ((select auth.uid()) = user_id);
create policy "delete own subscriptions" on public.subscriptions
  for delete to authenticated using ((select auth.uid()) = user_id);

-- Account deletion (also available as migrations/003_delete_account.sql for existing databases)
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

-- Already have a database from an earlier version? Run migrations/002_billing_model.sql and migrations/003_delete_account.sql instead of this file.
