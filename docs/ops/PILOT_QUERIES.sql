-- T-704. Chạy với quyền vận hành. Chỉ xuất số liệu tổng hợp.
-- Tuần bắt đầu thứ Hai theo múi giờ lớp hiện tại, tính theo lúc máy chủ nhận.
-- Phiên qua tuần tính vào tuần bắt đầu. Phiên thiếu kết thúc không có thời lượng.
with events as (
    select c.id as class_id, e.student_id, e.kind, e.payload,
        date_trunc('week', e.created_at at time zone c.timezone)::date as week_start
    from public.pilot_events e
    join public.students s on s.id = e.student_id
    join public.classes c on c.id = s.class_id
), sessions as (
    select class_id, student_id, payload->>'sessionId' as session_id,
        min(week_start) filter (where kind = 'session_start') as week_start,
        max((payload->>'durationSeconds')::bigint) filter (
            where kind = 'session_end' and payload->>'durationSeconds' ~ '^[0-9]{1,8}$'
        ) as seconds
    from events
    where kind in ('session_start','session_end') and payload->>'sessionId' is not null
    group by class_id, student_id, payload->>'sessionId'
), weekly_sessions as (
    select class_id, week_start, count(*) as sessions, count(seconds) as timed_sessions,
        sum(seconds) as total_seconds, round(avg(seconds), 1) as mean_seconds
    from sessions where week_start is not null
    group by class_id, week_start
), weekly_activity as (
    select class_id, week_start,
        count(distinct (student_id, payload->>'assignmentId')) filter (
            where kind = 'mission_complete') as missions_completed,
        count(distinct student_id) filter (where kind = 'mission_complete') as students_completed,
        count(*) filter (where kind = 'practice_return') as practice_returns,
        count(distinct student_id) filter (where kind = 'practice_return') as students_returned
    from events where kind in ('mission_complete','practice_return')
    group by class_id, week_start
)
select class_id, week_start, coalesce(sessions,0) as sessions, coalesce(timed_sessions,0) as timed_sessions,
    total_seconds, mean_seconds, coalesce(missions_completed,0) as missions_completed,
    coalesce(students_completed,0) as students_completed, coalesce(practice_returns,0) as practice_returns,
    coalesce(students_returned,0) as students_returned
from weekly_sessions full join weekly_activity using (class_id, week_start)
order by class_id, week_start;
