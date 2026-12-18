create table public.activity_events (
    id bigint generated always as identity primary key,
    class_id uuid not null references public.classes,
    student_id uuid not null references public.students,
    kind text not null check (kind in ('mission_completed','contest_completed','building_built',
        'building_upgraded','badge_awarded','rank_up')),
    payload jsonb not null default '{}',
    created_at timestamptz not null default now()
);
create index activity_cursor_idx on public.activity_events(class_id, id);

create table public.command_log (
    user_id uuid not null references auth.users,
    idempotency_key uuid not null,
    endpoint text not null,
    request_hash text not null,
    response jsonb not null,
    created_at timestamptz not null default now(),
    primary key (user_id, idempotency_key)
);

create table public.audit_log (
    id uuid primary key default gen_random_uuid(),
    class_id uuid not null references public.classes,
    actor_id uuid not null references auth.users,
    action text not null,
    target jsonb not null,
    created_at timestamptz not null default now()
);

create table public.client_errors (
    id uuid primary key default gen_random_uuid(),
    user_id uuid references auth.users,
    client_version text not null,
    scene text not null,
    message text not null,
    stack text,
    created_at timestamptz not null default now(),
    check (octet_length(client_version) + octet_length(scene) + octet_length(message)
        + coalesce(octet_length(stack), 0) <= 4096)
);

create table public.pilot_events (
    id uuid primary key default gen_random_uuid(),
    student_id uuid not null references public.students,
    kind text not null check (kind in ('session_start','session_end','attempt_start','attempt_end','reconnect')),
    payload jsonb not null default '{}',
    created_at timestamptz not null default now()
);

create table public.app_config (
    key text primary key,
    value jsonb not null,
    updated_at timestamptz not null default now()
);
