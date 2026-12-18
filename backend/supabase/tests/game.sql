begin;
create extension if not exists pgtap with schema extensions;
set local search_path = public,extensions;
select no_plan();

select ok(not has_function_privilege(role_name,fn,'execute'),role_name||' denied '||fn)
from unnest(array['anon','authenticated']) role_name cross join unnest(array[
    'public.game_audit(uuid)','public.game_login(text,uuid,boolean)','public.game_command(uuid,text,jsonb,text,jsonb)',
    'app.game_context(uuid,text,jsonb)','app.game_reward(uuid,uuid,uuid,jsonb,jsonb)']) fn;
select ok(not has_column_privilege('authenticated','attempts','game','select'),'projection is private');
set local role anon;
select throws_ok($$select public.game_login('test')$$,'42501',null,'anon cannot reserve login');
reset role;
set local role authenticated;
select throws_ok('select * from app.login_limits','42501',null,'login counters are private');
reset role;

create function pg_temp.uid(label text) returns uuid language sql immutable as $$select md5(label)::uuid$$;
insert into auth.users(id) select pg_temp.uid(n) from unnest(array['teacher','one','two']) n;
insert into teachers(id,display_name) values(pg_temp.uid('teacher'),'Teacher');
insert into classes(id,teacher_id,name,slug) values(pg_temp.uid('class'),pg_temp.uid('teacher'),'Class','class');
insert into regions(class_id,name) values(pg_temp.uid('class'),'Class');
insert into students(id,class_id,username,display_name,region_slot) values
    (pg_temp.uid('one'),pg_temp.uid('class'),'one','One',1),(pg_temp.uid('two'),pg_temp.uid('class'),'two','Two',2);
insert into wallets(student_id) values(pg_temp.uid('one')),(pg_temp.uid('two'));
insert into islands(id,student_id) values(pg_temp.uid('island'),pg_temp.uid('one'));
insert into question_sets(id,code,title,subject,grade,reward_scope_id,created_by)
    values(pg_temp.uid('set'),'set','Set','python',7,'scope',pg_temp.uid('teacher'));
insert into set_versions(id,set_id,version_no,content_hash,pass_threshold,wave_group_sizes,approved_by,approved_at,imported_by)
    values(pg_temp.uid('version'),pg_temp.uid('set'),1,repeat('a',64),1,'{1}','Test',now(),pg_temp.uid('teacher'));
insert into requirements(id,set_version_id,code,title,wave_group,ord)
    values(pg_temp.uid('req'),pg_temp.uid('version'),'r','Test',1,1);
insert into question_versions(id,requirement_id,code,role,variant_ord,kind,prompt,explanation)
    values(pg_temp.uid('q'),pg_temp.uid('req'),'q','original',0,'trueFalse','Test','Test');
insert into question_keys values(pg_temp.uid('q'),'{"correctAnswer":true}','True');
insert into assignments(id,class_id,set_version_id,kind,title,created_by)
    values(pg_temp.uid('job'),pg_temp.uid('class'),pg_temp.uid('version'),'mission','Test',pg_temp.uid('teacher'));
insert into app_config values('login_max_failures','2',now());

create function pg_temp.exercise() returns setof text language plpgsql as $$
declare
    u uuid:=pg_temp.uid('one');
    aid uuid:=pg_temp.uid('attempt');
    q jsonb:=jsonb_build_object('questionVersionId',pg_temp.uid('q'),'requirementId',pg_temp.uid('req'),'role','original');
    req jsonb:=jsonb_build_object('assignmentId',pg_temp.uid('job'),'idempotencyKey',gen_random_uuid());
    projection jsonb:=jsonb_build_object('attemptId',aid,'seed',4294967295,'configVersion','1.2.0','mode','mission',
        'battle','{"buildings":[],"structures":[],"workshopLevel":0,"workshopPct":0}'::jsonb,'baseHp',60);
    change_set jsonb;
    prep jsonb;
    result jsonb;
begin
    prep:=game_login('one');
    return next is(prep#>>'{profile,email}','one@class.dtt.invalid','internal email');
    return next is(game_login('one')->>'error','RATE_LIMITED','concurrent login blocked');
    return next is(game_login('one',(prep->>'lease')::uuid,false)->>'error','INVALID_CREDENTIALS','first failure');
    prep:=game_login('one');
    return next is(game_login('one',(prep->>'lease')::uuid,false)->>'error','ACCOUNT_LOCKED','configured lock threshold');
    return next is(game_login('one')->>'retryAfterSeconds','300','lock persists');
    prep:=game_login('missing');
    return next is(game_login('missing',(prep->>'lease')::uuid,false)->>'error','INVALID_CREDENTIALS','unknown name hidden');
    prep:=game_login('missing');
    return next is(game_login('missing',(prep->>'lease')::uuid,false)->>'error','ACCOUNT_LOCKED','unknown name gets same lock');
    prep:=game_command(u,'attempt-start',req);
    return next ok(not (prep::text like '%correctAnswer%'),'start does not load keys');
    change_set:=jsonb_build_object('game',projection,'config','{"layouts":[{"rallyPoints":[{"id":1}]}]}'::jsonb,'pending',q,
        'response','{"layoutId":"standard","reinforcement":6}'::jsonb);
    result:=game_command(u,'attempt-start',req,prep->>'version',change_set);
    return next is(result->'response',change_set->'response','commit start');
    return next is(game_command(u,'attempt-start',req),result,'replay original response');
    return next is(game_command(u,'attempt-start',req||'{"practice":true}')->>'error','IDEMPOTENCY_MISMATCH','changed request');
    req:=jsonb_build_object('attemptId',aid,'idempotencyKey',gen_random_uuid(),'questionVersionId',pg_temp.uid('q'));
    return next is(game_command(pg_temp.uid('two'),'answer-submit',req)->>'error','NOT_FOUND','foreign attempt');
    prep:=game_command(u,'answer-submit',req);
    return next is(prep#>>'{context,key,correctAnswer}','true','pending key only');
    projection:=projection||'{"phase":"deploying","currentWave":1,"funds":{"balance":8},"combatOutcome":"pending"}';
    change_set:=jsonb_build_object('game',projection,'passed',true,'submission',q||'{"answer":{"value":true}}',
        'response','{"correct":true,"requirementOutcome":"first_try","reinforcementGranted":2,
        "rewards":[{"kind":"learning_first","amount":80,"balanceAfter":80}]}'::jsonb);
    return next is(game_command(u,'answer-submit',req,'stale',change_set)->>'error','VERSION_CONFLICT','CAS refused');
    begin
        perform game_command(u,'answer-submit',req,prep->>'version',
            jsonb_set(change_set,'{response,rewards,0,balanceAfter}','999'));
        raise exception 'Expected reward rejection';
    exception when raise_exception then
        return next is(sqlerrm,'Invalid balance','reject inconsistent reward');
    end;
    return next is((select balance from wallets where student_id=u),0,'wallet rolled back');
    return next is((select count(*) from answer_submissions where attempt_id=aid),0::bigint,'submission rolled back');
    result:=game_command(u,'answer-submit',req,prep->>'version',change_set);
    return next is(game_command(u,'answer-submit',req,prep->>'version',change_set),result,'concurrent retry');
    return next is((select balance from wallets where student_id=u),80,'wallet credited once');
    return next is((select count(*) from reward_claims where student_id=u),1::bigint,'one claim');
    return next is((select count(*) from ledger_entries where user_id=u),1::bigint,'one ledger entry');
    return next is((select reinforcement_granted from requirement_results where attempt_id=aid),2,'one result');
    return next is((select phase from attempts where id=aid),'deploying','phase committed');
    return next is((select seed from attempts where id=aid),4294967295::bigint,'uint32 seed');
    req:=jsonb_build_object('attemptId',aid,'wave',1,'idempotencyKey',gen_random_uuid());
    prep:=game_command(u,'wave-start',req);
    projection:=projection||'{"phase":"wave_running","funds":{"balance":4}}';
    change_set:=jsonb_build_object('game',projection,'passed',true,
        'commands','[{"seq":1,"kind":"buySquad","squadType":"guard_squad","squadId":1,"cost":4},
            {"seq":2,"kind":"setRally","squadId":1,"rallyPointId":3,"cost":0}]'::jsonb,
        'response','{"deployment":{"reinforcement":8}}'::jsonb);
    result:=game_command(u,'wave-start',req,prep->>'version',change_set);
    return next is(game_command(u,'wave-start',req),result,'deployment retry');
    return next is((select count(*) from combat_commands where attempt_id=aid),2::bigint,'command log');
    return next is(game_audit(aid)->'waves','[]'::jsonb,'running wave excluded from audit');
    req:=jsonb_build_object('attemptId',aid,'wave',1,'idempotencyKey',gen_random_uuid(),'simHash',repeat('a',64),
        'ticks',100,'enemyKillsByType','{"normal":1}'::jsonb,'robotsAliveBySquad','{"1":3}'::jsonb,
        'lowestStructureHp','{}'::jsonb);
    prep:=game_command(u,'wave-checkpoint',req);
    projection:=projection||'{"phase":"result","baseHp":0,"combatOutcome":"lost"}';
    change_set:=jsonb_build_object('game',projection,'passed',true,'flags','["loss_without_damage"]'::jsonb,
        'response','{"rewards":[]}'::jsonb);
    perform game_command(u,'wave-checkpoint',req,prep->>'version',change_set);
    return next is(game_audit(aid)#>'{waves,0,commands}',
        '[{"type":"buySquad","squadTypeId":"guard_squad","squadId":1,"rallyPointId":1},
          {"type":"setRallyPoint","squadId":1,"rallyPointId":3}]'::jsonb,'audit command order and default rally');
    return next is(game_audit(aid)#>>'{waves,0,reported,won}','false','audit outcome');
    return next is((select flags[1] from wave_checkpoints where attempt_id=aid),'loss_without_damage','flags persisted');
    update attempts set last_write=now()-interval '13 hours' where id=aid;
    result:=game_command(u,'get-attempt-state',jsonb_build_object('attemptId',aid));
    return next is(result#>>'{context,status}','abandoned','inactive attempt expires');
    return next is((select balance from wallets where student_id=u),80,'expiry preserves earned rewards');
end;
$$;
set local role service_role;
select * from pg_temp.exercise();
reset role;
update students set locked_until=now()-interval '1 second' where username='one';
update app.login_limits set locked_until=now()-interval '1 second';
select ok(game_login('one',(game_login('one')->>'lease')::uuid,true)?'serverTime','login succeeds after expiry');
select is((select failed_logins from students where username='one'),0,'successful login clears failures');
select * from finish();
rollback;
