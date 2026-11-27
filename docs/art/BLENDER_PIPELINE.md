# Blender pipeline (GM-1)

Blender 5.3: `C:/Program Files/Blender Foundation/Blender 5.3/blender.exe`. Chuẩn đầu ra: [ART_BIBLE.md](ART_BIBLE.md) §4, §8–§10. Asset gốc lấy theo [ASSET_SOURCING.md](ASSET_SOURCING.md).

## 1. Khi nào dùng Blender

Thứ tự ưu tiên (rẻ → đắt):

1. **Trong Unity**: prefab variant, material dự án, đổi màu, scale; animation thiếu → **tween** (bob, squash, lắc, scale-pop). Không cần Blender.
2. **Blender headless có script**: đổi màu/material hàng loạt, chuẩn hóa scale/pivot, giảm poly, gộp mesh, thêm bone/empty `muzzle`, xuất lại FBX.
3. **Blender tương tác** (phiên Gemini tương tác hoặc blender-mcp): sửa hình nhỏ, ghép phụ kiện từ gói đã duyệt, kiểm rig.
4. **Dựng model mới**: phương án cuối, qua thủ tục GAP (ASSET_SOURCING §6), **CL-1 quyết**.

## 2. Bố cục thư mục

| Đường dẫn | Nội dung | Vào git? |
| --- | --- | --- |
| `tools/blender/` | Script Python + `README.md` ngắn | Có |
| `tools/blender/presets/` | JSON (map màu, map material, kế hoạch lô) | Có |
| `D:/IT/TRAINING/UNITY/dtt-asset-sources/<asset-id>/` | Gói gốc (fbx/glb/blend) | Không |
| `D:/IT/TRAINING/UNITY/dtt-asset-sources/_work/<asset-id>/*.blend` | File `.blend` làm việc | **Không**; tái tạo được bằng script từ gói gốc |
| `unity/Assets/_Project/Art/Models/<Nhóm>/` | FBX xuất cho Unity | Có (LFS) |

Ngoại lệ: model tự dựng (bước 4) → `.blend` lưu `art-src/blender/<asset>.blend` qua LFS, chỉ khi CL-1 đồng ý và file < 20 MB.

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

## 4. Script chuẩn (tạo dần trong `tools/blender/`)

| Script | Việc | Tham số chính |
| --- | --- | --- |
| `inspect_model.py` | In tris, kích thước, số bone, material, action/slot | `--in` |
| `recolor.py` | Đổi màu theo map `material → hex` hoặc thay palette atlas | `--in --out --map presets/<x>.json` |
| `material_swap.py` | Thay material gốc bằng placeholder tên `M_<...>` (Unity remap sang material dự án) | `--in --out --map` |
| `normalize.py` | Scale về chiều cao đích, pivot giữa-đáy, đặt tên `SM_/SK_` | `--in --out --height 1.2 --name` |
| `decimate.py` | Decimate Collapse giữ UV, báo tris trước/sau | `--in --out --ratio` / `--target-tris` |
| `merge_props.py` | Gộp mesh tĩnh cùng material | `--in --out` |
| `add_sockets.py` | Thêm empty/bone `muzzle`, `head`, `back` theo JSON vị trí | `--in --out --sockets presets/<x>.json` |
| `export_unity.py` | Xuất FBX theo §5 | `--in --out --kind static\|character` |
| `batch.py` | Chạy chuỗi bước cho cả thư mục | `--plan presets/<plan>.json` |

Mỗi script ≤ 150 dòng, docstring đầu file ghi cách gọi, không phụ thuộc addon ngoài.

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
| Path mode | `Copy`, Embed Textures tắt (texture xuất riêng `T_*.png`) | như trái |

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

## 7. blender-mcp (tùy chọn)

- Điều khiển Blender đang mở qua MCP. **Cần cài addon** blender-mcp + cấu hình MCP server trong Gemini CLI/Antigravity; **chưa thiết lập** — PM/CL-1 quyết khi có nhu cầu thật; CL-1 kiểm nguồn addon trước khi cài.
- Chỉ dùng cho chỉnh sửa trực quan ngắn; thao tác lặp lại phải chuyển thành script.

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
