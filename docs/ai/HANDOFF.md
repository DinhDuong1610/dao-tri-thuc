# Handoff

## 19/12/2026 (chiều) — CL-1: D-33 luật trận, biển khu vực, web nối server
- Merge: #105 T-503, #106 T-436, #107 T-503b, #108 T-437 (D-33, config 2.0.0), #109 config_version 2.0.0.
- Server dev: đã `db push` (teacher, combat_entries, accounts, config_version_2) và deploy 10 EF; **chưa deploy `content-import`** (T-503c). Đăng nhập thử 200, `get_app_config` = 2.0.0.
- Bản chơi thử: `D:/IT/TRAINING/UNITY/dtt-play-dev` (commit 83f40fe, config 2.0.0).
- Bẫy: worktree `--code-only` không tải LFS → trước khi chạy Unity phải `git lfs pull` (lỗi giống Library hỏng: Missing AudioClip, FreeType). Hook pre-commit rất chậm ở worktree có LFS (~10 phút).
- Vòng UX sau: "Quái a/b" → "Đã hạ"; thanh máu quái; nâng tháp bằng nhấp tháp; công trình cũ trên ô cấm không tự dời.

## 19/12/2026 — CL-1: duyệt trải nghiệm vòng 1–2 (D-32), web giáo viên mở lại
- PM chơi bản thật, chê trải nghiệm → D-32, chuẩn `docs/ux/GAMEPLAY_REVIEW.md`. Đã merge: #98 camera tự do, #99 thuyền đổ bộ + bệ sáng + HUD trận, #100 chọn/kéo-thả công trình, #101 câu hỏi/kết quả/thưởng, #103 gợi ý bước tiếp/contest/panel. CL-1 tự chạy EditMode 319/1 bỏ qua, PlayMode 4/4, Release sau mỗi lần gộp.
- Bản chơi thử mới: `D:/IT/TRAINING/UNITY/dtt-play-dev/DaoTriThuc.exe` (commit 46c5299, giữ `supabase.json` dev).
- Web (PM 19/12: subagent Claude + Gemini): T-502 #102 merge; T-501 PR chờ CI. Tiếp: T-503 (RPC đọc + nối Supabase + bảng màu T-502).
- Còn ghi cho vòng UX sau: thanh máu quái khó thấy; "Quái a/b" → "Đã hạ"; nâng tháp bằng nhấp tháp; khu vực đảo nhỏ, biển phẳng; contest khoảng trống trên công thức; GM1-slot đang ở nhánh art/T-502 (đã merge, remote đã xóa).

## 11/12/2026 — CL-1: G1a đạt

- Merge T-121d (PR #44), T-133 nước SDF bờ (PR #45), S-06b camera battle/overview + đo trung vị (PR #47). T-125a bộ cây/đá (PR #46, PM duyệt).
- **G1a đạt** (PM duyệt vòng 2, 11/12). Ảnh `docs/ai/reports/G1a-r2/`. High 1080p battle trung vị 148,6/98,0 fps; lượt đầu sau build luôn chậm — đo theo trung vị 3 lượt.
- Treo: đề xuất giảm bão hòa `grass-light`/`-hi` của palette (GM-1) — chưa quyết; khung battle không gồm cổng quái (có chủ đích).
- T-125b đạo cụ + đảo xa + mây (PR #48, PM duyệt). T-126a (PR #49) + T-126b (PR #50) PM duyệt: đủ 10 loại công trình × mọi cấp. T-127 (PR #51) PM duyệt: 3 vai × Lv1–3 đủ. Tinh thể Pháp sư băng còn nhạt — xem lại ở T-131 (emissive/bloom trong trận). T-128 (PR #52) PM duyệt: đủ 3 loại quái; T-131 đặt animator.speed Fast ≈ 1,39, Tank ≈ 0,65. T-129 (PR #53) xong. PM ủy quyền CL-1 tự duyệt tới hết 3D-2. T-130 (PR #54) xong: mọi model 3D-2 đã có. T-131 (PR #55) xong → **giai đoạn 3D-2 đóng**: 77 prefab (LOD/collider/static), AC_Robot/AC_Monster, RegionLayout 16 vị trí, emissive sáng lại trong ArtCheck.

### Còn mở sau 3D-2 (cần PM)
- FPS High 1080p: đã điều tra 11/12 — **không do T-131**. Đo xen kẽ cùng lúc: bản trước T-131 ~74 / 36 fps, bản hiện tại ~71 / 35, tắt static batching ~78 / 37 (chênh nằm trong nhiễu). Máy lúc đó chậm hơn hẳn (Chrome chiếm ~26% GPU Iris Xe). Lưu ý: có app nền dùng GPU thì 1% thấp High 1080p ~35 < 45 — cân nhắc khi chốt mặc định High/Low cho máy học sinh. PM không yêu cầu đo lại sạch.
- Đề xuất giảm bão hòa cỏ (GM-1) chưa quyết. Tinh thể Pháp sư băng còn nhạt — xem lại khi có bloom trong trận.
- FBX robot có thể xuất 24 fps (event khung 12 = 0,5 s thay vì 0,4 s) — hợp đồng theo khung, không ảnh hưởng.
- CX-2: endpoint cờ hướng dẫn (tutorial flag) vẫn chờ. Pha lê/đèn chưa phát sáng trong ArtCheck do lỗi `_EMISSION` (CX-3).

## 10/12/2026 (tối) — CL-1: robot, quái, S-06, P-34 rev 3, T-121c, G1a vòng 1

- Merge: T-123 robot Xạ thủ (PR #39), T-124 quái thường (PR #40), S-06 spike hiệu năng (PR #41), T-121c sửa pháp tuyến đảo (PR #42), sửa builder ghi override prefab + bằng chứng G1a (PR #43).
- P-34 rev 3 chốt (FPS là tiêu chí chính; bóng phủ đảo ~150 m; trần tris/batches đếm cả bóng). ART_BIBLE §5/§9 theo rev 3.
- **G1a vòng 1**: PM duyệt model, chưa duyệt cảnh. Mở T-121d (GM-1, đất + tường), T-133 (CX-3, nước) song song; sau đó S-06b (CX-3, camera `battle`, 1% thấp, đo lại) → ảnh `docs/ai/reports/G1a-r2/` → PM xem vòng 2.
- Đo lại cùng máy dao động lớn: High 1080p 113/54 → 86–87/41–42; nghi nhiệt, chưa kiểm chứng (S-06b làm).
- Còn treo: loop Idle + OnHit khung 12 (robot), animator speed ≈1,04 (quái) khi lắp trận (T-131); CX-3 sửa mất `_EMISSION` khi `-nographics`; CX-2 endpoint cờ hướng dẫn. T-125…T-130 chỉ cần model đã duyệt — GM-1 nhận sau T-121d.
- Lệnh đo: `tools/build/build-perf.ps1 -ProjectPath .\unity -Out .\Builds\Perf`; `tools/build/run-perf.ps1 -Exe .\Builds\Perf\PerfIsland.exe -Out .\TestResults\perf`.

## 10/12/2026 — CL-1: cổng GC đạt; UI game xong phần UXML

- **GC đạt (PM chốt 10/12)**: duyệt Vòng 2 gọn T-141 (PR #24); ảnh hiện có đủ để dựng. Ảnh bổ sung (vd robot theo vai xoay 3 góc, mặt sau/trên công trình) chỉ làm theo lô khi tới món cần.
- Song song trong lúc chờ GC (GM-1, không sinh ảnh): T-101c nguồn font/icon/âm thanh (PR #25), BATCH-03 PM duyệt + CL-1 tải 14 gói (PR #26); T-109 UI kit nền (PR #27, CL-1 sửa API TextCore, FontAsset qua LFS); T-110a 5 màn mẫu (PR #28) và T-110b 16 màn + 8 component (PR #29), PM duyệt cả 21 màn; T-117 TUTORIAL.md + vi.json 336 khóa (PR #30).
- Bài học Unity 6.0 USS (ghi vào UI_STYLE_GUIDE ở T-143): `-unity-font-definition` không nhận `var()`; `-unity-slice-scale` cần `px`; `picking-mode` chỉ đặt trong UXML; Toggle cần `width/min-width` cho `.unity-toggle__input`. Chụp UXML trong Unity: PlayMode test tạm render vào RenderTexture (không commit).
- Mở: API_CONTRACT chưa có endpoint lưu cờ đã xem hướng dẫn (CX-2).
- **Tiếp theo**: T-143 (chốt tài liệu art/UI theo ảnh đã duyệt), mở stash T-120 + review T-118, rồi T-121…T-124.

## 09/12/2026 (đêm) — CL-1: T-140 xong, D-26, giao T-141 lô 1

- T-140 DONE (~4,6 h phỏng vấn): `docs/art/CONCEPT_BRIEF.md` + 21 ảnh (đổi PNG → WebP, 27 MB → 2,4 MB), PR #10 đã merge.
- D-26: phong cách B2 (gạch nhựa lai stylized), robot/quái tỉ lệ Minifigure; UI game + VFX lấy gói miễn phí (shortlist); PM chấp nhận rủi ro nhãn hiệu → chỉ dùng nội bộ, không phát hành công khai khi còn dáng Minifigure.
- T-141/T-142 có mục "Bổ sung sau T-140" (duyệt 2 vòng, shortlist VFX/UI).
- Đang chạy nền: `agy-task.sh run ../dtt-wt/GM1-slot T-141` lô 1. Sau đó: T-142 lô 1 (shortlist UI + UI-KIT/SCR-ISLAND/PVE/REGION).
- Vẫn hoãn tới GC: review T-120 (git stash trong GM1-slot) và T-118.

## 09/12/2026 (khuya) — CL-1: D-25 concept trước, dựng sau; giao T-140

- PM: Gemini phỏng vấn lấy yêu cầu → ảnh concept toàn bộ asset 3D + UI → PM duyệt hết (gate **GC**) → mới dựng model. Thêm 3D-C (T-140, T-141, T-142, T-143, GC) vào BACKLOG/ROADMAP.
- T-120 (Gemini) xong: style kit + Nhà dân 5.688 tam giác — sạch nhưng đơn giản hơn concept nhiều; **cất trong `git stash` của GM1-slot** ("T-120 work…"), review sau GC. T-118 (Codex) xong, nằm trong `dtt-wt/T-118-art-import`, review sau GC.
- Đang chạy nền: `agy-task.sh run ../dtt-wt/GM1-slot T-140` (tương tác với PM, timeout 24 h).

## 09/12/2026 (khuya) — CL-1: kế hoạch giai đoạn 3D, giao T-120 + T-118

- BACKLOG M1 viết lại: 3D-0 (T-120 GM-1, T-118 CX-3) → 3D-1 bộ mẫu (T-121…T-124, S-06 đo hiệu năng) → **G1a** → 3D-2 sản xuất (T-125…T-130) → 3D-3 lắp vào game (T-131, T-116, T-111, T-108) → G1; UX-UI (T-101c, T-109, T-110a/b, T-117) xen kẽ. ROADMAP thêm G1a.
- Máy PM: Intel Iris Xe, i5-1340P, 16 GB → P-34 rev 3 (10/12, theo S-06): tiêu chí FPS — High ≥ 60 TB & ≥ 45 1% thấp ở 1080p, Low ≥ 30 ở 720p; bóng phủ cả đảo (~150 m); trần bộ đếm gồm bóng High 900k/450 batch, Low 500k/300; ngân sách từng model giữ như rev 2.
- Đang chạy nền (trong phiên CL-1): GM-1 T-120 (`agy-task.sh run ../dtt-wt/GM1-slot T-120`), CX-3 T-118 (`codex-task.sh 3 ../dtt-wt/T-118-art-import …`).
- Review: T-120 FBX/PNG chưa có `.meta` → CL-1 nhập bằng Unity batchmode trước khi commit; dùng ArtCheck của T-118 để chụp/đo.

## 09/12/2026 (khuya) — CL-1: giao việc GM-1 bằng lệnh (P-35)

- Antigravity có CLI `agentapi` (`~/.gemini/antigravity/bin/agentapi.bat` → `language_server.exe agentapi`), cần `ANTIGRAVITY_LS_ADDRESS`/`ANTIGRAVITY_CSRF_TOKEN` (đọc từ `~/.gemini/antigravity/daemon/hub_*.json` của tiến trình đang sống) và `ANTIGRAVITY_PROJECT_ID`. Model id: `gemini-4-neon-medium`.
- `tools/agents/agy-task.sh` (register-last/prepare/run/send/status). Worktree cố định `../dtt-wt/GM1-slot` (Unity) ↔ Project `c1cd0345-…` (đăng ký trong `.git/agy-projects`).
- Thử trọn vòng T-AGY0: DONE sau ~30 s, đúng worktree/nhánh, báo cáo UTF-8 đúng dấu, chỉ tạo file được phép. Đã dọn (slot về `art/GM1-slot`).
- Bước tiếp: lập kế hoạch giai đoạn 3D + UX-UI; PM: Q-27, Q-28, A-06.

## 09/12/2026 (tối) — CL-1: kiểm kết nối agent, áp quyết định D-24

**Kết nối (đã thử thật)**
- Codex hồ sơ 1/2/3 + `gpt-6.2-sol` medium: chạy lệnh shell trong sandbox `workspace-write` → `SHELL_OK` (32/19/16 s), không còn lỗi UAC 1223.
- `codex-task.sh`: tự chuyển hồ sơ khi hết hạn mức; thử bằng `CODEX_BIN` giả: 1 hết → chạy 2; 1 đang nghỉ → bỏ qua; cả 3 hết → mã 75.
- Antigravity: tạo Project `dao-tri-thuc` (nhánh dev), hội thoại "Blender MCP Connection Test", Gemini 4 Neon Medium → `GM1_PING_OK`: đọc đúng vai trò GM-1, Blender MCP 12 công cụ, scene Blender 5.3.0 (3 object mặc định). Cảnh báo addon MCP v2.0 giao thức 16 < 19 (A-06). Repo không bị sửa.

**Quyết định mới:** D-24 (PM: vai trò, model, 3D tự dựng bằng Blender MCP), P-31 (Codex sol2 + tự chuyển hồ sơ), P-32 (GM-1 qua Antigravity, mỗi task một Project trỏ worktree), P-33 (model dựng bằng script, chưa dùng công cụ sinh AI — Q-27), P-34 (ngân sách hiệu năng 3D khởi điểm).

**Bước tiếp**
- CL-1 lập lại kế hoạch M1 thành **giai đoạn 3D** (thay T-101…T-108 thu thập asset): style frame → bộ model mẫu (1 đảo, 1 công trình, 1 robot, 1 quái) → spike hiệu năng S-06 → sản xuất hàng loạt. Song song UX-UI (T-109, T-110).
- PM: Q-27 (công cụ sinh AI/tải asset), Q-28 (cấu hình máy), A-06 (cập nhật addon Blender MCP), A-03 (Supabase).

## 09/12/2026 — CL-1: rà soát lại kế hoạch + trạng thái máy

**Không có thay đổi từ 28/11** (dev `4ab1c7b`, không worktree, không PR mở). Test trên dev: `dotnet test` 20/20, `tools/content/tests` OK, `tools/unity/tests` OK.

**Máy (09/12)**
- D: **6.3 GB** trống (28/11: 15.4) — dưới ngưỡng 10 GB của `new-worktree.sh` cho worktree Unity. Docker vhdx 57.4 GB (chưa nén, A-01 chưa làm); thêm `D:/IT/TRAINING/UNITY/game-bon-wt` 5.7 GB + `game-bon` 3.1 GB (dự án khác của PM, từ 29/11). C: 12.4 GB (đạt ≥ 10).
- Gemini CLI: vẫn đòi đăng nhập (A-02). Codex hồ sơ 1: có auth, UAC chưa thử lại (A-05). `gh` đăng nhập `DinhDuong1610` (repo, workflow). Supabase: chưa có project (A-03).

**Cập nhật cuối ngày 09/12:** T-001 Done — D: 44.6 GB, C: 13.3 GB. CX-3/GM-1 hết bị chặn vì đĩa. Docker Desktop trên máy hay kẹt socket khi tắt (xem T-001-disk.md).

**Chặn theo lane**
- CX-1: A-05 (UAC). Việc sẵn: S-03 (đường găng), T-211.
- CX-2: A-03 + T-012. Việc sẵn: S-01.
- CX-3: **đĩa D:** (mọi task Unity). Việc sẵn: T-410, T-006.
- GM-1: A-02 hoặc phiên Antigravity; S-04 cần thêm đĩa.
- CL-1 làm được ngay: T-012 (CI), T-014 (ACCEPTANCE).

**Tiến độ so với ROADMAP:** M0 dự kiến 5–6 ngày, đã 12 ngày lịch (chờ PM 11 ngày). Pilot chưa chốt (P-27); 10–12 tuần + 20% từ nay → khoảng cuối 02–03/2027, sau Tết.

## 28/11/2026 — CL-1: T-004a/b, T-201 merge; vòng thử đầu tiên gần xong

**Đã merge vào `dev`**
- PR #5 T-004a (CX-3) + T-004b (CL-1): project Unity URP mở sạch, smoke build chạy, EditMode/PlayMode pass. Sửa asmdef test trùng tham chiếu; PanelSettings → `UI/PanelSettings/GamePanelSettings.asset`.
- PR #6 T-201: CX-1 làm schema/validator/vector rồi dừng (lỗi 1223 hai lần); CL-1 làm model C# + test, **khôi phục dấu tiếng Việt** bị worker ghi thành `?`.
- PR #7: `codex-task.sh` ép UTF-8; AGENTS.md thêm quy tắc mã hóa.
- Trạng thái `dev` `e31480e`: `dotnet test` 20/20, `python -m unittest discover tools/content/tests` 21/21, `tools/unity/tests` 11/11.

**Đang chặn**
- **A-05**: Codex hồ sơ 1 cần PM bấm UAC (sandbox `elevated`) → chặn T-211. Hồ sơ 3 (CX-3) chạy được.
- A-01 dọn đĩa (29/11), A-02 đăng nhập Gemini CLI, A-03 Supabase.

**Bước tiếp**
- T-211 (CX-1) khi PM có mặt để duyệt UAC. Song song có thể giao CX-3: T-410 (build pipeline) hoặc T-401 sau T-211; CL-1 viết spec T-012 (CI) — remote đã có.

**Lệnh**
```bash
tools/agents/new-worktree.sh T-211 backend-ports feat --code-only
tools/agents/codex-task.sh 1 ../dtt-wt/T-211-backend-ports docs/ai/tasks/T-211.md ../dtt-wt/T-211-backend-ports/docs/ai/reports/T-211.out
```

## 28/11/2026 — CL-1: T-005 merge; giao T-201 + T-004a

**Đã làm**
- Review T-005 (CX-1): chạy lại build/test/format ngoài sandbox (11/11), sửa thiếu shim `IsExternalInit` ở Application → PR #3 merge `10e7d6b`.
- Sửa `gen-meta.py` crash trên console cp1252 → PR #4 `7abc524`.
- Giao song song: **T-201** → CX-1 (`../dtt-wt/T-201-content-format`), **T-004a** → CX-3 (`../dtt-wt/T-004a-unity-skeleton`). Cả hai chạy nền trong phiên CL-1.

**Bài học vòng thử**
- Sandbox Codex không restore NuGet qua TLS (NU1301) → worker tự tải gói bằng Python vào `obj/`; reviewer phải chạy lại lệnh gốc ngoài sandbox.

**Bước tiếp**
- Review T-201, T-004a khi xong; T-004a xong → T-004b (cần D ≥ 25 GB, sau A-01 ngày 29/11). Sau T-201 → T-211 (CX-1).

**Lệnh chạy lại nếu phiên đóng**
```bash
tools/agents/codex-task.sh 1 ../dtt-wt/T-201-content-format docs/ai/tasks/T-201.md ../dtt-wt/T-201-content-format/docs/ai/reports/T-201.out
tools/agents/codex-task.sh 3 ../dtt-wt/T-004a-unity-skeleton docs/ai/tasks/T-004a.md ../dtt-wt/T-004a-unity-skeleton/docs/ai/reports/T-004a.out
```

## 28/11/2026 — CL-1: merge PR #1, #2; giao T-005

**Đã làm**
- Merge squash vào `dev`: PR #1 (T-010 GAME_RULES v0.1 + config, T-011 DATA_MODEL/API_CONTRACT) → `a0a62f1`; PR #2 (T-013 gen-meta + run-tests, CL-1 làm thay CL-2) → `c44a68a`. Xóa nhánh + worktree T-013.
- Giao **T-005** cho CX-1: worktree `../dtt-wt/T-005-sim-harness` (`--code-only`), `codex-task.sh 1` **chạy nền trong phiên CL-1** (đóng phiên = tiến trình chết → chạy lại lệnh dưới).

**Tiến trình đang chạy**
- Codex CX-1, T-005 → `../dtt-wt/T-005-sim-harness/docs/ai/reports/T-005.out` (+ `.log`).

**Bước tiếp**
- T-005 xong → review (CL-1 nếu CL-2 vắng) → merge → giao T-201 (CX-1) và T-004a (CX-3) song song; T-211 sau T-201.
- PM 29/11: dọn đĩa (A-01); A-02 đăng nhập Gemini CLI.

**Lệnh**
```bash
tools/agents/codex-task.sh 1 ../dtt-wt/T-005-sim-harness docs/ai/tasks/T-005.md ../dtt-wt/T-005-sim-harness/docs/ai/reports/T-005.out
```

## 28/11/2026 (khuya) — CL-1: spec T-201, T-211; báo cáo đĩa

**Đã làm**
- Spec `docs/ai/tasks/T-201.md` (schema bộ đề, validator Python + mã lỗi dùng chung, model C#, bộ ví dụ) và `T-211.md` (IBackendClient, DTO, file mẫu API, mock tĩnh). BACKLOG tách T-201b (Excel).
- T-004a loại `Infrastructure/Mock/**` (vùng T-211) để CX-1/CX-3 chạy song song.
- Kiểm kê đĩa xong: `docs/ai/reports/T-001-disk.md` (C: 6.6 GB, D: 15.4 GB trống). Khuyến nghị: dọn Docker WSL 54 GB (D:), Temp + Gradle cache ~8 GB (C:).

**Đang chặn**
- T-013: CL-1 làm xong (PR #2, worktree `dtt-wt/T-013-unity-tools`). PR #1, #2 chờ review/merge → sau đó giao T-005 (CX-1).
- PM: A-01 dọn đĩa dời sang 29/11 (đã prune image, chưa nén vhdx — D: vẫn 15.4 GB); A-02 đăng nhập Gemini CLI.

**Lệnh tiếp**
```bash
tools/agents/new-worktree.sh T-013 unity-tools feat --code-only   # CL-2
```

## 28/11/2026 (tối) — CL-1: T-010 + T-011 bản nháp

**Đã làm**
- `docs/design/GAME_RULES.md` v0.1-draft: học/chấm, tiến trình requirement, PvE (tiếp viện, nâng quân trong trận, tất định, C+, khôi phục), kinh tế, đảo + danh mục (tổng 1.210), contest, khu vực, chấm lại, bảng bất biến.
- `content/config/{learning,combat,economy,island,contest,region}.json` + `name-blocklist.txt` (đã kiểm JSON, tick, tổng danh mục; không quân → thua ở đợt 2).
- `docs/tech/DATA_MODEL.md` (bảng, ràng buộc, RLS, hàm) và `docs/tech/API_CONTRACT.md` (quy ước, lỗi, idempotency, endpoint game/web/vận hành, vector dùng chung).
- ARCHITECTURE §5: C+ Accepted, lệnh triển khai do server kiểm trước mỗi đợt (`wave-start`).
- QUESTIONS: thêm G0b Q-24…Q-26.
- Kiểm kê đĩa lần 1 timeout; đang chạy lại theo thư mục (nền), kết quả sẽ vào `docs/ai/reports/T-001-disk.md`.

**Còn lại / bước tiếp**
- PM đã duyệt Q-24…Q-26 (P-28…P-30). CL-2: review + merge PR #1.
- Sau T-005 merge: spec T-201 (schema nội dung) và T-211 (cổng + mock) cho CX-1 theo API_CONTRACT.
- CX-2 rà API_CONTRACT §11 khi S-01.

## 28/11/2026 (chiều) — CL-1: chốt G0a, spec vòng thử, remote

**Đã làm**
- PM trả lời G0a: Q-01 kiểm kê đĩa, Q-02 URP, Q-03 Supabase, Q-04 Antigravity/`gemini-2.5-pro`, Q-05 repo `DinhDuong1610/dao-tri-thuc`, Q-06 asset theo đợt, Q-23 C+. Q-15 (ngày pilot) **chưa chốt** → P-27. Ghi P-02/04/07/09 Accepted, thêm P-24…P-27.
- P-24: máy chỉ có .NET 10 → test/tool `sim/` nhắm `net10.0` (sửa ARCHITECTURE, BACKLOG, skill core).
- `gemini-task.sh` mặc định `gemini-2.5-pro`; GEMINI.md, ROLES, RISKS R-09 cập nhật.
- Commit `.codex/agents/*.toml` (6 subagent Codex), ghi trong ROLES §1.
- Spec: `docs/ai/tasks/T-013.md` (CL-2), `T-005.md` (CX-1), `T-004a.md` (CX-3).
- Kiểm kê đĩa chỉ đọc (đang chạy) → `docs/ai/reports/T-001-disk.md`.
- Thêm remote `origin`, push `dev`.

**Còn lại / bước tiếp**
- CL-2: làm T-013 ngay (`tools/agents/new-worktree.sh T-013 unity-tools feat --code-only`).
- CL-1: T-010 GAME_RULES + T-011 API_CONTRACT; sau khi T-013 merge → giao T-005 cho CX-1.
- PM: A-01 chọn mục dọn đĩa; A-02 đăng nhập lại Gemini CLI; A-03 tạo Supabase khi tới S-01; A-04 chốt ngày pilot.

**Lệnh**
```bash
tools/agents/new-worktree.sh T-005 sim-harness feat --code-only
tools/agents/codex-task.sh 1 ../dtt-wt/T-005-sim-harness docs/ai/tasks/T-005.md ../dtt-wt/T-005-sim-harness/docs/ai/reports/T-005.out
```

## 28/11/2026 — CL-1: bộ cấu hình + kế hoạch ban đầu

**Đã làm**
- Kiểm môi trường: Codex 3 hồ sơ (`gpt-6.1-sol` medium), Claude 2 hồ sơ (Opus 5.5 medium), Unity 6000.0.85f1 + 2022.3.62f3, Blender 5.3, Antigravity, git-lfs, gh (đăng nhập `DinhDuong1610`).
- Viết cấu hình agent (AGENTS/CLAUDE/GEMINI, ROLES, WORKFLOW, mẫu task, checklist review), 8 skill trong `.agents/skills/`, script `tools/agents/*`, hook git, kiến trúc/quy ước/test, art bible, nguồn asset, Blender, UX spec, style guide, roadmap, backlog (~90 task), rủi ro, DoD, câu hỏi PM.
- Rà soát vòng 1: 5 agent (sản phẩm, vận hành đa agent, kỹ thuật, art/UX/license, kế hoạch) → ~100 phát hiện, đã sửa.
- Rà soát vòng 2: nhất quán chéo, mô phỏng worker nhận việc, và **Codex CLI thật** (read-only) → ~60 phát hiện, đã sửa (tách T-004a/b, khóa ghi `dev` ngoài cây làm việc, hook kiểm index, LFS hook, `.gitattributes` sai cú pháp, C# 9 `record`, bảo mật RPC, xác thực trận đưa thành Q-23).
- Đã kiểm thật: `bash -n` mọi script, hook pre-commit (chặn thiếu `.meta`/khóa giả, cho qua ca đúng), `setup-git.sh`, `new-worktree.sh --code-only` (tạo/xóa), Codex `exec` read-only với cờ tắt plugin.
- Commit đầu `a857e86` trên nhánh `dev` (chưa có `main` — PM tạo khi muốn; chưa có remote).

**Phát hiện quan trọng về môi trường**
- Đĩa: D: ~14 GB, C: ~7.5 GB trống → chặn M0 (R-01, Q-01).
- Gemini CLI không liệt kê model `neon` và đòi đăng nhập lại; home đang `DO_NOT_TRUST` (Q-04).
- Cả 3 hồ sơ Codex bật plugin Chrome/computer-use; `codex-task.sh` đã tắt chúng cho phiên worker. `~/.codex-2`, `~/.codex-3` có `node_repl.env.CODEX_HOME` trỏ về `~/.codex` (PM tự sửa nếu cần).

**Còn lại / bước tiếp**
- PM trả lời G0a (`docs/ai/QUESTIONS.md`: Q-01…Q-06, Q-15) và Q-23.
- CL-2 làm ngay T-013 (không chờ G0a). Thứ tự vòng thử ở `docs/ai/TASKS.md`.
- Sau G0a: giao vòng thử đầu tiên (TASKS.md mục "Sẵn sàng giao ngay").

**Lệnh**
```bash
bash tools/agents/setup-git.sh
tools/agents/new-worktree.sh T-005 sim-harness feat --code-only
tools/agents/codex-task.sh 1 ../dtt-wt/T-005-sim-harness docs/ai/tasks/T-005.md ../dtt-wt/T-005-sim-harness/docs/ai/reports/T-005.out
```

### 11/12 — 3D-3: T-111 xong (PR #56); T-108 đang vòng 3
- T-111: 2 gói VFX trong `unity/Assets/ThirdParty/` (PM tải từ My Assets; cache `D:/UnityCache/AssetStore`), 12 FX variant, 19 SFX + 2 BGM, `FxCatalog`. Chỉnh sau: `FX-EXPLODE` thiếu lõi lửa.
- D-28: giữ tỉ lệ công trình theo ô; G1 không chấm tỉ lệ so concept.
- T-108 xong (PR #57): `Scenes/Dev/Beauty.unity`, `tools/unity/capture-beauty.ps1`; tự chấm island ~8, battle ~7,5–8 (ảnh `docs/ai/reports/T-108-*.webp`). Battle: FX còn nhỏ khi nhìn xa; góc trái dưới có mảng nước/tường lạ.
- PM ủy quyền CL-1 tự duyệt tới hết 3D-3 (T-108, T-111, T-116); dừng trước G1 (T-115).
- T-116 xong (PR #58): 15 chân dung `UI/Sprites/{Portraits,Avatars}`, `tools/unity/capture-portraits.ps1 -Verify` (EditMode có GPU). Lưu ý batchmode: `SubmitRenderRequest` trên preview scene và resolve MSAA đều trả ảnh rỗng → dùng `camera.Render()` + supersample.
- Nhiễu khi mở Unity có đồ họa: `ProjectSettings/GraphicsSettings.asset` và material `Art/VFX/Materials/M_FX_*` bị ghi lại → hoàn lại trước khi commit (chưa xử lý gốc).
- **3D-3 đóng.** Bước tiếp: **T-115 trình PM gate G1** (ảnh `docs/ai/reports/T-108-*.webp` + T-110a 3 màn UI + bảng hiệu năng); chờ PM chấm.

### 12/12 — **G1 đạt** (PM duyệt) → M1 3D + UX-UI đóng
- Còn chỉnh nhỏ sau (không chặn): FX-EXPLODE thiếu lõi lửa; FX nhỏ khi nhìn từ camera trận; góc trái dưới ảnh battle có mảng nước/tường lạ; cỏ/tinh thể băng nhạt (từ 3D-2).
- Bước tiếp: theo đường găng M2–M4 (T-211 CX-1 chờ A-05; lõi C#, backend, client trên mock) — CL-1 lập kế hoạch, PM chốt.

## 12/12 — T-134 + đề xuất trận v2
- T-134 (PR #59): prefab nhân vật nhìn +Z (con `Model` xoay 180°). EditMode 135/1 skip; beauty chụp lại đúng hướng.
- `docs/ai/proposals/COMBAT-V2.md`: tháp máy, robot xuống sân, quái phá công trình (hồi sau trận), phù chú, danh sách model GM-1. **Chờ PM chốt 5 câu mục 5** trước khi viết D-29/GAME_RULES.
- PM chốt D-29 (12/12): cả v2; công trình hư sau trận, sửa tốn vật liệu có trần; phù chú sau 0.1; số quái sau S-07; model A ngay, **B giao ngay sau A** (PM 12/12).
- PR #60: GAME_RULES §3 v2 (nháp, chờ PM duyệt). S-07 (CX-3) nộp, CL-1 đang build/đo. T-144 vòng 1 trên nhánh `art/T-144` (đã push, chưa PR), chờ PM chọn A/B. T-145 GM-1 đang làm.
- 12/12 cuối ngày: S-07 (PR #61, chốt 20/30/40 quái, đám đông baked), T-146 (PR #62, nhóm A trong Unity), T-147 (PR #63, nhóm B trong Unity) đã merge. Còn chờ PM duyệt PR #60 (GAME_RULES §3 v2) → sau đó CL-1 viết spec sim v2 (CX-1) + `combat.json` schema 2 + xác thực C+ (CX-2) + client trận v2 (CX-3).
- Lưu ý merge: không `git push --delete` nhánh trước khi chắc PR đã MERGED (12/12 lỡ đóng PR #62, đã khôi phục).

## 18/12 — PM duyệt luật trận v2
- PR #60 merge: GAME_RULES §3 v2 là luật chính thức (dòng trạng thái đầu file còn chữ "nháp" — sửa trong PR sim v2). Tiếp: spec sim v2 (CX-1), `combat.json` schema 2, xác thực C+ (CX-2), client trận v2 (CX-3).
- 18/12: PM ủy quyền **CL-1 tự duyệt/merge và chuyển bước không cần hỏi** để hoàn thành game (không phải Codex tự duyệt); vẫn hỏi PM cho gate G2/G3, DECISIONS mới, thao tác tài khoản, xóa dữ liệu ngoài dự án. Codex đổi sang `gpt-6.3-astra` medium (PR #65). T-205a merge (PR #64).
- 18/12: T-205b (PR #67), T-211 (PR #66), T-206 (PR #68) merge. **Hồ sơ Codex 3 không dùng được `gpt-6.3-astra`** (tài khoản ChatGPT không hỗ trợ) → việc Codex chạy hồ sơ 1/2; nếu hồ sơ 2 cũng lỗi thì dùng `CODEX_MODEL=gpt-6.2-sol` cho hồ sơ đó (báo PM).
- 18/12: T-202 (#69), T-407a (#70, cảnh trận v2 chơi được, simHash khớp vector), T-207 (#71) merge. Mở: catalog đảo chưa có công trình nhóm B (Thư viện, Lò rèn, Đài phun nước, Cối xay gió, Cầu cảng lớn) — cần luật công dụng trong GAME_RULES §6 (PM duyệt) trước khi thêm vào `island.json`; vị trí Doanh trại khởi đầu/Bến thuyền tránh điểm đổ bộ. DTO trận trong `Application/Ports` còn v1.
- 18/12: T-210 (#73), fix test replay T-407a (#74 — bài học: merge nhánh Unity sau khi dev đổi `combat.json` phải chạy lại EditMode), T-112 (#75) merge. T-401 (client vòng chơi đầy đủ trên mock) giao hồ sơ 1.
- 18/12: PM yêu cầu xóa ổ ảo Docker → CL-1 tắt Docker Desktop + `wsl --shutdown`, xóa `D:/DOCKER-BUILD/DockerDesktopWSL/disk/docker_data.vhdx` (38,6 GB; mọi image/container/volume Docker cũ mất, Docker tạo đĩa trống khi mở lại). D: trống 46,7 GB. Docker Desktop đang tắt.
- 18/12: PM yêu cầu chạy song song nhiều luồng; PM duyệt hồ sơ Codex 3 dùng `gpt-6.2-sol` (hồ sơ 1, 2 dùng astra). Luồng: hồ sơ 1 T-401 (client), hồ sơ 2 T-301 (backend, cần PM bấm Yes UAC), hồ sơ 3 T-501 (web), GM-1 việc riêng.
- 18/12: PM: **không dùng hồ sơ Codex 3** (tài khoản chỉ có model cũ); **tập trung game Unity, web giáo viên để sau** (T-501 tạm dừng). Hồ sơ 1: T-205c; hồ sơ 2: T-301 backend.
- 18/12: Đổi `content/config/*.json` → chạy `python tools/backend/sync-config.py` (bundle Edge Function) và chạy lại EditMode Unity (replay test).
- 18/12: Build game: `tools/build/build.ps1 -Config Development|Release -Out <thư mục trống>` (xem `docs/tech/BUILD.md`); Release tự kiểm không có mock. Code tính năng thật không được bọc `#if UNITY_EDITOR || DEVELOPMENT_BUILD`.
- 18/12: Nhánh Unity tạo trước khi nhánh khác merge → gộp `dev` và chạy lại EditMode + build Release trước khi merge.
- 18/12: Unity lỗi lạ (prefab thiếu script, `PerfStage` không tìm thấy) dù code đúng → `Library` worktree hỏng; thử `dev` sạch trên cùng worktree để xác nhận rồi chép lại `Library` từ `../dtt-wt/GM1-slot/unity/Library`.
- 19/12: **A-03 xong** — PM tạo project Supabase dev (Singapore), `.env` gốc repo có URL/anon/ref (gitignored), CLI đã `login` + `link` (`backend/`). CL-1 đã `db push --remote` 17 migration, `functions deploy --remote` 7 EF, `secrets set DTT_PIN_PEPPER` (giá trị chỉ trong `.env` + Supabase). `auth-login` trả 401 đúng với tài khoản lạ. Thiếu `get_app_config` + dữ liệu lớp thử → T-305d.
- 19/12: Dev Supabase có lớp thử (`python tools/backend/seed-dev.py`, PIN trong `.env.dev-accounts` gitignored — chạy seed với stdout bị chặn). Bản chơi thử Release: `D:/IT/TRAINING/UNITY/dtt-play-dev/DaoTriThuc.exe` (có `supabase.json` dev, ngoài repo). Nợ: `package.ps1` tạo zip với `\`.
