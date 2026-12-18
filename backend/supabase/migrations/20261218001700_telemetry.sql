alter table public.pilot_events
    add column idempotency_key uuid not null default gen_random_uuid(),
    add unique (student_id, idempotency_key),
    drop constraint pilot_events_kind_check,
    add check (kind in ('session_start','session_end','attempt_start','attempt_end',
                        'reconnect','mission_complete','practice_return'));
alter table public.client_errors
    add column idempotency_key uuid not null default gen_random_uuid(),
    add unique nulls not distinct (user_id, idempotency_key);
create index pilot_events_rate on public.pilot_events(student_id, created_at);
create index client_errors_rate on public.client_errors(user_id, created_at);

create function public.log_pilot_event(kind text, payload jsonb, "idempotencyKey" uuid)
returns jsonb language plpgsql security definer set search_path = '' as $$
declare
    u uuid := auth.uid();
    prior public.pilot_events;
    field text;
    uuid_pattern constant text := '^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$';
begin
    perform app.student_class();
    field := case
        when kind in ('session_start','session_end','reconnect') then 'sessionId'
        when kind in ('attempt_start','attempt_end') then 'attemptId'
        when kind in ('mission_complete','practice_return') then 'assignmentId'
    end;
    if field is null or payload is null or jsonb_typeof(payload) <> 'object'
        or octet_length(payload::text) > 2048 or "idempotencyKey" is null
        or "idempotencyKey"::text !~ '^.{14}4...-[89ab]' then
        perform app.reject('VALIDATION_FAILED');
    end if;
    if coalesce(payload->>field,'') !~ uuid_pattern
        or (payload - field) <> (case when kind = 'session_end'
            then jsonb_build_object('durationSeconds',payload->'durationSeconds') else '{}'::jsonb end)
        or (kind = 'session_end' and (jsonb_typeof(payload->'durationSeconds') <> 'number'
            or coalesce(payload->>'durationSeconds','') !~ '^[0-9]{1,8}$')) then
        perform app.reject('VALIDATION_FAILED');
    end if;

    perform pg_advisory_xact_lock(hashtextextended('pilot:' || u::text, 0));
    select * into prior from public.pilot_events e
        where e.student_id=u and e.idempotency_key="idempotencyKey";
    if found then
        if prior.kind <> kind or prior.payload <> payload then
            perform app.reject('IDEMPOTENCY_MISMATCH');
        end if;
        return '{}';
    end if;
    if (select count(*) from public.pilot_events e
        where e.student_id=u and e.created_at > now()-interval '1 minute') >= 60 then
        raise exception 'RATE_LIMITED' using detail='{"retryAfterSeconds":60}';
    end if;
    insert into public.pilot_events(student_id,kind,payload,idempotency_key)
        values (u,kind,payload,"idempotencyKey");
    return '{}';
end;
$$;

create function public.log_client_error("clientVersion" text, scene text, message text, stack text,
    "idempotencyKey" uuid default gen_random_uuid())
returns jsonb language plpgsql security definer set search_path = '' as $$
declare
    u uuid := auth.uid();
    prior public.client_errors;
    remaining int;
begin
    if u is not null then perform app.student_class(); end if;
    if "clientVersion" is null or scene is null or message is null or "idempotencyKey" is null
        or "idempotencyKey"::text !~ '^.{14}4...-[89ab]' then
        perform app.reject('VALIDATION_FAILED');
    end if;
    -- Bound character counts first, then trim the stack at a UTF-8 boundary.
    "clientVersion" := left("clientVersion", 64);
    scene := left(scene, 128);
    message := left(message, 768);
    remaining := 4096-octet_length("clientVersion")-octet_length(scene)-octet_length(message);
    stack := left(stack, remaining);
    while octet_length(stack) > remaining loop
        stack := left(stack, length(stack) - (octet_length(stack)-remaining+3)/4);
    end loop;
    perform pg_advisory_xact_lock(hashtextextended('errors:' || coalesce(u::text,'anon'), 0));
    select * into prior from public.client_errors e
        where e.user_id is not distinct from u and e.idempotency_key="idempotencyKey";
    if found then
        if (prior.client_version,prior.scene,prior.message,prior.stack)
            is distinct from ("clientVersion",scene,message,stack) then
            perform app.reject('IDEMPOTENCY_MISMATCH');
        end if;
        return '{}';
    end if;
    if (select count(*) from public.client_errors e
        where e.user_id is not distinct from u and e.created_at > now()-interval '1 minute') >= 20 then
        raise exception 'RATE_LIMITED' using detail='{"retryAfterSeconds":60}';
    end if;
    insert into public.client_errors(user_id,client_version,scene,message,stack,idempotency_key)
        values (u,"clientVersion",scene,message,stack,"idempotencyKey");
    return '{}';
end;
$$;

revoke execute on function public.log_pilot_event(text,jsonb,uuid),
    public.log_client_error(text,text,text,text,uuid) from public, anon, authenticated;
grant execute on function public.log_pilot_event(text,jsonb,uuid) to authenticated;
grant execute on function public.log_client_error(text,text,text,text,uuid) to anon, authenticated;
