# G1a — bộ mẫu 3D (CL-1, 10/12/2026)

Bản build `PerfIsland` sau T-121c (đảo đã sửa pháp tuyến, bỏ material hai mặt) và bản sửa builder (ghi override vị trí prefab instance — trước đó nhà/bệ/cây bị dồn về gốc tọa độ khi build từ Library mới).

## Hiệu năng trên Iris Xe — 3 lượt đo cùng ngày (FPS TB / 1% thấp)
| Cấu hình | S-06 (lượt 1) | Lượt 2 | Lượt 3 (scene đúng, `perf_summary.md`) |
| --- | --- | --- | --- |
| High 1080p ×1 | 112,8 / 53,9 | 86,2 / 41,2 | 86,9 / 41,6 |
| Low 720p ×1 | 342,9 / 233,0 | 198,0 / 127,0 | 221,0 / 128,9 |
| High 1080p ×2 | 121,1 / 66,1 | 90,7 / 42,9 | 88,3 / 43,1 |

Máy cắm sạc, chế độ Balanced. Các lượt sau chạy nối tiếp nhiều giờ build/đo → nhiều khả năng máy nóng/giảm xung. Lượt 2 đo trên scene lỗi vị trí nên chỉ dùng để xem độ dao động. Theo P-34 rev 3: High đạt FPS TB ≥ 60 ở mọi lượt nhưng **1% thấp ≥ 45 chỉ đạt ở lượt 1**; Low đạt rộng.

## Ảnh
- `island_concept_vs_unity.webp`, `battle_concept_vs_unity.webp`, `shot-low-1280x720-d1-2.webp`.
