# Luật game (chính thức) — bản 0.1

Trạng thái: **v0.1 — PM duyệt 28/11/2026 (P-28, P-29, P-30)**; **§3 viết lại theo trận v2 (D-29, 12/12/2026) — nháp chờ PM duyệt**. Sau khi duyệt, đổi luật = mục mới trong `docs/ai/DECISIONS.md`.

Nguồn: [PROJECT_BRIEF](../context/PROJECT_BRIEF.md) (bất biến mục 6), [DECISIONS](../ai/DECISIONS.md), [legacy game-rules](../sources/legacy-v1/game-rules.md), [legacy decisions](../sources/legacy-v1/decisions.md) (DEC-026, DEC-028, DEC-033, DEC-036). Trị số nằm trong `content/config/*.json` (mỗi file có `configVersion`); tài liệu này giải thích **luật**, file JSON là **nguồn số**. Mục ghi `(Q-xx)` là mặc định theo khuyến nghị CL-1, PM duyệt cùng tài liệu (P-28); PM đổi được bằng quyết định mới.

Quy ước: "phải" = bắt buộc, kiểm bằng test; "server" = Supabase (Edge Function/RPC); "client" = game Unity.

---

## 1. Từ vựng và định danh

| Khái niệm | ID | Ghi chú |
| --- | --- | --- |
| Lớp ↔ khu vực đại dương | `classId` ↔ `regionId` | 1–1 trong 0.1 |
| Học sinh ↔ đảo | `studentId` ↔ `islandId` | 1–1, đảo cố định trong khu vực |
| Bộ đề | `questionSetId` | có `rewardScopeId` ổn định qua mọi phiên bản (D-08) |
| Phiên bản bộ đề | `setVersionId` | bất biến sau khi nhập; giao việc đóng băng phiên bản |
| Yêu cầu kiến thức | `requirementId` | đơn vị đếm (bất biến #2) |
| Câu theo phiên bản | `questionVersionId` | gốc hoặc biến thể của một requirement |
| Lần giao | `assignmentId` | bộ đề → lớp; loại `mission` hoặc `contest` |
| Contest | `contestId` | gắn 1–1 với một assignment loại `contest` |
| Lượt chơi | `attemptId` | một lần vào nhiệm vụ; seed do server cấp |

Quân, công trình, quái dùng ID kỹ thuật (`archer`, `workshop`…), không dùng tên hiển thị làm khóa.

## 2. Học và chấm

### 2.1 Dạng câu và chấm
| Dạng | Đáp án lưu | Luật chấm |
| --- | --- | --- |
| `singleChoice` | `correctOptionId` | đúng khi `optionId` trùng; đúng **một** lựa chọn đúng |
| `trueFalse` | `correctAnswer: bool` | so sánh bool |
| `shortAnswer` | `acceptedAnswers[]` + cờ `trimEdges`, `ignoreCase`, `collapseSpaces` | chuẩn hóa Unicode **NFC**, áp cờ theo câu, so khớp nguyên chuỗi với một đáp án hợp lệ |

- Mặc định `trimEdges: true`, `ignoreCase: false`, `collapseSpaces: false` (nội dung Python nhạy hoa/thường và khoảng trắng).
- Không thực thi chuỗi học sinh nộp; không chấm bằng AI.
- **Server chấm** (bất biến #6). Client chỉ chấm trong mock Development, và phải qua `content/test-vectors/grading.json`.
- Đề gửi xuống client **không** kèm đáp án.

### 2.2 Tiến trình một requirement
```text
Original ─đúng─▶ FirstTry (đạt ngay)
Original ─sai──▶ Feedback (lời giải + đáp án đúng (Q-10)) ─▶ Variant
Variant  ─đúng─▶ AfterRetry (đạt sau sửa)
Variant  ─sai──▶ Feedback ─▶ NotMet (chưa đạt) ─▶ requirement tiếp theo
```
- Số lần làm biến thể sau câu sai: `learning.equivalentRetryLimit` = 1 → không lặp vô hạn.
- Không chuyển câu khi kết quả câu đang nộp chưa về (`SubmitPending`).
- Mỗi requirement có kết quả cuối cùng một lần trong attempt; nộp lại câu đã chấm trả về kết quả cũ (idempotent).
- Câu đã lộ đáp án (sau Feedback) không dùng lại làm bằng chứng trong cùng attempt.

### 2.3 Hoàn thành học (ngưỡng)
- Bộ đề khai báo `passThreshold` (số requirement khác nhau đạt tối thiểu) và `mandatoryRequirementIds`.
- **Đạt ngưỡng học** = (số requirement `FirstTry` + `AfterRetry`) ≥ `passThreshold` **và** mọi requirement bắt buộc đã đạt.
- Bộ mẫu: 8 requirement, ngưỡng 6, nhóm 3/3/2 trước ba đợt.
- Kết quả học **không** đọc từ kết quả trận (bất biến #1). Đạt ngưỡng được ghi ngay khi xảy ra, không đợi hết trận.

### 2.4 Chọn câu
- Lượt đầu tiên của bộ đề: câu gốc của mỗi requirement; sai → biến thể đầu tiên.
- Luyện tập (mục 5.3): mỗi requirement lấy biến thể **chưa dùng gần nhất** của học sinh đó (xoay vòng theo thứ tự biến thể); bộ đề phải có ≥ 2 biến thể/requirement để luyện tập không cạn.
- Thứ tự requirement trong nhóm theo `order` của bộ đề (tất định, không ngẫu nhiên trong 0.1).

## 3. PvE — phòng thủ đảo (trận v2, D-29 — **nháp chờ PM duyệt**)

> Thay bản v1 (5 robot đứng trên bệ, quái đi một hàng, P-16/P-29). Trị số trong mục này là **giá trị khởi điểm** để CX-1 cân bằng ở sim; số quái mỗi đợt chốt sau spike S-07. Nguồn số cuối cùng: `content/config/combat.json` schema 2.

### 3.1 Luồng (giữ v1)
```text
MissionPreview → Preparing
  → [Questions(nhóm w) → Deploying(w) → WaveRunning(w)] × 3 đợt
WaveRunning(w) ─Nhà chính hết máu─▶ CombatLost → Review
WaveRunning(cuối) ─hết quái─▶ CombatWon → Review
Review → Result (gồm báo cáo hư hại công trình) → Island
```
- Chỉ `WaveRunning` chạy mô phỏng; câu hỏi và triển khai **dừng** trận. Không giới hạn thời gian theo câu (bất biến #4). Trong `WaveRunning` người chơi **chỉ xem** (không ra lệnh) — sức mạnh không phụ thuộc tốc độ bấm.
- Thua giữa chừng: nhóm câu chưa làm sang `Review`, vẫn chấm, không cấp tiếp viện.

### 3.2 Chiến trường
- Lưới đảo 24×14, mỗi ô 2 m. Nhà chính chiếm 2×2 ô, lấy ô (21,6) làm góc dưới trái. Tầm đánh và bán kính bảo vệ tính tới điểm gần nhất trên hình chữ nhật của Nhà chính.
- Ba lối vào trên viền tường gồm cổng chính (0,3) đi qua được và hai khe đổ bộ ở bãi biển (8,0), (19,13). Quái sinh tại ô lối vào. Cấm xây đè lên lối vào, cổng hoặc ba điểm tập kết, kể cả khi chỉ một phần công trình phủ ô cấm. Bến tàu có thể đặt sát khe về phía đất liền.
- Nhiệm vụ, luyện tập, contest và lượt bù đều dùng **công trình thật của đảo** học sinh (vị trí, cấp) làm vật cản/mục tiêu. Chụp bố cục khi bắt đầu lượt và giữ nguyên khi tiếp tục (D-34).
- Ô Nhà chính, bệ tháp (kể cả bệ trống), công trình hoặc tường còn máu: **chặn đường đi** (quái phải vòng hoặc đập). Ô đường lát chỉ là trang trí, không bắt buộc quái đi theo.

### 3.3 Tiếp viện (thuộc lượt — bất biến #3, giữ v1)
- Đầu attempt: `reinforcement.initial`; mỗi requirement đạt trong `Questions`: +`perRequirementMet`, một lần cho mỗi `(attemptId, requirementId)`.
- Chỉ tiêu trong `Deploying`; dư mang sang đợt sau của cùng attempt; hết attempt thì mất. Server tính số dư.

### 3.4 Phòng thủ: tháp máy và tiểu đội
**Tháp máy** (đặt trên 5 bệ cố định; một tháp/bệ; không bán, không dời trong attempt):

| Tháp | ID | Giá | Tấn công | Đặc tính |
| --- | --- | --- | --- | --- |
| Tháp nỏ | `bolt_tower` | 3 | đơn mục tiêu, bắn nhanh | bắn được quái bay |
| Tháp pháo | `cannon_tower` | 4 | vùng | xuyên giáp |
| Tháp băng | `frost_tower` | 3 | đơn mục tiêu | làm chậm có hạn |

- Nâng tháp: `upgrade.cost` = 3 tiếp viện/lần, +50% sát thương mỗi cấp, tối đa cấp 3; reset khi hết attempt (giữ P-16). Tháp có máu; quái có thể đập tháp; tháp hết máu → tắt tới hết đợt, đầu `Deploying` sau hồi đầy (tháp là đồ trong trận, không phải tài sản).

**Tiểu đội robot** (mua trong `Deploying`, xuất từ Doanh trại, đi tới **điểm tập kết** người chơi chọn):

| Tiểu đội | ID | Giá | Số robot | Vai trò |
| --- | --- | --- | --- | --- |
| Cận vệ | `guard_squad` | 4 | 4 | cận chiến, máu cao, giữ chân quái |
| Xạ thủ | `archer_squad` | 4 | 3 | đánh xa đơn mục tiêu, bắn được quái bay |
| Pháo thủ | `cannon_squad` | 5 | 2 | đánh xa vùng, xuyên giáp |
| Pháp sư băng | `frost_squad` | 4 | 2 | đánh xa, làm chậm |

- Số tiểu đội tối đa cùng lúc = `squads.maxByBarracksLevel` (cấp 1: 2, cấp 2: 3, cấp 3: 4).
- Robot xuất hiện ở ô trống cạnh Doanh trại có đường tới điểm tập kết. Nếu không có cửa phù hợp, dùng ô cạnh Nhà chính, cuối cùng là chính điểm tập kết. Robot tự đuổi quái theo §3.6. Robot hết máu thì **ngã** tới hết attempt (mất). Đầu mỗi `Deploying`: robot còn sống **hồi đầy máu**; người chơi được đổi điểm tập kết miễn phí.
- Không nâng tiểu đội trong 0.1 (giữ đơn giản); Xưởng +% sát thương áp cho cả tháp và robot (kể cả contest).

### 3.5 Quái và đợt
| Quái | ID | Đặc tính |
| --- | --- | --- |
| Thường | `normal` | — |
| Nhanh | `fast` | máu thấp, chạy nhanh |
| Trâu | `tank` | giáp, chậm |
| Phá thành | `breaker` | sát thương lên công trình/tường ×3, ưu tiên công trình |
| Bay (sau, nhóm B) | `flyer` | bỏ qua tường/vật cản; chỉ `bolt_tower` và `archer_squad` bắn được |

- Đợt 1–3: số quái **19/30/40**, sinh theo chuỗi khai báo trong config, chia đều ba lối (7/6/6, 10/10/10, 14/13/13). Mỗi lối nhận tối đa 40% tổng quân theo lịch, chênh tối đa một con. Tại bến đổ bộ, một thuyền thả một nhóm 4–6 quái.
- Giáp trừ phẳng mỗi đòn không xuyên giáp, tối thiểu 1. Làm chậm không cộng dồn, trúng lại làm mới.
- Mỗi quái có máu, sát thương, tốc độ, tầm đánh, hồi chiêu, `structureDamagePct` (sát thương lên công trình theo %).
- Quái mặt đất chỉ đánh Nhà chính khi hết mục tiêu bảo vệ (§3.6). Nhà chính hết máu → thua. Máu Nhà chính `baseHp` (trị số mới, hiển thị ×10).

### 3.6 Di chuyển và chọn mục tiêu (tất định)
- Dijkstra nhiều nguồn từ các ô kề công trình hoặc tháp sống trong `flow.hallGuardRadiusMm` quanh Nhà chính. Khi hết các mục tiêu bảo vệ này, chuyển nguồn sang ô kề Nhà chính. Tính lại khi công trình, tường hoặc tháp bị phá. Ô trống và cổng giá 1, tường giá `flow.wallCellCost`, công trình giá `flow.buildingCellCost`. Nhà chính và bệ tháp không thể đi xuyên. Khi nhiều hướng bằng giá, xoay thứ tự theo `spawnId % 3`.
- Quái mặt đất xét lần lượt mỗi tick
  1. Đuổi hoặc đánh robot gần nhất trong `aggroMm` có đường tới.
  2. Phá vật cản sống nếu nó nằm ngay ô kế tiếp trên trường hướng. Đây là trường hợp duy nhất đánh tường.
  3. Chọn công trình hoặc tháp sống gần nhất theo độ dài đường đi trong `buildingAggroMm`. Phá thành (`breaker`) bỏ giới hạn này. Loại tường và cổng khỏi danh sách.
  4. Đi theo trường hướng, tới ô kề thì áp sát và đánh mục tiêu.
- Robot chọn quái gần nhất trong `squads.aggroMm` quanh mình, miễn quái còn trong `squads.leashMm` quanh điểm tập kết và robot có thể đánh loại quái đó. Ngoài tầm đánh thì đuổi, hết mục tiêu thì về tập kết.
- Khi đuổi, tiếp cận công trình hoặc về tập kết, dùng BFS bốn hướng qua ô trống theo thứ tự dưới, trái, phải, trên. Lưu đường theo ô đích tới khi vật cản thay đổi. Mỗi tick chỉ đi trên một trục, các đơn vị có thể cùng ô. Quái bay vẫn bay thẳng tới Nhà chính và bỏ qua vật cản, mục tiêu bảo vệ.
- Tháp ưu tiên quái trong tầm có khoảng cách trường hướng nhỏ nhất, sau đó khoảng cách bình phương nhỏ nhất rồi `spawnId` nhỏ nhất.
- Thứ tự tick: sinh quái → tính lại trường hướng nếu cần → quái chọn mục tiêu/di chuyển → robot chọn mục tiêu/di chuyển → hồi chiêu/tấn công (tháp theo `slotId`, rồi robot, rồi quái, theo `entityId`) → áp sát thương → loại đơn vị chết, công trình đổ nát → kiểm thắng/thua.
- Mọi trị số nguyên (mm, ms bội tick, %); PRNG `XorShift32(seed)` nếu cần; công thức sát thương giữ v1: `dmg = base × (100 + workshopPct) × (100 + 50×(level−1)) / 10000`, không xuyên giáp `max(1, dmg − armor)`; lên công trình nhân `structureDamagePct/100`.

### 3.7 Công trình trong trận và hư hại sau trận (D-29)
- Mỗi công trình có máu trong trận theo loại và cấp (`structures` trong config). Tường/cổng viền đảo là **đồ của mẫu chiến trường**: hồi nguyên sau mỗi trận, không tốn gì.
- Tác dụng trong trận: Tháp canh tự bắn như tháp nỏ cấp 1 (tầm ngắn); Doanh trại là cửa xuất quân (đổ nát → tiểu đội mới xuất từ Nhà chính); Xưởng bị đổ nát **không** mất % sát thương trong trận đang diễn ra (snapshot đầu attempt). Nhà dân, kho, cây, thùng… chỉ là vật cản có máu.
- **Sau trận** (thắng hoặc thua; nhiệm vụ thường, luyện tập và lượt bù), mỗi công trình nhận trạng thái theo máu thấp nhất trong attempt: `intact` (> 50%), `damaged` (1–50%), `ruined` (0).
- **Sửa** (trên đảo, bất kỳ lúc nào): `damaged` = `repair.damagedPct` (5%) giá trị công trình, `ruined` = `repair.ruinedPct` (15%); giá trị = tổng giá đã trả cho các cấp (công trình khởi đầu dùng `repair.baseValue` theo loại); làm tròn lên, tối thiểu 1. **Tổng phí sửa phát sinh từ một attempt ≤ `repair.maxPerAttempt` (20 vật liệu)** — vượt thì giảm đều theo tỉ lệ.
- Chưa sửa **vẫn chơi được**: không mất công trình, không giảm cấp, không giảm điểm xây dựng/cấp đảo; hiển thị nứt/khói/đổ nát; công trình `damaged` vào trận sau với 50% máu, `ruined` vào trận sau với 25% máu và **không** có tác dụng trận (Tháp canh không bắn, Doanh trại không xuất quân); không nâng cấp được tới khi sửa. Xưởng `ruined` → không cộng % sát thương ở attempt mới tới khi sửa.
- Contest tính điểm áp dụng cùng mức máu đầu trận và hiệu ứng công trình như nhiệm vụ. Kết thúc hoặc khóa lượt giữ nguyên trạng thái và phí sửa trên đảo.
- Không có hư hại khi chưa có đợt nào chạy (thoát ở `Questions` đợt 1); attempt bỏ dở quá hạn (3.10) không tạo hư hại.
- Sửa là giao dịch server: kiểm số dư, trừ vật liệu + đổi trạng thái **nguyên tử**, gửi lại không trừ trùng (bất biến #6).

### 3.8 Xác thực trận — C+ (P-07, Q-23, cập nhật v2)
- Server cấp seed, ghi snapshot cấu hình (`configVersion`, bố cục và cấp công trình dùng trong trận, trạng thái hư hại đầu trận, cấp Xưởng có hiệu lực).
- **Lệnh triển khai do server kiểm và ghi trước mỗi đợt**: đủ tiếp viện, bệ hợp lệ/trống, loại tháp, cấp ≤ 3, số tiểu đội ≤ trần, điểm tập kết hợp lệ, đúng pha. Sai → từ chối.
- Kết quả mỗi đợt do client báo: `townHallHpAfter`, số quái chết theo loại, robot còn sống theo tiểu đội, máu thấp nhất của từng công trình, `simHash`. Server **từ chối** kết quả không thể (máu Nhà chính tăng hoặc âm; chết > sinh; robot sống lại; máu công trình tăng trong attempt; thắng khi Nhà chính 0) và **gắn cờ** kết quả đáng ngờ (thắng khi không triển khai gì; không hư hại công trình nào khi thua). Audit `sim/BalanceRunner --audit` chạy lại log sau buổi.
- Phí sửa tính **ở server** từ trạng thái hư hại đã nhận, theo 3.7 (có trần). Giới hạn đã biết: client có thể báo ít hư hại hơn thật — chỉ phát hiện ở audit; chấp nhận cho pilot.

### 3.9 Snapshot, checkpoint, khôi phục (bất biến #7, giữ v1)
- `attempt-start` chụp như 3.8. Xây/nâng/sửa sau đó chỉ áp dụng attempt mới.
- Server lưu sau mỗi câu được chấm, sau lệnh triển khai, sau kết quả mỗi đợt. Mất mạng → `Reconnecting`, khóa ghi, trận dừng; nối lại → chạy lại đợt hiện tại từ đầu với quân đã xác nhận và trạng thái đầu đợt.
- Mỗi học sinh tối đa một attempt mở cho mỗi assignment.

### 3.10 Bỏ dở
- Attempt bỏ dở quá `learning.attemptAbandonHours` (12 giờ) → server đóng, giữ kết quả học, không thưởng chiến đấu, không tạo hư hại.

### 3.11 Cân bằng mục tiêu (kiểm ở sim, bộ mẫu 8 requirement)
- 0 triển khai → thua ở đợt 1 hoặc 2.
- Đạt 0–3/8 → thua với mọi chiến thuật mẫu.
- Đạt 6/8 → có chiến thuật thắng.
- Đạt 8/8 → thắng, Nhà chính còn ≥ 70% máu với chiến thuật hợp lý.
- Thua đợt 3 với chiến thuật hợp lý → tổng phí sửa điển hình ≤ 50% `repair.maxPerAttempt`; thắng 8/8 → phí sửa điển hình ≤ 5 vật liệu.
- Trận mỗi đợt kéo dài 45–90 s ở tốc độ 1×.

## 4. Nhiệm vụ thường

- Giáo viên giao một phiên bản bộ đề cho lớp (`assignment.kind = mission`), có thể đặt hạn chót. Quá hạn vẫn làm được, báo cáo đánh dấu "trễ" (P-30).
- Hoàn thành nhiệm vụ = đạt ngưỡng học (mục 2.3). Thắng trận là điều kiện riêng cho thưởng chiến đấu.

## 5. Kinh tế

### 5.1 Ba loại tài nguyên độc lập
| Loại | Phạm vi | Lưu |
| --- | --- | --- |
| Tiếp viện | trong một attempt | trạng thái attempt |
| Vật liệu | lâu dài, mỗi học sinh một ví | `wallet` + sổ giao dịch append-only, không âm |
| Huy hiệu contest | lâu dài, chỉ hiển thị | `badge` |

### 5.2 Thưởng lần đầu theo bộ đề (D-08, D-15)
| Điều kiện | Vật liệu | Khóa một lần |
| --- | --- | --- |
| Lần đầu đạt ngưỡng học của bộ đề | 80 | `(studentId, rewardScopeId, "learning")` |
| Lần đầu thắng trận của bộ đề | 20 | `(studentId, rewardScopeId, "combat")` |

- Hai điều kiện độc lập: đạt học nhưng thua vẫn nhận 80; thắng nhưng chưa đạt học nhận 20; lượt sau hoàn thiện phần còn lại.
- `attemptId` không nằm trong khóa; giao lại bộ đề, đổi phiên bản, đổi lớp → không nhận lại.
- Ghi giao dịch và đánh dấu khóa trong **cùng transaction**.

### 5.3 Luyện tập (D-15)
- Là attempt trên bộ đề mà học sinh đã có khóa `learning`. Dùng biến thể (mục 2.4); chiến đấu bình thường.
- Mỗi attempt luyện tập đạt ngưỡng học: +10, ghi ngay khi đạt; tối đa 30/ngày → 3 lượt có thưởng.
- Ngày = ngày lịch theo múi giờ lớp (mặc định `Asia/Ho_Chi_Minh`), đổi lúc 00:00. Khóa `(studentId, serviceDay, slot 1..3)`.
- Quá trần vẫn được luyện tập, không thưởng; UI báo còn bao nhiêu lượt có thưởng hôm nay.
- Thắng trận luyện tập không có thưởng chiến đấu.

### 5.4 Nguồn khác
- Thưởng hạng contest: mục 7.4.
- Chấm lại do đáp án sai (mục 9): cấp bù phần thiếu, **không thu hồi** phần thừa (Q-21).
- Không mua bán, tặng, chuyển, cướp vật liệu (bất biến #5). Không phạt khi thua/sai/vắng.

## 6. Đảo, xây và nâng

### 6.1 Khu đất
- Lưới `island.grid` **24×14 ô** (48×28 m; PM nới từ 16×10 ngày 10/12/2026, D-27), mỗi ô 2 m; một số ô bị chặn cố định (biển, đường quái, ô quân). Ô hợp lệ khai báo trong dữ liệu mẫu chiến trường/đảo.
- Khởi đầu (miễn phí, không tính điểm xây dựng): Nhà chính cấp 2 (cố định cuối đường quái), Doanh trại cấp 1, Kho cấp 1.

### 6.2 Danh mục
Nguồn số trong `content/config/island.json`. Xây đủ số lượng tối đa và nâng hết cấp của 20 loại công trình tốn **1.935 vật liệu**, gồm 725 vật liệu cho nhóm B (D-30).

| ID | Tên | Giá theo cấp | Tối đa | Tác dụng |
| --- | --- | --- | --- | --- |
| `town_hall` | Nhà chính | khởi đầu cấp 2; cấp 3: 120; cấp 4: 200 | 1, không dời | Giới hạn cấp các công trình khác |
| `workshop` | Xưởng | xây 60; cấp 2: 30; cấp 3: 80 | 1 | +15% sát thương mỗi cấp (kể cả contest) |
| `barracks` | Doanh trại | khởi đầu cấp 1; cấp 2: 70; cấp 3: 120 | 1 | Cửa xuất quân; cấp → số tiểu đội tối đa (3.4) |
| `storage` | Kho | khởi đầu cấp 1; cấp 2: 50; cấp 3: 90 | 1 | Uy tín |
| `dock` | Bến thuyền | 80 | 1, ô mép đảo | Uy tín |
| `watchtower` | Tháp canh | 60 | 2 | Uy tín; trong trận tự bắn (3.7) |
| `house` | Nhà dân | 25 | 3 | Trang trí |
| `crystal` | Pha lê | 15 | 3 | Trang trí |
| `tree` | Cây | 10 | 4 | Trang trí |
| `crate` | Thùng hàng | 5 | 6 | Trang trí |

Nhóm B (D-30)

| ID | Tên | Ô | Giá theo cấp | Tối đa | Điều kiện | Tác dụng |
| --- | --- | --- | --- | --- | --- | --- |
| `library` | Thư viện | 2×2 | xây 70, cấp 2 giá 60, cấp 3 giá 100 | 1 | Nhà chính ≥ cấp 2 | Uy tín |
| `forge` | Lò rèn | 2×2 | xây 60, cấp 2 giá 50, cấp 3 giá 90 | 1 | Nhà chính ≥ cấp 2 | Uy tín |
| `windmill` | Cối xay gió | 2×2 | 45 | 1 | — | Uy tín (cánh quay) |
| `fountain` | Đài phun nước | 2×2 | 30 | 1 | — | Trang trí |
| `dock_grand` | Cầu cảng lớn | 2×4 | 90 | 1 | Ít nhất một ô kề cạnh với Bến thuyền đang đặt trên đảo (4 hướng, không tính chéo) | Uy tín, thay hình Bến thuyền khi đặt cạnh |
| `statue` | Tượng học sinh | 1×1 | 20 | 2 | — | Trang trí |
| `torch` | Đuốc | 1×1 | 5 | 6 | — | Trang trí |
| `fence_long` | Hàng rào dài | 1×2 | 5 | 6 | Chỉ đặt trên ô xây, không chặn đường quái | Trang trí |
| `cart` | Xe hàng | 1×1 | 10 | 2 | — | Trang trí |
| `class_flag` | Cờ lớp | 1×1 | 10 | 1 | — | Trang trí (màu lớp) |

- Cấp của công trình khác ≤ cấp Nhà chính.
- Kiểm tra các ô sau khi xoay trên bố cục cuối cùng. Bến thuyền đang cất không tính. Muốn cất Bến thuyền, phải cất Cầu cảng lớn trước.
- Công trình trang trí và uy tín nhóm B chỉ cộng điểm xây dựng, **không cộng sức mạnh chiến đấu hay tăng thưởng**. Trong trận v2 mọi công trình là vật cản có máu và có thể hư (3.7).
- Công trình hư: sửa trên đảo tốn vật liệu có trần (3.7); chưa sửa vẫn giữ cấp, giữ điểm xây dựng.

### 6.3 Thao tác
```text
Catalog → Preview → Valid | Invalid(lý do) → ConfirmPending → Committed | Rejected(lý do)
```
- Preview hiện chi phí, số dư sau giao dịch, điều kiện thiếu; hủy preview miễn phí.
- Server kiểm: giới hạn số lượng, cấp Nhà chính, ô hợp lệ, không chồng, số dư, phiên bản bố trí (`islandVersion`); trừ tiền + ghi công trình **nguyên tử**.
- Nâng: hoàn thành ngay sau xác nhận.
- Di chuyển/xoay: chỉnh trên bản nháp, **Lưu** gửi cả bố trí một lần; miễn phí; giữ cấp. Hủy → về bố trí đã lưu.
- Cất (trừ Nhà chính, Doanh trại, Kho): bỏ khỏi lưới, giữ cấp, không hoàn tiền; đặt lại miễn phí.
- Không xóa công trình thiết yếu; không bán công trình.

### 6.4 Điểm xây dựng và cấp đảo
- **Điểm xây dựng** = tổng vật liệu đã chi cho công trình còn sở hữu (kể cả đang cất), không tính giá trị khởi đầu (D-13, DEC-035).
- **Cấp đảo** (chỉ hiển thị, (Q-08)): theo mốc điểm xây dựng trong `island.json` (`islandLevelThresholds`).

### 6.5 Tên đảo (Q-22)
- Học sinh đặt lần đầu (2–24 ký tự sau NFC + trim, lọc từ cấm `content/config/name-blocklist.txt`); sau đó chỉ giáo viên sửa.
- Chưa đặt: "Đảo của <tên>".

## 7. Contest đặc biệt

### 7.1 Vòng đời
```text
Draft → Scheduled (giáo viên đặt thời lượng) → Open (giáo viên bấm mở) → Closed (giáo viên đóng | hết giờ server) → Finalized (tự động ngay sau Closed (Q-17))
```
- Server giữ đồng hồ; `closesAt = openedAt + duration`. Hết giờ server tự đóng kể cả khi không ai online (`pg_cron`, idempotent).
- Mở lại sau khi đóng: không cho phép.

### 7.2 Tham gia
- Học sinh có **một attempt tính điểm**, bắt đầu khi contest `Open`. Không có lượt thứ hai tính điểm.
- Chiến đấu trên đảo của học sinh theo §3.2 và §3.7, gồm cả Xưởng. Contest không gây thêm hư hại (D-34).
- Contest đóng khi attempt đang dở: attempt bị khóa ở trạng thái đã xác nhận cuối; requirement chưa làm = chưa đạt; không có thưởng thắng nếu trận chưa xong; máu Nhà chính = giá trị sau đợt đã xác nhận cuối (chưa đánh đợt nào thì dùng máu đầu lượt).

### 7.3 Điểm (D-17)
`điểm = 10 × số FirstTry + 6 × số AfterRetry + baseHp còn lại (0–10) + 20 nếu thắng`
- Không có thành phần thời gian/tốc độ (bất biến #4).
- Đồng điểm đồng hạng (xếp hạng kiểu 1, 1, 3). Bảng sắp theo điểm giảm dần, cùng điểm theo tên.

### 7.4 Thưởng
- Hoàn thành (đạt ngưỡng học) → thưởng như nhiệm vụ thường theo khóa bộ đề (mục 5.2): nhận 80/20 nếu chưa có, nếu đã có thì nhận như một lượt luyện tập (10, theo trần ngày) (Q-17).
- Khi Finalized: top 3 theo hạng nhận +30/+20/+10 và huy hiệu vàng/bạc/đồng; mọi người đồng hạng nhận thưởng của hạng đó. Khóa `(studentId, contestId, "rank")`. Chỉ người có điểm > 0 mới vào top.
- Huy hiệu hiện trên đảo và bảng, không cộng sức mạnh.

### 7.5 Vắng mặt
- Sau Finalized, contest thành nhiệm vụ thường cho em **chưa bắt đầu** attempt: nhận thưởng hoàn thành cơ bản, không vào bảng contest, không thưởng hạng, áp dụng hư hại như nhiệm vụ thường.

## 8. Khu vực lớp và xếp hạng

- Mỗi lớp một khu vực, tối đa 16 đảo trong 0.1, vị trí theo thứ tự tạo tài khoản (Q-11).
- Học sinh thấy mọi đảo cùng khu vực, không thấy lớp khác. Thông tin công khai: tên thật, tên đảo, công trình và cấp, cấp đảo, điểm xây dựng và hạng, số nhiệm vụ/contest đã hoàn thành, huy hiệu, online, hoạt động gần đây.
- **Không** công khai: kết quả từng câu, báo cáo kỹ năng, số dư vật liệu.
- Thăm đảo bạn: chỉ xem.
- Online = `lastSeen` trong `region.onlineWindowSeconds` (30 s); client gửi nhịp khi polling (P-19, 3–5 s).
- Bảng chính: điểm xây dựng, đồng điểm đồng hạng, cùng hạng theo tên. Bảng phụ: số contest đã hoàn thành.
- Hoạt động do server ghi sau commit: hoàn thành nhiệm vụ, hoàn thành contest, xây/nâng, nhận huy hiệu, vượt hạng. Client không tự tạo hoạt động.

## 9. Sửa đề sau khi đã có lượt làm

- Phiên bản bộ đề bất biến. Sửa = phiên bản mới; giáo viên/PM chọn chấm lại các lượt của phiên bản cũ.
- Chấm lại chỉ đổi kết quả học (`RequirementResult`), giữ lịch sử gốc. Nếu lượt nay đạt ngưỡng mà trước chưa đạt → cấp bù 80 theo khóa bộ đề (nếu chưa có). Không thu hồi vật liệu, không gỡ công trình (Q-21).
- Không chấm lại kết quả trận.

## 10. Mạng và phiên

- Chỉ chơi online; không làm bài offline (bất biến #7).
- Mọi lệnh ghi mang `idempotencyKey`; gửi lại cho kết quả cũ, không sinh giao dịch trùng.
- `minClientVersion`: client cũ bị yêu cầu cập nhật.
- Phiên đăng nhập hết hạn giữa attempt → đăng nhập lại, tiếp tục attempt.

## 11. Ngoài phạm vi 0.1 (ẩn hẳn, P-15)
PvP (đặc tả lưu ở legacy), boss, mở khóa bản thiết kế theo mốc, anh hùng triệu hồi (DEC-045 cũ), phong cách đảo chọn được (DEC-044 cũ), mẫu chiến trường riêng từng đảo, khóa học/mốc trên web.

## 12. Bảng kiểm nhanh với bất biến

| Bất biến | Luật bảo đảm |
| --- | --- |
| #1 học tách chiến đấu | 2.3, 5.2 (hai khóa riêng) |
| #2 đếm requirement | 2.2–2.3, 3.3 |
| #3 tiếp viện thuộc lượt | 3.3–3.4, 5.1 |
| #4 không tốc độ | 3.1, 7.3 |
| #5 không mất tài sản | 3.7 (hư có trần, không mất công trình/cấp), 5.4, 6.3 |
| #6 server xác nhận | 2.1, 3.7, 5.2, 6.3 (C+: giữ một phần cho kết quả trận) |
| #7 mất mạng | 3.8, 10 |
| #8 asset | ngoài tài liệu này (ASSET_SOURCING) |
