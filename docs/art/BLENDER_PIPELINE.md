# Blender pipeline (GM-1)

Blender 5.3: `C:/Program Files/Blender Foundation/Blender 5.3/blender.exe`. Chuẩn đầu ra: [ART_BIBLE.md](ART_BIBLE.md) §4, §8–§10. Asset gốc lấy theo [ASSET_SOURCING.md](ASSET_SOURCING.md).

## 1. Nguyên tắc dựng model 3D (D-24, P-33 rev 2)

Toàn bộ model 3D của dự án **tự dựng trực tiếp trong cửa sổ Blender PM đang mở qua Blender MCP** (không tải gói asset 3D sẵn, không chỉ ghép hộp thô bằng script headless). Quy trình chuẩn:

1. **Dựng trực tiếp trong Blender PM đang mở (`execute_blender_code`, `get_scene_info`, `look`)**: đặt ảnh concept đã chốt làm Reference Image, dựng camera khớp góc concept, tạo hình khối lớn trước rồi thêm chi tiết kiến trúc/bề mặt bằng mọi kỹ thuật Blender (bmesh, bevel, subdivision, array, curve, boolean…), dùng chung palette `T_Palette_Main.png` (`M_Palette_Main` và tối đa 1 material thứ 2 như `M_Palette_Main_Emissive` khi cần phát sáng).
2. **Vòng so sánh bắt buộc**: sau mỗi giai đoạn, `look` từ camera tham chiếu, ghép ảnh cạnh concept (`compare_NN.webp`), ghi rõ 3–5 điểm còn khác và sửa liên tục (tối thiểu 4 vòng) tới khi đặt cạnh nhau nhận ra cùng một đối tượng.
3. **Bản gốc `.blend` (LFS)**: lưu bản gốc còn tách bộ phận chỉnh được vào `art/blender/<nhóm>/<Tên>.blend` (LFS) rồi gộp/áp transform xuất FBX sang `unity/Assets/_Project/Art/Models/<Nhóm>/`.
4. **Biến thể nhẹ trong Unity**: đổi màu/emissive nâng cấp Lv2/Lv3, gắn phụ kiện socket, tween animation (bob, squash, lắc, scale-pop) khi không cần rig riêng.

## 2. Bố cục thư mục

| Đường dẫn | Nội dung | Vào git? |
| --- | --- | --- |
| `art/blender/<nhóm>/` | File `.blend` bản gốc của model 3D (P-33 rev 2), giữ collection/bộ phận chỉnh sửa được | Có (LFS) |
| `tools/blender/lib/` | Thư viện tiện ích palette, đo stats, kiểm ngân sách P-34, xuất FBX | Có |
| `tools/blender/palette/` | `palette.json` + `make_palette.py` sinh `T_Palette_Main.png` tất định | Có |
| `tools/blender/preview/` | `preview.py` dựng cảnh EEVEE đúng camera/ánh sáng ART_BIBLE §5/§7 và xuất ảnh xem trước | Có |
| `tools/blender/models/` | Script môi trường theo config JSON và script lịch sử (với model đã chuyển sang `.blend`, bản gốc nằm ở `art/blender/`) | Có |
| `tools/blender/README.md` | Hướng dẫn quy trình dựng trực tiếp qua MCP, tiện ích palette/export và chạy script | Có |
| `unity/Assets/_Project/Art/Models/<Nhóm>/` | FBX xuất cho Unity | Có (LFS) |
| `unity/Assets/_Project/Art/Textures/` | `T_Palette_Main.png` và texture chi tiết | Có (LFS) |

## 3. Chạy headless

```bash
"C:/Program Files/Blender Foundation/Blender 5.3/blender.exe" -b --factory-startup \
  --python tools/blender/<script>.py -- --in <input> --out <output> [args]
```

- Luôn `-b` và `--factory-startup` (không addon/cấu hình cá nhân → lặp lại được).
- Đầu vào `.blend`: `blender.exe -b <file.blend> --python ...`.
- Đối số sau `--`: `sys.argv[sys.argv.index("--")+1:]` + `argparse`.
- Không ghi đè file gốc; ghi ra thư mục khác.
- In một dòng tóm tắt cuối: `OK <file> tris=<n> bones=<n> dims=<x,y,z>`.
- Lỗi → `sys.exit(1)`.

## 4. Script chuẩn trong `tools/blender/`

| Script | Việc | Tham số / hàm chính |
| --- | --- | --- |
| `palette/make_palette.py` | Sinh `T_Palette_Main.png` (512×512, lưới 16×16 ô, 68 token B2) từ `palette.json`, in SHA-256 | `--palette`, `--out` |
| `lib/palette_utils.py` | Tải `palette.json`, tạo `M_Palette_Main` (nhựa lì B2) và `M_Palette_Main_Emissive`, gán UV vào giữa ô màu | `load_palette`, `get_palette_uv`, `get_or_create_palette_material`, `get_or_create_emissive_material`, `paint` |
| `lib/brick_utils.py` | Khối gạch B2 theo ART_BIBLE §2.1 (`1U=0.20 m`, `1P=0.08 m`, `1B=0.24 m`), núm 8 cạnh thấp tam giác, lát tường/mái | `brick`, `plate`, `slope`, `round_brick`, `lay_brick_wall`, `lay_roof_tiles` |
| `lib/mesh_utils.py` | Dọn scene, khối mượt/bổ trợ (`box`, `cylinder`, `roof_prism`, `wedge`, `sphere`, `arch_door`), gộp mesh (`pivot="bottom_center"` hoặc `"origin"`, `preserve_materials`) | `clear_scene`, `make_*`, `join_objects` / `merge` |
| `lib/export_utils.py` | Thống kê tris/verts/dims, kiểm ngân sách P-34 rev 2, xuất FBX không nhúng texture (`path_mode="AUTO"`) | `stats`, `check_budget`, `export_fbx` |
| `preview/preview.py` | Cảnh EEVEE chuẩn ART_BIBLE §5/§7 (FOV 32°, pitch 52°, yaw 45°, nắng chiều + bóng xanh-tím), xuất 4 ảnh WebP 1920×1080 | `--fbx`, `--out`, `--prefix`, `render_previews` |
| `models/buildings/house.py` | Dựng và xuất `SM_Bld_House.fbx` theo ngôn ngữ gạch B2 (1×1 ô ≤ 2×2 m, cao 3,2 m, 3–6k tris, 1 material) | `--out`, `--preview-dir`, `build_house` |
| `models/environment/config_loader.py` | Đọc tọa độ lưới/công trình khởi đầu (`content/config/island.json`) và layout `standard` (`content/config/combat.json`) | `load_island_config`, `load_combat_layout`, `resolve_fbx_out` |
| `models/environment/island_base.py` | Dựng và xuất 1 file `SM_Env_IslandBase.fbx` chứa cả `SM_Env_IslandBase_LOD0` (41,8k tris) và `SM_Env_IslandBase_LOD1` (14,3k tris, 34%): cỏ phẳng 32×20 m đồng màu, vách đá tầng nâu-xám ấm mượt có viền cỏ phủ, bãi cát, khe thác nước + hồ bọt, tường gạch B2 + 4 tháp góc | `--out <dir>`, `build_island_base` |
| `models/environment/path_standard.py` | Dựng và xuất `SM_Env_Path_Standard.fbx` từ `pathWaypointsMm` & `pathCorridorMm`, nhô ≤ 0,05 m, 1 material | `--out <dir>`, `build_path_standard` |
| `models/environment/pedestal.py` | Dựng và xuất `SM_Env_Pedestal.fbx` (2,0×2,0×0,45 m, 2 material: `M_Palette_Main` + `M_Palette_Main_Emissive`) | `--out <dir>`, `build_pedestal` |
| `models/environment/gate.py` | Dựng và xuất `SM_Env_Gate.fbx` (3,6×4,2 m, vòm 2,0 m tối sâu, răng cưa, xích sắt, 1 material) | `--out <dir>`, `build_gate` |
| `models/environment/assemble_island.py` | Lắp ráp preview đủ 4 model + 5 bệ + `SM_Bld_House` + hộp giả công trình khởi đầu, kiểm tự động chồng lấn/sai lệch tọa độ và render ảnh WebP | `--preview-dir`, `--no-render`, `assemble_and_render` |

Mọi script không phụ thuộc addon ngoài, chạy lặp lại được cả trong Blender MCP lẫn headless `--factory-startup`.

## 5. Xuất FBX cho Unity

**Quy ước trong Blender**: model nhìn về **−Y**, **Z lên**, unit Metric, scale 1.0, pivot (0,0,0) ở giữa đáy.

### 5.1. Quy ước tọa độ đảo chuẩn (`T-121`)
- **Đã kiểm trong Unity (CL-1, 10/12)**: đặt FBX đảo ở `(0,0,0)` → **Unity X = x mm/1000, Unity Z = y mm/1000, Unity Y = độ cao** (không lật trục; vd `SM_Env_Path_Standard` bounds x 0…26 m, z 4…16 m khớp `pathWaypointsMm` ± `pathCorridorMm/2`). Code gameplay dùng cùng công thức.
- Mọi script môi trường đọc trực tiếp từ `content/config/island.json` và `content/config/combat.json` qua `tools/blender/models/environment/config_loader.py` (không chép cứng tọa độ).
- Chuyển đổi hệ đo: mm `(x, y)` trong JSON → Blender `(x/1000, y/1000, 0)` m.
- Gốc `(0, 0, 0)` = góc ngoài ô `[0, 0]` của lưới `16 × 10` ô (`32 × 20 m`), mặt cỏ chơi được phẳng tuyệt đối ở **`Z = 0`**, mực biển preview ở `Z = -3,0 m`.
- **`SM_Env_IslandBase`** (gộp chung 2 mesh `SM_Env_IslandBase_LOD0` + `SM_Env_IslandBase_LOD1` trong cùng 1 file `SM_Env_IslandBase.fbx` để Unity `ArtImportPostprocessor` tự dựng `LODGroup`) và **`SM_Env_Path_Standard`** xuất với **pivot tại gốc `(0, 0, 0)`** để đặt trong Unity ở `(0, 0, 0)` là khớp tuyệt đối lưới xây dựng và `pathWaypointsMm`.
- **`SM_Env_Pedestal`** (2,0 × 2,0 × 0,45 m) xuất với **pivot giữa đáy**; Unity sinh 5 bản tại `slots[].posMm`. Slot material: `0 = M_Palette_Main`, `1 = M_Palette_Main_Emissive` (vòng viền cyan `select-glow`).
- **`SM_Env_Gate`** (3,6 × 4,2 m) xuất với **pivot giữa đáy**, mặt chính hướng `−Y` chuẩn chung; khi đặt tại đầu đường `(0, 5000)` mm xoay `rot_z = +90°` trong Blender (tương ứng hướng vào trục `+X` của đảo).

| Tùy chọn | Mesh tĩnh (`--kind static`) | Nhân vật (`--kind character`) |
| --- | --- | --- |
| Apply Scalings | `FBX All` | `FBX All` |
| Forward / Up | `-Z Forward`, `Y Up` | `-Z Forward`, `Y Up` |
| Apply Unit | bật | bật |
| Apply Transform (experimental) | **bật** | **tắt** — dùng *Bake Axis Conversion* ở importer Unity |
| Object types | Mesh | Mesh + Armature |
| Mesh | Smoothing `Face`, Apply Modifiers bật, Tangent space tắt | như trái |
| Armature | — | Add Leaf Bones **tắt**, Only Deform Bones bật |
| Bake Animation | tắt | bật; **NLA Strips bật, All Actions tắt**; Simplify 0–1 |
| Path mode | `AUTO`, Embed Textures tắt (không sinh `.fbm/`, Unity dùng riêng `T_Palette_Main.png`) | như trái |

- Animation: mỗi action đẩy thành **một NLA strip** đặt tên `A_<Nhân vật>_<Clip>` trước khi xuất; không bật đồng thời NLA Strips và All Actions (sinh clip trùng). Blender 4.4+/5.x dùng **action slots** — `inspect_model.py` liệt kê slot để chắc mỗi action gán đúng armature.
- Trước khi xuất script kiểm: không còn object ẩn/camera/light; mesh tĩnh có transform đã áp; tris và bone trong ngân sách ART_BIBLE §9 (nhân vật ≤ 6k tris, ≤ 65 bone).
- Tên file theo ART_BIBLE §10: `SM_Prop_Barrel.fbx`, `SK_Robot_Archer.fbx`.
- GLB: chỉ khi gói gốc là glTF và giữ nguyên tốt hơn; cần package glTFast (CL-1 duyệt). Mặc định quy đổi sang FBX.

## 6. Animation và retarget

- Ưu tiên gói nhân vật **có sẵn clip** ART_BIBLE §4; thiếu clip → tween Unity trước.
- Clip `Attack` phải có Animation Event `OnHitFrame` (gắn trong importer Unity, ghi số khung trong notes register).
- Socket `muzzle` (điểm xuất tên/đạn pháo/băng), `head`, `back` (phụ kiện nâng cấp Lv3): ưu tiên bone/empty có sẵn; không có → `add_sockets.py`.
- Rig: `Generic` cho robot/quái chibi; robot cùng bộ chia sẻ clip bằng **Avatar Definition = Copy From Other Avatar** (avatar của robot gốc).
- Mixamo (chỉ CL-1 tải, tài khoản Adobe): rig humanoid 65 bone → import `Humanoid` nếu nhân vật đích là humanoid; chibi đầu to thường lệch tỉ lệ → kiểm kỹ, chấp nhận chỉ khi qua ArtCheck.
- Retarget rig khác nhau bằng addon (Rokoko, Auto-Rig): cần cài thêm → **CL-1 duyệt**. Ghi nguồn clip vào register.
- 30 fps; Root motion tắt (di chuyển bằng code).

## 7. Blender MCP (công cụ chính qua Antigravity — P-32, P-33 rev 2, P-35)

- **Blender MCP** là công cụ chính của GM-1 trong Antigravity để dựng và tinh chỉnh model 3D **trực tiếp trong cửa sổ Blender 5.3 PM đang mở** (không dùng `blender --background` để dựng model chính).
- Chỉ dùng các công cụ dựng/kiểm tra: `execute_blender_code`, `get_scene_info`, `look`, `get_addon_status`.
- Quy trình dựng mỗi model: đặt Reference Image từ `docs/art/concepts/3d/`, dựng camera khớp góc concept, tinh chỉnh tối thiểu **4 vòng so sánh** (`compare_01..NN.webp` cạnh concept) cho tới khi hình khối/tỉ lệ/màu sắc/chi tiết khớp concept, sau đó lưu bản gốc `.blend` vào `art/blender/<nhóm>/<Tên>.blend` (LFS) và xuất FBX sang `unity/Assets/_Project/Art/Models/<Nhóm>/`.
- **Chưa được dùng** các công cụ sinh AI hoặc tải asset ngoài (`generate_3d`, `generate_image`, `generate_gaussian_world`, `generate_video`, `search_assets`, `import_asset`) cho tới khi PM chốt license (Q-27).

## 8. Kiểm chứng trong Unity

1. Đặt file xuất vào `unity/Assets/_Project/Art/Models/<Nhóm>/`.
2. Áp **Import Preset** (tạo ở M0, `Assets/_Project/Art/Presets/`):
   - `IP_Model_Static`: Scale Factor 1, Convert Units bật, Read/Write tắt, Lightmap UV tắt, Materials = None/External, Animation tắt.
   - `IP_Model_Character`: như trên + **Bake Axis Conversion** bật, Rig Generic, Avatar Create From This Model (robot gốc) hoặc Copy From Other Avatar (robot cùng bộ), Import Animation bật, Compression Optimal, loop theo ART_BIBLE §4.
   - `IP_Texture_Albedo`: sRGB, max 1024, BC7, mip bật.
3. Tạo prefab/variant, gán material `M_*` dùng shader stylized chung.
4. Mở `Assets/_Project/Scenes/Dev/ArtCheck.unity`, đặt cạnh robot + nhà mẫu, chụp 1920×1080 lưu `docs/art/checks/<asset-id>-<ngày>.png` (≤ 300 KB).
5. Ghi kết quả ArtCheck (ART_BIBLE §12) vào `notes` của register; đạt → `verified`.

## 9. Tiết kiệm token

- Viết script một lần, chạy nhiều lần; không thao tác tương tác dài từng bước.
- Đọc model bằng `inspect_model.py` (vài dòng), không dump cảnh/JSON lớn.
- Xử lý theo lô bằng `presets/<plan>.json`.
- Không chụp viewport Blender để "xem thử"; kiểm hình cuối trong Unity (§8).
- Không dựng model từ đầu khi chưa có quyết định GAP của CL-1.
- Báo cáo chỉ gồm: lệnh đã chạy, dòng `OK`, đường dẫn ảnh ArtCheck.
