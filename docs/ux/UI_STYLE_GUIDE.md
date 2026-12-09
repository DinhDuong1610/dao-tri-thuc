# UI Style Guide — Đảo Tri Thức

Trạng thái: **bản nháp v0.1** (28/11/2026), chủ sở hữu GM-1. Màu lấy mẫu bằng mắt từ [concept 02, 03](../sources/concept-art/) (game) và [01](../sources/concept-art/01-web-giao-vien-lo-trinh.webp) (web); GM-1 tinh chỉnh khi có UI kit thật nhưng **giữ tên token**. Luồng và ID màn: [UX_SPEC.md](UX_SPEC.md).

## 1. Nguyên tắc
- Panel navy đậm **nổi trên cảnh 3D**, viền vàng ngoài + viền xanh nhạt trong, bo góc lớn; nút chính vàng-cam nổi khối; nút phụ xanh dương.
- Một hành động chính mỗi panel (nút vàng). Trạng thái luôn có **icon + chữ**, không chỉ màu.
- Thiết kế ở **1280×720 tham chiếu** (đơn vị px trong tài liệu = px tham chiếu). `PanelSettings` (thuộc hợp đồng, §7): Scale Mode = *Scale With Screen Size*, Reference 1280×720, Screen Match Mode = *Match Width Or Height*, Match = 0.5 → 1920×1080 nhân 1.5.
- **Tỉ lệ khác 16:9** (1366×768, 1440×900 16:10, 1280×1024 5:4): bố cục neo cạnh (HUD neo trên, menu/khay neo dưới, panel phải neo phải), không đặt vị trí tuyệt đối theo 1280. Panel phải (câu hỏi, nâng cấp, xếp hạng): `width: 34%`, `min-width: 360px`, `max-width: 440px` (ref). Ở 5:4 panel phải chiếm tối đa 40% chiều ngang, khay quân thu thành cuộn ngang. **Ảnh chụp bắt buộc (DoD) cho mọi task UI: 5 độ phân giải** 1920×1080, 1366×768, 1440×900, 1280×1024, 1280×720; nên kiểm thêm Windows scale 125%/150%.

### Ghi chú khả thi UI Toolkit (Unity 6.0)
- Không có gradient/box-shadow trong USS: gradient nút, bóng đổ, viền kép, tiêu đề/logo gradient đều là **sprite** trong `UI/Sprites`. USS chỉ giữ màu phẳng, bo góc, viền, text outline.
- **Không kết hợp `border-radius` với nền 9-slice**: bo góc nằm sẵn trong sprite; phần tử dùng 9-slice đặt `border-radius: 0`.
- Sprite xuất **@2x**, khai báo `-unity-slice-left/right/top/bottom` theo pixel @2x và `-unity-slice-scale: 0.5px` (Unity 6.0 bắt buộc đơn vị `px`, ghi `0.5` báo lỗi "Expected length"), để nét ở 1080p.
- Text outline/shadow chỉ dùng với FontAsset **SDF** (§3).
- Không có UI world-space trong 6.0: name tag, nhãn công trình, mũi tên nâng là phần tử screen-space trong `slot-world-labels`, controller đặt `style.translate` mỗi `LateUpdate` qua `RuntimePanelUtils.CameraTransformWorldToPanel`; ẩn (`display: none`) khi ngoài màn hoặc sau camera.
- Click 3D (đặt quân, chọn công trình) phải kiểm `panel.Pick(screenPos)` trước; nếu trúng phần tử UI có `pickingMode = Position` thì bỏ qua raycast 3D (chống click xuyên). Phần tử trang trí đặt `picking-mode="Ignore"` **trong UXML** (`picking-mode` không phải thuộc tính USS; viết trong USS chỉ sinh cảnh báo).
- **Font qua USS**: `-unity-font-definition` **không nhận `var()`** trong Unity 6.0 (font im lặng về mặc định). Ghi thẳng `url("project://database/Assets/_Project/UI/Fonts/<Họ>/<Tên> SDF.asset")`; token `--font-*` trong `tokens.uss` chỉ là bảng tra để chép đường dẫn.
- **Toggle**: phải đặt `width`/`min-width` (vd 22px) cho `.unity-toggle__input`, nếu không ô này co về rộng 0 và cắt mất `.unity-toggle__checkmark` (gặp ở OVL-SETTINGS, T-110b).
- **Kiểm UI bằng ảnh thật**: chụp UXML trong Unity bằng PlayMode test tạm render `UIDocument` vào `RenderTexture` (PanelSettings clone có `targetTexture`), 1920×1080 và 1280×720; ảnh mắt thường/HTML mock không thay được bước này. Script chụp không commit.
- Mọi chuỗi UI lấy từ `unity/Assets/_Project/Data/Localization/vi.json` (P-12); nội dung chuẩn hóa Unicode NFC trước khi gán.

## 2. Màu (game, theme tối duy nhất)

| Token USS | Hex | Dùng cho |
| --- | --- | --- |
| `--color-panel-bg` | `#13254A` | Nền panel chính (alpha 0.94 khi nổi trên cảnh) |
| `--color-panel-bg-deep` | `#0B1A36` | HUD bar, nền khay, overlay |
| `--color-panel-inset` | `#1A3366` | Thanh đáp án, ô input, hộp tác dụng |
| `--color-panel-border-gold` | `#E8B84A` | Viền ngoài panel, viền nút menu |
| `--color-panel-border-light` | `#5FA8E6` | Viền trong panel, viền chip |
| `--color-primary` | `#FFC83D` | Nút chính (đỉnh gradient sprite `#FFDD5C` → đáy `#F5A623`) |
| `--color-primary-edge` | `#C77A12` | Cạnh khối dưới nút chính |
| `--color-on-primary` | `#3A2203` | Chữ trên nút chính |
| `--color-secondary` | `#2F7BD8` | Nút phụ, tab đang chọn |
| `--color-secondary-edge` | `#1B4E96` | Cạnh khối nút phụ |
| `--color-on-secondary` | `#FFFFFF` | Chữ trên nút phụ |
| `--color-success` | `#2FA84F` | Đúng, hợp lệ, online |
| `--color-success-bg` | `#1F6B34` | Nền đáp án đúng / hộp phản hồi đúng |
| `--color-success-border` | `#5BD36B` | Viền đúng |
| `--color-error` | `#E04848` | Sai, không hợp lệ, badge số |
| `--color-error-bg` | `#6B1F28` | Nền đáp án sai / phản hồi sai |
| `--color-error-border` | `#FF7A7A` | Viền sai |
| `--color-warning` | `#F5A623` | Mạng chậm, sắp hết giờ |
| `--color-info` | `#5FA8E6` | Dòng ⓘ, gợi ý |
| `--color-highlight` | `#3FE0FF` | Viền phát sáng công trình/ô chọn |
| `--color-text` | `#FFFFFF` | Chữ chính trên navy |
| `--color-text-muted` | `#B8C7E6` | Chữ phụ, nhãn |
| `--color-text-disabled` | `#7F93B8` | Chữ mờ phụ trên nền navy (không dùng trên nút disabled) |
| `--color-disabled-bg` | `#2B3550` | Nền nút disabled (thay sprite vàng/xanh bằng sprite phẳng màu này) |
| `--color-disabled-text` | `#9AA7C2` | Chữ trên nút disabled (≈5.0:1 trên `#2B3550`) |
| `--color-text-accent` | `#FFD54A` | Số tài nguyên nổi bật, tiêu đề vàng |
| `--color-medal-gold/silver/bronze` | `#FFC83D` / `#C9D3E0` / `#D08A4E` | Huy hiệu top 3 (luôn kèm chữ "Hạng n") |
| `--color-panel-bg-alpha` | `#13254A` alpha 0.94 | Panel nổi trên cảnh 3D |
| `--color-answer-letter-bg` | `#2A4A85` | Ô chữ cái A/B/C/D của đáp án |
| `--color-rank-self-bg` | `#1E3F7A` | Hàng "của em" trong bảng xếp hạng |
| `--color-outline-gold` / `--color-outline-dark` | `#3A2203` / `#0B1A36` | Viền chữ tiêu đề vàng / trắng (§3) |
| `--color-transparent` | alpha 0 | Bỏ nền mặc định của control Unity |
| `--color-scrim` | `#050B18` alpha 0.6 | Nền mờ modal/reconnect |

**Code block** (nền `--color-code-bg` `#0E1630`, viền `--color-panel-border-light`): `--syntax-text #E6EDF7`, `--syntax-keyword #C792EA` (def, if, for, return), `--syntax-builtin #E0A8FF` (print, len — như concept 02), `--syntax-number #F78C6C`, `--syntax-string #C3E88D`, `--syntax-operator #89DDFF`, `--syntax-comment #8A97B8` (nghiêng), `--syntax-function #82AAFF`. Tô màu bằng rich text `<color>` do controller sinh (tokenizer Python tối giản), không phụ thuộc USS.

Tương phản (tính theo WCAG): trắng trên `#13254A` ≈ 15:1; `#B8C7E6` trên `#13254A` ≈ 8.9:1; `#3A2203` trên `#FFC83D` ≈ 9.6:1; trắng trên `#1F6B34` ≈ 6.6:1; trắng trên `#2F7BD8` ≈ 4.3:1 → chỉ dùng cho chữ đậm ≥ 16 px ref (đạt mức chữ lớn 3:1); nếu cần chữ thường trên nền xanh, dùng `--color-secondary-edge`.

## 3. Typography

| Vai trò | Font | Vietnamese | License |
| --- | --- | --- | --- |
| Tiêu đề, nút, số HUD | **Baloo 2** (600–800) | ✓ subset `vietnamese` (Google Fonts, kiểm 28/11/2026) | OFL 1.1 |
| Chữ thân, đáp án, form | **Be Vietnam Pro** (400–700) — dự phòng **Nunito** | ✓ cả hai | OFL 1.1 |
| Code | **JetBrains Mono** (400/700) — dự phòng **Noto Sans Mono** | ✓ cả hai | OFL 1.1 |

- FontAsset tạo bằng **Create › Text Core › Font Asset** (không dùng TMP asset): Render Mode **SDF** (SDFAA), padding **≥ 8** (atlas 1024² trở lên), một asset **Static** bake sẵn bộ ký tự Latin + tiếng Việt đầy đủ (Basic Latin, Latin-1, Latin Extended-A/B, Latin Extended Additional U+1E00–1EFF, dấu kết hợp U+0300–0323) + một asset **Dynamic** làm fallback; bật **Clear Dynamic Data on Build**. Chuỗi kiểm tra: `ẮẰẲẴẶắằẳẵặẤẦẨẪẬấầẩẫậỨỪỬỮỰứừửữựỐỒỔỖỘốồổỗộƠỚỜỞỠỢơớờởỡợĐđ ẾỀỂỄỆếềểễệ ỳỷỹỵ`. Nghiệm thu: chụp màn hình chuỗi này ở cả 2 độ phân giải, không có ô vuông, dấu không chạm dòng trên.
- File: `unity/Assets/_Project/UI/Fonts/{Baloo2,BeVietnamPro,JetBrainsMono}/` kèm `OFL.txt`.
- Tiêu đề lớn (logo, banner) có viền chữ: `-unity-text-outline-width: 2px; -unity-text-outline-color: #3A2203` (vàng) hoặc `#0B1A36` (trắng).

| Token | Ref 720p | ≈1080p | Font / weight | Dùng cho |
| --- | --- | --- | --- | --- |
| `--font-size-display` | 40 | 60 | Baloo 2 800 | Logo, banner kết quả |
| `--font-size-h1` | 28 | 42 | Baloo 2 700 | Tiêu đề panel ("CÂU HỎI KIẾN THỨC") |
| `--font-size-h2` | 22 | 33 | Baloo 2 700 | Tên công trình, tiêu đề thẻ |
| `--font-size-button` | 22 / 16 | 33 / 24 | Baloo 2 700 | Nút chính / nút phụ |
| `--font-size-body-lg` | 18 | 27 | Be Vietnam Pro 600 | Đề câu hỏi, đáp án |
| `--font-size-body` | 16 | 24 | Be Vietnam Pro 400 | Chữ thân, giải thích |
| `--font-size-caption` | 13 | 20 | Be Vietnam Pro 500 | Chip, nhãn phụ (tối thiểu, không nhỏ hơn) |
| `--font-size-code` | 17 | 26 | JetBrains Mono 400 | Khối code; line-height 1.5 |

Token font (bảng tra, xem ghi chú `var()` ở §1): `--font-display-{semibold,bold,extrabold}` (Baloo 2), `--font-body-{regular,medium,semibold,bold}` (Be Vietnam Pro), `--font-code-{regular,bold}` (JetBrains Mono); `--font-size-button-sm` = 16 (nút phụ, ref 720p).

Line-height thân 1.4. Không dùng `-unity-font-style: italic` cho tiếng Việt thân văn.

## 4. Spacing, bo góc, viền, bóng
- **Spacing** (bội 4): `--space-1` 4, `--space-2` 8, `--space-3` 12, `--space-4` 16, `--space-5` 24, `--space-6` 32, `--space-7` 48. Padding panel 16 (720p ref); khoảng giữa thanh đáp án 8; lề màn hình 12.
- **Bo góc:** `--radius-sm` 6 (chip nhỏ, ô chữ cái), `--radius-md` 10 (thanh đáp án, input, thẻ), `--radius-lg` 16 (panel), `--radius-pill` 999 (chip tài nguyên, pill trạng thái).
- **Viền:** `--border-thin` 1 (chip, thanh), `--border-md` 2 (panel trong, nút phụ, trạng thái đúng/sai), `--border-thick` 3 (panel ngoài vàng, focus). Focus ring: 3 px `--color-highlight`.
- **Bóng/khối:** nút chính/phụ có "cạnh khối" 4 px màu `*-edge` ở đáy (sprite); khi pressed cạnh còn 1 px và nội dung dịch xuống 3 px. Panel có bóng đổ mềm trong sprite (offset y 4, blur 12, `#000` 35%).
- **Chuyển động:** `--duration-fast` 120 ms (hover), `--duration-med` 200 ms (panel vào/ra, trượt 24 px + fade). Giảm chuyển động → chỉ fade.

## 5. Component (class USS `.c-*`)

| Component | Spec | Trạng thái |
| --- | --- | --- |
| **Panel** `.c-panel` | Nền `panel-bg`, viền ngoài 3 vàng + viền trong 2 light, bo góc 16 — tất cả **nằm trong sprite 9-slice** (`border-radius: 0`), header h1 + nút đóng ✕ 36×36 góc phải. Biến thể `.c-panel--hud` (deep, không viền vàng). | — |
| **Nút chính** `.c-btn--primary` | Cao 56 (lớn, vd "TIẾP TỤC BỐ TRÍ") / 44 (thường); icon trái 24; chữ VIẾT HOA `on-primary`. | hover: sáng +8%, scale 1.02 · pressed: xem §4 · disabled: nền `--color-disabled-bg`, chữ `--color-disabled-text`, không cạnh khối, icon 🔒; lý do hiện **dưới nút** trên nền panel bằng `--color-text-muted` (≈8.9:1) · **pending**: chữ đổi "Đang gửi…", spinner 20 px trái, không bấm được · focus: ring |
| **Nút phụ** `.c-btn--secondary` | Cao 40, nền `secondary`, cạnh `secondary-edge`, chữ trắng. Biến thể `.c-btn--ghost` (viền light, nền trong suốt). | như trên |
| **Nút menu đảo** `.c-btn--menu` | 120×96, nền đá/gỗ sprite, viền vàng, icon 48 trên + nhãn dưới; badge đỏ tròn 22 số trắng góc trên phải. | selected: viền dày sáng. Tính năng hoãn (boss, thách đấu) **không đặt nút** (P-15) |
| **Chip tài nguyên** `.c-chip--resource` | Pill cao 36, nền `panel-bg-deep`, viền light 1, icon 24 trái, số `text-accent` Baloo 700 + đơn vị thường. Icon: `ic-material` (**viên gạch/tấm ván gỗ** màu cam nâu như concept 03), `ic-reinforce` (tia sét), `ic-base` (khiên), `ic-wave` (kiếm). | thay đổi: số nhảy (+n xanh / −n đỏ, có dấu) sau xác nhận server |
| **Thẻ quân** `.c-unit-card` | 136×120: chân dung render 3D (sprite 256²) trên, tên Baloo 16, dòng chi phí "⚡ 3 tiếp viện". Viền vàng. | selected: viền highlight 3 + nhấc 6 px · không đủ tiếp viện: chân dung xám 50%, chi phí đỏ + "Thiếu {n}" · khóa: ổ khóa + "Chưa mở" |
| **Đáp án** `.c-answer` | Thanh cao ≥ 48 (tự giãn 2 dòng), nền `panel-inset`, viền light 1, radius-md; ô chữ cái 40×40 trái nền `#2A4A85` chữ Baloo 700; nội dung body-lg; vùng icon 24 phải. | hover: viền highlight · selected: viền 2 highlight + ô chữ cái vàng · pending: tất cả khóa, mờ 70% trừ ô đã chọn · **correct**: nền success-bg, viền success-border, icon ✓ + nhãn ẩn "Đúng" (đọc màn hình) · **wrong (đã chọn)**: nền error-bg, viền error-border, icon ✕ · đáp án đúng khi em chọn sai: chỉ hiện nếu cấu hình cho phép lộ đáp án |
| **Hộp phản hồi** `.c-feedback` | Viền 2, radius-md, icon tròn 32 trái, tiêu đề Baloo 18 ("Chính xác! +2 tiếp viện"), giải thích body. `--correct` xanh, `--wrong` đỏ, `--info` xanh dương. | — |
| **Khối code** `.c-code` | Nền code-bg, padding 12/16, font code, giữ khoảng trắng (`white-space: pre` qua controller), cuộn dọc/ngang trong ScrollView, số dòng tùy chọn màu comment. | — |
| **Toast** `.c-toast` | Cao 48, pill, nền deep, viền theo loại, icon + chữ ≤ 60 ký tự, góc trên giữa, tự ẩn 3 s; tối đa 2 cùng lúc. | success / error / info |
| **Modal** `.c-modal` | Scrim + panel rộng 480, tiêu đề, nội dung, hàng nút (phụ trái, chính phải). Esc = Hủy. | pending ở nút chính |
| **Tab** `.c-tab` | Cao 36, chữ Baloo 16; chọn: nền secondary + chữ trắng; chưa chọn: nền trong suốt, chữ muted. | hover, focus |
| **Thanh tiến độ** `.c-progress` | Cao 12, radius-pill, rãnh `panel-bg-deep` viền light 1, phần đầy `primary` (cấp đảo) / `success` (yêu cầu) / `error` (máu căn cứ < 30%, kèm số). Luôn có nhãn số "6/8". | — |
| **Hàng xếp hạng** `.c-rank-row` | Cao 44: hạng (Baloo, top 3 có huy hiệu + chữ), avatar 32, tên + tên đảo, chấm online + "Đang chơi", điểm xây dựng phải. Hàng của em: nền `#1E3F7A` + viền vàng 1. | đồng hạng: cùng số |
| **Panel nâng quân tạm thời** `.c-panel--unit` | Panel nhỏ 320 rộng neo gần quân: chân dung 64, tên, "Cấp n/3" (3 chấm sao), chỉ số trước → sau, chi phí ⚡ tiếp viện, nhãn pill `--color-info` "Chỉ trong lượt này", nút phụ "Nâng". Khác panel nâng công trình (vàng, 🧱 vật liệu). | disabled thiếu tiếp viện/cấp 3 + lý do; pending |
| **Banner đợt** `.c-wave-banner` | Dải ngang giữa màn, sprite navy viền vàng, chữ display "ĐỢT 2"; biến thể `--won` ("Qua đợt 2!" + ✓ xanh), `--lost` ("Căn cứ đã thất thủ" + ✕ đỏ). Trượt vào 200 ms, giữ 1,5 s, `picking-mode: ignore`. | — |
| **Popup thưởng** `.c-reward` | Modal 400 rộng: tia sáng sprite, icon 96 (gạch vật liệu hoặc huy hiệu vàng/bạc/đồng), số Baloo display "+30", chữ "Hạng 1 contest", nút chính "TUYỆT!". | hàng đợi nhiều phần thưởng |
| **Name tag đảo** `.c-island-tag` | Label screen-space bám theo đảo (§1 ghi chú khả thi): bảng gỗ/khung navy radius-sm, tên HS Baloo 16, tên đảo caption, hạng "#3", chấm online. Đảo của em: viền vàng + cờ. | offline: chấm xám + không có chữ "Đang chơi" |
| **Pill trạng thái** `.c-status-pill` | Pill deep viền light, icon + chữ VIẾT HOA ("‖ TẠM DỪNG ĐỂ TRẢ LỜI", "ĐANG KẾT NỐI LẠI…"). | — |
| **Ô đặt quân** (3D) | Vòng nét đứt `highlight` + "+" khi hợp lệ; đỏ + ✕ khi không hợp lệ; pending: vòng xoay. | — |

## 6. File USS
```text
unity/Assets/_Project/UI/
  USS/tokens.uss        :root { --color-*, --font-size-*, --space-*, --radius-*, ... } — chỉ biến
  USS/base.uss          reset, font mặc định, focus ring, .u-* utility (ẩn, flex)
  USS/components.uss    .c-* (mục 5), mỗi biến thể dạng .c-x--variant, trạng thái dạng .is-selected/.is-pending/.is-correct/.is-wrong/.is-disabled/.is-locked
  USS/screens/<SCREEN-ID>.uss   chỉ bố cục riêng màn (không định nghĩa màu mới)
  UXML/<SCREEN-ID>.uxml          PHẲNG, một file/màn, ID viết hoa (vd SCR-LOGIN.uxml, PNL-BUILD.uxml)
  UXML/Components/<Name>.uxml    template dùng lại (PascalCase, vd AnswerOption.uxml)
  PanelSettings/*.asset          CX-3/CL-2 tạo ở T-004a/b; thuộc hợp đồng UI
  Fonts/  Icons/ (ic-*.png 64², SVG nguồn)  Sprites/ (9-slice panel, nút)
```
Quy tắc: không hard-code hex ngoài `tokens.uss`; controller chỉ **thêm/bỏ class trạng thái** (`is-*`) và set text, không set style inline (trừ `translate` của nhãn bám theo 3D).

## 7. Hợp đồng UI (UXML ↔ controller)

0. **PanelSettings dùng chung** `unity/Assets/_Project/UI/PanelSettings/GamePanelSettings.asset` (CX-3/CL-2 tạo ở T-004a/b; mọi file `UI/PanelSettings/*` thuộc hợp đồng UI): Scale With Screen Size, Reference 1280×720, Match Width Or Height = 0.5, Sort Order theo lớp (màn 0, panel 10, overlay 20, toast 30). Đổi giá trị này = đổi hợp đồng.
1. **Một UXML mỗi màn**, đặt **phẳng** tại `unity/Assets/_Project/UI/UXML/<SCREEN-ID>.uxml`, tên = ID màn viết hoa trong UX_SPEC (không thư mục con cho màn); template ở `UXML/Components/<Name>.uxml`. Ví dụ: `SCR-LOGIN.uxml`, `PNL-UPGRADE.uxml`, `OVL-RECONNECT.uxml`. Controller tương ứng: `LoginScreenController`, `UpgradePanelController`, `ReconnectOverlayController` trong `Scripts/Presentation/UI/`.
2. **Tên phần tử** (`name`) kebab-case, tiếng Anh, có tiền tố: `root-` (gốc màn), `panel-`, `btn-`, `lbl-` (Label), `txt-` (TextField), `img-` (ảnh/icon), `list-` (ListView/ScrollView chứa danh sách), `tab-`, `tgl-` (Toggle), `sld-` (Slider), `dd-` (DropdownField), `bar-` (ProgressBar/thanh), `chip-`, `slot-` (container để controller đổ template), `tpl-` (template item). Ví dụ `btn-submit-answer`.
3. Controller bind **chỉ bằng `name`** (`root.Q<Button>("btn-submit-answer")`), không bằng class hay thứ bậc. Class là quyền của GM-1, có thể đổi tự do.
4. Phần tử trong danh sách: template riêng `UXML/Components/<Name>.uxml`, tên con cố định (vd `RankRow.uxml`: `lbl-rank`, `img-avatar`, `lbl-name`, `lbl-island`, `img-online`, `lbl-score`).
5. **Đổi tên/xóa phần tử hợp đồng** = sửa bảng dưới trong cùng thay đổi + ghi trong báo cáo task + báo CX-3 (qua CL-1). Thêm phần tử mới không phá hợp đồng.
6. Gốc mỗi SCR/OVL tên `root-<screen-id viết thường>` (vd `SCR-LOGIN` → `root-scr-login`, `OVL-REWARD` → `root-ovl-reward`); gốc mỗi PNL tên `panel-<tên>` (vd `PNL-BUILD` → `panel-build`, `PNL-UNIT-UPGRADE` → `panel-unit-upgrade`). Có thể thêm `overlay-pending` để controller bật trạng thái chờ.
7. **Nút quay lại** luôn tên `btn-back` (trong HUD hoặc màn); không dùng tên khác như `btn-to-region`. Đích quay lại do controller quyết.
8. **Test tự động:** EditMode test `UiContractTests` (`unity/Assets/_Project/Tests/EditMode/`) liệt kê mọi `UXML/*.uxml` và `UXML/Components/*.uxml`, `CloneTree()` rồi khẳng định mỗi tên trong bảng dưới tồn tại đúng kiểu (`Q<Button>`, `Q<Label>`…). Bảng được chép thành dữ liệu test (`UiContract.json` cạnh test); sửa bảng ở đây ⇒ sửa file đó cùng thay đổi. UXML mới chưa có trong bảng ⇒ test báo lỗi.

### Phần tử bắt buộc theo màn

| Màn | Phần tử (name) |
| --- | --- |
| HUD dùng chung `Components/Hud.uxml` | `chip-material` › `lbl-material`, `chip-reinforce` › `lbl-reinforce`, `chip-base` › `lbl-base-hp`, `chip-wave` › `lbl-wave`, `btn-sound`, `btn-settings`, `btn-back` |
| HUD trận `Components/MissionHud.uxml` (dùng trong SCR-PVE) | `btn-pause`, `btn-quit-mission`, `panel-pause-menu`, `btn-resume`, `btn-pause-settings` |
| World labels `Components/WorldLabels.uxml` | `slot-world-labels` (controller đổ `IslandTag`/`BuildingLabel`, đặt vị trí mỗi LateUpdate) |
| OVL-ISLAND-NAME | `root-ovl-island-name`, `txt-island-name`, `lbl-name-hint`, `lbl-name-error`, `btn-save-name` |
| SCR-BOOT | `root-scr-boot`, `bar-loading`, `lbl-status`, `btn-retry` |
| SCR-LOGIN | `root-scr-login`, `txt-username`, `txt-password`, `btn-toggle-password`, `btn-login`, `lbl-error`, `lbl-version` |
| OVL-TUTORIAL | `root-ovl-tutorial`, `img-spotlight`, `lbl-step-title`, `lbl-step-body`, `lbl-step-index`, `btn-next`, `btn-skip` |
| SCR-REGION | `root-scr-region`, `slot-island-tags`, `tab-leaderboard`, `tab-activity`, `list-leaderboard`, `list-activity`, `panel-contest-banner`, `lbl-contest-name`, `lbl-contest-time`, `btn-open-contest`, `lbl-sync-status` |
| SCR-ISLAND | `root-scr-island`, `img-avatar`, `lbl-island-name`, `bar-island-level`, `lbl-island-level`, `btn-menu-build`, `btn-menu-missions`, `lbl-missions-badge`, `btn-menu-contest`, `panel-layout-mode`, `btn-save-layout`, `btn-cancel-layout`, `btn-store-item` |
| PNL-BUILD | `panel-build`, `list-catalog`, `lbl-preview-status`, `lbl-cost`, `lbl-balance-after`, `btn-rotate`, `btn-confirm-build`, `btn-cancel-build`, `btn-close` |
| PNL-UPGRADE | `panel-upgrade`, `img-building`, `lbl-building-name`, `lbl-level-current`, `lbl-level-next`, `lbl-effect`, `lbl-cost`, `lbl-balance-after`, `lbl-blocked-reason`, `btn-upgrade`, `btn-close` |
| SCR-MISSIONS | `root-scr-missions`, `tab-open`, `tab-done`, `list-missions`, `lbl-empty`, `btn-back` |
| SCR-MISSION-PREVIEW | `root-scr-mission-preview`, `lbl-mission-title`, `lbl-goal`, `lbl-waves`, `list-units`, `lbl-reward-learn`, `lbl-reward-combat`, `btn-start`, `btn-back` |
| SCR-PVE | `root-scr-pve`, `lbl-paused`, `panel-question`, `lbl-question-meta`, `lbl-requirement-progress`, `lbl-question-text`, `slot-code`, `btn-answer-a`, `btn-answer-b`, `btn-answer-c`, `btn-answer-d`, `txt-short-answer`, `btn-submit-answer`, `panel-feedback`, `img-feedback-icon`, `lbl-feedback-title`, `lbl-feedback-body`, `btn-continue`, `panel-deploy`, `list-unit-cards`, `lbl-deploy-hint`, `btn-start-wave`, `bar-base-hp`, `bar-wave-progress`, `lbl-wave-banner`, `slot-mission-hud` (chứa MissionHud). Mỗi `btn-answer-*` chứa con theo template `AnswerOption.uxml` |
| PNL-UNIT-UPGRADE | `panel-unit-upgrade`, `img-unit-portrait`, `lbl-unit-name`, `lbl-unit-level`, `lbl-unit-stats`, `lbl-upgrade-cost`, `lbl-temp-note`, `lbl-blocked-reason`, `btn-unit-upgrade`, `btn-close` |
| OVL-REWARD | `root-ovl-reward`, `img-reward-icon`, `lbl-reward-amount`, `lbl-reward-title`, `lbl-reward-detail`, `btn-reward-ok` |
| OVL-CREDITS | `root-ovl-credits`, `list-credits` (template `CreditRow.uxml`: `lbl-credit-title`, `lbl-credit-author`, `lbl-credit-url`, `lbl-credit-license`, `lbl-credit-modified`), `btn-close` |
| SCR-RESULT | `root-scr-result`, `panel-learning`, `lbl-learn-first`, `lbl-learn-fixed`, `lbl-learn-missed`, `lbl-learn-reward`, `panel-combat`, `lbl-combat-outcome`, `lbl-combat-base-hp`, `lbl-combat-reward`, `btn-review`, `btn-home` |
| SCR-CONTEST | `root-scr-contest`, `lbl-contest-name`, `lbl-contest-state`, `lbl-time-left`, `lbl-score-rule`, `list-contest-board`, `lbl-my-score`, `btn-start-attempt`, `btn-back` |
| SCR-VISIT | `root-scr-visit`, `lbl-visit-banner`, `lbl-owner-name`, `lbl-rank`, `list-badges`, `lbl-completed`, `btn-back` |
| OVL-SETTINGS | `root-ovl-settings`, `tgl-music`, `sld-music`, `tgl-sfx`, `sld-sfx`, `tgl-reduce-motion`, `dd-quality`, `dd-resolution`, `dd-window-mode`, `btn-replay-tutorial`, `btn-credits`, `lbl-account`, `btn-logout`, `btn-quit`, `btn-close` |
| OVL-RECONNECT | `root-ovl-reconnect`, `lbl-reconnect-title`, `lbl-reconnect-detail`, `btn-retry-now`, `btn-quit` |
| OVL-CONFIRM | `root-ovl-confirm`, `lbl-confirm-title`, `lbl-confirm-body`, `btn-confirm`, `btn-cancel` |
| OVL-TOAST | `root-ovl-toast`, `list-toasts` (template `Toast.uxml`: `img-icon`, `lbl-message`) |

OVL-CONFIRM cũng dùng cho "phiên đăng nhập ở máy khác" (ẩn `btn-cancel`) và "Thoát nhiệm vụ".

Template: `AnswerOption.uxml` (`lbl-letter`, `lbl-answer-text`, `img-answer-state`), `BuildingLabel.uxml` (`lbl-building-name`, `img-upgrade-arrow`), `UnitCard.uxml` (`img-portrait`, `lbl-unit-name`, `lbl-unit-cost`, `lbl-unit-state`), `MissionCard.uxml` (`lbl-title`, `lbl-threshold`, `lbl-deadline`, `lbl-reward-learn`, `lbl-reward-combat`, `lbl-state`, `btn-open`), `CatalogItem.uxml` (`img-thumb`, `lbl-name`, `lbl-cost`, `lbl-lock-reason`), `ActivityRow.uxml` (`img-icon`, `lbl-text`, `lbl-time`), `IslandTag.uxml` (`lbl-student`, `lbl-island`, `lbl-rank`, `img-online`).

## 8. Web giáo viên (Tailwind + shadcn/ui, theme sáng)

Từ concept 01: nền xám rất nhạt, sidebar trắng, thẻ trắng bo 12, nhấn tím–xanh, chip trạng thái pastel. Định nghĩa dạng biến CSS của shadcn (`globals.css`, HSL) + `tailwind.config` `extend.colors`.

| Token | Hex | Dùng cho |
| --- | --- | --- |
| `--background` | `#F6F7FB` | Nền trang |
| `--card` / `--popover` | `#FFFFFF` | Thẻ, panel cấu hình, sidebar |
| `--foreground` | `#1E2240` | Chữ chính, tiêu đề |
| `--muted-foreground` | `#6B7194` | Chữ phụ, mô tả |
| `--border` / `--input` | `#E5E7EF` | Viền thẻ, input |
| `--primary` | `#5B4BE8` | Nút chính ("Tạo mốc mới", "Giao nhiệm vụ"), tab active underline |
| `--primary-foreground` | `#FFFFFF` | |
| `--accent` | `#ECEBFF` | Nền mục sidebar active, chip môn |
| `--accent-foreground` | `#3F31C9` | Chữ mục active |
| `--ring` | `#7C6DF2` | Focus |
| `--success` / `--success-bg` | `#16A34A` / `#E7F7EE` | Đã duyệt, Đang mở, Đạt ngay |
| `--warning` / `--warning-bg` | `#D97706` / `#FEF3E2` | Chờ duyệt, Đạt sau sửa |
| `--destructive` / `--destructive-bg` | `#DC2626` / `#FDECEC` | Chưa đạt, xóa, đóng contest |
| `--info` / `--info-bg` | `#2563EB` / `#E8F0FE` | Theo lịch, thông tin |
| `--stat-1..4` | `#EEF0FF`, `#E8F2FF`, `#FFF6E0`, `#EAF0FF` | Nền 4 thẻ thống kê |

- Font: **Be Vietnam Pro** (400/500/600/700) toàn web; số liệu `tabular-nums`; code: JetBrains Mono.
- Cỡ: tiêu đề trang 28/700, tiêu đề thẻ 18/600, thân 14/400, nhãn 13/500, bảng 14.
- Bố cục: sidebar 240 px (thu gọn 72 px dưới 1280), nội dung max 1440, panel cấu hình phải 420 px (shadcn `Sheet` hoặc cột cố định ≥1440). Radius: thẻ 12, nút/input 8, chip pill. Bóng: `shadow-sm` thẻ, `shadow-lg` sheet.
- Thành phần shadcn: `Button`, `Card`, `Tabs`, `Table` (+ TanStack), `Badge` (trạng thái, luôn icon + chữ), `Dialog`/`AlertDialog` (Mở/Đóng contest, Giao), `Sheet`, `Form` + `Input`/`Select`/`Checkbox`/`DatePicker`, `Progress`, `Toast` (sonner), `Breadcrumb`. Icon: lucide-react.
- Timeline mốc: vòng số 32 px nền `--accent` chữ `--accent-foreground`, đường nối 2 px `--border`; mốc đang chọn viền `--primary` 1.5.
- Ô báo cáo học sinh × yêu cầu: ✓ xanh "Đạt", ↻ cam "Sau sửa", ✕ đỏ "Chưa", — xám "Chưa làm" (icon + chữ viết tắt + tooltip).
