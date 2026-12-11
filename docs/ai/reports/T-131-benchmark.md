# S-06b — Benchmark

- Máy đo **Intel(R) Iris(R) Xe Graphics** · 13th Gen Intel(R) Core(TM) i5-1340P · RAM 16057 MiB

Warmup 5 s, đo 30 s/lượt, nghỉ 60 s giữa mọi lượt. FPS và P99 dùng trung vị 3 lượt. Trần tam giác và batch xét theo đỉnh lớn nhất của 3 lượt.

| Cấu hình | FPS TB | FPS 1% thấp | P99 ms | Tam giác đỉnh | Batch đỉnh | P-34 rev 3 |
| --- | ---: | ---: | ---: | ---: | ---: | --- |
| High 1920×1080 ×1 battle | 123.23 | 68.52 | 14.59 | 699620 | 147 | Đạt |
| High 1280×720 ×1 battle | 244.37 | 181.29 | 5.52 | 699620 | 147 | Tham chiếu |
| Low 1920×1080 ×1 battle | 207.94 | 115.12 | 8.69 | 421452 | 91 | Tham chiếu |
| Low 1280×720 ×1 battle | 373.03 | 247.46 | 4.04 | 421452 | 91 | Đạt |
| High 1920×1080 ×2 overview | 124.77 | 69.02 | 14.49 | 822354 | 312 | Tham chiếu |

| Lượt | FPS TB | FPS 1% thấp | P99 ms | Log | Máy trước/sau | Trace / ảnh |
| --- | ---: | ---: | ---: | --- | --- | --- |
| [perf-high-1280x720-d1-battle-default-r1](perf-high-1280x720-d1-battle-default-r1.json) | 243.95 | 181.68 | 5.50 | [log](perf-high-1280x720-d1-battle-default-r1.log) | [máy](perf-high-1280x720-d1-battle-default-r1-machine.json) | — |
| [perf-high-1280x720-d1-battle-default-r2](perf-high-1280x720-d1-battle-default-r2.json) | 244.37 | 181.29 | 5.52 | [log](perf-high-1280x720-d1-battle-default-r2.log) | [máy](perf-high-1280x720-d1-battle-default-r2-machine.json) | — |
| [perf-high-1280x720-d1-battle-default-r3](perf-high-1280x720-d1-battle-default-r3.json) | 244.57 | 174.26 | 5.74 | [log](perf-high-1280x720-d1-battle-default-r3.log) | [máy](perf-high-1280x720-d1-battle-default-r3-machine.json) | — |
| [perf-high-1920x1080-d1-battle-default-r1](perf-high-1920x1080-d1-battle-default-r1.json) | 122.23 | 68.52 | 14.59 | [log](perf-high-1920x1080-d1-battle-default-r1.log) | [máy](perf-high-1920x1080-d1-battle-default-r1-machine.json) | — |
| [perf-high-1920x1080-d1-battle-default-r2](perf-high-1920x1080-d1-battle-default-r2.json) | 123.23 | 67.05 | 14.91 | [log](perf-high-1920x1080-d1-battle-default-r2.log) | [máy](perf-high-1920x1080-d1-battle-default-r2-machine.json) | — |
| [perf-high-1920x1080-d1-battle-default-r3](perf-high-1920x1080-d1-battle-default-r3.json) | 127.62 | 72.89 | 13.72 | [log](perf-high-1920x1080-d1-battle-default-r3.log) | [máy](perf-high-1920x1080-d1-battle-default-r3-machine.json) | — |
| [perf-high-1920x1080-d2-overview-default-r1](perf-high-1920x1080-d2-overview-default-r1.json) | 124.77 | 69.02 | 14.49 | [log](perf-high-1920x1080-d2-overview-default-r1.log) | [máy](perf-high-1920x1080-d2-overview-default-r1-machine.json) | — |
| [perf-high-1920x1080-d2-overview-default-r2](perf-high-1920x1080-d2-overview-default-r2.json) | 126.03 | 70.39 | 14.21 | [log](perf-high-1920x1080-d2-overview-default-r2.log) | [máy](perf-high-1920x1080-d2-overview-default-r2-machine.json) | — |
| [perf-high-1920x1080-d2-overview-default-r3](perf-high-1920x1080-d2-overview-default-r3.json) | 122.04 | 66.53 | 15.03 | [log](perf-high-1920x1080-d2-overview-default-r3.log) | [máy](perf-high-1920x1080-d2-overview-default-r3-machine.json) | — |
| [perf-low-1280x720-d1-battle-default-r1](perf-low-1280x720-d1-battle-default-r1.json) | 373.03 | 247.46 | 4.04 | [log](perf-low-1280x720-d1-battle-default-r1.log) | [máy](perf-low-1280x720-d1-battle-default-r1-machine.json) | — |
| [perf-low-1280x720-d1-battle-default-r2](perf-low-1280x720-d1-battle-default-r2.json) | 363.34 | 235.54 | 4.25 | [log](perf-low-1280x720-d1-battle-default-r2.log) | [máy](perf-low-1280x720-d1-battle-default-r2-machine.json) | — |
| [perf-low-1280x720-d1-battle-default-r3](perf-low-1280x720-d1-battle-default-r3.json) | 380.88 | 249.18 | 4.01 | [log](perf-low-1280x720-d1-battle-default-r3.log) | [máy](perf-low-1280x720-d1-battle-default-r3-machine.json) | — |
| [perf-low-1920x1080-d1-battle-default-r1](perf-low-1920x1080-d1-battle-default-r1.json) | 209.00 | 115.12 | 8.69 | [log](perf-low-1920x1080-d1-battle-default-r1.log) | [máy](perf-low-1920x1080-d1-battle-default-r1-machine.json) | — |
| [perf-low-1920x1080-d1-battle-default-r2](perf-low-1920x1080-d1-battle-default-r2.json) | 207.39 | 114.47 | 8.74 | [log](perf-low-1920x1080-d1-battle-default-r2.log) | [máy](perf-low-1920x1080-d1-battle-default-r2-machine.json) | — |
| [perf-low-1920x1080-d1-battle-default-r3](perf-low-1920x1080-d1-battle-default-r3.json) | 207.94 | 115.24 | 8.68 | [log](perf-low-1920x1080-d1-battle-default-r3.log) | [máy](perf-low-1920x1080-d1-battle-default-r3-machine.json) | — |

