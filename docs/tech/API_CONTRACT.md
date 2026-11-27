# Hợp đồng API — bản nháp v0.1

Trạng thái: **nháp 28/11/2026, CL-1 (T-011)**; CX-2 rà khi làm S-01/T-301. Bên dùng: CX-1 (mock backend T-211, web M5), CX-3 (client T-402a), CX-2 (cài đặt). Đổi hợp đồng = sửa file này qua CL-1 + báo các lane. Dữ liệu: [DATA_MODEL](DATA_MODEL.md). Luật: [GAME_RULES](../design/GAME_RULES.md).

## 1. Quy ước chung

### 1.1 Gọi
| Loại | URL | Khi nào |
| --- | --- | --- |
| Edge Function (EF) | `POST {SUPABASE_URL}/functions/v1/<name>` | cần bí mật (pepper, service role), chấm, chiến đấu |
| RPC | `POST {SUPABASE_URL}/rest/v1/rpc/<name>` | đọc trạng thái, lệnh đảo, lệnh giáo viên đơn giản |

Header: `apikey: <anon key>`, `Authorization: Bearer <access_token>` (trừ `auth-login`, `get_app_config`), `Content-Type: application/json`, `x-dtt-client: game/<semver>` hoặc `web/<semver>`.

### 1.2 Định dạng
- JSON `camelCase`; ID là chuỗi UUID; thời gian ISO-8601 UTC (`2026-11-28T08:00:00Z`); số nguyên cho mọi trị số game.
- Thành công: HTTP 200, body là DTO kết quả (không bọc).
- Lỗi (cả EF và RPC): HTTP 4xx/5xx, body `{"error": {"code": "INSUFFICIENT_MATERIALS", "message": "…tiếng Việt cho log…", "details": {…}}}`. RPC ném lỗi bằng `RAISE EXCEPTION USING ERRCODE = 'P0001', MESSAGE = '<CODE>', DETAIL = '<json>'`; client ánh xạ `message` → `code`.
- Client hiển thị chữ từ `vi.json` theo `code`, **không** hiện `message` của server.

### 1.3 Idempotency
- Mọi lệnh ghi có trường `idempotencyKey` (UUID v4 client sinh **một lần cho mỗi ý định**, giữ khi gửi lại).
- Server lưu `command_log(user, key)`: gửi lại → trả nguyên response cũ (HTTP 200). Cùng key, nội dung khác → `409 IDEMPOTENCY_MISMATCH`.
- Client gửi lại khi timeout/mất mạng tối đa 3 lần (lùi 1 s, 2 s, 4 s), sau đó vào `Reconnecting`.

### 1.4 Phiên bản
- `get_app_config` trả `minClientVersion`; client cũ hơn → màn "Cần cập nhật". Mọi EF trả `426 CLIENT_OUTDATED` nếu `x-dtt-client` cũ hơn.
- `configVersion` trong `attempt-start` cho biết bộ `content/config` server dùng; client không khớp → `409 CONFIG_MISMATCH` (client phải cập nhật).

### 1.5 Mã lỗi chung
| Code | HTTP | Ý nghĩa |
| --- | --- | --- |
| `UNAUTHENTICATED` | 401 | thiếu/hết hạn token → refresh rồi đăng nhập lại |
| `FORBIDDEN` | 403 | sai vai trò, sai lớp, không phải chủ |
| `NOT_FOUND` | 404 | |
| `VALIDATION_FAILED` | 400 | `details.fields[]` |
| `IDEMPOTENCY_MISMATCH` | 409 | |
| `VERSION_CONFLICT` | 409 | trạng thái đã đổi (đảo, attempt) → tải lại |
| `CLIENT_OUTDATED` | 426 | |
| `RATE_LIMITED` | 429 | `details.retryAfterSeconds` |
| `INTERNAL` | 500 | log `client_errors`, thử lại |

## 2. Xác thực

### `auth-login` — EF, anon
Request `{ "username": "an.nguyen", "pin": "4821", "clientVersion": "0.1.0" }`
Response
```json
{
  "session": { "accessToken": "…", "refreshToken": "…", "expiresAt": "2026-11-28T09:00:00Z" },
  "student": { "id": "…", "displayName": "Nguyễn An", "classId": "…", "regionId": "…", "islandId": "…" },
  "minClientVersion": "0.1.0",
  "serverTime": "2026-11-28T08:00:00Z"
}
```
Lỗi: `INVALID_CREDENTIALS` (401, không nói rõ sai username hay PIN), `ACCOUNT_LOCKED` (423, `details.retryAfterSeconds`; khóa 5 phút sau 5 lần sai), `RATE_LIMITED` (giới hạn theo username, **không** theo IP — cả phòng máy chung NAT), `CLIENT_OUTDATED`.
- Username so khớp chữ thường, NFC. PIN 4–6 chữ số.
- Refresh token: dùng thẳng `supabase auth refresh` (client gọi `/auth/v1/token?grant_type=refresh_token`).

### Giáo viên (web)
Supabase Auth email + mật khẩu trực tiếp (`/auth/v1/token?grant_type=password`), quên mật khẩu qua email khôi phục (P-13). Không có EF riêng.

## 3. Cấu hình

### `get_app_config` — RPC, anon
Response `{ "minClientVersion": "0.1.0", "configVersion": "0.1-draft-1", "serverTime": "…", "pollIntervalSeconds": 4 }`

## 4. Game — đọc trạng thái (RPC, học sinh)

### `get_region_snapshot(p_since_event_id bigint)`
Gọi mỗi `pollIntervalSeconds`; đồng thời cập nhật `last_seen_at`.
```json
{
  "region": { "id": "…", "name": "Lớp 7A" },
  "me": { "studentId": "…", "rank": 3, "buildScore": 240, "balance": 35 },
  "islands": [
    { "studentId": "…", "slot": 1, "displayName": "Nguyễn An", "islandName": "Đảo Mặt Trời", "islandLevel": 2,
      "buildScore": 240, "rank": 3, "missionsCompleted": 2, "contestsCompleted": 1, "badges": ["gold"], "online": true }
  ],
  "activeContest": { "contestId": "…", "assignmentId": "…", "title": "Contest tuần 1", "state": "open", "closesAt": "…", "myAttemptState": "none" },
  "events": [ { "id": 812, "kind": "building_built", "studentId": "…", "displayName": "Trần Bình", "payload": { "type": "workshop", "level": 1 }, "at": "…" } ],
  "serverTime": "…"
}
```
`myAttemptState`: `none` | `active` | `completed`. `activeContest` null nếu không có contest `scheduled`/`open`.

### `get_island(p_student_id uuid)`
Cùng lớp được đọc (chỉ xem). Response: `{ "islandId", "studentId", "name", "layoutVersion", "islandLevel", "buildScore", "buildings": [ { "id", "type", "level", "cell": [x,y], "rotation", "stored" } ], "badges": [ { "contestId", "tier" } ] }`. Học sinh khác: không có `balance`.

### `get_missions()`
```json
{ "items": [ {
  "assignmentId": "…", "kind": "mission", "title": "Toán tử Python", "dueAt": null,
  "learningRewardClaimed": true, "combatRewardClaimed": false,
  "activeAttemptId": null, "practiceAvailable": true, "practiceRewardsLeftToday": 2,
  "contest": null
} ] }
```
Với contest: `"contest": { "contestId", "state", "closesAt", "scored": true|false, "makeupAvailable": bool }`.

### `get_wallet(p_limit int)`
`{ "balance": 35, "entries": [ { "delta": 80, "kind": "learning_first", "balanceAfter": 115, "at": "…" } ] }`

### `get_contest_board(p_contest_id uuid)`
`{ "state": "open", "rows": [ { "rank": 1, "studentId", "displayName", "islandName", "score": 98, "badge": null } ] }` — chỉ học sinh đã có attempt contest; `badge` có sau `finalized`.

## 5. Game — lượt chơi (EF, học sinh)

### `attempt-start`
Request `{ "assignmentId": "…", "practice": false, "idempotencyKey": "…" }`
- Server tự chọn `mode`: contest đang `open` → `contest`; contest đã `finalized` và em chưa có lượt tính điểm → `makeup`; đã có khóa `learning` và `practice=true` → `practice`; còn lại `mission`.
- Có attempt `active` cho assignment → trả attempt đó (`resumed: true`), không tạo mới.

Response
```json
{
  "attemptId": "…", "resumed": false, "mode": "mission",
  "seed": 2918273, "configVersion": "0.1-draft-1", "layoutId": "standard",
  "workshopLevel": 1, "baseHp": 10, "reinforcement": 6, "waveCount": 3,
  "passThreshold": 6, "requirementCount": 8, "mandatoryRequirementIds": [],
  "groups": [
    { "wave": 1, "requirements": [
      { "requirementId": "…", "title": "Phép nhân",
        "question": { "questionVersionId": "…", "kind": "shortAnswer", "prompt": "print(3 * 2) in ra giá trị nào?", "codeBlock": "print(3 * 2)", "options": null } }
    ] }
  ],
  "state": { "...": "AttemptState, xem get-attempt-state" }
}
```
Lỗi: `ASSIGNMENT_NOT_AVAILABLE` (lưu trữ/khác lớp), `CONTEST_NOT_OPEN` (scheduled), `CONTEST_ALREADY_PLAYED`, `CONFIG_MISMATCH`.

### `get-attempt-state` (EF, để khôi phục)
Request `{ "attemptId": "…" }` → `AttemptState`:
```json
{
  "attemptId": "…", "state": "active", "phase": "questions", "currentWave": 2,
  "reinforcement": 4, "baseHp": 9,
  "results": [ { "requirementId": "…", "outcome": "first_try" } ],
  "pendingQuestion": { "requirementId": "…", "questionVersionId": "…", "role": "variant", "kind": "…", "prompt": "…", "codeBlock": null, "options": [] },
  "units": [ { "slotId": 1, "unitType": "archer", "level": 2 } ],
  "learning": { "met": 4, "threshold": 6, "passed": false, "mandatoryMissing": [] },
  "combatOutcome": "pending",
  "contestClosesAt": null
}
```
`pendingQuestion` là câu đang chờ trả lời (gốc tiếp theo hoặc biến thể sau câu sai); null khi không ở pha câu hỏi.

### `answer-submit`
Request `{ "attemptId": "…", "questionVersionId": "…", "answer": { "optionId": "a" } , "idempotencyKey": "…" }` — `answer` là một trong `{ "optionId": "a" }`, `{ "value": true }`, `{ "text": "6" }`.

Response
```json
{
  "correct": false,
  "requirementId": "…",
  "requirementOutcome": "pending_retry",
  "explanation": "Dấu * là phép nhân; 3 nhân 2 bằng 6.",
  "correctAnswerDisplay": "6",
  "nextQuestion": { "requirementId": "…", "questionVersionId": "…", "role": "variant", "kind": "shortAnswer", "prompt": "print(4 * 2) in ra giá trị nào?", "codeBlock": "print(4 * 2)", "options": null },
  "reinforcementGranted": 0, "reinforcement": 6,
  "learning": { "met": 0, "threshold": 6, "passed": false, "mandatoryMissing": [] },
  "rewards": [],
  "phase": "questions"
}
```
- `requirementOutcome`: `first_try` | `after_retry` | `not_met` | `pending_retry`.
- `correctAnswerDisplay` chỉ có khi sai (Q-10).
- `rewards[]`: `{ "kind": "learning_first"|"practice", "amount": 80, "balanceAfter": 115 }` khi vừa đạt ngưỡng.
- `phase` chuyển sang `deploying` khi xong nhóm câu của đợt hiện tại; `review`/`result` sau trận.
- Lỗi: `ATTEMPT_NOT_ACTIVE`, `QUESTION_NOT_EXPECTED` (không phải `pendingQuestion`), `CONTEST_CLOSED` (attempt bị khóa), `WRONG_PHASE`.

### `wave-start`
Request
```json
{ "attemptId": "…", "wave": 1,
  "commands": [ { "seq": 1, "kind": "place", "slotId": 2, "unitType": "archer" }, { "seq": 2, "kind": "upgrade", "slotId": 2 } ],
  "idempotencyKey": "…" }
```
- `seq` tăng liên tục trong attempt; `commands` có thể rỗng.
- Server kiểm toàn bộ lô (nguyên tử): pha `deploying`, đợt đúng, ô 1..5, ô trống khi `place`, có quân khi `upgrade`, cấp ≤ 3, đủ tiếp viện.

Response `{ "accepted": true, "reinforcement": 0, "units": [ { "slotId": 2, "unitType": "archer", "level": 2 } ], "phase": "wave_running" }`
Lỗi: `INSUFFICIENT_REINFORCEMENT`, `INVALID_SLOT`, `SLOT_OCCUPIED`, `NO_UNIT_IN_SLOT`, `MAX_LEVEL`, `WRONG_PHASE`, `SEQ_GAP` (`details.expectedSeq`).

### `wave-checkpoint`
Request `{ "attemptId": "…", "wave": 1, "baseHpAfter": 9, "leaked": { "normal": 1, "fast": 0, "tank": 0 }, "ticks": 812, "simHash": "9f2c…", "idempotencyKey": "…" }`

Response
```json
{ "accepted": true, "phase": "questions", "currentWave": 2, "baseHp": 9,
  "combatOutcome": "pending", "rewards": [], "flagged": false }
```
- Đợt cuối còn máu → `combatOutcome: "won"`, `rewards` có thể gồm `combat_first` (20); `phase: "review"` nếu còn requirement chưa làm, ngược lại `"result"`.
- `baseHpAfter = 0` → `"lost"`, `phase: "review"`.
- Từ chối (400 `IMPLAUSIBLE_RESULT`, `details.rule`): máu tăng, âm, `leaked` vượt số quái đợt, `baseHpBefore − baseHpAfter ≠ Σ leaked × baseDamage`. Gắn cờ (vẫn nhận): thắng khi không có quân.
- `WRONG_PHASE` nếu chưa `wave-start`.

### `attempt-finish`
Request `{ "attemptId": "…", "idempotencyKey": "…" }` — gọi khi người chơi rời màn kết quả (hoặc bỏ phần ôn).
Response
```json
{ "learning": { "met": 6, "threshold": 6, "passed": true,
    "results": [ { "requirementId": "…", "title": "…", "outcome": "after_retry" } ] },
  "combat": { "outcome": "won", "baseHp": 7 },
  "rewards": [ { "kind": "learning_first", "amount": 80 }, { "kind": "combat_first", "amount": 20 } ],
  "balance": 135,
  "contest": { "score": 74, "provisionalRank": 2 } }
```
`rewards` = mọi thưởng đã phát trong attempt (để màn Kết quả hiển thị). `contest` null khi không phải contest.

## 6. Game — đảo (RPC công khai `island_command`)

Request `island_command(p jsonb)`:
```json
{ "idempotencyKey": "…", "expectedVersion": 12, "command": { "kind": "build", "type": "workshop", "cell": [4, 1], "rotation": 0 } }
```
| `kind` | Trường | Ghi chú |
| --- | --- | --- |
| `build` | `type`, `cell`, `rotation` | trừ giá cấp 1 |
| `upgrade` | `buildingId` | trừ giá cấp kế; cấp ≤ cấp Nhà chính |
| `save_layout` | `placements: [ { buildingId, cell, rotation } ]` | miễn phí; gửi mọi công trình đang đặt |
| `store` | `buildingId` | không cho thiết yếu |
| `place_stored` | `buildingId`, `cell`, `rotation` | miễn phí |
| `rename` | `name` | chỉ khi chưa đặt tên |

Response `{ "island": <như get_island>, "balance": 15, "ledgerEntry": { "delta": -60, "kind": "build" } | null }`
Lỗi: `INSUFFICIENT_MATERIALS`, `INVALID_PLACEMENT` (`details.reason`: `out_of_bounds`/`blocked_cell`/`overlap`/`not_edge`), `LIMIT_REACHED`, `LEVEL_CAP`, `NOT_STORABLE`, `NAME_REJECTED` (`details.reason`: `length`/`blocked_word`), `NAME_ALREADY_SET`, `VERSION_CONFLICT`.

## 7. Web giáo viên

| Tên | Loại | Request → Response | Lỗi riêng |
| --- | --- | --- | --- |
| `create_class` | RPC | `{name, timezone?}` → `{classId, regionId, slug}` | – |
| `get_my_classes` | RPC | – → `[{classId, name, studentCount}]` | – |
| `accounts-create` | EF | `{classId, students:[{displayName, username?}], idempotencyKey}` → `[{studentId, username, pin}]` (PIN chỉ trả **một lần**) | `REGION_FULL` (> 16), `USERNAME_TAKEN` |
| `accounts-reset-pin` | EF | `{studentId, idempotencyKey}` → `{pin}` | – |
| `accounts-set-status` | EF | `{studentId, status: active|locked}` → `{status}` | – |
| `content-import` | EF | `{file: <question-set JSON theo content/schema/question-set.schema.json>, idempotencyKey}` → `{setId, setVersionId, versionNo, created: bool, warnings[]}` | `CONTENT_INVALID` (`details.errors[]`: `{path, code}`), `NOT_APPROVED` (thiếu `approval`) |
| `get_sets` | RPC | – → `[{setId, title, versions:[{setVersionId, versionNo, importedAt}]}]` | – |
| `create_assignment` | RPC | `{classId, setVersionId, kind, title, dueAt?, contestDurationMinutes?}` → `{assignmentId, contestId?}` | `INVALID_DURATION` |
| `contest_open` / `contest_close` | RPC | `{contestId}` → `{state, openedAt, closesAt}` | `INVALID_STATE` |
| `rename_island` | RPC | `{studentId, name}` → `{name}` | `NAME_REJECTED` |
| `report_assignment` | RPC | `{assignmentId}` → `{students:[{studentId, displayName, attempts, learningPassed, combatWon, requirements:[{code, outcome}]}], requirements:[{code, title, firstTryPct, afterRetryPct, notMetPct}]}` | – |
| `report_flags` | RPC | `{classId}` → `[{attemptId, studentId, flags, at}]` | – |
| `regrade` | EF | `{fromSetVersionId, toSetVersionId, idempotencyKey}` → `{jobId, affectedAttempts}` | `INVALID_STATE` |

Xuất Excel/CSV: web tự tạo từ `report_assignment` và `get_contest_board`.

## 8. Vận hành

| Tên | Loại | Request | Ghi chú |
| --- | --- | --- | --- |
| `log_client_error` | RPC (anon + authenticated) | `{clientVersion, scene, message, stack}` | cắt 4 KB; 20/phút/người |
| `log_pilot_event` | RPC | `{kind, payload}` | |

## 9. Bản đồ lỗi → màn hình (client)

| Nhóm | Client làm |
| --- | --- |
| Mạng/timeout/5xx | thử lại (1.3) → `Reconnecting` |
| `UNAUTHENTICATED` | refresh → thất bại thì về Đăng nhập, giữ attempt |
| `VERSION_CONFLICT`, `QUESTION_NOT_EXPECTED`, `WRONG_PHASE`, `SEQ_GAP` | gọi `get-attempt-state`/`get_island` và dựng lại UI |
| `CONTEST_CLOSED` | màn kết quả contest |
| `CLIENT_OUTDATED`, `CONFIG_MISMATCH` | màn "Cần cập nhật" |
| Lỗi nghiệp vụ còn lại | thông báo theo `vi.json`, giữ màn |

## 10. Vector dùng chung (C# mock ↔ TS server)

| File | Nội dung | Tạo ở |
| --- | --- | --- |
| `content/test-vectors/grading.json` | câu + answer → correct | T-202 |
| `content/test-vectors/progress.json` | chuỗi đúng/sai → outcome, tiếp viện, ngưỡng | T-203 |
| `content/test-vectors/rewards.json` | lịch sử claim + sự kiện → thưởng | T-207 |
| `content/test-vectors/costs.json` | lệnh đảo → hợp lệ/chi phí/điểm xây dựng | T-208 |
| `content/test-vectors/contest.json` | kết quả → điểm, hạng, thưởng | T-209 |
| `content/examples/api/*.json` | request/response mẫu mỗi endpoint mục 2–7 | T-211 (CX-1), CX-2 kiểm khớp |

## 11. Việc còn mở cho CX-2 khi rà
1. Chấm trong EF (TS) hay hàm SQL — hợp đồng không đổi, chọn theo test vector.
2. `get-attempt-state` để EF hay RPC (cần ẩn đáp án → EF đơn giản hơn).
3. Giới hạn `auth-login` theo username trên Supabase (bảng đếm hay Upstash) — không dùng dịch vụ trả phí.
