# G1a vòng 2 — PerfIsland

## Ảnh High 1080p

| Preset | Ảnh tham chiếu | Ảnh Unity vòng 2 |
| --- | --- | --- |
| Battle ×1 | [KEY-BATTLE](../../../art/concepts/3d/KEY/KEY-BATTLE.webp) | [high-1080p-battle](high-1080p-battle.webp) · [so sánh](battle_concept_vs_unity.webp) |
| Overview ×1 | [KEY-ISLAND](../../../art/concepts/3d/KEY/KEY-ISLAND.webp) | [high-1080p-overview](high-1080p-overview.webp) · [so sánh](overview_concept_vs_unity.webp) · Low 720p: [low-720p-overview](low-720p-overview.webp) |

Ở battle, kiểm đủ cổng quái, năm bệ và Nhà chính với lề ≥ 4% mỗi mép. Phép chiếu FBX ước tính bề ngang **67,8 m** và Xạ thủ cao khoảng 30–34 px ở 1080p. Kiểm tra độ rõ của quân, bóng, màu cỏ và mép nước trên ảnh mới. [Báo cáo vòng sửa 1](../S-06b.md#vòng-sửa-1)

Sau khi chạy `run-perf.ps1 -Mode Capture`, ghép ảnh mở đầu với concept từ gốc worktree bằng Pillow. [Lệnh Capture](../S-06b.md)

```powershell
@'
from pathlib import Path
from PIL import Image, ImageOps

reports = Path("docs/ai/reports/G1a-r2")
concepts = Path("docs/art/concepts/3d/KEY")
captures = Path("TestResults/S06b-capture")
for preset, concept in (("battle", "KEY-BATTLE"), ("overview", "KEY-ISLAND")):
    shot = captures / f"perf-high-1920x1080-d1-{preset}-default-r1" / "shot-high-1920x1080-d1-1.bmp"
    with Image.open(shot) as player, Image.open(concepts / f"{concept}.webp") as reference:
        if player.size != (1920, 1080):
            raise ValueError(f"Unexpected resolution: {shot} {player.size}")
        player.save(reports / f"high-1080p-{preset}.webp", quality=88)
        panel = (960, 540)
        montage = Image.new("RGB", (1920, 540), (24, 24, 24))
        for x, source in ((0, reference), (960, player)):
            image = ImageOps.contain(source.convert("RGB"), panel, Image.Resampling.LANCZOS)
            montage.paste(image, (x + (960 - image.width) // 2, (540 - image.height) // 2))
        montage.save(reports / f"{preset}-vs-concept.webp", quality=88)
'@ | python -
```

## Đối chiếu vệt sọc Low

![Bốn ảnh đối chiếu UV cỏ Low](low-uv-analysis.webp)

- Trên trái là ảnh Low 720p của T-133. Trên phải là phép chiếu màu palette từ UV gốc của LOD1, chưa áp ánh sáng.
- Dưới trái là mặt nạ bóng raycast từ mặt trời trên LOD1. Dưới phải là phép chiếu khi UV cỏ của LOD1 đã quy về `grass-light`.
- Capture mới kiểm tra cùng góc overview với bốn tổ hợp UV × bóng. Hai ảnh `original-low-uv` dự kiến còn vệt kể cả khi tắt bóng. Hai ảnh UV đã sửa dự kiến hết vệt, với bóng cứng sát tường khi bật.

## Hiệu năng

Trước vòng sửa 1, trung vị trên Iris Xe đạt 148,56 / 98,03 FPS ở High 1080p battle và 370,47 / 202,81 FPS ở Low 720p battle (trung bình / 1% thấp). Còn đo lại sau khi mở rộng khung. [Bảng đo CL-1](../S-06b.md#số-cl-1-trước-vòng-sửa)

## CL-1 — kết quả build cuối (10/12)

- EditMode 73/73. Build 2 lần cùng `PERF_SCENE_COUNTS` (436 transform, 148 renderer, 18 animator).
- CL-1 bỏ cổng quái khỏi khung `battle`: đưa cổng vào làm khung rộng ~68 m, robot < 3% khung. Khung cuối **49,0 m**, bóng 76,7 m, Xạ thủ cao 4,5–5,0% khung. Cổng nằm ngoài mép trên trái — game thật cho kéo camera.
- Benchmark trung vị 3 lượt (trước khi bỏ cổng, cùng cảnh): High 1080p battle **148,6 / 98,0** fps (P99 10,2 ms) — đạt P-34 rev 3; Low 720p **370,5 / 202,8**; overview ×2 cây **154,7 / 120,3**. Đỉnh 694k tris / 301 batch (High), 416k / 184 (Low).
