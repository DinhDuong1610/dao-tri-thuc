# Blender pipeline (GM-1)

Blender 5.3: `C:/Program Files/Blender Foundation/Blender 5.3/blender.exe`. Chuẩn đầu ra: [ART_BIBLE.md](ART_BIBLE.md) §4, §8–§10. Asset gốc lấy theo [ASSET_SOURCING.md](ASSET_SOURCING.md).

## 1. Nguyên tắc dựng model 3D (D-24, P-33)

Toàn bộ model 3D của dự án **tự dựng bằng script Python trong Blender** (không tải gói asset 3D sẵn). Thứ tự ưu tiên thao tác:

1. **Dựng model bằng script tái lập được (`tools/blender/models/**`)**: chạy được cả qua Blender MCP (`execute_blender_code`) và headless (`blender -b --factory-startup --python ...`), dùng chung thư viện `tools/blender/lib/` và palette `T_Palette_Main.png` (`M_Palette_Main`).
2. **Biến thể nhẹ trong Unity**: đổi màu/emissive nâng cấp Lv2/Lv3, gắn phụ kiện socket, tween animation (bob, squash, lắc, scale-pop) khi không cần rig riêng.
3. **Kiểm tra trực quan bằng Blender MCP (`look`) và `preview/preview.py`**: căn chỉnh hình khối bo tròn, tỉ lệ và màu sắc khớp ảnh concept trước khi xuất FBX.

## 2. Bố cục thư mục

| Đường dẫn | Nội dung | Vào git? |
| --- | --- | --- |
| `tools/blender/lib/` | Thư viện dựng khối bo cạnh, gán UV palette, đo stats, kiểm ngân sách P-34, xuất FBX | Có |
| `tools/blender/palette/` | `palette.json` + `make_palette.py` sinh `T_Palette_Main.png` tất định | Có |
| `tools/blender/preview/` | `preview.py` dựng cảnh EEVEE đúng camera/ánh sáng ART_BIBLE §5/§7 và xuất 4 góc | Có |
| `tools/blender/models/` | Script dựng từng model (`buildings/`, `props/`, `characters/`, `environment/`) | Có |
| `tools/blender/README.md` | Hướng dẫn chạy nhanh (headless & MCP) | Có |
| File `.blend` trung gian | Dựng lại hoàn toàn từ script | **Không commit** |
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
| `palette/make_palette.py` | Sinh `T_Palette_Main.png` (512×512, lưới 16×16 ô, 59 token B2) từ `palette.json`, in SHA-256 | `--palette`, `--out` |
| `lib/palette_utils.py` | Tải `palette.json`, tạo `M_Palette_Main` (nhựa lì B2), gán UV vào giữa ô màu | `load_palette`, `get_palette_uv`, `get_or_create_palette_material`, `paint` |
| `lib/brick_utils.py` | Khối gạch B2 theo ART_BIBLE §2.1 (`1U=0.20 m`, `1P=0.08 m`, `1B=0.24 m`), núm 8 cạnh thấp tam giác, lát tường/mái | `brick`, `plate`, `slope`, `round_brick`, `lay_brick_wall`, `lay_roof_tiles` |
| `lib/mesh_utils.py` | Dọn scene, khối mượt/bổ trợ (`box`, `cylinder`, `roof_prism`, `wedge`, `sphere`, `arch_door`), gộp mesh & đặt pivot giữa đáy | `clear_scene`, `make_*`, `join_objects` / `merge` |
| `lib/export_utils.py` | Thống kê tris/verts/dims, kiểm ngân sách P-34 rev 2, xuất FBX không nhúng texture (`path_mode="AUTO"`) | `stats`, `check_budget`, `export_fbx` |
| `preview/preview.py` | Cảnh EEVEE chuẩn ART_BIBLE §5/§7 (FOV 32°, pitch 52°, yaw 45°, nắng chiều + bóng xanh-tím), xuất 4 ảnh WebP 1920×1080 | `--fbx`, `--out`, `--prefix`, `render_previews` |
| `models/buildings/house.py` | Dựng và xuất `SM_Bld_House.fbx` theo ngôn ngữ gạch B2 (1×1 ô ≤ 2×2 m, cao 4–5 m, 3–6k tris, 1 material) | `--out`, `--preview-dir`, `build_house` |

Mọi script không phụ thuộc addon ngoài, chạy lặp lại được cả trong Blender MCP lẫn headless `--factory-startup`.

## 5. Xuất FBX cho Unity

**Quy ước trong Blender**: model nhìn về **−Y**, **Z lên**, unit Metric, scale 1.0, pivot (0,0,0) ở giữa đáy.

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

## 7. Blender MCP (công cụ chính qua Antigravity — P-32, P-35)

- **Blender MCP** là công cụ chính của GM-1 trong Antigravity để dựng và kiểm tra model 3D trực tiếp trên Blender 5.3.
- Chỉ dùng các công cụ dựng/kiểm tra: `execute_blender_code`, `get_scene_info`, `look`, `get_addon_status`.
- Mọi model phải lưu thành script Python tái lập được trong `tools/blender/models/` (P-33) và chạy lại được bằng headless `--factory-startup` cho CL-1/CL-2 review qua diff.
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
