# Phạm vi và yêu cầu sản phẩm

Trạng thái: đặc tả cơ sở 0.1-draft từ v03 và chỉ dẫn PM; cập nhật 11/11/2026 theo DEC-031…DEC-035 (khu vực lớp, contest, xếp hạng, bản thử một lớp). Phân loại quyết định ở [sổ quyết định](decisions.md); luật chi tiết ở [luật game](game-rules.md). Mã yêu cầu dưới đây là nguồn dùng cho backlog và nghiệm thu.

## Mục tiêu và người dùng

Học sinh ôn kiến thức đã học bằng câu hỏi có phản hồi, dùng thành quả để phát triển đảo. Giáo viên nhận ra kỹ năng còn yếu và giảm theo dõi thủ công. Mức hiểu bài được đánh giá bằng câu mới phù hợp, không bằng cấp đảo hoặc trận thắng.

**Bản chất trò chơi (DEC-031, PM-confirmed):** mỗi lớp là một **khu vực trong đại dương**, mỗi học sinh làm chủ **một đảo** trong khu vực đó. Giáo viên giao nhiệm vụ và **contest** cho cả lớp; học sinh làm bài để tích lũy vật liệu, xây công trình và chiến đấu. Game **online**: học sinh thấy bản đồ khu vực, đảo mình và đảo các bạn, hoạt động của nhau và bảng xếp hạng; sự so sánh này thúc đẩy làm nhiều bài và xây nhiều hơn. Tương tác trực tiếp giữa hai đảo chỉ qua thách đấu trả lời câu khi cả hai online; không cướp, phá hay chuyển tài sản.

**Bản thử đầu (DEC-011…DEC-015, DEC-035):** Tin học (Python) THCS, một lớp khoảng 10 học sinh, phòng máy Windows mạng ổn, mỗi buổi 20–30 phút trong tiết, chỉ chơi trên lớp; giáo viên lớp soạn đề, PM duyệt; giai đoạn nội bộ do PM chịu trách nhiệm dữ liệu.

Học sinh trong lớp chỉ truy cập nội dung riêng sau phê duyệt. Học sinh độc lập có lộ trình chung được duyệt, không cần mã lớp để chơi đầy đủ phần cơ bản — **không có trong bản thử** (DEC-035). Giáo viên quản lý lớp được phân quyền; quản trị/nội dung duyệt lộ trình chung và hỗ trợ tài khoản.

## Danh sách yêu cầu

| Mã | Hành vi cần có trong 0.1 | Nguồn |
| --- | --- | --- |
| REQ-001 | Học sinh dùng game Unity **bản Windows cài đặt**; web dành cho giáo viên; dữ liệu chung qua máy chủ online (dịch vụ có gói miễn phí). | PM, DEC-002, DEC-011, DEC-014 |
| REQ-002 | Vai trò và quyền: bản thử dùng **tài khoản do giáo viên cấp** (tên đăng nhập + mật khẩu/PIN, không email); yêu cầu vào lớp cần duyệt khi mở tự đăng ký; giáo viên chỉ thao tác lớp có quyền; học sinh chỉ đọc dữ liệu cá nhân và dữ liệu khu vực được phép (REQ-021). | v03 mục 1, 3, 17; DEC-014 |
| REQ-003 | Khóa học → mốc → lần giao nhiệm vụ; giao cho lớp/nhóm/cá nhân, điều kiện mở, hạn và gia hạn; có lộ trình độc lập. | v03 mục 2–3 |
| REQ-004 | Ba dạng câu: một đáp án, đúng/sai, ngắn có quy tắc chấm xác định; có lời giải và phiên bản. | v03 mục 4 |
| REQ-005 | Đếm mã yêu cầu kiến thức khác nhau; phân biệt đúng đầu/sau sửa/chưa đạt; biến thể kiểm tra lại sau sai, không lặp vô hạn. | v03 mục 4, 6 |
| REQ-006 | Một màn PvE mẫu, một tuyến, ô quân cố định, ba quân và ba đợt; câu hỏi trước mỗi đợt; quân tự đánh. | v03 mục 5–6, 18 |
| REQ-007 | Tiếp viện khởi đầu và tiếp viện từ yêu cầu đạt chỉ dùng trong lượt; giữ riêng nâng lâu dài và nâng trong trận. | v03 mục 6–7 |
| REQ-008 | Thưởng học và chiến đấu độc lập; chơi lại không nhận lại vật liệu của cùng điều kiện; không phạt mất tài sản khi sai/thua. | v03 mục 7 |
| REQ-009 | **Mỗi học sinh một đảo cố định trong khu vực lớp**; nhà chính, doanh trại, kho khởi đầu và xạ thủ; xây/nâng/di chuyển hợp lệ, xem trước chi phí, cất đồ phụ; danh mục công trình đủ mục tiêu cho 4–6 tuần thử (DEC-036). | v03 mục 8–10; DEC-031, DEC-035 |
| REQ-010 | Vật liệu là số dư lâu dài có sổ giao dịch; xây/nâng và trừ tiền nguyên tử; không âm, không thao tác trùng. | v03 mục 7, 11, 17 |
| REQ-011 | PvP mời/đồng ý với người cùng online; chọn quân trong ngân sách chuẩn hóa, khóa đội hình; một máu đội chung. | v03 mục 12, 14 |
| REQ-012 | PvP chọn kín hành động rồi câu riêng tương đương, giải quyết đồng thời; tối đa số lượt cấu hình; hòa và thua xác định. | v03 mục 13–15 |
| REQ-013 | Khôi phục PvE ở checkpoint và giữ câu đã xác nhận; PvP kết nối lại cùng lượt, hết thời gian ghi gián đoạn. | v03 mục 15, 17 |
| REQ-014 | Thưởng PvP nhỏ: thắng 10, hòa/thua 3 vật liệu; trần 30/tuần; tối đa 2 trận có thưởng cùng cặp/tuần; thua không mất gì; không bắt buộc PvP để hoàn thành học hoặc xây cơ bản. | v03 mục 16; DEC-035 |
| REQ-015 | Web: soạn/duyệt/xem thử/giao đề, đủ câu biến thể, bản giao đóng băng cấu hình; sửa đáp án có lịch sử và chấm lại có phạm vi. | v03 mục 3–4 |
| REQ-016 | Báo cáo cho giáo viên: kết quả từng em theo yêu cầu (đúng đầu/sau sửa/chưa đạt), yêu cầu lớp hay sai nhất, trạng thái mốc, thưởng, bảng xếp hạng contest, xác nhận tại lớp, xuất Excel/CSV. Kết quả từng câu và báo cáo kỹ năng chỉ giáo viên xem; **bạn học thấy bảng xếp hạng với tên thật, hạng và điểm** (REQ-023) trong giai đoạn nội bộ. | v03 mục 17–20; DEC-032, DEC-035 |
| REQ-017 | UI tiếng Việt rõ, nút dễ bấm, giải thích dễ đọc; không dùng tốc độ bấm tăng sức mạnh; âm thanh tắt được. | v03 mục 1, 5–6 |
| REQ-018 | Chỉ dùng asset miễn phí có nguồn/license rõ; kiểm tra nhập Unity và ghi nhận thay đổi. | PM, DEC-003 |
| REQ-019 | Lưu dữ liệu có phân quyền, giảm thông tin cá nhân, quy trình sửa/xóa và chính sách được đơn vị chốt trước thử trẻ em. | v03 mục 17 |
| REQ-020 | Thử lớp có đo trước/sau bằng câu mới, hoàn thành/quay lại, công sức giáo viên và sự cố; 4–6 tuần là thời gian pilot đề xuất. | v03 mục 19–21 |
| REQ-021 | **Khu vực lớp:** mỗi lớp một khu vực; bản đồ hiện mọi đảo của lớp (không lớp khác), tên, hạng, trạng thái online; ghé thăm đảo bạn chỉ xem; hoạt động của các bạn (hoàn thành contest, xây/nâng, vào khu vực, vượt hạng) cập nhật gần thời gian thực khi online. | DEC-031, DEC-032 |
| REQ-022 | **Contest đặc biệt:** giáo viên mở/đóng tay trên web với thời lượng đặt trước, máy chủ giữ đồng hồ; điểm contest từ kết quả học + chiến đấu, không dùng thời gian/tốc độ; đồng điểm đồng hạng; hoàn thành nhận thưởng cơ bản, top 3 thêm 30/20/10 vật liệu và huy hiệu; vắng mặt làm bù như nhiệm vụ thường, không vào bảng contest. | DEC-032, DEC-035 |
| REQ-023 | **Bảng xếp hạng khu vực** theo điểm xây dựng (tổng vật liệu đã đầu tư vào công trình) và bảng từng contest; hiển thị tên thật, hạng, điểm cho cả lớp trong giai đoạn nội bộ. | DEC-032, DEC-033, DEC-035 |
| REQ-024 | **Thưởng luyện tập:** làm lại nhiệm vụ đã đạt bằng câu biến thể, mỗi lượt đạt ngưỡng 10 vật liệu, tối đa 30/ngày/học sinh theo ngày máy chủ; thưởng lần đầu gắn với bộ đề, giao lại/đổi lớp không nhận lại. | DEC-017, DEC-034 |

## Phạm vi từng mức

**Cảnh kiểm chứng asset:** chưa phải game; chứng minh hình ảnh, rig, UI tiếng Việt và hiệu năng sơ bộ. **Prototype vòng chơi:** có thể dùng development mock, không tuyên bố dữ liệu thật hoặc an toàn lớp học. **Bản 0.1:** bao gồm quản lý học, PvE, đảo, kinh tế, PvP cơ bản, khôi phục và báo cáo; phải qua nghiệm thu tích hợp trước pilot.

**Bản thử một lớp:** REQ-001…REQ-024 trong phạm vi một lớp ~10 học sinh, web giáo viên tối thiểu (tạo lớp/khu vực, cấp tài khoản, giao nhiệm vụ/contest từ bộ đề nhập file, mở/đóng contest, báo cáo và xuất file); soạn/duyệt câu trên web và chấm lại có giao diện có thể làm sau, đề duyệt ngoài web. Thứ tự: nối online thật trước, rồi contest và PvP (DEC-032).

Không tự cắt PvP khỏi bản 0.1; có thể triển khai sau PvE theo phụ thuộc. Ngày 11/11/2026 PM **tạm hoãn Thách đấu** trong phiên bản hiện tại và ưu tiên làm lại art/UI theo concept (DEC-037, TASK-019). Nếu PM muốn thử lớp trước PvP, ghi thay đổi phạm vi rõ ràng và tiêu chí pilot tương ứng.

## Ngoài phạm vi 0.1

Trình chạy/chấm chương trình Python/Scratch; robot lập trình bằng mã; chat tự do; mua bán/chuyển/tặng vật liệu; thanh toán; bang hội; mùa xếp hạng toàn trường hoặc giữa nhiều lớp; nhiều đảo cho một học sinh; cướp/phá tài sản; tấn công căn cứ offline; WebGL/điện thoại; chơi ngoài phòng máy trong bản thử; học sinh tự học ngoài lớp trong bản thử; làm bài khi offline; nhiều tuyến; boss đặc biệt; máu riêng từng robot và hiệu ứng hàng trước/sau. Chưa có thu hoạch theo giờ, nâng nhà chờ nhiều giờ hoặc phạt bỏ đăng nhập.

## Giới hạn và đầu vào

Nội dung giáo dục thật do PM/giáo viên duyệt. Dev được tạo fixture tổng hợp để thử, phải gắn nhãn. Hiệu năng mục tiêu, nền tảng, tải đồng thời và backend chưa được chốt; dùng [kế hoạch](delivery-plan.md) để đặt đúng cổng phụ thuộc. Chưa thể ước tính lịch/chi phí toàn sản phẩm khi thiếu đầu vào này.
