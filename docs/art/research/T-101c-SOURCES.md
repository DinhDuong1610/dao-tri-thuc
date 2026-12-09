# T-101c — Nguồn miễn phí: Font tiếng Việt, Icon, Âm thanh

- **Ngày lập**: 2026-12-10
- **Người lập**: GM-1 (Art/UX) — tuân thủ D-23, D-24, D-26, P-09, P-14.
- **Nguyên tắc kiểm tra**:
  - **100% link đã mở trực tiếp (HTTP 200)** và ghi nguyên văn `<title>` trang thật; không tải file, không đăng nhập tài khoản PM.
  - **Pháp lý sạch (P-14)**: chỉ chọn SIL OFL 1.1, CC0 1.0, MIT, hoặc CC-BY 3.0 (có ghi chú yêu cầu credit); **loại bỏ hoàn toàn** NC, ND, SA, GPL, "personal use only" và link 404/mập mờ.
  - **Hợp phong cách B2**: tươi sáng, thân thiện học sinh THCS, icon nét dày bo tròn dễ đổi màu theo bảng màu navy–vàng–xanh của `UI_STYLE_GUIDE`.

---

## 1. Font tiếng Việt (Chính thức & Dự phòng)

### Cách kiểm tra dấu tiếng Việt
Truy vấn trực tiếp Google Fonts CSS2 API (`https://fonts.googleapis.com/css2?family=<Font>&display=swap`) cho cả 6 font bên dưới. **6/6 font đều trả về khối `/* vietnamese */`** với dải Unicode đầy đủ:
`U+0102-0103` (`Ăă`), `U+0110-0111` (`Đđ`), `U+0128-0129` (`Ĩĩ`), `U+0168-0169` (`Ũũ`), `U+01A0-01A1` (`Ơơ`), `U+01AF-01B0` (`Ưư`), dấu tổ hợp `U+0300-0301, U+0303-0304, U+0308-0309, U+0323, U+0329`, toàn bộ nguyên âm tiếng Việt ghép sẵn `U+1EA0-1EF9` (`Ạ–ỹ`), và ký hiệu `₫` (`U+20AB`).

| Mã | Tên | Link trang | Tiêu đề trang thật | Tác giả | License (+ link license) | Định dạng / số lượng | Hợp phong cách? | Ghi chú |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| **FNT-01** | **Baloo 2** *(Chính — Tiêu đề)* | https://fonts.google.com/specimen/Baloo+2 <br> https://github.com/EkType/Baloo2 | `Baloo 2 - Google Fonts` <br> `GitHub - EkType/Baloo2: The new Baloo now comes in 5 distinct weights ranging from the light footed Regular to the affable ExtraBold. · GitHub` | Ek Type | **SIL OFL 1.1** ([OFL.txt](https://github.com/EkType/Baloo2/blob/master/OFL.txt) · [SIL OFL](https://scripts.sil.org/OFL)) | TTF / OTF / Variable (5 weights: 400–800) | **Rất hợp (5/5)** | Đã dùng trong mockup; nét bo tròn, vui nhộn, nổi bật trên banner/nút tiêu đề; đủ dấu tiếng Việt (`/* vietnamese */`). |
| **FNT-02** | **Be Vietnam Pro** *(Chính — Thân UI)* | https://fonts.google.com/specimen/Be+Vietnam+Pro <br> https://github.com/bettergui/BeVietnamPro | `Be Vietnam Pro - Google Fonts` <br> `GitHub - bettergui/BeVietnamPro: open source Vietnamese font family for universal professional design · GitHub` | BetterGUI (Gabriel Lam, Tony Le, Vietanh Nguyen) | **SIL OFL 1.1** ([OFL.txt](https://github.com/bettergui/BeVietnamPro/blob/main/OFL.txt) · [SIL OFL](https://scripts.sil.org/OFL)) | TTF / OTF (9 weights: 100–900 + Italic) | **Rất hợp (5/5)** | Đã dùng trong mockup; thiết kế chuyên cho tiếng Việt, dấu thoáng dễ đọc trên nền navy ở 720p & 1080p. |
| **FNT-03** | **JetBrains Mono** *(Chính — Code Python)* | https://fonts.google.com/specimen/JetBrains+Mono <br> https://github.com/JetBrains/JetBrainsMono | `JetBrains Mono - Google Fonts` <br> `GitHub - JetBrains/JetBrainsMono: JetBrains Mono – the free and open-source typeface for developers · GitHub` | JetBrains | **SIL OFL 1.1** ([OFL.txt](https://github.com/JetBrains/JetBrainsMono/blob/master/OFL.txt) · [SIL OFL](https://scripts.sil.org/OFL)) | TTF / Variable (8 weights: 100–800 + Italic) | **Rất hợp (5/5)** | Đã dùng trong mockup; chiều cao x-height lớn, phân biệt rõ `0/O`, `1/l/I`, hỗ trợ comment tiếng Việt (`/* vietnamese */`). |
| **FNT-04** | **Nunito** *(Dự phòng — Tiêu đề)* | https://fonts.google.com/specimen/Nunito <br> https://github.com/googlefonts/nunito | `Nunito - Google Fonts` <br> `GitHub - googlefonts/nunito: repo for the Nunito Font family · GitHub` | Vernon Adams, Cyreal, Jacques Le Bailly | **SIL OFL 1.1** ([OFL.txt](https://github.com/googlefonts/nunito/blob/main/OFL.txt) · [SIL OFL](https://scripts.sil.org/OFL)) | TTF / Variable (weights 200–900 + Italic) | **Hợp (4.5/5)** | Dự phòng tiêu đề nếu Baloo 2 quá rộng ở tiêu đề dài; đầu nét bo tròn thân thiện, đủ dấu tiếng Việt. |
| **FNT-05** | **Lexend** *(Dự phòng — Thân UI)* | https://fonts.google.com/specimen/Lexend <br> https://github.com/googlefonts/lexend | `Lexend - Google Fonts` <br> `GitHub - googlefonts/lexend: A variable font family designed to aid in reading proficiency. · GitHub` | Bonnie Shaver-Troup, Thomas Jockin | **SIL OFL 1.1** ([OFL.txt](https://raw.githubusercontent.com/googlefonts/lexend/main/OFL.txt) · [SIL OFL](https://scripts.sil.org/OFL)) | TTF / Variable (weights 100–900) | **Hợp (4.5/5)** | Dự phòng thân UI; thiết kế tối ưu khả năng đọc cho học sinh, khoảng chữ thoáng, đủ dấu tiếng Việt. |
| **FNT-06** | **Roboto Mono** *(Dự phòng — Code Python)* | https://fonts.google.com/specimen/Roboto+Mono <br> https://github.com/googlefonts/RobotoMono | `Roboto Mono - Google Fonts` <br> `GitHub - googlefonts/RobotoMono · GitHub` | Christian Robertson | **SIL OFL 1.1** ([OFL.txt](https://github.com/googlefonts/RobotoMono/blob/main/OFL.txt) · [SIL OFL](https://scripts.sil.org/OFL)) | TTF / Variable (weights 100–700 + Italic) | **Hợp (4.5/5)** | Dự phòng code nếu cần bề ngang chữ hẹp hơn JetBrains Mono ở màn 1280×720; đủ dấu tiếng Việt. |

---

## 2. Bộ Icon miễn phí (≥ 3 bộ, hợp phong cách B2)

| Mã | Tên | Link trang | Tiêu đề trang thật | Tác giả | License (+ link license) | Định dạng / số lượng | Hợp phong cách? | Ghi chú |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| **ICO-01** | **Game Icons** | https://kenney.nl/assets/game-icons | `Game Icons · Kenney` | Kenney | **CC0 1.0 Universal** ([CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/)) | SVG + PNG trắng (105 assets; xuất từ SVG lên ≥ 128 px) | **Rất hợp (5/5)** | Nét dày, bo tròn, đồng bộ 100% với `UI Pack 2.0` (đã có ở BATCH-02). Có sẵn nút tạm dừng, âm thanh, cài đặt, thoát, sao, khóa, cúp, mũi tên. Đổi màu bằng tint hoặc chỉnh SVG. |
| **ICO-02** | **Game Icons (Expansion)** | https://kenney.nl/assets/game-icons-expansion | `Game Icons (Expansion) · Kenney` | Kenney | **CC0 1.0 Universal** ([CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/)) | SVG + PNG trắng (60 assets; xuất từ SVG lên ≥ 128 px) | **Rất hợp (5/5)** | Bổ sung trực tiếp cho ICO-01: thêm các biểu tượng hành động, nâng cấp, tải lại, đúng/sai, bảng điều khiển. |
| **ICO-03** | **Board Game Icons** | https://kenney.nl/assets/board-game-icons | `Board Game Icons · Kenney` | Kenney | **CC0 1.0 Universal** ([CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/)) | SVG + PNG (250 assets; xuất từ SVG lên ≥ 128 px) | **Rất hợp (4.5/5)** | Rất mạnh về biểu tượng chiến thuật & tài nguyên: khiên, tháp, kiếm, vương miện/cúp, đồng hồ cát/thời gian, tài nguyên xây đảo, nâng cấp. |
| **ICO-04** | **Game-icons.net** | https://game-icons.net/ | `4180 free SVG and PNG icons for your games or apps \| Game-icons.net` | Lorc, Delapouite & contributors | **CC-BY 3.0** ([About/License](https://game-icons.net/about.html#license) · [CC-BY 3.0](https://creativecommons.org/licenses/by/3.0/)) | SVG + PNG tùy chỉnh kích thước (128–512 px), 4.180 icons | **Hợp (4/5)** | Kho bổ sung cực lớn cho mọi biểu tượng đặc thù (tiếp viện, tháp tên/pháo/băng, vật liệu, cúp, khóa). Cần ghi credit tác giả trong màn Giới thiệu/Credits. |
| **ICO-05** | **Phosphor Icons** | https://phosphoricons.com/ <br> https://github.com/phosphor-icons/core | `Phosphor Icons` <br> `GitHub - phosphor-icons/core · GitHub` | Helena Zhang & Tobias Fried (Phosphor Icons) | **MIT License** ([LICENSE](https://raw.githubusercontent.com/phosphor-icons/core/main/LICENSE)) | SVG (1.500+ icons × 6 trọng lượng: Thin → Bold, Fill, Duotone) | **Hợp (4.5/5)** | Biến thể `Bold` và `Fill` nét dày, đầu bo tròn cực sạch cho nút UI (cài đặt, âm lượng, đúng/sai, khóa, đồng hồ, thoát) và dùng chung được cho cả web giáo viên. |

---

## 3. Âm thanh miễn phí (5 nhóm, ≥ 3 ứng viên / nhóm)

### 3a. Nhạc nền đảo / thư giãn (`BGM-01` – `BGM-04`)

| Mã | Tên | Link trang | Tiêu đề trang thật | Tác giả | License (+ link license) | Định dạng / số lượng | Hợp phong cách? | Ghi chú |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| **BGM-01** | **Town Theme RPG** | https://opengameart.org/content/town-theme-rpg | `Town Theme RPG \| OpenGameArt.org` | cynicmusic | **CC0 1.0** ([CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/)) | MP3 (`TownTheme.mp3`, 1 track loop) | **Rất hợp (5/5)** | Giai điệu tươi sáng, ấm áp, nhẹ nhàng — nghe lâu 20–30 phút không mệt khi học sinh xây đảo & làm câu hỏi. |
| **BGM-02** | **Happy Clappy Loop** | https://opengameart.org/content/happy-clappy-loop | `Happy Clappy Loop \| OpenGameArt.org` | OwlishMedia | **CC0 1.0** ([CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/)) | WAV (`HappyClappyLoop.wav`, 1 track loop) | **Hợp (4.5/5)** | Nhịp vui tươi, năng động kiểu đảo nhiệt đới/casual, hợp sảnh đảo và bản đồ khu vực lớp. |
| **BGM-03** | **Exploring Town** | https://opengameart.org/content/exploring-town | `Exploring Town \| OpenGameArt.org` | Spring Spring | **CC0 1.0** *(đa license có CC0)* ([CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/)) | OGG (`Exploring Town.ogg`, 1 track loop) | **Hợp (4.5/5)** | Nhẹ nhàng, cảm giác khám phá hòn đảo mới; định dạng OGG sẵn cho Unity. |
| **BGM-04** | **Pleasant Creek** | https://opengameart.org/content/pleasant-creek | `Pleasant Creek \| OpenGameArt.org` | Matthew Pablo | **CC-BY 3.0** ([CC-BY 3.0](https://creativecommons.org/licenses/by/3.0/)) | ZIP (`Pleasant Creek Pack.zip`, nhạc loop chất lượng cao) | **Hợp (4/5)** | Nhạc thư giãn hòa âm đẹp, dịu mắt/dịu tai cho màn đảo; cần ghi credit tác giả Matthew Pablo. |

### 3b. Nhạc trận phòng thủ (`BGM-05` – `BGM-08`)

| Mã | Tên | Link trang | Tiêu đề trang thật | Tác giả | License (+ link license) | Định dạng / số lượng | Hợp phong cách? | Ghi chú |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| **BGM-05** | **Battle Theme A** | https://opengameart.org/content/battle-theme-a | `Battle Theme A \| OpenGameArt.org` | cynicmusic | **CC0 1.0** ([CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/)) | MP3 (`battleThemeA.mp3`, 1 track loop) | **Rất hợp (5/5)** | Cùng tác giả với `BGM-01` nên chuyển cảnh từ Đảo sang Trận rất liền mạch; nhịp kịch tính vừa phải, không quá tối/nặng cho THCS. |
| **BGM-06** | **Fast fight / battle music** | https://opengameart.org/content/fast-fight-battle-music | `Fast fight / battle music \| OpenGameArt.org` | Ville Nousiainen / Xythe / mutkanto | **CC0 1.0** ([CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/)) | WAV + OGG (`fight.wav`, `fight.ogg`) | **Hợp (4.5/5)** | Tiết tấu nhanh, phấn khích cho các đợt quái mạnh hoặc vòng Contest. |
| **BGM-07** | **Battle Theme** | https://opengameart.org/content/battle-theme-0 | `Battle Theme \| OpenGameArt.org` | Wolfgang_ | **CC0 1.0** ([CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/)) | MP3 (`Battle.mp3`, 1 track) | **Hợp (4/5)** | Giai điệu chiến đấu cổ điển rõ nhịp, dễ cắt loop cho trận phòng thủ tháp. |
| **BGM-08** | **Rise of Spirit** | https://opengameart.org/content/rise-of-spirit | `Rise of Spirit \| OpenGameArt.org` | Alexandr Zhelanov | **CC-BY 3.0** ([CC-BY 3.0](https://creativecommons.org/licenses/by/3.0/)) | MP3 + OGG (`Rise of spirit.mp3`, `Rise of spirit.ogg`) | **Hợp (4/5)** | Hào hùng, tích cực, hợp trận bảo vệ pháo đài; cần ghi credit Alexandr Zhelanov. |

### 3c. SFX Giao diện UI — click, mở panel, lỗi, thưởng (`SFX-01` – `SFX-04`)

| Mã | Tên | Link trang | Tiêu đề trang thật | Tác giả | License (+ link license) | Định dạng / số lượng | Hợp phong cách? | Ghi chú |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| **SFX-01** | **Interface Sounds** | https://kenney.nl/assets/interface-sounds | `Interface Sounds · Kenney` | Kenney | **CC0 1.0 Universal** ([CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/)) | OGG / WAV (100 assets) | **Rất hợp (5/5)** | Bộ UI sạch, hiện đại, thân thiện: đủ click, hover, mở/đóng panel, xác nhận, báo lỗi nhẹ, thưởng. |
| **SFX-02** | **UI Audio** | https://kenney.nl/assets/ui-audio | `UI Audio · Kenney` | Kenney | **CC0 1.0 Universal** ([CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/)) | OGG / WAV (50 assets) | **Rất hợp (5/5)** | Nút bấm casual giòn tai, tiếng trượt/mở thẻ và nút gỗ/nhựa rất hợp phong cách B2. |
| **SFX-03** | **UI Sound Effects (Button Clicks, User Feedback, Notifications)** | https://opengameart.org/content/ui-sound-effects-button-clicks-user-feedback-notifications | `UI Sound Effects (Button Clicks, User Feedback, Notifications) \| OpenGameArt.org` | Robin Lamb | **CC0 1.0** ([CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/)) | ZIP OGG + WAV (`ui_ogg.zip`, `ui_wav.zip`) | **Hợp (4.5/5)** | Chuyên phản hồi người dùng: click, thông báo đúng/sai, pop-up phần thưởng. |
| **SFX-04** | **UI and Item sounds Sample 1** | https://opengameart.org/content/ui-and-item-sounds-sample-1 | `UI and Item sounds Sample 1 \| OpenGameArt.org` | ViRiX | **CC-BY 3.0** ([CC-BY 3.0](https://creativecommons.org/licenses/by/3.0/)) | ZIP (`Menu FX example.zip`) | **Hợp (4/5)** | Tiếng menu & nhận vật phẩm sắc nét; cần ghi credit ViRiX nếu chọn. |

### 3d. SFX Trận — bắn tên, pháo, băng, trúng, quái chết, cổng mở (`SFX-05` – `SFX-10`)

| Mã | Tên | Link trang | Tiêu đề trang thật | Tác giả | License (+ link license) | Định dạng / số lượng | Hợp phong cách? | Ghi chú |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| **SFX-05** | **Impact Sounds** | https://kenney.nl/assets/impact-sounds | `Impact Sounds · Kenney` | Kenney | **CC0 1.0 Universal** ([CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/)) | OGG / WAV (130 assets) | **Rất hợp (5/5)** | Phủ va chạm trúng đích, vỡ băng/kính (`glass`), đạn pháo đập mạnh, tiếng quái ngã — rất đồng nhất chất âm. |
| **SFX-06** | **RPG Audio** | https://kenney.nl/assets/rpg-audio | `RPG Audio · Kenney` | Kenney | **CC0 1.0 Universal** ([CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/)) | OGG / WAV (50 assets) | **Rất hợp (5/5)** | Có tiếng mở cửa/cổng, rút/bắn vũ khí, đặt công trình gỗ/đá, thưởng xu/vật liệu. |
| **SFX-07** | **Sci-fi Sounds** | https://kenney.nl/assets/sci-fi-sounds | `Sci-fi Sounds · Kenney` | Kenney | **CC0 1.0 Universal** ([CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/)) | OGG / WAV (70 assets) | **Hợp (4.5/5)** | Nguồn rất tốt cho tiếng tháp Băng đóng băng/làm chậm và tiếng mở Cổng quái (portal hum/whoosh). |
| **SFX-08** | **80 CC0 RPG SFX** | https://opengameart.org/content/80-cc0-rpg-sfx | `80 CC0 RPG SFX \| OpenGameArt.org` | rubberduck | **CC0 1.0** ([CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/)) | ZIP (`80-CC0-RPG-SFX.zip`, 80 files) | **Hợp (4.5/5)** | Gói tổng hợp 80 SFX fantasy: phép băng, trúng đòn, tiếng quái chết, mở cổng. |
| **SFX-09** | **Swishes Sound Pack** | https://opengameart.org/content/swishes-sound-pack | `Swishes Sound Pack \| OpenGameArt.org` | artisticdude | **CC0 1.0** ([CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/)) | ZIP (`swishes.zip`) | **Hợp (4.5/5)** | Chuyên tiếng vút gió — rất hợp âm thanh tháp Cung bắn tên liên tục mà không chói tai. |
| **SFX-10** | **25 CC0 bang / firework SFX** | https://opengameart.org/content/25-cc0-bang-firework-sfx | `25 CC0 bang / firework SFX \| OpenGameArt.org` | rubberduck | **CC0 1.0** ([CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/)) | ZIP (`25-CC0-bang-sfx.zip`, 25 files) | **Hợp (4.5/5)** | Tiếng nổ pháo tròn, gọn, vui tai — hợp tháp Pháo trong game học sinh (không ghê rợn). |

### 3e. Thắng / thua / jingle (`SFX-11` – `SFX-15`)

| Mã | Tên | Link trang | Tiêu đề trang thật | Tác giả | License (+ link license) | Định dạng / số lượng | Hợp phong cách? | Ghi chú |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| **SFX-11** | **Music Jingles** | https://kenney.nl/assets/music-jingles | `Music Jingles · Kenney` | Kenney | **CC0 1.0 Universal** ([CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/)) | OGG / WAV (85 assets) | **Rất hợp (5/5)** | Đủ trọn bộ jingle chiến thắng, thất bại, lên sao, hoàn thành đợt, mở khóa — phong cách tươi sáng chuẩn B2. |
| **SFX-12** | **Digital Audio** | https://kenney.nl/assets/digital-audio | `Digital Audio · Kenney` | Kenney | **CC0 1.0 Universal** ([CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/)) | OGG / WAV (60 assets) | **Hợp (4.5/5)** | Bổ sung hiệu ứng trả lời đúng/sai, cộng điểm tiếp viện, power-up ngắn gọn. |
| **SFX-13** | **Cozy Puzzle Jingle & Result** | https://opengameart.org/content/cozy-puzzle-jingle-result | `Cozy Puzzle Jingle & Result \| OpenGameArt.org` | MintoDog | **CC0 1.0** ([CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/)) | ZIP MP3 + OGG (2 gói) | **Rất hợp (4.5/5)** | Jingle kèn/chuông ấm áp kiểu casual giải đố, rất hợp màn kết quả trận & bài ôn tập. |
| **SFX-14** | **Victory** | https://opengameart.org/content/victory | `Victory \| OpenGameArt.org` | celestialghost8 | **CC0 1.0** ([CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/)) | MP3 + WAV (`Victory.mp3`, `Victory.wav`) | **Hợp (4/5)** | Fanfare chiến thắng ngắn, hào hứng cho màn thắng trận / nhất Contest. |
| **SFX-15** | **Game over short jingle** | https://opengameart.org/content/game-over-short-jingle | `Game over short jingle \| OpenGameArt.org` | Kosmo The Cat | **CC0 1.0** ([CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/)) | OGG + MP3 + 7z | **Hợp (4/5)** | Jingle thua ngắn, nhẹ nhàng (không gây nản cho học sinh THCS). |

---

## 4. Nguồn đã quét nhưng loại (theo quy tắc P-14 & kiểm tra link thật)

- **OpenGameArt — `Cheerful 1 - Choro Bavario (happy loop)`** (`https://opengameart.org/content/cheerful-1-choro-bavario-happy-loop`): mở trang thật thấy license là **CC-BY-SA 3.0** → **Loại** theo P-14 (không dùng ShareAlike).
- **Unity Asset Store (4 link icon trả về từ công cụ tìm kiếm)**:
  - `60-free-game-ui-icons-svg-png-tintable-sprites-255018`, `ux-flat-icons-free-110023`, `2d-casual-ui-hd-80893` → **HTTP 404** (link chết).
  - `skymon-icon-pack-free-160100` → chuyển hướng sang `BarrelGas | 3D Props` giá **$4.99** → **Loại**.

---

## 5. Đề xuất đợt BATCH-03 (danh sách ngắn để PM duyệt một lần)

Toàn bộ danh sách dưới đây **100% miễn phí ($0), không cần đăng nhập tài khoản Unity Asset Store của PM, pháp lý sạch tuyệt đối (SIL OFL 1.1 & CC0 1.0 — không bắt buộc ghi công, dùng thương mại tự do)** và phủ trọn nhu cầu M1–M4:

| STT | Mã | Tên gói | Nguồn & URL chính chủ | License | Vai trò trong dự án |
| --- | --- | --- | --- | --- | --- |
| 1 | `FNT-01` | **Baloo 2** | https://github.com/EkType/Baloo2 | SIL OFL 1.1 | Font chính — Tiêu đề, banner, nút lớn |
| 2 | `FNT-02` | **Be Vietnam Pro** | https://github.com/bettergui/BeVietnamPro | SIL OFL 1.1 | Font chính — Thân UI, câu hỏi, bảng điểm |
| 3 | `FNT-03` | **JetBrains Mono** | https://github.com/JetBrains/JetBrainsMono | SIL OFL 1.1 | Font chính — Khối code Python |
| 4 | `ICO-01` | **Game Icons** (105 SVG/PNG) | https://kenney.nl/assets/game-icons | CC0 1.0 | Icon hành động UI chính (tạm dừng, âm thanh, cài đặt, thoát, sao, khóa) |
| 5 | `ICO-02` | **Game Icons (Expansion)** (60 SVG/PNG) | https://kenney.nl/assets/game-icons-expansion | CC0 1.0 | Icon bổ sung hành động & trạng thái đúng/sai |
| 6 | `ICO-03` | **Board Game Icons** (250 SVG/PNG) | https://kenney.nl/assets/board-game-icons | CC0 1.0 | Icon tài nguyên, tháp, khiên, cúp, thời gian |
| 7 | `BGM-01` | **Town Theme RPG** | https://opengameart.org/content/town-theme-rpg | CC0 1.0 | Nhạc nền Đảo / Sảnh thư giãn |
| 8 | `BGM-05` | **Battle Theme A** | https://opengameart.org/content/battle-theme-a | CC0 1.0 | Nhạc nền Trận phòng thủ (đồng tác giả với `BGM-01`) |
| 9 | `SFX-01` | **Interface Sounds** (100 files) | https://kenney.nl/assets/interface-sounds | CC0 1.0 | SFX UI chính (click, mở panel, lỗi, thưởng) |
| 10 | `SFX-05` | **Impact Sounds** (130 files) | https://kenney.nl/assets/impact-sounds | CC0 1.0 | SFX trúng đòn, băng vỡ, va chạm pháo |
| 11 | `SFX-06` | **RPG Audio** (50 files) | https://kenney.nl/assets/rpg-audio | CC0 1.0 | SFX mở cổng, đặt công trình, hành động fantasy |
| 12 | `SFX-09` | **Swishes Sound Pack** | https://opengameart.org/content/swishes-sound-pack | CC0 1.0 | SFX tháp Cung bắn tên |
| 13 | `SFX-10` | **25 CC0 bang / firework SFX** | https://opengameart.org/content/25-cc0-bang-firework-sfx | CC0 1.0 | SFX tháp Pháo bắn & nổ |
| 14 | `SFX-11` | **Music Jingles** (85 files) | https://kenney.nl/assets/music-jingles | CC0 1.0 | Jingle thắng, thua, lên sao, kết quả |

> **Ghi chú tùy chọn cho PM**: Nếu sau M2 cần thêm biểu tượng đặc thù (tháp băng, loại quái cụ thể) hoặc nhạc đa dạng cho nhiều đảo/contest, có thể mở đợt bổ sung nhỏ từ `ICO-04` (Game-icons.net, CC-BY 3.0), `ICO-05` (Phosphor Icons, MIT), `BGM-02/03/06`, `SFX-07` (Kenney Sci-fi Sounds, CC0) và `SFX-13` (Cozy Puzzle Jingle, CC0).
