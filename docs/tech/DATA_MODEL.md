# Mô hình dữ liệu — bản nháp v0.1

Trạng thái: **nháp 28/11/2026, CL-1 (T-011)**; CX-2 rà và chốt khi làm T-301a–c (ghi khác biệt vào báo cáo, CL-1 cập nhật file này). Luật: [GAME_RULES](../design/GAME_RULES.md). API: [API_CONTRACT](API_CONTRACT.md). Bảo mật: [ARCHITECTURE §6](ARCHITECTURE.md).

Quy ước: Postgres (Supabase), schema `public` cho bảng, `app` cho hàm nội bộ; tên `snake_case` số nhiều; khóa chính `uuid` (`gen_random_uuid()`) trừ khi ghi khác; thời gian `timestamptz` UTC; tiền/vật liệu `integer`; enum dùng `text` + `CHECK` (dễ migration hơn `CREATE TYPE`). Mọi bảng bật RLS.

## 1. ERD tóm tắt

```text
auth.users 1─1 teachers 1─* classes 1─1 regions
auth.users 1─1 students *─1 classes;  students 1─1 islands 1─* buildings
students 1─1 wallets 1─* ledger_entries
question_sets 1─* set_versions 1─* requirements 1─* question_versions 1─1 question_keys
classes 1─* assignments *─1 set_versions;  assignments 1─0..1 contests
students 1─* attempts *─1 assignments
attempts 1─* attempt_questions, answer_submissions, requirement_results, combat_commands, wave_checkpoints
students 1─* reward_claims, practice_claims, contest_rank_claims, badges
classes 1─* activity_events;  command_log (idempotency mọi lệnh ghi)
```

## 2. Tổ chức

| Bảng | Cột chính | Ràng buộc |
| --- | --- | --- |
| `teachers` | `id` (= `auth.users.id`), `display_name`, `created_at` | PK `id` |
| `classes` | `id`, `teacher_id`, `name`, `slug`, `timezone` (mặc định `Asia/Ho_Chi_Minh`), `created_at`, `archived_at` | `UNIQUE(slug)` |
| `regions` | `id`, `class_id`, `name` | `UNIQUE(class_id)` |
| `students` | `id` (= `auth.users.id`), `class_id`, `username`, `display_name` (tên thật), `region_slot` (1..16), `status` (`active`/`locked`), `failed_logins`, `locked_until`, `last_seen_at`, `created_at` | `UNIQUE(username)` (toàn hệ thống, chữ thường), `UNIQUE(class_id, region_slot)`, `CHECK(region_slot BETWEEN 1 AND 16)` |
| `islands` | `id`, `student_id`, `name` (null = chưa đặt), `name_set_at`, `layout_id` (`standard`), `layout_version` int, `created_at` | `UNIQUE(student_id)` |

- Tạo học sinh (Edge Function `accounts-create`, service role) tạo trong **một transaction**: `auth.users` → `students` → `islands` → `buildings` khởi đầu → `wallets(balance 0)`.
- Email nội bộ `<username>@<class-slug>.dtt.invalid`; PIN không lưu ở bảng dự án (chỉ ở Supabase Auth dưới dạng mật khẩu ghép pepper).

## 3. Nội dung

| Bảng | Cột chính | Ràng buộc |
| --- | --- | --- |
| `question_sets` | `id`, `code` (ổn định, từ file), `title`, `subject` (`python`), `grade`, `reward_scope_id` (text ổn định), `created_by`, `created_at` | `UNIQUE(code)`, `UNIQUE(reward_scope_id)` |
| `set_versions` | `id`, `set_id`, `version_no`, `content_hash` (sha256 của JSON chuẩn hóa), `pass_threshold`, `mandatory_requirement_ids text[]`, `wave_group_sizes int[]`, `approved_by` (tên người duyệt trong file), `approved_at`, `imported_by`, `imported_at`, `supersedes_id` | `UNIQUE(set_id, version_no)`, `UNIQUE(set_id, content_hash)`; **bất biến** (trigger chặn UPDATE nội dung) |
| `requirements` | `id`, `set_version_id`, `code` (từ file), `title`, `wave_group` (1..3), `ord`, `is_mandatory` | `UNIQUE(set_version_id, code)` |
| `question_versions` | `id`, `requirement_id`, `code`, `role` (`original`/`variant`), `variant_ord` (0 = gốc), `kind` (`singleChoice`/`trueFalse`/`shortAnswer`), `prompt`, `code_block` (null được), `options jsonb` (`[{id,text}]`, null nếu không phải chọn), `explanation` | `UNIQUE(requirement_id, code)`, `UNIQUE(requirement_id, variant_ord)` |
| `question_keys` | `question_version_id` (PK), `answer jsonb` (`{correctOptionId}` / `{correctAnswer}` / `{acceptedAnswers, trimEdges, ignoreCase, collapseSpaces}`), `answer_display` (chuỗi hiện khi sai) | **Không** có policy SELECT cho `authenticated` — chỉ hàm server đọc |

- `code` của requirement/question giữ qua các phiên bản → báo cáo so sánh được giữa phiên bản; khóa thưởng dùng `question_sets.reward_scope_id`.
- Văn bản lưu đã NFC + trim.

## 4. Giao việc và contest

| Bảng | Cột chính | Ràng buộc |
| --- | --- | --- |
| `assignments` | `id`, `class_id`, `set_version_id`, `kind` (`mission`/`contest`), `title`, `due_at` (null được), `created_by`, `created_at`, `archived_at` | `INDEX(class_id)` |
| `contests` | `id`, `assignment_id`, `state` (`draft`/`scheduled`/`open`/`closed`/`finalized`), `duration_minutes`, `opened_at`, `closes_at`, `closed_at`, `closed_reason` (`teacher`/`timeout`), `finalized_at` | `UNIQUE(assignment_id)`; `CHECK(duration_minutes BETWEEN 5 AND 45)`; chuyển trạng thái chỉ qua hàm |

## 5. Lượt chơi

| Bảng | Cột chính | Ràng buộc |
| --- | --- | --- |
| `attempts` | `id`, `student_id`, `assignment_id`, `mode` (`mission`/`practice`/`contest`/`makeup`), `state` (`active`/`completed`/`abandoned`/`locked`), `phase` (`questions`/`deploying`/`wave_running`/`review`/`result`), `current_wave` (1..3), `seed` bigint, `config_version`, `layout_id`, `workshop_level` (snapshot; 0 khi contest), `reinforcement` int ≥ 0, `base_hp` (0..10), `combat_outcome` (`pending`/`won`/`lost`/`none`), `learning_passed` bool, `flags text[]`, `started_at`, `ended_at` | **Partial unique** `UNIQUE(student_id, assignment_id) WHERE state = 'active'`; `UNIQUE(student_id, assignment_id) WHERE mode = 'contest'` (một lượt tính điểm) |
| `attempt_questions` | `attempt_id`, `requirement_id`, `question_version_id`, `served_role` (`original`/`variant`), `served_at` | PK `(attempt_id, question_version_id)` |
| `answer_submissions` | `id`, `attempt_id`, `question_version_id`, `requirement_id`, `answer jsonb` (đã chuẩn hóa), `is_correct`, `submitted_at`, `regraded_from` (null) | `UNIQUE(attempt_id, question_version_id)` (mỗi câu chấm một lần) |
| `requirement_results` | `attempt_id`, `requirement_id`, `outcome` (`first_try`/`after_retry`/`not_met`), `reinforcement_granted` int, `decided_at`, `regrade_outcome` (null) | PK `(attempt_id, requirement_id)` |
| `combat_commands` | `attempt_id`, `seq` (1..n), `wave`, `kind` (`place`/`upgrade`), `slot_id` (1..5), `unit_type`, `cost`, `created_at` | PK `(attempt_id, seq)` |
| `wave_checkpoints` | `attempt_id`, `wave`, `base_hp_before`, `base_hp_after`, `leaked jsonb` (`{normal,fast,tank}`), `sim_hash`, `ticks`, `flags text[]`, `reported_at` | PK `(attempt_id, wave)` |

- Số dư tiếp viện `attempts.reinforcement` chỉ đổi trong hàm `app.grade_and_progress` và `app.apply_deploy`.
- Quân đang đặt = phép chiếu từ `combat_commands` (không lưu bảng riêng).
- `learning_passed` ghi trong cùng transaction với thưởng học.

## 6. Kinh tế

| Bảng | Cột chính | Ràng buộc |
| --- | --- | --- |
| `wallets` | `student_id` (PK), `balance`, `updated_at` | `CHECK(balance >= 0)` |
| `ledger_entries` | `id` bigint identity, `student_id`, `delta` (≠ 0), `balance_after`, `kind` (`learning_first`/`combat_first`/`practice`/`contest_rank`/`regrade_bonus`/`build`/`upgrade`/`adjustment`), `ref jsonb` (attemptId, buildingId…), `idempotency_key`, `created_at` | `UNIQUE(student_id, idempotency_key)`; append-only (REVOKE UPDATE/DELETE) |
| `reward_claims` | `student_id`, `reward_scope_id`, `condition` (`learning`/`combat`), `attempt_id`, `ledger_entry_id`, `claimed_at` | PK `(student_id, reward_scope_id, condition)` |
| `practice_claims` | `student_id`, `service_day` date (giờ lớp), `slot` (1..3), `attempt_id`, `ledger_entry_id` | PK `(student_id, service_day, slot)`, `UNIQUE(attempt_id)` |
| `contest_rank_claims` | `student_id`, `contest_id`, `rank`, `ledger_entry_id` | PK `(student_id, contest_id)` |
| `badges` | `id`, `student_id`, `contest_id`, `tier` (`gold`/`silver`/`bronze`), `awarded_at` | `UNIQUE(student_id, contest_id)` |

Mọi thay đổi số dư đi qua **một** hàm `app.post_ledger(student, delta, kind, ref, key)`: khóa dòng `wallets` (`FOR UPDATE`), kiểm không âm, chèn `ledger_entries`, cập nhật `balance`. Claim + ledger trong cùng transaction; vi phạm unique → trả kết quả cũ (idempotent), không lỗi.

## 7. Đảo

| Bảng | Cột chính | Ràng buộc |
| --- | --- | --- |
| `buildings` | `id`, `island_id`, `type`, `level`, `cell_x`, `cell_y`, `rotation` (0..3), `stored` bool, `invested` int (tổng vật liệu đã chi, 0 cho phần khởi đầu), `is_starting` bool, `created_at`, `updated_at` | `CHECK(stored OR (cell_x IS NOT NULL AND cell_y IS NOT NULL))`; chồng ô kiểm trong hàm (không dùng exclusion constraint cho footprint) |

- `islands.layout_version` tăng mỗi lệnh ghi đảo; lệnh mang `expected_version`, lệch → `VERSION_CONFLICT`.
- Điểm xây dựng = `SUM(buildings.invested)` theo đảo (view, không lưu).
- Catalog đọc từ bảng `app_config` khóa `island.catalog` (nạp từ `content/config/island.json` khi deploy, cùng `configVersion`).

## 8. Khu vực, hoạt động, vận hành

| Bảng/View | Nội dung | Ghi chú |
| --- | --- | --- |
| `activity_events` | `id` bigint identity, `class_id`, `student_id`, `kind` (`mission_completed`/`contest_completed`/`building_built`/`building_upgraded`/`badge_awarded`/`rank_up`), `payload jsonb` (chỉ dữ liệu công khai), `created_at` | Ghi trong hàm server sau thao tác; client đọc theo `id > cursor` |
| `v_region_islands` | slot, tên thật, tên đảo, cấp đảo, điểm xây dựng, hạng, số nhiệm vụ/contest hoàn thành, huy hiệu, online | `security_invoker = true`; chỉ cột công khai |
| `v_contest_board` | contest, học sinh, điểm, hạng, huy hiệu | `security_invoker = true` |
| `command_log` | `user_id`, `idempotency_key` uuid, `endpoint`, `request_hash`, `response jsonb`, `created_at` | PK `(user_id, idempotency_key)`; gửi lại cùng key → trả `response`; cùng key khác `request_hash` → `IDEMPOTENCY_MISMATCH`; dọn sau 30 ngày |
| `audit_log` | `id`, `actor_id`, `action` (`contest_open`, `pin_reset`, `island_rename`, `regrade`…), `target jsonb`, `created_at` | Chỉ ghi, giáo viên đọc của lớp mình |
| `client_errors` | `id`, `user_id` (null), `client_version`, `scene`, `message`, `stack`, `created_at` | Giới hạn kích thước; rate limit |
| `pilot_events` | `id`, `student_id`, `kind` (`session_start`/`session_end`/`attempt_start`/`attempt_end`/`reconnect`), `payload`, `created_at` | Đo pilot |
| `app_config` | `key` (PK), `value jsonb`, `updated_at` | `min_client_version`, `config_version`, `config.*` |

## 9. RLS theo vai trò (tóm tắt)

Vai trò xác định trong hàm `app.current_role()` từ `auth.uid()` (tồn tại trong `teachers` hay `students`).

| Bảng | Học sinh | Giáo viên | Ghi |
| --- | --- | --- | --- |
| `students` | SELECT dòng của mình | SELECT lớp mình | chỉ hàm |
| `islands`, `buildings` | SELECT cùng lớp | SELECT lớp mình | chỉ hàm |
| `wallets`, `ledger_entries` | SELECT của mình | SELECT lớp mình | chỉ hàm |
| `set_versions`, `requirements`, `question_versions` | không trực tiếp (đề qua `attempt-start`) | SELECT bộ đề đã giao lớp mình + do mình nhập | chỉ hàm |
| `question_keys` | ✗ | ✗ (xem qua báo cáo/hàm) | chỉ hàm |
| `assignments`, `contests` | SELECT lớp mình | SELECT/ghi qua hàm cho lớp mình | chỉ hàm |
| `attempts` và bảng con | SELECT của mình (trừ cột `flags`) | SELECT lớp mình | chỉ hàm |
| `activity_events`, views khu vực | SELECT cùng lớp | SELECT lớp mình | chỉ hàm |
| `audit_log` | ✗ | SELECT lớp mình | chỉ hàm |
| `client_errors`, `pilot_events` | INSERT qua hàm | ✗ | – |

Không bảng nào cho INSERT/UPDATE/DELETE trực tiếp từ `authenticated`; mọi ghi đi qua RPC `SECURITY DEFINER` (`SET search_path = ''`) hoặc Edge Function dùng service role. pgTAP kiểm cả ca được phép và ca bị chặn cho mỗi dòng bảng trên.

## 10. Hàm server (tên dự kiến, chi tiết ở API_CONTRACT)

| Hàm | Loại | Việc |
| --- | --- | --- |
| `app.post_ledger` | nội bộ | ghi sổ + số dư |
| `app.grade_and_progress` | nội bộ (EF `answer-submit`) | ghi submission, kết quả requirement, tiếp viện, ngưỡng học, thưởng học/luyện tập |
| `app.apply_deploy` | nội bộ (EF `wave-start`) | kiểm + ghi lệnh triển khai |
| `app.record_wave` | nội bộ (EF `wave-checkpoint`) | kiểm kết quả đợt, cờ, thưởng chiến đấu |
| `app.contest_tick` | nội bộ (`pg_cron` mỗi phút) | đóng contest hết giờ + finalize (idempotent) |
| `public.island_command` | công khai | xây/nâng/lưu bố trí/cất/đặt lại/đặt tên |
| `public.get_*` | công khai | đọc trạng thái (mục API_CONTRACT §4) |

## 11. Dữ liệu cá nhân
- Chỉ: tên thật, username, lớp. Không email/SĐT học sinh.
- Sau pilot: script ẩn danh (`display_name` → mã) và xóa tài khoản Auth (T-707).
