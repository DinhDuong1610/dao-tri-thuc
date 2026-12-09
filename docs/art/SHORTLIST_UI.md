# SHORTLIST_UI — Danh sách ứng viên gói UI Kit miễn phí (T-142 Lô 1)

- **Ngày lập**: 2026-12-10
- **Người lập**: GM-1 (Art/UX) — tìm công khai không đăng nhập, tuân thủ D-02, P-09, P-14, `CONCEPT_BRIEF §7` và `UI_STYLE_GUIDE §1–§5`.
- **Kiểm tra link**: **6/6 link đã mở trực tiếp (HTTP 200)** và đối chiếu chính xác tiêu đề trang thật + giá `$0.00` / miễn phí công khai.
- **Yêu cầu kỹ thuật Unity 6 UI Toolkit**:
  - Hỗ trợ xuất/cắt **sprite 9-slice** (`-unity-slice-left/right/top/bottom`, `-unity-slice-scale: 0.5` với sprite `@2x` theo `UI_STYLE_GUIDE §1`).
  - Hợp hoặc dễ tạo variant màu về bảng màu **navy đậm (`#13254A` / `#0B1A36`) – viền vàng (`#E8B84A`) – viền xanh nhạt (`#5FA8E6`) – nút chính vàng-cam (`#FFC83D`) – nút phụ xanh dương (`#2F7BD8`)** để chữ tiếng Việt và khối code Python nổi bật, dịu mắt trong tiết học 20–30 phút.
  - Không dùng gói có license NC, ND, SA, GPL hoặc không rõ nguồn (P-14).

---

## 1. Bảng ứng viên đạt ngưỡng (6 gói công khai, miễn phí, đã kiểm HTTP 200)

| # | Tên gói & Tác giả | Nguồn, Link công khai & Tiêu đề trang đã mở | License (đối chiếu P-14) | Tương thích UI Toolkit (9-slice) | Hợp tông navy–vàng/xanh & phong cách B2 |
| --- | --- | --- | --- | --- | --- |
| **UI-01** *(Đề xuất chính 1)* | **Free Casual GUI** — Sky Den Games | Unity Asset Store: https://assetstore.unity.com/packages/2d/gui/free-casual-gui-332804<br>*(HTTP 200 · Tiêu đề trang: `Free Casual GUI \| 2D GUI \| Unity Asset Store` · Giá: `$0.00`)* | **Standard Unity Asset Store EULA** — **Đạt P-14** *(dùng thương mại trong game, gắn tài khoản PM, không phân phối file gốc; CL-1 chụp trang license khi tải)*. | **Rất tốt**: sprite PNG tách lớp (panel, nút bo tròn có cạnh khối nổi, thanh tiến độ, khung thẻ, nút đóng ✕), cắt 9-slice sạch cho UI Toolkit. | **Rất hợp (4.5/5)**: phong cách casual hoạt hình bo tròn, khối nút nổi rõ thân thiện học sinh THCS; dễ chỉnh tint/variant về navy–vàng–xanh theo `tokens.uss`. |
| **UI-02** *(Đề xuất chính 2 — có SVG gốc)* | **UI Pack** — Kenney | Kenney.nl: https://kenney.nl/assets/ui-pack<br>*(HTTP 200 · Tiêu đề trang: `UI Pack · Kenney` · 430 assets, miễn phí tải trực tiếp)* | **CC0 1.0 Universal (Public Domain)** — **Đạt P-14** *(dùng thương mại tự do, sửa tự do, không bắt buộc ghi công)*. | **Xuất sắc (5/5)**: gồm **430 sprite PNG + file vector SVG gốc**, chia sẵn bộ nút nổi/nhấn, panel, thanh tiến độ, checkbox, slider, icon; xuất sprite `@2x` 9-slice cực sắc nét ở 720p & 1080p. | **Xuất sắc (5/5)**: vì có **SVG nguồn** nên đổi màu trực tiếp sang 100% đúng token navy `#13254A`, viền vàng `#E8B84A`, viền xanh `#5FA8E6`, nút vàng `#FFC83D` mà không bị bệt màu khi tint PNG. |
| **UI-03** *(Ứng viên 3)* | **Free Simple GUI** — Cryptogene | Unity Asset Store: https://assetstore.unity.com/packages/2d/gui/free-simple-gui-185448<br>*(HTTP 200 · Tiêu đề trang: `Free Simple GUI \| 2D GUI \| Unity Asset Store` · Giá: `$0.00`)* | **Standard Unity Asset Store EULA** — **Đạt P-14** *(CL-1 chụp trang license khi tải)*. | **Tốt**: bộ khung cửa sổ, nút, thanh tải và layout cơ bản dạng sprite phẳng/bo nhẹ, hỗ trợ 9-slice trong UI Toolkit. | **Khá hợp (4/5)**: gọn gàng, sạch sẽ, dễ đọc chữ và code; tuy nhiên ít độ nổi khối "game pháo đài" hơn UI-01/UI-02, cần thêm viền vàng ngoài bằng sprite variant. |
| **UI-04** *(Ứng viên 4)* | **GUI Parts** — PONETI | Unity Asset Store: https://assetstore.unity.com/packages/2d/gui/icons/gui-parts-159068<br>*(HTTP 200 · Tiêu đề trang: `GUI Parts \| 2D Icons \| Unity Asset Store` · Giá: `$0.00`)* | **Standard Unity Asset Store EULA** — **Đạt P-14** *(CL-1 chụp trang license khi tải)*. | **Khá**: 33 thành phần GUI + 6 icon 256×256 PNG nền trong suốt; phù hợp làm nút/khung điểm nhấn 9-slice, nhưng số lượng phần tử ít hơn bộ hoàn chỉnh. | **Khá hợp (3.5/5)**: chất vẽ tay fantasy có chiều sâu đẹp, hợp làm tham khảo hoặc bổ trợ nút/icon; ít thành phần cho form/bảng/đáp án nên cần ghép thêm UI-02. |
| **UI-05** *(Ứng viên 5 — nhánh gỗ/pháo đài)* | **Fantasy Wooden GUI : Free** — Black Hammer | Unity Asset Store: https://assetstore.unity.com/packages/2d/gui/fantasy-wooden-gui-free-103811<br>*(HTTP 200 · Tiêu đề trang: `Fantasy Wooden GUI : Free \| 2D GUI \| Unity Asset Store` · Giá: `$0.00`)* | **Standard Unity Asset Store EULA** — **Đạt P-14** *(CL-1 chụp trang license khi tải)*. | **Tốt**: đầy đủ panel, nút, thanh cuộn, thanh tiến độ, khung thẻ; hỗ trợ 9-slice tốt. | **Hợp phần đảo, kém hợp phần code (3.5/5)**: khung gỗ ấm rất hợp nút menu dưới màn Đảo (`.c-btn--menu` kiểu concept 03), nhưng nền gỗ sáng/nâu kém tương phản khi đặt khối code Python tối và nhiều chữ tiếng Việt so với nền navy đậm. |
| **UI-06** *(Ứng viên 6 — bổ trợ khung phiêu lưu)* | **UI Pack - Adventure** — Kenney | Kenney.nl: https://kenney.nl/assets/ui-pack-adventure<br>*(HTTP 200 · Tiêu đề trang: `UI Pack - Adventure · Kenney` · 130 assets, miễn phí tải trực tiếp)* | **CC0 1.0 Universal (Public Domain)** — **Đạt P-14**. | **Xuất sắc**: 130 sprite PNG + SVG nguồn, cắt 9-slice chuẩn UI Toolkit. | **Hợp làm phụ trợ (4/5)**: có nhiều dải banner, khung cuộn và thanh tiến độ rất hợp cho `Banner đợt` (`.c-wave-banner`) và `Name tag đảo` (`.c-island-tag`); kết hợp rất tốt với UI-02. |

---

## 2. Nguồn đã quét nhưng không đạt / loại (ghi nhận theo ASSET_SOURCING)

- **Unity Asset Store (`Clean Vector Icons` ID cũ, `Simple UI Icons` ID cũ)**: trả về `404` khi kiểm tra trực tiếp — **loại** để đảm bảo 100% link sống.
- **itch.io (`Flat Casual UI Free` / `Mini Casual UI Kit`)**: trang chi tiết bị Cloudflare `403` hoặc chỉ là bài đăng diễn đàn (`itch.io/t/...`), khó xác minh tự động trang tải gốc không đăng nhập — **loại khỏi bảng chính** (ưu tiên 6 gói đã kiểm mở được HTTP 200 trực tiếp ở trên).

---

## 3. Khuyến nghị chốt cho PM & Hướng vẽ ảnh mock Lô 1

- **Phương án đề xuất**: Chốt bộ đôi **UI-01 (`Free Casual GUI`) + UI-02 (`Kenney UI Pack` CC0)** *(tùy chọn thêm `UI-06 Kenney UI Pack - Adventure` CC0 cho banner đợt/name tag)*.
  - **Lý do**:
    1. **Đồng bộ hoàn toàn với `CONCEPT_BRIEF §7` & `Q7-1`**: Giữ trọn phong cách casual nút nổi thân thiện của **UI-01**, đồng thời tận dụng file **SVG nguồn CC0 của UI-02** để xuất sprite 9-slice `@2x` chính xác từng mã màu navy `#13254A` – viền vàng `#E8B84A` – viền xanh nhạt `#5FA8E6` – nút vàng `#FFC83D`.
    2. **Pháp lý sạch tuyệt đối (P-14)**: UI-02 và UI-06 là **CC0** (tải trực tiếp, sửa tự do, không cần ghi công); UI-01 là **Standard Unity Asset Store EULA** (cùng 1 loại license với 2 gói VFX đã duyệt `VFX-01`/`VFX-02`).
    3. **An toàn kỹ thuật UI Toolkit Unity 6**: Không phụ thuộc uGUI/TextMeshPro, sprite `@2x` 9-slice sắc nét trên đủ 5 độ phân giải kiểm thử (1920×1080 → 1280×720 → 1280×1024).
- **Áp dụng cho 4 ảnh mock Lô 1 (`UI-KIT`, `SCR-ISLAND`, `SCR-PVE`, `SCR-REGION`)**:
  - Toàn bộ 4 ảnh Lô 1 được dựng theo **phong cách bộ đôi UI-01 + UI-02 (tinh chỉnh bảng màu navy–vàng–xanh của `UI_STYLE_GUIDE §2` & `Q7-1`)** trên **nền cảnh 3D T-141 đã PM duyệt** (`KEY-ISLAND.webp`, `KEY-BATTLE.webp`, `Q3-3-ban-do-16-dao.webp`).
  - Sau khi PM duyệt hướng UI Lô 1 và chốt gói trong bảng trên, CL-1 sẽ tải gói vào `unity/Assets/ThirdParty/` kèm snapshot license vào `docs/art/licenses/` theo P-09.
