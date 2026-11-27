# Checklist review (CL-2)

Thứ tự: đọc spec → đọc báo cáo → đọc **toàn bộ** diff → chạy lại kiểm tra → quyết định.

## 1. Phạm vi
- [ ] `git -C <worktree> status` và `git diff dev...` chỉ chứa file trong vùng sở hữu.
- [ ] Không có `Library/`, `Temp/`, build, `.env`, khóa, dữ liệu học sinh thật, gói asset gốc.
- [ ] Không sửa `docs/ai/TASKS.md`, `DECISIONS.md`, `docs/plan/*` (trừ khi task của CL-1).

## 2. Đúng đắn
- [ ] Đáp ứng từng tiêu chí nghiệm thu trong spec (đánh dấu từng mục).
- [ ] Bất biến PROJECT_BRIEF mục 6: học ≠ thắng trận; đếm theo requirement; tiếp viện theo lượt; không tốc độ; không mất tài sản; server là nguồn sự thật; chống trùng; không offline.
- [ ] Trường hợp biên: gửi trùng, mất mạng giữa chừng, số dư 0, đồng hạng, đổi ngày lúc 00:00 UTC+7, câu hết biến thể.
- [ ] Bảo mật: không lộ đáp án ra client, RLS cho bảng mới, không `service_role` phía client.

## 3. Test
- [ ] Chạy lại lệnh trong báo cáo và lệnh chuẩn của tầng ([TESTING](../tech/TESTING.md)); kết quả khớp báo cáo.
- [ ] Test mới kiểm hành vi thật, có ca thất bại; không chỉ lặp tài liệu.

## 4. Chất lượng
- [ ] Theo [CONVENTIONS](../tech/CONVENTIONS.md); không code chết, không TODO vô chủ (TODO phải có mã task).
- [ ] Domain không tham chiếu UnityEngine; không `DateTime.Now`/`System.Random` trong Domain.
- [ ] Đơn giản nhất có thể; không trừu tượng hóa sớm.

## 5. Art/UI
- [ ] Ảnh đính kèm (task UI: 5 độ phân giải theo DoD; task art: 1920×1080 + 1280×720); so với concept và checklist ART_BIBLE / UI_STYLE_GUIDE.
- [ ] Register asset đúng trạng thái; license đã lưu; không sửa `ThirdParty/`.
- [ ] Dung lượng LFS thêm vào hợp lý.

## 6. Quyết định
- **Approve** → commit + PR + merge, ghi một dòng vào báo cáo review.
- **Changes requested** → `docs/ai/reports/T-xxx.review.md`: liệt kê cụ thể, mức độ (chặn/nên sửa/gợi ý), giao lại.
- Sửa nhỏ (typo, format) CL-2 được tự sửa trước khi commit, ghi rõ trong commit message.
