# S-06 — Kết quả đo PerfIsland

Warmup 5 s, đo 30 s. FPS xét theo trung bình, tam giác và batch xét theo đỉnh.

Ngưỡng High ≥ 45 FPS (mục tiêu ≥ 60), ≤ 500.000 tam giác. Ngưỡng Low ≥ 30 FPS, ≤ 250.000 tam giác. Cả hai ≤ 250 batch.
Hai dòng G1a dùng độ phân giải và mật độ chuẩn. Ba dòng Tham chiếu dùng cùng ngưỡng theo chất lượng.

| Chất lượng | Độ phân giải | Mật độ | Mốc | FPS TB | FPS 1% thấp | ms TB / P50 / P95 / P99 | Tam giác TB / Max | Batch TB / Max | SetPass TB / Max | Gfx MiB | FPS | Tam giác | Batch | Tổng |
| --- | --- | ---: | --- | ---: | ---: | --- | --- | --- | --- | ---: | --- | --- | --- | --- |
| High | 1920×1080 | 1 | G1a | 112.75 | 53.91 | 8.87 / 8.45 / 15.57 / 18.55 | 702176 / 743166 | 362 / 387 | 30 / 33 | 95.02 | Đạt mục tiêu | Không đạt | Không đạt | Không đạt |
| High | 1280×720 | 1 | Tham chiếu | 242.29 | 179.15 | 4.13 / 4.02 / 4.98 / 5.58 | 703502 / 743166 | 362 / 387 | 30 / 33 | 52.53 | Đạt mục tiêu | Không đạt | Không đạt | Không đạt |
| Low | 1920×1080 | 1 | Tham chiếu | 196.53 | 109.63 | 5.09 / 5.04 / 7.70 / 9.12 | 460006 / 460006 | 249 / 249 | 12 / 15 | 53.54 | Đạt | Không đạt | Đạt | Không đạt |
| Low | 1280×720 | 1 | G1a | 342.90 | 233.03 | 2.92 / 2.82 / 3.86 / 4.29 | 460006 / 460006 | 249 / 249 | 12 / 15 | 36.32 | Đạt | Không đạt | Đạt | Không đạt |
| High | 1920×1080 | 2 | Tham chiếu | 121.13 | 66.12 | 8.26 / 7.78 / 13.77 / 15.13 | 769682 / 812766 | 515 / 549 | 30 / 33 | 95.02 | Đạt mục tiêu | Không đạt | Không đạt | Không đạt |

- Máy đo **Intel(R) Iris(R) Xe Graphics** · 13th Gen Intel(R) Core(TM) i5-1340P · RAM 16057 MiB
