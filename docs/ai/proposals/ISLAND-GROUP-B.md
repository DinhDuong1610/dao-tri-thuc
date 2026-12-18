# Đề xuất: thêm công trình nhóm B vào danh mục đảo (GAME_RULES §6.2)

- Trạng thái: **PM duyệt phương án A 18/12/2026 → D-30** — CL-1
- Bối cảnh: model nhóm B đã vào Unity (T-147, PR #63) nhưng `content/config/island.json` chưa có, nên học sinh chưa xây được. T-207 báo cáo câu hỏi này.

## Nguyên tắc
- Giữ công bằng (bất biến #4, §6.2): công trình mới **không** tăng sức mạnh chiến đấu và **không** tăng thưởng — chỉ uy tín, trang trí, điểm xây dựng. Trong trận v2 vẫn là vật cản có máu, có thể hư.
- Thêm "đích để chi" cho tuần 4–6: tổng danh mục tăng từ ≈ 1.210 lên ≈ 1.665 vật liệu. Cần chạy lại kế hoạch vật liệu theo tuần ở T-603 (cân bằng nội dung).

## Danh mục đề xuất

| ID | Tên | Ô | Giá theo cấp | Tối đa | Điều kiện | Tác dụng |
| --- | --- | --- | --- | --- | --- | --- |
| `library` | Thư viện | 2×2 | xây 70; cấp 2: 60; cấp 3: 100 | 1 | Nhà chính ≥ 2 (cấp ≤ Nhà chính) | Uy tín |
| `forge` | Lò rèn | 2×2 | xây 60; cấp 2: 50; cấp 3: 90 | 1 | như trên | Uy tín |
| `windmill` | Cối xay gió | 2×2 | 45 | 1 | — | Uy tín (cánh quay) |
| `fountain` | Đài phun nước | 2×2 | 30 | 1 | — | Trang trí |
| `dock_grand` | Cầu cảng lớn | 2×4, ô mép đảo | 90 | 1 | đã có Bến thuyền | Uy tín; thay hình Bến thuyền khi đặt cạnh |
| `statue` | Tượng học sinh | 1×1 | 20 | 2 | — | Trang trí |
| `torch` | Đuốc | 1×1 | 5 | 6 | — | Trang trí |
| `fence_long` | Hàng rào dài | 1×2 | 5 | 6 | — | Trang trí (không chặn đường quái — chỉ đặt ô xây) |
| `cart` | Xe hàng | 1×1 | 10 | 2 | — | Trang trí |
| `class_flag` | Cờ lớp | 1×1 | 10 | 1 | — | Trang trí (màu lớp) |

Máu trong trận: theo nhóm sẵn có trong `combat.json` `structures` (uy tín 2×2 như Kho; trang trí như Nhà dân).

## Phương án khác (PM chọn)
- **B — có hiệu ứng nhẹ ngoài trận**: Thư viện cấp n hiện thêm n gợi ý ôn tập ở màn Kết quả (không đổi điểm/thưởng). Phức tạp hơn, cần UI.
- **C — để sau 0.1**: chỉ dùng nhóm B làm cảnh nền cố định trên đảo.

Khuyến nghị: **A (bảng trên)**, vì nó không đụng công bằng và chỉ cần sửa dữ liệu, Domain và UI xây.
