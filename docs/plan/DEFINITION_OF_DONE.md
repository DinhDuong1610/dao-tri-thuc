# Definition of Done

Một task chỉ Done khi **mọi** mục áp dụng dưới đây đều đúng và CL-2 (hoặc CL-1) đã kiểm lại.

## Mọi task
- [ ] Đúng phạm vi spec; không sửa file ngoài vùng sở hữu (hoặc có lý do ghi trong báo cáo).
- [ ] Báo cáo `docs/ai/reports/T-xxx.md` đủ mục: đã làm, file đổi, lệnh kiểm tra + kết quả, giới hạn, câu hỏi.
- [ ] Không bí mật, không dữ liệu học sinh thật, không file sinh tự động trong diff.
- [ ] Tài liệu bị ảnh hưởng đã cập nhật (DECISIONS chỉ CL-1 sửa).
- [ ] Commit theo chuẩn, PR vào `dev`, merge squash, worktree + nhánh đã xóa; CL-1 cập nhật TASKS trong ngày.
- [ ] Hook pre-commit qua; CI xanh trên PR.
- [ ] Giao diện không có nhãn mock/"Sắp có"/mã task/nút kiểm thử (D-20, P-15).

## Code C# / backend / web
- [ ] Test mới cho hành vi mới; toàn bộ test của tầng liên quan xanh (reviewer chạy lại).
- [ ] `dotnet format` / ESLint sạch; Unity compile không cảnh báo mới từ code dự án.
- [ ] Bất biến PROJECT_BRIEF mục 6 không bị vi phạm (đặc biệt: server là nguồn sự thật, chống trùng).
- [ ] Lỗi và trạng thái mạng được xử lý (không treo, không báo thành công giả).

## Asset / art
- [ ] Register cập nhật: nguồn, license, bản chụp license, trạng thái đúng thực tế.
- [ ] Không sửa file trong `ThirdParty/`; thay đổi nằm ở variant/material dự án.
- [ ] Qua checklist nhất quán phong cách của ART_BIBLE; ảnh chụp trong Unity đính kèm.
- [ ] Trong ngân sách poly/texture; dung lượng LFS thêm vào được ghi trong báo cáo; tổng repo dự kiến ≤ 700 MB (Q-14).
- [ ] File mới dưới `unity/Assets` có `.meta` commit cùng.

## UI
- [ ] Đúng token/component của UI_STYLE_GUIDE; tên phần tử theo hợp đồng UI.
- [ ] Ảnh 1920×1080, 1366×768, 1440×900, 1280×1024, 1280×720; tiếng Việt đủ dấu, không tràn chữ; `UiContractTests` pass.
- [ ] Đủ trạng thái trong UX_SPEC (đang tải, lỗi, mất mạng, chờ xác nhận, thành công).
- [ ] Phản hồi không chỉ dựa vào màu.

## Mốc (milestone)
- [ ] Mọi task của mốc Done hoặc được dời có ghi lý do.
- [ ] Demo cho PM (ảnh/video/build); ROADMAP và RISKS cập nhật; bài học ghi vào RETRO.
