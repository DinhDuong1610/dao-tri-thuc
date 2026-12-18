# Duyệt trải nghiệm chơi — vòng 1 (CL-1, 19/12/2026)

PM chơi bản Release với server dev và đánh giá: **trải nghiệm quá tệ**. Từ 19/12, CL-1 chịu trách nhiệm duyệt và chỉnh trải nghiệm (D-32). File này là chuẩn bắt buộc cho mọi task UX/gameplay; khác chuẩn phải ghi lý do trong báo cáo.

## 1. Vấn đề PM nêu (đã xác nhận trong code)
| # | Vấn đề | Nguyên nhân |
|---|---|---|
| 1 | Không phóng to/thu nhỏ/di chuyển góc nhìn ở khu vực và trên đảo | Camera trực giao cố định (`IslandScreen.FrameGrid`), không có điều khiển |
| 2 | Quái xuất hiện giữa đường, không từ biển vào | Trận chỉ hiện quái tại điểm spawn của sim; model `PF_Prop_LandingBoat` chưa dùng |
| 3 | Nhãn tên đảo/công trình xấu, luôn hiện, che model | Label UI Toolkit đặt cố định trên mọi model |
| 4 | Phải bấm vào label để chọn | Không raycast vào model |
| 5 | Di chuyển công trình bằng nút mũi tên trên màn hình | Không có kéo-thả bằng chuột |

## 2. Chuẩn điều khiển camera (đảo, khu vực, trận)
- Camera **phối cảnh** (FOV ~35°), góc nghiêng 45–60°, có xoay quanh.
- **Cuộn chuột**: zoom về phía con trỏ; giới hạn gần/xa theo cảnh. **Kéo chuột trái trên nền trống / chuột giữa / WASD-mũi tên**: di chuyển (pan). **Kéo chuột phải / Q-E**: xoay quanh trục đứng. Có giảm chấn (damping), không giật.
- Giới hạn vùng nhìn trong biên cảnh (không lạc ra ngoài biển trống). Nút "Về giữa" (và phím F / nhấp đúp nền) đưa về khung mặc định.
- Khi mở panel bên (xây, sửa), camera chừa chỗ, không bị panel che vùng đang thao tác.
- Trận: cho zoom/pan/xoay cả khi bố trí và khi đang đánh; mặc định nhìn thấy cả đường quái + bến đổ bộ.
- Tôn trọng "Giảm hiệu ứng chuyển động" (không rung camera, giảm damping).

## 3. Chọn và bố trí bằng chuột (đảo của em)
- **Di chuột qua model** → viền sáng (outline/rim) + con trỏ tay; **nhấp model** → chọn, hiện **thẻ thao tác nổi gần model** (Nâng cấp, Di chuyển, Xoay, Cất kho, Sửa) — không còn danh sách nút cố định.
- **Kéo thả**: nhấn giữ model đã chọn (hoặc "Di chuyển") → bóng mờ model đi theo chuột, bám ô lưới; dưới chân hiện ô xanh (hợp lệ) / đỏ (không hợp lệ, có lý do ngắn); **R hoặc chuột phải** xoay 90°; thả để xác nhận (gửi lệnh server); **Esc** hủy, model trở về chỗ cũ.
- **Xây mới**: chọn thẻ trong menu xây → bóng mờ đi theo chuột ngay, đặt bằng nhấp. Lưới chỉ hiện khi đang đặt/kéo.
- Bỏ hẳn các nút mũi tên di chuyển trên màn hình (giữ phím mũi tên như phương án bàn phím phụ).

## 4. Nhãn và thông tin
- **Không** nhãn thường trực trên công trình. Di chuột/chọn → **tooltip kiểu thẻ** (chân dung nhỏ, tên, cấp, máu/trạng thái) bám model, đúng style guide.
- Đảo ở khu vực: **bảng tên dạng ruy băng/biển gỗ** dưới đảo (tên, hạng, cấp đảo), co theo zoom, ẩn khi quá xa; đảo của em có cờ + viền nổi bật. Di chuột đảo → nổi lên nhẹ + thẻ tóm tắt; nhấp → vào thăm (hoặc vào đảo mình).
- Trạng thái hư/đổ nát thể hiện bằng model/VFX (khói, vết nứt) thay vì chữ.

## 5. Trận: quái đổ bộ từ biển
- Mỗi đợt: **thuyền đổ bộ** (`PF_Prop_LandingBoat`) chạy từ ngoài biển vào bến gần điểm đầu đường quái, cập bờ, quái **bước xuống** rồi vào đường; thuyền quay ra. Quái bay (dơi) bay từ biển vào.
- **Không đổi sim**: thuyền là hiển thị; thời điểm quái chạm bờ khớp tick spawn của sim (chạy trước "pre-roll" theo lịch spawn đã biết). Replay/hash không đổi.
- Âm thanh/sóng nước khi cập bờ; tôn trọng giảm chuyển động.

## 6. Cảm giác (juice) tối thiểu
- Xây/nâng: model "nảy" lên + bụi; tiền trừ bay về HUD. Sửa: khói tan. Chọn/thả: âm click. Thắng/thua đợt: hiệu ứng rõ.

## 7. Cách CL-1 duyệt
Mỗi task phải có: ảnh 1920×1080 các trạng thái (hover, chọn, kéo hợp lệ/không hợp lệ, zoom gần/xa, khu vực), **video ngắn hoặc chuỗi ảnh** cho thao tác kéo/camera/thuyền, test EditMode cho logic (snap, hợp lệ, giới hạn camera). CL-1 tự chơi bản build trước khi merge.

## 8. Vòng 2 — rà ảnh toàn bộ màn (subagent CL-1, 19/12), việc tiếp theo
**P1**
1. **Kết quả sai cảm xúc**: thua vẫn "HOÀN THÀNH NHIỆM VỤ!", "Nhà chính đã thất thủ" màu xanh. → Tiêu đề/màu theo kết quả (thắng: vàng/xanh; thua: cam, câu động viên + việc nên làm tiếp).
2. **Khung câu hỏi**: ô trả lời ngắn không placeholder/nhãn/tự focus; 60% panel trống; nút Nộp tắt không lý do; gợi ý chân panel lạc đề. → placeholder "Gõ kết quả, ví dụ 6", tự focus, Enter nộp, code có số dòng + tô màu cú pháp, phản hồi đúng/sai rõ (âm thanh, ⚡ bay về HUD), chân panel "Đúng: +3 ⚡".
3. **Bố trí khó hiểu**: bệ là nút chữ "Bệ 1–5" không gắn bản đồ. → chọn thẻ tháp → bệ trống trên bản đồ phát sáng + số, nhấp bệ để đặt; 3 bước gợi ý trận đầu; thẻ thiếu ⚡ xám.
4. **Trận khó đọc**: thiếu thanh máu quái/tháp, thiếu "Quái a/b", Nhà chính bị đánh không có phản hồi. → thanh máu, HUD "Đợt 2/3 · Quái 7/12", Nhà chính nháy đỏ + số trừ bay, banner bắt đầu/kết thúc đợt.
5. **Đảo không gợi ý bước tiếp**: → badge số nhiệm vụ, nút Nhiệm vụ nhấp nháy khi có việc, mục tiêu gần ("Xây Thư viện: còn thiếu 55"); khu vực khi mọi người 0 điểm: "Chưa ai ghi điểm — làm nhiệm vụ để dẫn đầu!".
**P2**: 6. Thưởng: làm tối nền, icon thật, vật liệu bay về kho, Preview ghi số thưởng. 7. PNL-BUILD: không báo lỗi trước khi thao tác, bỏ ký tự "←→↑↓", lưới thẻ ảnh lớn gọn. 8. HUD thống nhất ba màn; trận chỉ Đợt · Nhà chính · ⚡, tiêu đề là tên đảo. 9. Bảng sửa: bỏ thanh cuộn thừa, dòng tổng đè viền, nút "Sửa ngay" ở Result. 10. Contest chưa mở: "Mở lúc 14:00", trạng thái rỗng, công thức điểm thành 4 dòng icon. 11. Nhiệm vụ/Preview: làm mờ nền, thẻ có hạn + tiến độ "Đạt 6/8".
**P3**: 12. Thống nhất tên gọi (Cung thủ, Cận vệ, Tháp nỏ, Nhà chính). 13. Visit: trạng thái rỗng huy hiệu, nút khen. 14. Login/Region có nền cảnh đảo. 15. Tutorial bước 3 xuống dòng xấu.

Phân task: T-433 (P1-1, P1-2, P2-6, P2-11 — câu hỏi, kết quả, thưởng, nhiệm vụ), T-434 (P1-3, P1-4, P2-8 — bố trí và trận; sau T-431/T-432 vì cùng phần trận), T-435 (P1-5, P2-7, P2-9, P2-10, P3 — đảo, contest, tên gọi; sau T-430).
