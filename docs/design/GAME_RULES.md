# Luật game (chính thức) — bản 0.1

Trạng thái: **v0.1 — PM duyệt 28/11/2026 (P-28, P-29, P-30)**. Sau khi duyệt, đổi luật = mục mới trong `docs/ai/DECISIONS.md`.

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

## 3. PvE — phòng thủ đảo

### 3.1 Luồng
```text
MissionPreview → Preparing
  → [Questions(nhóm w) → Deploying(w) → WaveRunning(w)] × số đợt
WaveRunning(w) ─Nhà chính hết máu─▶ CombatLost → Review
WaveRunning(cuối) ─hết quái─▶ CombatWon → Review
Review (làm nốt requirement chưa làm) → Result → Island
```
- Chỉ `WaveRunning` chạy mô phỏng; câu hỏi và triển khai **dừng** chiến đấu.
- Thua giữa chừng: các nhóm câu chưa làm chuyển sang `Review` — vẫn chấm, vẫn tính học, không cấp tiếp viện (không còn trận).
- Không có giới hạn thời gian theo câu (bất biến #4). Contest có đồng hồ tổng do server giữ.

### 3.2 Chiến trường
- Một tuyến đường quái cố định (waypoint), một Nhà chính ở cuối đường, **5 ô đặt quân** cố định; quân không chặn đường.
- 0.1 dùng **một mẫu chiến trường `standard`** cho mọi trận (nhiệm vụ, luyện tập, contest) — P-29. Mẫu riêng cho từng đảo: sau G2, nếu còn thời gian.
- Trận diễn ra trên đảo của học sinh (hiển thị); công trình trang trí không ảnh hưởng chiến trường.

### 3.3 Tiếp viện (thuộc lượt — bất biến #3)
- Đầu attempt: `combat.reinforcement.initial` = 6.
- Mỗi requirement đạt (`FirstTry` hoặc `AfterRetry`) trong giai đoạn `Questions`: +`perRequirementMet` = 2, **một lần** cho mỗi `(attemptId, requirementId)`.
- Tiếp viện **chỉ** tiêu trong `Deploying`; phần dư mang sang đợt sau của cùng attempt; hết attempt thì mất.
- Server tự tính số dư tiếp viện từ các câu đã chấm; client không tự khai.

### 3.4 Quân và nâng quân trong trận (P-16)
| Quân | ID | Giá | Tấn công | Đặc tính |
| --- | --- | --- | --- | --- |
| Xạ thủ | `archer` | 3 | đơn mục tiêu | — |
| Pháo | `cannon` | 4 | vùng | xuyên giáp |
| Băng | `frost` | 3 | đơn mục tiêu | làm chậm có hạn |

- Đặt quân: một quân/ô, chỉ ô trống, trả `cost` tiếp viện. Không bán, không dời quân đã đặt trong 0.1.
- Nâng tạm: `combat.upgrade.cost` = 3 tiếp viện/lần, +50% sát thương mỗi cấp so với cấp 1, tối đa cấp 3. Reset khi hết attempt; **không** liên quan nâng công trình lâu dài.
- Không mua/nâng trong `WaveRunning`.
- Trị số chi tiết (sát thương, tầm, hồi chiêu, làm chậm): `content/config/combat.json`.

### 3.5 Quái và đợt
- 3 loại: thường `normal`, nhanh `fast`, trâu `tank` (có giáp). Đợt 1–3 theo chuỗi trong `combat.json` (7/11/13 quái).
- Giáp trừ phẳng mỗi phát của quân không xuyên giáp, sát thương tối thiểu 1.
- Làm chậm: không cộng dồn; trúng lại thì làm mới thời gian.
- Quái tới Nhà chính gây mất máu theo loại rồi rời trận. Nhà chính `baseHp` = 10 (hiển thị ×10 = 100 (Q-07)). Hết máu → thua.

### 3.6 Tất định (điều kiện cho audit C+ và phương án A)
- Tick cố định `combat.tickMs`; mọi trị số là số nguyên: độ dài mm, thời gian ms (bội số của tick), phần trăm nguyên.
- Công thức sát thương: `dmg = base × (100 + workshopPct) × (100 + 50×(level−1)) / 10000`, chia nguyên cắt bỏ; nếu không xuyên giáp: `max(1, dmg − armor)`.
- Chọn mục tiêu: tiến độ trên đường lớn nhất → khoảng cách bình phương tới quân nhỏ nhất → `spawnId` nhỏ nhất.
- PRNG `XorShift32(seed)` tự viết; seed do server cấp ở `attempt-start`. (Sim 0.1 không cần ngẫu nhiên; seed giữ cho mở rộng.)
- Thứ tự xử lý mỗi tick: sinh quái → quái di chuyển → quân hồi chiêu/bắn (theo `slotId` tăng dần) → áp sát thương → loại quái chết → quái tới đích trừ máu Nhà chính.

### 3.7 Xác thực trận — C+ (P-07, Q-23)
- Server cấp seed, ghi snapshot cấu hình (`configVersion`, cấp Xưởng, chuẩn hóa hay không).
- **Lệnh triển khai do server kiểm và ghi trước mỗi đợt**: đủ tiếp viện, ô hợp lệ/trống, loại quân, cấp ≤ 3, đúng pha. Sai → từ chối.
- Kết quả mỗi đợt do client báo (`baseHpAfter`, số quái lọt theo loại, `simHash`). Server **từ chối** kết quả không thể (máu tăng, âm, lọt nhiều hơn số quái của đợt, máu mất không khớp số lọt × sát thương loại) và **gắn cờ** kết quả đáng ngờ (ví dụ thắng khi không đặt quân nào). Cờ hiện trong báo cáo giáo viên; `sim/BalanceRunner --audit` chạy lại log sau buổi.
- Thưởng chiến đấu vẫn phát khi chỉ có cờ (pilot có giám sát); không tự thu hồi trong 0.1.
- Giới hạn đã biết: client vẫn có thể báo kết quả "hợp lý" sai; chỉ phát hiện sau buổi. Phương án A sau pilot.

### 3.8 Snapshot, checkpoint, khôi phục (bất biến #7)
- `attempt-start` chụp: `configVersion`, cấp Xưởng hiện tại, seed, mẫu chiến trường. Xây/nâng sau đó chỉ áp dụng attempt mới.
- Server lưu sau mỗi câu được chấm, sau lệnh triển khai, sau kết quả mỗi đợt.
- Mất mạng: client vào `Reconnecting`, khóa mọi thao tác ghi; trận đang chạy dừng. Nối lại → tải trạng thái từ server và **chạy lại đợt hiện tại từ đầu** với cùng quân đã xác nhận (đợt chưa có kết quả coi như chưa diễn ra). Không khôi phục từ trạng thái client tự khai.
- Mỗi học sinh tối đa **một attempt đang mở** cho mỗi assignment; vào lại thì tiếp tục attempt đó.
- Attempt bỏ dở quá `learning.attemptAbandonHours` (12 giờ) → server đóng, giữ kết quả học đã chấm, không thưởng chiến đấu.

### 3.9 Cân bằng mục tiêu (kiểm ở T-206, bộ mẫu 8 requirement)
- 0 quân → thua mọi đợt 1 hoặc 2.
- Đạt 0–3/8 → thua với mọi chiến thuật mẫu.
- Đạt 6/8 → có chiến thuật thắng.
- Đạt 8/8 → thắng giữ đủ máu với chiến thuật hợp lý.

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
Nguồn số: `content/config/island.json`. Tổng chi phí toàn danh mục ≈ 1.210 vật liệu (đủ 4–6 tuần, DEC-036).

| ID | Tên | Giá theo cấp | Tối đa | Tác dụng |
| --- | --- | --- | --- | --- |
| `town_hall` | Nhà chính | khởi đầu cấp 2; cấp 3: 120; cấp 4: 200 | 1, không dời | Giới hạn cấp các công trình khác |
| `workshop` | Xưởng | xây 60; cấp 2: 30; cấp 3: 80 | 1 | +15% sát thương mỗi cấp (nhiệm vụ thường + luyện tập, **không** contest) |
| `barracks` | Doanh trại | khởi đầu cấp 1; cấp 2: 70; cấp 3: 120 | 1 | Uy tín; cấp 1 đã mở cả 3 quân |
| `storage` | Kho | khởi đầu cấp 1; cấp 2: 50; cấp 3: 90 | 1 | Uy tín |
| `dock` | Bến thuyền | 80 | 1, ô mép đảo | Uy tín |
| `watchtower` | Tháp canh | 60 | 2 | Uy tín |
| `house` | Nhà dân | 25 | 3 | Trang trí |
| `crystal` | Pha lê | 15 | 3 | Trang trí |
| `tree` | Cây | 10 | 4 | Trang trí |
| `crate` | Thùng hàng | 5 | 6 | Trang trí |

- Cấp của công trình khác ≤ cấp Nhà chính.
- Trang trí và uy tín **không** cộng sức mạnh chiến đấu.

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
- Chiến đấu dùng **chỉ số chuẩn hóa**: Xưởng cấp 0, mẫu `standard` (DEC-036).
- Contest đóng khi attempt đang dở: attempt bị khóa ở trạng thái đã xác nhận cuối; requirement chưa làm = chưa đạt; không có thưởng thắng nếu trận chưa xong; máu Nhà chính = giá trị sau đợt đã xác nhận cuối (chưa đánh đợt nào = 10).

### 7.3 Điểm (D-17)
`điểm = 10 × số FirstTry + 6 × số AfterRetry + baseHp còn lại (0–10) + 20 nếu thắng`
- Không có thành phần thời gian/tốc độ (bất biến #4).
- Đồng điểm đồng hạng (xếp hạng kiểu 1, 1, 3). Bảng sắp theo điểm giảm dần, cùng điểm theo tên.

### 7.4 Thưởng
- Hoàn thành (đạt ngưỡng học) → thưởng như nhiệm vụ thường theo khóa bộ đề (mục 5.2): nhận 80/20 nếu chưa có, nếu đã có thì nhận như một lượt luyện tập (10, theo trần ngày) (Q-17).
- Khi Finalized: top 3 theo hạng nhận +30/+20/+10 và huy hiệu vàng/bạc/đồng; mọi người đồng hạng nhận thưởng của hạng đó. Khóa `(studentId, contestId, "rank")`. Chỉ người có điểm > 0 mới vào top.
- Huy hiệu hiện trên đảo và bảng, không cộng sức mạnh.

### 7.5 Vắng mặt
- Sau Finalized, contest thành nhiệm vụ thường cho em **chưa bắt đầu** attempt: nhận thưởng hoàn thành cơ bản, không vào bảng contest, không thưởng hạng, chiến đấu không chuẩn hóa.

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
| #5 không mất tài sản | 5.4, 6.3 |
| #6 server xác nhận | 2.1, 3.7, 5.2, 6.3 (C+: giữ một phần cho kết quả trận) |
| #7 mất mạng | 3.8, 10 |
| #8 asset | ngoài tài liệu này (ASSET_SOURCING) |
