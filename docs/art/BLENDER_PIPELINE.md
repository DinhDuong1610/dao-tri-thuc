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
| `models/buildings/house.py` | Script lịch sử (T-120b). **Bản gốc hiện tại của công trình là file `.blend` tại `art/blender/buildings/`** (P-33 rev 2): `SM_Bld_House.blend` (T-120c), `SM_Bld_TownHall_L2.blend`, `SM_Bld_Barracks_L1.blend`, `SM_Bld_Storage_L1.blend` (T-122), `SM_Bld_TownHall_L3.blend`, `SM_Bld_TownHall_L4.blend`, `SM_Bld_Workshop_L1.blend`, `SM_Bld_Workshop_L2.blend`, `SM_Bld_Workshop_L3.blend` (T-126a), `SM_Bld_Barracks_L2.blend`, `SM_Bld_Barracks_L3.blend`, `SM_Bld_Storage_L2.blend`, `SM_Bld_Storage_L3.blend`, `SM_Bld_Dock.blend`, `SM_Bld_Watchtower.blend`, `SM_Bld_Crystal.blend`, `SM_Bld_Tree.blend`, `SM_Bld_Crate.blend` (T-126b). | — |
| `models/environment/*.py` | Script lịch sử (T-121). **Bản gốc hiện tại của bộ Đảo chuẩn 24×14 (6 FBX + `scatter_standard.json`) là file `.blend` tại `art/blender/environment/Island_Standard.blend` (T-121b, P-33 rev 2)** dựng trực tiếp qua Blender MCP. | — |

Mọi script không phụ thuộc addon ngoài, chạy lặp lại được cả trong Blender MCP lẫn headless `--factory-startup`.

## 5. Xuất FBX cho Unity

**Quy ước trong Blender**: model nhìn về **−Y**, **Z lên**, unit Metric, scale 1.0, pivot (0,0,0) ở giữa đáy.

### 5.1. Quy ước tọa độ đảo chuẩn (`T-121` / `T-121b` — sân 24×14, P-33 rev 2)
- **Đã kiểm trong Unity (CL-1, 10/12)**: đặt FBX đảo ở `(0,0,0)` → **Unity X = x mm/1000, Unity Z = y mm/1000, Unity Y = độ cao** (không lật trục). Code gameplay dùng cùng công thức.
- **Bản gốc `.blend`, scatter & centerline JSON**: `art/blender/environment/Island_Standard.blend` (các collection tách bộ phận `T121b_IslandBase`, `T121b_Path`, `T121b_Gate`, `T121b_Pedestal`, `T121b_Nature`, `T121b_Studio`), `art/blender/environment/scatter_standard.json` (`[{model, posM:[x,y], rotDeg, scale}]` cho 20 `SM_Env_Palm` + 34 `SM_Env_Bush`), và `art/blender/environment/path_standard_centerline.json` (`{"pointsMm":[[x,y],...]}` lấy mẫu mỗi `0,5 m` cho đường quái uốn S mềm).
- Chuyển đổi hệ đo: mm `(x, y)` trong `content/config/island.json` & `combat.json` → Blender `(x/1000, y/1000, 0)` m.
- Gốc `(0, 0, 0)` = góc ngoài ô `[0, 0]` của lưới `24 × 14` ô (`48 × 28 m`), mặt cỏ chơi được phẳng tuyệt đối ở **`Z = 0`**, mực biển preview ở `Z = -3,0 m`.
- **`SM_Env_IslandBase`** (gộp chung 2 mesh `SM_Env_IslandBase_LOD0` + `SM_Env_IslandBase_LOD1` ~50% trong cùng 1 file `SM_Env_IslandBase.fbx` để Unity `ArtImportPostprocessor` tự dựng `LODGroup`) và **`SM_Env_Path_Standard`** (đường đá lát bo cong bán kính 2,1 m + quảng trường đá trước Nhà chính, nhô ≤ 0,046 m) xuất với **pivot tại gốc `(0, 0, 0)`**.
- **`SM_Env_Pedestal`** (2,0 × 2,0 × 0,465 m) xuất với **pivot giữa đáy**; Unity sinh 5 bản tại `slots[].posMm`. Slot material: `0 = M_Palette_Main`, `1 = M_Palette_Main_Emissive` (vòng viền cyan `select-glow`).
- **`SM_Env_Gate`** (lòng cổng 3,6 m, đầu quái có sừng cong cao 7,9 m) xuất với **pivot giữa đáy**, mặt chính hướng `−Y` chuẩn chung; đặt tại `(0, 7000)` mm xoay `rot_z = +90°` trong Blender (tương ứng hướng vào trục `+X` của đảo).
- **`SM_Env_Palm`** và **`SM_Env_Bush`**: mượt stylized không đế núm, **pivot giữa đáy**, đặt theo `art/blender/environment/scatter_standard.json`.
- **Đạn PvE (`art/blender/props/Projectiles.blend`, T-129)**: `SM_Proj_Arrow` (364 tris), `SM_Proj_Cannonball` (484 tris), `SM_Proj_IceShard` (244 tris) xuất vào `unity/Assets/_Project/Art/Models/Projectiles/`, **pivot tâm khối `(0,0,0)`**, mũi/mặt trước hướng **`+Y` Blender** (khi xuất FBX `-Z Forward, Y Up` với `bake_space_transform=True` tương ứng hướng **`-Z` Unity**; trong Unity xoay theo hướng bay bằng `Quaternion.LookRotation(-velocity)` hoặc đặt mesh con xoay Y `180°`).
- **Cổng quái phát sáng & Cúp/Huy chương (`art/blender/props/MonsterPortal.blend`, `Trophies.blend`, T-129)**: xuất vào `unity/Assets/_Project/Art/Models/Props/`, **pivot giữa đáy `Z = 0`**. `SM_Prop_MonsterPortal` (750 tris) dùng chung gốc tọa độ `(0,0,0)` với `SM_Env_Gate` (gắn cùng vị trí & xoay để khớp lòng vòm `3,52 × 3,79 m`). 3 cúp (`SM_Prop_Trophy_{Gold,Silver,Bronze}`, 1.052 tris, cao `1,20 m`) và 3 huy chương (`SM_Prop_Medal_{Gold,Silver,Bronze}`, 440 tris, Ø `0,50 m`) dùng 1 material `M_Palette_Main` và các token sẵn có (`metal-gold`, `silver-trim`, `bronze-trim`, `brick-red`, `roof-blue`, `wood`).
- **Bản đồ khu vực 16 đảo (`art/blender/region/Region.blend`, T-130)**: xuất 10 FBX vào `unity/Assets/_Project/Art/Models/Region/` (tổng 16 đảo bậc 4 + 1 vòng + 1 cờ = `98.460 tris ≤ 150k`). 4 đảo thu nhỏ (`SM_Region_Isle_A..D`, 1.432–1.620 tris, Ø 10,2–12,6 m, 1 mat `M_Palette_Main`, có dải vách đá/đất ấm phân tầng cao ~1,2 m) có **pivot mặt nước `Z = 0`** và **mặt cỏ phẳng giữa đồng nhất ở cao độ `1,65 m`** (vừa cụm `≤ 6×6 m`). 4 cụm công trình theo bậc (`SM_Region_Tier_1..4`, 1.252 / 1.824 / 3.170 / 4.514 tris) và cờ (`SM_Region_PlayerFlag`, 100 tris, cao `6,95 m`) có **pivot mặt cỏ `Z = 0`** (khi đảo đặt ở scale `s`, đặt cụm/cờ tại `Unity Y = 1,65 × s` cùng scale `s`). Vòng sáng đảo của em (`SM_Region_PlayerRing`, 216 tris, Ø `16,3 m`, `M_Palette_Main_Emissive` màu `select-glow`) có **pivot mặt nước `Z = 0`** (scale `s` theo đảo). Biển rộng không xuất mesh — Unity dùng shader nước T-133 trên mặt phẳng tối thiểu `280 × 240 m` đặt quanh tâm `(10, 0, 0)`.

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

- **Robot quân ta (`art/blender/characters/Robot.blend`, T-123)**:
  - **Rig Generic chung (`ARM_Robot`)**: **14 bone** (`≤ 40`, skin cứng **1 bone/đỉnh**): `root`, `hips`, `torso`, `head`, `arm_L`, `hand_L`, `arm_R`, `hand_R`, `leg_L`, `leg_R` + 4 bone socket `head_socket` (con `head`), `back_socket` (con `torso`), `weapon_socket` (con `hand_R`), `muzzle` (con `weapon_socket`, đầu mũi nỏ). Tất cả 14 bone bật `use_deform = True` để FBX exporter (`use_armature_deform_only=True`) giữ nguyên socket.
  - **4 clip chuẩn (30 fps, NLA Strips bật, All Actions tắt, Root Motion tắt)**:
    - `A_Robot_Idle`: khung `1–61` (2,00 s, **loop**, khung 1 = khung 61).
    - `A_Robot_Attack`: khung `1–25` (0,80 s, không loop, **`OnHitFrame = 12`** tại 0,40 s).
    - `A_Robot_Hit`: khung `1–11` (0,33 s, không loop).
    - `A_Robot_Die`: khung `1–31` (1,00 s, không loop, giữ khung cuối nằm ngửa).
  - Các vai robot (9 biến thể 3 vai × 3 mức P-16: `SK_Robot_Archer` [Lv1], `SK_Robot_Archer_Lv2/3`, `SK_Robot_Cannon_Lv1/2/3`, `SK_Robot_Frost_Lv1/2/3`, T-123 & T-127) dùng **cùng khung xương `ARM_Robot` (14 bone) và 4 clip**; trong Unity dùng `Rig = Generic`, `Avatar Definition = Create From This Model` (cho `SK_Robot_Base`) hoặc `Copy From Other Avatar` (cho các vai/mức khác). Vị trí & bone cha của socket `muzzle` theo vai:
    - **Xạ thủ (`Archer` Lv1–Lv3)**: cha `weapon_socket`, tọa độ đầu nỏ `(-0.248, -0.823, 0.375)`.
    - **Pháo thủ (`Cannon` Lv1–Lv3)**: cha `torso` (gắn đầu nòng pháo vai), Lv1 `(-0.415, -0.555, 1.435)`, Lv2 `(-0.430, -0.595, 1.455)`, Lv3 `(-0.445, -0.590, 1.485)`.
    - **Pháp sư băng (`Frost` Lv1–Lv3)**: cha `weapon_socket` (đầu tinh thể trượng), Lv1 `(-0.555, -0.180, 1.790)`, Lv2 & Lv3 `(-0.560, -0.175, 1.970)`.
- **Quái Minifigure & Bigfig (`art/blender/characters/Monster.blend`, T-124 & T-128)**:
  - **Rig Generic chung (`ARM_Monster`)**: **12 bone** (`≤ 40`, skin cứng **1 bone/đỉnh**): trùng bộ tên bone chính với Robot — `root`, `hips`, `torso`, `head`, `arm_L`, `hand_L`, `arm_R`, `hand_R`, `leg_L`, `leg_R` — cộng 2 bone socket `head_socket` (con `head`, đỉnh đầu gắn hiệu ứng/thanh máu) và `hit_socket` (con `torso`, giữa ngực làm điểm đạn trúng). Tất cả 12 bone bật `use_deform = True` để FBX exporter (`use_armature_deform_only=True`) giữ nguyên socket. Cả 3 FBX (`SK_Monster_Normal.fbx`, `SK_Monster_Fast.fbx`, `SK_Monster_Tank.fbx`) đều xuất với tên armature **`ARM_Monster`** và cùng bộ tên clip **`ARM_Monster|A_Monster_{Walk,Hit,Die,Idle}`** để Unity dùng chung Animator Controller.
  - **4 clip chuẩn theo từng loại quái (30 fps, NLA Strips bật, All Actions tắt, Root Motion tắt)**:
    - **Quái Thường (`SK_Monster_Normal`, cao 1,888 m, 1,5 m/s)**: `A_Monster_Walk` (`1–25`, 0,80 s, loop, bước **`1,15 m/chu kỳ`**, `animator.speed ≈ 1,04`), `A_Monster_Hit` (`1–11`, 0,33 s), `A_Monster_Die` (`1–28`, 0,90 s), `A_Monster_Idle` (`1–61`, 2,00 s, loop).
    - **Quái Nhanh (`SK_Monster_Fast`, cao 1,679 m, 2,6 m/s)**: dùng chung tỉ lệ rig thu gọn `0,875×` (scale 1.0 đã áp); `A_Monster_Walk` (`1–21`, 0,67 s, loop, dáng chạy lao người về trước `+22°`, chân vung `±44°`, bước **`1,25 m/chu kỳ`**, `animator.speed ≈ 1,39`), `A_Monster_Hit` (`1–11`, 0,33 s), `A_Monster_Die` (`1–28`, 0,90 s), `A_Monster_Idle` (`1–61`, 2,00 s, loop).
    - **Quái Trâu Bigfig (`SK_Monster_Tank`, cao 2,780 m, 0,9 m/s)**: armature tỉ lệ Bigfig riêng nhưng xuất cùng tên `ARM_Monster` + 12 bone trùng tên; `A_Monster_Walk` (`1–31`, 1,00 s, loop, dáng dậm chân nặng nề lắc vai, chân vung `±24°`, bước **`1,38 m/chu kỳ`**, `animator.speed ≈ 0,65`), `A_Monster_Hit` (`1–11`, 0,33 s, lắc nhẹ kiểu giáp dày), `A_Monster_Die` (`1–31`, 1,00 s, đổ ầm nằm ngửa giữ khung cuối), `A_Monster_Idle` (`1–61`, 2,00 s, loop).
- Clip `Attack` phải có Animation Event `OnHitFrame` (gắn trong importer Unity, ghi số khung trong cột `notes` của `ASSET_REGISTER.csv`).
- Thiếu clip bổ sung (`Spawn`, `Victory`…) → ưu tiên tween rẻ trong Unity trước.
- Mixamo (chỉ CL-1 tải, tài khoản Adobe) / Retarget addon ngoài: chỉ dùng khi có quyết định riêng của CL-1; ghi nguồn clip vào register.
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
