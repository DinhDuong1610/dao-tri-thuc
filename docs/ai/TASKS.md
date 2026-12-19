# Bảng task

Chỉ CL-1 sửa (commit thẳng lên `dev` với khóa ghi, P-21). Nguồn: [BACKLOG](../plan/BACKLOG.md). Trạng thái: Backlog · Ready · Assigned · InProgress · Review · ChangesRequested · Blocked · Done.

## Đang mở

| ID | Việc | Agent | Worktree | Vùng file | Trạng thái | Ghi chú |
| --- | --- | --- | --- | --- | --- | --- |
| T-003 | Script agent | CL-1 | – | `tools/agents/**`, `.codex/agents/**` | Review | Chạy thật ở vòng thử đầu tiên |
| T-120 | Style kit 3D + công cụ Blender + Nhà dân B2 + ART_BIBLE B2 (T-120b) — xong (PR #32), 5.820 tam giác | GM-1 | — | docs/ai/tasks/T-120b.md | Done | PM duyệt Nhà dân mẫu 10/12 (chuẩn B2) |
| T-120c | Làm lại Nhà dân trong Blender (P-33 rev 2) — xong (PR #35), 5.188 tam giác, **PM duyệt 10/12** | GM-1 | — | docs/ai/tasks/T-120c.md | Done | Mẫu chuẩn cho cách dựng mới |
| T-121 | Đảo chuẩn — bản script (PR #34) **PM không duyệt**: đảo nhỏ, đường thô, không giống concept → thay bằng T-121b | GM-1 | — | docs/ai/tasks/T-121.md | Superseded | Lỗi phụ CX-3: ArtMaterials.Ensure -nographics làm mất _EMISSION |
| T-121b | Làm lại Đảo chuẩn trong Blender (P-33 rev 2), sân 24×14 (D-27), đường uốn mềm, cổng đầu quái, cây cọ/bụi | GM-1 | `dtt-wt/GM1-slot` | docs/ai/tasks/T-121b.md | Done | PR #37, PM duyệt 10/12 sau 2 vòng sửa; đường quái uốn mềm vào combat.json 0.3.0 (57,7 m) |
| T-122 | 3 công trình khởi đầu trong Blender (Nhà chính L2, Doanh trại L1, Kho L1), so cạnh concept BLD-* | GM-1 | `dtt-wt/GM1-slot` | docs/ai/tasks/T-122.md | Done | PR #38, PM duyệt 10/12 (Nhà chính L2 10,4k+LOD, Doanh trại 5,8k, Kho 3,8k) |
| T-123 | Robot gốc + Xạ thủ Lv1 trong Blender: model, rig Generic + socket, 4 clip Idle/Attack/Hit/Die | GM-1 | `dtt-wt/GM1-slot` | docs/ai/tasks/T-123.md | Done | PR #39, PM duyệt; còn đặt loop Idle + sự kiện OnHit khung 12 khi lắp trận |
| T-124 | Quái thường trong Blender: model, rig Generic + socket, clip Walk/Hit/Die (+Idle tùy chọn) | GM-1 | `dtt-wt/GM1-slot` | docs/ai/tasks/T-124.md | Done | PR #40, PM duyệt; Walk 1,15 m/chu kỳ → animator speed ≈1,04 ở 1,5 m/s khi lắp trận |
| S-06 | Spike hiệu năng: cảnh đảo chuẩn (3 công trình + 8 nhà, 5 Xạ thủ, 13 quái đi, cây rải ×1/×2) + build đo fps High/Low | CX-3 | `dtt-wt/S-06-perf` | docs/ai/tasks/S-06.md | Done | PR #41; Iris Xe: High 1080p 113 fps (1% 54), Low 720p 343 fps; bóng 150 m; chờ P-34 rev 3 + G1a |
| T-121c | Sửa pháp tuyến bãi cát/vách quay vào trong của `SM_Env_IslandBase` (LOD0+LOD1), xuất lại FBX | GM-1 | `dtt-wt/GM1-slot` | docs/ai/tasks/T-121c.md | Done | PR #42; 0 mặt lật ở LOD0/LOD1 |
| G1a | PM duyệt bộ mẫu: vòng 1 duyệt model; **vòng 2 (11/12) duyệt cảnh** sau T-121d, T-133, S-06b | PM | — | docs/ai/reports/G1a-r2/ | Done | High 1080p battle 148,6/98,0; còn: Nhà chính L4 (T-126), đạo cụ (T-125b), VFX (T-111), màu cỏ palette (để ngỏ) |
| T-121d | Mặt cỏ nhiều sắc, mép cỏ/vách, tường thành cao dày + cổng vòm theo concept | GM-1 | `dtt-wt/GM1-slot` | docs/ai/tasks/T-121d.md | Done | PR #44 sau 1 vòng sửa cỏ; LOD0 38,7k; PerfIsland High 1080p 116/45 |
| T-133 | Shader nước stylized URP (sâu/nông, bọt viền bờ, gợn) + áp vào cảnh đo | CX-3 | `dtt-wt/T-133-water` | docs/ai/tasks/T-133.md | Done | PR #45 sau 1 vòng sửa (bỏ depth → SDF bờ); chi phí trong nhiễu đo |
| S-06b | Camera `battle` gần (góc KEY-BATTLE) + `overview`; tìm nguyên nhân 1% thấp; đo lại 3 lượt trung vị; ảnh G1a-r2 | CX-3 | `dtt-wt/S-06b-perf` | docs/ai/tasks/S-06b.md | Done | PR #47; High 1080p battle trung vị 148,6/98,0 đạt P-34 rev 3; ảnh docs/ai/reports/G1a-r2/ |
| T-125a | Bộ thực vật + đá (ENV-KIT-NATURE): cọ B, 2 cây tán tròn, thông, 2 bụi hoa, dương xỉ, 3 cụm đá, túm cỏ | GM-1 | — | docs/ai/tasks/T-125a.md | Done | PR #46 sau 2 vòng sửa, PM duyệt 11/12 |
| T-125b | Đạo cụ trang trí (hàng rào + trụ, đèn cột, cờ sách, luống rau) + 2 đảo xa + 2 mây | GM-1 | — | docs/ai/tasks/T-125b.md | Done | PR #48, đạt vòng đầu, PM duyệt 11/12 |
| T-126a | Nhà chính L3/L4 + Xưởng L1–L3 | GM-1 | — | docs/ai/tasks/T-126a.md | Done | PR #49, đạt vòng đầu, PM duyệt 11/12; Nhà chính 3 cấp theo 3 thiết kế của concept |
| T-126b | Doanh trại L2/L3, Kho L2/L3, Bến thuyền, Tháp canh, Pha lê, Cây trang trí, Thùng hàng | GM-1 | — | docs/ai/tasks/T-126b.md | Done | PR #50, 1 vòng sửa (buồm đặc), PM duyệt 11/12; đủ 10 loại × mọi cấp island.json |
| T-127 | Robot Pháo thủ + Pháp sư băng Lv1–3, Xạ thủ Lv2/Lv3 (8 FBX, chung armature + clip) | GM-1 | — | docs/ai/tasks/T-127.md | Done | PR #51, đạt vòng đầu, PM duyệt 11/12; tinh thể Pháp sư băng còn nhạt (xem lại khi lắp trận T-131) |
| T-128 | Quái nhanh + Quái trâu (Bigfig), cùng tên bone/clip `ARM_Monster` | GM-1 | — | docs/ai/tasks/T-128.md | Done | PR #52, 1 vòng sửa (Fast đậm + giáp), PM duyệt 11/12; animator.speed Fast ≈ 1,39, Tank ≈ 0,65 (T-131) |
| T-129 | Đạn (mũi tên, đạn pháo, mảnh băng), cổng quái phát sáng, cúp + huy chương vàng/bạc/đồng | GM-1 | — | docs/ai/tasks/T-129.md | Done | PR #53, đạt vòng đầu; CL-1 duyệt theo ủy quyền PM 11/12 |
| T-130 | Bản đồ khu vực: 4 đảo thu nhỏ, 4 bậc cụm công trình, vòng + cờ đảo của em, bố cục 16 vị trí | GM-1 | — | docs/ai/tasks/T-130.md | Done | PR #54, 1 vòng sửa (bố cục tự nhiên, đảo dày); CL-1 duyệt theo ủy quyền PM 11/12 |
| T-131 | Prefab + LOD + collider mọi model, Animator robot/quái, RegionLayout, sửa `_EMISSION`, cảnh đo dùng prefab | CX-3 | — | docs/ai/tasks/T-131.md | Done | PR #55; CL-1 sửa cảnh additive batchmode + 2 test; EditMode 79/79; High 1080p 123/68 fps (thấp hơn S-06b 149/98 — theo dõi); CL-1 duyệt theo ủy quyền PM 11/12 |
| T-108 | Beauty shot: cảnh `Beauty.unity` dựng KEY-ISLAND + KEY-BATTLE bằng prefab, chụp batchmode + ảnh ghép concept (gate G1) | CX-3 | `dtt-wt/T-108-beauty` | docs/ai/tasks/T-108.md | Done | PR #57; CL-1 duyệt theo ủy quyền PM 11/12; tự chấm island ~8, battle ~7,5–8; EditMode 119/119 |
| T-111 | VFX (11 id, variant từ CFXR + Quick Effects URP) + SFX/BGM CC0 + `FxCatalog` + contact sheet | CX-3 | `dtt-wt/T-111-vfx` | docs/ai/tasks/T-111.md | Done | PR #56; CL-1 duyệt theo ủy quyền PM 11/12; EditMode 111/111 |
| T-116 | Chân dung 256² nền trong (9 robot, 3 quái, 3 avatar) + nối UI | CX-3 | `dtt-wt/T-116-portrait` | docs/ai/tasks/T-116.md | Done | PR #58; CL-1 duyệt theo ủy quyền PM 11/12; Graphics EditMode 128/128 |
| T-115 | Trình PM gate G1 (beauty T-108, VFX T-111, chân dung T-116, UI T-110a, hiệu năng T-131) | CL-1 | — | BACKLOG | Done | **PM duyệt G1 12/12** → M1 đóng |
| T-134 | Sửa hướng nhân vật/đạn: prefab nhìn về +Z (PM thấy quái đi lùi, robot quay lưng) | CX-3 | `dtt-wt/T-134-facing` | docs/ai/tasks/T-134.md | Done | PR #59, PM duyệt merge 12/12 |
| S-07 | Spike hiệu năng đám đông trận v2: 20–80 quái + 10–30 robot, Animator vs GPU instancing nướng sẵn, chốt số quái (D-29) | CX-3 | `dtt-wt/S-07-crowd` | docs/ai/tasks/S-07.md | Done | PR #61, PM duyệt 12/12: chốt 20/30/40 quái/đợt, đám đông vẽ baked (VAT); tam giác vượt trần P-34 dù FPS đạt → xử lý ở client |
| T-144 | Model trận v2 nhóm A vòng 1: phác khối A/B (3 tháp máy, Cận vệ, đổ nát, thuyền, quái Phá thành) để PM chọn | GM-1 | `dtt-wt/GM1-slot` | docs/ai/tasks/T-144.md | Done | 3 vòng (phác khối → chi tiết → FBX); PM duyệt vòng 2; vào dev qua PR #62 |
| T-145 | Model nhóm B vòng 1: phác khối A/B (quái Bay, trùm, Thư viện, Lò rèn, đài phun nước, cối xay gió, cầu cảng lớn, đạo cụ) — PM 12/12: giao ngay sau T-144 | GM-1 | `dtt-wt/GM1-slot` | docs/ai/tasks/T-145.md | Done | vòng 1 + vòng 2 (16 FBX); PM chọn B1-A, B2-A; nguồn trên nhánh art/T-145, FBX vào dev qua T-147 |
| T-146 | Nhập model trận v2 nhóm A vào Unity: prefab Turrets, Animator Cận vệ/Phá thành + OnHit, cảnh BeautyV2 | CX-3 | `dtt-wt/T-146-v2art` | docs/ai/tasks/T-146.md | Done | PR #62, PM duyệt merge 12/12; EditMode 139/1 skip; ảnh `docs/ai/reports/T-146/r2-v2.webp` |
| T-147 | Nhập model nhóm B vào Unity: prefab, Animator dơi máy/trùm + OnHit, cảnh xem thử đảo island-v2 | CX-3 | `dtt-wt/T-147-v2b` | docs/ai/tasks/T-147.md | Done | PR #63, PM duyệt merge 12/12; EditMode 152/1 skip; ảnh `docs/ai/reports/T-147/r2-island-v2.webp` |
| T-205a | Sim trận v2: lõi tất định + log lệnh + simHash, lưới 24×14 + trường hướng, `combat.json` schema 2 (thay S-03 + T-205a v1) | CX-1 | `dtt-wt/T-205a-sim` | docs/ai/tasks/T-205a.md | Done | PR #64; build/test 34/34/format đạt; CL-1 tự duyệt theo ủy quyền PM 18/12 |
| T-205b | Sim trận v2: tháp, tiểu đội, quái đánh nhau, công trình hư + phí sửa, vector `sim-v2.json`/`repair.json` (thay T-205b/c v1) | CX-1 | `dtt-wt/T-205b-sim` (từ T-205a) | docs/ai/tasks/T-205b.md | Done | PR #67; 138/138; vector sim-v2 (8) + repair (5); 40+20 ≤ 116 ms; CL-1 tự duyệt 18/12 |
| T-206 | BalanceRunner trận v2 `--matrix`/`--audit` + cân bằng `combat.json` theo GAME_RULES §3.11 | CX-1 | `dtt-wt/T-206-balance` | docs/ai/tasks/T-206.md | Done | PR #68; ma trận 648 lượt PASS §3.11; combat.json 1.1.0; 147/147; CL-1 tự duyệt 18/12 |
| T-202 | Chấm câu + vector `grading.json`, tiến trình requirement (T-203), tiếp viện theo lượt (T-204) | CX-1 (hồ sơ 2) | `dtt-wt/T-202-learning` | docs/ai/tasks/T-202.md | Done | PR #69; grading 55 ca + reinforcement vector; 217/217; CL-1 tự duyệt 18/12 |
| T-207 | Kinh tế preview + vector rewards (T-207) và đảo: xây/nâng/di chuyển/cất/sửa, điểm xây dựng + vector costs (T-208) | CX-1 | `dtt-wt/T-207-economy` | docs/ai/tasks/T-207.md | Done | PR #71; 231/231; vector rewards/costs; CL-1 tự duyệt 18/12 |
| T-209 | Contest: vòng đời, điểm D-17 (máu v2 quy 0–10), đồng hạng, top 3, vắng mặt + vector `contest.json` | CX-1 | `dtt-wt/T-209-contest` | docs/ai/tasks/T-209.md | Done | PR #72; 238/238; máu v2→0–10 tạm floor(hp×10/baseHp) chờ PM; CL-1 tự duyệt 18/12 |
| T-210 | API_CONTRACT trận v2 + DTO + `FullMockBackend` dùng Domain thật (vòng chơi trọn vẹn không cần server) | CX-1 | `dtt-wt/T-210-mock` | docs/ai/tasks/T-210.md | Done | PR #73; 248/248; API_CONTRACT v2 + FullMockBackend; CL-1 tự duyệt 18/12 |
| T-112 | UI trận v2 (tháp/tiểu đội/điểm tập kết) + công trình hư/sửa: cập nhật UXML/USS, PNL-SQUAD, PNL-REPAIR | GM-1 | `dtt-wt/GM1-slot` (art/T-112) | docs/ai/tasks/T-112.md | Done | PR #75; EditMode 165/1 skip; chân dung tháp/Cận vệ còn tạm; CL-1 tự duyệt 18/12 |
| T-401 | Client vòng chơi đầy đủ trên FullMockBackend: Boot → Đăng nhập → Khu vực → Đảo (xây/sửa) → Nhiệm vụ → Trận v2 → Kết quả → Contest (gộp T-401/403/404a/405a-b/406a-c/408 phần mock) | CX-3 (hồ sơ 1) | `dtt-wt/T-401-client` | docs/ai/tasks/T-401.md | Done | PR #77; EditMode 201/1, PlayMode 3/3; 9 ảnh vòng chơi; polish → T-401b; CL-1 tự duyệt 18/12 |
| T-012 | CI GitHub Actions: sim, backend (Supabase local trên runner), web | CL-1 | `dtt-wt/T-012-ci` | BACKLOG T-012 | Done | PR #76; CI sim xanh (backend/web bật khi có thư mục) |
| T-301 | Backend nền: Supabase local + toàn bộ migration + RLS + pgTAP (gộp S-01 phần CI, T-301a/b/c) | CX-2 (hồ sơ 2) | `dtt-wt/T-301-db` | docs/ai/tasks/T-301.md | Done | PR #78; CI backend xanh (Supabase local + pgTAP); CL-1 tự duyệt 18/12 |
| T-501 | Web giáo viên 0.1 trên API giả: khung + mọi màn (gộp T-501/T-503 + UI T-502/504/505) | CX-1 web (hồ sơ 1) | `dtt-wt/T-501-web` | docs/ai/tasks/T-501.md | Done | #104 · subagent Claude (PM 19/12) · RPC đọc → T-503 |
| T-205c | Sim trận v2: quái bay (dơi máy) + đưa vào đợt 2–3 + cân bằng lại | CX-1 (hồ sơ 1) | `dtt-wt/T-205c-flyer` | docs/ai/tasks/T-205c.md | Done | PR #79; 259/259, matrix 756 PASS; Unity 201/1 + 3/3, hash khớp; CL-1 tự duyệt 18/12 |
| T-401b | Đánh bóng vòng chơi: đảo khởi đầu đủ, kịch bản tự chạy thắng đợt 1, chữ đè, quái bay hiển thị, bảng xếp hạng | CX-3 (hồ sơ 1) | `dtt-wt/T-401b-polish` | docs/ai/tasks/T-401b.md | Done | PR #80; EditMode 203/1, PlayMode 4/4; ảnh 1080p+768p; CL-1 tự duyệt 18/12 |
| T-304 | Edge Functions game: auth-login + attempt-start/answer-submit/wave-start/wave-checkpoint/attempt-finish + port vector TS | CX-2 (hồ sơ 2) | `dtt-wt/T-304-functions` | docs/ai/tasks/T-304.md | Done | PR #81; CI backend xanh (deno + pgTAP); CL-1 sửa bundle config 1.2.0 + `tools/backend/sync-config.py`; CL-1 tự duyệt 18/12 |
| T-116b | Chân dung trận v2: tháp ×3 cấp, Cận vệ, Phá thành, dơi máy, trùm | CX-3 (hồ sơ 1) | `dtt-wt/T-116b-portraits` | docs/ai/tasks/T-116b.md | Done | PR #82; 28 chân dung; EditMode 217/1; CL-1 tự duyệt 18/12 |
| T-402a | `SupabaseBackendClient` Unity (auth, EF, RPC, idempotency, retry) + test với JSON hợp đồng | CX-3 (hồ sơ 1) | `dtt-wt/T-402a-supabase` | docs/ai/tasks/T-402a.md | Done | PR #83; dotnet 293/293; Unity 217/1 + 4/4; CL-1 tự duyệt 18/12 |
| T-306 | Backend đảo/contest/khu vực: island_command (gồm sửa), get_* RPC, contest pg_cron, hoạt động + xếp hạng | CX-2 (hồ sơ 2) | `dtt-wt/T-306-island` | docs/ai/tasks/T-306.md | Done | PR #84; CI backend xanh; CL-1 tự duyệt 18/12 |
| T-409 | Trải nghiệm game: hướng dẫn lần đầu, cài đặt, âm thanh, thăm đảo, ghi công | CX-3 (hồ sơ 1) | `dtt-wt/T-409-ux` | docs/ai/tasks/T-409.md | Done | PR #86; EditMode 222/1, PlayMode 4/4, capture 5 độ phân giải; CL-1 sửa thứ tự xóa cờ tutorial; CL-1 tự duyệt 18/12 |
| T-208b | Danh mục đảo nhóm B (D-30): GAME_RULES, config, Domain, vector, SQL | CX-1 (hồ sơ 1) + CX-2 (hồ sơ 2) | `dtt-wt/T-208b-catalog` | docs/ai/tasks/T-208b.md | Done | PR #85; 10 công trình nhóm B; Cầu cảng lớn kề Bến thuyền; dotnet 297, matrix PASS, CI backend xanh; CL-1 tự duyệt 18/12 |
| T-410 | Build Windows Dev/Release (Release không mock) + màn contest đủ trạng thái (T-413) | CX-3 (hồ sơ 1) | `dtt-wt/T-410-build` | docs/ai/tasks/T-410.md | Done | PR #87; build Dev + Release (check-release đạt); màn contest đủ trạng thái; CL-1 sửa: file T-409 chỉ có ở Dev, test replay theo configVersion vector; CL-1 tự duyệt 18/12 |
| T-208c | Nhóm B trong Unity: ánh xạ prefab, menu xây, chân dung, trận | CX-3 (hồ sơ 1) | `dtt-wt/T-208c-groupb` | docs/ai/tasks/T-208c.md | Done | PR #89; EditMode 259/1, PlayMode 4/4, Release đạt; nợ chân dung thẻ xây → T-604a; CL-1 tự duyệt 18/12 |
| T-604a | Đánh bóng UI vòng 1: chân dung thẻ xây, nối telemetry pilot, rà trạng thái UX_SPEC | CX-3 (hồ sơ 1) | `dtt-wt/T-604a-polish` | docs/ai/tasks/T-604a.md | Done | PR #90; EditMode 266/1, PlayMode 4/4, capture 5 độ phân giải, Release đạt; nợ: skeleton màn khu vực; CL-1 tự duyệt 18/12 |
| T-305d | Supabase dev: `get_app_config` + công cụ nạp lớp thử (seed-dev) | CX-2 (hồ sơ 2) | `dtt-wt/T-305d-devenv` | docs/ai/tasks/T-305d.md | Done | PR #92; subagent review OK; CI pin Supabase CLI 3.7.0; CL-1 đã db push + seed dev; hs01 đăng nhập, get_missions OK; CL-1 tự duyệt 19/12 |
| T-604b | UI vòng 2: skeleton tải, màn lỗi server, ô PIN | CX-3 (hồ sơ 1) | – | docs/ai/tasks/T-604b.md | Done | PR #94; vòng 2 Codex tự chạy Unity (D-31): EditMode 286/1, Release đạt; CL-1 tự duyệt 19/12 |
| T-601 | Hướng dẫn soạn đề + mẫu CSV + bộ list | subagent CL-1 | – | BACKLOG T-601 | Done | PR #93; unittest 31 OK, validator PASS |
| T-606 | Gói zip Windows + hướng dẫn cài phòng máy + hotfix | CX-3 (hồ sơ 1) | – | docs/ai/tasks/T-606.md | Done | PR #95; chưa có ISCC (.exe); nợ: zip dùng `\` (CreateFromDirectory .NET Framework) |
| T-430 | Đảo: chọn model, kéo-thả bằng chuột, tooltip thay nhãn | CX-3 (hồ sơ 1) | `dtt-wt/T-430-interact` | docs/ai/tasks/T-430.md | Done | #100 · D-32 |
| T-431 | Camera tự do (đảo/khu vực/trận) + biển tên đảo ở khu vực | CX-2 (hồ sơ 2) | `dtt-wt/T-431-camera` | docs/ai/tasks/T-431.md | Done | #98 · D-32 |
| T-432 | Trận: thuyền đổ bộ chở quái từ biển vào | sau T-431 | – | – | Done | #99 · gộp T-434 · D-32 |
| T-433 | Câu hỏi, kết quả, thưởng, nhiệm vụ rõ ràng | CX-2 (hồ sơ 2) | – | docs/ai/tasks/T-433.md | Done | #101 · D-32 |
| T-435 | Đảo gợi ý bước tiếp, contest, panel xây/sửa, nền đăng nhập | CX-3 (hồ sơ 1) | – | docs/ai/tasks/T-435.md | Done | #103 · D-32 |
| T-402b | Số dư sau lệnh đảo + mock khớp server | CX-3 (hồ sơ 1) | – | docs/ai/tasks/T-402b.md | Done | #97 (+ backend #96) |
| T-502 | Web: thiết kế, token `--dtt-*`, logo, minh họa SVG | GM-1 | – | docs/ai/tasks/T-502.md | Done | #102 |
| T-503 | Web: RPC đọc cho giáo viên + nối Supabase thật + bảng màu T-502 | CX-2 (hồ sơ 2) | `dtt-wt/T-503-webapi` | docs/ai/tasks/T-503.md | Done | #105 |
| T-503b | EF accounts-create/reset-pin/set-status | CX-2 (hồ sơ 2) | – | docs/ai/tasks/T-503b.md | Done | #107 |
| T-503c | `content-import` import `web/src/content/*` ngoài `backend/` → CLI không deploy được; cần bản sao sinh tự động trong `_shared` + kiểm CI | – | – | – | Done | #110 · đã deploy content-import lên dev |
| T-438 | Contest đánh trên đảo thật (D-34) | CX-3 (hồ sơ 1) | `dtt-wt/T-438-contest` | docs/ai/tasks/T-438.md | Done | #112 · đã deploy dev (kèm migration sửa ràng buộc) |
| T-439 | Dữ liệu demo: Lớp 8A1, bộ đề Ôn tập Python 8, đảo có công trình + vật liệu, DEMO.md | CX-2 (hồ sơ 2) | `dtt-wt/T-439-demo` | docs/ai/tasks/T-439.md | Done | #111 · đã seed Lớp 8A1 lên dev |
| T-436 | Biển khu vực + độ nhạy zoom | CX-3 (hồ sơ 1) | `dtt-wt/T-436-sea` | docs/ai/tasks/T-436.md | Done | #106 |
| T-437 | Trận hợp lý: lối vào, đi theo ô, phá công trình trước Nhà chính, chia làn, lính đuổi quái | subagent Claude | `dtt-wt/T-437-combat` | docs/ai/tasks/T-437.md | Done | #108 (+#109 config_version 2.0.0) |
| T-437b | Hiển thị trận theo D-33: cảnh vào cổng, Nhà chính 2×2, khe bãi biển | sau T-437 | – | – | Done | gộp vào #108 |
| T-414 | Sự kiện pilot + lỗi client (RPC, hàng đợi client) | CX-2 (hồ sơ 2) | `dtt-wt/T-414-telemetry` | docs/ai/tasks/T-414.md | Done | PR #88; CI xanh; Unity EditMode 246/1; nối Presentation để sau; CL-1 tự duyệt 18/12 |
| T-407a | Hiển thị trận v2 theo sim: cảnh `CombatPlayground` chơi được (triển khai tối giản, VAT đám đông, công trình hư, ảnh 3 đợt, simHash khớp vector) | CX-3 | `dtt-wt/T-407a-combat` | docs/ai/tasks/T-407a.md | Done | PR #70; EditMode 158/1 skip, PlayMode 1/1; simHash 3 đợt khớp vector; fps đợt 3 TB 1893/1% 455 (máy dev); CL-1 tự duyệt 18/12 |
| T-143 | Chốt tài liệu sau GC: UI (PR #31) + art (ART_BIBLE B2, khóa CONCEPT_BOARD trong PR #32) | CL-1 (+GM-1) | — | BACKLOG | Done | |
| T-140 | Phỏng vấn PM → CONCEPT_BRIEF | GM-1 + PM | — | xem spec | Done | PR #10; phong cách B2 + Minifigure (D-26) |
| T-141 | Concept asset 3D — V1 (PR #12–#17) + Vòng 2 gọn (PR #24); **PM chốt GC 10/12** (ảnh hiện có đủ để dựng; ảnh bổ sung làm theo lô khi tới món cần) | GM-1 | — | xem spec | Done | Gói VFX đã lấy (BATCH-01) |
| T-142 | Concept UI — xong lô 1–3 (22 màn game + 9 web, PR #20–#23), PM duyệt | GM-1 | — | xem spec | Done | Gói UI đã lấy (BATCH-02) |
| T-101c | Nguồn miễn phí font/icon/âm thanh — xong (PR #25); BATCH-03 PM duyệt, đã tải 14 gói (PR #26) | GM-1 | — | docs/ai/tasks/T-101c.md | Done | Mở khóa T-109 |
| T-109 | UI kit nền: tokens/USS, 35 sprite @2x, 23 icon, 9 FontAsset tiếng Việt — xong (PR #27), EditMode 10/10 | GM-1 | — | docs/ai/tasks/T-109.md | Done | Font .asset qua LFS; mở khóa T-110a |
| T-110a | UXML 5 màn mẫu + 5 Components + UiContractTests — xong (PR #28), EditMode 23/23, PM duyệt 10/12 | GM-1 | — | docs/ai/tasks/T-110a.md | Done | Phần UI của G1 đạt; T-143 ghi: font url(), slice-scale px, picking-mode chỉ trong UXML |
| T-110b | UXML 16 màn/overlay còn lại + 8 Components — xong (PR #29), EditMode 47/47, PM duyệt 10/12 | GM-1 | — | docs/ai/tasks/T-110b.md | Done | Ảnh: docs/ai/reports/T-110b-shots |
| T-117 | Kịch bản hướng dẫn lần đầu (TUTORIAL.md) + vi.json 336 khóa — xong (PR #30), check_strings pass | GM-1 | — | docs/ai/tasks/T-117.md | Done | Mở: API_CONTRACT chưa có endpoint lưu cờ đã xem hướng dẫn (CX-2) |
| T-118 | Đường nhập art Unity + ArtCheck — xong (PR #33), EditMode 58/58; dự án chuyển Linear (P-36) | CX-3 | — | xem spec | Done | Ảnh Nhà dân trong Unity: docs/ai/reports/T-118/ |
| T-211 | Cổng backend + DTO + mock tĩnh | CX-1 | `dtt-wt/T-211-backend-ports` (`--code-only`) | xem spec | Done | PR #66; 88/88; DTO trận còn v1 → cập nhật sau T-205b; CL-1 tự duyệt 18/12 |

## Vòng thử đầu tiên (giao theo thứ tự khi hết "Còn chờ")

| Thứ tự | Agent | Task | Còn chờ |
| --- | --- | --- | --- |
| 1 | CL-1 | T-013 `gen-meta.py` + `run-tests.ps1` | Done 28/11 |
| 2 | CL-1 | T-010 GAME_RULES, T-011 hợp đồng API/dữ liệu | Done 28/11 |
| 3 | CX-1 | T-005 `sim/` (`--code-only`) | Done 28/11 (PR #3) |
| 4 | CX-3 | T-004a khung Unity → T-004b | Done 28/11 (PR #5, CL-1 làm T-004b) |
| 5 | CL-2 | T-012 CI | – (remote đã có) |
| 6 | CX-2 | S-01 Supabase dev + CI backend | A-03 (PM tạo project), T-012 |
| 7 | GM-1 | T-101a rà soát asset môi trường | A-02 (đăng nhập Gemini CLI) hoặc phiên Antigravity |

## Done

| ID | Việc | Ngày |
| --- | --- | --- |
| T-001 | Dọn đĩa: D 6.3 → 44.6 GB, C 12.4 → 13.3 GB (gồm trim vhdx Docker 54 → 36.4 GB) | 09/12/2026 |
| T-201 | Định dạng bộ đề: schema, validator, model C# (PR #6; CX-1 lần 1 + CL-1 hoàn tất, khôi phục dấu tiếng Việt) | 28/11/2026 |
| T-004a | Khung Unity URP viết tay (CX-3) | 28/11/2026 |
| T-004b | Bootstrap batchmode, sửa asmdef test, dời PanelSettings, smoke build (PR #5, CL-1) | 28/11/2026 |
| T-005 | Khung `sim/` + RNG tất định (PR #3; review thêm shim Application) | 28/11/2026 |
| T-010 | GAME_RULES v0.1 + `content/config` (PR #1, PM duyệt P-28) | 28/11/2026 |
| T-011 | DATA_MODEL + API_CONTRACT nháp v0.1 (PR #1; CX-2 rà §11 ở S-01) | 28/11/2026 |
| T-013 | `gen-meta.py` + `run-tests.ps1` (PR #2, CL-1 làm thay CL-2) | 28/11/2026 |
| G0a | PM trả lời Q-01…Q-06, Q-23 (Q-15 chưa chốt → P-27) | 28/11/2026 |
| T-002 | Git + GitHub: `dev` + remote `origin` (P-25) | 28/11/2026 |
| – | Bộ cấu hình agent, context, plan, skill ban đầu (rà soát 2 vòng: 5 + 3 reviewer, gồm Codex thật) | 28/11/2026 |
