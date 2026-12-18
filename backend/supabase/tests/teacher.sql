begin;
create extension if not exists pgtap with schema extensions;
set local search_path=public,extensions;
select no_plan();

insert into auth.users(id) select md5(n)::uuid from unnest(array['owner','other','one','two']) n;
insert into teachers(id,display_name) values(md5('owner')::uuid,'Owner'),(md5('other')::uuid,'Other');
select set_config('request.jwt.claim.sub',md5('owner')::uuid::text,true);
create temp table fixture as select
    jsonb_build_object('name','Class','idempotencyKey',gen_random_uuid()) class_input,
    jsonb_build_object('idempotencyKey',gen_random_uuid(),'digest',repeat('a',64),'file',
    '{"code":"demo","rewardScopeId":"scope","subject":"python","grade":7,"title":"Demo","version":1,
      "passThreshold":1,"mandatoryRequirementCodes":["r"],"waveGroupSizes":[1],"status":"synthetic",
      "requirements":[{"code":"r","title":"R","waveGroup":1,"order":1,"questions":[
      {"role":"original","code":"q","prompt":"Q","kind":"trueFalse","correctAnswer":true,"explanation":"E"}]}]}'::jsonb) payload;
grant select on fixture to authenticated,service_role;
set local role service_role;
create temp table imported as select teacher_import(md5('owner')::uuid,payload) result from fixture;
grant select on imported to authenticated;
select ok(result @> '{"created":true,"warnings":["SYNTHETIC_SET"]}', 'warn on synthetic') from imported;
select is(teacher_import(md5('owner')::uuid,payload),result,'same key replays original result') from fixture,imported;
select ok(teacher_import(md5('owner')::uuid,payload||jsonb_build_object('idempotencyKey',gen_random_uuid()))
    @> '{"created":false}', 'same content and new key reuses version') from fixture;
select throws_ok($$select teacher_import(md5('owner')::uuid,payload||jsonb_build_object('digest',repeat('b',64)))
    from fixture$$,'P0001','IDEMPOTENCY_MISMATCH','key cannot change payload');
select throws_ok($$select teacher_import(md5('owner')::uuid,jsonb_set(payload,'{file,title}','"Different"')||
    jsonb_build_object('idempotencyKey',gen_random_uuid(),'digest',repeat('b',64))) from fixture$$,
    'P0001','VERSION_CONFLICT','changed version content rejected');
select throws_ok($$select teacher_import(md5('other')::uuid,payload) from fixture$$,'P0001','FORBIDDEN','cannot reuse foreign set');
select throws_ok($$select teacher_import(md5('one')::uuid,payload) from fixture$$,'P0001','FORBIDDEN','no teacher profile');
reset role;
set local role authenticated;
create temp table room as select create_class(class_input) result from fixture;
select is(create_class(class_input),result,'class creation replay') from room,fixture;
select ok(get_sets()#>'{0,versions,0}' @> '{"synthetic":true,"requirementCount":1,"questionCount":1,"code":"demo"}',
    'version summary without answers');
select ok(get_sets()::text not like '%correctAnswer%','no keys');
create temp table work as select create_assignment(jsonb_build_object('classId',room.result->>'classId',
    'setVersionId',imported.result->>'setVersionId','title','Quiz','kind','contest','contestDurationMinutes',15,
    'idempotencyKey',gen_random_uuid())) result from room,imported;
reset role;
insert into students(id,class_id,username,display_name,region_slot)
    select md5(n)::uuid,(result->>'classId')::uuid,n,n,i from room cross join (values ('one',1),('two',2)) s(n,i);
insert into islands(student_id,name) values(md5('one')::uuid,'Island');
insert into wallets(student_id,balance) values(md5('one')::uuid,10);
insert into ledger_entries(user_id,delta,balance_after,kind,ref,idempotency_key)
    values(md5('one')::uuid,10,10,'practice','{}',gen_random_uuid());
insert into attempts(id,student_id,assignment_id,mode,state,seed,config_version,layout_id,config_snapshot,buildings_snapshot,
    structures_snapshot,workshop_level,workshop_pct,starting_reinforcement,reinforcement,starting_town_hall_hp,base_hp,learning_passed)
    select md5('run')::uuid,md5('one')::uuid,(result->>'assignmentId')::uuid,'contest','completed',1,'1','standard',
        '{}','[]','[]',0,0,0,0,10,10,true from work;
insert into requirement_results(attempt_id,requirement_id,outcome,reinforcement_granted)
    select md5('run')::uuid,r.id,'first_try',1 from requirements r,imported where r.set_version_id=(result->>'setVersionId')::uuid;
set local role authenticated;
select is(jsonb_array_length(get_my_classes()),1,'owner sees class');
select ok(get_class((result->>'classId')::uuid) @> '{"studentCount":2,"maxStudents":16}','class summary') from room;
select ok(get_class_students((result->>'classId')::uuid)->0 @> '{"islandName":"Island"}' and
    get_class_students((result->>'classId')::uuid)::text not ilike '%pin%','roster without PIN') from room;
select ok(get_class_assignments((result->>'classId')::uuid)->0 @> '{"submittedCount":1,"contestState":"scheduled"}',
    'progress counts distinct students') from room;
select ok(get_class_rewards((result->>'classId')::uuid)->0 @> '{"amount":10,"source":"practice"}','reward events') from room;
select ok(get_contest((result->>'contestId')::uuid)->'counts' @> '{"submitted":1,"notStarted":1,"inProgress":0}',
    'contest counts') from work;
select ok(report_assignment((result->>'assignmentId')::uuid) @>
    '{"notAttemptedCount":1,"requirements":[{"firstTryPct":100,"notMetPct":0,"notAttemptedCount":1}]}',
    'denominator excludes students without results') from work;

create temp table calls as select format('select %I(%L::uuid)',n,room.result->>'classId') stmt
    from room,unnest(array['get_class','get_class_students','get_class_assignments','get_class_rewards']) n
    union all select format('select get_contest(%L::uuid)',result->>'contestId') from work
    union all select format('select report_assignment(%L::uuid)',result->>'assignmentId') from work;
grant select on calls to anon;
select set_config('request.jwt.claim.sub',md5('other')::uuid::text,true);
select throws_ok(stmt,'P0001','FORBIDDEN','other teacher: '||stmt) from calls;
select is(get_sets(),'[]'::jsonb,'foreign content hidden');
select is(get_my_classes(),'[]'::jsonb,'foreign classes hidden');
select set_config('request.jwt.claim.sub',md5('one')::uuid::text,true);
select throws_ok(stmt,'P0001','FORBIDDEN','student: '||stmt) from calls;
select throws_ok('select get_sets()','P0001','FORBIDDEN','student: sets');
select throws_ok('select get_my_classes()','P0001','FORBIDDEN','student: classes');
select throws_ok('select teacher_import(null,null)','42501',null,'authenticated cannot call import directly');
reset role;
set local role anon;
select throws_ok(stmt,'42501',null,'anon: '||stmt) from calls;
select throws_ok('select get_sets()','42501',null,'anon: sets');
select throws_ok('select get_my_classes()','42501',null,'anon: classes');
select throws_ok('select teacher_import(null,null)','42501',null,'anon: import');
reset role;
select * from finish();
rollback;
