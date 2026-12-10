# S-06 — Kết quả đo PerfIsland

Warmup 5 s, đo 30 s. FPS xét theo trung bình, tam giác và batch xét theo đỉnh.

Ngưỡng High ≥ 45 FPS (mục tiêu ≥ 60), ≤ 500.000 tam giác. Ngưỡng Low ≥ 30 FPS, ≤ 250.000 tam giác. Cả hai ≤ 250 batch.
Hai dòng G1a dùng độ phân giải và mật độ chuẩn. Ba dòng Tham chiếu dùng cùng ngưỡng theo chất lượng.

| Chất lượng | Độ phân giải | Mật độ | Mốc | FPS TB | FPS 1% thấp | ms TB / P50 / P95 / P99 | Tam giác TB / Max | Batch TB / Max | SetPass TB / Max | Gfx MiB | FPS | Tam giác | Batch | Tổng |
| --- | --- | ---: | --- | ---: | ---: | --- | --- | --- | --- | ---: | --- | --- | --- | --- |
| High | 1920×1080 | 1 | G1a | 86.86 | 41.62 | 11.51 / 11.04 / 20.31 / 24.03 | 704381 / 743166 | 363 / 387 | 27 / 30 | 94.91 | Đạt mục tiêu | Không đạt | Không đạt | Không đạt |
| High | 1280×720 | 1 | Tham chiếu | 147.60 | 94.58 | 6.78 / 6.83 / 9.29 / 10.57 | 703293 / 743166 | 362 / 387 | 27 / 30 | 52.42 | Đạt mục tiêu | Không đạt | Không đạt | Không đạt |
| Low | 1920×1080 | 1 | Tham chiếu | 109.76 | 45.27 | 9.11 / 6.98 / 18.48 / 22.09 | 460004 / 460004 | 249 / 249 | 10 / 13 | 53.43 | Đạt | Không đạt | Đạt | Không đạt |
| Low | 1280×720 | 1 | G1a | 220.95 | 128.86 | 4.53 / 4.30 / 6.60 / 7.76 | 460004 / 460004 | 249 / 249 | 10 / 13 | 36.20 | Đạt | Không đạt | Đạt | Không đạt |
| High | 1920×1080 | 2 | Tham chiếu | 88.28 | 43.08 | 11.33 / 11.02 / 19.04 / 23.21 | 769887 / 812766 | 515 / 549 | 27 / 30 | 94.91 | Đạt mục tiêu | Không đạt | Không đạt | Không đạt |

- Máy đo **Intel(R) Iris(R) Xe Graphics** · 13th Gen Intel(R) Core(TM) i5-1340P · RAM 16057 MiB
