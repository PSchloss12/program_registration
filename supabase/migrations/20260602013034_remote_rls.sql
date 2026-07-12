create or replace function public.current_person_id()
returns uuid
language sql
stable
security definer
set search_path = public, auth
as $$
  select p.id
  from public.persons p
  where p.user_id = auth.uid()
  limit 1;
$$;

create or replace function public.is_platform_admin()
returns boolean
language sql
stable
security definer
set search_path = public, auth
as $$
  select coalesce((
    select p.role = 'platform_admin'
    from public.profiles p
    where p.id = auth.uid()
    limit 1
  ), false);
$$;

create or replace function public.has_org_access(target_org_id uuid)
returns boolean
language sql
stable
security definer
set search_path = public, auth
as $$
  select coalesce((
    select true
    from public.profiles p
    where p.id = auth.uid()
      and target_org_id is not null
      and (
        p.role = 'platform_admin'
        or (p.role in ('org_admin', 'org_staff') and p.org_id = target_org_id)
        or exists (
          select 1
          from public.org_memberships m
          where m.user_id = p.id
            and m.org_id = target_org_id
            and m.role in ('admin', 'staff')
        )
      )
    limit 1
  ), false);
$$;

create or replace function public.has_org_admin_access(target_org_id uuid)
returns boolean
language sql
stable
security definer
set search_path = public, auth
as $$
  select coalesce((
    select true
    from public.profiles p
    where p.id = auth.uid()
      and target_org_id is not null
      and (
        p.role = 'platform_admin'
        or (p.role = 'org_admin' and p.org_id = target_org_id)
        or exists (
          select 1
          from public.org_memberships m
          where m.user_id = p.id
            and m.org_id = target_org_id
            and m.role = 'admin'
        )
      )
    limit 1
  ), false);
$$;

create or replace function public.has_family_access(target_family_id uuid)
returns boolean
language sql
stable
security definer
set search_path = public, auth
as $$
  select coalesce((
    select true
    from public.families f
    where f.id = target_family_id
      and (
        public.is_platform_admin()
        or public.has_org_access(f.org_id)
        or f.primary_contact_id = public.current_person_id()
        or exists (
          select 1
          from public.family_members fm
          where fm.family_id = f.id
            and fm.person_id = public.current_person_id()
        )
      )
    limit 1
  ), false);
$$;

create or replace function public.has_family_in_org(target_org_id uuid)
returns boolean
language sql
stable
security definer
set search_path = public, auth
as $$
  select coalesce((
    select true
    from public.families f
    where f.org_id = target_org_id
      and (
        f.primary_contact_id = public.current_person_id()
        or exists (
          select 1
          from public.family_members fm
          where fm.family_id = f.id
            and fm.person_id = public.current_person_id()
        )
      )
    limit 1
  ), false);
$$;

create or replace function public.can_access_person(target_person_id uuid)
returns boolean
language sql
stable
security definer
set search_path = public, auth
as $$
  select coalesce((
    select true
    from public.persons p
    where p.id = target_person_id
      and (
        public.is_platform_admin()
        or p.user_id = auth.uid()
        or exists (
          select 1
          from public.family_members fm
          join public.families f on f.id = fm.family_id
          where fm.person_id = p.id
            and public.has_family_access(f.id)
        )
      )
    limit 1
  ), false);
$$;

create or replace function public.can_write_medical_notes(target_person_id uuid)
returns boolean
language sql
stable
security definer
set search_path = public, auth
as $$
  select coalesce((
    select true
    from public.family_members fm
    join public.families f on f.id = fm.family_id
    where fm.person_id = target_person_id
      and (
        public.is_platform_admin()
        or public.has_org_access(f.org_id)
        or (
          f.primary_contact_id = public.current_person_id()
          and fm.role = 'child'
        )
      )
    limit 1
  ), false);
$$;

create or replace function public.family_and_program_share_org(target_family_id uuid, target_program_id uuid)
returns boolean
language sql
stable
security definer
set search_path = public, auth
as $$
  select coalesce((
    select true
    from public.families f
    join public.programs p on p.org_id = f.org_id
    where f.id = target_family_id
      and p.id = target_program_id
    limit 1
  ), false);
$$;

create or replace function public.audit_log_org_id(target_table text, target_id uuid)
returns uuid
language plpgsql
stable
security definer
set search_path = public, auth
as $$
declare
  org_uuid uuid;
begin
  case target_table
    when 'organizations' then
      select o.id into org_uuid
      from public.organizations o
      where o.id = target_id;
    when 'profiles' then
      select p.org_id into org_uuid
      from public.profiles p
      where p.id = target_id;
    when 'org_memberships' then
      select m.org_id into org_uuid
      from public.org_memberships m
      where m.id = target_id;
    when 'families' then
      select f.org_id into org_uuid
      from public.families f
      where f.id = target_id;
    when 'family_members' then
      select f.org_id into org_uuid
      from public.family_members fm
      join public.families f on f.id = fm.family_id
      where fm.id = target_id;
    when 'medical_notes' then
      select f.org_id into org_uuid
      from public.medical_notes mn
      join public.family_members fm on fm.person_id = mn.person_id
      join public.families f on f.id = fm.family_id
      where mn.id = target_id
      limit 1;
    when 'programs' then
      select p.org_id into org_uuid
      from public.programs p
      where p.id = target_id;
    when 'program_sessions' then
      select p.org_id into org_uuid
      from public.program_sessions ps
      join public.programs p on p.id = ps.program_id
      where ps.id = target_id;
    when 'waitlist' then
      select p.org_id into org_uuid
      from public.waitlist w
      join public.programs p on p.id = w.program_id
      where w.id = target_id;
    when 'registrations' then
      select p.org_id into org_uuid
      from public.registrations r
      join public.programs p on p.id = r.program_id
      where r.id = target_id;
    when 'payments' then
      select p.org_id into org_uuid
      from public.payments pay
      join public.registrations r on r.id = pay.registration_id
      join public.programs p on p.id = r.program_id
      where pay.id = target_id;
    when 'discount_codes' then
      select dc.org_id into org_uuid
      from public.discount_codes dc
      where dc.id = target_id;
    when 'discount_redemptions' then
      select dc.org_id into org_uuid
      from public.discount_redemptions dr
      join public.discount_codes dc on dc.id = dr.discount_code_id
      where dr.id = target_id;
    when 'email_log' then
      select p.org_id into org_uuid
      from public.email_log el
      join public.registrations r on r.id = el.registration_id
      join public.programs p on p.id = r.program_id
      where el.id = target_id;
    when 'persons' then
      select f.org_id into org_uuid
      from public.persons person
      join public.family_members fm on fm.person_id = person.id
      join public.families f on f.id = fm.family_id
      where person.id = target_id
      limit 1;
    else
      org_uuid := null;
  end case;

  return org_uuid;
end;
$$;

alter table public.organizations enable row level security;
alter table public.profiles enable row level security;
alter table public.org_memberships enable row level security;
alter table public.persons enable row level security;
alter table public.families enable row level security;
alter table public.family_members enable row level security;
alter table public.medical_notes enable row level security;
alter table public.programs enable row level security;
alter table public.program_sessions enable row level security;
alter table public.waitlist enable row level security;
alter table public.registrations enable row level security;
alter table public.payments enable row level security;
alter table public.discount_codes enable row level security;
alter table public.discount_redemptions enable row level security;
alter table public.email_log enable row level security;
alter table public.audit_log enable row level security;

drop policy if exists organizations_select on public.organizations;
drop policy if exists organizations_write on public.organizations;
create policy organizations_select on public.organizations
  for select
  using (public.is_platform_admin());
create policy organizations_write on public.organizations
  for all
  using (public.is_platform_admin())
  with check (public.is_platform_admin());

drop policy if exists profiles_select on public.profiles;
drop policy if exists profiles_insert on public.profiles;
drop policy if exists profiles_update on public.profiles;
create policy profiles_select on public.profiles
  for select
  using (public.is_platform_admin() or auth.uid() = id);
create policy profiles_insert on public.profiles
  for insert
  with check (
    public.is_platform_admin()
    or (auth.uid() = id and role = 'registrant' and org_id is null)
  );
create policy profiles_update on public.profiles
  for update
  using (public.is_platform_admin() or auth.uid() = id)
  with check (
    public.is_platform_admin()
    or (auth.uid() = id and role = 'registrant' and org_id is null)
  );

drop policy if exists org_memberships_select on public.org_memberships;
drop policy if exists org_memberships_manage on public.org_memberships;
create policy org_memberships_select on public.org_memberships
  for select
  using (public.has_org_admin_access(org_id));
create policy org_memberships_manage on public.org_memberships
  for all
  using (public.has_org_admin_access(org_id))
  with check (public.has_org_admin_access(org_id));

drop policy if exists persons_select on public.persons;
drop policy if exists persons_insert on public.persons;
drop policy if exists persons_update on public.persons;
create policy persons_select on public.persons
  for select
  using (public.can_access_person(id));
create policy persons_insert on public.persons
  for insert
  with check (
    public.is_platform_admin()
    or user_id = auth.uid()
    or user_id is null
  );
create policy persons_update on public.persons
  for update
  using (public.can_access_person(id) or public.is_platform_admin())
  with check (public.can_access_person(id) or public.is_platform_admin());

drop policy if exists families_select on public.families;
drop policy if exists families_insert on public.families;
drop policy if exists families_update on public.families;
create policy families_select on public.families
  for select
  using (public.has_family_access(id));
create policy families_insert on public.families
  for insert
  with check (
    public.is_platform_admin()
    or public.has_org_access(org_id)
    or primary_contact_id = public.current_person_id()
  );
create policy families_update on public.families
  for update
  using (
    public.is_platform_admin()
    or public.has_org_access(org_id)
    or primary_contact_id = public.current_person_id()
  )
  with check (
    public.is_platform_admin()
    or public.has_org_access(org_id)
    or primary_contact_id = public.current_person_id()
  );

drop policy if exists family_members_select on public.family_members;
drop policy if exists family_members_insert on public.family_members;
drop policy if exists family_members_update on public.family_members;
create policy family_members_select on public.family_members
  for select
  using (public.has_family_access(family_id));
create policy family_members_insert on public.family_members
  for insert
  with check (
    public.has_family_access(family_id)
    and exists (
      select 1
      from public.persons p
      where p.id = person_id
    )
  );
create policy family_members_update on public.family_members
  for update
  using (public.has_family_access(family_id))
  with check (
    public.has_family_access(family_id)
    and exists (
      select 1
      from public.persons p
      where p.id = person_id
    )
  );

drop policy if exists medical_notes_select on public.medical_notes;
drop policy if exists medical_notes_insert on public.medical_notes;
drop policy if exists medical_notes_update on public.medical_notes;
create policy medical_notes_select on public.medical_notes
  for select
  using (
    public.is_platform_admin()
    or exists (
      select 1
      from public.family_members fm
      join public.families f on f.id = fm.family_id
      where fm.person_id = medical_notes.person_id
        and public.has_org_access(f.org_id)
    )
  );
create policy medical_notes_insert on public.medical_notes
  for insert
  with check (public.can_write_medical_notes(person_id));
create policy medical_notes_update on public.medical_notes
  for update
  using (public.can_write_medical_notes(person_id))
  with check (public.can_write_medical_notes(person_id));

drop policy if exists programs_select on public.programs;
drop policy if exists programs_manage on public.programs;
create policy programs_select on public.programs
  for select
  using (
    public.is_platform_admin()
    or public.has_org_access(org_id)
    or public.has_family_in_org(org_id)
  );
create policy programs_manage on public.programs
  for all
  using (public.has_org_access(org_id))
  with check (public.has_org_access(org_id));

drop policy if exists program_sessions_select on public.program_sessions;
drop policy if exists program_sessions_manage on public.program_sessions;
create policy program_sessions_select on public.program_sessions
  for select
  using (
    public.is_platform_admin()
    or exists (
      select 1
      from public.programs p
      where p.id = program_sessions.program_id
        and (public.has_org_access(p.org_id) or public.has_family_in_org(p.org_id))
    )
  );
create policy program_sessions_manage on public.program_sessions
  for all
  using (
    exists (
      select 1
      from public.programs p
      where p.id = program_sessions.program_id
        and public.has_org_access(p.org_id)
    )
  )
  with check (
    exists (
      select 1
      from public.programs p
      where p.id = program_sessions.program_id
        and public.has_org_access(p.org_id)
    )
  );

drop policy if exists waitlist_select on public.waitlist;
drop policy if exists waitlist_insert on public.waitlist;
drop policy if exists waitlist_update on public.waitlist;
create policy waitlist_select on public.waitlist
  for select
  using (
    public.is_platform_admin()
    or public.has_family_access(family_id)
    or exists (
      select 1
      from public.programs p
      where p.id = waitlist.program_id
        and public.has_org_access(p.org_id)
    )
  );
create policy waitlist_insert on public.waitlist
  for insert
  with check (
    public.has_family_access(family_id)
    and public.family_and_program_share_org(family_id, program_id)
    and exists (
      select 1
      from public.family_members fm
      where fm.family_id = waitlist.family_id
        and fm.person_id = waitlist.person_id
    )
  );
create policy waitlist_update on public.waitlist
  for update
  using (
    public.has_family_access(family_id)
    or exists (
      select 1
      from public.programs p
      where p.id = waitlist.program_id
        and public.has_org_access(p.org_id)
    )
  )
  with check (
    public.has_family_access(family_id)
    or exists (
      select 1
      from public.programs p
      where p.id = waitlist.program_id
        and public.has_org_access(p.org_id)
    )
  );

drop policy if exists registrations_select on public.registrations;
drop policy if exists registrations_insert on public.registrations;
drop policy if exists registrations_update on public.registrations;
create policy registrations_select on public.registrations
  for select
  using (
    public.has_family_access(family_id)
    or exists (
      select 1
      from public.programs p
      where p.id = registrations.program_id
        and public.has_org_access(p.org_id)
    )
  );
create policy registrations_insert on public.registrations
  for insert
  with check (
    public.has_family_access(family_id)
    and public.family_and_program_share_org(family_id, program_id)
    and exists (
      select 1
      from public.family_members fm
      where fm.family_id = registrations.family_id
        and fm.person_id = registrations.person_id
    )
  );
create policy registrations_update on public.registrations
  for update
  using (
    public.has_family_access(family_id)
    or exists (
      select 1
      from public.programs p
      where p.id = registrations.program_id
        and public.has_org_access(p.org_id)
    )
  )
  with check (
    public.has_family_access(family_id)
    or exists (
      select 1
      from public.programs p
      where p.id = registrations.program_id
        and public.has_org_access(p.org_id)
    )
  );

drop policy if exists payments_select on public.payments;
drop policy if exists payments_insert on public.payments;
drop policy if exists payments_update on public.payments;
create policy payments_select on public.payments
  for select
  using (
    public.is_platform_admin()
    or exists (
      select 1
      from public.registrations r
      where r.id = payments.registration_id
        and public.has_family_access(r.family_id)
    )
    or exists (
      select 1
      from public.registrations r
      join public.programs p on p.id = r.program_id
      where r.id = payments.registration_id
        and public.has_org_access(p.org_id)
    )
  );
create policy payments_insert on public.payments
  for insert
  with check (
    exists (
      select 1
      from public.registrations r
      join public.programs p on p.id = r.program_id
      where r.id = payments.registration_id
        and public.has_org_access(p.org_id)
    )
  );
create policy payments_update on public.payments
  for update
  using (
    exists (
      select 1
      from public.registrations r
      join public.programs p on p.id = r.program_id
      where r.id = payments.registration_id
        and public.has_org_access(p.org_id)
    )
  )
  with check (
    exists (
      select 1
      from public.registrations r
      join public.programs p on p.id = r.program_id
      where r.id = payments.registration_id
        and public.has_org_access(p.org_id)
    )
  );

drop policy if exists discount_codes_select on public.discount_codes;
drop policy if exists discount_codes_manage on public.discount_codes;
create policy discount_codes_select on public.discount_codes
  for select
  using (
    public.is_platform_admin()
    or public.has_org_access(org_id)
    or public.has_family_in_org(org_id)
  );
create policy discount_codes_manage on public.discount_codes
  for all
  using (public.has_org_access(org_id))
  with check (public.has_org_access(org_id));

drop policy if exists discount_redemptions_select on public.discount_redemptions;
drop policy if exists discount_redemptions_insert on public.discount_redemptions;
drop policy if exists discount_redemptions_update on public.discount_redemptions;
create policy discount_redemptions_select on public.discount_redemptions
  for select
  using (
    public.is_platform_admin()
    or exists (
      select 1
      from public.registrations r
      where r.id = discount_redemptions.registration_id
        and public.has_family_access(r.family_id)
    )
    or exists (
      select 1
      from public.discount_codes dc
      where dc.id = discount_redemptions.discount_code_id
        and public.has_org_access(dc.org_id)
    )
  );
create policy discount_redemptions_insert on public.discount_redemptions
  for insert
  with check (
    exists (
      select 1
      from public.registrations r
      where r.id = discount_redemptions.registration_id
        and public.has_family_access(r.family_id)
    )
    or exists (
      select 1
      from public.discount_codes dc
      where dc.id = discount_redemptions.discount_code_id
        and public.has_org_access(dc.org_id)
    )
  );
create policy discount_redemptions_update on public.discount_redemptions
  for update
  using (
    exists (
      select 1
      from public.registrations r
      where r.id = discount_redemptions.registration_id
        and public.has_family_access(r.family_id)
    )
    or exists (
      select 1
      from public.discount_codes dc
      where dc.id = discount_redemptions.discount_code_id
        and public.has_org_access(dc.org_id)
    )
  )
  with check (
    exists (
      select 1
      from public.registrations r
      where r.id = discount_redemptions.registration_id
        and public.has_family_access(r.family_id)
    )
    or exists (
      select 1
      from public.discount_codes dc
      where dc.id = discount_redemptions.discount_code_id
        and public.has_org_access(dc.org_id)
    )
  );

drop policy if exists email_log_select on public.email_log;
drop policy if exists email_log_insert on public.email_log;
drop policy if exists email_log_update on public.email_log;
create policy email_log_select on public.email_log
  for select
  using (
    public.is_platform_admin()
    or exists (
      select 1
      from public.registrations r
      where r.id = email_log.registration_id
        and public.has_family_access(r.family_id)
    )
    or exists (
      select 1
      from public.registrations r
      join public.programs p on p.id = r.program_id
      where r.id = email_log.registration_id
        and public.has_org_access(p.org_id)
    )
  );
create policy email_log_insert on public.email_log
  for insert
  with check (
    exists (
      select 1
      from public.registrations r
      join public.programs p on p.id = r.program_id
      where r.id = email_log.registration_id
        and public.has_org_access(p.org_id)
    )
    or email_log.registration_id is null
  );
create policy email_log_update on public.email_log
  for update
  using (
    exists (
      select 1
      from public.registrations r
      join public.programs p on p.id = r.program_id
      where r.id = email_log.registration_id
        and public.has_org_access(p.org_id)
    )
    or email_log.registration_id is null
  )
  with check (
    exists (
      select 1
      from public.registrations r
      join public.programs p on p.id = r.program_id
      where r.id = email_log.registration_id
        and public.has_org_access(p.org_id)
    )
    or email_log.registration_id is null
  );

drop policy if exists audit_log_select on public.audit_log;
create policy audit_log_select on public.audit_log
  for select
  using (
    public.is_platform_admin()
    or public.has_org_access(public.audit_log_org_id(target_table, target_id))
  );

grant usage on schema public to authenticated;
grant select, insert, update, delete on all tables in schema public to authenticated;
grant execute on all functions in schema public to authenticated;