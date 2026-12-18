begin;
create extension if not exists pgtap with schema extensions;
set local search_path = public, extensions;
select no_plan();

-- All UUIDs and fixtures are synthetic. The target rows belong to class A.
create function pg_temp.uid(label text) returns uuid language sql immutable as $$
    select md5(label)::uuid
$$;
insert into auth.users(id)
select pg_temp.uid(label) from unnest(array['teacher','other_teacher','owner','peer','outsider']) as u(label);
insert into teachers(id,display_name) values
    (pg_temp.uid('teacher'),'Teacher A'), (pg_temp.uid('other_teacher'),'Teacher B');
insert into classes(id,teacher_id,name,slug) values
    (pg_temp.uid('A'),pg_temp.uid('teacher'),'A','a'),
    (pg_temp.uid('B'),pg_temp.uid('other_teacher'),'B','b');
insert into regions(class_id,name) values (pg_temp.uid('A'),'A');
insert into students(id,class_id,username,display_name,region_slot) values
    (pg_temp.uid('owner'),pg_temp.uid('A'),'owner','Student A',1),
    (pg_temp.uid('peer'),pg_temp.uid('A'),'peer','Peer A',2),
    (pg_temp.uid('outsider'),pg_temp.uid('B'),'outsider','Student B',1);
insert into islands(id,student_id) values (pg_temp.uid('island'),pg_temp.uid('owner'));
insert into buildings(island_id,type,level,cell_x,cell_y,invested)
values (pg_temp.uid('island'),'workshop',1,4,1,60);
insert into question_sets(id,code,title,subject,grade,reward_scope_id,created_by)
values (pg_temp.uid('set'),'set','Set','python',7,'scope',pg_temp.uid('teacher'));
insert into set_versions(id,set_id,version_no,content_hash,pass_threshold,wave_group_sizes,
                         approved_by,approved_at,imported_by)
values (pg_temp.uid('version'),pg_temp.uid('set'),1,repeat('a',64),1,'{1,1,1}','Test',now(),pg_temp.uid('teacher'));
insert into requirements(id,set_version_id,code,title,wave_group,ord)
values (pg_temp.uid('req'),pg_temp.uid('version'),'r','Test',1,1);
insert into question_versions(id,requirement_id,code,role,variant_ord,kind,prompt,explanation)
values (pg_temp.uid('q'),pg_temp.uid('req'),'q','original',0,'trueFalse','Test','Test');
insert into question_keys values (pg_temp.uid('q'),'{"correctAnswer":true}','True');
insert into assignments(id,class_id,set_version_id,kind,title,created_by)
values (pg_temp.uid('assignment'),pg_temp.uid('A'),pg_temp.uid('version'),'contest','Test',pg_temp.uid('teacher'));
insert into contests(id,assignment_id,duration_minutes)
values (pg_temp.uid('contest'),pg_temp.uid('assignment'),15);
insert into attempts(id,student_id,assignment_id,mode,seed,config_version,layout_id,config_snapshot,
                     buildings_snapshot,structures_snapshot,workshop_level,workshop_pct,
                     starting_reinforcement,reinforcement,starting_town_hall_hp,base_hp)
values (pg_temp.uid('attempt'),pg_temp.uid('owner'),pg_temp.uid('assignment'),'contest',3160741461,
        '1.2.0','standard','{}','[]','[]',0,0,6,1,60,48);
insert into attempt_questions(attempt_id,requirement_id,question_version_id,served_role)
values (pg_temp.uid('attempt'),pg_temp.uid('req'),pg_temp.uid('q'),'original');
insert into answer_submissions(attempt_id,question_version_id,requirement_id,answer,is_correct)
values (pg_temp.uid('attempt'),pg_temp.uid('q'),pg_temp.uid('req'),'{"value":true}',true);
insert into requirement_results(attempt_id,requirement_id,outcome,reinforcement_granted)
values (pg_temp.uid('attempt'),pg_temp.uid('req'),'first_try',6);
insert into wave_deployments(attempt_id,wave,reinforcement) values (pg_temp.uid('attempt'),1,12);
insert into combat_commands(attempt_id,seq,wave,kind,slot_id,tower_type,cost)
values (pg_temp.uid('attempt'),1,1,'placeTower',1,'bolt_tower',3);
insert into wave_checkpoints(attempt_id,wave,town_hall_hp_before,town_hall_hp_after,enemy_kills_by_type,
                             robots_alive_by_squad,lowest_structure_hp,ticks,sim_hash)
values (pg_temp.uid('attempt'),1,60,48,'{"normal":16,"fast":4,"tank":0,"flyer":0,"breaker":0}',
        '{}','{"wall-0-1":45}',1624,repeat('b',64));
insert into wallets(student_id,balance) values (pg_temp.uid('owner'),120);
insert into ledger_entries(user_id,delta,balance_after,kind,ref,idempotency_key)
select pg_temp.uid('owner'),d,b,k,'{}',pg_temp.uid(k)
from (values (80,80,'learning_first'),(10,90,'practice'),(30,120,'contest_rank')) as v(d,b,k);
insert into reward_claims(student_id,reward_scope_id,condition,attempt_id,ledger_entry_id)
select user_id,'scope','learning',pg_temp.uid('attempt'),id from ledger_entries where kind='learning_first';
insert into practice_claims select user_id,current_date,1,pg_temp.uid('attempt'),id
from ledger_entries where kind='practice';
insert into contest_rank_claims select user_id,pg_temp.uid('contest'),1,id from ledger_entries where kind='contest_rank';
insert into badges(student_id,contest_id,tier) values (pg_temp.uid('owner'),pg_temp.uid('contest'),'gold');
insert into activity_events(class_id,student_id,kind) values (pg_temp.uid('A'),pg_temp.uid('owner'),'badge_awarded');
insert into command_log(user_id,idempotency_key,endpoint,request_hash,response)
values (pg_temp.uid('owner'),pg_temp.uid('command'),'wave-start','test','{}');
insert into audit_log(class_id,actor_id,action,target) values (pg_temp.uid('A'),pg_temp.uid('teacher'),'test','{}');
insert into client_errors(user_id,client_version,scene,message) values (pg_temp.uid('owner'),'test','test','test');
insert into pilot_events(student_id,kind) values (pg_temp.uid('owner'),'session_start');
update app_config set value='{"islandLevelThresholds":[0,50,100]}' where key='island.catalog';

-- Each role actually queries each relation. A denied grant and a filtered row
-- are distinct outcomes. Scope predicates isolate the target from other fixtures.
create temp table matrix (
    relation text primary key, audience text, predicate text default 'true', expected int default 1
);
insert into matrix(relation,audience,predicate) values
    ('teachers','teacher','id = pg_temp.uid(''teacher'')'),
    ('classes','class','id = pg_temp.uid(''A'')'),
    ('students','private','id = pg_temp.uid(''owner'')');
insert into matrix(relation,audience) values
    ('regions','class'),('islands','private'),('buildings','private'),
    ('question_sets','teacher'),('set_versions','teacher'),('requirements','teacher'),
    ('question_versions','teacher'),('question_keys','server'),('assignments','class'),('contests','class'),
    ('attempts','private'),('attempt_questions','private'),('answer_submissions','private'),
    ('requirement_results','private'),('wave_deployments','private'),('combat_commands','private'),
    ('wave_checkpoints','private'),('wallets','private'),('ledger_entries','private'),
    ('reward_claims','private'),('practice_claims','private'),('contest_rank_claims','private'),
    ('badges','private'),('activity_events','class'),('command_log','server'),('audit_log','teacher'),
    ('client_errors','server'),('pilot_events','server'),('app_config','server'),
    ('v_region_islands','class'),('v_region_buildings','class'),('v_contest_board','class');
update matrix set expected = 3 where relation = 'ledger_entries';
-- 20261218001800_app_config seeds config_version next to island.catalog.
update matrix set expected = 2 where relation = 'app_config';
grant select on matrix to anon, authenticated, service_role;

select ok(c.relrowsecurity, m.relation || ' enables RLS')
from matrix m join pg_class c on c.oid = ('public.' || m.relation)::regclass where c.relkind = 'r';
select ok('security_invoker=true' = any(c.reloptions), m.relation || ' uses invoker permissions')
from matrix m join pg_class c on c.oid = ('public.' || m.relation)::regclass where c.relkind = 'v';

create function pg_temp.check_access(viewer text) returns setof text language plpgsql security invoker as $$
declare
    m record;
    actual int;
    wanted int;
begin
    perform set_config('request.jwt.claim.sub',case when viewer in ('anon','server') then ''
        else pg_temp.uid(viewer)::text end,true);
    for m in select * from pg_temp.matrix order by relation loop
        wanted := case
            when viewer = 'server' and m.relation like 'v_%' then 0
            when viewer = 'server' then m.expected
            when viewer = 'anon' or m.audience = 'server' then -1
            when viewer = 'teacher' or (viewer = 'owner' and m.audience = 'private')
                or (viewer in ('owner','peer') and m.audience = 'class') then m.expected
            else 0 end;
        begin
            execute format('select count(*) from public.%I where %s',m.relation,m.predicate) into actual;
        exception when insufficient_privilege then actual := -1;
        end;
        return next is(actual,wanted,viewer || ' reads ' || m.relation);
        if viewer <> 'server' then
            return next ok(not has_table_privilege(current_user,'public.' || m.relation,
                'INSERT,UPDATE,DELETE,TRUNCATE'),viewer || ' cannot write ' || m.relation);
        end if;
    end loop;
end;
$$;

set local role service_role;
select * from pg_temp.check_access('server');
select throws_ok('delete from ledger_entries','42501',null,'ledger is append-only');
set local role anon;
select * from pg_temp.check_access('anon');
set local role authenticated;
select * from pg_temp.check_access('owner');
select throws_ok('select answer from question_keys','42501',null,'student cannot read keys');
select throws_ok('select flags from attempts','42501',null,'attempt flags hidden');
select throws_ok('select flags from wave_checkpoints','42501',null,'checkpoint flags hidden');
select throws_ok('update wallets set balance=999','42501',null,'owner cannot credit wallet');
select * from pg_temp.check_access('peer');
select is((select island_level from v_region_islands),2,'peer sees public island level');
select is((select score from v_contest_board),18::bigint,'contest HP normalized to ten points');
select * from pg_temp.check_access('outsider');
select * from pg_temp.check_access('teacher');
select * from pg_temp.check_access('other_teacher');
reset role;

select throws_ok('update wallets set balance=-1','23514',null,'negative wallet');
select throws_ok('update attempts set reinforcement=-1','23514',null,'negative reinforcement');
select throws_ok('update buildings set repair_cost=-1','23514',null,'negative repair');
select throws_ok('update wave_checkpoints set town_hall_hp_after=61','23514',null,'HP cannot increase');
select throws_ok($$update wave_checkpoints set enemy_kills_by_type='{"normal":-1}'$$,
    '23514',null,'negative kills');
select throws_ok($$update wave_checkpoints set robots_alive_by_squad='{"1":0.5}'$$,
    '23514',null,'fractional robots');
select throws_ok($$update wave_checkpoints set lowest_structure_hp='{"wall":"1"}'$$,
    '23514',null,'non-numeric structure HP');
select lives_ok($$insert into wave_deployments(attempt_id,wave,reinforcement)
    values (pg_temp.uid('attempt'),2,0)$$,'empty deployment recorded independently');
select lives_ok($$insert into combat_commands(attempt_id,seq,wave,kind,slot_id,squad_id,squad_type,rally_point_id,cost)
    values (pg_temp.uid('attempt'),2,1,'upgradeTower',1,null,null,null,3),
           (pg_temp.uid('attempt'),3,1,'buySquad',null,1,'guard_squad',null,3),
           (pg_temp.uid('attempt'),4,1,'setRally',null,1,null,3,0)$$,'remaining v2 commands');
select throws_ok('update combat_commands set squad_id=1','23514',null,'tower cannot take squad fields');
select throws_ok('update set_versions set pass_threshold=2','55000',null,'version immutable');
select throws_ok($$insert into ledger_entries(user_id,delta,balance_after,kind,ref,idempotency_key)
    values (pg_temp.uid('owner'),-1,-1,'build','{}',gen_random_uuid())$$,'23514',null,'negative ledger balance');
select throws_ok($$insert into ledger_entries(user_id,delta,balance_after,kind,ref,idempotency_key)
    select user_id,delta,balance_after,kind,ref,idempotency_key from ledger_entries limit 1$$,
    '23505',null,'duplicate ledger key');
select throws_ok('insert into command_log select * from command_log','23505',null,'duplicate request');
select throws_ok($$insert into reward_claims(student_id,reward_scope_id,condition,attempt_id,ledger_entry_id)
    select user_id,'scope','learning',pg_temp.uid('attempt'),id from ledger_entries where kind='practice'$$,
    '23505',null,'same learning scope with a different ledger entry');
-- The second teacher gets access only to the assigned version, never its keys.
insert into assignments(class_id,set_version_id,kind,title,created_by)
values (pg_temp.uid('B'),pg_temp.uid('version'),'mission','Shared',pg_temp.uid('other_teacher'));
set local role authenticated;
set local request.jwt.claim.sub = '';
do $$ begin perform set_config('request.jwt.claim.sub',pg_temp.uid('other_teacher')::text,true); end $$;
select is((select count(*) from question_versions),1::bigint,'teacher sees assigned content imported by a colleague');
select throws_ok('select answer from question_keys','42501',null,'assignment never grants key access');
reset role;
select * from finish();
rollback;
