create extension if not exists pgcrypto;

create table public.organizations (
	id uuid primary key default gen_random_uuid(),
	name text not null,
	slug text unique,
	logo_url text,
	email text,
	plan text not null default 'free',
	settings jsonb,
	created_at timestamptz not null default now()
);

create table public.profiles (
	id uuid primary key references auth.users(id) on delete cascade,
	org_id uuid references public.organizations(id) on delete set null,
	role text not null check (role in ('platform_admin', 'org_admin', 'org_staff', 'registrant')),
	first_name text,
	last_name text,
	created_at timestamptz not null default now(),
	constraint profiles_registrant_org_null check (role <> 'registrant' or org_id is null)
);

create table public.org_memberships (
	id uuid primary key default gen_random_uuid(),
	user_id uuid not null references public.profiles(id) on delete cascade,
	org_id uuid not null references public.organizations(id) on delete cascade,
	role text not null check (role in ('admin', 'staff')),
	created_at timestamptz not null default now(),
	constraint org_memberships_user_org_key unique (user_id, org_id)
);

create table public.persons (
	id uuid primary key default gen_random_uuid(),
	user_id uuid unique references auth.users(id) on delete set null,
	first_name text not null,
	last_name text not null,
	date_of_birth date,
	gender text,
	email text,
	phone text,
	person_type text not null default 'child' check (person_type in ('adult', 'child')),
	created_at timestamptz not null default now()
);

create table public.families (
	id uuid primary key default gen_random_uuid(),
	org_id uuid not null references public.organizations(id) on delete cascade,
	primary_contact_id uuid references public.persons(id) on delete set null,
	address text,
	city text,
	province_state text,
	postal_zip text,
	created_at timestamptz not null default now()
);

create table public.family_members (
	id uuid primary key default gen_random_uuid(),
	family_id uuid not null references public.families(id) on delete cascade,
	person_id uuid not null references public.persons(id) on delete cascade,
	role text not null check (role in ('guardian', 'child', 'other')),
	is_primary_contact boolean not null default false,
	is_emergency_contact boolean not null default false,
	emergency_priority integer,
	constraint family_members_family_person_key unique (family_id, person_id),
	constraint family_members_emergency_priority_check check (emergency_priority is null or emergency_priority > 0)
);

create unique index family_members_one_primary_contact_idx
	on public.family_members (family_id)
	where is_primary_contact;

create table public.medical_notes (
	id uuid primary key default gen_random_uuid(),
	person_id uuid not null references public.persons(id) on delete cascade,
	allergies text,
	medications text,
	conditions text,
	physician_name text,
	physician_phone text,
	notes text,
	updated_at timestamptz not null default now()
);

create table public.programs (
	id uuid primary key default gen_random_uuid(),
	org_id uuid not null references public.organizations(id) on delete cascade,
	name text not null,
	description text,
	start_date date,
	end_date date,
	cost numeric(10,2) not null default 0 check (cost >= 0),
	capacity integer check (capacity is null or capacity >= 0),
	current_enrollment_count integer not null default 0 check (current_enrollment_count >= 0),
	status text not null default 'draft' check (status in ('draft', 'published', 'full', 'archived')),
	form_schema jsonb not null,
	payment_options jsonb,
	created_at timestamptz not null default now()
);

create table public.program_sessions (
	id uuid primary key default gen_random_uuid(),
	program_id uuid not null references public.programs(id) on delete cascade,
	label text,
	session_date date not null,
	start_time time,
	end_time time,
	capacity_override integer check (capacity_override is null or capacity_override >= 0),
	current_enrollment_count integer not null default 0 check (current_enrollment_count >= 0),
	location text,
	created_at timestamptz not null default now(),
	constraint program_sessions_program_key unique (id, program_id)
);

create table public.waitlist (
	id uuid primary key default gen_random_uuid(),
	person_id uuid not null references public.persons(id) on delete cascade,
	program_id uuid not null references public.programs(id) on delete cascade,
	family_id uuid not null references public.families(id) on delete cascade,
	notified_at timestamptz,
	created_at timestamptz not null default now()
);

create table public.registrations (
	id uuid primary key default gen_random_uuid(),
	person_id uuid not null references public.persons(id) on delete cascade,
	program_id uuid not null references public.programs(id) on delete cascade,
	session_id uuid,
	family_id uuid not null references public.families(id) on delete cascade,
	status text not null default 'pending' check (status in ('pending', 'confirmed', 'cancelled', 'waitlisted')),
	form_response jsonb,
	form_schema_snapshot jsonb,
	payment_method text check (payment_method in ('stripe', 'cheque', 'ach', 'waived')),
	payment_status text not null default 'unpaid' check (payment_status in ('unpaid', 'pending', 'paid', 'refunded')),
	amount_due numeric(10,2) check (amount_due is null or amount_due >= 0),
	created_at timestamptz not null default now(),
	constraint registrations_program_session_key foreign key (session_id, program_id)
		references public.program_sessions (id, program_id)
);

create table public.payments (
	id uuid primary key default gen_random_uuid(),
	registration_id uuid not null references public.registrations(id) on delete cascade,
	amount numeric(10,2) not null check (amount >= 0),
	currency text not null default 'cad',
	method text not null check (method in ('stripe', 'cheque', 'ach')),
	stripe_payment_intent_id text unique,
	stripe_status text,
	cheque_number text,
	received_at timestamptz,
	received_by uuid references public.profiles(id) on delete set null,
	status text not null default 'pending' check (status in ('pending', 'succeeded', 'failed', 'refunded')),
	notes text,
	created_at timestamptz not null default now()
);

create table public.discount_codes (
	id uuid primary key default gen_random_uuid(),
	org_id uuid not null references public.organizations(id) on delete cascade,
	code text not null,
	type text not null check (type in ('flat', 'percent')),
	amount numeric(10,2),
	percent numeric(5,2),
	max_uses integer check (max_uses is null or max_uses > 0),
	uses_count integer not null default 0 check (uses_count >= 0),
	expires_at timestamptz,
	active boolean not null default true,
	created_at timestamptz not null default now(),
	constraint discount_codes_value_check check (
		(type = 'flat' and amount is not null and amount >= 0 and percent is null) or
		(type = 'percent' and percent is not null and percent > 0 and percent <= 100 and amount is null)
	),
	constraint discount_codes_code_not_blank check (btrim(code) <> '')
);

create unique index discount_codes_org_code_key
	on public.discount_codes (org_id, lower(code));

create table public.discount_redemptions (
	id uuid primary key default gen_random_uuid(),
	discount_code_id uuid not null references public.discount_codes(id) on delete cascade,
	registration_id uuid not null references public.registrations(id) on delete cascade,
	amount_applied numeric(10,2) not null check (amount_applied >= 0),
	created_at timestamptz not null default now(),
	constraint discount_redemptions_code_registration_key unique (discount_code_id, registration_id)
);

create table public.email_log (
	id uuid primary key default gen_random_uuid(),
	registration_id uuid references public.registrations(id) on delete set null,
	recipient_email text not null,
	template text not null check (template in ('confirmation', 'reminder', 'waitlist_offer', 'payment_received', 'cancellation')),
	sent_at timestamptz not null default now(),
	status text check (status in ('sent', 'bounced', 'failed')),
	provider_message_id text
);

create table public.audit_log (
	id uuid primary key default gen_random_uuid(),
	actor_id uuid not null references public.profiles(id),
	action text not null,
	target_table text,
	target_id uuid,
	before jsonb,
	after jsonb,
	created_at timestamptz not null default now()
);

create index if not exists organizations_slug_idx on public.organizations (slug);
create index if not exists profiles_org_id_idx on public.profiles (org_id);
create index if not exists org_memberships_user_id_idx on public.org_memberships (user_id);
create index if not exists org_memberships_org_id_idx on public.org_memberships (org_id);
create index if not exists persons_user_id_idx on public.persons (user_id);
create index if not exists families_org_id_idx on public.families (org_id);
create index if not exists families_primary_contact_id_idx on public.families (primary_contact_id);
create index if not exists family_members_family_id_idx on public.family_members (family_id);
create index if not exists family_members_person_id_idx on public.family_members (person_id);
create index if not exists medical_notes_person_id_idx on public.medical_notes (person_id);
create index if not exists programs_org_id_idx on public.programs (org_id);
create index if not exists programs_status_idx on public.programs (status);
create index if not exists program_sessions_program_id_idx on public.program_sessions (program_id);
create index if not exists program_sessions_session_date_idx on public.program_sessions (session_date);
create index if not exists waitlist_program_id_created_at_idx on public.waitlist (program_id, created_at);
create index if not exists waitlist_family_id_idx on public.waitlist (family_id);
create index if not exists waitlist_person_id_idx on public.waitlist (person_id);
create index if not exists registrations_program_id_idx on public.registrations (program_id);
create index if not exists registrations_family_id_idx on public.registrations (family_id);
create index if not exists registrations_session_id_idx on public.registrations (session_id);
create index if not exists registrations_person_id_idx on public.registrations (person_id);
create index if not exists payments_registration_id_idx on public.payments (registration_id);
create index if not exists payments_received_by_idx on public.payments (received_by);
create index if not exists discount_codes_org_id_idx on public.discount_codes (org_id);
create index if not exists discount_redemptions_discount_code_id_idx on public.discount_redemptions (discount_code_id);
create index if not exists discount_redemptions_registration_id_idx on public.discount_redemptions (registration_id);
create index if not exists email_log_registration_id_idx on public.email_log (registration_id);
create index if not exists audit_log_actor_id_idx on public.audit_log (actor_id);
create index if not exists audit_log_target_table_target_id_idx on public.audit_log (target_table, target_id);
