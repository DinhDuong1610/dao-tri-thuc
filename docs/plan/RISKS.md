# Rủi ro

Thang: Xác suất (C/T/Th = Cao/Trung bình/Thấp) × Ảnh hưởng. CL-1 xem lại ở mỗi gate. "Chủ" là người xử lý; "Theo dõi" là người nhắc.

| Mã | Rủi ro | XS | AH | Giảm thiểu | Chủ / Theo dõi |
| --- | --- | --- | --- | --- | --- |
| R-01 | **Đĩa gần đầy** (D: ~16 GB, C: ~7.5 GB ngày 28/11/2026). Dọn dự án cũ chỉ được ~1.2 GB. Mỗi worktree Unity URP có asset ~3–6 GB; Docker/WSL nằm trên C: | C | C | T-001 kiểm kê và PM chọn xóa/dời (mục tiêu D ≥ 25 GB, C ≥ 10 GB); dời cache sang D:; `--code-only` cho task không cần Unity; tối đa 2 worktree Unity (script chặn); không dùng Docker local | PM / CL-1 |
| R-02 | Asset miễn phí không đồng nhất phong cách (lỗi bản cũ) | T | C | Rà soát toàn diện có log; chọn **bộ**; chuẩn hóa material; G1 bằng ảnh cạnh concept; tự làm UI sprite kit | GM-1 / CL-1 |
| R-03 | Quota Git LFS Free (1 GB lưu + 1 GB băng thông/tháng) | C | T | Chỉ commit asset dùng, cắt phần thừa; CI `lfs: false`; worktree code-only bỏ LFS; dừng khi dự kiến > 700 MB (Q-14) | CL-2 |
| R-04 | Supabase Free tạm dừng sau 7 ngày không hoạt động; không backup tự động; DB trực tiếp chỉ IPv6 | C | T | Runbook bật lại; sao lưu qua Session pooler trước/sau buổi; thử khôi phục (T-309) | CL-1 |
| R-05 | Máy phòng máy yếu hoặc độ phân giải lạ | T | C | Đo sớm khi có build (S-05, T-605); ngân sách ART_BIBLE; mức chất lượng thấp; kiểm 5 độ phân giải | CX-3 / CL-2 |
| R-06 | Gian lận kết quả trận (C+ chưa chạy lại toàn bộ sim ở server) | Th | T | Thưởng chiến đấu chỉ 20/100; giám sát lớp; log lệnh + audit sau buổi; phương án A sau pilot | CL-1 |
| R-07 | Xung đột merge scene/prefab/`.meta` giữa agent | C | T | Một chủ mỗi scene/prefab; UXML text; UnityYAMLMerge; `gen-meta.py` + hook | CL-2 |
| R-08 | Agent hết hạn mức / chi phí token tăng | C | T | 3 hồ sơ Codex; worktree giữ trạng thái; spec ngắn đủ ý; Gemini ưu tiên script hơn phiên dài | CL-1 |
| R-09 | Model Gemini `neon` chưa chạy được ở Gemini CLI | T | T | P-26: GM-1 chạy Antigravity tương tác, headless `gemini-2.5-pro`; còn chờ PM đăng nhập lại Gemini CLI | Đóng 09/12: P-31/P-32 |
| R-10 | **PM là điểm nghẽn duy nhất** (câu hỏi, asset, gate, nội dung, tài khoản) | C | C | Gom câu hỏi theo lô, mục tiêu trả lời trong 24 giờ; khuyến nghị kèm mỗi câu; làm tiếp phần không phụ thuộc | CL-1 |
| R-11 | License asset không rõ hoặc đổi sau khi tải | Th | C | Chụp/trích license lúc tải; loại NC/ND/SA/GPL/không rõ (P-14) | GM-1 / CL-1 |
| R-12 | Nội dung đề thật đến muộn hoặc có lỗi đáp án | T | C | T-601 sớm; QA đáp án T-608; chấm lại có lịch sử ở server | PM / CL-1 |
| R-13 | Hiển thị tên thật học sinh với cả lớp | Th | C | Chỉ pilot nội bộ (D-07); chính sách T-703; xóa/ẩn danh T-707 | PM / CL-1 |
| R-14 | Agent vi phạm quy tắc (sửa ngoài vùng, commit, đụng `main`, dùng trình duyệt của PM) | T | C | Sandbox worktree; plugin trình duyệt/máy tắt cho worker; review toàn bộ diff gồm file mới | CL-2 |
| R-15 | **Một reviewer (CL-2) cho 4 worker** | C | T | CL-1 review thay khi hàng chờ > 3; CI chạy tự động | CL-1 |
| R-16 | Mạng trường chặn `*.supabase.co`/443 hoặc chậm | T | C | S-05 sớm ở M1; báo IT trường; hàng đợi gửi lại có idempotency | PM / CX-3 |
| R-17 | Không có quyền cài đặt / antivirus chặn bản build ở phòng máy | T | T | Bản zip chạy không cần cài; thử trên máy trường ở T-606 | PM / CX-3 |
| R-18 | Lịch trường (thi học kỳ I tháng 12–1, Tết 06/02/2027) lệch ước tính 10–12 tuần | C | T | Chốt Q-15 ở G0a; lùi pilot sang sau Tết nếu cần | PM / CL-1 |
| R-19 | Unity batchmode cần license kích hoạt; không chạy được trong sandbox | T | Th | CL-2/CI chạy; Unity Hub đăng nhập sẵn | CL-2 |
| R-20 | Codex Windows sandbox `elevated` cần UAC để chạy setup helper; không ai bấm → lỗi 1223, worker dừng (T-201 hai lần) | C | C | PM bấm "Yes" khi giao việc lần đầu mỗi hồ sơ (A-05); CL-1 không tự bấm, không tự hạ sandbox; dự phòng: CL-1 làm thay | Đóng 09/12: P-31/P-32 |
| R-21 | Worker ghi file qua console cp1252 làm mất dấu tiếng Việt, test vẫn pass | C | T | `PYTHONUTF8` trong `codex-task.sh` (PR #7), quy tắc AGENTS.md, test chặn `?` giữa chữ; reviewer luôn soát chữ | CL-1/CL-2 |
