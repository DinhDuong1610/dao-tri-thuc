# Art Bible — Đảo Tri Thức

Chủ sở hữu: GM-1 (Art/UX). Duyệt: CL-1, PM. Cập nhật: 10/12/2026 (đồng bộ sau cổng GC — D-24, D-25, **D-26**, P-33, P-34 rev 2).
Chuẩn tham chiếu: bộ ảnh concept 3D đã duyệt & khóa tại [docs/art/concepts/3d/](concepts/3d/) (`KEY/KEY-ISLAND.webp`, `KEY/KEY-BATTLE.webp`, `ENV/ENV-ISLAND.webp`, `ENV/ENV-KIT-*.webp`, `BLD/BLD-*.webp`, `CHR/CHR-*.webp`, `PROP/*.webp`), [CONCEPT_BRIEF.md](CONCEPT_BRIEF.md) và bảng [CONCEPT_BOARD.md](CONCEPT_BOARD.md). Khi có khác biệt nhỏ giữa `CONCEPT_BRIEF.md` và ảnh duyệt + cột *"Ghi chú PM"* trong `CONCEPT_BOARD.md`, **ưu tiên theo ảnh duyệt & Ghi chú PM** (ghi rõ tại các mục liên quan).
Liên quan: [CONCEPT_BRIEF.md](CONCEPT_BRIEF.md), [CONCEPT_BOARD.md](CONCEPT_BOARD.md), [ASSET_SOURCING.md](ASSET_SOURCING.md), [BLENDER_PIPELINE.md](BLENDER_PIPELINE.md), [ASSET_REGISTER.csv](ASSET_REGISTER.csv), [UI_STYLE_GUIDE](../ux/UI_STYLE_GUIDE.md).

> Bài học bản cũ: trộn phong cách (mech thực tế + quái hoạt hình, asset sơ sài không đồng bộ tỉ lệ) và UI dựng sơ sài bằng code **bị PM từ chối**. Mọi asset phải qua checklist mục 12 trước khi dùng.

Ký hiệu: **[GĐ]** = giả định chưa đo, cần xác minh trên máy phòng lab.

---

## 1. Tóm tắt phong cách (B2 — D-26)

**B2 — Gạch nhựa lắp ghép lì lai địa hình stylized**:
- **Công trình, tường thành, đường lát, bệ quân, đạo cụ kiến trúc, nhân vật (Robot & Quái)**: dựng theo ngôn ngữ **gạch nhựa lắp ghép lì (matte-satin ABS)**, bề mặt phẳng có **cạnh bo nhẹ**, **ít núm tròn** (chỉ điểm trên mặt phẳng ngang lộ ra như viền đế, gờ mái, bậc thềm — không phủ núm dày đặc gây rối mắt và nặng lưới).
- **Địa hình, biển, bãi cát, vách đá ven đảo, cây cối, bụi hoa, đá thiên nhiên, mây**: phong cách **stylized hoạt hình mượt** (bo mềm, không ghép gạch, không đế núm tròn) để tạo tương phản dễ chịu và nhẹ tam giác cho GPU tích hợp Intel Iris Xe / phòng máy (P-34 rev 2).
- **Ánh sáng & không khí**: **nắng chiều vàng ấm** (golden afternoon) chiếu từ trên-trái, **bóng đổ dài mềm màu xanh-tím lạnh**, màu sắc tươi sáng cân bằng, **không viền đen (no cel-outline)**, không bụi bẩn PBR realistic, không low-poly phẳng cạnh sắc.
- **Cảm xúc chủ đạo**: *"công trình đồ sộ, binh lính dồi dào"* — hòn đảo pháo đài rộng rãi, rõ silhouette ở góc camera chéo cao, khơi gợi niềm tự hào học Python và xây đảo của học sinh THCS.

---

## 2. Thế giới

| Thành phần | Phong cách | Yêu cầu (rút từ ảnh duyệt `KEY-ISLAND`, `ENV-*`, `BLD-*`) |
| --- | --- | --- |
| Đảo pháo đài (`ENV-ISLAND`) | Địa hình **mượt stylized** + tường thành **gạch nhựa B2** | Đảo phẳng rộng tối đa cho lưới xây dựng **24×14 ô** (`48×28 m`, tổng khối đảo ~60×40 m): mặt cỏ xanh `#86C845`/`#4F9A2F`, viền cát `#F1DCA2`, vách đá ven bờ bo mượt + khe thác nhỏ (`ENV-SHORE`), tường thành đá xám `#9CA4A8` + tháp góc răng cưa bao chu vi. |
| Biển & nền xa | **Mượt stylized** | Biển xanh ngọc trong (`#4FD6D2` nông → `#1E8CC8` sâu) có bọt trắng `#F2FBFF` viền bờ; đảo đá nhỏ xa + mây trắng mềm (`ENV-DISTANT`) ở rìa khung để không lộ mép biển ở 5 độ phân giải. |
| Đường đi & bệ quân (`ENV-PATH`, `ENV-PEDESTAL`, `ENV-GATE`) | **Gạch nhựa B2** | Layout `standard`: **1 tuyến đường đá duy nhất** lát phiến gạch vát cạnh từ cổng vòm đá xám (trái) tới Nhà chính (phải); đúng **5 bệ đặt quân** 2×2 m có vòng viền phát sáng cyan `#3FE0FF`. |
| Thực vật & đá thiên nhiên (`ENV-KIT-NATURE`) | **Mượt hoàn toàn kiểu hoạt hình B2** | Cây cọ (`ENV-PALM`), cây tán tròn (`ENV-TREE`), thông (`ENV-PINE`), bụi hoa (`ENV-BUSH`), cụm đá ven bờ (`ENV-ROCK`) điêu khắc bo mượt, **không đế núm tròn, không đá/cây ghép khối** *(Ghi chú PM)*. Đặt gọn ở 4 góc/rìa đảo để không che công trình, đường đi hay ô đặt quân. |
| Công trình chính (`BLD-*`) | **Gạch nhựa B2** (Kiến trúc Học viện & Pháo đài cổ điển) | Tường kem `#F0E2C4`, đá xám `#9CA4A8`, khung gỗ nâu `#8A5A34`, cột cổ điển, cửa vòm, cờ sách vàng `#E8B84A`:<br>• **Nhà chính** (`town_hall`, 2×2 ô, L2→L4, **đồ sộ nhất đảo**): mái chóp/dốc xanh dương `#2F5DB5`, viền vàng `#E8B84A`, sách mở phát sáng cyan `#3FE0FF` ở L4.<br>• **Doanh trại** (`barracks`, 2×2 ô, L1→L3, **đồ sộ thứ 2 đảo**): thành đá xám `#9CA4A8` + cờ xanh dương; **cả L1–L3 dùng mái bằng có răng cưa + cờ, bỏ hoàn toàn mái chóp xanh** *(Ghi chú PM — mái chóp xanh chỉ dành riêng cho Nhà chính)*; L3 to hơn L2 nhưng thấp và ít nổi bật hơn Nhà chính L4.<br>• **Xưởng máy** (`workshop`, 2×2 ô, L1→L3): mái cam `#E2733A`, ống khói, bánh răng cơ khí, cần cẩu/lõi cyan ở L3.<br>• **Kho chứa** (`storage`, 2×1 ô, L1→L3): gỗ ấm `#8A5A34` + móng/vòm đá xám, ròng rọc, thùng hàng & gạch vàng-cam dự trữ. |
| Đồ trang trí & nhà nhỏ (`BLD-KIT-DECOR`, `ENV-KIT-PROPS`) | **Gạch nhựa B2** (riêng tán cây trong `BLD-TREE` giữ **mượt**) | Bến gỗ + thuyền (`BLD-DOCK`), Tháp canh (`BLD-WATCHTOWER`), Nhà dân 1×1 (`BLD-HOUSE`: tường kem, khung gỗ, mái dốc xanh dương `#2F5DB5` theo `BLD-KIT-DECOR`), Tinh thể (`BLD-CRYSTAL`), Bồn cây (`BLD-TREE`), Cụm thùng hàng (`BLD-CRATE`), hàng rào, đèn lồng, cờ sách, luống rau. |
| Bản đồ khu vực 16 đảo (`ENV-REGION`) | Quần đảo thu nhỏ B2 | 16 đảo thu nhỏ phân tầng theo cấp đảo rải tự nhiên trên biển xanh ngọc; đảo học sinh nổi bật bằng vòng nước sáng cyan `#3FE0FF` + cờ xanh cao. |

Toàn bộ model 3D công trình, đảo và đạo cụ **tự dựng bằng script Blender tái lập được (D-24, P-33)**, dùng chung 1 material `M_Palette_Main`. Các cấp nâng cấp công trình tăng rõ độ đồ sộ (tầng, tháp, cột, viền vàng, cờ) bằng module/prop gắn thêm để tiết kiệm ngân sách P-34 rev 2.

### 2.1. Ngôn ngữ gạch (Brick Language)

Mọi model thuộc nhóm **gạch nhựa B2** (công trình, tường thành, đường lát, bệ quân, đạo cụ kiến trúc) tuân thủ chung hệ quy chuẩn sau để ghép khớp tuyệt đối trên lưới đảo `2,0 m / ô` (`content/config/island.json`):

| Thông số | Giá trị chuẩn | Lý do & cách áp dụng |
| --- | --- | --- |
| **Đơn vị module ngang (1U = 1 bước núm)** | **0,20 m** | 1 ô lưới `2,0 × 2,0 m` = đúng **10 × 10U**; công trình 2×2 ô (`4,0 × 4,0 m`) = **20 × 20U**; tường/đế chia chẵn không lẻ mép. |
| **Chiều cao 1 tấm (1 plate = 1P)** | **0,08 m** | Đế baseplate, viền gờ, bậc thềm, mặt lát phẳng (tile), ngói mái mỏng. |
| **Chiều cao 1 viên gạch chuẩn (1 brick = 3P)** | **0,24 m** | Tỉ lệ `0,24 / 0,20 = 1,2` khớp tỉ lệ kinh điển (`9,6 / 8,0 mm`) của gạch nhựa lắp ghép; 1 tầng nhà = 5–7 hàng gạch (`1,20–1,68 m`). |
| **Kích thước núm tròn (stud)** | **Ø 0,12 m** (`r = 0,06 m`), cao **0,045 m** | Dựng bằng trụ **8 cạnh**, bỏ mặt đáy (chỉ 16–24 tris/núm), bo nhẹ mép trên hoặc giữ phẳng sạch để không phình tam giác. |
| **Bo cạnh (bevel)** | **0,012–0,018 m**, **1 segment** | Đủ bắt nắng chiều vàng ấm tạo viền sáng mềm ở rìa viên gạch, nhìn rõ ranh giới khối nhựa lì mà không tăng gấp 3–4 lần số tam giác. |
| **Mật độ núm** | **Ít núm** (chỉ trên mặt ngang lộ ra) | Chỉ đặt núm trên rìa đế baseplate, gờ tường thành, bậc thềm, đỉnh trụ/bệ; mặt tường đứng, mặt mái lát (slope/tile) và sàn đi **phẳng bo cạnh**, không phủ kín núm. |
| **Cách giả khe ghép (seam)** | **Viên bản rộng + bo cạnh + xen sắc độ** | (1) Ghép bằng viên bản rộng (`2×4U`, `2×6U`, `1×4U`) đặt so le kiểu mạch gạch thay vì tách nhỏ từng viên `1×1U`; (2) cạnh bo `0,012–0,015 m` tự tạo rãnh bóng nhẹ giữa các viên liền kề (không chừa khe hở xuyên thấu gây lọt sáng); (3) xen nhẹ sắc độ sáng/tối (`wall` / `wall-light` / `wall-dark`, `roof-blue` / `roof-blue-light` / `roof-blue-dark`) trên cùng `M_Palette_Main`. |
| **Chi tiết giữ mượt stylized (không gạch)** | Địa hình, nước, cây cối, bụi hoa, đá thiên nhiên, mây, VFX | Đúng tinh thần B2 (`ENV-SHORE`, `ENV-KIT-NATURE`, `BLD-TREE` tán lá): bo tròn mượt, smooth shading, không đặt đế núm dưới cây/đá tự nhiên. |

> Quy tắc thương hiệu (D-26): Tuyệt đối **không** khắc chữ `"LEGO"` hay logo bất kỳ lên đỉnh núm; đỉnh núm luôn để trơn.

---

## 3. Nhân vật (Robot & Quái)

Toàn bộ nhân vật 3D **tự dựng bằng script Blender tái lập được (D-24, P-33)**, đồng bộ 100% hệ tỉ lệ **Minifigure / Bigfig kinh điển** (không dùng Chibi đầu to) và ngân sách P-34 rev 2.

| Nhóm | Hình dáng & tỉ lệ (theo `CHR-ROBOT-*`, `CHR-MONSTER-TRIO`) | Màu sắc chính |
| --- | --- | --- |
| **Robot quân ta** (`CHR-ROBOT-BASE`) | **Một khung Minifigure kinh điển duy nhất** (cao ~1,8 m): đầu trụ trắng có núm trơn trên đỉnh, mặt kính đen bóng `#18213D` + 2 mắt LED cyan `#5CE4FF`, thân khối vát nhẹ, tay khớp chữ C, chân khối chuẩn, socket gắn phụ kiện ở `head` / `back` / `weapon`. **Không áo choàng, không mũ trùm.** | Thân nhựa lì trắng `#F3F6FA` + màu nhấn theo vai trò + mắt LED `#5CE4FF`. |
| **Xạ thủ (`archer`)** *(bắt buộc 0.1)* | Khung Robot gốc + giáp vai xanh + cầm nỏ/cung năng lượng cyan (`PROP-ARROW`). | Xanh dương `#2E7BF0` + năng lượng cyan `#3FE0FF`. |
| **Pháo thủ (`cannon`)** *(bắt buộc 0.1)* | Khung Robot gốc + giáp vai cam dày + đeo pháo vai hạng nặng (`PROP-CANNONBALL`). | Cam `#F08A24` + xám đậm `#3A424D`. |
| **Pháp sư băng (`frost`)** *(bắt buộc 0.1)* | Khung Robot gốc (**giữ nguyên robot trắng mặt kính đen + mắt LED cyan, không áo choàng**) + giáp vai tinh thể băng + cầm trượng băng (`PROP-ICESHARD`). | **Băng trắng trong mờ `#EBF3FA` + bạc lạnh `#D6DCE6` + điểm nhấn tím oải hương nhạt `#C8B2F7`** *(theo ảnh duyệt & Ghi chú PM — thay `#8FE0FF` trong `CONCEPT_BRIEF §10.2` để tách hẳn khỏi Xạ thủ xanh dương từ camera cao và không nhầm với Quái tím đậm)*. |
| **Quái Thường (`normal`)** | Minifigure quái tím (~1,8 m), 2 sừng cong, mắt sáng hồng-tím, **giáp vai gai xám đậm, giáp ngực họa tiết cổ ngữ, đai lưng khóa & túi nhỏ, giáp cổ tay/gối** *(Ghi chú PM — ngang mức chi tiết robot)*. | Tím `#8C4FD6` / `#552A97` + giáp xám đậm `#464E57`. |
| **Quái Nhanh (`fast`)** | Minifigure quái tím dáng gọn lao tới (~1,65 m), mũ giáp gai, hàng vây lưng, **dây đai chéo chiến thuật có sọc phát sáng, đai hông, giáp cổ tay & bọc gối**. | Tím `#8C4FD6` / `#552A97` + sọc sáng `#C07CFF`. |
| **Quái Trâu (`tank`)** | **Bigfig** quái tím đô con (~2,8 m), đầu trụ có núm, giáp vai gai & giáp ngực/lưng gạch đá xám, nắm đấm vuông lớn. | Tím đậm `#552A97` + giáp đá xám `#9CA4A8`. |
| **Boss (hoãn, P-15)** | **Hoãn sau 0.1** — ẩn hoàn toàn trong bản 0.1; khi mở khóa sẽ dựng Bigfig/Titan gạch đá tím đồng bộ hệ B2. | Tím đậm + emissive `#C07CFF`. |

**Nâng cấp tạm thời trong trận (P-16)**: mỗi robot có **3 mức nhìn** (`Lv1 → Lv2 → Lv3`) dựng bằng material variant + phụ kiện gắn socket `head`/`back`/`weapon`:
- **Lv1**: giáp vai cơ bản + vũ khí chuẩn.
- **Lv2**: giáp vai dày hơn + lõi ngực phát sáng mạnh hơn + vũ khí nâng cấp.
- **Lv3**: thêm viền vàng `#E8B84A` + cánh/ăng-ten/radar lưng + hào quang nhẹ (cyan cho Xạ thủ/Pháo thủ; trắng–tím oải hương cho Pháp sư băng).

Robot đứng trên bệ gạch đặt quân 2×2 m (`ENV-PEDESTAL`) có viền phát sáng cyan `#3FE0FF`.

---

## 4. Animation

| Đối tượng | Clip | Loop | Độ dài gợi ý | Ghi chú |
| --- | --- | --- | --- | --- |
| Robot | `Idle` | loop | 1.5–2.5 s | Nhún nhẹ, giữ dáng Minifigure chắc |
| Robot | `Attack` | không | 0.6–1.0 s | Animation Event `OnHitFrame` tại khung bắn |
| Robot | `Hit` | không | 0.2–0.4 s | |
| Robot | `Die` | không | 0.8–1.2 s | Giữ khung cuối |
| Robot | `Spawn`, `Victory` | không | 0.5–1.5 s | Tùy chọn |
| Robot làng | `Walk` (loop ~1 s), `Build` (loop 1–1.5 s) | | | Tùy chọn |
| Quái | `Walk` | loop | 0.6–1.0 s | Bắt buộc |
| Quái | `Hit` (0.2–0.4 s), `Die` (0.6–1.0 s) | không | | Bắt buộc |
| Boss | `Walk`, `Attack`, `Hit`, `Die` | | | Hoãn (P-15) |

- Socket/bone `muzzle` trên robot bắn làm điểm xuất đạn; `head`, `back`, `weapon` cho phụ kiện nâng cấp Lv2/Lv3.
- Thiếu clip: **ưu tiên tween rẻ trong Unity** (bob, squash-stretch, lắc, scale-pop, fade) trước khi làm thêm clip nặng.

---

## 5. Camera và khung hình

- Perspective, **FOV 30–35°** (chuẩn **32°**), pitch **50–55°** (chuẩn **52°**), yaw **45°** (chéo). [GĐ: tinh chỉnh khi lắp beauty shot Unity]
- Đảo chiếm ~90% khung 16:9; biển lấp kín mép; UI nổi đè lên (panel phải 34% chiều ngang ở PvE, min 360 / max 440 px theo khung 1280×720 — `UI_STYLE_GUIDE §1`).
- Độ phân giải cần kiểm: **1920×1080, 1280×720, 1366×768, 1440×900, 1280×1024** (5:4 — không được lộ mép biển hay mép nền).
- Pan/zoom giới hạn trong khung đảo.

---

## 6. Bảng màu cảnh (đồng bộ `CONCEPT_BRIEF §10.2` & ảnh duyệt GC)

| Token | Hex | Nhóm | Dùng cho |
| --- | --- | --- | --- |
| `sea-shallow` | `#4FD6D2` | Biển & địa hình mượt | Nước gần bờ |
| `sea-deep` | `#1E8CC8` | Biển & địa hình mượt | Nước xa |
| `foam` | `#F2FBFF` | Biển & địa hình mượt | Bọt biển, mây |
| `sand` | `#F1DCA2` | Biển & địa hình mượt | Bãi cát ấm |
| `grass-light` | `#86C845` | Biển & địa hình mượt | Mặt cỏ sáng, lá sáng |
| `grass-dark` | `#4F9A2F` | Biển & địa hình mượt | Cỏ bóng, tán cây |
| `rock` | `#9CA4A8` | Kiến trúc & đá | Đá pháo đài, tường thành, móng gạch, vách đá |
| `rock-shadow` | `#626B72` | Kiến trúc & đá | Đá tối, khe bóng |
| `path` | `#D8C49C` | Kiến trúc & đá | Đường lát đá ấm |
| `wall` | `#F0E2C4` | Kiến trúc gạch B2 | Tường đá kem (Nhà chính, Xưởng) |
| `wall-warm` | `#E8D3A0` | Kiến trúc gạch B2 | Tường gạch kem-vàng nhạt (Nhà dân `BLD-HOUSE`) |
| `wood` | `#8A5A34` | Kiến trúc gạch B2 | Khung gỗ, bến tàu, Kho, hàng rào |
| `roof-blue` | `#2F5DB5` | Kiến trúc gạch B2 | Mái Nhà chính, cờ sách |
| `roof-slate` | `#6F8FCB` | Kiến trúc gạch B2 | Mái ngói xanh slate dịu (Nhà dân `BLD-HOUSE`) |
| `roof-orange` | `#E2733A` | Kiến trúc gạch B2 | Mái Xưởng máy, gạch vật liệu |
| `gold-trim` (`metal-gold`) | `#E8B84A` | Kiến trúc & cúp | Viền vàng L3/L4, biểu tượng sách, cúp Vàng |
| `brick-red` | `#D94B43` | Gạch nhấn & hoa | Gạch nhựa đỏ, ruy băng Hạng 1, hoa đỏ |
| `robot-white` | `#F3F6FA` | Nhân vật Minifigure | Thân robot nhựa lì trắng |
| `robot-visor` | `#18213D` | Nhân vật Minifigure | Mặt kính đen bóng |
| `robot-eye` | `#5CE4FF` | Nhân vật Minifigure | Mắt LED cyan (emissive) |
| `role-archer` | `#2E7BF0` | Nhân vật Minifigure | Nhấn Xạ thủ |
| `role-cannon` | `#F08A24` | Nhân vật Minifigure | Nhấn Pháo thủ |
| `role-frost-ice` | `#EBF3FA` | Nhân vật Minifigure | Giáp băng trắng trong mờ Pháp sư băng *(thay `#8FE0FF` theo Ghi chú PM)* |
| `role-frost-silver` | `#D6DCE6` | Nhân vật Minifigure | Bạc lạnh Pháp sư băng |
| `role-frost-lavender` | `#C8B2F7` | Nhân vật Minifigure | Điểm nhấn tím oải hương nhạt Pháp sư băng |
| `monster` | `#8C4FD6` | Quái Minifigure/Bigfig | Thân quái tím nhựa lì |
| `monster-dark` | `#552A97` | Quái Minifigure/Bigfig | Quái tím đậm, bóng quái |
| `magic-glow` | `#C07CFF` | Emissive | Sọc sáng quái, cổng quái, vân năng lượng |
| `select-glow` | `#3FE0FF` | Emissive | = `--color-highlight` (`UI_STYLE_GUIDE`); viền chọn công trình/bệ quân, biểu tượng sách L4 |

*Ghi chú đồng bộ*: `role-ice` (`#8FE0FF` cũ trong `CONCEPT_BRIEF §10.2`) vẫn giữ trong `palette.json` làm màu phụ trợ tinh thể/nước nông, nhưng **Pháp sư băng (`frost`) bắt buộc dùng bộ 3 token `role-frost-ice` (`#EBF3FA`) + `role-frost-silver` (`#D6DCE6`) + `role-frost-lavender` (`#C8B2F7`)** theo ảnh `CHR-ROBOT-FROST.webp` và `KEY-BATTLE.webp` đã duyệt.

Màu UI (panel, nút, đúng/sai): **không định nghĩa ở đây** — dùng token `--color-*` trong [UI_STYLE_GUIDE.md](../ux/UI_STYLE_GUIDE.md).

### 6.1. Texture palette dùng chung (`T_Palette_Main.png`)

Mọi model tĩnh dùng chung **một material** `M_Palette_Main` trỏ vào `unity/Assets/_Project/Art/Textures/T_Palette_Main.png` (512×512 px, lưới **16×16 ô**, mỗi ô 32×32 px phủ đặc cùng màu chống rỉ mipmap), sinh tất định từ `tools/blender/palette/palette.json` bằng `tools/blender/palette/make_palette.py`. Model gán màu bằng hàm `paint(obj, token)` đặt UV mặt vào chính giữa ô.

| Hàng | Nhóm | Các token chính (cột 0 → …) | Ghi chú |
| --- | --- | --- | --- |
| 0 | Địa hình mượt | `sea-shallow` (0,0), `sea-deep` (1,0), `foam` (2,0), `sand` (3,0), `sand-light` (4,0), `sand-dark` (5,0) | Biển, bọt, bãi cát + 2 sắc độ |
| 1 | Địa hình mượt | `grass-light` (0,1), `grass-light-hi` (1,1), `grass-light-lo` (2,1), `grass-dark` (3,1), `grass-dark-hi` (4,1), `grass-dark-lo` (5,1) | Cỏ & tán cây mượt + 2 sắc độ |
| 2 | Đá & đường | `rock` (0,2), `rock-light` (1,2), `rock-dark` (2,2), `rock-shadow` (3,2), `path` (4,2), `path-light` (5,2), `path-dark` (6,2), `cliff` (7,2), `cliff-light` (8,2), `cliff-dark` (9,2) | Đá pháo đài, đế gạch, đường lát & vách đá đảo nâu-xám ấm |
| 3 | Nhựa gạch kiến trúc | `wall` (0,3), `wall-light` (1,3), `wall-dark` (2,3), `wood` (3,3), `wood-light` (4,3), `wood-dark` (5,3), `wall-warm` (6,3), `wall-warm-light` (7,3), `wall-warm-dark` (8,3) | Tường kem, khung gỗ & tường kem-vàng Nhà dân + 2 sắc độ |
| 4 | Nhựa gạch mái | `roof-orange` (0,4), `roof-orange-light` (1,4), `roof-orange-dark` (2,4), `roof-blue` (3,4), `roof-blue-light` (4,4), `roof-blue-dark` (5,4), `roof-slate` (6,4), `roof-slate-light` (7,4), `roof-slate-dark` (8,4) | Mái cam (Xưởng), mái xanh (Nhà chính) & mái xanh slate dịu (Nhà dân) |
| 5 | Nhựa nhân vật Robot | `robot-white` (0,5), `robot-visor` (1,5), `robot-eye` (2,5), `role-archer` (3,5), `role-cannon` (4,5), `role-ice` (5,5), `role-guard` (6,5), `role-healer` (7,5), `role-frost-ice` (8,5), `role-frost-silver` (9,5), `role-frost-lavender` (10,5) | Robot trắng + màu vai trò (gồm bộ Pháp sư băng đã chốt) |
| 6 | Nhựa Quái & Emissive | `monster` (0,6), `monster-dark` (1,6), `magic-glow` (2,6), `select-glow` (3,6), `monster-armor` (4,6), `monster-armor-light` (5,6), `monster-armor-dark` (6,6), `monster-eye` (7,6) | Quái tím, giáp quái xám đậm/sáng/tối, mắt & cổ ngữ hồng-tím emissive, viền chọn |
| 7 | Nhựa nhấn & chi tiết | `window-glass` (0,7), `window-glow` (1,7), `metal-dark` (2,7), `metal-gold` (3,7), `chimney-dark` (4,7), `flower-yellow` (5,7), `flower-pink` (6,7), `flower-red` (7,7), `brick-red` (8,7), `brick-yellow` (9,7), `brick-green` (10,7), `silver-trim` (11,7), `bronze-trim` (12,7) | Kính, đèn ấm, kim loại/vàng/bạc/đồng, gạch nhựa nhấn & hoa |

---

## 7. Shading, ánh sáng, hậu kỳ

- **Pipeline: URP** (D-18). Dự phòng Built-in: cùng quy tắc, shader tương đương, bỏ phần chỉ có ở URP Volume.
- **Chất liệu nhựa lì B2 (ABS matte-satin)**:
  - **Roughness cao (`0.68–0.78`)**, **Specular nhẹ (`0.22–0.28`)**, Metallic = `0.0` (trừ điểm nhấn `metal-gold`/`silver-trim` có thể nâng nhẹ specular qua variant), không bóng loáng chói gắt, không vết bẩn/xước PBR realistic.
  - Bề mặt dùng màu đặc từ palette atlas `T_Palette_Main.png` + shading lit mềm (half-lambert/wrap nhẹ, bóng ngả xanh-tím lạnh); không dải toon cắt cứng.
  - **Không viền đen (no cel-outline)**. Viền chọn công trình / ô đặt quân dùng phát sáng cyan `select-glow` (`#3FE0FF`).
- **Ánh sáng chuẩn — Nắng chiều vàng ấm** (một preset cho mọi scene game & `tools/blender/preview/preview.py`):
  - **Directional Sun**: vàng ấm `#FFE8BC` (hoặc `#FFF1D6`), cường độ `1.3–1.4` trong Unity (`~2.8` trong EEVEE), chiếu từ **trên-trái** (góc X `46–50°`, Y `−35°`), bóng đổ dài mềm.
  - **Bóng & Ambient xanh-tím lạnh**: Sky/Equator/Ground gradient ngả xanh-tím mềm (trời `#B8D4F8`, xích đạo `#C6C4E8`, bóng đất `#7A80A8`) để mặt khuất nắng giữ độ trong trẻo đúng ảnh `KEY-ISLAND` / `BLD-KIT-DECOR`; shadow distance phủ khung nhìn camera (≈ 150 m khi nhìn toàn đảo), High 2 cascade mềm, Low 1 cascade cứng (P-34 rev 3).
- **Hậu kỳ (URP Volume)**: Tonemapping Neutral/ACES, Color Adjustments (saturation +8–12, contrast +4), Bloom nhẹ cho các chi tiết emissive (`robot-eye`, `select-glow`, `window-glow`, sách L4 — threshold `1.0`, intensity `0.25–0.30`), Vignette `0.12`. Không DOF, không motion blur, không SSAO nặng.
- **Nước**: shader stylized mượt (chuyển màu `#4FD6D2` → `#1E8CC8` theo độ sâu + bọt trắng viền bờ `#F2FBFF` + gợn UV nhẹ), không phản chiếu realtime.

---

## 8. Tỉ lệ và lưới

- 1 unit = **1 m**. Pivot giữa đáy `(0, 0, 0)`, Y lên, mặt trước nhìn `+Z` (trong Unity; trong Blender nhìn `−Y`, `Z` lên).
- Lưới xây dựng (`content/config/island.json`): **ô 2,0 m × 2,0 m** (= 10×10U gạch); công trình 1×1 (`2×2 m`), 2×1 (`4×2 m`) hoặc 2×2 (`4×4 m`). Bệ đặt quân PvE = 1 ô (`2×2 m`).
- Chiều cao tham chiếu (khớp `CONCEPT_BOARD.md` & `T-120b`):
  - **Robot Minifigure**: ~1,8 m (bệ 0,45 m).
  - **Quái**: Thường ~1,8 m; Nhanh ~1,65 m; Trâu (Bigfig) ~2,8 m.
  - **Nhà dân 1×1 (`SM_Bld_House`)**: đế 2,0 × 2,0 m, cao **3,0–3,5 m** (tường ~1,6 m, mái dốc vừa, ống khói gọn khớp `BLD-KIT-DECOR`).
  - **Công trình chính**: Xưởng L1–L3 `3,4–6,4 m`; Kho L1–L3 `2,8–5,2 m`; Doanh trại L1–L3 `3,6–6,0 m`; **Nhà chính L2–L4 `4,8–8,0 m`** (cao & đồ sộ nhất đảo).
  - **Cây cọ**: `4,0–5,0 m`; đường đá rộng `2,0 m`.

---

## 9. Ngân sách hiệu năng (P-34 rev 3)

Cấu hình chuẩn: máy PM **Intel Iris Xe** (GPU tích hợp), i5-1340P, RAM 16 GB, màn 1920×1200; cấu hình Low cho máy phòng máy (Q-13). **Đo bằng bản build** (`tools/build/run-perf.ps1`, cảnh `Sandbox/Perf/PerfIsland`), không đo trong Editor. Số đo S-06 (10/12/2026): High 1080p **113 fps** (1% thấp 54), Low 720p **343 fps** (1% thấp 233).

| Mức chất lượng | Mục tiêu FPS (tiêu chí chính) | Trần bộ đếm Unity (gồm pass bóng) | Bóng / hậu kỳ |
| --- | --- | --- | --- |
| **High** (máy PM) | ≥ 60 fps trung bình **và** ≥ 45 fps 1% thấp ở 1080p | ≤ 900k tam giác, ≤ 450 batch (SRP Batcher + GPU instancing) | 1 directional, bóng 2 cascade mềm, `shadowDistance` phủ cả đảo theo khung camera (~150 m); post theo mục 7 |
| **Low** (phòng máy) | ≥ 30 fps ở 720p | ≤ 500k tam giác, ≤ 300 batch | Render scale 0.8; bóng 1 cascade cứng; bỏ bloom/vignette; LOD bias 0.6 |

| Hạng mục model | Ngân sách (P-34 rev 3, giữ như rev 2) |
| --- | --- |
| Công trình thường | **3–12k tris** (Nhà dân 1×1: 3–6k tris, không LOD) |
| Nhà chính | **≤ 18k tris** (có LOD1 ~50%) |
| Robot | **6–12k tris**, ≤ 40 bone, 4 bone/vertex |
| Quái thường | **4–8k tris** (hỗ trợ 13 con cùng lúc) |
| Cây | **1–4k tris** |
| Đạo cụ nhỏ | **0,2–2k tris** |
| Khối đảo chính | **30–80k tris** |
| Đảo thu nhỏ (bản đồ lớp) | **2–5k tris** |
| Material / model | **≤ 2 material/model** (model tĩnh ưu tiên 1 material `M_Palette_Main`) |
| Texture | Palette atlas **256–1024²** (`T_Palette_Main.png` = 512²); texture chi tiết ≤ 1024²; địa hình ≤ 2048² |
| LOD | Model **> 8k tris** phải có LOD1 (~50% tam giác) |
| Hình khối & shading | Cạnh bo nhẹ nhựa lì B2 (công trình/nhân vật) & mượt stylized (địa hình/cây); không low-poly phẳng cạnh sắc |
| Nén | BC7 màu, BC5 normal; mip bật cho 3D, tắt cho UI |
| Đèn realtime | 1 directional + ≤ 4 point light; đèn cột dùng emissive |

---

## 10. Quy ước đặt tên

- Thư mục: `Assets/ThirdParty/<Vendor>/<Pack>/` (nguyên gốc: được xóa file không dùng, **không sửa nội dung**); `Assets/_Project/Art/{Models,Materials,Textures,Prefabs,Animations,VFX}/<Nhóm>/`.
- Tiền tố: `SM_` static mesh, `SK_` skinned mesh, `M_` material, `T_` texture (`_D` màu, `_N` normal, `_E` emissive, `_M` mask), `PF_` prefab, `PFV_` prefab variant, `AC_` animator controller, `A_` clip, `VFX_` hiệu ứng, `SPR_` sprite, `FNT_` font asset.
- Mẫu: `<Tiền tố>_<Nhóm>_<Tên>_<Biến thể>`, PascalCase, tiếng Anh không dấu. Ví dụ: `PFV_Robot_Archer_Lv2`, `SK_Monster_Tank`, `SM_Bld_House`, `PF_Bldg_Barracks_L2`, `M_Palette_Main`, `A_Robot_Archer_Attack`, `VFX_Hit_Ice`.
- Nhóm: `Env`, `Bld`/`Bldg`, `Prop`, `Robot`, `Monster`, `Boss`, `Proj`, `UI`.

---

## 11. Nên / không nên

**Nên**:
- Tự dựng toàn bộ model 3D bằng script Blender trong `tools/blender/` (D-24, P-33), dùng chung hệ module gạch §2.1, palette `T_Palette_Main.png` và material `M_Palette_Main`.
- Giữ rõ ranh giới B2: công trình/robot/quái là gạch nhựa lì ít núm bo cạnh nhẹ; địa hình/biển/cây cối/bụi hoa/đá thiên nhiên mượt stylized.
- Phân biệt vai trò Robot & Quái ngay từ silhouette + màu nhấn ở camera cao (Xạ thủ xanh, Pháo thủ cam, Pháp sư băng trắng-bạc-tím oải hương, Quái tím).
- Kiểm mọi asset bằng ảnh ArtCheck đặt cạnh ảnh concept đã khóa trong `docs/art/concepts/3d/`.

**Không nên / Điều cấm (gồm quy tắc D-26)**:
- **Cấm dùng chữ `"LEGO"` hay logo thương hiệu** trên mặt núm tròn, tên file, tên asset Unity, mã định danh, tài liệu người chơi hoặc giao diện UI (D-26). Gọi bằng thuật ngữ trung lập: *"gạch nhựa lắp ghép"* / *"brick"*.
- Không phủ núm tròn dày đặc lên địa hình, biển, cây cối, đá thiên nhiên hoặc toàn bộ mặt tường/mái.
- Không dùng nhựa bóng chói gắt, không viền đen truyện tranh (cel-outline), không toon bậc cứng, không PBR realistic bẩn/xước, không low-poly phẳng cạnh sắc.
- Không dùng tỉ lệ Chibi đầu to cho Robot; không mặc áo choàng/mũ trùm cho Pháp sư băng; không gắn mái chóp xanh lên Doanh trại.
- Không đưa ảnh concept sinh AI vào game (D-25); không nhúng texture vào FBX (không sinh thư mục `*.fbm/`); không hiện tính năng hoãn bản 0.1 (PvP, Boss — P-15).

---

## 12. Checklist nhất quán (ArtCheck)

Chụp trong `Assets/_Project/Scenes/Dev/ArtCheck.unity` (ánh sáng nắng chiều + bóng xanh-tím §7, camera §5, đặt cạnh ảnh duyệt trong `docs/art/concepts/3d/**` và model mẫu đã duyệt). Asset **đạt** khi qua mọi mục ★.

| # | Tiêu chí | Bắt buộc |
| --- | --- | --- |
| 1 | Đúng ngôn ngữ B2: gạch nhựa lì bo cạnh nhẹ, ít núm (công trình/nhân vật) hoặc mượt stylized (địa hình/cây/đá) | ★ |
| 2 | **Không** có chữ `"LEGO"` / logo trên núm, tên asset hay UI (D-26) | ★ |
| 3 | Màu khớp bảng màu §6 / `T_Palette_Main.png` | ★ |
| 4 | Shading nhựa lì roughness cao, specular nhẹ; **không viền đen**, **không** dải sáng/tối cắt cứng | ★ |
| 5 | Tỉ lệ, kích thước lưới 2 m/ô và pivot giữa đáy đúng §2.1 & §8 | ★ |
| 6 | Trong ngân sách tam giác, material (≤ 2, tĩnh = 1) và LOD §9 (P-34 rev 2) | ★ |
| 7 | Tái lập được từ script Blender headless `--factory-startup` (P-33); FBX không nhúng texture (không `.fbm/`) | ★ |
| 8 | License hợp lệ (P-14), đã ghi `ASSET_REGISTER.csv` | ★ |
| 9 | Chạy đúng trên URP với material dự án | ★ |
| 10 | Đủ clip bắt buộc §4 và socket (`muzzle`/`head`/`back`) đối với nhân vật | ★ (nhân vật) |
| 11 | Silhouette đọc rõ ở góc camera game (FOV 32°, pitch 52°) | ★ |
| 12 | Đặt cạnh ảnh duyệt `docs/art/concepts/3d/**` nhìn ra cùng một bộ, không "lạc loài" | ★ |

Ghi ở cột `notes` của `ASSET_REGISTER.csv`: `artcheck:pass <ngày> <ảnh>` hoặc `artcheck:fail <lý do>`.

---

## 13. Beauty shot target (vertical slice)

Dựng lại **2 cảnh 3D chuẩn** khớp ảnh đã khóa tại `docs/art/concepts/3d/KEY/` trong Unity, chụp 1920×1080, đặt cạnh ảnh duyệt để CL-1/PM nghiệm thu trước khi đóng mốc.

- **Shot A — Màn Đảo (`KEY-ISLAND` — `docs/art/concepts/3d/KEY/KEY-ISLAND.webp`)**: toàn cảnh đảo pháo đài phẳng rộng bao quanh bởi tường thành đá xám gạch nhựa có tháp góc, bến gỗ + thuyền phía trước, đường đá uốn khúc qua cổng tới **Nhà chính L4 mái xanh dương viền vàng + sách mở phát sáng cyan**, **Doanh trại đá xám mái bằng răng cưa + cờ xanh**, **Xưởng mái cam + bánh răng**, **Kho gỗ+đá**, vài Nhà dân/đạo cụ nhỏ; cây cọ mượt stylized chỉ ở 4 góc rìa; đội robot Minifigure trắng-xanh tuần tra; nắng chiều vàng ấm + bóng xanh-tím mềm trên biển xanh ngọc. Kèm UI `SCR-ISLAND` (đúng 3 nút menu dưới 0.1, ẩn hoàn toàn Đánh boss/Thách đấu — P-15).
- **Shot B — Màn Chiến đấu PvE (`KEY-BATTLE` — `docs/art/concepts/3d/KEY/KEY-BATTLE.webp`)**: layout `standard` với **1 tuyến đường đá duy nhất** từ cổng quái (trái) tới Nhà chính L4 (phải), đúng **5 bệ đặt quân** viền cyan `#3FE0FF` mang đội 5 robot 3 vai trò (Xạ thủ xanh, Pháo thủ cam, Pháp sư băng trắng-bạc-tím oải hương không áo choàng), làn sóng 3 loại quái `CHR-MONSTER-TRIO` (Thường, Nhanh, Trâu Bigfig), đạn & VFX 3D stylized từ gói miễn phí đã duyệt (`Cartoon FX Remaster Free` + `Free Quick Effects Vol. 1`). Kèm UI `SCR-PVE`.

**Tiêu chí đạt**:
- Khớp ngôn ngữ gạch nhựa B2 + địa hình mượt, bảng màu §6, ánh sáng nắng chiều & bóng xanh-tím §7, tỉ lệ nhân vật & công trình §8, góc camera §5.
- Điểm ArtCheck toàn cảnh ≥ **8/10** (CL-1 chấm, PM xác nhận *"cùng phong cách B2"*).
- Đạt ngân sách §9 (P-34 rev 3: High ≤ 900k tris / ≤ 450 batch, Low ≤ 500k / ≤ 300, đếm cả bóng); mọi asset trong cảnh có `status=verified`.
