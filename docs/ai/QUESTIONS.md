# Câu hỏi chờ PM

CL-1 gom từ báo cáo và rà soát. Trả lời ngắn trong chat là đủ (ví dụ "Q-02 đồng ý, Q-07 hiển thị 100"); CL-1 ghi kết quả vào DECISIONS. Mục tiêu: trả lời trong 24 giờ. Im lặng không được coi là đồng ý.

## G0a — đã trả lời 28/11/2026

| # | Trả lời PM | Ghi vào |
| --- | --- | --- |
| Q-01 | Đồng ý CL-1 kiểm kê đĩa (chỉ đọc), trình danh sách để PM chọn xóa/dời | T-001 |
| Q-02 | URP | P-02 Accepted |
| Q-03 | Supabase Free, PM tạo 2 project khi tới S-01 | P-04 Accepted |
| Q-04 | `neon` chạy trong Antigravity tương tác; headless dùng `gemini-2.5-pro` | P-26 |
| Q-05 | Dùng repo riêng tư `DinhDuong1610/dao-tri-thuc` (PM đã tạo), push `dev` | P-25 |
| Q-06 | Đồng ý duyệt asset theo đợt | P-09 Accepted |
| Q-15 | **Chưa chốt** — kế hoạch theo tuần tương đối | P-27 |
| Q-23 | C+ cho pilot, A sau pilot | P-07 Accepted |

## Việc PM còn phải làm (không phải câu hỏi)

| # | Việc | Khi nào |
| --- | --- | --- |
| A-01 | ~~Dọn đĩa~~ — D: 44,6 GB, C: 13,3 GB | Xong 09/12 |
| A-02 | ~~Đăng nhập Gemini CLI~~ — không cần: GM-1 chạy trong Antigravity (P-32) | Xong 09/12 |
| A-03 | Tạo 2 project Supabase Free (dev, pilot), gửi URL + anon key cho CL-1 qua `.env` cục bộ (không chat khóa `service_role`) | Khi tới S-01 |
| A-04 | Chốt ngày pilot (Q-15) | Trước M3 |
| A-05 | ~~UAC Codex hồ sơ 1~~ — 09/12 cả 3 hồ sơ chạy shell trong sandbox không cần UAC | Xong 09/12 |
| A-06 | Cập nhật addon Blender MCP (đang v2.0, giao thức 16; cần 19 — vẫn chạy qua đường dự phòng). Lệnh addon tự gợi ý: `uvx mcp-for-blender install-addon`, rồi khởi động lại Blender hoặc tắt/bật addon "Interface: MCP for Blender" và Start MCP Server | Trước giai đoạn dựng 3D |
| A-07 | Giữ Antigravity + Blender mở khi CL-1 giao việc GM-1 (`agy-task.sh` dùng dịch vụ nền của Antigravity; không cần thao tác màn hình) | Mỗi task GM-1 |

## G0b — đã trả lời 28/11/2026

| # | Trả lời PM | Ghi vào |
| --- | --- | --- |
| Q-24 | Duyệt GAME_RULES v0.1 (kèm mặc định Q-07, Q-08, Q-10, Q-11, Q-17, Q-21, Q-22) | P-28 |
| Q-25 | Một chiến trường `standard`; bỏ anh hùng, phong cách đảo | P-29 |
| Q-26 | Attempt bỏ dở 12 giờ tự đóng; quá hạn vẫn làm, ghi "trễ" | P-30 |

## Mới 09/12/2026

| # | Câu hỏi | Khuyến nghị CL-1 |
| --- | --- | --- |
| Q-27 | Blender MCP có `generate_3d`, `generate_image`, `search_assets`, `import_asset` (dịch vụ ngoài). Có cho GM-1 dùng không? Model/ảnh sinh bằng AI hoặc tải về phải có license dùng thương mại/giáo dục rõ ràng (D-02) | Chưa dùng; dựng bằng script là chính. Nếu PM muốn dùng: PM cho biết dịch vụ nào và điều khoản, CL-1 kiểm trước |
| Q-28 | Cấu hình máy của anh/chị (CPU, GPU, RAM) để đặt mốc "chạy mượt" cho ngân sách 3D P-34; máy phòng máy (Q-13) vẫn cần | PM gửi |

## Trước M3–M5

| # | Câu hỏi | Khuyến nghị CL-1 |
| --- | --- | --- |
| Q-16 | PM duyệt bộ đề **ngoài web** (ký file) trong 0.1, đúng không? (P-17) | Ngoài web |
| Q-17 | Contest: **tự chốt bảng ngay khi đóng** (giáo viên chỉ mở/đóng)? Thưởng hoàn thành contest = thưởng lần đầu của bộ đề (100) nếu chưa nhận, ngược lại = thưởng luyện tập? | Đồng ý cả hai — *mặc định đã áp dụng (P-28), PM đổi được* |
| Q-18 | Giá quân, tiếp viện khởi đầu (6, +2/requirement) và nâng trong trận (3 điểm, +50%, tối đa cấp 3) lấy từ bản cũ làm điểm xuất phát, cân bằng lại ở T-206? | Đồng ý |
| Q-19 | Robot: 3 vai cùng một khung, khác màu/phụ kiện (không cần 5 hình dạng riêng)? | Cùng khung |
| Q-20 | Ngưỡng thành công pilot: ví dụ điểm câu mới tăng ≥ 15 điểm %, ≥ 70% hoàn thành nhiệm vụ, giáo viên ≤ 10 phút vận hành/buổi | PM chốt con số |
| Q-21 | Khi chấm lại do đáp án sai: vật liệu đã phát thừa có thu hồi không? | Không thu hồi; chỉ sửa kết quả học — *mặc định đã áp dụng (P-28), PM đổi được* |
| Q-23 | Xác thực trận trong pilot: **C+** (server cấp seed, kiểm lệnh + giới hạn, lưu log, audit sau buổi — client vẫn có thể khai kết quả "hợp lý" sai, chỉ phát hiện sau buổi) hay **A** (server chạy lại sim TS trước khi phát thưởng chiến đấu, thêm ~1 tuần)? | C+ cho pilot (thưởng chiến đấu 20/100, có giám sát); A sau pilot |
| Q-22 | Tên đảo: học sinh tự đặt lần đầu (lọc từ cấm), giáo viên sửa được? | Đồng ý — *mặc định đã áp dụng (P-28), PM đổi được* |

## Trước M4–M6

| # | Câu hỏi | Khuyến nghị CL-1 |
| --- | --- | --- |
| Q-07 | Máu căn cứ hiển thị 10 hay ×10 ("80/100" như concept)? | Hiển thị ×10, luật giữ 10 — *mặc định đã áp dụng (P-28), PM đổi được* |
| Q-08 | Có "cấp làng/đảo" hiển thị không? | Có, chỉ hiển thị, theo mốc điểm xây dựng — *mặc định đã áp dụng (P-28), PM đổi được* |
| Q-09 | "Đánh boss", "Mở khóa bản thiết kế" trong concept: ẩn trong 0.1 (P-15)? | Ẩn |
| Q-10 | Trả lời sai có hiện đáp án đúng trong lời giải không? | Có, rồi hỏi biến thể — *mặc định đã áp dụng (P-28), PM đổi được* |
| Q-11 | Bản đồ khu vực 0.1 tối đa 16 đảo, xếp theo thứ tự tạo tài khoản? | Đồng ý — *mặc định đã áp dụng (P-28), PM đổi được* |
| Q-12 | File đề cho giáo viên: Excel mẫu (web chuyển sang JSON)? | Excel mẫu |
| Q-13 | Cấu hình máy phòng máy (CPU/GPU/RAM, Windows, độ phân giải) + có quyền cài đặt không | PM gửi khi có |
| Q-14 | Dừng thêm asset khi dung lượng LFS dự kiến vượt 700 MB? | Đồng ý |
