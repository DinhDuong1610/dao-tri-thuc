# SHORTLIST_VFX — Danh sách ứng viên gói VFX 3D Stylized miễn phí (T-141 Lô 4)

- **Ngày lập**: 2026-12-10
- **Người lập**: GM-1 (Art/UX) — tìm công khai không đăng nhập, tuân thủ D-02, P-09, P-14, P-34 và `CONCEPT_BRIEF §6`.
- **Mục tiêu**: Thay cho việc tự dựng/vẽ concept FX, chọn 1–2 gói VFX 3D stylized miễn phí (kiểu hàng dưới `Q6-1-hieu-ung-chien-dau-va-xay.webp`) hỗ trợ URP để phủ đủ 5 nhóm hiệu ứng bản 0.1:
  - `FX-HIT` (đạn trúng quái — tia sáng/tia lửa gọn)
  - `FX-EXPLODE` (đạn Pháo thủ nổ — cụm khói/lửa stylized)
  - `FX-SLOW` (Pháp sư băng làm chậm — vòng băng/sương trắng bạc + tím oải hương nhạt `#EBF3FA`/`#C8B2F7`)
  - `FX-BUILD-DONE` (xây/nâng cấp công trình xong — cột sáng/khói bụi vui mắt)
  - `FX-REWARD` (nhận thưởng vật liệu/tiếp viện/hạng — tia sáng vàng `#E8B84A` + sao bay lên)

---

## 1. Bảng ứng viên đạt ngưỡng (5 gói công khai, miễn phí, đạt P-14)

| # | Tên gói & Tác giả | Nguồn & Link công khai | License (đối chiếu P-14) | Hỗ trợ URP | Phủ nhu cầu FX (0.1) | Nhận xét hợp phong cách B2 & P-34 |
| --- | --- | --- | --- | --- | --- | --- |
| **VFX-01** *(Đề xuất chính 1)* | **Cartoon FX Remaster Free** — Jean Moreno | Unity Asset Store: https://assetstore.unity.com/packages/vfx/particles/cartoon-fx-remaster-free-109565 | **Standard Unity Asset Store EULA** — **Đạt P-14** (dùng thương mại trong game, gắn tài khoản PM, không phân phối file gốc). | **Hỗ trợ URP gốc** (Forward & 2D Renderer) + Built-in. Có `CFXR_SETTINGS.cginc` tùy chỉnh nhẹ cho máy yếu. | `FX-EXPLODE`, `FX-HIT`, `FX-BUILD-DONE` (nổ hoạt hình, khói mềm có đổ bóng dither, tia va chạm, đạn phép). | **Rất hợp B2 (5/5)**: nét khối tròn mềm, màu tươi sạch, không nhiễu photorealistic, kèm **Cartoon FX Easy Editor** đổi màu/tỉ lệ trực tiếp trong Inspector mà không cần sửa shader. Nhẹ cho Intel Iris Xe (P-34). |
| **VFX-02** *(Đề xuất chính 2)* | **Free Quick Effects Vol. 1** — Gabriel Aguiar Prod | Unity Asset Store: https://assetstore.unity.com/packages/vfx/particles/free-quick-effects-vol-1-304424 | **Standard Unity Asset Store EULA** — **Đạt P-14** (dùng thương mại trong game, gắn tài khoản PM, không phân phối file gốc). | **Hỗ trợ URP gốc** (URP / HDRP / Built-in). | `FX-REWARD` (2x Loot Drops, 2x Heals), `FX-SLOW` (Shockwave + Shield đổi màu băng `#EBF3FA`/`#C8B2F7`), `FX-EXPLODE` (3x Explosions), `FX-HIT` (Sparks, 2x Projectiles, 2x Lightnings). | **Rất hợp B2 (4.5/5)**: 30 hiệu ứng stylized gọn nhẹ từ tác giả VFX chuyên nghiệp; đặc biệt nhóm *Loot Drop* và *Heal* gần sát mẫu `FX-REWARD` cột sáng vàng ở `Q6-1` hàng dưới. |
| **VFX-03** *(Bổ trợ lửa/nổ)* | **Free Fire VFX - URP** — Vefects | Unity Asset Store: https://assetstore.unity.com/packages/vfx/particles/fire-explosions/free-fire-vfx-urp-266226 | **Standard Unity Asset Store EULA** — **Đạt P-14**. | **URP Native** (thiết kế riêng cho URP / Shader Graph). | `FX-EXPLODE` (lớp lửa bổ trợ), lửa đuốc Doanh trại / ống khói Xưởng. | **Hợp B2 (4.5/5)**: phong cách lửa stylized mịn hiện đại, tối ưu cho URP, hợp dùng nếu muốn tăng độ nổi bật cho đạn Pháo thủ cam (`#F08A24`). |
| **VFX-04** *(Phương án itch.io 1)* | **Stylized VFX Pack - 17 Effects** — runanstudio | itch.io: https://runanstudio.itch.io/stylized-vfx-pack-17-effects | **License thương mại của tác giả** (*cho phép dùng trong game/app/video thương mại & phi thương mại; cấm bán lại/phân phối lại file gốc*) — **Đạt P-14** *(CL-1 chụp snapshot trang license khi tải ở $0)*. | Gói Unity (có cả 3D & flipbook); cần kiểm/chuyển material sang URP Particle Unlit khi nhập. | `FX-HIT`, `FX-EXPLODE`, đạn phép/cầu lửa/bùng nổ mặt đất. | **Hợp B2 (4/5)**: 17 hiệu ứng stylized giàu màu sắc, tải trực tiếp $0 không cần Unity Package Manager; tuy nhiên tốn thêm bước chuyển vật liệu URP so với VFX-01/VFX-02. |
| **VFX-05** *(Phương án itch.io 2)* | **Free Unity Game VFX Collection (URP)** — Eric VFX Studio | itch.io: https://wangray0110.itch.io/free-unity-game-vfx-collectionurp | **Miễn phí dùng thương mại** (cũng phát hành dưới Standard Unity Asset Store EULA) — **Đạt P-14** *(CL-1 xác nhận & chụp snapshot trang license khi tải)*. | **Hỗ trợ URP gốc** (Unity Particle System trên URP). | `FX-SLOW`, `FX-HIT`, `FX-REWARD` (10 hiệu ứng phép thuật/stylized cơ bản). | **Khá hợp B2 (4/5)**: nhẹ, dùng thuần Unity Particle System dễ đổi màu theo bảng màu dự án, phù hợp làm gói dự phòng cho hiệu ứng vòng băng `FX-SLOW`. |

---

> **CL-1 kiểm 10/12:** 4/5 link ban đầu sai (ID Asset Store trỏ sang gói khác hoặc 404), đã sửa theo trang thật. License từng gói CL-1 đọc lại trên trang khi tải (P-09).

## 2. Khuyến nghị chốt cho PM (tối ưu công sức & đồng bộ)

- **Phương án đề xuất**: Duyệt bộ đôi **VFX-01 (`Cartoon FX Remaster Free`) + VFX-02 (`Free Quick Effects Vol. 1`)**.
  - **Lý do**:
    1. Cùng trên **Unity Asset Store** (1 loại license Standard EULA duy nhất, rõ ràng theo P-14).
    2. Đều hỗ trợ **URP sẵn** — nhập vào Unity 6 URP không phải viết lại shader, nhẹ GPU cho máy PM (Intel Iris Xe) và phòng máy (P-34).
    3. Kết hợp 2 gói phủ trọn **5/5 hiệu ứng bắt buộc** (`FX-HIT`, `FX-EXPLODE`, `FX-SLOW`, `FX-BUILD-DONE`, `FX-REWARD`), dễ tinh chỉnh màu về đúng bảng màu B2 (`#3FE0FF` cyan, `#F08A24` cam, `#EBF3FA`/`#C8B2F7` trắng băng–tím oải hương nhạt, `#E8B84A` vàng).
- **Quy trình tiếp theo (P-09 / ASSET_SOURCING §8)**:
  - Sau khi PM duyệt gói muốn lấy, **CL-1** thêm vào tài khoản PM (Asset Store *Add to My Assets* hoặc tải $0 từ itch.io), chụp snapshot license lưu `docs/art/licenses/`, nhập vào `unity/Assets/ThirdParty/`, rồi **GM-1** cắt bỏ prefab không dùng và tạo variant màu trong `unity/Assets/_Project/Art/VFX/`.
