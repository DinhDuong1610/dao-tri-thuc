begin;
create extension if not exists pgtap with schema extensions;
set local search_path=public,extensions;
select no_plan();

create function pg_temp.uid(label text) returns uuid language sql immutable as $$select md5(label)::uuid$$;
create function pg_temp.login(label text) returns void language sql as $$
    select set_config('request.jwt.claim.sub',coalesce(pg_temp.uid(label)::text,''),true)
$$;
insert into auth.users(id) select pg_temp.uid(n) from unnest(array['teacher','one','two']) n;
insert into teachers(id,display_name) values(pg_temp.uid('teacher'),'Teacher');
insert into classes(id,teacher_id,name,slug) values(pg_temp.uid('class'),pg_temp.uid('teacher'),'A','telemetry');
insert into students(id,class_id,username,display_name,region_slot)
    values(pg_temp.uid('one'),pg_temp.uid('class'),'one','One',1),
          (pg_temp.uid('two'),pg_temp.uid('class'),'two','Two',2);

create function pg_temp.start_event() returns jsonb language sql as $$
    select public.log_pilot_event('session_start','{"sessionId":"00000000-0000-4000-8000-000000000001"}',
        '00000000-0000-4000-8000-000000000002')
$$;
create function pg_temp.log_error() returns jsonb language sql as $$
    select public.log_client_error('1','Region','NETWORK',repeat('đ',5000),'00000000-0000-4000-8000-000000000002')
$$;
set local role anon;
select throws_ok('select pg_temp.start_event()','42501',null,'anonymous pilot denied');
select is(pg_temp.log_error(),'{}'::jsonb,'anonymous error');
select is(pg_temp.log_error(),'{}'::jsonb,'anonymous replay');
set local role authenticated;
select throws_ok('select pg_temp.start_event()','P0001','UNAUTHENTICATED','missing subject');
select pg_temp.login('teacher');
select throws_ok('select pg_temp.start_event()','P0001','FORBIDDEN','teacher denied');
select pg_temp.login('one');
select is(pg_temp.start_event(),'{}'::jsonb,'student start');
select is(pg_temp.start_event(),'{}'::jsonb,'replay');
select is(pg_temp.log_error(),'{}'::jsonb,'student error');
select is(pg_temp.log_error(),'{}'::jsonb,'error replay');
select throws_ok($$select log_client_error('1','Region','OTHER','','00000000-0000-4000-8000-000000000002')$$,
    'P0001','IDEMPOTENCY_MISMATCH','changed error');
select throws_ok($$select log_pilot_event('reconnect','{"sessionId":"00000000-0000-4000-8000-000000000001"}',
    '00000000-0000-4000-8000-000000000002')$$,'P0001','IDEMPOTENCY_MISMATCH','changed event');
select is(log_pilot_event(k,jsonb_build_object(f,gen_random_uuid()) || extra,gen_random_uuid()),
    '{}'::jsonb,k)
from (values ('session_end','sessionId','{"durationSeconds":42}'::jsonb),
    ('attempt_start','attemptId','{}'),('attempt_end','attemptId','{}'),('reconnect','sessionId','{}'),
    ('mission_complete','assignmentId','{}'),('practice_return','assignmentId','{}')) v(k,f,extra);
select throws_ok(format('select log_pilot_event(%L,%L,gen_random_uuid())',k,p),
    'P0001','VALIDATION_FAILED',label)
from (values
    ('unknown','{}','unknown kind'),
    ('session_start','[]','not object'),
    ('session_start','{"sessionId":"answer"}','free text'),
    ('session_end','{"sessionId":"00000000-0000-4000-8000-000000000001","durationSeconds":-1}','negative'),
    ('mission_complete','{"assignmentId":"00000000-0000-4000-8000-000000000001","answer":1}','answer'),
    ('practice_return','{"attemptId":"00000000-0000-4000-8000-000000000001"}','wrong key'),
    ('session_start',jsonb_build_object('sessionId',repeat('đ',1025))::text,'oversize')
) v(k,p,label);
select throws_ok($$select log_pilot_event('reconnect',jsonb_build_object('sessionId',gen_random_uuid()),null)$$,
    'P0001','VALIDATION_FAILED','missing key');
reset role;
select is((select count(*) from pilot_events where student_id=pg_temp.uid('one')),7::bigint,'one per key');
select is((select count(*) from client_errors where user_id is null),1::bigint,'anon dedup');
select is((select count(*) from client_errors where user_id=pg_temp.uid('one')
    and octet_length(client_version||scene||message||stack)<=4096),1::bigint,'bounded UTF-8 error');
insert into pilot_events(student_id,kind) select pg_temp.uid('one'),'reconnect' from generate_series(1,53);
insert into client_errors(user_id,client_version,scene,message)
    select pg_temp.uid('one'),'1','Region','NETWORK' from generate_series(1,19);
set local role authenticated;
select throws_ok($$select log_pilot_event('reconnect',jsonb_build_object('sessionId',gen_random_uuid()),gen_random_uuid())$$,
    'P0001','RATE_LIMITED','pilot quota');
select throws_ok($$select log_client_error('1','Region','NETWORK','')$$,'P0001','RATE_LIMITED','error quota');
select is(pg_temp.start_event(),'{}'::jsonb,'replay at quota');
select is(pg_temp.log_error(),'{}'::jsonb,'error replay at quota');
select pg_temp.login('two');
select is(pg_temp.start_event(),'{}'::jsonb,'independent quota and key');
reset role;
select is((select count(*) from pilot_events where student_id=pg_temp.uid('two')),1::bigint,'owner from JWT');
update students set status='locked' where id=pg_temp.uid('two');
set local role authenticated;
select throws_ok('select pg_temp.start_event()','P0001','FORBIDDEN','locked student');
reset role;
select * from finish();
rollback;
