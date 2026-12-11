# Đảo Tri Thức — Project Brief

> Tài liệu context gốc của dự án (làm lại từ đầu, 28/11/2026). Chỉ mô tả **sản phẩm là gì, cho ai, nhằm đạt gì**. Kế hoạch, kiến trúc, task: **chưa lập** — sẽ làm lại chuyên nghiệp ở giai đoạn tiếp theo.
>
> Nguồn: báo cáo ý tưởng v03 ([docx](../sources/Bao_cao_y_tuong_Dao_Tri_Thuc_v03.docx), [bản trích](../sources/concept-v03-extracted.txt)) + các quyết định PM đã chốt ở dự án cũ ([legacy-v1](../sources/legacy-v1/)). Danh sách quyết định đã chốt: [docs/ai/DECISIONS.md](../ai/DECISIONS.md).

## 1. Tầm nhìn

Game Unity giúp học sinh **ôn lại kiến thức đã học** qua câu hỏi có phản hồi, dùng thành quả học để **phòng thủ và xây dựng hòn đảo của mình**. Giáo viên dùng **web** để giao bài, theo dõi và nhận ra kỹ năng còn yếu của từng em mà không phải theo dõi thủ công.

Nguyên tắc cốt lõi: **mức hiểu bài được đo bằng câu hỏi mới phù hợp — không bằng cấp đảo hay số trận thắng.**

## 2. Bản chất trò chơi

- **Mỗi lớp là một khu vực trong đại dương; mỗi học sinh làm chủ một đảo** cố định trong khu vực đó.
- Game **online**: học sinh thấy bản đồ khu vực, đảo mình, đảo các bạn, hoạt động của nhau và bảng xếp hạng. Sự so sánh lành mạnh này là động lực để **làm nhiều bài hơn và xây nhiều hơn**.
- Giáo viên giao **nhiệm vụ thường** và **contest đặc biệt** cho cả lớp. Học sinh làm bài → tích lũy vật liệu → xây/nâng công trình → chiến đấu → leo hạng.
- Không có cướp, phá, chuyển hay mua bán tài sản giữa các đảo.

### Vòng chơi chính

```text
Bản đồ khu vực → Đảo của em → Chọn nhiệm vụ / contest
  → Câu hỏi giữa các đợt → nhận tiếp viện → đặt quân → phòng thủ đợt quái (quân tự đánh)
  → Kết quả học + kết quả chiến đấu (tách riêng)
  → Nhận vật liệu → Xây / nâng đảo → Leo hạng khu vực
```

## 3. Người dùng

| Vai trò | Dùng gì | Nhu cầu chính |
| --- | --- | --- |
| **Học sinh** | Game Unity bản **Windows cài đặt** | Ôn bài vui, thấy tiến bộ qua đảo, so sánh với bạn |
| **Giáo viên** | **Web** | Tạo lớp/khu vực, cấp tài khoản, giao nhiệm vụ/contest, mở/đóng contest, xem báo cáo, xuất Excel/CSV |
| **PM / quản trị nội dung** | Ngoài web trong 0.1 (ký file đề) | Duyệt đề, hỗ trợ tài khoản, chịu trách nhiệm dữ liệu giai đoạn nội bộ |

Hai ứng dụng dùng chung dữ liệu qua **máy chủ online** (dịch vụ có gói miễn phí). Học sinh đăng nhập bằng **tài khoản giáo viên cấp** (tên đăng nhập + mật khẩu/PIN, không email).

## 4. Phạm vi nội dung học

- Phạm vi ý tưởng gốc: Scratch, Python, AI.
- **Bản thử đầu: Tin học (Python) THCS.**
- Ba dạng câu: một đáp án, đúng/sai, trả lời ngắn có quy tắc chấm xác định. Mỗi câu có lời giải và phiên bản.
- Đơn vị đếm là **yêu cầu kiến thức (requirement)**, không phải số câu đúng. Mỗi yêu cầu có câu gốc + biến thể tương đương; sai → xem giải thích → làm biến thể; không lặp vô hạn.
- Phân biệt: **đạt ngay / đạt sau sửa / chưa đạt**.
- Không chạy/chấm code Python hay Scratch của học sinh; không chấm bằng AI tự do trong bản đầu.

## 5. Các hệ thống gameplay

### 5.1 PvE — phòng thủ đảo
- Một tuyến đường quái, ô đặt quân cố định, 3 loại quân (Xạ thủ, Pháo, Băng), 3 đợt quái.
- Trước mỗi đợt là nhóm câu hỏi; trả lời đạt yêu cầu → **tiếp viện** (chỉ dùng trong lượt) để đặt/nâng quân. Quân tự đánh.
- Mục tiêu bảo vệ: Nhà chính. Câu trả lời phải thực sự ảnh hưởng kết quả trận (học kém thì thua dù chiến thuật nào).

### 5.2 Đảo — xây dựng
- Khởi đầu: Nhà chính, Doanh trại, Kho, quân Xạ thủ.
- Xây/nâng/di chuyển hợp lệ, xem trước chi phí, cất đồ trang trí. Danh mục công trình đủ mục tiêu cho **4–6 tuần** thử.
- Thua hoặc trả lời sai **không mất** công trình, vật liệu hay cấp nâng.

### 5.3 Kinh tế
- **Vật liệu**: số dư lâu dài, có sổ giao dịch, không âm, không trùng.
- Lần đầu đạt một bộ đề: **100** vật liệu (80 học + 20 chiến đấu). Thưởng học và thưởng chiến đấu ghi riêng.
- Thưởng lần đầu gắn với **bộ đề**; giao lại / đổi lớp không nhận lại.
- **Luyện tập**: làm lại bằng câu biến thể → 10 vật liệu/lượt đạt, tối đa **30/ngày**.

### 5.4 Khu vực lớp & xếp hạng
- Bản đồ hiện mọi đảo của lớp (không thấy lớp khác): tên thật, tên đảo, hạng, online, huy hiệu, hoạt động gần đây.
- Thăm đảo bạn: **chỉ xem**.
- Bảng chính xếp theo **điểm xây dựng** = tổng vật liệu đã đầu tư vào công trình.
- Kết quả từng câu và báo cáo kỹ năng: **chỉ giáo viên xem**.

### 5.5 Contest đặc biệt
- Giáo viên mở/đóng tay trên web, thời lượng đặt trước, **máy chủ giữ đồng hồ**.
- Điểm = 10 × yêu cầu đạt ngay + 6 × đạt sau sửa + máu Nhà chính còn lại (0–10) + 20 nếu thắng. **Không tính thời gian/tốc độ.** Chiến đấu dùng chỉ số chuẩn hóa (không cộng nâng cấp lâu dài).
- Hoàn thành nhận thưởng cơ bản; **top 3 thêm 30/20/10** vật liệu + huy hiệu vàng/bạc/đồng. Đồng điểm đồng hạng.
- Vắng mặt: làm bù như nhiệm vụ thường, không vào bảng contest.

### 5.6 Thách đấu PvP — **tạm hoãn**
Đã đặc tả (thách đấu trả lời câu khi cả hai online, theo lượt, đội hình chuẩn hóa, máu đội chung; thắng 10 / hòa-thua 3 vật liệu, trần 30/tuần) nhưng PM **hoãn** ở phiên bản hiện tại. Không bắt buộc PvP để học hay xây cơ bản.

## 6. Bất biến (không được vi phạm)

1. Kết quả học **không** suy từ thắng trận; thưởng học và chiến đấu ghi riêng.
2. Đếm theo yêu cầu kiến thức; câu gốc và biến thể cùng một yêu cầu.
3. Tiếp viện thuộc lượt; vật liệu và công trình thuộc tiến độ lâu dài.
4. Không dùng tốc độ đọc/bấm làm sức mạnh hay tiêu chí xếp hạng.
5. Sai/thua không mất tài sản: không mất công trình, không giảm cấp, không trừ số dư trực tiếp (sửa công trình hư sau trận tốn vật liệu có trần — D-29); không cướp/phá/chuyển tài sản giữa đảo; không tấn công đảo offline.
6. **Máy chủ** chấm, xác nhận kết quả và giao dịch; gửi lại không sinh giao dịch trùng; client không tự khai thắng.
7. Mất mạng → tạm dừng, không làm bài offline; giữ câu đã nộp và đợt đã xác nhận.
8. Chỉ dùng asset **miễn phí, nguồn và giấy phép rõ ràng**; chỉnh sửa trên bản sao/variant của dự án.

## 7. Định hướng hình ảnh & UI

Chuẩn là **ảnh concept của PM**: [concept-art/](../sources/concept-art/).

| Ảnh | Màn |
| --- | --- |
| [01](../sources/concept-art/01-web-giao-vien-lo-trinh.webp) | Web giáo viên: lộ trình, mốc, câu hỏi, cấu hình mốc |
| [02](../sources/concept-art/02-game-pve-cau-hoi.webp) | PvE: bản đồ đảo, HUD trên, câu hỏi bên phải, thẻ quân dưới |
| [03](../sources/concept-art/03-game-dao-xay-dung.webp) | Đảo/làng: thanh cấp, menu dưới, panel nâng cấp |
| [04](../sources/concept-art/04-pvp-chon-doi-hinh.webp), [05](../sources/concept-art/05-pvp-bo-tri-tra-loi.webp) | PvP (hoãn) |

- **Thế giới**: 3D stylized/cartoon tươi sáng, đảo nhiệt đới nhiều lớp (biển xanh ngọc, cát, cỏ, đá, thác, cọ), đường đá uốn lượn, nhà mái cam/xanh kiểu fantasy, mật độ chi tiết cao.
- **Nhân vật**: robot dễ thương **cùng một bộ** (thân trắng, điểm màu theo vai trò), quái tròn màu tím; tỉ lệ đầu to, viền mềm. Không trộn phong cách.
- **Camera**: isometric/chéo cao, đảo chiếm toàn khung, UI nổi trên cảnh.
- **UI game**: panel navy đậm viền vàng, bo góc; nút chính vàng cam nổi khối, nút phụ xanh; chip tài nguyên có icon; thẻ quân có chân dung 3D + giá; đáp án A–D dạng thanh ngang; khối code nền tối, font mono, tô màu cú pháp.
- **UI web**: nền trắng/xám nhạt, sidebar trái, thẻ thống kê, timeline mốc đánh số, bảng câu hỏi có trạng thái; nhấn tím–xanh.
- Tiếng Việt có dấu đầy đủ; dễ đọc ở 1280×720 và 1920×1080; âm thanh tắt được; phản hồi đúng/sai có icon + chữ, không chỉ màu.

> Bài học từ bản cũ: asset lệch phong cách và UI dựng đơn giản bằng code **không được PM chấp nhận**. Hình ảnh phải đạt concept ngay từ đầu, chọn **ít gói asset, cùng phong cách**.

## 8. Bối cảnh bản thử (pilot)

- 1 lớp ~**10 học sinh**, phòng máy Windows, mạng ổn định.
- Mỗi buổi **20–30 phút** trong tiết Tin học, **chỉ chơi trên lớp**.
- Giáo viên lớp soạn đề, **PM duyệt**.
- Giai đoạn **nội bộ**, PM chịu trách nhiệm dữ liệu; bảng xếp hạng hiện tên thật. Trước khi mở rộng phải có chính sách dữ liệu và sự đồng ý của trường/phụ huynh.
- Thời gian pilot đề xuất: **4–6 tuần**, ~1 contest/tuần + luyện tập.
- Web giáo viên tối thiểu: tạo lớp/khu vực, cấp tài khoản, giao nhiệm vụ/contest từ bộ đề nhập file, mở/đóng contest, báo cáo (kết quả từng em theo yêu cầu, yêu cầu lớp hay sai nhất, bảng contest), xuất Excel/CSV.

## 9. Thước đo thành công

- **Hiểu bài**: đo trước/sau bằng câu mới độc lập.
- **Gắn bó**: tỉ lệ hoàn thành nhiệm vụ, quay lại luyện tập.
- **Giáo viên**: số phút vận hành mỗi buổi, giảm theo dõi thủ công.
- **Ổn định**: số sự cố, gián đoạn mạng được khôi phục đúng.
- Mẫu nhỏ, không nhóm đối chứng → chỉ mô tả thay đổi quan sát, không kết luận nhân quả.

## 10. Ngoài phạm vi (bản đầu)

Chạy/chấm code Python/Scratch; chat tự do; mua bán/tặng vật liệu; thanh toán; bang hội; xếp hạng liên lớp/toàn trường; nhiều đảo cho một học sinh; cướp/phá; tấn công đảo offline; WebGL/điện thoại; chơi ngoài lớp; làm bài offline; nhiều tuyến đường; boss; thu hoạch theo giờ, phạt bỏ đăng nhập.

## 11. Ràng buộc & thông tin nền

- Engine: **Unity** (bản cũ dùng 2022.3 LTS, Built-in pipeline — có thể xem xét lại khi lập kế hoạch).
- Backend: dịch vụ quản lý **có gói miễn phí** (database + auth + realtime); không phát sinh chi phí. Bản cũ nghiêng về Supabase nhưng **chưa chốt**.
- Asset: chỉ miễn phí (Unity Asset Store free, CC0, OFL…); thêm gói vào tài khoản Asset Store của PM phải được PM xác nhận; không mua gói trả phí.
- Nội dung giáo dục thật do giáo viên/PM duyệt; dữ liệu mẫu do dev tạo phải gắn nhãn; không đưa tên/số liệu học sinh thật vào repo.

> **Cập nhật 28/11/2026:** các lựa chọn kỹ thuật đã được đề xuất ở [DECISIONS](../ai/DECISIONS.md) P-01…P-23 (Unity 6000.0.85f1 URP, UI Toolkit, Supabase Free, polling thay realtime, Mono). Kế hoạch: [ROADMAP](../plan/ROADMAP.md). Câu hỏi đang mở: [QUESTIONS](../ai/QUESTIONS.md).

## 12. Câu hỏi còn mở (cần trả lời khi lập kế hoạch)

- Nền tảng kỹ thuật: phiên bản Unity, render pipeline, nhà cung cấp backend.
- Cách máy chủ xác nhận kết quả trận PvE (mô phỏng server-side hay kiểm tất định).
- Bộ asset cụ thể đạt concept (môi trường đảo, robot/quái, UI kit, font tiêu đề tiếng Việt).
- Khác biệt concept ↔ luật: nút "Đánh boss", máu căn cứ hiển thị (10 hay 100), cấp làng, giá quân, mở khóa bản thiết kế theo mốc.
- Robot: 5 hình dạng riêng hay biến thể màu/trang bị.
- Cấu hình máy phòng thực tế; ngưỡng đo thành công pilot.
- Lộ trình cho học sinh tự học ngoài lớp (sau pilot).
