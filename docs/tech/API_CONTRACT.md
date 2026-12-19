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
Response `{ "minClientVersion": "0.1.0", "configVersion": "0.1.0", "serverTime": "…", "pollIntervalSeconds": 4 }`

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

Làm rõ T-306. Lần đầu gửi `p_since_event_id` bằng 0 hoặc null để lấy tối đa 30 sự kiện mới nhất. Các lần sau gửi ID lớn nhất đã nhận để lấy tối đa 30 sự kiện tiếp theo có ID lớn hơn. Kết quả sắp theo ID tăng dần. Khi không có sự kiện mới, giữ nguyên con trỏ.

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

Làm rõ T-306. `scored` cho biết học sinh đã bắt đầu lượt tính điểm. `makeupAvailable` bật sau khi chốt cho học sinh chưa có lượt tính điểm và chưa đạt phần học của lượt làm bù. Nếu đã có lượt đang chơi, dùng `activeAttemptId` để tiếp tục.

### `get_wallet(p_limit int)`
`{ "balance": 35, "entries": [ { "delta": 80, "kind": "learning_first", "balanceAfter": 115, "at": "…" } ] }`

### `get_contest_board(p_contest_id uuid)`
`{ "state": "open", "rows": [ { "rank": 1, "studentId", "displayName", "islandName", "score": 98, "badge": null } ] }` — chỉ học sinh đã có attempt contest; `badge` có sau `finalized`.

## 5. Game — lượt chơi (EF, học sinh)

### Thay đổi v2

T-210 thay giao thức trận v1 theo D-29. Phiên bản cấu hình trận lấy từ `combat.json` (schema 2, hiện là `1.1.0`). Ví dụ phiên bản trong §3 chỉ minh họa. Lệnh cũ `place/upgrade`, mảng `units` và phép tính `leaked × baseDamage` hết hiệu lực. Client cần dùng đúng cấu hình trước khi phát lại. Các file [mẫu API](../../content/examples/api/) chứa payload đầy đủ, đoạn dưới rút gọn danh sách.

- Đầu lượt chụp seed uint32, bố cục và HP thực tế, phần trăm Xưởng, trạng thái hư và cấu hình. Đổi đảo sau đó chỉ ảnh hưởng lượt mới. Khi resume, trường ngoài cùng giữ giá trị đầu lượt, `state` chứa số dư và HP mới nhất.
- Nhiệm vụ, luyện tập, contest và lượt bù dùng `buildings` đang đặt theo §6, gồm Nhà chính. Lấy footprint sau xoay theo island.json, dùng viền chuẩn như `IslandRules.ToBattle`. Nhà chính dùng ô chiến đấu trong layout và `baseHp` riêng. HP đầu lượt bằng 100/50/25% theo trạng thái, chia xuống tối thiểu 1. `workshopLevel` là cấp có hiệu lực, `workshopPct` đã tính bonus. Xưởng đổ nát cho 0.
- Contest tính điểm giữ nguyên trạng thái và phí sửa trên đảo (D-34). `layoutId` chỉ định lưới và viền chiến trường. Dùng `buildings` của lượt để dựng lại đảo, kể cả khi `layoutId` là `standard`. Điểm HP theo T-209 tạm tính `floor(hp × 10 / config.baseHp)`. Hệ số hiển thị chỉ áp dụng khi vẽ UI.

Khi contest còn `scheduled`, `closesAt` trong nhiệm vụ và snapshot khu vực là null cho đến khi mở.

### `attempt-start`
Request `{ "assignmentId": "…", "practice": false, "idempotencyKey": "…" }`
- Server tự chọn `mode`: contest đang `open` → `contest`; contest đã `finalized` và em chưa có lượt tính điểm → `makeup`; đã có khóa `learning` và `practice=true` → `practice`; còn lại `mission`.
- Có attempt `active` cho assignment → trả attempt đó (`resumed: true`), không tạo mới.

Response
```json
{
  "attemptId": "…", "resumed": false, "mode": "mission",
  "seed": 3160741461, "configVersion": "1.1.0", "layoutId": "standard",
  "workshopLevel": 0, "workshopPct": 0, "baseHp": 60, "baseHpDisplayMultiplier": 10,
  "buildings": [
    { "id": "…", "type": "town_hall", "level": 2, "cell": [21,6], "rotation": 0, "stored": false, "status": "intact", "repairCost": 0 }
  ], "reinforcement": 6, "waveCount": 3,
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
  "reinforcement": 1, "baseHp": 48,
  "results": [ { "requirementId": "…", "outcome": "first_try" } ],
  "pendingQuestion": { "requirementId": "…", "questionVersionId": "…", "role": "variant", "kind": "…", "prompt": "…", "codeBlock": null, "options": [] },
  "expectedSeq": 5,
  "waves": [ { "wave": 1, "reinforcement": 12, "commands": [
    { "seq": 1, "kind": "placeTower", "slotId": 1, "towerType": "bolt_tower" },
    { "seq": 2, "kind": "placeTower", "slotId": 5, "towerType": "cannon_tower" },
    { "seq": 3, "kind": "buySquad", "squadId": 1, "squadType": "guard_squad" },
    { "seq": 4, "kind": "setRally", "squadId": 1, "rallyPointId": 3 }
  ] } ],
  "learning": { "met": 4, "threshold": 6, "passed": false, "mandatoryMissing": [] },
  "combatOutcome": "pending",
  "contestClosesAt": null
}
```
`pendingQuestion` là câu đang chờ trả lời (gốc tiếp theo hoặc biến thể sau câu sai); null ngoài `questions` và `review` hoặc khi đã hết câu.
- `waves` lưu từng đợt đã triển khai theo thứ tự, kể cả đợt đang chạy và lô rỗng. `expectedSeq` là số lệnh kế tiếp. `waves[].reinforcement` theo log T-206 là số dư trước mua ở đợt 1, từ đợt 2 chỉ là phần cấp thêm. `state.reinforcement` luôn là số dư hiện tại.
- Khi mất kết nối, dùng snapshot từ `attempt-start` (nếu mất thì gọi lại với khóa mới cho cùng assignment), lấy trạng thái mới nhất. Ở `wave_running`, chạy hết các đợt trước bằng `StartNextWave`, khởi tạo lại đợt hiện tại ở tick 0, không ghi lại lệnh. C# dùng `BattleReplay.Restore`.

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
{ "attemptId": "…", "wave": 1, "commands": [
  { "seq": 1, "kind": "placeTower", "slotId": 5, "towerType": "cannon_tower" },
  { "seq": 2, "kind": "upgradeTower", "slotId": 5 },
  { "seq": 3, "kind": "buySquad", "squadId": 1, "squadType": "guard_squad" },
  { "seq": 4, "kind": "setRally", "squadId": 1, "rallyPointId": 3 }
], "idempotencyKey": "…" }
```
- Chỉ gửi các trường của đúng nhánh trên. `wave` từ 1. `seq` từ 1 tăng liên tục toàn lượt. Lô có thể rỗng. Server kiểm nguyên tử pha `deploying`, đúng đợt, thứ tự, bệ, loại, cấp, ngân sách, trần đội còn sống, ID đội dương chưa dùng và điểm tập kết. Mua đội mặc định tại `layout.rallyPoints[0].id`, đổi miễn phí bằng `setRally` ngay trong lô hoặc ở pha triển khai sau.
- Response `{ "accepted": true, "reinforcement": 1, "deployment": { "wave": 1, "reinforcement": 12, "commands": [...] }, "phase": "wave_running" }`. Bên ngoài là số dư sau mua, `deployment` là mục mới của `waves`.
- Lỗi `WRONG_PHASE`, `SEQ_GAP` (details.expectedSeq), hoặc mã sim viết hoa `UNKNOWN_COMMAND`, `UNKNOWN_SLOT`, `OCCUPIED_SLOT`, `UNKNOWN_TOWER_TYPE`, `MISSING_TOWER`, `TOWER_LEVEL_LIMIT`, `INSUFFICIENT_REINFORCEMENT`, `INVALID_SQUAD_ID`, `SQUAD_LIMIT`, `UNKNOWN_SQUAD_TYPE`, `UNKNOWN_SQUAD`, `UNKNOWN_RALLY_POINT`.

### `wave-checkpoint`

Request rút gọn từ [đợt 1](../../content/examples/api/wave-checkpoint.request.json)
```json
{ "attemptId": "…", "wave": 1, "townHallHpAfter": 48,
  "enemyKillsByType": {"normal": 16, "fast": 4, "tank": 0, "breaker": 0, "flyer": 0},
  "robotsAliveBySquad": {"1": 4}, "lowestStructureHp": { "wall-0-1": 45 },
  "ticks": 1624, "simHash": "4968…", "idempotencyKey": "…" }
```
Response
```json
{ "accepted": true, "phase": "questions", "currentWave": 2, "baseHp": 48,
  "combatOutcome": "pending", "rewards": [], "flagged": false }
```
- Dùng nguyên kết quả `CombatState.GetResult()` và `TickCount` của đợt. Ba object phải đủ khóa kể cả số 0. Số quái chết tính riêng đợt, khóa đội là ID thập phân, HP tối thiểu tích lũy cả lượt gồm tường và cổng. Nhà chính chỉ ở `townHallHpAfter`. Hash SHA-256 hex của sim.
- Sai đợt hoặc chưa triển khai → `WRONG_PHASE`. Theo GAME_RULES §3.7–3.8, C+ trả 400 `IMPLAUSIBLE_RESULT` với `details.rule` là tên trường khi thiếu/thừa khóa, giá trị âm, HP Nhà chính tăng, số chết vượt số sinh từng loại, robot sống lại hoặc vượt quân số, HP công trình tăng so với lần xác nhận trước hoặc lúc đầu, hay báo thắng với Nhà chính 0. Server tự suy kết quả. Gắn `flagged: true` nhưng vẫn nhận khi thắng không triển khai gì hoặc thua mà công trình ngoài Nhà chính đều nguyên vẹn. Mock chạy lại sim cục bộ và từ chối mọi sai lệch ở cả sáu trường, giữ trạng thái đã xác nhận để gửi lại.
- Còn máu sau đợt cuối → `won`, có thể cấp `combat_first`. Hết máu → `lost`. Nếu còn câu thì chuyển `review`, vẫn chấm và thưởng học, không cấp tiếp viện. Hết câu chuyển `result`. Nếu còn đợt và còn máu thì tăng đợt, về `questions`.
- Xuất audit T-206 theo [log chuẩn](../../content/test-vectors/audit/matched.json). Chụp config, isContest, workshopPct, startingTownHallHp, structures đã tính footprint và HP. Đổi wave → index, kind → type, towerType → towerId, squadType → squadTypeId, thêm rallyPointId mặc định khi mua, setRally → setRallyPoint. Giữ thứ tự lệnh. `reported.won` là HP cuối đợt > 0. Lưu ticks riêng.

### `attempt-finish`
Request `{ "attemptId": "…", "idempotencyKey": "…" }` — gọi khi người chơi rời màn kết quả (hoặc bỏ phần ôn).
Response
```json
{ "learning": { "met": 6, "threshold": 6, "passed": true,
    "results": [ { "requirementId": "…", "title": "…", "outcome": "after_retry" } ] },
  "combat": { "outcome": "won", "baseHp": 48 },
  "rewards": [ { "kind": "learning_first", "amount": 80 }, { "kind": "combat_first", "amount": 20 } ],
  "balance": 135,
  "contest": { "score": 84, "provisionalRank": 2 }, "repair": [] }
```
`rewards` = mọi thưởng đã phát trong attempt (để màn Kết quả hiển thị). `contest` null khi không phải contest.

`repair` là mảng `{ "buildingId": "…", "status": "damaged", "cost": 5 }`. Server gộp HP thấp nhất với HP Nhà chính theo ID, tính một lần trên snapshot bằng `PreviewDamage` và `CombatRepair`, phân bổ theo tỉ lệ trong trần `repair.maxPerAttempt` (20). Bỏ tường, cổng, công trình cất và nguyên vẹn. Contest, lượt hết hạn hoặc chưa chạy đợt nào không tạo hư hại. Ghi trạng thái và phí theo ID khi kết thúc, tăng layoutVersion nếu thay đổi. Chưa trừ tiền. Lấy lại đảo trước khi sửa.

## 6. Game — đảo (RPC công khai `island_command`)

Bổ sung cho `get_island` ở §4 và mọi DTO chứa công trình. Mỗi phần tử `buildings` có thêm `status` (`intact`, `damaged`, `ruined`) và `repairCost` nguyên không âm, bằng 0 khi nguyên vẹn. Công trình cất có `cell: null`. Khách không nhận số dư.

Request `island_command(p jsonb)`:
```json
{ "idempotencyKey": "…", "expectedVersion": 12, "command": { "kind": "build", "type": "workshop", "cell": [4, 1], "rotation": 0 } }
```
| `kind` | Trường | Ghi chú |
| --- | --- | --- |
| `build` | `type`, `cell`, `rotation` | trừ giá cấp 1 |
| `upgrade` | `buildingId` | trừ giá cấp kế; cấp ≤ cấp Nhà chính |
| `move` | `buildingId`, `cell` | T-306, dời một công trình đang đặt, giữ hướng |
| `rotate` | `buildingId`, `rotation` | T-306, đặt hướng tuyệt đối 0–3, giữ ô gốc |
| `save_layout` | `placements: [ { buildingId, cell, rotation } ]` | miễn phí; gửi mọi công trình đang đặt |
| `store` | `buildingId` | không cho thiết yếu |
| `place_stored` | `buildingId`, `cell`, `rotation` | miễn phí |
| `repair` | `buildingId` | kiểm version và số dư, trừ đúng phí đã phân bổ và đổi về intact, repairCost 0 cùng giao dịch. Không đổi điểm hay cấp. Gửi lại cùng khóa trả kết quả cũ. |
| `rename` | `name` | chỉ khi chưa đặt tên |

Response `{ "island": <như get_island>, "balance": 15, "ledgerEntry": { "delta": -60, "kind": "build" } | null }`
Lỗi: `REPAIR_REQUIRED` khi nâng công trình hư, `NOT_DAMAGED`, `INVALID_BUILDING`, `INVALID_LAYOUT`, `NOT_MOVABLE`, `NOT_STORED`, `MAX_LEVEL`, `INSUFFICIENT_MATERIALS`, `INVALID_PLACEMENT` (`details.reason`: `out_of_bounds`/`blocked_cell`/`overlap`/`not_edge`), `LIMIT_REACHED`, `LEVEL_CAP`, `NOT_STORABLE`, `NAME_REJECTED` (`details.reason`: `length`/`blocked_word`), `NAME_ALREADY_SET`, `VERSION_CONFLICT`.

## 7. Web giáo viên

Web đăng nhập bằng email và mật khẩu qua Supabase Auth, kiểm tra hồ sơ `teachers` qua RLS. RPC đọc nhận trực tiếp các trường trong bảng. RPC ghi nhận `{"p":{…,"idempotencyKey":"<UUID v4>"}}`. EF nhận trực tiếp JSON và khóa theo §1.3. Mẫu request/response trong `content/examples/api/web/` (mẫu web giáo viên; mẫu game ở `content/examples/api/`).

Các RPC đọc bên dưới chỉ dành cho giáo viên đăng nhập. Danh sách lớp và bộ đề lọc theo chủ sở hữu. Truy vấn đích danh lớp, bài hoặc contest của người khác trả `FORBIDDEN`. Vai trò `anon` không có quyền thực thi.

| Tên | Loại | Request → Response | Lỗi riêng |
| --- | --- | --- | --- |
| `create_class` | RPC | `{name, timezone?}` → `{classId, regionId, slug}` | – |
| `get_my_classes` | RPC | – → `[{classId, name, studentCount}]` | – |
| `get_class` | RPC | `{classId}` → `{classId,name,slug,regionId,timezone,createdAt,studentCount,maxStudents}` | – |
| `get_class_students` | RPC | `{classId}` → `[{studentId,displayName,username,status,online,lastSeenAt,islandName}]` (không trả PIN, online trong 30 giây) | – |
| `get_class_assignments` | RPC | `{classId}` → `[{assignmentId,classId,kind,title,setVersionId,setTitle,versionNo,dueAt,createdAt,contestId,contestState,submittedCount,studentCount,startedCount,passedCount}]` | – |
| `get_contest` | RPC | `{contestId}` → `{contestId,assignmentId,classId,title,state,durationMinutes,openedAt,closesAt,closedAt,serverNow,counts:{notStarted,inProgress,submitted}}` | – |
| `get_class_rewards` | RPC | `{classId}` → `[{studentId,displayName,source,amount,at,contestTitle?,medal?,rank?}]` (mỗi lần phát thưởng một dòng) | – |
| `accounts-create` | EF | `{classId, students:[{displayName, username?}], idempotencyKey}` → `[{studentId, username, pin}]` | `REGION_FULL` (> 16), `USERNAME_TAKEN` (409) |
| `accounts-reset-pin` | EF | `{studentId, idempotencyKey}` → `{pin}` | – |
| `accounts-set-status` | EF | `{studentId, status: active\|locked, idempotencyKey?}` → `{status}` | – |
| `content-import` | EF | `{file: <question-set JSON theo content/schema/question-set.schema.json>, idempotencyKey}` → `{setId, setVersionId, versionNo, created: bool, warnings[]}` | `CONTENT_INVALID` (`details.errors[]`: `{path, code}`), `NOT_APPROVED` (thiếu `approval`), `VERSION_CONFLICT` (409) |
| `get_sets` | RPC | – → `[{setId, code, title, versions:[{setVersionId, versionNo, importedAt, code, synthetic, requirementCount, questionCount, approvedBy?}]}]` | – |
| `create_assignment` | RPC | `{classId, setVersionId, kind, title, dueAt?, contestDurationMinutes?}` → `{assignmentId, contestId?}` | `INVALID_DURATION` |
| `contest_open` / `contest_close` | RPC | `{contestId}` → `{state, openedAt, closesAt}` | `INVALID_STATE` |
| `rename_island` | RPC | `{studentId, name}` → `{name}` | `NAME_REJECTED` |
| `report_assignment` | RPC | `{assignmentId}` → `{notAttemptedCount, students:[{studentId, displayName, attempts, learningPassed, combatWon, requirements:[{code, outcome}]}], requirements:[{code, title, firstTryPct, afterRetryPct, notMetPct, notAttemptedCount}]}` | – |
| `report_flags` | RPC | `{classId}` → `[{attemptId, studentId, flags, at}]` | – |
| `regrade` | EF | `{fromSetVersionId, toSetVersionId, idempotencyKey}` → `{jobId, affectedAttempts}` | `INVALID_STATE` |

Web tự sinh mẫu Excel. EF `content-import` kiểm tra schema, gọi RPC nội bộ `teacher_import(p_user uuid,p jsonb)` chỉ cấp cho `service_role`. Đề thử (`synthetic`) luôn kèm cảnh báo `SYNTHETIC_SET`. Đề nháp hoặc đề chính thức thiếu duyệt trả `NOT_APPROVED`. Với khóa mới, cùng mã và phiên bản có nội dung JSON giống nhau (bỏ qua thứ tự khóa) trả lại phiên bản cũ với `created:false`. Nội dung khác trả `VERSION_CONFLICT`. Gửi lại cùng khóa tuân theo §1.3.

Web dùng `practice` cho nhiệm vụ thường, lưu thành `mission`. Contest kéo dài 5–45 phút. Tiến độ và báo cáo chỉ xét lượt đúng chế độ của bài giao. Mỗi em được tính một lần, lấy kết quả gần nhất đã ghi cho từng yêu cầu, ưu tiên kết quả chấm lại. Phần trăm làm tròn trên số em đã có kết quả cho yêu cầu đó, bằng 0 nếu chưa ai làm. `notAttemptedCount` theo yêu cầu đếm em chưa có kết quả, ở cấp bài đếm em chưa bắt đầu. Đạt phần học và thắng trận tính độc lập qua các lượt.

Xuất Excel/CSV: web tự tạo từ `report_assignment` và `get_contest_board`.

Làm rõ T-306. Hai RPC công khai `contest_open(p jsonb)` và `contest_close(p jsonb)` nhận body PostgREST `{"p":{"contestId":"…","idempotencyKey":"…"}}`. Gửi khóa theo §1.3 để nhận lại kết quả khi thử lại. Nếu chỉ gửi `contestId` như bảng trên, mỗi lần gọi được kiểm theo trạng thái hiện tại. Chỉ giáo viên chủ lớp được mở từ `scheduled` và đóng contest. Đóng thủ công trả `finalized` ngay trong giao dịch, giữ `closesAt` là hạn ban đầu. Khi hết hạn, RPC đọc trả `closed` trong lúc chờ hàm nội bộ `app.contest_tick()` chạy mỗi phút để chốt và phát thưởng. Giáo viên chủ lớp cũng được đọc `get_contest_board`.

### 7.1 Tài khoản học sinh

- Ba EF yêu cầu JWT giáo viên chủ lớp chưa lưu trữ và header `x-dtt-client: web/<semver>`. RPC nội bộ `account_command` chỉ dành cho `service_role`. Sai lớp hoặc vai trò trả `FORBIDDEN`.
- Mỗi lô có 1–16 học sinh, kể cả tài khoản đã khóa thì tổng sĩ số tối đa là 16. Tên hiển thị dài 2–40 ký tự sau khi trim và chuẩn hóa NFC. Username nhập tay theo `^[a-z0-9][a-z0-9._]{2,23}$` sau khi chuyển chữ thường, duy nhất toàn hệ thống. Nếu bỏ trống trường này bằng cách không gửi, máy chủ sinh `ten.ho` bỏ dấu và thêm số từ 2 khi trùng. Kết quả giữ thứ tự nhập.
- PIN là chuỗi 6 chữ số, có thể bắt đầu bằng 0. Ngoại lệ §1.3 áp dụng khi gửi lại cùng khóa và nội dung đã xử lý thành công. Tạo lô trả lại từng `{studentId, username, pin: null, alreadyCreated: true}`. Đặt lại PIN trả `{pin: null, alreadyCreated: true}`. Không sinh lại PIN. Nếu mất phản hồi đầu, giáo viên cần đặt lại PIN bằng khóa mới. Cùng khóa khác nội dung trả `409 IDEMPOTENCY_MISMATCH`. Lệnh đang xử lý trả `429 RATE_LIMITED`.
- Đặt lại PIN xóa bộ đếm và khóa tạm của §2, giữ trạng thái giáo viên đặt. Khóa tài khoản thu hồi phiên làm mới và ẩn hồ sơ khi đăng nhập, trả `INVALID_CREDENTIALS` theo §2 (vẫn áp dụng giới hạn thử và khóa tạm). JWT đã cấp có thể còn hạn đến lúc hết hiệu lực. Nên gửi khóa khi đổi trạng thái để lần thử lại không ghi đè thay đổi sau đó.

## 8. Vận hành

| Tên | Loại | Request | Ghi chú |
| --- | --- | --- | --- |
| `log_client_error` | RPC công khai, anon hoặc học sinh | `{clientVersion, scene, message, stack, idempotencyKey}` | 20 lỗi/phút/người, anon chung một hạn mức |
| `log_pilot_event` | RPC công khai, học sinh | `{kind, payload, idempotencyKey}` | 60 sự kiện/phút/học sinh |

Cả hai trả `{}`. Học sinh phải đang hoạt động trong lớp chưa lưu trữ. Server lấy chủ thể từ `auth.uid()`. Riêng lỗi trước đăng nhập được gửi không có Bearer, lưu `user_id` null. Khóa UUID v4 nằm trong body, lưu trên từng bảng theo chủ thể. Gửi lại cùng nội dung đã chuẩn hóa trả `{}` kể cả khi hết hạn mức. Đổi nội dung trả `IDEMPOTENCY_MISMATCH`. Client cũ bỏ khóa khi gửi lỗi sẽ được cấp khóa mới mỗi lần gọi. Cửa sổ trượt 60 giây, `RATE_LIMITED` kèm `retryAfterSeconds=60`.

Payload pilot là object tối đa 2048 byte UTF-8 theo `jsonb::text`. Bắt buộc đúng các khóa dưới đây. ID dùng UUID chữ thường có dấu gạch nối. Sai kiểu, thừa khóa hoặc sai loại sự kiện trả `VALIDATION_FAILED`. Không gửi đáp án hay văn bản tự do.

| kind | payload | Thời điểm |
| --- | --- | --- |
| `session_start` | `{sessionId}` | Vào phiên sau xác thực, sinh UUID mới |
| `session_end` | `{sessionId, durationSeconds}` | Kết thúc phiên, số giây nguyên 0–99999999 đo tại client |
| `reconnect` | `{sessionId}` | Kết nối lại trong phiên |
| `attempt_start`, `attempt_end` | `{attemptId}` | Server xác nhận bắt đầu hoặc kết thúc lượt |
| `mission_complete` | `{assignmentId}` | Server xác nhận lần đầu đạt yêu cầu học của nhiệm vụ |
| `practice_return` | `{assignmentId}` | Bắt đầu lượt luyện lại bài đã làm |

Hai loại cuối phục vụ T-704. Dữ liệu tự báo chỉ dùng thống kê. Tuần tính theo giờ nhận trên máy chủ và múi giờ lớp, xem `docs/ops/PILOT_QUERIES.sql`. Ghi lỗi chỉ gửi phiên bản, mã màn, mã lỗi và stack đã lọc, tránh token, dữ liệu cá nhân, đề và bài làm. Server cắt lần lượt ở 64, 128, 768 ký tự và phần stack còn vừa tổng 4096 byte UTF-8.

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
| `content/examples/api/*.json` | request/response mẫu mỗi endpoint mục 2–7 | T-211 và T-210 (trận v2), CX-2 kiểm khớp |
| `content/test-vectors/repair.json` | phân loại hư, trần và chia phí | T-205b |
| `content/test-vectors/audit/matched.json` | log phát lại chiến đấu | T-206 |

## 11. Phân định EF và RPC nội bộ (T-304)
1. EF chấm bằng TypeScript. Chỉ `service_role` được gọi `game_command` để đọc dữ liệu và xác nhận giao dịch, `game_audit` để xuất log cho T-206. Các hàm hỗ trợ `app.game_context` và `app.game_reward` cũng là nội bộ.
2. Client dùng EF `get-attempt-state` theo §5. `attempt-start` có thể gửi thêm `configVersion` để kiểm trước khi tạo lượt. Khi bỏ qua trường này, client đối chiếu bản trả về trước khi chạy sim.
3. EF `auth-login` dùng RPC nội bộ `game_login` và bộ đếm theo username trong PostgreSQL. Ngưỡng lấy từ `app_config.login_max_failures` (mặc định 5). Mỗi username được bắt đầu tối đa 15 lần trong một phút, mỗi lần chỉ có một yêu cầu xác thực đang xử lý. Khi tạo hoặc đặt lại tài khoản, dùng mật khẩu Supabase là PIN nối trực tiếp với secret `DTT_PIN_PEPPER`.
