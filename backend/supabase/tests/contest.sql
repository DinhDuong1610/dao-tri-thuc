begin;
create extension if not exists pgtap with schema extensions;
set local search_path=public,extensions;
select no_plan();
select ok(exists(select from cron.job where jobname='dtt-contest-tick' and active
    and schedule='* * * * *' and command='select app.contest_tick()'),'cron runs once per minute');
create function pg_temp.uid(label text) returns uuid language sql immutable as $$
    select case when length(label)=1 then lpad(to_hex(ascii(label)),32,'0')::uuid else md5(label)::uuid end
$$;
create function pg_temp.login(label text) returns void language sql as $$
    select set_config('request.jwt.claim.sub',pg_temp.uid(label)::text,true)
$$;
insert into auth.users(id) select pg_temp.uid(n) from unnest(array['teacher','other','outsider']) n;
insert into teachers(id,display_name) values(pg_temp.uid('teacher'),'Teacher'),(pg_temp.uid('other'),'Other');
insert into classes(id,teacher_id,name,slug) values
    (pg_temp.uid('class'),pg_temp.uid('teacher'),'Class','class'),(pg_temp.uid('foreign'),pg_temp.uid('other'),'B','b');
insert into regions(class_id,name) values(pg_temp.uid('class'),'Class');
insert into students(id,class_id,username,display_name,region_slot)
    values(pg_temp.uid('outsider'),pg_temp.uid('foreign'),'outsider','Outsider',1);
insert into question_sets(id,code,title,subject,grade,reward_scope_id,created_by)
    values(pg_temp.uid('set'),'set','Set','python',7,'scope',pg_temp.uid('teacher'));
insert into set_versions(id,set_id,version_no,content_hash,pass_threshold,wave_group_sizes,
    approved_by,approved_at,imported_by,mandatory_requirement_ids)
    values(pg_temp.uid('version'),pg_temp.uid('set'),1,repeat('a',64),2,'{1,1,1}','Test',now(),pg_temp.uid('teacher'),'{r1}');
insert into requirements(id,set_version_id,code,title,wave_group,ord,is_mandatory)
    select pg_temp.uid('r'||n),pg_temp.uid('version'),'r'||n,'Test',n,n,n=1 from generate_series(1,3) n;

create function pg_temp.contests_test() returns setof text language plpgsql as $$
declare
    vectors jsonb:=$contest${
  "schemaVersion": 1,
  "configVersion": "0.1.0",
  "combatConfigVersion": "1.1.0",
  "economyConfigVersion": "0.1.0",
  "baseHp": 60,
  "hpFormula": "floor(internalHp * 10 / baseHp)",
  "order": "score DESC, name UTF-16 ordinal ASC, studentId UTF-16 ordinal ASC",
  "requirements": ["r1", "r2", "r3"],
  "mandatory": ["r1"],
  "passThreshold": 2,
  "waveCount": 3,
  "cases": [
    {
      "id": "timeout",
      "durationMinutes": 5,
      "openedAtUnixMs": 1000,
      "closedAtUnixMs": 301000,
      "attempts": [
        {"studentId":"b","name":"Ánh","outcomes":["FirstTry","AfterRetry","NotMet"],"confirmedWaveHp":[60,59,54],"expectedScore":45,"passed":true,"won":true},
        {"studentId":"a","name":"Z","outcomes":["FirstTry","AfterRetry","NotMet"],"confirmedWaveHp":[59,59,59],"expectedScore":45,"passed":true,"won":true},
        {"studentId":"d","name":"An","outcomes":["FirstTry","AfterRetry"],"confirmedWaveHp":[35],"expectedScore":21,"passed":true,"won":false},
        {"studentId":"c","name":"An","outcomes":["FirstTry","AfterRetry"],"confirmedWaveHp":[30,30],"expectedScore":21,"passed":true,"won":false},
        {"studentId":"e","name":"Em","outcomes":[],"confirmedWaveHp":[],"expectedScore":10,"passed":false,"won":false},
        {"studentId":"f","name":"F","outcomes":["NotMet"],"confirmedWaveHp":[0],"expectedScore":0,"passed":false,"won":false}
      ],
      "expected": [
        {"studentId":"a","rank":1,"materials":30,"tier":"gold"},
        {"studentId":"b","rank":1,"materials":30,"tier":"gold"},
        {"studentId":"c","rank":3,"materials":10,"tier":"bronze"},
        {"studentId":"d","rank":3,"materials":10,"tier":"bronze"},
        {"studentId":"e","rank":5,"materials":0,"tier":null},
        {"studentId":"f","rank":6,"materials":0,"tier":null}
      ],
      "absent": ["g"]
    },
    {
      "id": "manual",
      "durationMinutes": 45,
      "openedAtUnixMs": 500,
      "closedAtUnixMs": 90000,
      "attempts": [
        {"studentId":"x","name":"X","outcomes":["NotMet","FirstTry","AfterRetry"],"confirmedWaveHp":[60,40,1],"expectedScore":36,"passed":false,"won":true},
        {"studentId":"y","name":"Y","outcomes":["FirstTry","FirstTry"],"confirmedWaveHp":[0],"expectedScore":20,"passed":true,"won":false},
        {"studentId":"z","name":"Z","outcomes":["NotMet"],"confirmedWaveHp":[5],"expectedScore":0,"passed":false,"won":false}
      ],
      "expected": [
        {"studentId":"x","rank":1,"materials":30,"tier":"gold"},
        {"studentId":"y","rank":2,"materials":20,"tier":"silver"},
        {"studentId":"z","rank":3,"materials":0,"tier":null}
      ],
      "absent": ["w"]
    }
  ]
}$contest$;
    t jsonb; a jsonb; e jsonb; req jsonb; resp jsonb; board jsonb; row_data jsonb; job uuid; target uuid;
    who text; absent text; u uuid; aid uuid; slot int:=0; idx int; hp int; won boolean; passed boolean;
    start_time timestamptz; end_time timestamptz; expected_time timestamptz; item jsonb;
begin
    for t in select * from jsonb_array_elements(vectors->'cases') loop
        job:=pg_temp.uid('job'||(t->>'id')); target:=pg_temp.uid(t->>'id');
        start_time:=to_timestamp((t->>'openedAtUnixMs')::numeric/1000);
        end_time:=to_timestamp((t->>'closedAtUnixMs')::numeric/1000);
        expected_time:=start_time+make_interval(mins=>(t->>'durationMinutes')::int);
        insert into assignments(id,class_id,set_version_id,kind,title,created_by)
            values(job,pg_temp.uid('class'),pg_temp.uid('version'),'contest','Test',pg_temp.uid('teacher'));
        insert into contests(id,assignment_id,state,duration_minutes)
            values(target,job,'scheduled',(t->>'durationMinutes')::int);
        req:=jsonb_build_object('contestId',target,'idempotencyKey',gen_random_uuid());
        perform pg_temp.login('other');
        return next throws_ok(format('select contest_open(%L)',req),'P0001','FORBIDDEN','other teacher');
        perform pg_temp.login('teacher');
        resp:=contest_open(req);
        return next is(resp->>'state','open','scheduled to open');
        return next is(contest_open(req),resp,'replay open');
        return next is((resp->>'closesAt')::timestamptz-(resp->>'openedAt')::timestamptz,
            expected_time-start_time,'server duration');
        return next throws_ok(format('select contest_close(%L)',req),'P0001','IDEMPOTENCY_MISMATCH','key scoped to operation');
        for a in select * from jsonb_array_elements(t->'attempts') union all
            select jsonb_build_object('studentId',n,'name','Absent') from jsonb_array_elements_text(t->'absent') n
        loop
            who:=a->>'studentId'; u:=pg_temp.uid(who); slot:=slot+1;
            insert into auth.users(id) values(u);
            insert into students(id,class_id,username,display_name,region_slot)
                values(u,pg_temp.uid('class'),who,a->>'name',slot);
            insert into wallets(student_id) values(u);
            insert into islands(student_id) values(u);
            if not a?'outcomes' then continue; end if;
            aid:=gen_random_uuid();
            hp:=coalesce((a#>>'{confirmedWaveHp,-1}')::int,(vectors->>'baseHp')::int);
            won:=hp>0 and jsonb_array_length(a->'confirmedWaveHp')=(vectors->>'waveCount')::int;
            passed:=coalesce(a#>>'{outcomes,0}'<>'NotMet',false) and
                (select count(*) from jsonb_array_elements_text(a->'outcomes') o where o<>'NotMet')>=2;
            return next is(passed,(a->>'passed')::boolean,who||' threshold');
            return next is(won,(a->>'won')::boolean,who||' win');
            insert into attempts(id,student_id,assignment_id,mode,seed,config_version,layout_id,config_snapshot,
                buildings_snapshot,structures_snapshot,workshop_level,workshop_pct,starting_reinforcement,
                reinforcement,starting_town_hall_hp,base_hp,combat_outcome,learning_passed,state)
                values(aid,u,job,'contest',42,'1.2.0','standard','{}','[]','[]',0,0,6,6,(vectors->>'baseHp')::int,hp,
                    case when won then 'won' when hp=0 then 'lost' else 'pending' end,passed,
                    case when won or hp=0 then 'completed' else 'active' end);
            insert into requirement_results(attempt_id,requirement_id,outcome,reinforcement_granted)
                select aid,pg_temp.uid('r'||ord),case o when 'FirstTry' then 'first_try'
                    when 'AfterRetry' then 'after_retry' else 'not_met' end,0
                from jsonb_array_elements_text(a->'outcomes') with ordinality as outcomes(o,ord);
        end loop;
        absent:=t#>>'{absent,0}';
        perform pg_temp.login(absent);
        return next is(get_region_snapshot(0)#>>'{activeContest,myAttemptState}','none','absent');
        return next is(get_contest_board(target)->>'state','open','classmate board');
        return next throws_ok(format('select contest_close(%L)',req),'P0001','FORBIDDEN','student cannot close');
        perform pg_temp.login('outsider');
        return next throws_ok(format('select get_contest_board(%L)',target),'P0001','FORBIDDEN','foreign class');
        perform pg_temp.login('other');
        return next throws_ok(format('select contest_close(%L)',req),'P0001','FORBIDDEN','foreign teacher cannot close');
        perform pg_temp.login('teacher');
        if end_time>=expected_time then
            update contests set opened_at=start_time,closes_at=expected_time where id=target;
            return next is(get_contest_board(target)->>'state','closed','deadline before cron');
            perform pg_temp.login('outsider');
            perform app.contest_tick();
            return next is((select closed_at from contests where id=target),end_time,'timeout uses deadline');
            return next is((select closed_reason from contests where id=target),'timeout','automatic close');
        else
            req:=req||jsonb_build_object('idempotencyKey',gen_random_uuid());
            resp:=contest_close(req);
            return next is(contest_close(req),resp,'replay close');
            return next is((select closed_reason from contests where id=target),'teacher','manual close');
        end if;
        perform app.contest_tick();
        perform app.finalize_contest(target,false);
        perform pg_temp.login('teacher');
        return next throws_ok(format('select contest_open(%L)',req-'idempotencyKey'),'P0001','INVALID_STATE','no reopen');
        board:=get_contest_board(target);
        return next is(board->>'state','finalized','teacher board');
        return next is(jsonb_array_length(board->'rows'),jsonb_array_length(t->'expected'),'only participants');
        return next is((select count(*) from attempts where assignment_id=job and state='active'),0::bigint,'locked');
        idx:=0;
        for e in select * from jsonb_array_elements(t->'expected') loop
            who:=e->>'studentId'; u:=pg_temp.uid(who); row_data:=board->'rows'->idx; idx:=idx+1;
            select v into a from jsonb_array_elements(t->'attempts') v where v->>'studentId'=who;
            return next is(row_data->>'studentId',u::text,who||' order');
            return next is(row_data->'score',a->'expectedScore',who||' score');
            return next is(row_data->'rank',e->'rank',who||' rank');
            return next is(row_data->'badge',e->'tier',who||' badge');
            return next is((select balance from wallets where student_id=u),(e->>'materials')::int,who||' paid once');
            return next is((select count(*) from contest_rank_claims where student_id=u),
                case when (e->>'materials')::int>0 then 1 else 0 end::bigint,who||' rank claim');
            perform pg_temp.login(who);
            select v into item from jsonb_array_elements(get_missions()->'items') v where v->>'assignmentId'=job::text;
            return next is(item#>'{contest,makeupAvailable}','false'::jsonb,who||' no second turn');
        end loop;
        perform pg_temp.login(absent);
        select v into item from jsonb_array_elements(get_missions()->'items') v where v->>'assignmentId'=job::text;
        return next is(item#>'{contest,makeupAvailable}','true'::jsonb,'absent can make up');
        return next is(get_wallet(1)->>'balance','0','no rank bonus for absence');
        return next is(game_command(pg_temp.uid(absent),'attempt-start',jsonb_build_object(
            'assignmentId',job,'idempotencyKey',gen_random_uuid()))#>>'{context,played}','false','EF can start makeup');
    end loop;
end;
$$;
select * from pg_temp.contests_test();
select is((select count(*) from activity_events where kind='badge_awarded'),6::bigint,'one event per badge');
select * from finish();
rollback;
