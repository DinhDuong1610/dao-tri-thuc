# Backlog

Cập nhật 28/11/2026 (sau rà soát vòng 1). Khi task được chọn, CL-1 viết spec `docs/ai/tasks/T-xxx.md` theo [mẫu](../ai/TASK_TEMPLATE.md). Cỡ (ước tính, chưa gồm vòng review và thời gian chờ PM): **S** ≤ nửa ngày agent, **M** ≤ 1 ngày. Không còn task L — đã tách. Task cần PM duyệt: nhân ×1.5.

"Vùng file" = vùng sở hữu; hai task song song không trùng vùng. `CO` = worktree `--code-only`.

## M0 — Nền móng (≈ 5–6 ngày)

| ID | Việc | Lane | Phụ thuộc | Vùng file | Tiêu chí hoàn thành | Cỡ |
| --- | --- | --- | --- | --- | --- | --- |
| G0a | PM trả lời Q-01…Q-06, Q-15 (ngày 1) | PM, CL-1 | – | `docs/ai/**` | DECISIONS cập nhật | S |
| T-001 | Kiểm kê đĩa (WizTree/du), liệt kê top-20 thư mục lớn, PM chọn xóa/dời; dời cache npm/NuGet/Unity/Asset Store/UPM sang `D:/IT/TRAINING/UNITY/dtt-cache` | PM + CL-1 | – | ngoài repo | D: ≥ 25 GB trống, C: ≥ 10 GB; cache không ở C: | S |
| T-002 | Git: `main` + `dev`, `setup-git.sh`, hook; repo GitHub riêng tư (Q-05) | CL-1 | – | root | Push `dev`; LFS đúng đuôi; hook chặn file thiếu `.meta` (thử) | S |
| T-003 | Script agent (`new-worktree`, `codex-task`, `gemini-task`, `ai-status`) — chạy thử thật với từng hồ sơ (restore NuGet trong sandbox, Gemini `web_fetch` headless) | CL-1, review CL-2 | T-002 | `tools/agents/**` | Mỗi script chạy 1 lần thành công; lỗi ghi vào RETRO | S |
| T-012 | CI GitHub Actions: `dotnet build/test/format sim` (lfs: false); khung job backend (setup Supabase CLI + Deno phiên bản cố định, `supabase start` trên runner, `db reset`, `test db`, `deno test`, `stop`; không chạm project cloud) và web | CL-2 | T-002 (cần remote, Q-05) | `.github/workflows/**` | CI xanh trên `dev` | S |
| T-013 | `tools/unity/gen-meta.py` + `tools/unity/run-tests.ps1` (batchmode, phát hiện project đang mở/thiếu license) | CL-2 | T-002 | `tools/unity/**` | Sinh `.meta` hợp lệ; run-tests chạy trên project mẫu | S |
| T-010 | `docs/design/GAME_RULES.md` chính thức (từ legacy + DECISIONS): học/chấm, tiếp viện + **nâng quân trong trận**, PvE, kinh tế, đảo, contest, luyện tập; bảng tham số → `content/config/*.json` | CL-1 | G0a | `docs/design/**`, `content/config/**` | **PM trả lời "duyệt"** (hạn 1 ngày; quá hạn → QUESTIONS) | M |
| T-011 | `docs/tech/DATA_MODEL.md` (ERD) + `docs/tech/API_CONTRACT.md` (RPC/Edge Function, DTO, mã lỗi, idempotency) bản nháp | CL-1 + CX-2 | T-010 (song song) | `docs/tech/**` | CX-1/CX-3 dựng mock được từ hợp đồng | M |
| T-005 | `sim/` (mỗi project một thư mục, `EnableDefaultCompileItems=false`): 2 thư viện netstandard2.1/C# 9 link nguồn `Domain/`, `Application/` + Tests net10.0 (P-24) + shim `IsExternalInit`; tạo `unity/Assets/_Project/` + `Scripts/{Domain,Application}/` kèm `DaoTriThuc.Domain.asmdef`, `DaoTriThuc.Application.asmdef` (noEngineReferences) và mọi `.meta` (gen-meta) | CX-1 (vòng thử đầu tiên) | T-002, T-013 | `sim/**`, `unity/Assets/_Project.meta`, `unity/Assets/_Project/Scripts.meta`, `unity/Assets/_Project/Scripts/{Domain,Application}/**` | `dotnet test` xanh; file `record struct` cố ý → build lỗi; hook pre-commit qua | S |
| T-004a | Khung Unity viết tay từ template URP có sẵn (`D:/6000.0.85f1/Editor/Data/Resources/PackageManager/ProjectTemplates/com.unity.template.3d-cross-platform-*.tgz` → `package/ProjectData~`): `Packages/manifest.json` (URP 17.0.4, test-framework 1.6.0, ugui 2.0.0, inputsystem 1.20.0, nuget.newtonsoft-json 3.2.2 + module tường minh: uielements, ui, imgui, jsonserialize, physics, animation, audio, particlesystem, unitywebrequest; bỏ visualscripting, collab-proxy, timeline), `ProjectSettings` (Force Text `m_SerializationMode: 2`, line endings Unix, Enter Play Mode chỉ tắt domain reload, Visible Meta, Mono, Input System), asmdef Infrastructure/Presentation/Tests, script Editor `DaoTriThuc.EditorTools.ProjectBootstrap.Run` (tạo PanelSettings 1280×720 Scale With Screen Size, scene Boot, Build Settings, smoke build), test EditMode mẫu | CX-3 (vòng thử đầu tiên) | T-005, T-013, G0a (Q-02) | `unity/**` trừ vùng T-005 | File đúng spec; CL-2 chạy được T-004b không sửa tay | M |
| T-004b | Chạy `Unity.exe -batchmode -quit -projectPath <wt>/unity -executeMethod DaoTriThuc.EditorTools.ProjectBootstrap.Run -logFile -`, sửa lỗi import, chạy `run-tests.ps1`, smoke build; commit file Editor sinh (`packages-lock.json`, `.asset`) | CL-2 | T-004a | `unity/**` | Editor mở sạch; EditMode pass; `.exe` chạy được | S |
| T-006 | Unity MCP cho checkout tích hợp + `tools/unity/capture.ps1` | CL-2 | T-004b | `unity/Packages/manifest.json`, `.mcp.json`, `tools/unity/**` | CL-2 đọc Console, chụp Game view | S |
| S-01 | Project Supabase **dev trên cloud** (PM tạo, Q-03) + CI chạy migration mẫu + pgTAP + deno test | CX-2 (vòng thử đầu tiên) | T-012, G0a | `backend/**`, `.github/workflows/backend.yml` | Job backend xanh | S |
| S-02 | Đăng nhập username+PIN qua Edge Function + gọi 1 RPC từ Unity Sandbox | CX-2 + CX-3 | S-01, T-004b | `backend/supabase/functions/auth-login/**`, `unity/Assets/_Project/Sandbox/**` | Đăng nhập thật từ Unity; lỗi sai PIN hiển thị | M |
| S-03 | Sim tất định tối thiểu + log lệnh + audit (ARCHITECTURE §5) | CX-1 | T-005 | `sim/**`, `Domain/Combat/Core/**` | 100 lượt chạy lại khớp; log bị sửa → audit báo | M |
| S-04 | Cảnh thử: URP + soft-lit + FontAsset tiếng Việt (gõ Telex/VNI) + gói **CC0 tải không cần tài khoản** | GM-1 | T-004b | `unity/Assets/_Project/Sandbox/Art/**` | Ảnh 5 độ phân giải + fps; xác nhận URP | M |
| T-101a | Rà soát asset: **môi trường + công trình** (mọi nguồn × ≤ 5 từ khóa, `search-log.csv`, thumbnail URL; trang JS ghi `js-only`) | GM-1 (vòng thử đầu tiên; thử `web_fetch` headless trước) | Q-04 | `docs/art/research/**` | ≥ 15 ứng viên `C-ENV-*`/`C-BLDG-*`; log đủ nguồn | M |
| T-014 | Khung `docs/plan/ACCEPTANCE.md` (ca kiểm từ bất biến, luồng chính) | CL-2 soạn, CL-1 commit (P-21) | T-010 | `docs/plan/ACCEPTANCE.md` | Dùng làm tiêu chí G2 | S |
| G0b | Trình gate G0b (cuối M0) | CL-1 | các mục trên | `docs/**` | PM chốt | S |

## M1 — Giai đoạn 3D + UX-UI (GM-1 qua Antigravity + Blender MCP; CX-3 phía Unity) (≈ 5 tuần, song song M2/M3/M4)

Viết lại 09/12/2026 theo D-24 (model 3D tự dựng bằng Blender MCP) và P-34 rev 2 (ngân sách theo máy PM: Intel Iris Xe). Thay toàn bộ nhánh "thu thập gói asset" cũ (T-101a/b, T-102…T-106c, T-107). UI kit, font, âm thanh vẫn lấy nguồn miễn phí (D-23) trong T-101c. GM-1 làm tuần tự trong `dtt-wt/GM1-slot` (`agy-task.sh`); CX-3 làm phần Unity song song.

**Quy tắc chung cho mọi task model**: dựng bằng script Blender (`tools/blender/models/<nhóm>/<asset>.py`, chạy lại ra đúng model), xuất FBX theo BLENDER_PIPELINE §5 vào `unity/Assets/_Project/Art/Models/<Nhóm>/`, ảnh render 3 góc + ảnh cạnh concept trong `docs/ai/reports/T-xxx/`, báo cáo ghi số tam giác/material/texture từng model so với P-34.

### 3D-C Concept & duyệt toàn bộ (D-25) (≈ 1–2 tuần, **trước mọi task dựng model**) → gate GC

| ID | Việc | Lane | Phụ thuộc | Vùng file | Tiêu chí hoàn thành | Cỡ |
| --- | --- | --- | --- | --- | --- | --- |
| T-140 | **Phỏng vấn PM** (tương tác trong Antigravity, minh họa bằng ảnh A/B/C) → `docs/art/CONCEPT_BRIEF.md` + style prompt chuẩn | GM-1 + PM | – | `docs/art/CONCEPT_BRIEF.md`, `docs/art/concepts/brief/**` | PM nói "chốt brief" | M |
| T-141 | **Ảnh concept mọi asset 3D** theo lô (KEY+ENV → BLD → CHR → PROP/FX) + `docs/art/CONCEPT_BOARD.md` | GM-1 | T-140 | `docs/art/concepts/3d/**`, `CONCEPT_BOARD.md` | PM duyệt từng lô | L |
| T-142 | **Ảnh giao diện mọi màn** (game + web + UI-KIT) theo lô | GM-1 | T-140, T-141 lô 1 | `docs/art/concepts/ui/**`, `CONCEPT_BOARD.md` (UI), `tools/ui/mockup/**` | PM duyệt từng lô | L |
| T-143 | Chép quyết định đã duyệt vào ART_BIBLE, UI_STYLE_GUIDE, UX_SPEC; khóa CONCEPT_BOARD | CL-1 (+GM-1) | GC | `docs/art/**`, `docs/ux/**` | Tài liệu khớp ảnh đã duyệt | S |
| GC | **PM duyệt toàn bộ concept** (mọi dòng CONCEPT_BOARD = `đã duyệt`) | PM | T-141, T-142 | – | Mở 3D-1 | – |

### 3D-0 Nền tảng (≈ 3 ngày) — T-120/T-118 đã làm 09/12, review sau GC

| ID | Việc | Lane | Phụ thuộc | Vùng file | Tiêu chí hoàn thành | Cỡ |
| --- | --- | --- | --- | --- | --- | --- |
| T-120 | **Style kit + công cụ**: bảng màu thành texture palette (`T_Palette_Main.png`) + thư viện material Blender dùng chung; scene xem trước Blender đúng ánh sáng/camera ART_BIBLE §5–7; script chung `tools/blender/lib/` (tạo khối bo tròn, gán palette, kiểm ngân sách, xuất FBX); **1 model thử** (Nhà dân `house`) + ảnh cạnh concept 03; cập nhật ART_BIBLE §1–2, §8–9 và BLENDER_PIPELINE theo D-24/P-34 | GM-1 | T-004b | `tools/blender/**`, `docs/art/**`, `unity/Assets/_Project/Art/Models/Buildings/SM_Bld_House*` | Chạy lại script ra cùng model; ảnh 3 góc; tris trong ngân sách; PM xem ảnh nhà thử | M |
| T-118 | **Đường nhập art trong Unity**: `AssetPostprocessor` theo thư mục (scale 1, material dùng palette dự án, Generic rig cho nhân vật, nhận `_LOD0/_LOD1`), material URP stylized dùng chung (`M_Palette_Main`), scene `Scenes/Dev/ArtCheck.unity` (ánh sáng + camera + lưới 2 m + đo tris/batches), script batchmode chụp ArtCheck | CX-3 | T-004b | `unity/Assets/_Project/Editor/Art/**`, `_Project/Art/Materials/**`, `Scenes/Dev/ArtCheck.unity`, `tools/unity/capture*` | FBX của T-120 vào Unity không cần chỉnh tay; ảnh ArtCheck tự sinh bằng batchmode | M |

### 3D-1 Bộ mẫu chuẩn (golden set) (≈ 1 tuần) → gate G1a

| ID | Việc | Lane | Phụ thuộc | Vùng file | Tiêu chí hoàn thành | Cỡ |
| --- | --- | --- | --- | --- | --- | --- |
| T-121 | **Đảo chuẩn**: khối đảo nhiều tầng (biển → cát → vách đá → cỏ) theo lưới 16×10 ô 2 m của `island.json`, đường quái + 5 bệ quân theo layout `standard` của `combat.json`, cổng quái, thác nước | GM-1 | T-120 | `tools/blender/models/environment/**`, `Art/Models/Environment/**` | Đường/bệ khớp tọa độ config (sai lệch ≤ 0,2 m); ảnh từ camera game | M |
| T-122 | **3 công trình khởi đầu**: Nhà chính cấp 2, Doanh trại cấp 1, Kho cấp 1 (đúng footprint `island.json`) | GM-1 | T-120 | `tools/blender/models/buildings/**`, `Art/Models/Buildings/**` | Footprint đúng ô; ảnh cạnh concept 03 | M |
| T-123 | **Robot gốc + Xạ thủ**: thân chibi, rig Generic, socket `muzzle`/`head`/`back`, clip `Idle`/`Attack`/`Hit`/`Die` (keyframe bằng script), màu nhấn vai trò | GM-1 | T-120 | `tools/blender/models/characters/**`, `Art/Models/Characters/Robot*` | Clip đúng ART_BIBLE §4; `OnHitFrame` ghi số khung | M |
| T-124 | **Quái thường**: rig + `Walk`/`Hit`/`Die` | GM-1 | T-123 | như trên, `Art/Models/Characters/Monster*` | như trên | S |
| S-06 | **Spike hiệu năng**: scene đảo chuẩn + 3 công trình + 5 robot + 13 quái + cây/đá rải dày, URP + post theo ART_BIBLE §7; đo fps/tris/batches/VRAM ở 1920×1080 và 1280×720, High/Low, trên máy PM (Iris Xe) | CX-3 (+CL-1 đo) | T-118, T-121…T-124 | `unity/Assets/_Project/Sandbox/Perf/**`, `tools/build/**` | Bảng số đo; CL-1 chốt lại P-34 (rev 3) | S |
| G1a | **PM duyệt bộ mẫu**: ảnh beauty từ Unity cạnh concept 02/03 + bảng hiệu năng | PM | S-06 | – | PM "duyệt bộ mẫu" hoặc góp ý (≤ 2 vòng) | – |

### 3D-2 Sản xuất (≈ 2–3 tuần, sau G1a)

| ID | Việc | Lane | Phụ thuộc | Vùng file | Tiêu chí hoàn thành | Cỡ |
| --- | --- | --- | --- | --- | --- | --- |
| T-125 | Bộ môi trường: cọ ×2, cây tán tròn ×2, thông, bụi hoa ×3, đá ×3, cỏ, hàng rào, đèn cột, cờ banner sách, ruộng rau, đảo xa + mây (LOD cho cây) | GM-1 | G1a | `models/environment/**`, `Art/Models/Environment/**` | Ngân sách P-34; instancing được | M |
| T-126 | Công trình còn lại + cấp: Nhà chính 3/4, Xưởng 1–3, Doanh trại 2/3, Kho 2/3, Bến thuyền (+thuyền), Tháp canh, Nhà dân, Pha lê, Cây trang trí, Thùng hàng — cấp bằng mảnh ghép thêm, không dựng lại | GM-1 | G1a | `models/buildings/**` | Đủ 10 loại × mọi cấp trong `island.json` | L → tách T-126a/b khi giao |
| T-127 | Robot Pháo thủ + Pháp sư băng (phụ kiện vai trò trên khung chung) + phụ kiện Lv3 (ăng-ten/vai giáp/hào quang) cho 3 vai; material variant Lv2 | GM-1 | G1a | `models/characters/**` | 3 vai × 3 mức nhìn; dùng chung clip robot gốc | M |
| T-128 | Quái nhanh + quái trâu (giáp) — cùng khung quái thường, khác tỉ lệ/phụ kiện | GM-1 | G1a | `models/characters/**` | Clip dùng chung | S |
| T-129 | Đạn & đạo cụ trận: mũi tên, đạn pháo, mảnh băng, bệ quân (5), cổng quái phát sáng, huy hiệu/cúp vàng-bạc-đồng trên đảo | GM-1 | G1a | `models/props/**` | Ngân sách đạo cụ | S |
| T-130 | Bản đồ khu vực: đảo thu nhỏ (LOD thấp, 3–4 biến thể hình dáng) cho 16 vị trí + biển rộng | GM-1 | T-121 | `models/region/**` | 16 đảo cùng lúc trong ngân sách High | S |

### 3D-3 Lắp vào game (≈ 1 tuần) → gate G1

| ID | Việc | Lane | Phụ thuộc | Vùng file | Tiêu chí hoàn thành | Cỡ |
| --- | --- | --- | --- | --- | --- | --- |
| T-131 | Prefab + LOD group + collider + thiết lập Quality High/Low cho mọi model; nối Animator robot/quái | CX-3 | T-125…T-130 | `_Project/Art/Prefabs/**`, `Settings/**` | ArtCheck đạt; Low ≥ 30 fps 720p | M |
| T-116 | Công cụ Editor chụp chân dung quân/avatar/nút khối đá thành sprite 256² | GM-1 → CX-3 nếu cần C# | T-131 | `unity/Assets/_Project/Editor/Portrait/**` | Sprite nền trong | S |
| T-111 | VFX (bắn, trúng, nổ, xây xong, thưởng) bằng particle URP + âm thanh (nguồn miễn phí D-23) | GM-1 | T-131 | `_Project/Art/VFX/**`, `_Project/Audio/**` | Register cập nhật | M |
| T-108 | Beauty shot: dựng lại concept 02 + 03 trong Unity bằng model dự án | GM-1 (+CX-3 chạy batchmode) | T-131 | `Scenes/Dev/Beauty.unity` | ArtCheck ≥ 8/10; **G1** | M |
| T-115 | Trình PM gate G1 | CL-1 | T-108, T-110a | – | PM chốt | S |

### UX-UI (xen kẽ với 3D trong hàng đợi GM-1)

| ID | Việc | Lane | Phụ thuộc | Vùng file | Tiêu chí hoàn thành | Cỡ |
| --- | --- | --- | --- | --- | --- | --- |
| T-101c | Nguồn miễn phí cho **font tiếng Việt, icon, âm thanh** (không còn tìm gói model) | GM-1 | – | `docs/art/research/**` | ≥ 3 ứng viên mỗi nhóm, license rõ | S |
| T-109 | UI sprite kit (SVG → PNG @2x script), `tokens.uss`, `components.uss`, FontAsset tiếng Việt (static + fallback) | GM-1 | T-101c | `_Project/UI/**`, `tools/ui/**` | `UiContractTests`, `FontAsset.HasCharacters` pass | M |
| T-110a | UXML: SCR-MISSIONS, SCR-MISSION-PREVIEW, SCR-PVE, PNL-UNIT-UPGRADE, SCR-RESULT + Components | GM-1 | T-109 | `_Project/UI/UXML/**` | 3 màn mẫu PM duyệt (G1) | M |
| T-110b | UXML các màn còn lại theo UX_SPEC | GM-1 | T-110a | như trên | Đủ màn | M |
| T-117 | Kịch bản hướng dẫn lần đầu + chuỗi `vi.json` | GM-1 | T-110a | `docs/ux/TUTORIAL.md`, `Data/Localization/vi.json` | CL-1 duyệt | S |
| S-05 | Kiểm mạng phòng máy tới Supabase bằng build thử | CX-3 + PM | S-02 | – | Kết quả máy thật | S |

**Thứ tự hàng đợi GM-1 đề xuất (sửa 09/12 theo D-25):** T-140 → T-141 (lô 1–4) ↔ T-142 (lô 1–3) → GC → T-143 → T-121 → T-122 → T-123 → T-124 → (chờ S-06/G1a: T-101c → T-109) → T-125…T-130 → T-110a → T-110b → T-111 → T-108 → T-117. CX-3: T-118 (ngay) → S-06 → T-131.

## M2 — Lõi C# (CX-1) (≈ 2 tuần)

| ID | Việc | Lane | Phụ thuộc | Vùng file | Tiêu chí hoàn thành | Cỡ |
| --- | --- | --- | --- | --- | --- | --- |
| T-201 | Định dạng bộ đề: `question-set.schema.json` + validator Python (mã lỗi dùng chung) + mô hình C# `Domain/Content` + bộ ví dụ tổng hợp (spec `docs/ai/tasks/T-201.md`) | CX-1 (CO) | T-010, T-005 | `Domain/Content/**`, `content/{schema,examples/sets,test-vectors/content-validation}/**`, `tools/content/**` | Mọi mã lỗi có file kiểm; validator + `dotnet test` xanh | M |
| T-201b | Excel mẫu (`content/templates/question-set.xlsx`) + chuyển Excel → JSON (Python `openpyxl` cho PM; web làm lại ở T-503) | CX-1 (CO) | T-201 | `content/templates/**`, `tools/content/xlsx*` | File mẫu → JSON hợp lệ qua validator | S |
| T-202 | Vector chấm `content/test-vectors/grading.json` + chấm C# cho mock | CX-1 (CO) | T-201 | `Domain/Learning/Grading/**`, `content/test-vectors/**` | Test 3 dạng câu | S |
| T-203 | Tiến trình nhóm câu (đạt ngay/sau sửa/chưa đạt, biến thể, không lặp vô hạn) | CX-1 (CO) | T-202 | `Domain/Learning/**` | Test máy trạng thái | M |
| T-204 | Tiếp viện theo lượt + **nâng quân trong trận** (chi tiếp viện, tối đa cấp 3, reset mỗi lượt) | CX-1 (CO) | T-203 | `Domain/Combat/Reinforcement/**` | Test | S |
| T-205a | Sim: lưới, đường, mẫu đường | CX-1 (CO) | S-03 | `Domain/Combat/Map/**` | Test tất định | S |
| T-205b | Sim: quân + đạn + nâng cấp | CX-1 (CO) | T-205a, T-204 | `Domain/Combat/Units/**` | Test | M |
| T-205c | Sim: quái, giáp, làm chậm, đợt, máu Nhà chính + vector sim | CX-1 (CO) | T-205b | `Domain/Combat/Enemies/**`, `content/test-vectors/sim*.json` | Test + vector | M |
| T-206 | BalanceRunner `--matrix` + `--audit` | CX-1 (CO) | T-205c | `sim/BalanceRunner/**` | Mục tiêu cân bằng TESTING | M |
| T-207 | Preview kinh tế (ví, thưởng lần đầu theo bộ đề, luyện tập 10/≤30 theo ngày múi giờ lớp) + vector `rewards.json` | CX-1 (CO) | T-201 | `Domain/Economy/**`, `content/test-vectors/rewards.json` | Test + vector | S |
| T-208 | Đảo: lưới xây, catalog, xây/nâng/di chuyển/xoay/cất, giới hạn cấp, điểm xây dựng (preview) + vector `costs.json` | CX-1 (CO) | T-207 | `Domain/Island/**` | Test + vector | M |
| T-209 | Contest: vòng đời, điểm (D-17), chỉ số chuẩn hóa, đồng hạng, top 3, làm bù | CX-1 (CO) | T-203, T-205c | `Domain/Contest/**` | Test | M |
| T-211 | Cổng tối thiểu theo API_CONTRACT: `IBackendClient` + DTO, `IClock`, `IRandom`, `ISessionStore` + mock trả dữ liệu tĩnh (để CX-3 dựng client sớm) | CX-1 (CO) | T-011, T-005 | `Application/Ports/**`, `Infrastructure/Mock/**` | CX-3 biên dịch được T-401 trên mock | S |
| T-210 | Use case gameplay + **mock backend đầy đủ** (chấm qua vector, tiến trình, thưởng, đảo, contest) | CX-1 (CO) | T-211, T-203, T-208, T-209 | `Application/**`, `Infrastructure/Mock/**` | Vòng chơi đầy đủ chạy trong test | M |

## M3 — Backend (CX-2) (≈ 2–3 tuần)

| ID | Việc | Lane | Phụ thuộc | Vùng file | Tiêu chí hoàn thành | Cỡ |
| --- | --- | --- | --- | --- | --- | --- |
| T-301a | Migration: tổ chức (lớp, khu vực, giáo viên, học sinh, đảo) + RLS + pgTAP | CX-2 (CO) | T-011, S-01 | `backend/supabase/{migrations,tests}/**` | CI xanh | M |
| T-301b | Migration: nội dung, giao việc, attempt, kết quả, log lệnh | CX-2 (CO) | T-301a | như trên | CI xanh | M |
| T-301c | Migration: ví, sổ giao dịch, công trình, contest, hoạt động, `client_errors`, `pilot_events`, `app_config` | CX-2 (CO) | T-301a | như trên | CI xanh | M |
| T-310 | Giáo viên đầu tiên bằng admin API (PM/CL-1 chạy script), cấu hình email khôi phục mật khẩu + URL web | CX-2 (CO) + CL-1 | S-01 | `tools/ops/bootstrap-teacher.*`, `docs/ops/**` | Giáo viên thật đăng nhập web dev; quên mật khẩu hoạt động | S |
| T-303 | Tài khoản học sinh (tạo hàng loạt qua admin API, khóa/mở, reset PIN) + `auth-login` hoàn chỉnh | CX-2 (CO) | S-02, T-301a | `functions/{accounts,auth-login}/**` | Test khóa sau N lần sai | M |
| T-302 | Nhập bộ đề (JSON đã validate) + giao bộ đề cho lớp | CX-2 (CO) | T-201, T-301b | `functions/content-*/**` | Test | S |
| T-304a | `attempt-start`: seed, đề không đáp án | CX-2 (CO) | T-301b | `functions/attempt-*/**` | Test | S |
| T-304b | `answer-submit`: chấm (vector chung), tiến trình, tiếp viện | CX-2 (CO) | T-304a, T-202, T-203 | như trên | Vector khớp; gửi trùng không đổi kết quả | M |
| T-304c | Checkpoint đợt + khôi phục lượt | CX-2 (CO) | T-304b | như trên | Test mất mạng giữa đợt | S |
| T-305a | `combat-complete`: kiểm lệnh + giới hạn + lưu log (C+) | CX-2 (CO) | T-304c, S-03 | `functions/combat-*/**` | Test lệnh không hợp lệ bị từ chối | M |
| T-305b | Phát thưởng học/chiến đấu nguyên tử (vector `rewards.json`) | CX-2 (CO) | T-305a, T-207, T-301c | migrations, functions | Không trùng; không âm | M |
| T-306 | RPC đảo: xây/nâng/di chuyển/xoay/cất, trừ tiền nguyên tử, điểm xây dựng; **đặt tên đảo** (lọc từ, Q-22) | CX-2 (CO) | T-208, T-301c | `backend/supabase/{migrations,tests}/**` (phần đảo), `functions/island-*/**` | Test 2 lệnh đồng thời → một thành công, số dư đúng, rollback khi lỗi | M |
| T-307 | Contest: mở/đóng, đồng hồ server, tự đóng + finalize bằng `pg_cron` (idempotent), thưởng top 3, làm bù | CX-2 (CO) | T-209, T-301c | `backend/supabase/{migrations,tests}/**` (phần contest), `functions/contest-*/**` | Test: không client nào online lúc hết giờ; job chạy lặp; nộp bài đúng lúc đóng | M |
| T-308 | Hoạt động khu vực (ghi sau commit), view xếp hạng `security_invoker`, `last_seen` | CX-2 (CO) | T-301c | migrations | Test bạn cùng lớp chỉ thấy cột công khai | S |
| T-309 | Seed dữ liệu thử (tên hư cấu) + script sao lưu (Session pooler) + **thử khôi phục** | CX-2 (CO) | T-301c | `backend/seed/**`, `tools/ops/**` | Sao lưu và khôi phục được vào project dev | S |

## M4 — Lát cắt dọc game (CX-3) (bắt đầu sớm trên mock; ≈ 2–3 tuần)

| ID | Việc | Lane | Phụ thuộc | Vùng file | Tiêu chí hoàn thành | Cỡ |
| --- | --- | --- | --- | --- | --- | --- |
| T-401 | Composition root, điều hướng màn, phiên, cấu hình Dev/Release, loader `vi.json`, log lỗi client | CX-3 | T-004b, T-211 | `Presentation/App/**`, `Scenes/Boot.unity` | PlayMode test khởi động | M |
| T-410 | Build pipeline Windows (Development/Release, Mono), `-perfProbe` | CX-3 | T-004b | `tools/build/**` | Build từ dòng lệnh; Release không có mock | S |
| T-402a | `SupabaseBackendClient`: auth + REST/RPC + idempotency + retry | CX-3 | T-011, S-02 | `Infrastructure/Supabase/**` | Test với server giả + JSON mẫu hợp đồng | M |
| T-402b | Polling khu vực/xếp hạng + `min_client_version` trên backend thật | CX-3 | T-402a, T-308 | như trên | Test với backend dev | S |
| T-403 | Màn đăng nhập + OVL-ISLAND-NAME + trạng thái `session.elsewhere` (UXML tạm theo hợp đồng nếu T-110b chưa xong) | CX-3 | T-401 | `Presentation/UI/Login/**` | Test sai PIN, mất mạng, đăng nhập máy khác | S |
| T-404a | Bản đồ khu vực trên mock: đặt ≤ 16 đảo (dữ liệu bố cục do GM-1 cung cấp), nhãn screen-space, online qua polling mock | CX-3 | T-401, T-106a | `Presentation/Region/**`, `Scenes/RegionMap.unity` | Ảnh + PlayMode test | M |
| T-404b | Hoạt động, xếp hạng, thăm đảo bạn (chỉ xem) | CX-3 | T-404a, T-402b | `Presentation/Region/**` | Test thăm đảo không có nút ghi | S |
| T-405a | Đảo: hiển thị công trình theo dữ liệu server | CX-3 | T-401, T-106b | `Presentation/Island/**`, `Scenes/Island.unity` | Ảnh | S |
| T-405b | Chế độ xây/nâng/di chuyển/xoay/cất, preview xanh/đỏ có chữ, `panel.Pick` | CX-3 | T-405a, T-208 | `Presentation/Island/Build/**` | Test lệnh bị từ chối hiển thị đúng | M |
| T-406a | Nhiệm vụ: danh sách, câu hỏi, phản hồi, tiến trình | CX-3 | T-210, T-110a | `Presentation/Mission/Questions/**` | PlayMode test | M |
| T-406b | Đặt quân + **nâng quân trong trận** + tiếp viện | CX-3 | T-406a, T-204 | `Presentation/Mission/Deploy/**` | Test | M |
| T-406c | Tạm dừng, mất mạng, khôi phục checkpoint, thoát nhiệm vụ | CX-3 | T-406b, T-304c | `Presentation/Mission/Flow/**` | Test mất mạng | S |
| T-407 | Hiển thị trận: quân, quái, đạn, VFX, camera theo sim (view chỉ nội suy) | CX-3 + GM-1 | T-406b, T-205c, T-111 | `Presentation/Combat/**` | Kết quả hiển thị = sim; fps đo trên máy dev | M |
| T-408 | Màn kết quả (học/chiến đấu tách riêng, thưởng thực nhận, ôn lại) + popup thưởng/huy hiệu | CX-3 | T-305b | `Presentation/Result/**` | Test số hiển thị = server | S |
| T-409 | Cài đặt (âm, đồ họa, độ phân giải, cửa sổ), credits | CX-3 | T-401, T-110b | `Presentation/Settings/**` | PlayMode test lưu cài đặt | S |
| T-412 | Hướng dẫn lần đầu (theo T-117) | CX-3 | T-117, T-406b | `Presentation/Tutorial/**` | Bỏ qua được; không ảnh hưởng tiến độ | S |
| T-414 | Ghi `pilot_events` (bắt đầu/kết thúc phiên, hoàn thành nhiệm vụ, quay lại luyện tập) có idempotency | CX-3 + CX-2 | T-402a, T-301c | `Infrastructure/Telemetry/**`, `functions/pilot-event/**` | Gửi lặp không nhân đôi; truy vấn T-704 chạy trên dữ liệu thật | S |
| T-413 | Màn contest (đồng hồ server, trạng thái, bảng điểm, làm bù) | CX-3 | T-307, T-110b | `Presentation/Contest/**` | Test các trạng thái | M |
| T-411 | Trình PM gate G2 (video luồng + build trên backend dev) | CL-1 | M4 xong, T-014 | – | Ca G2 trong ACCEPTANCE đạt | S |

## M5 — Web giáo viên (CX-1, sau M2) (≈ 2 tuần, song song M4)

| ID | Việc | Lane | Phụ thuộc | Vùng file | Tiêu chí hoàn thành | Cỡ |
| --- | --- | --- | --- | --- | --- | --- |
| T-501 | Khung web: Vite + React + TS + Tailwind + shadcn (token UI_STYLE_GUIDE), đăng nhập giáo viên (email), sidebar | CX-1 (CO) | T-301a | `web/**` | Vitest pass; ảnh | M |
| T-502 | Lớp/khu vực + tài khoản học sinh (hàng loạt, in phiếu, reset PIN, khóa) | CX-1 (CO) | T-303 | `web/src/features/classes/**` | Smoke e2e | M |
| T-503 | Nhập bộ đề (Excel mẫu → JSON → validate, hiện lỗi theo dòng) | CX-1 (CO) | T-201, T-302 | `web/src/features/content/**` | File hợp lệ/lỗi | M |
| T-504 | Giao bộ đề (hạn) + contest (tạo, mở, đóng, đồng hồ) | CX-1 (CO) | T-307 | `web/src/features/assign/**` | Smoke e2e | M |
| T-505 | Báo cáo: từng em theo requirement, requirement hay sai nhất, bảng contest, thưởng đã phát; xuất CSV (BOM)/Excel | CX-1 (CO) | T-304b, T-307 | `web/src/features/reports/**` | File mở bằng Excel đúng tiếng Việt | M |
| T-506 | Deploy web (PM cho phép tài khoản host) | CL-1 + CX-1 | T-501 | `web/deploy/**` | URL chạy với backend dev | S |

## M6 — Nội dung & hoàn thiện (≈ 2 tuần)

| ID | Việc | Lane | Phụ thuộc | Vùng file | Tiêu chí hoàn thành | Cỡ |
| --- | --- | --- | --- | --- | --- | --- |
| T-601 | Hướng dẫn soạn đề + Excel mẫu + 1 bộ ví dụ | CL-1 | T-201 | `content/README.md`, `content/examples/**` | 1 giáo viên soạn 5 câu, validator PASS | S |
| T-602 | Nhập bộ đề thật 4–6 tuần (giáo viên soạn, PM duyệt **ngoài web**, ký file) | PM + CL-1 | T-601 | `content/sets/**` | Validator PASS; PM ký | M |
| T-608 | QA đáp án: CL-2 + CX-1 rà từng câu (đáp án, biến thể tương đương, lời giải) | CL-2 + CX-1 | T-602 | báo cáo | Danh sách lỗi đã sửa | S |
| T-603 | Cân bằng lại + catalog công trình đủ 4–6 tuần (bảng vật liệu theo tuần) | CX-1 (CO) | T-206, T-602 | `content/config/**` | Ma trận đạt | M |
| T-604 | Hoàn thiện UI mọi trạng thái, âm thanh, chuyển cảnh | GM-1 + CX-3 | T-110a–b, T-111 | UI, Audio | Checklist UX_SPEC đủ trạng thái | M |
| T-605 | Hiệu năng trên máy phòng máy (Q-13) | CX-3 + CL-2 | T-410 | – | ≥ 30 fps 720p mức thấp; RAM < 2 GB | M |
| T-606 | Bộ cài: zip/Inno Setup, không cần quyền admin nếu được, kiểm antivirus/SmartScreen trên máy trường; quy trình hotfix (`min_client_version`) | CX-3 | T-410 | `tools/build/**` | Cài/gỡ/cập nhật trên máy thử | S |
| T-607 | Tài liệu + buổi tập huấn ngắn cho giáo viên dùng web | CL-1 | T-505 | `docs/ops/TEACHER_GUIDE.md` | Giáo viên tự làm luồng chính | S |

## M7 — Sẵn sàng pilot (≈ 1 tuần)

| ID | Việc | Lane | Phụ thuộc | Vùng file | Tiêu chí hoàn thành | Cỡ |
| --- | --- | --- | --- | --- | --- | --- |
| T-701 | Chạy nghiệm thu đầy đủ theo ACCEPTANCE | CL-2 chạy, CL-1 ghi kết quả | M4–M6 | `docs/plan/**` | Mọi ca đạt hoặc có quyết định chấp nhận | M |
| T-702 | Runbook: bật lại Supabase bị tạm dừng, sao lưu/khôi phục, đề sai, reset PIN, hotfix | CL-1 | T-309, T-606 | `docs/ops/**` | PM tự làm theo được | S |
| T-703 | Chính sách dữ liệu nội bộ + thông tin cho giáo viên/học sinh | CL-1 + PM | – | `docs/ops/**` | PM duyệt | S |
| T-704 | Đo pilot: bộ câu mới trước/sau, truy vấn `pilot_events` (hoàn thành, quay lại, phiên), biểu mẫu sự cố, thời gian giáo viên; ngưỡng (Q-20) | CL-1 + CX-2 | T-301c, T-602 | `docs/pilot/**`, `backend/**/reports/**` | Báo cáo chạy được trên dữ liệu thử | S |
| T-705 | Chạy thử khô 1 buổi (2–3 người, máy thật) | PM + CL-2 | T-701 | – | Biên bản; lỗi chặn = 0 | S |
| T-706 | Trình gate G3 | CL-1 | tất cả | – | PM chốt | S |
| T-707 | Quy trình xóa/ẩn danh dữ liệu sau pilot (REQ-019) | CL-1 + CX-2 | T-703 | `docs/ops/**`, `tools/ops/**` | Chạy thử trên dự án dev | S |

## Sau 0.1 (chưa lên lịch)

PvP thách đấu (đặc tả legacy + concept 04/05); khóa học/mốc/lộ trình, ngân hàng câu, soạn/duyệt đề và chấm lại trên web (REQ-003, REQ-015 đầy đủ); giao cho nhóm/cá nhân, gia hạn; học sinh tự học ngoài lớp; tự đăng ký vào lớp; nhiều lớp; boss; WebGL; xác thực trận phương án A.
