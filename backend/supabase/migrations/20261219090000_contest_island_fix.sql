-- Fix 20261219080000: Postgres named the two-column base_hp check "attempts_check"
-- and the contest/standard table check "attempts_check1". The first migration dropped
-- the wrong one. Drop the contest rule (D-34) and restore the base_hp range check.
alter table public.attempts drop constraint if exists attempts_check1;
alter table public.attempts drop constraint if exists attempts_check;
alter table public.attempts
    add constraint attempts_base_hp_range check (base_hp between 0 and starting_town_hall_hp);
