begin;
create extension if not exists pgtap with schema extensions;
set local search_path = public, extensions;
select no_plan();

select ok(not has_function_privilege('anon','public.account_command(uuid,text,jsonb,text,uuid)','execute'),'anon blocked');
select ok(not has_function_privilege('authenticated','public.account_command(uuid,text,jsonb,text,uuid)','execute'),'client blocked');
select ok(has_function_privilege('service_role','public.account_command(uuid,text,jsonb,text,uuid)','execute'),'server allowed');

insert into auth.users(id) values(md5('teacher')::uuid),(md5('other')::uuid);
insert into teachers(id,display_name) values(md5('teacher')::uuid,'Teacher'),(md5('other')::uuid,'Other');
insert into classes(id,name,slug,teacher_id) values(md5('class')::uuid,'Class','test503',md5('teacher')::uuid);
insert into regions(class_id,name) values(md5('class')::uuid,'Region');

create function pg_temp.run_account(op text, body jsonb, phase text default 'prepare', nonce uuid default null,
    actor text default 'teacher') returns jsonb language sql as $$
    select public.account_command(md5(actor)::uuid,'accounts-'||op,body,phase,nonce)
$$;
create temp table batch as select jsonb_build_object('classId',md5('class')::uuid,'idempotencyKey',gen_random_uuid(),
    'students','[{"displayName":"A One","base":"one.a"},{"displayName":"B Two","username":"one.a"}]'::jsonb) body;
select is(pg_temp.run_account('create',body,actor=>'other')->>'error','FORBIDDEN','wrong teacher') from batch;
create temp table prepared as select body,pg_temp.run_account('create',body) plan from batch;
select is(plan#>>'{accounts,0,email}','one.a2@test503.dtt.invalid','explicit username reserved first') from prepared;
select is(pg_temp.run_account('create',body)->>'error','RATE_LIMITED','concurrent retry') from batch;
select is(pg_temp.run_account('create',body||'{"changed":1}')->>'error','IDEMPOTENCY_MISMATCH','changed request') from batch;
insert into auth.users(id,email) select (a->>'studentId')::uuid,a->>'email'
    from prepared,jsonb_array_elements(plan->'accounts') a;
select ok(pg_temp.run_account('create',body,'finish',(plan->>'nonce')::uuid) ? 'response','finish') from prepared;
select is((select count(*)::int from wallets where balance=0),2,'wallets');
select is((select count(*)::int from buildings where is_starting),6,'starting buildings');
select is((select count(*)::int from islands),2,'islands');
select ok((pg_temp.run_account('create',body)#>'{response,0}') @> '{"pin":null,"alreadyCreated":true}'
    and not (pg_temp.run_account('create',body)#>'{response,0}') ? 'email','redacted replay') from batch;
select is(pg_temp.run_account('create',body||jsonb_build_object('idempotencyKey',gen_random_uuid()))->>'error',
    'USERNAME_TAKEN','duplicate') from batch;
select is(pg_temp.run_account('create',body||jsonb_build_object('idempotencyKey',gen_random_uuid(),
    'students',(select jsonb_agg(i) from generate_series(1,15) i)))->>'error','REGION_FULL','capacity') from batch;

create temp table target as select id,jsonb_build_object('studentId',id,'idempotencyKey',gen_random_uuid()) body
    from students where username='one.a';
select is(pg_temp.run_account('reset-pin',body,actor=>'other')->>'error','FORBIDDEN','cannot reset another class') from target;
update students set failed_logins=5,locked_until=now()+interval '5 min' where username='one.a';
insert into app.login_limits(name_hash,failures) values(sha256(convert_to('one.a','UTF8')),5);
create temp table resetting as select *,pg_temp.run_account('reset-pin',body) plan from target;
update auth.users u set raw_app_meta_data=jsonb_build_object('dtt_account_command',r.plan->>'nonce')
    from resetting r where u.id=r.id;
select ok(not exists(select from app.login_limits where name_hash=sha256(convert_to('one.a','UTF8')))
    and (select failed_logins=0 and locked_until is null from students where username='one.a'),'clear both counters');
select is(pg_temp.run_account('reset-pin',body)->'response','{"pin":null,"alreadyCreated":true}'::jsonb,'reset replay') from target;
insert into auth.sessions(id,user_id) select gen_random_uuid(),id from target;
create temp table locking as select id,pg_temp.run_account('set-status',jsonb_build_object(
    'studentId',id,'idempotencyKey',gen_random_uuid(),'status','locked')) plan from target;
update auth.users u set raw_app_meta_data=jsonb_build_object('dtt_account_command',r.plan->>'nonce')
    from locking r where u.id=r.id;
select is(status,'locked','locked by owner') from students where username='one.a';
select ok(not exists(select from auth.sessions where user_id in (select id from target)),'sessions revoked');
select is(game_login('one.a')->'profile','null'::jsonb,'disabled login has no profile');
create temp table unlocking as select id,pg_temp.run_account('set-status',jsonb_build_object(
    'studentId',id,'idempotencyKey',gen_random_uuid(),'status','active')) plan from target;
update auth.users u set raw_app_meta_data=jsonb_build_object('dtt_account_command',r.plan->>'nonce')
    from unlocking r where u.id=r.id;
select is(status,'active','unlocked by owner') from students where username='one.a';
select ok(not (raw_app_meta_data ? 'dtt_account_command'),'marker consumed') from auth.users where id in (select id from target);

create temp table partial as select jsonb_build_object('classId',md5('class')::uuid,'idempotencyKey',gen_random_uuid(),
    'students','[{"displayName":"New","base":"new"}]'::jsonb) body;
create temp table pending as select body,pg_temp.run_account('create',body) plan from partial;
insert into auth.users(id,email) select (plan#>>'{accounts,0,studentId}')::uuid,plan#>>'{accounts,0,email}' from pending;
select is(pg_temp.run_account('create',body,'abort',(plan->>'nonce')::uuid)#>>'{cleanup,0}',
    plan#>>'{accounts,0,studentId}','compensate only staged account') from pending;
select is(pg_temp.run_account('create',body)->>'expired',plan->>'nonce','resume interrupted cleanup') from pending;
select is(pg_temp.run_account('create',body,'finish',(plan->>'nonce')::uuid)->>'error',
    'VERSION_CONFLICT','cancelled batch cannot commit') from pending;
delete from auth.users where id in (select (plan#>>'{accounts,0,studentId}')::uuid from pending);
select is(pg_temp.run_account('create',body,'abort',(plan->>'nonce')::uuid)->'cleanup',
    '[]'::jsonb,'confirm cleanup') from pending;
-- Simulate a username won by a different request after Auth creation.
create temp table race as select jsonb_build_object('classId',md5('class')::uuid,'idempotencyKey',gen_random_uuid(),
    'students','[{"displayName":"First","base":"first"},{"displayName":"Second","base":"second"}]'::jsonb) body;
create temp table racing as select body,pg_temp.run_account('create',body) plan from race;
insert into auth.users(id,email) select (a->>'studentId')::uuid,a->>'email'
    from racing,jsonb_array_elements(plan->'accounts') a;
update students set username='second' where username='one.a';
select is(pg_temp.run_account('create',body,'finish',(plan->>'nonce')::uuid)->>'error',
    'USERNAME_TAKEN','conflict on second insert') from racing;
select ok(not exists(select from students where username='first') and (select count(*)=2 from wallets)
    and (select count(*)=2 from islands),'rollback first student and dependencies');
select * from finish();
rollback;
