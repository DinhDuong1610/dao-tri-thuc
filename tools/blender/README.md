# Bộ công cụ Blender — Đảo Tri Thức (GM-1, Phong cách B2)

Toàn bộ model 3D của dự án được dựng tái lập bằng script Python (D-24, D-26, P-33) theo phong cách **B2 (gạch nhựa lắp ghép lì ít núm + địa hình/cây mượt stylized)**, dùng chung một texture palette (`T_Palette_Main.png`) và một material (`M_Palette_Main`) để giữ số draw call thấp trên Intel Iris Xe / phòng máy (P-34 rev 2).

## Cấu trúc thư mục

| Thư mục / file | Vai trò |
| --- | --- |
| `palette/palette.json` | Bảng màu chuẩn ART_BIBLE §6 (59 token, lưới 16×16 ô): hàng địa hình mượt, hàng gạch kiến trúc/mái, hàng nhân vật Minifigure & Pháp sư băng mới, hàng gạch nhấn. |
| `palette/make_palette.py` | Sinh `unity/Assets/_Project/Art/Textures/T_Palette_Main.png` (512×512, lặp màu toàn ô chống rỉ mipmap, tất định theo SHA-256). |
| `lib/palette_utils.py` | `load_palette`, `get_palette_uv`, `get_or_create_palette_material` (nhựa lì roughness 0.72, specular 0.24), `paint(target, token)`. |
| `lib/brick_utils.py` | Hệ khối gạch B2 theo ART_BIBLE §2.1 (`1U = 0.20 m`, `1P = 0.08 m`, `1B = 0.24 m`): `brick()`, `plate()`, `slope()`, `round_brick()`, `lay_brick_wall()`, `lay_roof_tiles()`. Núm trụ 8 cạnh bỏ đáy (22 tris/núm), không khắc chữ/logo (D-26). |
| `lib/mesh_utils.py` | `clear_scene`, `ensure_collection`, `set_smooth`, các khối mượt/bổ trợ (`make_box`, `make_cylinder`, `make_roof_prism`, `make_wedge`, `make_sphere`, `make_arch_door`), `join_objects` / `merge`. |
| `lib/export_utils.py` | `BUDGETS` (P-34 rev 2), `stats(obj)`, `check_budget(obj, kind)`, `export_fbx(obj, path, kind)` (`path_mode="AUTO"`, `embed_textures=False` — không tạo `.fbm/`). |
| `preview/preview.py` | Cảnh EEVEE chuẩn ART_BIBLE §5/§7 (FOV 32°, pitch 52°, yaw 45°, nắng chiều vàng ấm `#FFE8BC`, bóng xanh-tím mềm `#B8C6F0`/`#9EA8E4`, nền biển `#4FD6D2`), xuất 4 ảnh WebP 1920×1080 (`game_cam`, `front`, `34`, `top`). |
| `models/buildings/house.py` | Script lịch sử (T-120/T-120b). **Bản gốc hiện tại của `SM_Bld_House` là file `.blend` tại `art/blender/buildings/SM_Bld_House.blend` (P-33 rev 2)** dựng trực tiếp qua Blender MCP. |
| `models/environment/*.py` | Script lịch sử (T-121). **Bản gốc hiện tại của bộ Đảo chuẩn 24×14 (`SM_Env_IslandBase`, `Path_Standard`, `Gate`, `Pedestal`, `Palm`, `Bush`) là `art/blender/environment/Island_Standard.blend` + `scatter_standard.json` (T-121b, P-33 rev 2)** dựng trực tiếp qua Blender MCP. |

## Lệnh chạy nhanh

### 1. Sinh lại texture palette
```powershell
python tools/blender/palette/make_palette.py
```

### 2. Dựng model và xuất FBX (headless)
```powershell
& "C:/Program Files/Blender Foundation/Blender 5.3/blender.exe" `
  --background --factory-startup `
  --python tools/blender/models/buildings/house.py -- `
  --out unity/Assets/_Project/Art/Models/Buildings/SM_Bld_House.fbx
```
Thêm `--preview-dir docs/ai/reports/T-120` để render luôn 4 ảnh xem trước EEVEE WebP 1920×1080.

### 3. Render 4 góc từ file FBX bất kỳ
```powershell
& "C:/Program Files/Blender Foundation/Blender 5.3/blender.exe" `
  --background --factory-startup `
  --python tools/blender/preview/preview.py -- `
  --fbx unity/Assets/_Project/Art/Models/Buildings/SM_Bld_House.fbx `
  --out docs/ai/reports/T-120 --prefix house
```

### 4. Chạy qua Blender MCP (`execute_blender_code`)
```python
import sys, importlib.util
from pathlib import Path
repo = Path(r"D:\IT\TRAINING\UNITY\dtt-wt\GM1-slot")
sys.path.insert(0, str(repo / "tools/blender"))
spec = importlib.util.spec_from_file_location("house_mod", repo / "tools/blender/models/buildings/house.py")
mod = importlib.util.module_from_spec(spec); spec.loader.exec_module(mod)
mod.main(out_path=repo / "unity/Assets/_Project/Art/Models/Buildings/SM_Bld_House.fbx")
```

## Quy ước bắt buộc
- Theo **P-33 rev 2**: bản gốc của model dựng trực tiếp qua Blender MCP được lưu dưới dạng `.blend` trong `art/blender/<nhóm>/` (LFS), ví dụ `art/blender/buildings/SM_Bld_House.blend`. Các script cũ trong `tools/blender/models/buildings/house.py` giữ làm lịch sử.
- Mọi model tĩnh nhìn về `−Y`, `Z` lên, pivot `(0, 0, 0)` giữa đáy, áp transform trước khi xuất FBX.
- FBX không nhúng texture (`path_mode="AUTO"`, `embed_textures=False`), tuyệt đối không tạo thư mục `*.fbm/`.
- Gán màu bằng `paint(obj, token)` (UV giữa ô palette), không tạo thêm material mới cho từng màu.
- Không khắc chữ `"LEGO"` hay logo lên đỉnh núm (D-26).
- `check_budget(obj, kind)` phải đạt ngân sách P-34 rev 2 trước khi xuất FBX.
