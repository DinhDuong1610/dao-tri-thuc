create table public.contests (
    id uuid primary key default gen_random_uuid(),
    assignment_id uuid not null unique references public.assignments,
    state text not null default 'draft' check (state in ('draft','scheduled','open','closed','finalized')),
    duration_minutes int not null check (duration_minutes between 5 and 45),
    opened_at timestamptz,
    closes_at timestamptz,
    closed_at timestamptz,
    closed_reason text check (closed_reason in ('teacher','timeout')),
    finalized_at timestamptz
);
