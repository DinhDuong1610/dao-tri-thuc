# Quy trình tìm và lấy asset

Chủ sở hữu: GM-1 (tìm, chấm điểm, xử lý). CL-1 (review, mọi thao tác trên tài khoản PM). PM (duyệt theo lô).
Áp dụng D-02, D-18, P-14 (license), P-15 (tính năng hoãn). Chuẩn phong cách: [ART_BIBLE.md](ART_BIBLE.md). Sổ: [ASSET_REGISTER.csv](ASSET_REGISTER.csv).

## 1. Nguyên tắc

1. **Tìm rộng, chọn hẹp**: mỗi nhu cầu quét **đủ mọi nguồn ở §3 × từ khóa ở §4** (tối đa 5 truy vấn/nhu cầu/nguồn), ghi từng lượt vào search log (§6); ≥3 ứng viên/nhu cầu nếu có.
2. **Ít gói, cùng phong cách** (stylized hand-painted mềm, ART_BIBLE §1). Kenney/Quaternius/KayKit/Synty là low-poly phẳng → **chỉ dùng cho đạo cụ phụ** nếu qua ArtCheck (bản cũ thất bại vì chúng).
3. **Không mua**. itch.io "name your price" chỉ tải ở **$0** và khi license cho phép dùng thương mại.
4. **Chỉ CL-1** thao tác trên tài khoản PM (Asset Store, itch.io, Adobe/Mixamo), và chỉ sau khi PM duyệt lô.
5. **Đĩa chật** (D: ~16 GB, C: ~7.5 GB), **LFS free 1 GB lưu trữ / 1 GB băng thông/tháng**: gói gốc ngoài repo; chỉ commit phần đã dùng, đã cắt.
6. Tự dựng model trong Blender là **phương án cuối**, qua thủ tục GAP (§6), CL-1 quyết.
7. Tính năng hoãn (boss, PvP — P-15): asset của chúng **tùy chọn**, không tốn lô duyệt riêng.

## 2. Danh sách nhu cầu

| Mã | Nhu cầu | Tối thiểu 0.1 |
| --- | --- | --- |
| N-ENV | Đảo nhiệt đới: địa hình tầng, vách đá, cát, thác, đường đá, cọ/cây tán tròn, hoa, hàng rào, đèn, bến, thuyền | 1 bộ chính, ưu tiên modular theo lưới 2 m |
| N-BLDG | Nhà fantasy mái cam/xanh: **Nhà chính, Doanh trại, Kho** (bắt buộc) + xưởng, trường, cổng quái | ≥2 mức nhìn mỗi công trình |
| N-ROBOT | Robot chibi thân trắng, **Xạ thủ bắt buộc**, tổng 3–5 vai trò | Clip theo ART_BIBLE §4; đổi màu nhấn được; 3 mức nâng cấp bằng variant |
| N-MON | Quái tròn tím ≥3 biến thể; boss golem đá (**tùy chọn/hoãn**) | Walk loop, Hit, Die |
| N-ANIM | Clip bổ sung (Mixamo, gói animation) khi bộ nhân vật thiếu | Chỉ khi rig tương thích |
| N-SHADER | Stylized lit mềm (half-lambert/wrap + rim), nước stylized, viền chọn/glow (03) | URP |
| N-VFX | Đạn tên, đạn pháo, băng, nổ, trúng, hồi máu, lên cấp, xây | URP particle |
| N-UI | UI kit casual: panel viền đôi, nút nổi khối, thẻ quân, chip, ô đáp án | Xem §9 — nhiều khả năng tự làm |
| N-ICON | Tài nguyên (vật liệu = **viên gạch/tấm ván cam** như 03, tiếp viện = tia sét, căn cứ = khiên, đợt = kiếm), menu, cài đặt/âm thanh | ≥24, cùng một bộ |
| N-FONT | Tiêu đề đậm tròn + thân + mono | Đủ dấu tiếng Việt |
| N-SFX | Click, đúng/sai, bắn, trúng, chết, xây, lên cấp, thắng/thua | ≥20 |
| N-MUSIC | Nhạc làng (nhẹ), nhạc trận (nhanh) | 2–3 bài loop |

## 3. Nguồn bắt buộc (quét **mỗi lần**)

GM-1 headless (Gemini) chỉ có `google_web_search` + `web_fetch`: không trình duyệt, không chạy shell, không tải/ghép ảnh. Cột cuối nói cách quét trong điều kiện đó.

| Nguồn | Cách lọc | License thường gặp | Cách truy cập headless |
| --- | --- | --- | --- |
| Unity Asset Store | Price: Free; Category 3D/Environments, 3D/Characters, 3D/Props, 3D/Animations, 2D/GUI, 2D/Icons, VFX, Shaders, Audio; sort Popularity + Rating. **Không lọc theo render pipeline** (dự án thay material) | Standard EULA | SPA, fetch gần như rỗng → dùng snippet của web search (`site:assetstore.unity.com <kw> free`); đánh dấu cần lượt tương tác |
| itch.io | `itch.io/game-assets/free` + tag `3d`, `stylized`, `hand-painted`, `cartoon`, `gui`, `icons`, `fonts`, `sound-effects`, `music` | Theo tác giả | Fetch HTML được (`https://itch.io/game-assets/free/tag-<tag>?q=<kw>`) |
| Fab.com | Free, format Unity/FBX; loại gói "UE-Only" | Fab Standard | SPA → như Asset Store (`site:fab.com <kw> free`) |
| CGTrader | Free, Royalty Free (loại "Editorial") | Royalty Free | Thử fetch; không đọc được → web search |
| Sketchfab | Downloadable + CC0/CC-BY | CC | API: `https://api.sketchfab.com/v3/search?type=models&downloadable=true&q=<kw>` (JSON có license, thumbnail) |
| Poly Pizza | Lọc CC0/CC-BY | CC0/CC-BY | Fetch HTML được |
| OpenGameArt | Lọc CC0/CC-BY/OGA-BY; xem cả **Collections** | Nhiều loại | Fetch HTML được |
| Craftpix freebies, GameDev Market free | Mục Free | License riêng — đọc | Thử fetch; không được → web search |
| GitHub | `topic:game-assets`, `"CC0" stylized`, shader URP (toon, water, outline) | CC0/MIT | Fetch trang search/README được |
| Mixamo | Animation cho rig humanoid; **cần tài khoản Adobe → chỉ CL-1** | Dùng trong game được; không phân phối file thô | Không quét headless; ghi `js-only` |
| Kenney, Quaternius, KayKit, Synty free | Chỉ đạo cụ phụ (§1.2) | CC0 / EULA Synty | Kenney fetch HTML được; còn lại thử fetch, không được → web search |
| game-icons.net | Icon trắng-đen, tô màu lại | CC-BY 3.0 | Fetch HTML được |
| ambientCG, Poly Haven | Texture/HDRI (ít dùng) | CC0 | Fetch/API được |
| Google Fonts | Language: Vietnamese | OFL | Web search + fetch trang font |
| Âm thanh: Kenney Audio, freesound (CC0), Pixabay Audio, Sonniss GDC | | CC0 / Pixabay / Sonniss | Thử fetch; không được → web search |

**Quy tắc**: trang không đọc được khi headless → vẫn ghi dòng search log với `results_count=-1`, `rejection_reason=js-only`; dòng đó được bổ sung trong một phiên tương tác (Antigravity browser **không** đăng nhập tài khoản PM, hoặc CL-1). Nguồn lỗi khác (chặn, cần đăng nhập): `results_count=-1` + lý do. Không bỏ qua im lặng.

**Giới hạn khối lượng**: tối đa **5 từ khóa / nhu cầu / nguồn** (ghép từ khóa chung của §4 vào câu truy vấn, ví dụ `hand painted stylized island`), để một task research gói trong ~1 giờ.

## 4. Từ khóa (tiếng Anh)

Từ khóa chung, ghép với từng nhu cầu: `hand painted`, `stylized fantasy`, `mobile strategy`, `casual RTS`, `clash style`, `toon shaded`, `cute 3D`, `chibi`, `low poly stylized`.

| Nhu cầu | Từ khóa |
| --- | --- |
| N-ENV | stylized island, tropical island kit, hand painted nature, stylized cliff rocks, stylized waterfall, palm tree stylized, fantasy island, modular stylized terrain, cartoon beach |
| N-BLDG | fantasy village, hand painted house, stylized medieval village, cartoon houses, toon town, village builder kit, mobile strategy buildings, clash style base, barracks stylized, warehouse cartoon |
| N-ROBOT | cute robot, chibi robot, toon robot animated, cartoon robot character, stylized robot rigged, robot tower defense, mini robot pack |
| N-MON | cute monster, cartoon slime, blob monster animated, toon creatures, stylized monsters, rock golem stylized, tower defense enemies |
| N-ANIM | bow shoot animation, cannon fire animation, cartoon idle, hit reaction, death animation, mixamo archer |
| N-SHADER | toon shader URP, stylized lit URP, wrap lighting shader, stylized water URP, outline shader URP, selection glow, rim light shader |
| N-VFX | toon VFX URP, cartoon hit effect, stylized projectiles, ice magic effect, cartoon explosion, level up effect, tower defense kit VFX |
| N-UI | casual game UI kit, mobile game GUI, fantasy UI kit, clash style UI, cartoon button, gold frame UI, blue game UI, 9-slice panel |
| N-ICON | game resource icons, casual icons, cartoon brick icon, wood plank icon, lightning icon, shield sword icons |
| N-FONT | Be Vietnam Pro, Baloo 2, Nunito, Quicksand, Lexend, Montserrat, Fredoka (kiểm subset Việt), JetBrains Mono, Fira Code |
| N-SFX | UI click, casual game sfx, correct answer, error buzz, arrow shot, cannon fire, ice spell, coin pickup, level up jingle |
| N-MUSIC | casual village music loop, tropical adventure music, upbeat battle loop, cheerful game music CC0 |

Font: chỉ nhận nếu hiển thị đủ `ĐẢO TRI THỨC — Đội quân của em: Pháo thủ, Pháp sư băng, Nâng cấp, Ữ Ỹ Ặ Ệ Ợ`.

## 5. Chấm điểm

Thang 0–5 mỗi tiêu chí; điểm = Σ(điểm × trọng số) / 5 → thang 100.

| Tiêu chí | Nhân vật | Khác | 5 điểm nghĩa là |
| --- | --- | --- | --- |
| Khớp phong cách concept | 30 | 30 | Đặt cạnh concept không thấy lệch |
| Nhất quán với bộ/tác giả đã chọn | 15 | 15 | Cùng tác giả hoặc không phân biệt được |
| Đầy đủ (model, biến thể) | 10 | 25 | Phủ trọn nhu cầu |
| Đầy đủ animation (ART_BIBLE §4) | 15 | — | Có mọi clip bắt buộc + event dễ gắn |
| Poly/texture so với ngân sách | 10 | 10 | Không cần cắt |
| Dung lượng tải/nhập | 10 | 10 | < 100 MB |
| Tương thích URP | 5 | 5 | Material URP sẵn |
| Gánh nặng ghi công | 5 | 5 | CC0/EULA, không cần Credits |
| **Tổng** | **100** | **100** | |

- **Loại ngay**: license bị loại (§7); trả phí; realistic; thiếu mục ★ ArtCheck không sửa được.
- Ngưỡng vào lô: ≥ 70 và Khớp phong cách ≥ 4.
- T-101 (research, headless): bảng ứng viên dùng **URL ảnh thumbnail preview** của trang nguồn, không tải ảnh.
- T-102: ứng viên có Khớp phong cách ≥ 4 **bắt buộc** có ảnh ghép cạnh concept (`docs/art/shortlists/img/<C-id>-vs-concept.png`), làm trong **phiên tương tác** (Antigravity browser profile không đăng nhập tài khoản PM) hoặc do CL-1 làm.

**Chấm cấp bộ (phương án T-102)**: GM-1 đề xuất 2–3 phương án, mỗi phương án = tổ hợp gói phủ mọi nhu cầu bắt buộc. Điểm bộ = 40% độ phủ nhu cầu bắt buộc (có trọng số: N-ENV, N-BLDG, N-ROBOT, N-MON cao nhất) + 30% điểm phong cách **thấp nhất** trong bộ + 15% số tác giả (1 = 5 điểm, ≥4 = 1 điểm) + 15% tổng dung lượng commit dự kiến. Kèm một ảnh ghép các gói cạnh nhau.

## 6. Bằng chứng quét đủ và thủ tục GAP

**Search log**: `docs/art/research/search-log.csv`, mỗi dòng = một nguồn × một từ khóa (truy vấn):

```text
date,source,keyword,query_url,results_count,viewed_count,candidates,rejection_reason,zero_suitable
```

| Cột | Định dạng |
| --- | --- |
| `date` | ISO `YYYY-MM-DD` |
| `query_url` | URL tìm kiếm đầy đủ, hoặc `-` (khi dùng web search không có URL) |
| `results_count` | Số nguyên; `-1` = không đọc được |
| `candidates` | Id tạm cách nhau `;`: `C-ENV-01`, `C-BLDG-01`, `C-CHR-01`, `C-ANIM-01`, `C-UI-01`, `C-ICON-01`, `C-FONT-01`, `C-SHD-01`, `C-VFX-01`, `C-SFX-01`, `C-MUS-01` |
| `rejection_reason` | Ngắn; `js-only` cho trang SPA |
| `zero_suitable` | `yes` khi không có ứng viên đạt, ngược lại `no` |

Id `C-*` giữ nguyên tới T-102; id chính thức `A-xxx` chỉ cấp khi dòng vào ASSET_REGISTER ở T-103. Bảng ứng viên: `docs/art/research/candidates-<nhóm>.md` (cột như mẫu BATCH ở §12, thêm URL thumbnail). CL-1 từ chối research thiếu dòng cho nguồn bắt buộc.

**Snapshot license giai đoạn research**: chỉ `.md` — chép nguyên văn điều khoản + URL + ngày truy cập, lưu `docs/art/research/licenses/<C-id>.md`. Ảnh chụp PNG do CL-1 chụp lúc lấy asset (§8).

**Chia task và quyền ghi**

| Task | Phạm vi | Được ghi |
| --- | --- | --- |
| T-101a | N-ENV, N-BLDG | `docs/art/research/**` |
| T-101b | N-ROBOT, N-MON, N-ANIM | `docs/art/research/**` |
| T-101c | N-UI, N-ICON, N-FONT, N-SHADER, N-VFX, N-SFX, N-MUSIC | `docs/art/research/**` |
| T-102 | Chấm cấp bộ, ảnh ghép, lô duyệt | `docs/art/shortlists/BATCH-xx.md`, `docs/art/shortlists/img/**`, thêm dòng `researched` vào `ASSET_REGISTER.csv` |
| T-103 (CL-1) | Lấy + nhập asset | `docs/art/licenses/**` (PNG + `.md`), cập nhật register |

**GAP-xx** (khi một nhu cầu không có ứng viên đạt ngưỡng): GM-1 viết `docs/art/research/GAP-xx.md` gồm: 3 ứng viên gần nhất (ảnh, điểm, lý do trượt); phương án đổi màu/ghép (kitbash) từ gói đã duyệt; ước lượng token/thời gian nếu làm trong Blender; đề xuất. **CL-1 quyết**.

## 7. Quy tắc license (P-14)

| Chấp nhận | Việc phải làm |
| --- | --- |
| CC0 | Ghi nguồn trong register |
| CC-BY (3.0/4.0, kể cả game-icons.net) | Ghi tên tác phẩm, tác giả, link nguồn, link license, cờ "đã chỉnh sửa"; hiện trong màn **OVL-CREDITS** |
| Unity Asset Store Standard EULA | License gắn với **tài khoản PM**; repo phải riêng tư/chỉ trong nhóm; không phân phối file gốc |
| Fab Standard License | Chụp điều khoản; không lấy gói "UE-Only" |
| itch.io license cho phép dùng thương mại | Chụp trang/file license |
| OFL (font) | Giữ file OFL cạnh font |
| Mixamo | Dùng trong game; không phân phối animation thô |

**Loại**: chỉ phi thương mại/cá nhân/giáo dục, CC-BY-NC, CC-BY-SA, CC-ND, GPL, Fab "UE-Only", CGTrader "Editorial", không ghi license hoặc mơ hồ.

Snapshot license: giai đoạn research chỉ `.md` (§6); lúc lấy asset CL-1 chép `.md` sang `docs/art/licenses/<asset-id>.md` và chụp `docs/art/licenses/<asset-id>.png`; điền `license_snapshot_path`.

## 8. Luồng duyệt và lấy asset

```text
T-101a–c research (search log + bảng ứng viên) → T-102 BATCH-xx (researched) → CL-1 review → PM duyệt lô (approved)
→ CL-1 lấy bằng tài khoản PM (acquired) → CL-1 nhập Unity (imported)
→ GM-1 cắt gọn/xử lý + ArtCheck pass (verified)
```

1. **GM-1** (T-101a–c) nộp search log + bảng ứng viên trong `docs/art/research/`. **GM-1** (T-102) chấm cấp bộ, làm ảnh ghép, viết lô `docs/art/shortlists/BATCH-xx.md` (mẫu ở cuối, ≤10 gói: tên, URL, license, dung lượng, mục đích) và thêm dòng `status=researched` vào register (cột `id` tạm để `C-*`).
2. **CL-1** review lô. Tin nhắn trình PM liệt kê **tên gói, dung lượng** và câu **"đồng ý chấp nhận EULA và tải về"** để PM trả lời. PM có thể gạch từng dòng. Ghi ngày duyệt; `status=approved`.
3. **CL-1** bằng trình duyệt đã đăng nhập: Asset Store "Add to My Assets"; itch.io tải ở $0; nguồn khác tải trực tiếp. Gói gốc lưu `D:/IT/TRAINING/UNITY/dtt-asset-sources/<asset-id>/`. Cấp id `A-xxx` (thay `C-*` trong register), chụp snapshot license PNG vào `docs/art/licenses/`. `status=acquired`.
4. **CL-1** nhập Unity (Package Manager → My Assets cần Editor đăng nhập tài khoản PM), an toàn theo §10. `status=imported`.
5. **GM-1** (sau khi gói đã vào repo/worktree): xóa file không dùng, tạo variant/material trong `Assets/_Project/Art/`, chuẩn hóa, ArtCheck. Điền `size_mb` sau cắt. `status=verified` hoặc `rejected`.

Gói bị loại sau khi nhập: xóa khỏi `Assets/` trong cùng PR; giữ dòng register `rejected`.

## 9. Kế hoạch UI sprite (N-UI)

Kit miễn phí hiếm khi khớp concept (panel navy viền vàng đôi, nút vàng nổi khối) → **dự kiến tự làm**, kit tìm được chỉ để tham khảo/lấy chi tiết:
- Nguồn SVG: `unity/Assets/_Project/UI/Sprites/src/*.svg` — panel viền đôi, nút chính/phụ nổi khối, thẻ quân, chip tài nguyên, ô đáp án A–D, thanh tiến độ. Script xuất PNG **@2x** (9-slice) vào `unity/Assets/_Project/UI/Sprites/`.
- Chân dung quân, avatar, nút menu khối đá (03): render từ asset 3D đã duyệt thành sprite **256²** bằng công cụ Editor chụp chân dung (portrait capture).
- Logo "ĐẢO TRI THỨC": dựng lại SVG (hoặc PM cung cấp file gốc). Chữ tiêu đề có gradient/viền → làm sprite, không dựng bằng style chữ runtime.

## 10. An toàn khi nhập và quy tắc ThirdParty

- Trong hộp Import: **bỏ tích** `ProjectSettings/`, mọi `*.dll`, script `Editor/`, demo/sample không cần.
- Gói itch.io/nguồn lạ: nhập trước vào **project nháp** (ngoài repo), kiểm rồi mới đưa vào dự án.
- Báo cáo lô liệt kê mọi `.cs`/`.dll` tìm thấy và quyết định giữ/bỏ.
- `Assets/ThirdParty/<Vendor>/<Pack>/`: **được xóa** file không dùng, **không sửa** nội dung file giữ lại.

## 11. Cache Asset Store và dung lượng

- Mặc định Unity tải gói Asset Store vào `%APPDATA%\Unity\Asset Store-5.x` (ổ C:). Chuyển sang `D:/IT/TRAINING/UNITY/dtt-cache/asset-store` bằng biến môi trường **`ASSETSTORE_CACHE_PATH`** hoặc mục cache trong *Preferences → Package Manager* — **cần xác minh** trên 6000.0.85f1; CL-1 kiểm trước lô đầu. `UPM_CACHE_ROOT` (cache UPM) — **cần xác minh**.
- Sau khi commit phần đã dùng: có thể xóa cache gói Asset Store (tải lại được); giữ zip nguồn ngoài trong `dtt-asset-sources/`.
- Mỗi lô báo dung lượng tải + commit dự kiến; CL-1 dừng nếu tổng LFS dự kiến > 700 MB (chờ PM xác nhận ngưỡng).

## 12. Trạng thái và ghi sổ

`status`: `researched` → `approved` → `acquired` → `imported` → `verified`; nhánh phụ `rejected`.

| Cột | Cách điền |
| --- | --- |
| `id` | `C-*` tạm ở trạng thái `researched`/`approved`; CL-1 cấp `A-001`… khi lấy asset (T-103), tăng dần, không tái sử dụng; dùng làm `<asset-id>` ở mọi đường dẫn sau đó |
| `name`, `vendor`, `source_url` | Như trang gốc |
| `license` | `UAS-EULA`, `CC0`, `CC-BY-4.0`, `CC-BY-3.0`, `OFL-1.1`, `Fab-Std`, `Pixabay`, `Mixamo`, `itch-<loại>` |
| `license_snapshot_path` | Trước T-103: `docs/art/research/licenses/<C-id>.md`; sau: `docs/art/licenses/<asset-id>.md` (+ `.png`) |
| `version` | Phiên bản gói/ngày tải |
| `size_mb` | Dung lượng **đã commit** (sau cắt) |
| `used_for` | Mã nhu cầu + prefab/scene chính |
| `modified_by_project` | `no` / `variant` / `blender` (chi tiết ở notes) — dùng cho cờ "modified" trong Credits |
| `attribution_required` | `yes` → phải có trong OVL-CREDITS |
| `notes` | Lô + ngày PM duyệt, kết quả ArtCheck, lý do loại |

Mọi thư mục trong `Assets/ThirdParty/` phải có dòng register; CL-2 kiểm khi review.

### Mẫu lô `BATCH-xx.md`

```markdown
## BATCH-01 — <nhóm nhu cầu> — <YYYY-MM-DD>
Nguồn: docs/art/research/search-log.csv, candidates-<nhóm>.md

| C-id | Tên | Tác giả | URL | License | Dung lượng | Anim | Điểm | Thumbnail URL | Ảnh vs concept | Ghi chú |
|------|-----|---------|-----|---------|-----------|------|------|---------------|----------------|---------|

Đề xuất: chọn #… vì …; nhất quán với bộ …; rủi ro …
```
