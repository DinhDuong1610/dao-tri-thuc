# Nội dung học tập và trải nghiệm

Trạng thái: thiết kế cơ sở cho REQ-003, REQ-004, REQ-005, REQ-015, REQ-016, REQ-017, REQ-020. Lớp thử: Tin học (Python) THCS, giáo viên soạn đề, PM duyệt (DEC-012, DEC-035). Dev tạo dữ liệu tổng hợp phục vụ thử; giáo viên/người phụ trách chịu trách nhiệm duyệt nội dung thật.

## Chuẩn một bộ nhiệm vụ

Mỗi nhiệm vụ nêu mục tiêu, kỹ năng, trình độ, điều kiện mở, ngưỡng đạt, yêu cầu trọng tâm, thưởng học/chiến đấu, bản đồ, nhóm câu theo đợt và chính sách kiểm tra lại. Cần đủ câu gốc và biến thể cho từng requirement; câu PvP có cặp được duyệt riêng. Không tự coi hai câu cùng tag là tương đương.

Mỗi câu có id/version, requirementId, loại, đề, lựa chọn nếu có, đáp án hợp lệ, quy tắc chấm, lời giải, nhãn nội dung, tác giả/người duyệt và trạng thái. Chỉ được publish khi toàn bộ tham chiếu tồn tại, đáp án hợp lệ, câu chọn một có đúng một lựa chọn đúng, lời giải không rỗng, ngưỡng trong khoảng hợp lệ và mọi requiredId nằm trong nhiệm vụ.

Kiểm tra tương đương bằng cùng mục tiêu và thao tác tư duy, độ dài/độ khó gần nhau; tránh biến thể chỉ đổi thứ tự lựa chọn vừa công bố. Ngắn gọn phù hợp tuổi; không đặt câu đánh đố ngôn ngữ ngoài mục tiêu. Scratch/Python/AI có cách trình bày riêng; đáp án short answer không chấm bằng AI tự do trong bản đầu.

Ví dụ tổng hợp dùng thử: câu gốc `print(3 * 2)` → `6`; biến thể `print(4 * 2)` → `8`; giải thích nêu phép nhân. Đây là ví dụ kỹ thuật, chưa phải ngân hàng câu hỏi đạt chuẩn sư phạm hay đủ nội dung pilot.

## Luồng web giáo viên

Lớp → thành viên chờ duyệt → khóa/mốc → soạn hoặc chọn bộ → kiểm tra thiếu/lỗi → xem thử như học sinh → publish version → giao lớp/nhóm/cá nhân → theo dõi → chữa đề/chấm lại có lý do. Web dùng cùng API, không ghi thẳng database bỏ qua luật.

Publish không ghi đè bản đang giao. Điều chỉnh hạn/mở mốc được audit. Sửa đáp án tạo revision và chọn phạm vi chấm lại; người dùng thấy ảnh hưởng dự kiến trước khi chạy. Phần chấm lại phải theo dõi Pending/Running/Completed/Failed và thử lại an toàn, không âm thầm sửa kết quả gốc.

## Danh mục màn game

| Màn | Thông tin và thao tác chính | Trạng thái cần thiết |
| --- | --- | --- |
| Vào game | Đăng nhập bằng tài khoản giáo viên cấp (tên + mật khẩu/PIN); báo chế độ development nếu mock. | Đang tải, sai thông tin, mất mạng, phiên hết hạn, tài khoản bị khóa. |
| Bản đồ khu vực | Đảo của lớp, tên thật, hạng, online; contest đang mở; bảng xếp hạng; hoạt động; thăm đảo bạn chỉ xem. | Đang tải, mất kết nối realtime, contest mở/đóng. |
| Contest | Thời gian còn lại theo máy chủ, điểm, bảng contest, huy hiệu. | Chưa mở, đang mở, đóng giữa lượt, làm bù không xếp hạng. |
| Đảo | Vật liệu, nhà, nhiệm vụ, chỉnh bố trí, đấu trường. | Lưu/đồng bộ, công trình khóa, thiếu dữ liệu. |
| Danh sách nhiệm vụ | Chủ đề, ngưỡng học, phần thưởng đã/chưa nhận, điều kiện mở. | Chưa mở, sẵn sàng, đang làm, học đạt/chiến đấu chưa đạt và ngược lại. |
| Chuẩn bị PvE | Ba quân đã mở, ô hợp lệ, tiếp viện, mục tiêu và đợt. | Ô sai, thiếu điểm, quân khóa, lệnh đang chờ. |
| Câu hỏi | Đề và code dễ đọc, đáp án, nút nộp. | Chưa chọn, đang nộp, đúng/sai có giải thích, biến thể, chưa xác nhận do mạng. |
| Trong đợt | Máu mục tiêu, tiến độ quái, đợt và lực lượng. | Đang chạy, mất kết nối, khôi phục checkpoint. |
| Kết quả | Hai kết quả học/chiến đấu riêng, thưởng thực nhận, ôn lại, về đảo. | Có thưởng mới, đã nhận trước đó, cần ôn tiếp. |
| Xây/nâng | Điều kiện, diện tích, công dụng, chi phí và số dư sau mua. | Preview xanh/đỏ kèm chữ, xác nhận chờ, đã lưu, từ chối. |
| PvP (tạm hoãn, DEC-037) | Mời/chấp nhận, đội hình/ngân sách, khóa hành động, câu và máu đội. | Chờ đối phương, giữ kín, hết hạn, reconnect, interrupted, hòa. |
| Cài đặt | Âm nhạc/SFX riêng, hướng dẫn ngắn và thoát. | Giá trị lưu được, có thể tắt âm. |

Màn PvP không hiển thị hàng trước/sau có tác dụng nếu chưa có luật. Không dùng số lượng vật liệu hoặc cấp đảo làm nhãn năng lực học sinh. Không có mất chuỗi đăng nhập hay cảnh báo căn cứ bị tấn công khi offline.

## Nguyên tắc giao diện

Phong cách và bố cục game/web theo concept của PM: [định hướng art và UI](design/art-ui-direction.md) (DEC-037). Màn PvP tạm hoãn.


Tiếng Việt có dấu đầy đủ; font code monospace hỗ trợ ký tự cần thiết, giữ indentation và ký hiệu Python. Nội dung dài cuộn được; không ép chữ nhỏ để vừa panel. Nút nộp khóa khi pending nhưng server vẫn chống gửi trùng. Phản hồi màu có biểu tượng/chữ, không chỉ đỏ/xanh. Không lấy tốc độ đọc/bấm làm sức mạnh.

Mục tiêu đề xuất cho thử: giao diện desktop dễ đọc ở 1280×720 và 1920×1080, thao tác chuột cơ bản, không tràn khi Windows đổi scale. Đây là ca kiểm tra đề xuất, không phải quyết định nền tảng hoặc chỉ số đã đạt. Thử trên máy thật sau DEC-011, DEC-013. Animation ngắn, không che lời giải; có thể tắt âm và giảm hiệu ứng gây xao nhãng.

## Báo cáo và pilot

Báo cáo phân biệt lần đầu/sau sửa/chưa đạt, số requirement khác nhau, kỹ năng, mốc, thưởng, phiên nội dung và xác nhận có giám sát. Trận gián đoạn không tính thành sai kiến thức hoặc thua. Không tự kết luận gian lận từ tốc độ hoặc đổi tab.

Kế hoạch 4–6 tuần trong v03 là pilot: duyệt đề và lấy mức ban đầu; hướng dẫn; theo dõi nhiệm vụ/nhịp nâng; giao hữu tự nguyện; cuối kỳ làm câu mới độc lập. PM chốt trước các ngưỡng đo hiểu bài, hoàn thành/quay lại, công bằng và số phút giáo viên vận hành. Mẫu nhỏ không có nhóm so sánh chỉ cho phép mô tả thay đổi quan sát, không chứng minh quan hệ nhân quả.

Trước mời học sinh: có nội dung thật được duyệt, thông tin dữ liệu/đồng ý do đơn vị chốt, người hỗ trợ lỗi và quy trình xử lý đề sai/phần thưởng. Không đưa tên thật hoặc số liệu học sinh thật vào fixture, ảnh demo hay repository.
