-- Billow migration 002: separate subscription status from billing phase, add auto-renew, soft delete, billing anchor.
-- Safe to run once on a database created with the original schema.sql (existing rows are preserved and converted).
begin;

alter table public.subscriptions add column if not exists billing_phase  text    not null default 'Paid';
alter table public.subscriptions add column if not exists auto_renew     boolean not null default true;
alter table public.subscriptions add column if not exists billing_anchor date;
alter table public.subscriptions add column if not exists archived_at    timestamptz;

-- Old boolean is_free_trial becomes billing_phase.
do $$
begin
  if exists (select 1 from information_schema.columns
             where table_schema = 'public' and table_name = 'subscriptions' and column_name = 'is_free_trial') then
    update public.subscriptions set billing_phase = case when is_free_trial then 'Trial' else 'Paid' end;
    alter table public.subscriptions drop constraint if exists trial_needs_end_date;
    alter table public.subscriptions drop column is_free_trial;
  end if;
end $$;

-- Cancelled becomes Ended.
alter table public.subscriptions drop constraint if exists subscriptions_status_check;
update public.subscriptions set status = 'Ended' where status = 'Cancelled';
alter table public.subscriptions add constraint subscriptions_status_check check (status in ('Active','Paused','Ended'));

alter table public.subscriptions drop constraint if exists subscriptions_billing_phase_check;
alter table public.subscriptions add constraint subscriptions_billing_phase_check check (billing_phase in ('Trial','Paid'));

alter table public.subscriptions drop constraint if exists trial_needs_end_date;
alter table public.subscriptions add constraint trial_needs_end_date check (billing_phase = 'Paid' or trial_end_date is not null);

update public.subscriptions set billing_anchor = next_billing_date where billing_anchor is null;

create index if not exists subscriptions_archived_idx on public.subscriptions (user_id, archived_at);

commit;
