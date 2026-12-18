create schema app;
revoke all on schema app from public, anon, authenticated;

create table public.teachers (
    id uuid primary key references auth.users,
    display_name text not null,
    created_at timestamptz not null default now()
);

create table public.classes (
    id uuid primary key default gen_random_uuid(),
    teacher_id uuid not null references public.teachers,
    name text not null,
    slug text not null unique,
    timezone text not null default 'Asia/Ho_Chi_Minh',
    created_at timestamptz not null default now(),
    archived_at timestamptz
);
create index classes_teacher_idx on public.classes(teacher_id);

create table public.regions (
    id uuid primary key default gen_random_uuid(),
    class_id uuid not null unique references public.classes,
    name text not null
);

create table public.students (
    id uuid primary key references auth.users,
    class_id uuid not null references public.classes,
    username text not null unique check (username = lower(username) and username <> ''),
    display_name text not null,
    region_slot int not null check (region_slot between 1 and 16),
    status text not null default 'active' check (status in ('active','locked')),
    failed_logins int not null default 0 check (failed_logins >= 0),
    locked_until timestamptz,
    last_seen_at timestamptz,
    created_at timestamptz not null default now(),
    unique (class_id, region_slot)
);

create table public.islands (
    id uuid primary key default gen_random_uuid(),
    student_id uuid not null unique references public.students,
    name text check (char_length(name) between 2 and 24),
    name_set_at timestamptz,
    layout_id text not null default 'standard',
    island_version int not null default 1 check (island_version >= 0),
    created_at timestamptz not null default now()
);
