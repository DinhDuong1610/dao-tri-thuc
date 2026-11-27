# Art Bible — Đảo Tri Thức

Chủ sở hữu: GM-1 (Art/UX). Duyệt: CL-1, PM. Cập nhật: 28/11/2026 (review vòng 1: P-14, P-15).
Chuẩn tham chiếu: ảnh concept PM tại [docs/sources/concept-art/](../sources/concept-art/) — **02** (PvE) và **03** (làng/đảo) là chuẩn chính; 04/05 dùng cho hình robot (PvP hoãn); 01 là web giáo viên (không thuộc tài liệu này).
Liên quan: [ASSET_SOURCING.md](ASSET_SOURCING.md), [BLENDER_PIPELINE.md](BLENDER_PIPELINE.md), [ASSET_REGISTER.csv](ASSET_REGISTER.csv), [UI_STYLE_GUIDE](../ux/UI_STYLE_GUIDE.md).

> Bài học bản cũ: trộn phong cách (mech thực tế + quái hoạt hình, Kenney + Quaternius) và UI dựng sơ sài bằng code **bị PM từ chối**. Mọi asset phải qua checklist mục 12 trước khi dùng.

Ký hiệu: **[GĐ]** = giả định chưa đo, cần xác minh trên máy phòng lab.

## 1. Tóm tắt phong cách

3D **stylized hand-painted mềm** kiểu mobile strategy cao cấp (gần Supercell): khối tròn trịa, viền mềm, màu bão hòa vừa-cao, chuyển sáng tối mượt, ánh nắng ấm, bóng mềm màu lạnh, mật độ chi tiết dày (cây, hoa, hàng rào, đèn, cờ), nhìn từ camera chéo cao. **Không** phải toon bậc cứng, **không** phải low-poly phẳng cạnh sắc.

## 2. Thế giới

| Thành phần | Yêu cầu (rút từ concept) |
| --- | --- |
| Đảo | Nhiều tầng: biển → bãi cát → vách đá xám có rêu → mặt cỏ; tầng phụ cao hơn nối bằng cầu thang/cầu gỗ; thác nước đổ từ vách xuống biển (03). |
| Biển | Xanh ngọc trong, nông sáng gần bờ, đậm dần ra xa; bọt trắng viền bờ; gợn sóng nhẹ (shader). |
| Đường đi | Đường lát đá be uốn lượn, viền đá xám; là đường quái đi trong PvE (02). |
| Thực vật | Cọ, cây tán tròn, thông thấp, bụi hoa trắng/vàng/hồng; đặt dày ở rìa đảo. |
| Nhà | Fantasy cottage: tường kem/đá, khung gỗ nâu, **mái cam** (nhà dân, xưởng, kho) và **mái xanh dương** (Nhà chính/trường); ống khói, cửa sổ ô vuông. |
| Đạo cụ | Cờ/banner navy có **biểu tượng sách** vàng, đèn cột, hàng rào gỗ, thùng/hòm, ruộng rau, bến gỗ + thuyền buồm, cổng đá quái (cổng tím phát sáng). |
| Nền xa | Đảo nhỏ khác mờ trong sương xanh nhạt, mây trắng ở rìa khung (03). |

**Công trình khởi đầu bắt buộc (0.1)**: Nhà chính, Doanh trại, Kho. Mỗi công trình ≥2 mức nhìn (cấp 1 gỗ đơn giản → cấp 2+ thêm đá, cờ, mái lớn hơn), làm bằng prefab variant + đạo cụ, **không** cần model mới mỗi cấp.

## 3. Nhân vật

| Nhóm | Hình | Màu |
| --- | --- | --- |
| Robot quân ta | **Một bộ duy nhất**, chibi: đầu to (~45% chiều cao), mặt kính tối bóng, mắt LED xanh lơ, thân trắng bo tròn, khớp xám. | Thân trắng + màu nhấn theo vai trò (mục 5). |
| Vai trò 0.1 | **Xạ thủ, Pháo thủ, Pháp sư băng (bắt buộc 0.1)**. Dự phòng sau 0.1: Hộ vệ, Y sĩ, Trinh sát. | Xanh dương / cam / xanh băng / xanh lam đậm / xanh lá. |
| Quái thường | Khối tròn lông xù tím, mắt to, sừng/gai nhỏ; ≥3 biến thể (nhỏ-nhanh, vừa, to-chậm). | Tím; khác nhau bằng kích thước + phụ kiện. |
| Boss (hoãn, P-15) | Golem đá tím ghép khối, vân phát sáng (03). **Tùy chọn** — 0.1 ẩn tính năng boss; chỉ lấy nếu cùng bộ với quái mà không tốn thêm. | Đá tím đậm + emissive tím. |

**Nâng cấp tạm thời trong trận** (P-16): mỗi robot có tối đa **3 mức nhìn** không cần model mới — Lv1 gốc; Lv2 màu nhấn đậm hơn + emissive mắt/khớp sáng hơn; Lv3 thêm phụ kiện (ăng-ten/vai giáp/hào quang nhẹ) gắn socket `head`/`back`. Làm bằng material variant + prefab phụ kiện.

Robot đứng trên bệ đá tròn có huy hiệu vai trò (02); bệ thuộc bộ môi trường.

## 4. Animation

| Đối tượng | Clip | Loop | Độ dài gợi ý | Ghi chú |
| --- | --- | --- | --- | --- |
| Robot | `Idle` | loop | 1.5–2.5 s | Nhún nhẹ |
| Robot | `Attack` | không | 0.6–1.0 s | Animation Event `OnHitFrame` tại khung bắn/chém |
| Robot | `Hit` | không | 0.2–0.4 s | |
| Robot | `Die` | không | 0.8–1.2 s | Giữ khung cuối |
| Robot | `Spawn`, `Victory` | không | 0.5–1.5 s | Tùy chọn |
| Robot làng | `Walk` (loop ~1 s), `Build` (loop 1–1.5 s) | | | Tùy chọn |
| Quái | `Walk` | loop | 0.6–1.0 s | Bắt buộc |
| Quái | `Hit` (0.2–0.4 s), `Die` (0.6–1.0 s) | không | | Bắt buộc |
| Boss | `Walk`, `Attack`, `Hit`, `Die` | | | Hoãn |

- Socket/bone `muzzle` trên robot bắn (tên, đạn pháo, băng) làm điểm xuất đạn; `head`, `back` cho phụ kiện nâng cấp.
- Thiếu clip: **ưu tiên tween rẻ trong Unity** (bob, squash-stretch, lắc, scale-pop, fade) trước khi dùng Blender/Mixamo.

## 5. Camera và khung hình

- Perspective, **FOV 30–35°**, pitch **50–55°**, yaw **45°** (chéo). [GĐ: chỉnh khi dựng beauty shot]
- Đảo chiếm ~90% khung 16:9; biển lấp mép; UI nổi đè lên (panel phải 34% chiều ngang ở PvE, min 360 / max 440 px theo khung 1280×720 — UI_STYLE_GUIDE §1).
- Độ phân giải cần kiểm: **1920×1080, 1280×720, 1366×768, 1440×900, 1280×1024** (5:4 — cảnh không được lộ mép đảo).
- Pan/zoom giới hạn trong khung đảo.

## 6. Bảng màu cảnh (ước lượng từ concept, sai số ±5%)

| Token | Hex | Dùng cho |
| --- | --- | --- |
| `sea-shallow` | `#4FD6D2` | Nước gần bờ |
| `sea-deep` | `#1E8CC8` | Nước xa |
| `foam` | `#F2FBFF` | Bọt, mây |
| `sand` | `#F1DCA2` | Bãi cát |
| `grass-light` | `#86C845` | Mặt cỏ sáng |
| `grass-dark` | `#4F9A2F` | Cỏ bóng, tán cây |
| `rock` | `#9CA4A8` | Vách đá |
| `rock-shadow` | `#626B72` | Vách đá tối |
| `path` | `#D8C49C` | Đường lát đá |
| `wall` | `#F0E2C4` | Tường nhà |
| `wood` | `#8A5A34` | Khung gỗ, hàng rào |
| `roof-orange` | `#E2733A` | Mái nhà dân/xưởng/kho |
| `roof-blue` | `#2F5DB5` | Mái Nhà chính |
| `robot-white` | `#F3F6FA` | Thân robot |
| `robot-visor` | `#18213D` | Mặt kính |
| `robot-eye` | `#5CE4FF` | Mắt LED (emissive) |
| `role-archer` | `#2E7BF0` | Xạ thủ |
| `role-cannon` | `#F08A24` | Pháo thủ |
| `role-ice` | `#8FE0FF` | Pháp sư băng |
| `role-guard` | `#2A56C8` | Hộ vệ |
| `role-healer` | `#57CF62` | Y sĩ |
| `monster` | `#8C4FD6` | Quái |
| `monster-dark` | `#552A97` | Bóng quái |
| `magic-glow` | `#C07CFF` | Cổng quái, vân boss |
| `select-glow` | `#3FE0FF` | = `--color-highlight` (một nguồn: UI_STYLE_GUIDE); viền chọn công trình/ô đặt quân (03, 02) |

Màu UI (panel, nút, đúng/sai): **không định nghĩa ở đây** — dùng token `--color-*` trong [UI_STYLE_GUIDE.md](../ux/UI_STYLE_GUIDE.md).

## 7. Shading, ánh sáng, hậu kỳ

- **Pipeline: URP** (chờ PM xác nhận, D-18). Dự phòng Built-in: cùng quy tắc, shader tương đương Built-in, bỏ phần chỉ có ở URP Volume.
- Shader: **stylized lit mềm** dùng chung cho dự án — half-lambert/wrap lighting, rim light nhẹ, bóng nhận màu lạnh; nếu dùng ramp thì **≥4 bậc chuyển mềm**. Không có dải sáng/tối cắt cứng.
- Texture: chấp nhận **hand-painted ít nhiễu** (gradient, AO vẽ sẵn), palette atlas hoặc vertex color. Tránh PBR realistic (roughness/metal chi tiết, ảnh chụp).
- Không outline đen dày; viền chọn dùng glow `select-glow` (N-SHADER).
- Ánh sáng chuẩn (một preset cho mọi scene game): Directional `#FFF1D6`, cường độ 1.2–1.4, góc X 50° Y −35°; ambient Gradient (trời `#BFE6FF`, xích đạo `#D9EED0`, đất `#7A8A70`); bóng mềm, shadow distance ≤ 60 m, 2 cascade.
- Post (URP Volume): Tonemapping Neutral/ACES, Color Adjustments (saturation +10–15, contrast +5), Bloom nhẹ (threshold 1.0, intensity 0.3), Vignette 0.15. Không DOF, motion blur, SSAO nặng.
- Nước: shader stylized (màu theo độ sâu + bọt viền + gợn UV), không phản chiếu realtime.

## 8. Tỉ lệ và lưới

- 1 unit = **1 m**. Pivot giữa đáy, Y lên, mặt nhìn +Z (trong Unity).
- Lưới xây dựng: **ô 2 m × 2 m**; công trình 2×2, 3×3 hoặc 4×4 ô. Ô đặt quân PvE = 1 ô (bệ tròn Ø ~1.8 m).
- Chiều cao: robot 1.2 m (bệ 0.4 m); quái 0.6–1.0 m; boss 3.5–4 m; nhà dân 4–5 m; Nhà chính 9–11 m; cọ 5–7 m; đường đá rộng 2–3 m.

## 9. Ngân sách hiệu năng [GĐ]

Giả định máy lab: Windows 10/11, GPU tích hợp (Intel UHD/Iris Xe), RAM 8 GB; mục tiêu **60 fps ở 1080p** (chấp nhận render scale 0.8). Đo thật ở M0.

| Hạng mục | Ngân sách |
| --- | --- |
| Tam giác trên màn hình | ≤ 300k (mục tiêu 200k) |
| Draw call (SRP batches) | ≤ 250; SRP Batcher + GPU instancing cho cây/đá |
| Robot / quái | ≤ 6k tris, ≤ 65 bone (rig Mixamo = 65), 4 bone/vertex |
| Boss | ≤ 10k tris |
| Công trình | ≤ 5k tris (Nhà chính ≤ 10k) |
| Đạo cụ nhỏ | ≤ 500 tris |
| Texture | Môi trường 1024² (tối đa 2048²), nhân vật 512–1024², UI atlas 2048² |
| Nén | BC7 màu, BC5 normal; mip bật cho 3D, tắt cho UI |
| Đèn realtime | 1 directional + ≤ 4 point light; đèn cột dùng emissive |

## 10. Quy ước đặt tên

- Thư mục: `Assets/ThirdParty/<Vendor>/<Pack>/` (nguyên gốc: được xóa file không dùng, **không sửa nội dung**); `Assets/_Project/Art/{Models,Materials,Textures,Prefabs,Animations,VFX}/<Nhóm>/`.
- Tiền tố: `SM_` static mesh, `SK_` skinned mesh, `M_` material, `T_` texture (`_D` màu, `_N` normal, `_E` emissive, `_M` mask), `PF_` prefab, `PFV_` prefab variant, `AC_` animator controller, `A_` clip, `VFX_` hiệu ứng, `SPR_` sprite, `FNT_` font asset.
- Mẫu: `<Tiền tố>_<Nhóm>_<Tên>_<Biến thể>`, PascalCase, tiếng Anh không dấu. Ví dụ: `PFV_Robot_Archer_Lv2`, `SK_Monster_Blob_Large`, `PF_Bldg_Barracks_L2`, `M_Env_Rock`, `A_Robot_Archer_Attack`, `VFX_Hit_Ice`.
- Nhóm: `Env`, `Bldg`, `Prop`, `Robot`, `Monster`, `Boss`, `Proj`, `UI`.

## 11. Nên / không nên

**Nên**: ít gói, cùng tác giả/phong cách cho mỗi nhóm; đồng bộ bằng material + shader + ánh sáng chung; chỉnh trên bản sao/variant; kiểm mọi asset bằng ảnh ArtCheck; silhouette robot phân biệt được vai trò chỉ bằng hình + màu nhấn.

**Không nên**: trộn realistic/PBR với stylized; dùng low-poly phẳng cạnh sắc (Kenney/Quaternius/KayKit/Synty) cho nhân vật hoặc khối chính — chỉ đạo cụ phụ nếu qua ArtCheck; robot/quái từ nhiều bộ khác tỉ lệ; outline đen dày; toon bậc cứng; màu xám chết, ánh sáng u ám; UI phẳng mặc định; commit cả gói.

## 12. Checklist nhất quán (ArtCheck)

Chụp trong `Assets/_Project/Scenes/Dev/ArtCheck.unity` (ánh sáng + post mục 7, camera mục 5, đặt cạnh robot + nhà mẫu đã duyệt). Asset **đạt** khi qua mọi mục ★.

| # | Tiêu chí | Bắt buộc |
| --- | --- | --- |
| 1 | Hình khối bo tròn, tỉ lệ cartoon khớp asset đã duyệt | ★ |
| 2 | Màu gần palette mục 6 (hoặc đổi được bằng material dự án) | ★ |
| 3 | Shading mềm, không realistic; hiển thị đúng với shader chung | ★ |
| 4 | **Không có dải sáng/tối cắt cứng** (hard light banding) | ★ |
| 5 | Tỉ lệ đúng mục 8 sau chuẩn hóa | ★ |
| 6 | Trong ngân sách mục 9 | ★ |
| 7 | License hợp lệ (ASSET_SOURCING §7), đã ghi register | ★ |
| 8 | Chạy được trên URP sau khi thay material dự án | ★ |
| 9 | Đủ clip bắt buộc mục 4 (nhân vật) | ★ (nhân vật) |
| 10 | Silhouette đọc được ở khoảng cách camera thật | ★ |
| 11 | Đặt cạnh concept 02/03 không thấy "lạc loài" | ★ |
| 12 | Mật độ chi tiết tương đương concept | khuyến nghị |

Ghi ở cột `notes` của register: `artcheck:pass <ngày> <ảnh>` hoặc `artcheck:fail <lý do>`.

## 13. Beauty shot target (vertical slice)

Dựng lại **cảnh 3D** của concept 02 và 03 trong Unity, chụp 1920×1080, đặt cạnh concept để PM so sánh. Cổng duyệt art trước sản xuất hàng loạt.

**Shot A — PvE (02)**: đảo có đường đá chữ S từ cổng quái (trái dưới) tới Nhà chính mái xanh (phải trên); robot trên bệ (≥2 Xạ thủ, thêm Pháo thủ/Pháp sư băng nếu có); 1 ô trống viền phát sáng + "+"; 3–4 quái tím trên đường; nhà mái cam có banner sách; cọ, cây, hoa, hàng rào, bến gỗ. UI: HUD trên, panel câu hỏi phải, khay quân dưới (UI Toolkit, nội dung tĩnh).

**Shot B — Làng (03)**: làng nhiều tầng, thác nước, Nhà chính mái xanh, Doanh trại, Kho, một công trình được chọn (viền sáng + mũi tên), ruộng rau, quảng trường tròn, bến thuyền; 2–4 robot rải rác. UI: thẻ làng trên trái, chip vật liệu, menu dưới, panel nâng cấp phải. **Boss không thuộc tiêu chí** (hoãn, P-15); nút Đánh boss/Thách đấu ẩn.

**Tiêu chí đạt** (concept là ảnh render AI, asset free không thể khớp 100%):
- Phải khớp: bảng màu, mật độ chi tiết, tỉ lệ nhân vật, góc camera. Độ chi tiết texture được phép kém hơn.
- Điểm ArtCheck toàn cảnh ≥ **8/10** (CL-1 chấm, PM xác nhận "cùng phong cách").
- Đạt ngân sách mục 9 trên máy lab (hoặc tương đương); mọi asset trong cảnh có `status=verified`.
