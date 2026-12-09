# Kịch bản hướng dẫn lần đầu — Đảo Tri Thức

Trạng thái: **v0.1** (10/12/2026), chủ sở hữu GM-1 (T-117). Nguồn: [UX_SPEC.md](UX_SPEC.md) (§1.2, §1.8, §1.9, §4.4–4.6), [UI_STYLE_GUIDE.md](UI_STYLE_GUIDE.md) (§7 `OVL-TUTORIAL`). Mọi chuỗi hiển thị nằm trong `unity/Assets/_Project/Data/Localization/vi.json` (P-12).

## 1. Phần tử giao diện sử dụng (`OVL-TUTORIAL.uxml`)

Overlay `OVL-TUTORIAL` nằm trên lớp overlay (Sort Order 20), gồm các phần tử hợp đồng:
- `root-ovl-tutorial`: khung phủ scrim mờ chặn thao tác ngoài vùng hướng dẫn.
- `img-spotlight`: vùng khoét sáng (highlight) bám quanh phần tử mục tiêu của bước hiện tại; ẩn hoặc đặt ở trung tâm khi bước minh họa cảnh 3D chung.
- `lbl-step-index`: chỉ số bước, dùng khóa `tutorial.step.index` (`Bước {current} / {total}`).
- `lbl-step-title`: tiêu đề bước (`tutorial.step{1..5}.title`).
- `lbl-step-body`: nội dung giải thích ngắn, giọng thân thiện THCS (`tutorial.step{1..5}.body`).
- `btn-next`: nút chính tiến bước (`tutorial.btn-next.label` = `"TIẾP THEO"` ở bước 1–4; đổi thành `tutorial.btn-finish.label` = `"BẮT ĐẦU CHƠI"` ở bước 5).
- `btn-skip`: nút phụ bỏ qua (`tutorial.btn-skip.label` = `"Bỏ qua"`), hiển thị ở cả 5 bước.

## 2. Kịch bản 5 bước coach-mark (§1.9)

| Bước / ID | Màn hiển thị | Phần tử làm nổi (`name` UXML) | Khóa tiêu đề (`vi.json`) | Khóa nội dung (`vi.json`) | Điều kiện qua bước |
| --- | --- | --- | --- | --- | --- |
| 1 · `tutorial.step1` | `SCR-REGION` | `slot-island-tags` (vùng bản đồ đại dương của lớp, tập trung vào `IslandTag` đảo của em) | `tutorial.step1.title` | `tutorial.step1.body` | Bấm `btn-next` (`TIẾP THEO`) hoặc phím `Enter` |
| 2 · `tutorial.step2` | `SCR-ISLAND` | `lbl-island-name`, `bar-island-level` (HUD đảo của em + khung nhìn đảo 3D) | `tutorial.step2.title` | `tutorial.step2.body` | Bấm `btn-next` (`TIẾP THEO`) hoặc phím `Enter`. Controller tự chuyển từ `SCR-REGION` sang `SCR-ISLAND` khi vào bước 2 |
| 3 · `tutorial.step3` | `SCR-ISLAND` | `btn-menu-missions` | `tutorial.step3.title` | `tutorial.step3.body` | Bấm `btn-next` (`TIẾP THEO`) hoặc phím `Enter` |
| 4 · `tutorial.step4` | `SCR-ISLAND` | Không khóa phần tử UXML cố định (`img-spotlight` khoanh khu vực Nhà chính trên cảnh đảo 3D; chi tiết đặt quân có gợi ý ⓘ trong `SCR-PVE`) | `tutorial.step4.title` | `tutorial.step4.body` | Bấm `btn-next` (`TIẾP THEO`) hoặc phím `Enter` |
| 5 · `tutorial.step5` | `SCR-ISLAND` | `btn-menu-build` (và `chip-material` trên HUD) | `tutorial.step5.title` | `tutorial.step5.body` | Bấm `btn-next` (`BẮT ĐẦU CHƠI`) hoặc phím `Enter` → đóng `OVL-TUTORIAL`, lưu cờ đã xem |

### Ghi chú điều hướng giữa các bước
- Ở bước 1 → 2, controller tự chuyển cảnh từ `SCR-REGION` vào `SCR-ISLAND` để học sinh thấy trực tiếp hòn đảo và các nút menu (`btn-menu-missions`, `btn-menu-build`) mà không phải tự tìm đường giữa lúc đang đọc hướng dẫn.
- Không yêu cầu học sinh phải bấm hành động thật (ví dụ mở màn Nhiệm vụ hoặc xây công trình) để qua bước trong 5 bước coach-mark, nhằm tránh kẹt khi lớp chưa được giao nhiệm vụ hoặc chưa đủ vật liệu. Thao tác thật đầu tiên được hướng dẫn bằng gợi ý ⓘ ở mục 5.

## 3. Hành vi nút "Bỏ qua" (`btn-skip`)

- Hiển thị xuyên suốt từ bước 1 đến bước 5 (cũng hỗ trợ phím `Esc`).
- Khi học sinh bấm `btn-skip`:
  1. Đóng ngay `OVL-TUTORIAL`, không hiện hộp thoại xác nhận phụ để tránh gây phiền.
  2. Nếu là lần đầu tự động: gửi yêu cầu lưu cờ đã xem lên máy chủ (tương tự hoàn thành bước 5) và đưa học sinh về `SCR-REGION` (hoặc giữ nguyên màn `SCR-ISLAND` nếu đã chuyển sang bước 2–5).
  3. Hiển thị `OVL-TOAST` ngắn (3 giây) với khóa `tutorial.toast.skipped` (`"Em có thể xem lại hướng dẫn trong Cài đặt nhé."`).
  4. Nếu đang xem lại từ `OVL-SETTINGS`: chỉ đóng `OVL-TUTORIAL` và quay về màn trước khi mở Cài đặt, không cần gọi lại API lưu cờ.

## 4. Khi nào hướng dẫn hiện lại

- **Tự động (lần đầu đăng nhập):**
  - Chỉ chạy 1 lần duy nhất cho mỗi tài khoản học sinh, ngay sau khi hoàn tất đặt tên đảo (`OVL-ISLAND-NAME`) và vào `SCR-REGION`.
  - Trạng thái đã xem (`tutorialCompleted`) **lưu phía máy chủ theo tài khoản học sinh**, không lưu cục bộ theo máy. Nhờ đó học sinh đổi máy ở phòng máy trường vẫn không bị hiện lại hướng dẫn.
- **Chủ động (xem lại bất cứ lúc nào):**
  - Học sinh mở `OVL-SETTINGS` → bấm nút `btn-replay-tutorial` (`ovl-settings.btn-replay-tutorial.label` = `"Xem hướng dẫn"`).
  - Controller đóng `OVL-SETTINGS` và chạy lại từ `tutorial.step1` đến `tutorial.step5`. Khi kết thúc hoặc bấm "Bỏ qua", quay về màn học sinh đang đứng trước đó (nếu mở từ `SCR-PVE` thì chỉ hiện hướng dẫn dạng đọc trên màn hiện tại hoặc thông báo chỉ xem lại ngoài trận — đề xuất cho CX-3: khóa hoặc ẩn `btn-replay-tutorial` khi đang trong trận `SCR-PVE` để tránh gián đoạn phiên chiến đấu).

## 5. Gợi ý ⓘ cho lượt bố trí đầu tiên (`SCR-PVE`, §1.9)

Trong nhiệm vụ PvE đầu tiên của tài khoản, khi học sinh vừa hoàn thành nhóm câu hỏi đầu tiên và chuyển sang pha `deploying` lần đầu:
- Không dùng modal chặn màn hình; hiển thị gợi ý ⓘ ngay tại `lbl-deploy-hint` (màu `--color-info`) kèm viền nhấn nhẹ theo tiến trình thao tác thật:

| Giai đoạn trong pha bố trí đầu tiên | Phần tử nhấn | Khóa `vi.json` | Điều kiện chuyển |
| --- | --- | --- | --- |
| 1. Chưa chọn thẻ quân nào | `list-unit-cards` | `tutorial.first_deploy.pick_unit` | Học sinh bấm chọn một `UnitCard` đủ tiếp viện |
| 2. Đã chọn quân, chưa đặt lên ô | Các ô đặt quân 3D hợp lệ (`+`) | `tutorial.first_deploy.pick_slot` | Học sinh bấm vào một ô trống để đặt quân |
| 3. Đã đặt ít nhất 1 quân | `btn-start-wave` | `tutorial.first_deploy.start_wave` | Học sinh bấm `btn-start-wave` thành công |

- Sau khi học sinh bắt đầu đợt 1 của lượt PvE đầu tiên, gợi ý từng bước tắt hẳn; từ các đợt và lượt sau `lbl-deploy-hint` dùng chuỗi mặc định `deploy.hint` (`"Chọn quân rồi chọn ô để bố trí."`).

## 6. Trường hợp mất mạng giữa hướng dẫn

1. **Mất mạng trong lúc đang xem bước 1–5:**
   - Toàn bộ chữ hướng dẫn nằm sẵn trong `vi.json` cục bộ nên không phụ thuộc mạng để đọc.
   - Nếu mất mạng xảy ra khi chuyển cảnh (`SCR-REGION` → `SCR-ISLAND`) hoặc do polling nền kích hoạt `OVL-RECONNECT`: `OVL-RECONNECT` phủ lên trên, tạm dừng tương tác; khi có mạng lại và `OVL-RECONNECT` tự đóng, `OVL-TUTORIAL` giữ nguyên bước đang xem để học sinh bấm tiếp.
2. **Mất mạng đúng lúc lưu cờ đã xem (hoàn thành bước 5 hoặc bấm `btn-skip`):**
   - Theo `UX_SPEC.md` §2 (`OVL-TUTORIAL`: *"lưu cờ lỗi → thử lại im lặng"*), **không** khóa màn hình và không báo lỗi chặn học sinh.
   - Client đóng `OVL-TUTORIAL` ngay để học sinh chơi bình thường, đánh dấu tạm trong bộ nhớ phiên hiện tại là đã xem và tự động gửi lại yêu cầu lưu cờ (idempotent) ngay khi kết nối phục hồi.
   - Nếu học sinh đóng game trước khi đồng bộ kịp, lần đăng nhập tiếp theo hướng dẫn có thể hiện lại và học sinh có thể bấm `"Bỏ qua"` ngay lập tức.
