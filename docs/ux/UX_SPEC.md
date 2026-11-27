# UX Spec — Đảo Tri Thức

Trạng thái: **bản nháp v0.1** (28/11/2026), chủ sở hữu GM-1, CL-1 duyệt. Nguồn: [PROJECT_BRIEF](../context/PROJECT_BRIEF.md), [DECISIONS](../ai/DECISIONS.md), [legacy content-ux](../sources/legacy-v1/content-ux.md), [legacy game-rules](../sources/legacy-v1/game-rules.md), [art-ui-direction](../sources/legacy-v1/art-ui-direction.md), ảnh [concept-art](../sources/concept-art/). Phong cách, token và **Hợp đồng UI** (tên phần tử UXML): [UI_STYLE_GUIDE.md](UI_STYLE_GUIDE.md).

Nền kỹ thuật: Unity 6000.0.85f1 LTS, URP, UI Toolkit runtime. GM-1 viết UXML/USS, CX-3 viết controller (`unity/Assets/_Project/Scripts/Presentation/UI/`) bind theo `name`. Web giáo viên: React + Vite + TS + Tailwind + shadcn/ui, Supabase (chờ PM xác nhận). Màn hình mục tiêu: PC phòng máy Windows, 1280×720 và 1920×1080 (kiểm thêm 1366×768, 1440×900, 1280×1024), chuột. Chuỗi UI chỉ nằm trong `unity/Assets/_Project/Data/Localization/vi.json` (P-12). Unity 6.0 **không có** UI Toolkit world-space: name tag, nhãn công trình, mũi tên nâng là phần tử screen-space đặt lại mỗi `LateUpdate` bằng `RuntimePanelUtils.CameraTransformWorldToPanel`, ẩn khi ra ngoài màn hoặc sau camera.

**Phạm vi 0.1:** PvP ("Thách đấu"), boss ("Đánh boss"), mở khóa bản thiết kế theo mốc **ẩn hoàn toàn** (P-15), không hiện "Sắp có".

## 0. Ảnh concept — mô tả để đối chiếu

| Ảnh | Nội dung quan sát được |
| --- | --- |
| 01 Web GV | Sidebar trắng trái (logo cọ + "Đảo Tri Thức", nhóm "KHÔNG GIAN GIÁO VIÊN": Tổng quan, Lớp học [active, nền tím nhạt], Ngân hàng câu hỏi, Báo cáo; Cài đặt ở đáy). Breadcrumb; tiêu đề "Lộ trình học" + chip "Python cơ bản"; nút tím "+ Tạo mốc mới". Thẻ lớp "Lớp Python P01", mã lớp PY01, "12 học sinh đã duyệt", chip cam "2 chờ duyệt", "+ Thêm học sinh". Tab Lộ trình/Học sinh/Kết quả/Lịch sử. 4 thẻ thống kê nền pastel (3 Mốc học, 26 Câu hỏi, 320 Vật liệu dự kiến, 12 Học sinh). Timeline mốc đánh số 01–03 nối dọc; mỗi mốc: icon, tên, mô tả, "8 câu hỏi · Đạt 6/8 · 100 vật liệu", trạng thái (Đang mở xanh lá + thanh 6/12 học sinh hoàn thành; Theo lịch; Bản nháp), nút Quản lý/Chỉnh sửa, menu ⋮. Bảng "Câu hỏi trong mốc 01": #, Nội dung, Dạng câu (Trắc nghiệm, Đúng/Sai, Trả lời ngắn), Trạng thái "Đã duyệt" ✓ xanh, thao tác xem/⋮; nút "Chọn từ ngân hàng", "+ Thêm câu hỏi". Panel phải "Cấu hình mốc 01 · Phiên bản 1.2": Nội dung học tập (tên mốc, kỹ năng dạng tag, trình độ, tài liệu PDF), Điều kiện và lịch (mốc trước, ngày mở, hạn làm, "Cho phép gia hạn"), Hoàn thành và sửa sai (ngưỡng 6/8 câu, "Kiểm tra lại bằng câu tương đương"), Phần thưởng (100 vật liệu, "Nhận thưởng một lần", Mở khóa), "Lần sửa gần nhất", "Xem lịch sử thay đổi"; nút Lưu nháp / Kiểm tra thử / Giao nhiệm vụ (tím). |
| 02 PvE | HUD trên một dải navy: logo "ĐẢO TRI THỨC · Bảo vệ bờ biển", "Đợt 2 / 3" (kiếm), "Căn cứ 80 / 100" (khiên), "120 vật liệu" (gỗ), "6 tiếp viện" (tia sét), nút âm thanh, cài đặt. Cảnh isometric: đường đá uốn, cổng quái tím trái, quái tròn tím, robot cung (xanh dương), pháo (cam), băng (tinh thể); ô trống viền xanh nét đứt + dấu "+". Pill navy "‖ TẠM DỪNG ĐỂ TRẢ LỜI". Panel phải "CÂU HỎI KIẾN THỨC": chip "Python cơ bản • Câu 3/8", chip "Đã đạt 3/8 yêu cầu", đề, khối code tối `print(3 * 2)`, 4 thanh A–D (ô chữ cái trái), B đúng = nền xanh lá + ✓; hộp phản hồi xanh "Chính xác! +2 điểm tiếp viện" + giải thích; dòng ⓘ hướng dẫn; nút vàng lớn "▶ TIẾP TỤC BỐ TRÍ". Khay dưới "ĐỘI QUÂN CỦA EM — Tiếp viện chỉ dùng trong trận" với 3 thẻ chân dung (Xạ thủ 2, Pháo thủ 3, Pháp sư băng 3 tiếp viện); gợi ý "Chọn quân rồi chọn ô để bố trí". |
| 03 Đảo | Góc trái: avatar robot tròn viền vàng, "LÀNG CỦA AN", huy hiệu cấp 1 + thanh tiến độ vàng. Logo giữa trên. Góc phải: chip "160 vật liệu", âm thanh, cài đặt. Công trình được chọn viền cyan phát sáng + mũi tên lên + nhãn "Xưởng máy". Panel phải: ảnh công trình, tên, "Cấp 1 → Cấp 2", hộp tác dụng, "Chi phí nâng cấp 100 vật liệu", "Còn lại sau nâng cấp: 60", nút vàng "⬆ NÂNG CẤP", nút ✕. Menu dưới 4 nút khối đá viền vàng: Xây dựng (đang chọn), Nhiệm vụ (badge đỏ 3), Đánh boss, Thách đấu. |
| 04, 05 PvP | **Hoãn (D-18).** Tiêu đề banner "CHỌN ĐỘI HÌNH"/"BỐ TRÍ & TRẢ LỜI", stepper 2 bước, thanh "AN VS BÌNH" (xanh vs cam), thẻ robot lớn có ✓, ngân sách 10/10, "Bình đang chọn quân…", lưới hàng trước/sau, đối thủ ẩn (khóa), câu hỏi dạng radio, 3 hành động Tấn công/Phòng thủ/Hồi phục, "XÁC NHẬN ĐÁP ÁN". Chỉ dùng làm tham chiếu ngôn ngữ thiết kế. |

## 1. Luồng học sinh (game)

### 1.1 Tổng quan

```text
SCR-BOOT → SCR-LOGIN → (lần đầu) OVL-ISLAND-NAME → OVL-TUTORIAL → SCR-REGION ⇄ SCR-ISLAND
SCR-REGION → SCR-VISIT (đảo bạn, chỉ xem) → SCR-REGION
SCR-REGION → SCR-CONTEST → SCR-MISSION-PREVIEW → SCR-PVE → SCR-RESULT → SCR-ISLAND
SCR-ISLAND → SCR-MISSIONS → SCR-MISSION-PREVIEW → SCR-PVE → SCR-RESULT → SCR-ISLAND
SCR-ISLAND → PNL-BUILD / PNL-UPGRADE / mode bố trí (move/store)
Mọi màn → OVL-SETTINGS (nút bánh răng) → OVL-CREDITS ; mọi màn → OVL-RECONNECT khi mất mạng
Sau giao dịch có thưởng/huy hiệu → OVL-REWARD
```

### 1.2 Đăng nhập
1. SCR-BOOT kiểm tra phiên bản + kết nối → SCR-LOGIN (hoặc thẳng SCR-REGION nếu còn phiên hợp lệ).
2. Nhập **tên đăng nhập** (giáo viên cấp) + **mật khẩu/PIN** (ẩn ký tự, nút hiện/ẩn). Enter = đăng nhập.
3. Pending: nút khóa, spinner, "Đang vào đảo…". Lỗi: sai thông tin / tài khoản bị khóa / phiên hết hạn / mất mạng — mỗi loại một câu riêng (§4.5). Không có "quên mật khẩu" tự phục vụ: hướng dẫn "Hỏi thầy cô để đặt lại".
4. **Phiên ở máy khác:** khi server báo tài khoản vừa đăng nhập nơi khác, máy cũ hiện OVL-CONFIRM `session.elsewhere` (chỉ nút "Đăng nhập lại"), dừng mọi thao tác ghi, về SCR-LOGIN. Kết quả đã nộp giữ nguyên.
5. Thành công lần đầu → OVL-ISLAND-NAME (đặt tên đảo: ô 3–24 ký tự, gợi ý sẵn "Đảo của {tên}", lọc từ không phù hợp phía server, pending → lưu) → OVL-TUTORIAL; các lần sau → SCR-REGION.

### 1.3 Bản đồ khu vực (lớp = vùng biển)
- Cảnh đại dương với **mọi đảo của lớp** ở vị trí cố định (bố cục thiết kế cho **tối đa 16 đảo** trong 0.1; ít hơn thì ô trống là biển, không hiện đảo giả); đảo mình có viền/cờ nổi bật. Mỗi đảo có **name tag** (tên thật, tên đảo, hạng, chấm online có chữ "Đang chơi").
- Panel phải (tab): **Bảng xếp hạng** (điểm xây dựng; đồng điểm đồng hạng, xếp theo tên) | **Hoạt động** (sự kiện máy chủ: hoàn thành nhiệm vụ/contest, xây/nâng, huy hiệu, vào khu vực, vượt hạng).
- Banner contest khi có contest `Open`: tên, thời gian còn lại (đồng hồ máy chủ), nút "Vào contest".
- Click đảo mình → SCR-ISLAND; click đảo bạn → SCR-VISIT. Không thấy khu vực lớp khác.
- Dữ liệu khu vực cập nhật bằng **polling 3–5 s** (P-19, không realtime). Polling lỗi: giữ dữ liệu cũ, nhãn "Đang cập nhật lại…" ở panel, không xóa danh sách.

### 1.4 Đảo của em
- HUD đảo (concept 03): avatar, "Đảo của {tên}", cấp đảo (chỉ hiển thị, theo điểm xây dựng — chờ PM), chip vật liệu, âm thanh, cài đặt, nút về bản đồ.
- Menu dưới: **Xây dựng**, **Nhiệm vụ** (badge số nhiệm vụ chưa làm), **Contest** (chỉ hiện khi có contest Open hoặc làm bù). "Đánh boss" và "Thách đấu" của concept 03 **không có trong UXML 0.1** (P-15).
- **Xây:** PNL-BUILD (danh mục: ảnh, tên, chi phí, điều kiện, đã khóa + lý do) → chọn → preview trên lưới: ô hợp lệ viền xanh + ✓ "Đặt được", không hợp lệ viền đỏ + ✕ + lý do ("Trùng công trình", "Nằm trên đường") → "Xác nhận xây" (hiện chi phí và số dư sau) → ConfirmPending → Committed (toast "Đã xây Kho") hoặc Rejected (giữ preview, nêu lý do).
- **Nâng (lâu dài, tốn vật liệu):** click công trình → viền sáng + mũi tên → PNL-UPGRADE (Cấp n → n+1, tác dụng PvE thật, chi phí, "Còn lại sau nâng cấp", nút NÂNG CẤP; thiếu vật liệu → nút disabled + "Cần thêm 40 vật liệu").
- **Di chuyển/cất:** chế độ bố trí; kéo thả preview; "Lưu bố trí" ghi cả bố trí, "Hủy" về bố trí đã lưu; công trình thiết yếu không có nút cất; cất đồ trang trí "không hoàn vật liệu" ghi rõ trước khi bấm.

### 1.5 Danh sách nhiệm vụ → PvE → Kết quả
1. SCR-MISSIONS: thẻ theo bộ đề đã giao; mỗi thẻ: chủ đề, ngưỡng (vd "Đạt 6/8 yêu cầu"), hạn, thưởng học/chiến đấu **đã nhận / chưa nhận** tách riêng, trạng thái: Chưa mở (lý do) / Sẵn sàng / Đang làm (tiếp tục) / Học đạt–chiến đấu chưa / Chiến đấu đạt–học chưa / Hoàn thành (Luyện tập: "+10, còn 20/30 hôm nay").
2. SCR-MISSION-PREVIEW: mục tiêu, số đợt, quân đã mở, thưởng; "Bắt đầu" → tạo attempt (pending) → SCR-PVE.
3. SCR-PVE vòng lặp mỗi đợt: **Câu hỏi** (trận tạm dừng, pill "TẠM DỪNG ĐỂ TRẢ LỜI") → chọn đáp án → "Nộp" → SubmitPending → Feedback (đúng/sai + icon + giải thích; "+2 tiếp viện" chỉ hiện **sau** khi server xác nhận) → sai: biến thể tương đương; sai tiếp: đi tiếp, ghi "Sẽ ôn lại sau" → hết nhóm → **Bố trí**: chọn thẻ quân → chọn ô (viền sáng + "+") → lệnh pending → quân xuất hiện sau xác nhận → (tùy chọn) **Nâng quân tạm thời** (P-16): click quân đã đặt → PNL-UNIT-UPGRADE (chân dung, "Cấp 1 → Cấp 2", chỉ số thay đổi, chi phí tiếp viện, nút "Nâng"; tối đa cấp 3; nhãn cố định "Chỉ trong lượt này") → pending → cấp mới sau xác nhận → "Bắt đầu đợt" → banner "ĐỢT 2" (1,5 s, không chặn) → **WaveRunning** (quân tự đánh; HUD: đợt, máu căn cứ, tiến độ quái). Không đặt/nâng quân trong đợt. Kết thúc đợt: banner "Qua đợt 2!" ✓ hoặc "Căn cứ đã thất thủ" ✕ — chỉ sau xác nhận server.
   - Nâng quân tạm thời ≠ nâng công trình: tiêu tiếp viện, reset mỗi lượt, không đổi tài sản lâu dài; copy và màu nhãn khác (⚡ thay vì 🧱).
4. HUD trận có `btn-pause` (mở menu tạm dừng: Tiếp tục / Cài đặt / Thoát nhiệm vụ) và `btn-quit-mission` (OVL-CONFIRM "Thoát nhiệm vụ? Câu đã nộp được giữ, em có thể quay lại tiếp tục."). Tạm dừng chỉ dừng mô phỏng hiển thị khi WaveRunning; trạng thái thật do server checkpoint.
   **Định nghĩa:** *lượt* = *attempt* = một lần chơi trọn một nhiệm vụ PvE (từ "Bắt đầu" đến Kết quả, kể cả khôi phục sau mất mạng). Tiếp viện và cấp quân tạm thời reset khi bắt đầu lượt mới.
5. Mất mạng bất kỳ lúc nào: OVL-RECONNECT phủ màn, dừng mọi thao tác ghi; khôi phục checkpoint gần nhất, không chạy tiếp mô phỏng phía client.
6. SCR-RESULT: **hai thẻ tách riêng** — "Kết quả học" (yêu cầu đạt ngay / đạt sau sửa / chưa đạt, ngưỡng, thưởng học thực nhận hoặc "Đã nhận trước đó") và "Kết quả trận" (Thắng/Thua, máu căn cứ, thưởng chiến đấu). Nút "Ôn lại yêu cầu chưa đạt" (khi có), "Về đảo". Thua vẫn giữ thưởng học; câu "Thua trận không mất gì trên đảo của em."
7. OVL-REWARD: sau khi server ghi giao dịch, hiện lần lượt các phần thưởng mới (vật liệu, huy hiệu contest top 3 vàng/bạc/đồng kèm chữ "Hạng n", thưởng luyện tập). Không hiện cho thưởng "Đã nhận trước đó". Nút "Tuyệt!" đóng; hàng đợi nếu nhiều.

### 1.6 Contest
| Trạng thái (server) | UI |
| --- | --- |
| Draft/Scheduled | Không hiện banner; trong danh sách: "Chưa mở — thầy cô sẽ mở trên lớp". |
| Open | Banner bản đồ + nút menu "Contest"; SCR-CONTEST: thời gian còn lại (server), cách tính điểm, bảng contest, "Bắt đầu lượt" (1 lượt tính điểm). Đã làm: "Em đã nộp lượt contest", điểm của em. |
| Closed (giữa lượt) | Toast/modal "Contest đã đóng. Kết quả đã lưu đến câu cuối cùng em nộp." → SCR-RESULT với dữ liệu đã xác nhận. |
| Finalized | Bảng chốt, huy hiệu top 3 (vàng/bạc/đồng có chữ "Hạng 1/2/3"), thưởng hạng. |
| Make-up (vắng) | Thẻ nhiệm vụ nhãn "Làm bù — không tính xếp hạng contest"; nhận thưởng hoàn thành cơ bản. |

Đồng hồ chỉ hiển thị giá trị đếm lùi từ `serverEndsAt` + độ lệch đồng hồ; server tự đóng khi hết giờ và tự chốt (Finalized) ngay sau khi đóng; client **không** tự đóng — chờ sự kiện server, trong lúc chờ hiện "Đang chốt contest…".

Màn điểm contest (SCR-CONTEST, SCR-RESULT khi là contest) ghi rõ công thức: "10 × đạt ngay + 6 × đạt sau sửa + máu căn cứ (0–10) + 20 nếu thắng". Thành phần máu **luôn tính 0–10** kể cả khi HUD hiển thị máu ×10 (chờ Q-07); khi đó màn điểm ghi "Căn cứ 80/100 → 8 điểm".

### 1.7 Thăm đảo bạn (SCR-VISIT)
Cảnh đảo bạn, name tag, hạng, huy hiệu, số nhiệm vụ/contest đã xong. **Không** có menu xây, không chip tài nguyên của bạn, không đáp án/kết quả câu. Nút "Về bản đồ". Banner nhỏ "Em đang xem đảo của {tên}".

### 1.8 Cài đặt (OVL-SETTINGS)
Âm nhạc (bật/tắt + thanh), hiệu ứng âm thanh (riêng), "Giảm hiệu ứng chuyển động", **Đồ họa**: chất lượng (Thấp/Vừa/Cao → URP quality levels), độ phân giải (danh sách màn hỗ trợ), chế độ cửa sổ (Toàn màn hình / Cửa sổ không viền / Cửa sổ); "Xem lại hướng dẫn", "Ghi công" (OVL-CREDITS), tài khoản (tên), "Đăng xuất" (xác nhận), "Thoát game". Giá trị lưu cục bộ; âm và chất lượng áp dụng ngay, đổi độ phân giải có xác nhận 10 s "Giữ thiết lập này?" (tự hoàn nếu không bấm).

### 1.8b Ghi công (OVL-CREDITS)
Danh sách sinh tự động lúc build từ `docs/art/ASSET_REGISTER.csv`, chỉ các dòng `attribution_required=yes`: tiêu đề, tác giả, URL, license, nhãn "đã chỉnh sửa" nếu dự án sửa asset. Thêm font (OFL). Cuộn được; URL hiển thị dạng chữ (không mở trình duyệt trong 0.1).

### 1.9 Hướng dẫn lần đầu (OVL-TUTORIAL)
5 bước coach-mark có nút "Tiếp" / "Bỏ qua": (1) Đây là vùng biển của lớp em; (2) Đảo của em; (3) Nhiệm vụ — trả lời câu để nhận tiếp viện; (4) Đặt quân bảo vệ Nhà chính; (5) Vật liệu dùng để xây đảo. Nhiệm vụ đầu tiên có gợi ý ⓘ cho bố trí. Lưu cờ đã xem phía server (theo tài khoản, không theo máy).

### 1.10 PvP (tương lai, hoãn D-18)
Giữ chỗ: SCR-PVP-LOBBY, SCR-PVP-TEAM (04), SCR-PVP-ROUND (05). Trong 0.1 **ẩn hoàn toàn** (P-15). Khi làm: hàng trước/sau chỉ trình bày; đối thủ ẩn đến khi cả hai khóa; không chat tự do.

## 2. Danh mục màn game

Trạng thái chung: **L**=đang tải, **E**=rỗng, **X**=lỗi, **O**=mất mạng/đang kết nối lại, **P**=chờ server xác nhận, **S**=thành công.

| ID | Mục đích | Phần tử chính | Thao tác | Trạng thái | Vào / Ra |
| --- | --- | --- | --- | --- | --- |
| SCR-BOOT | Khởi động, kiểm phiên | Logo, thanh tải, dòng trạng thái | — | L; X "Không kết nối được máy chủ" + Thử lại; X "Cần cập nhật bản mới" | Mở app / LOGIN hoặc REGION |
| SCR-LOGIN | Đăng nhập | Ô tên, ô mật khẩu/PIN, nút Vào đảo, thông báo lỗi | Nhập, hiện/ẩn mật khẩu, Enter | P; X sai thông tin/khóa/hết phiên/phiên ở máy khác; O; S | BOOT, đăng xuất / ISLAND-NAME, TUTORIAL, REGION |
| OVL-ISLAND-NAME | Đặt tên đảo lần đầu | Ô tên đảo, gợi ý, nút Lưu | Nhập, Lưu | P; X "Tên này chưa phù hợp" / trùng | LOGIN lần đầu / TUTORIAL |
| OVL-TUTORIAL | Hướng dẫn | Coach-mark, ô tối, nút Tiếp/Bỏ qua | Tiếp, Bỏ qua | S (lưu cờ); X lưu cờ lỗi → thử lại im lặng | LOGIN lần đầu, Settings / REGION |
| SCR-REGION | Vùng biển lớp | Bản đồ đảo, name tag, tab Xếp hạng/Hoạt động, banner contest, HUD | Click đảo, đổi tab, vào contest | L skeleton; E "Lớp chưa có bạn nào khác"; O giữ dữ liệu cũ + nhãn; X Thử lại | LOGIN, ISLAND, VISIT / ISLAND, VISIT, CONTEST |
| SCR-ISLAND | Đảo của em | HUD đảo, cảnh, menu dưới, nhãn công trình | Chọn công trình, mở Xây/Nhiệm vụ/Contest, về bản đồ | L; P (lưu bố trí); O khóa thao tác ghi; X "Thiếu dữ liệu đảo" + Thử lại | REGION, RESULT / REGION, MISSIONS, panel |
| PNL-BUILD | Danh mục xây + preview | Lưới thẻ công trình, chi phí, khóa + lý do, preview hợp lệ/không | Chọn, xoay/đặt, Xác nhận, Hủy | E "Đã xây hết những gì đang mở"; P; S toast; X Rejected + lý do | ISLAND / ISLAND |
| PNL-UPGRADE | Nâng công trình | Ảnh, Cấp n→n+1, tác dụng, chi phí, số dư sau, nút NÂNG CẤP | Nâng, Đóng | disabled thiếu vật liệu/đạt cấp tối đa (+lý do); P; S; X | ISLAND / ISLAND |
| SCR-MISSIONS | Danh sách nhiệm vụ | Thẻ nhiệm vụ theo bộ đề đã giao, bộ lọc Đang mở/Đã xong | Chọn thẻ | L; E "Chưa có nhiệm vụ nào. Thầy cô sẽ giao sớm!"; X | ISLAND / PREVIEW |
| SCR-MISSION-PREVIEW | Chuẩn bị lượt | Mục tiêu, đợt, quân mở, thưởng, nút Bắt đầu/Tiếp tục | Bắt đầu, Quay lại | P tạo attempt; X; O | MISSIONS, CONTEST / PVE |
| SCR-PVE | Trận + câu hỏi | HUD trận (+ Tạm dừng, Thoát nhiệm vụ), cảnh, panel câu hỏi, khay bố trí, pill tạm dừng, banner đợt, nút Bắt đầu đợt | Chọn đáp án, Nộp, Tiếp tục, chọn quân/ô, Bắt đầu đợt, Tạm dừng, Thoát | L; P nộp/bố trí/nâng; O OVL-RECONNECT; X lệnh bị từ chối (lý do); S; đợt thắng/thua | PREVIEW / RESULT, MISSIONS (thoát) |
| PNL-UNIT-UPGRADE | Xem + nâng quân tạm thời | Chân dung, tên, cấp n/3, chỉ số trước→sau, chi phí tiếp viện, nhãn "Chỉ trong lượt này", nút Nâng | Nâng, Đóng | disabled thiếu tiếp viện / cấp 3 (+lý do); P; S; X | Click quân đã đặt (ngoài đợt) / PVE |
| SCR-RESULT | Kết quả | Thẻ Kết quả học, thẻ Kết quả trận, thưởng thực nhận, nút Ôn lại/Về đảo | Ôn lại, Về đảo | P "Đang ghi kết quả…"; S; X Thử lại (kết quả đã nộp giữ nguyên) | PVE, contest đóng / ISLAND, PVE (ôn) |
| SCR-CONTEST | Contest | Tên, đồng hồ server, cách tính điểm, bảng contest, nút Bắt đầu lượt | Bắt đầu, Xem bảng | Chưa mở / Mở / Đã nộp / Đóng / Chốt; L; O đồng hồ "đang đồng bộ" | REGION, ISLAND / PREVIEW |
| SCR-VISIT | Xem đảo bạn | Cảnh, name tag, huy hiệu, thống kê công khai | Về bản đồ | L; X "Không tải được đảo của bạn" | REGION / REGION |
| OVL-SETTINGS | Cài đặt | Toggle nhạc/SFX, giảm chuyển động, chất lượng, độ phân giải, chế độ cửa sổ, hướng dẫn, ghi công, đăng xuất, thoát | Bật/tắt, chọn, Đăng xuất, Thoát | S lưu ngay; xác nhận đổi độ phân giải | Mọi màn / màn cũ |
| OVL-CREDITS | Ghi công asset/font | Danh sách cuộn (tiêu đề, tác giả, URL, license, đã chỉnh sửa) | Đóng | E (không có dòng cần ghi công → chỉ font) | SETTINGS / SETTINGS |
| OVL-REWARD | Báo thưởng/huy hiệu | Icon lớn, số vật liệu hoặc huy hiệu + "Hạng n", nút Tuyệt! | Đóng (hàng đợi) | S (chỉ sau giao dịch server) | RESULT, CONTEST, REGION / màn cũ |
| OVL-RECONNECT | Mất mạng | Nền mờ, icon, "Đang kết nối lại…", số lần thử, nút Thử ngay | Thử ngay, Thoát | O; S tự đóng + toast "Đã kết nối lại" | Mọi màn / màn cũ (checkpoint) |
| OVL-CONFIRM | Modal xác nhận (kể cả "phiên ở máy khác", "Thoát nhiệm vụ") | Tiêu đề, nội dung, nút chính/phụ | Đồng ý, Hủy | P | Mọi màn |
| OVL-TOAST | Thông báo ngắn | Icon + chữ, tự ẩn 3 s | — | S/X/thông tin | — |

## 3. Web giáo viên (phạm vi 0.1 tối thiểu — P-17)

Bố cục theo concept 01: sidebar trái + nội dung + panel phải (Sheet). Mọi thao tác ghi qua API/RPC, không ghi thẳng bảng. Duyệt câu hỏi do PM làm **ngoài web** trong 0.1 (file đã ký); web chỉ nhận file đã duyệt.

### 3.1 Luồng
1. Đăng nhập giáo viên → Tổng quan (lớp, contest đang mở).
2. **Lớp học** → Tạo lớp (= khu vực, múi giờ, mã lớp; tối đa 16 học sinh trong 0.1).
3. **Học sinh** → "Tạo tài khoản hàng loạt" (dán danh sách tên hoặc CSV) → sinh tên đăng nhập + PIN → **In phiếu đăng nhập** (PDF, mỗi em một phiếu cắt được) → Đặt lại PIN / Khóa / Mở khóa (có xác nhận).
4. **Bộ đề** → "Nhập file" (mẫu Excel tải về; **web chuyển Excel → JSON và validate**, server nhận JSON đã validate — T-302) → kiểm tra: lỗi theo dòng/cột (thiếu đáp án, câu chọn một ≠ 1 đáp án đúng, lời giải rỗng, requirement không tồn tại, ngưỡng sai) → sửa file, nhập lại → "Hợp lệ" → lưu thành bộ đề (có phiên bản, không sửa trên web).
5. **Giao bộ đề**: chọn bộ đề → lớp → hạn chót → xác nhận (tạo assignment đóng băng phiên bản).
6. **Contest**: tạo từ bộ đề + thời lượng → trên lớp bấm **Mở** (xác nhận) → theo dõi (polling 3–5 s) số em đang làm/đã nộp, đồng hồ server → **Đóng** tay (xác nhận) hoặc server tự đóng khi hết giờ → tự chốt (Finalized) ngay khi đóng, phát thưởng hạng.
7. **Báo cáo**: ma trận học sinh × yêu cầu (Đạt ngay ✓ / Đạt sau sửa ↻ / Chưa đạt ✕ / Chưa làm —); "Yêu cầu hay sai nhất"; bảng contest; thưởng đã phát (vật liệu, huy hiệu theo học sinh); nút **Xuất CSV / Excel** ở mỗi báo cáo.

### 3.2 Danh mục màn web 0.1

| ID | Mục đích | Phần tử chính | Trạng thái |
| --- | --- | --- | --- |
| WEB-LOGIN | Đăng nhập GV | Form đăng nhập | pending, sai thông tin, mất mạng |
| WEB-HOME | Tổng quan | Thẻ thống kê (học sinh, bộ đề đã giao, contest), contest đang mở | loading skeleton, rỗng "Tạo lớp đầu tiên" |
| WEB-CLASSES | Danh sách + tạo lớp | Bảng lớp, nút Tạo lớp | rỗng, lỗi |
| WEB-CLASS-STUDENTS | Tài khoản học sinh | Bảng (tên, tên đăng nhập, trạng thái, online, lần vào cuối), Tạo hàng loạt, In phiếu, Đặt lại PIN, Khóa | đang tạo, lỗi trùng tên, vượt 16 |
| WEB-SETS | Bộ đề | Bảng bộ đề (tên, phiên bản, số yêu cầu/câu, ngày nhập), Nhập file, Giao | rỗng, lỗi |
| WEB-IMPORT | Nhập file đề | Upload, tải mẫu, xem trước, lỗi theo dòng/cột | đang đọc, có lỗi, hợp lệ, đã lưu |
| WEB-ASSIGN | Giao bộ đề | Chọn lớp, hạn chót, xác nhận; danh sách đã giao + tiến độ | pending, lỗi |
| WEB-CONTEST | Contest | Trạng thái, đồng hồ server, Mở/Đóng, tiến độ lớp, bảng contest | Draft/Scheduled/Open/Closed→Finalized |
| WEB-REPORTS | Báo cáo | Ma trận HS × yêu cầu, top yêu cầu hay sai, bảng contest, thưởng đã phát, Xuất | loading, rỗng "Chưa có lượt làm", lỗi |

Ánh xạ concept 01 trong 0.1: sidebar, breadcrumb, thẻ lớp (mã lớp, số học sinh), tab (Học sinh / Bộ đề / Contest / Báo cáo), thẻ thống kê, bảng có chip trạng thái, nút tím chính, dialog xác nhận. Mở/Đóng contest, Giao, Khóa tài khoản luôn có dialog nêu hậu quả.

### 3.3 Sau 0.1 (không làm trong 0.1)
Từ concept 01: timeline **lộ trình/mốc** đánh số (sau 0.1), **ngân hàng câu hỏi** sửa trên web, panel **Cấu hình mốc** (kỹ năng, trình độ, mốc trước, ngày mở, cho phép gia hạn, câu tương đương, thưởng, mở khóa bản thiết kế), tài liệu PDF đính kèm, gia hạn, luồng Nháp → Chờ duyệt → PM duyệt trên web, khóa học/course, "Kiểm tra thử" như học sinh, revision + chấm lại có phạm vi, "2 chờ duyệt" thành viên.

## 4. Quy tắc UX

### 4.1 Trạng thái do server xác nhận
- Không bao giờ hiển thị kết quả cuối (đúng/sai, +tiếp viện, quân đã đặt, công trình đã xây, thắng/thua, thưởng, hạng) trước khi server xác nhận. Animation chỉ được chạy **sau** xác nhận; trong lúc chờ dùng trạng thái **pending** (spinner trên nút, chữ "Đang gửi…", nút khóa).
- Pending > 8 s: thêm dòng "Mạng hơi chậm, em chờ chút nhé." Không tự thử lại thao tác không idempotent trong UI (server chống trùng bằng khóa).
- Preview (xây, di chuyển) phải có nhãn "Xem trước" và khác biệt rõ với trạng thái đã lưu.
- Đồng hồ contest/hạn chót lấy từ server; client chỉ nội suy hiển thị.

### 4.2 Công bằng
- Không đồng hồ đếm ngược trên câu hỏi PvE/contest, không điểm thưởng theo tốc độ, không bảng "nhanh nhất". Không hiển thị kết quả từng câu của bạn khác.
- Không dùng số vật liệu/cấp đảo làm nhãn năng lực ("giỏi", "kém"). Không thông báo gây áp lực (mất chuỗi, đảo bị tấn công).

### 4.3 Tiếp cận
- Đúng/sai/hợp lệ luôn = **màu + icon + chữ** (✓ "Chính xác", ✕ "Chưa đúng", ✓ "Đặt được", ✕ "Không đặt được ở đây").
- Tương phản chữ ≥ 4.5:1 (chữ thân), ≥ 3:1 (chữ ≥ 24 px đậm); vùng bấm tối thiểu 40×40 px ở 720p. Có hover + focus nhìn thấy được; Tab/Enter/Esc hoạt động trên form và modal; phím 1–4 hoặc A–D chọn đáp án.
- Tắt âm hoàn toàn được; âm không mang thông tin duy nhất. "Giảm chuyển động" tắt rung camera, hạt, nhấp nháy.
- Không ép chữ nhỏ để vừa panel: nội dung câu hỏi/code **cuộn được**.

### 4.4 Độ dài chữ (giới hạn hiển thị, dài hơn → cắt "…" + tooltip)
| Vị trí | Tối đa |
| --- | --- |
| Nút chính | 18 ký tự (vd "TIẾP TỤC BỐ TRÍ") |
| Nút phụ / tab | 14 ký tự |
| Name tag đảo (tên HS) | 20 ký tự, 1 dòng |
| Tên đảo | 24 ký tự |
| Toast | 60 ký tự, 1–2 dòng |
| Đề câu hỏi | 200 ký tự (dài hơn cuộn); code ≤ 15 dòng × 48 cột ở 720p không cuộn ngang |
| Đáp án A–D | 60 ký tự, tối đa 2 dòng |
| Giải thích | 240 ký tự |

### 4.5 Giọng văn cho học sinh THCS (11–15 tuổi)
- Xưng "em", thân thiện, ngắn, động từ ở đầu. Không trách, không đổ lỗi, không biệt ngữ kỹ thuật (không "error 500", "token", "timeout").
- Lỗi = chuyện gì xảy ra + em làm gì tiếp. Khen cụ thể, không cường điệu.
- Viết hoa: tiêu đề panel và nút chính VIẾT HOA (theo concept); còn lại viết hoa chữ đầu câu. Số dùng chữ số; đơn vị viết thường: "120 vật liệu", "6 tiếp viện".
- Thuật ngữ cố định: *vật liệu, tiếp viện, căn cứ/Nhà chính, đợt, yêu cầu, nhiệm vụ, contest, luyện tập, đảo, vùng biển*. Không trộn "level/gold/coin".

### 4.6 Chuỗi mẫu (key → text)

| Key | Text |
| --- | --- |
| `login.error.invalid` | Tên đăng nhập hoặc mật khẩu chưa đúng. Em kiểm tra lại nhé. |
| `login.error.locked` | Tài khoản đang tạm khóa. Em báo thầy cô để mở lại. |
| `login.error.session_expired` | Phiên chơi đã hết. Em đăng nhập lại nhé. |
| `net.reconnecting` | Mất kết nối. Đang kết nối lại… Bài em đã nộp vẫn được giữ. |
| `net.reconnected` | Đã kết nối lại. Mình chơi tiếp nhé! |
| `net.slow` | Mạng hơi chậm, em chờ chút nhé. |
| `question.correct` | Chính xác! +{n} tiếp viện |
| `question.wrong` | Chưa đúng. Xem giải thích rồi thử một câu tương tự nhé. |
| `question.wrong_again` | Mình sẽ ôn lại phần này sau. Đi tiếp nào! |
| `question.pending` | Đang chấm… |
| `pve.paused` | TẠM DỪNG ĐỂ TRẢ LỜI |
| `deploy.hint` | Chọn quân rồi chọn ô để bố trí. |
| `deploy.not_enough` | Cần thêm {n} tiếp viện để đặt {unit}. |
| `build.invalid.overlap` | Không đặt được: trùng công trình khác. |
| `build.not_enough` | Cần thêm {n} vật liệu. |
| `result.learn.passed` | Em đã đạt {x}/{y} yêu cầu. Nhận {n} vật liệu! |
| `result.lost` | Thua trận này, nhưng em không mất gì trên đảo. Thử lại nhé! |
| `contest.closed_mid` | Contest đã đóng. Kết quả đã lưu đến câu cuối cùng em nộp. |
| `contest.makeup` | Làm bù — không tính xếp hạng contest. |
| `deploy.upgrade_temp` | Chỉ trong lượt này |
| `session.elsewhere` | Tài khoản của em vừa đăng nhập ở máy khác. Em đăng nhập lại nhé. |
| `mission.quit_confirm` | Thoát nhiệm vụ? Câu đã nộp được giữ, em có thể quay lại tiếp tục. |
| `wave.banner` | ĐỢT {n} |
| `reward.badge` | Huy hiệu {medal} — Hạng {n} contest! |

Mọi chuỗi UI nằm trong `unity/Assets/_Project/Data/Localization/vi.json` (key → text, P-12; không dùng package Unity Localization). UXML chỉ chứa placeholder thiết kế; controller set text theo key. Nội dung (đề, đáp án, tên) chuẩn hóa Unicode **NFC** trước khi hiển thị.

## 5. Câu hỏi mở
1. (Q-07) Máu căn cứ hiển thị 10 hay ×10 (concept "80/100")? Điểm contest vẫn tính 0–10. 2. Cấp đảo/"Làng của An": xem Q-08. 3. Bố cục 16 vị trí đảo: GM-1 thiết kế dữ liệu layout, CX-3 hiện thực (T-404a). 4. Định dạng file nhập đề (mẫu Excel → JSON): CX-1 (T-201). 5. Lọc tên đảo, giáo viên có sửa tên không: xem Q-22.
