# Luật và trạng thái game

Nguồn: v03 mục 2–17, cập nhật 11/11/2026 theo DEC-031…DEC-036, trừ các điểm làm rõ được đánh dấu đề xuất trong [sổ quyết định](decisions.md). Tham số của bộ thử nằm tại [cấu hình mẫu](fixtures/prototype-config.json); không coi là trị số đã cân bằng.

## Từ vựng và định danh

`regionId`: khu vực của một lớp (1 lớp ↔ 1 khu vực trong bản thử); `contestId`: contest đặc biệt; `courseId`: khóa; `milestoneId`: mốc; `missionId`: nhiệm vụ nội dung; `assignmentId`: lần giao đóng băng nội dung; `requirementId`: yêu cầu kiến thức; `questionVersionId`: câu theo phiên bản; `attemptId`: lượt PvE; `rewardScopeId`: phạm vi quyền thưởng lâu dài đề xuất DEC-017. Quân, nhà và biến thể art dùng ID riêng, không dùng tên hiển thị làm khóa dữ liệu.

Một yêu cầu có thể có câu gốc và nhiều biến thể. Đếm yêu cầu đạt, không đếm số câu đúng. Báo cáo giữ lần đúng đầu hoặc sau sửa; tổng tiến độ không xóa vì chơi lại. Lần giao khác có thể có theo dõi riêng nhưng không tự có quyền nhận lại vật liệu cho cùng nguồn thưởng.

## Khu vực lớp

Mỗi lớp là một khu vực; mỗi học sinh trong lớp có đúng một đảo ở vị trí cố định trên bản đồ khu vực (DEC-031). Học sinh thấy mọi đảo cùng khu vực, không thấy khu vực lớp khác. Thông tin công khai trong khu vực: tên thật và tên đảo, hình đảo và cấp công trình, hạng và điểm xây dựng, số contest/nhiệm vụ đã hoàn thành, huy hiệu, trạng thái online, hoạt động gần đây (DEC-032). Không công khai đáp án, kết quả từng câu hay báo cáo kỹ năng; những thứ đó chỉ giáo viên xem.

Ghé thăm đảo bạn chỉ xem: không xây, không di chuyển, không lấy hay tặng tài nguyên. Tương tác trực tiếp duy nhất là thách đấu PvP khi cả hai online (mục PvP).

Hoạt động khu vực là sự kiện máy chủ phát sau commit: hoàn thành nhiệm vụ/contest, xây/nâng, nhận huy hiệu, vào khu vực, vượt hạng. Client không tự tạo hoạt động; thông báo "vượt hạng em" chỉ dựa trên xếp hạng máy chủ.

**Điểm xây dựng** = tổng vật liệu đã chi cho công trình còn sở hữu (kể cả đồ đang cất), không tính nhà khởi đầu. Đồng điểm đồng hạng, liệt kê theo tên. Bảng chính của khu vực xếp theo điểm này (DEC-035).

## Nhiệm vụ thường, contest đặc biệt và luyện tập

**Nhiệm vụ thường:** giáo viên giao bộ đề cho lớp, có hạn chót; luật học/PvE/thưởng như các mục dưới (thưởng một lần khi đạt điều kiện).

**Contest đặc biệt** (DEC-032, DEC-035, DEC-036):

```text
Draft → Scheduled (giáo viên đặt thời lượng) → Open (giáo viên bấm mở) → Closed (giáo viên đóng hoặc hết giờ máy chủ) → Finalized (chốt bảng, phát thưởng)
```

- Chỉ máy chủ giữ đồng hồ; lượt đang làm khi contest đóng được khóa ở trạng thái đã xác nhận cuối cùng.
- Mỗi học sinh một lượt tính điểm trong contest; điểm = 10 × yêu cầu đạt ngay + 6 × đạt sau sửa + máu Nhà chính còn lại + 20 nếu thắng (DEC-036). Không dùng thời gian hay tốc độ. Chiến đấu trong contest dùng chỉ số chuẩn hóa, không cộng Xưởng (DEC-036).
- Đồng điểm đồng hạng. Hoàn thành (đạt ngưỡng học) nhận thưởng cơ bản như nhiệm vụ thường; top 3 thêm 30/20/10 vật liệu và huy hiệu vàng/bạc/đồng. Khi đồng hạng trong top 3, mỗi người cùng hạng nhận thưởng của hạng đó.
- Vắng mặt: sau khi đóng, contest chuyển thành nhiệm vụ thường cho em chưa làm; nhận thưởng hoàn thành cơ bản, không vào bảng contest, không nhận thưởng hạng.
- Thưởng hạng ghi một lần với khóa `(studentId, contestId, "rank")` khi Finalized.

**Luyện tập** (DEC-034): làm lại nhiệm vụ/contest đã đạt bằng câu biến thể. Mỗi lượt đạt ngưỡng học được 10 vật liệu, tối đa 30 mỗi học sinh mỗi ngày theo ngày máy chủ (múi giờ lớp). Khóa `(studentId, serviceDay, practiceSlot)`. Thưởng lần đầu gắn với bộ đề: giao lại hay đổi lớp không nhận lại (DEC-017).

**Phiên chơi:** chỉ trên lớp, 20–30 phút (DEC-035). Mất mạng thì tạm dừng mọi thao tác ghi, hiển thị đang kết nối lại; câu đã nộp và đợt đã xác nhận được giữ; không cho làm bài offline.

## Học và chấm

Ba kiểu chấm xác định: chọn đúng một optionId; boolean; short answer dùng danh sách đáp án hợp lệ/quy tắc cấu hình được duyệt. Không thực thi chuỗi học sinh nộp như Python hay biểu thức tùy ý. Không mặc định bỏ phân biệt hoa/thường hoặc khoảng trắng với nội dung nhạy ngữ nghĩa.

Nhóm câu chạy `Question → SubmitPending → Feedback → EquivalentQuestion hoặc NextRequirement → GroupComplete`. Không chuyển sang câu khác khi chưa biết kết quả thao tác đang chờ. Sai mở giải thích rồi một biến thể trong cấu hình mẫu. Sai tiếp vẫn được đi tiếp và ôn sau; không mắc kẹt vòng lặp. Đáp án đã lộ không dùng làm bằng chứng xác nhận hiểu bài.

Ngưỡng hoàn thành = số requirementId khác nhau đạt tối thiểu **và** mọi yêu cầu trọng tâm bắt buộc đã đạt. Cùng yêu cầu chỉ cấp tiếp viện một lần trong attempt; câu mới ở attempt mới có thể cấp lại tiếp viện nhưng không cấp lại vật liệu lâu dài.

## PvE

Luồng cơ sở:

```text
RegionMap ↔ Island → MissionPreview → Preparing
Preparing → Questions → Feedback → Deploying → WaveRunning
WaveRunning → WaveComplete → Questions (nhóm tiếp)
WaveRunning → CombatLost → ReviewAvailable
WaveComplete (đợt cuối) → CombatWon → ReviewAvailable
ReviewAvailable → Result → Island
```

Đây là các trạng thái logic; UI Feedback có thể là trạng thái con. Chỉ `WaveRunning` chạy mô phỏng quái; câu hỏi và triển khai tạm dừng chiến đấu. Tám yêu cầu mẫu chia 3/3/2 trước ba đợt. Giữ thưởng học ngay khi đạt điều kiện, không đợi thắng cuối trận. Sau thua vẫn được làm phần ôn để hoàn thiện yêu cầu còn thiếu.

Một tuyến waypoint cố định và ô triển khai; không chặn đường. Quân tự ưu tiên quái có tiến độ trên đường lớn nhất, sau đó khoảng cách gần quân nhất; nếu vẫn bằng, đề xuất ID sinh quái ổn định để tái hiện mô phỏng. Xạ thủ đánh đơn, pháo đánh vùng, băng làm chậm hữu hạn. Chi tiết cộng dồn chậm, phạm vi pháo và trị số quân phải cấu hình và thử trước nghiệm thu combat, không tự coi asset model đã định nghĩa luật.

Quái đến mục tiêu gây mất máu theo loại rồi rời trận. Mục tiêu hết máu: thua. Hết quái và đợt cuối: thắng sau xác nhận máy chủ. Gửi lệnh triển khai kiểm tra ô, loại quân, điểm và trạng thái trận. Không được mua thêm trong WaveRunning theo thiết kế cơ sở; nếu muốn cho phép phải ghi quyết định mới.

### Lượt mới và khôi phục

Lượt mới chụp cấu hình nhiệm vụ, cấp nâng lâu dài, seed và thông số khởi đầu; không lấy thay đổi làng xảy ra sau đó. Khôi phục giữ cùng attempt và snapshot. Lưu sau câu xác nhận, đầu/cuối đợt. Mất kết nối trong đợt: dừng thao tác xác nhận; khôi phục checkpoint chiến đấu gần nhất. Không khôi phục từ trạng thái tự khai của client.

Checkpoint chứa máu mục tiêu, đợt, quân/ô/cấp tạm, tiếp viện và con trỏ sự kiện. Phát lại các sự kiện đã xác nhận sau checkpoint **đúng một lần** để giữ kết quả câu và số dư. Chi tiết server mô phỏng/kiểm chứng ở [kiến trúc](architecture.md), DEC-021. Không tự cộng tiếp viện lại khi UI dựng lại câu đã chấm.

## Kinh tế và phần thưởng

Ba loại độc lập: tiếp viện theo attempt; vật liệu lâu dài; ngân sách chọn quân PvP không tiêu hao tài sản. Mở bản thiết kế là quyền xây/nâng; vẫn phải có vật liệu để chi.

Bộ mẫu: ngưỡng 6/8, mỗi yêu cầu đạt cấp 2 tiếp viện, thưởng học 80 vật liệu, thưởng chiến đấu 20. Đúng năm rồi sửa đúng một = đạt sáu. Đạt sáu nhưng thua vẫn giữ 80. Chơi lại thắng nhận thêm 20. Thắng với năm yêu cầu chỉ nhận 20; mốc chưa hoàn thành. Nhận đủ rồi chơi lại không sinh thêm thưởng lần đầu; chỉ còn thưởng luyện tập có trần (DEC-034).

Khóa quyền thưởng: `(studentId, rewardScopeId, conditionId)` với điều kiện học/chiến đấu riêng; `rewardScopeId` gắn với bộ đề (DEC-017, PM-confirmed); attemptId không nằm trong khóa lâu dài. Khóa tiếp viện: `(attemptId, requirementId)`. Lưu giao dịch và đánh dấu điều kiện trong cùng transaction. Giao lại bộ đề hay đổi lớp không cấp lại thưởng lần đầu.

Nguồn vật liệu khác (đều ghi sổ một lần theo khóa riêng): thưởng hạng contest 30/20/10; luyện tập 10/lượt, trần 30/ngày; PvP thắng 10, hòa/thua 3, trần 30/tuần.

Sửa đáp án đã có lượt làm: phiên bản cũ bất biến, tạo revision và tác vụ chấm lại theo phạm vi, giữ cả lịch sử gốc và kết quả điều chỉnh. Cấp bù thiếu, ngăn trùng; không tự lấy lại nhà đã xây do lỗi ra đề. Cách xử lý tiền thừa khác cần PM quyết định, không tạo số dư âm.

## Đảo, xây và nâng

Một khu đất cố định. Khởi đầu có nhà chính, doanh trại, kho, xạ thủ và định mức triển khai đủ chơi màn đầu, không bắt trả tiền trước. Loại/diện tích ô nhà độc lập với bệ quân. Không đặt ngoài đảo, trùng nhà, trên đường hoặc ô quân. Mục tiêu bảo vệ, đường/cổng quái cố định.

Xây: `Catalog → Preview → Valid/Invalid → ConfirmPending → Committed hoặc Rejected`. Hủy preview miễn phí. Trước xác nhận hiển thị điều kiện, chi phí và số dư sau giao dịch. Server kiểm tra unlock, phiên bản làng, vị trí, giới hạn số nhà và số dư, rồi ghi nhà/trừ tiền nguyên tử. Giới hạn số nhà theo loại cần cấu hình khi dựng làng; không suy từ số model asset.

Nâng chủ động, hoàn thành ngay sau xác nhận, xem tác dụng PvE cụ thể. Cấp nhà chính giới hạn cấp nâng; doanh trại mở quân; xưởng nâng thông số (trừ contest đặc biệt, DEC-036). Đồ trang trí và công trình uy tín không cộng sức mạnh. Danh mục mở rộng cho bản thử (DEC-036): Nhà chính cấp 3/4, Xưởng cấp 3, Doanh trại và Kho cấp 2/3, Bến thuyền, Tháp canh, Thùng hàng; giá và giới hạn ở sổ quyết định. Nâng trong lúc có trận chỉ áp dụng attempt mới, không tác động bản khôi phục.

Di chuyển dùng bản xem trước, chỉ lưu cả bố trí khi bấm Lưu; hủy về bố trí đã lưu, miễn phí, giữ cấp. Không xóa nhà thiết yếu. Đồ phụ có thể cất và đặt lại không mua lần nữa; cất không hoàn tiền. Bố trí ưu tiên chỉ là gợi ý triển khai, không tự tạo quân miễn phí hoặc giữ tiếp viện/cấp tạm sau trận.

## PvP

Chỉ thách đấu bạn cùng khu vực đang online (DEC-032).

`Invitation → Accepted → Preparing → TeamLocked → ActionSelection → ActionLocked → Question → SubmissionLocked → Resolving → RoundResult → NextRound hoặc Finished`. Lời mời chưa được đồng ý không tạo trận. Một bên offline trước trận có thể nhận lời mời sau nhưng không tự bị tính thua. Hàng trước/sau chỉ trình bày trong 0.1.

Bộ mẫu: 3 robot khác nhau, tổng chi phí ≤10, 100 máu/đội, tối đa 5 lượt. Danh sách quân cùng dùng, kể cả chưa mở trên đảo. Tổng thông số robot tạo sức tấn công/chặn/hồi. Đội không có hồi phục không được chọn Heal. Khóa đội hình suốt trận; mỗi lượt khóa kín hành động trước nhận câu. Cặp câu cùng kỹ năng/trình độ/độ khó được duyệt; chưa có cặp thì không mở trận tính thưởng.

Đúng kích hoạt hành động; sai/timeout không kích hoạt và có chặn cơ bản 4. Theo DEC-018 (PM-confirmed): đúng Attack/Heal không có chặn cơ bản, đúng Defend dùng tổng chặn. Phản đòn 8 chỉ khi Defend đúng và đối phương Attack đúng; không phản đòn dây chuyền. Câu sai được ôn sau, không đổi hành động/kết quả của lượt đã xử lý.

Giải quyết đồng thời từ snapshot đầu lượt:

1. Áp dụng Heal đúng, giới hạn máu tối đa.
2. Tạo sát thương Attack đúng, chặn theo trạng thái đối phương, kết quả không âm.
3. Áp dụng sát thương và phản đòn đồng thời, clamp máu tối thiểu 0.
4. Cùng hết máu: hòa; một hết: thua; hết lượt mà chưa hết máu: so máu còn, bằng thì hòa.

Đội Hộ vệ/Xạ thủ/Y sĩ: 24 công, 20 chặn, 16 hồi. A đánh đúng/B thủ đúng: B mất 4, A mất 8. Cùng đánh đúng: mỗi bên mất 24. Đây là ví dụ theo bảng mẫu, không có cộng điểm từ tốc độ nộp.

Mất mạng: server giữ lựa chọn kín đã khóa, cùng match/round khi kết nối lại; không sửa đáp án đã nộp. Đồng hồ lượt tạm dừng tại máy chủ khi một bên mất kết nối và giữ thời gian còn lại (DEC-019). Quá grace 60 giây: Interrupted, không thưởng thắng/xếp hạng, giữ kết quả học đã xác nhận. Đề có đáp án lỗi: hủy trận, không thưởng, không phạt, không tính xếp hạng (DEC-020).

Thưởng (DEC-035): hoàn tất trận thắng 10 vật liệu, hòa hoặc thua 3; thua không mất gì. Trần 30 vật liệu/tuần mỗi học sinh; tối đa 2 trận có thưởng cùng một cặp mỗi tuần (A/B và B/A là cùng cặp); trận Interrupted hoặc bị hủy không thưởng. Tuần tính theo múi giờ lớp tại máy chủ; mọi điều kiện thưởng ghi giao dịch một lần. (Thay mẫu v03: 5 + 2, tối đa 3 trận/cặp.) Chặn mời lặp, từ chối được, chỉ biểu cảm mẫu, không chat tự do.
