create table public.wallets (
    student_id uuid primary key references public.students,
    balance int not null default 0 check (balance >= 0),
    updated_at timestamptz not null default now()
);

create table public.ledger_entries (
    id bigint generated always as identity primary key,
    user_id uuid not null references public.wallets,
    delta int not null check (delta <> 0),
    balance_after int not null check (balance_after >= 0),
    kind text not null check (kind in ('learning_first','combat_first','practice','contest_rank',
        'regrade_bonus','build','upgrade','repair','adjustment')),
    ref jsonb not null,
    idempotency_key uuid not null,
    created_at timestamptz not null default now(),
    unique (user_id, idempotency_key),
    unique (user_id, id)
);

create table public.reward_claims (
    student_id uuid not null,
    reward_scope_id text not null references public.question_sets(reward_scope_id),
    condition text not null check (condition in ('learning','combat')),
    attempt_id uuid not null,
    ledger_entry_id bigint not null unique,
    claimed_at timestamptz not null default now(),
    primary key (student_id, reward_scope_id, condition),
    foreign key (student_id, attempt_id) references public.attempts(student_id, id),
    foreign key (student_id, ledger_entry_id) references public.ledger_entries(user_id, id)
);

create table public.practice_claims (
    student_id uuid not null,
    service_day date not null,
    slot int not null check (slot between 1 and 3),
    attempt_id uuid not null unique,
    ledger_entry_id bigint not null unique,
    primary key (student_id, service_day, slot),
    foreign key (student_id, attempt_id) references public.attempts(student_id, id),
    foreign key (student_id, ledger_entry_id) references public.ledger_entries(user_id, id)
);

create table public.contest_rank_claims (
    student_id uuid not null,
    contest_id uuid not null references public.contests,
    rank int not null check (rank between 1 and 3),
    ledger_entry_id bigint not null unique,
    primary key (student_id, contest_id),
    foreign key (student_id, ledger_entry_id) references public.ledger_entries(user_id, id)
);

create table public.badges (
    id uuid primary key default gen_random_uuid(),
    student_id uuid not null references public.students,
    contest_id uuid not null references public.contests,
    tier text not null check (tier in ('gold','silver','bronze')),
    awarded_at timestamptz not null default now(),
    unique (student_id, contest_id)
);
