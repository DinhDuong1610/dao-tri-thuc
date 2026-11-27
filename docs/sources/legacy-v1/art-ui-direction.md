# Định hướng art và UI/UX (concept của PM)

Trạng thái: PM giao 11/11/2026 (DEC-037). Tài liệu này là chuẩn để làm [TASK-019](../tasks/TASK-019.md); chưa triển khai. Ảnh concept là **tham chiếu phong cách và bố cục**, không tự thay luật game: chỗ nào khác luật đã chốt được liệt kê ở cuối để PM quyết.

## Ảnh concept

| Ảnh | Màn | Dùng cho |
| --- | --- | --- |
| [01](concept/01-web-giao-vien-lo-trinh.webp) | Web giáo viên: lộ trình, mốc, câu hỏi, cấu hình mốc | TASK-007 (web tối thiểu) |
| [02](concept/02-game-pve-cau-hoi.webp) | PvE: bản đồ đảo, HUD trên, câu hỏi bên phải, thẻ quân dưới | TASK-019 |
| [03](concept/03-game-dao-xay-dung.webp) | Làng/đảo: thanh cấp, menu dưới, panel nâng cấp công trình | TASK-019 |
| [04](concept/04-pvp-chon-doi-hinh.webp) | PvP: chọn đội hình | Hoãn (DEC-037), dùng khi làm TASK-009 |
| [05](concept/05-pvp-bo-tri-tra-loi.webp) | PvP: bố trí và trả lời | Hoãn (DEC-037), dùng khi làm TASK-009 |

## Phong cách cần đạt

- **Thế giới:** 3D stylized/cartoon tươi sáng, đảo nhiệt đới nhiều lớp (biển xanh ngọc, bãi cát, cỏ, đá, thác nước, cây cọ), đường lát đá uốn lượn, nhà mái cam/xanh kiểu fantasy, cờ có biểu tượng sách. Mật độ chi tiết cao hơn hẳn bản hiện tại (cây, hoa, hàng rào, đèn, bến thuyền).
- **Nhân vật:** robot dễ thương cùng một bộ (thân trắng, điểm màu theo vai trò: xanh dương cung thủ, cam pháo, băng xanh nhạt pháp sư, xanh lá y sĩ); quái tròn màu tím; boss đá tím. Tất cả cùng tỉ lệ đầu to, viền mềm. Không trộn mech thực tế với quái hoạt hình như bản hiện tại.
- **Góc camera:** isometric/chéo cao, đảo chiếm toàn khung, panel UI nổi trên cảnh.
- **UI game:** khung panel xanh navy đậm viền vàng/xanh nhạt bo góc, nút chính vàng cam nổi khối ("TIẾP TỤC BỐ TRÍ", "NÂNG CẤP"), nút phụ xanh; chip tài nguyên có icon (gỗ/gạch vật liệu, tia sét tiếp viện, khiên căn cứ, kiếm đợt); tiêu đề kiểu chữ đậm có viền; thẻ quân có ảnh chân dung 3D render và giá; đáp án A–D dạng thanh ngang có ô chữ cái, đúng = viền xanh lá + dấu tích; khối code nền tối font mono có màu cú pháp.
- **UI web giáo viên:** nền trắng/xám nhạt, sidebar trái, thẻ thống kê, lộ trình mốc dạng timeline đánh số, bảng câu hỏi có trạng thái, panel cấu hình bên phải dạng form; màu nhấn tím–xanh.

## Màn game cần làm lại (theo concept)

1. **HUD trên (02, 03):** logo "Đảo Tri Thức", đợt x/3, căn cứ (máu Nhà chính), vật liệu, tiếp viện, âm thanh, cài đặt; trong làng thêm ảnh đại diện + tên + thanh cấp làng.
2. **PvE (02):** panel câu hỏi bên phải (tiêu đề, môn + số câu, "đã đạt x/8 yêu cầu", khối code, 4 đáp án, phản hồi đúng/sai có giải thích và +tiếp viện, nút lớn tiếp tục); thanh "TẠM DỪNG ĐỂ TRẢ LỜI"; khay "Đội quân của em" ở dưới với thẻ quân có chân dung và giá; ô đặt quân có viền phát sáng và dấu +.
3. **Làng/đảo (03):** menu dưới dạng nút lớn có icon (Xây dựng, Nhiệm vụ có số đỏ, Đánh boss, Thách đấu); chọn công trình hiện viền sáng + mũi tên nâng; panel nâng cấp: ảnh công trình, cấp hiện tại → cấp sau, tác dụng, chi phí, số dư còn lại, nút NÂNG CẤP.
4. **Bản đồ khu vực lớp (TASK-014):** cùng ngôn ngữ thiết kế: đảo các bạn dùng cùng bộ asset, nhãn tên dạng bảng gỗ/khung UI, bảng xếp hạng và hoạt động trong panel cùng kiểu.
5. **Màn mở đầu, kết quả, cài đặt, đăng nhập:** cùng bộ khung, nút, icon.

Thách đấu (04, 05) **tạm bỏ qua** trong bản hiện tại (DEC-037): ẩn hoặc khóa nút Thách đấu với lý do.

## Nguồn asset

- Ưu tiên gói **miễn phí trên Unity Asset Store** (license Standard Unity Asset Store EULA) và gói CC0/miễn phí có license rõ: một bộ môi trường đảo/làng stylized, một bộ nhân vật robot/quái cùng phong cách, một UI kit game casual (khung, nút, icon tài nguyên), font tiêu đề hỗ trợ tiếng Việt có license.
- Chọn **ít gói, cùng phong cách** thay vì nhiều gói lẻ. Khi phải trộn, thống nhất bằng material/bảng màu/texture của dự án, shader toon chung, ánh sáng và hậu kỳ chung.
- **Chỉnh sửa cho đồng bộ** (PM cho phép "chỉnh đôi chút") làm trên **bản sao/variant/material của dự án**, không sửa file gốc của nhà phát hành; giữ `.meta`; ghi thay đổi vào sổ asset.
- Asset Store: thêm gói vào "My Assets" là chấp nhận điều khoản trên **tài khoản của PM**; dev chuẩn bị danh sách đề xuất (link, license, ảnh, lý do), **PM xác nhận từng gói** (hoặc duyệt cả danh sách) rồi PM tự bấm hoặc cho phép dev thao tác trong trình duyệt đã đăng nhập; tải về qua Package Manager → My Assets trong Editor đã đăng nhập. Không mua gói trả phí.
- Pipeline hiện là Built-in (DEC-007). Nếu bộ đẹp nhất chỉ hỗ trợ URP, dev trình bày tác động và để PM quyết, không tự chuyển.

## Khác biệt concept với luật đã chốt (PM quyết khi làm TASK-019)

| Concept | Luật hiện tại | Đề xuất dev |
| --- | --- | --- |
| Nút "Đánh boss" | Chưa có boss trong phạm vi | Ẩn hoặc để "Sắp có"; không thêm luật boss khi chưa giao. |
| Xạ thủ 2 tiếp viện, Pháo 3, Băng 3 | DEC-026 rev 2: Xạ thủ 3, Pháo 4, Băng 3 | Giữ số trong config; UI đọc từ config. |
| "Căn cứ 80/100" | Nhà chính 10 máu | Có thể nhân hiển thị ×10 hoặc đổi trị số; cần PM chọn. |
| "Làng của An", cấp làng | Chưa có cấp làng | Cấp làng = mốc theo điểm xây dựng (đề xuất), chỉ hiển thị. |
| Xưởng máy cấp 2 "mở thêm kiểu trang trí", giá 100 | Xưởng: +sát thương, nâng 30 | Giữ luật; panel hiển thị tác dụng thật. |
| Web: "Mở khóa: bản thiết kế doanh trại" khi xong mốc | Chưa có mở khóa theo mốc | Ghi nhận cho TASK-007/008; cần PM xác nhận. |
| PvP hàng trước/hàng sau | Hàng chỉ trình bày, không có tác dụng | Giữ luật; PvP hoãn. |
