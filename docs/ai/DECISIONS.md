# Decisions

Chỉ ghi quyết định **PM đã chốt** về sản phẩm, mang sang từ dự án cũ (mã gốc `DEC-xxx` giữ trong ngoặc để tra cứu ở [legacy-v1/decisions.md](../sources/legacy-v1/decisions.md)). Các đề xuất kỹ thuật cũ (Dev-proposed) **không** mang sang — sẽ quyết lại khi lập kế hoạch.

Không bàn lại các mục dưới đây trừ khi PM yêu cầu.

| Mã | Ngày | Quyết định |
| --- | --- | --- |
| D-01 | 10/11/2026 | Học sinh dùng game Unity; giáo viên dùng web; dữ liệu dùng chung qua máy chủ. (DEC-002) |
| D-02 | 10/11/2026 | Chỉ dùng asset miễn phí, nguồn rõ ràng; kiểm tra giấy phép đúng bản tải. (DEC-003) |
| D-03 | 11/11/2026 | Nền tảng học sinh: **Windows cài đặt**; chưa làm WebGL/điện thoại. (DEC-011) |
| D-04 | 11/11/2026 | Lớp thử đầu: **Tin học (Python) THCS**. (DEC-012) |
| D-05 | 11/11/2026 | Thử 1 lớp ~10 học sinh, phòng máy Windows, mạng ổn. (DEC-013) |
| D-06 | 11/11/2026 | Backend: dịch vụ quản lý **có gói miễn phí** (DB + auth + realtime); PM tạo tài khoản, không phát sinh phí (cách cập nhật khu vực: xem P-19). Học sinh đăng nhập bằng tài khoản giáo viên cấp (tên + mật khẩu/PIN, không email). (DEC-014) |
| D-07 | 11/11/2026 | Giai đoạn nội bộ, PM chịu trách nhiệm dữ liệu; cần chính sách + đồng ý trước khi mở rộng. (DEC-015) |
| D-08 | 11/11/2026 | Thưởng lần đầu gắn với **bộ đề**; giao lại/đổi lớp không nhận lại. (DEC-017) |
| D-09 | 11/11/2026 | PvP: đúng Attack/Heal không tự chặn; đúng Defend chặn theo đội, sai/timeout chặn 4. (DEC-018) |
| D-10 | 11/11/2026 | PvP mất mạng: máy chủ dừng đồng hồ lượt; quá 60 giây ghi Interrupted. (DEC-019) |
| D-11 | 11/11/2026 | PvP đề có đáp án lỗi → hủy trận, không thưởng/phạt/xếp hạng. (DEC-020) |
| D-12 | 11/11/2026 | Dùng Git + repository riêng tư. (DEC-022) |
| D-13 | 11/11/2026 | **Mỗi lớp một khu vực đại dương, mỗi học sinh một đảo**; game online, thấy đảo và hoạt động của bạn; mục tiêu thúc đẩy làm nhiều bài, xây nhiều hơn. (DEC-031) |
| D-14 | 11/11/2026 | Hai loại: nhiệm vụ thường và **contest đặc biệt** (thưởng theo bậc, xếp hạng theo học + chiến đấu, không tốc độ). Tương tác đảo: chỉ thách đấu khi cả hai online; thăm đảo chỉ xem. Bảng xếp hạng hiện tên thật. Thứ tự: nối online thật trước, rồi contest và PvP. Web giáo viên tối thiểu. (DEC-032) |
| D-15 | 11/11/2026 | Luyện tập: 10 vật liệu/lượt đạt, tối đa 30/ngày; lần đầu đạt = 100 (80 học + 20 chiến đấu). (DEC-034) |
| D-16 | 11/11/2026 | Vận hành thử: giáo viên soạn, PM duyệt; 20–30 phút/buổi, chỉ trên lớp; contest mở/đóng tay; vắng làm bù không xếp hạng; top 3 thêm 30/20/10 + huy hiệu; PvP thắng 10, hòa/thua 3, trần 30/tuần, tối đa 2 trận có thưởng cùng bạn/tuần; bảng chính theo điểm xây dựng; mất mạng tạm dừng; chưa có tự học ngoài lớp; báo cáo tối thiểu + xuất Excel/CSV. (DEC-035) |
| D-17 | 11/11/2026 | Điểm contest = 10×đạt ngay + 6×đạt sau sửa + máu Nhà chính (0–10) + 20 nếu thắng; contest dùng chỉ số chuẩn hóa; danh mục công trình mở rộng đủ 4–6 tuần (~1.200 vật liệu); huy hiệu top 3 không cộng sức mạnh. (DEC-036) |
| D-18 | 11/11/2026 | Hình ảnh/UI phải **làm theo concept PM**; dùng gói free Asset Store cùng phong cách, chỉnh trên bản sao; **tạm hoãn PvP**; không mua gói trả phí; đổi render pipeline phải PM quyết. (DEC-037) |
| D-19 | 11/11/2026 | Quy trình Git: nhánh chức năng từ `dev` → PR → merge `dev`; **không đụng `main`**. (DEC-038) |
| D-20 | 12/11/2026 | Bản demo trông như sản phẩm thật: không nhãn "CHẾ ĐỘ THỬ"/mock/mã task trên UI; bạn cùng lớp giả lập dùng tên hư cấu. (DEC-046) |
| D-21 | 28/11/2026 | **Khởi động lại dự án** trong `dao-tri-thuc/`, chỉ giữ context; kế hoạch, kiến trúc, code làm lại từ đầu. |
| D-22 | 28/11/2026 | **Đội agent**: 2 Claude (Opus 5.5 medium) quản lý, lập kế hoạch, quyết định, giao việc, commit, duyệt; 3 Codex (`gpt-6.1-sol` medium) code chính, viết test, chạy test; 1 Gemini (`neon`) model 3D + UX/UI. Chi tiết: [ROLES.md](ROLES.md). |
| D-23 | 28/11/2026 | **Nguồn asset**: ưu tiên gói miễn phí trên itch.io và Unity Asset Store, tìm kiếm rộng để không bỏ sót; Claude dùng tài khoản PM để thêm/tải. Gemini được dùng Blender để sửa model có sẵn (đổi màu, animation); tự dựng model chỉ khi thật cần (tốn token). |
| D-24 | 09/12/2026 | **Vai trò và công cụ đội agent (PM):** Claude (CL) làm lead — quản lý, quyết định, kiểm duyệt, test, chốt; Codex (3 hồ sơ) code + viết test + chạy test, model `gpt-6.2-sol` medium, **tự chuyển hồ sơ khi hết hạn mức**; Gemini (GM-1) qua **Antigravity** (Gemini 4 Neon Medium) làm UX-UI và **dựng model 3D cho toàn bộ dự án bằng Blender MCP** — có một giai đoạn riêng thiết kế, định hình và build model 3D. Model không cần low-poly, không giới hạn lưới cứng, nhưng game phải chạy mượt trên máy PM. Thay phần "tìm gói asset miễn phí là chính" của D-18/D-23 cho model 3D (UI kit, font, âm thanh vẫn theo D-23). |
| D-25 | 09/12/2026 | **Concept trước, dựng sau (PM):** trước khi dựng model trong Blender, GM-1 phỏng vấn PM lấy yêu cầu, rồi tạo **ảnh concept cho toàn bộ asset 3D và toàn bộ màn UI** (game + web); PM duyệt hết mới bắt đầu dựng model. Ảnh concept/minh họa được sinh bằng `generate_image` (chỉ làm tham khảo, không đưa vào game). |
| D-26 | 09/12/2026 | **Phong cách theo CONCEPT_BRIEF (T-140, PM chốt):** B2 — gạch nhựa lắp ghép lai stylized (địa hình/biển/cây mượt; công trình, robot, quái dạng gạch nhựa lì, ít núm, nắng chiều, không viền đen); robot và quái theo **tỉ lệ Minifigure kinh điển**. Thay hướng hand-painted cũ của ART_BIBLE. **UI game và VFX**: chọn gói miễn phí có sẵn (GM-1 lập shortlist → PM duyệt → CL-1 tải, P-09/P-14); web giáo viên dùng block shadcn/ui có sẵn (P-05). **Rủi ro nhãn hiệu (PM chấp nhận 09/12):** dáng Minifigure và chữ LEGO được bảo hộ → game chỉ dùng **nội bộ lớp học**, không phát hành công khai (itch.io, store) khi còn dáng này; không đặt chữ "LEGO" hay logo trên núm gạch trong game, tên asset, UI, build. Muốn phát hành công khai phải thiết kế lại nhân vật trước. |
| D-27 | 10/12/2026 | **Sân chơi đảo 24×14 ô (48×28 m)** thay 16×10; layout `standard` vẽ lại (đường 62 m, 5 bệ cách đường 4 m), Nhà chính `[21,6]` (PR #36). Cân bằng đường dài hơn ở T-206. Camera đảo/trận chỉnh khi lắp scene (S-06/T-131). | PM: đảo cũ quá nhỏ so với concept | PM |
| D-28 | 11/12/2026 | **Giữ tỉ lệ công trình theo ô** (Nhà chính 2×2 ô trên đảo 24×14), không phóng to model cho giống concept: PM muốn đảo chứa được nhiều công trình và thêm loại công trình sau này. Ảnh beauty G1 **không chấm tiêu chí tỉ lệ công trình/đảo** so với concept; chấm bố cục, màu/ánh sáng, mật độ chi tiết, nhân vật, đọc được lối chơi. |
| D-29 | 12/12/2026 | **Trận v2** (thay GAME_RULES §3, P-16, P-29 khi viết lại): 5 bệ thành **tháp máy** tự bắn (nỏ/pháo/băng); robot **xuống sân theo tiểu đội** đánh trực tiếp; quái đông, sinh nhiều cổng/thuyền, **đập tường và công trình**. Công trình bị phá **hư sau trận, sửa tốn vật liệu có trần** (≤ ~10–20% giá xây, trị số chốt trong config); không bao giờ mất công trình hay giảm cấp; chưa sửa vẫn chơi được — bất biến #5 sửa theo. **Phù chú để sau 0.1.** Số quái chốt sau spike hiệu năng S-07. **GAME_RULES §3 v2 PM duyệt 18/12 (PR #60)**; số quái 20/30/40 (S-07). Model: nhóm A của `docs/ai/proposals/COMBAT-V2.md` làm ngay, nhóm B sau. |

## Đề xuất của CL-1 (Proposed)

Mục có `[PM]` cần PM xác nhận ở gate G0a; mục còn lại CL-1 áp dụng ngay và có thể đổi nếu spike cho thấy cần.

| Mã | Đề xuất | Lý do ngắn | Duyệt |
| --- | --- | --- | --- |
| P-01 | Unity **6000.0.85f1 LTS** (đã cài) | LTS, dự án làm lại không cần giữ 2022.3 | CL-1 |
| P-02 | Render **URP**, fallback Built-in | Gói stylized mới và Unity 6 ưu tiên URP; toon + post nhẹ | **PM Accepted 28/11 (Q-02)** |
| P-03 | UI game bằng **UI Toolkit** (UXML/USS) | File text: agent viết/review/merge được; tách GM-1 (giao diện) và CX-3 (logic) qua Hợp đồng UI | CL-1 |
| P-04 | Backend **Supabase Free**, 2 project (dev, pilot) | Transaction + unique cho thưởng, auth, web dùng thẳng; không phí | **PM Accepted 28/11 (Q-03)** |
| P-05 | Web giáo viên: React + Vite + TS + Tailwind + shadcn/ui, host tĩnh miễn phí | Đơn giản, đủ cho web tối thiểu | CL-1 |
| P-06 | Lõi C# thuần + `sim/`: 2 thư viện `netstandard2.1`/C# 9 (soi gương asmdef) + test `net10.0` (xem P-24) | Codex test song song không mở Unity; vi phạm C# 9 lỗi ngay ở sim | CL-1 |
| P-07 | Xác thực trận cho pilot: **C+** — seed server cấp, server tính tiếp viện, kiểm lệnh + giới hạn, lưu log lệnh, audit bằng sim C#; phương án A (sim TS chạy lại) sau pilot | Thưởng chiến đấu 20/100, lớp có giám sát; tránh 2 bản sim | **PM Accepted 28/11 (Q-23)**: C+ cho pilot, A sau pilot |
| P-08 | Worker (Codex/Gemini) **không commit**; CL-2 review + commit + merge; một worktree/nhánh mỗi task; bảng điều phối chỉ CL-1 ghi | Tránh xung đột, mọi thay đổi đều được duyệt | CL-1 |
| P-09 | Mua/tải asset theo **đợt**: GM-1 lập shortlist → PM duyệt cả đợt một lần → CL-1 thao tác trên tài khoản PM | Đáp ứng D-23 mà vẫn có xác nhận của chủ tài khoản | **PM Accepted 28/11 (Q-06)** |
| P-10 | Git LFS cho file nhị phân; chỉ commit asset đang dùng; gói gốc ngoài repo | Quota LFS Free 1 GB | CL-1 |
| P-11 | Tối đa 2 worktree Unity cùng lúc (script chặn); task không cần Unity dùng worktree `--code-only` | R-01 | CL-1 |
| P-12 | Bảng chuỗi UI: file JSON `vi.json` tự quản (không dùng gói Unity Localization) | Chỉ một ngôn ngữ; đơn giản, agent sửa được | CL-1 |
| P-13 | Giáo viên đăng nhập web bằng email + mật khẩu (Supabase Auth); học sinh username + PIN | Giáo viên là người lớn, cần khôi phục mật khẩu | CL-1 |
| P-14 | License asset: nhận CC0, CC-BY (ghi công ở màn Credits), Unity Asset Store Standard EULA (repo phải riêng tư/nội bộ), Fab Standard, itch.io cho phép thương mại. **Loại** NC/cá nhân/chỉ giáo dục, ND, SA, GPL, Fab "UE-Only", CGTrader "Editorial", không rõ | Tránh rủi ro khi mở rộng/thương mại hóa sau pilot | CL-1 |
| P-15 | Tính năng hoãn (PvP, boss, mở khóa bản thiết kế) **ẩn hẳn** trong 0.1, không hiện "Sắp có" | D-20: demo như sản phẩm thật | CL-1 (PM đổi được ở Q-09) |
| P-16 | Giữ **nâng quân tạm trong trận** (chi tiếp viện, tối đa cấp 3, reset mỗi lượt), tách khỏi nâng công trình lâu dài | REQ-007 và PROJECT_BRIEF mục 5.1 | CL-1 |
| P-17 | Web giáo viên 0.1 = tối thiểu (lớp, tài khoản, nhập file đề, giao, contest, báo cáo, xuất); khóa học/mốc, ngân hàng câu, duyệt đề trên web để sau 0.1 | D-14 "web tối thiểu" | CL-1 (Q-16) |
| P-18 | Backend dev chạy trên project Supabase cloud + GitHub Actions; không dùng Docker local mặc định | Đĩa C: không đủ cho WSL/Docker | CL-1 |
| P-19 | Khu vực lớp cập nhật bằng polling 3–5 s + `last_seen`; realtime WebSocket để sau | 10 học sinh; tránh thư viện Realtime C# khó với Unity | CL-1 |
| P-20 | CI GitHub Actions (sim, backend, web), checkout `lfs: false`; hook pre-commit dự án | Kiểm tự động, giảm tải reviewer | CL-1 |
| P-21 | File điều phối (`docs/ai/**`, `docs/plan/**`) CL-1 commit thẳng lên `dev`; còn lại qua PR | Worktree mới luôn thấy spec/bảng mới nhất | CL-1 |
| P-22 | Lane: CX-1 Core (M2) rồi Web (M5); CX-2 Backend; CX-3 Client bắt đầu sớm trên mock theo API_CONTRACT | Cân tải; CX-2 không gánh cả backend lẫn web | CL-1 |
| P-23 | Build Windows **Mono** (không IL2CPP) | IL2CPP cần VS C++ workload nhiều GB trên C: | CL-1 |
| P-24 | Project test/tool `sim/` nhắm **`net10.0`** (thay `net8.0`) | Máy chỉ có .NET SDK/runtime 10.0; không tốn thêm đĩa C: cho runtime 8; thư viện vẫn `netstandard2.1`/C# 9 | CL-1 (28/11) |
| P-25 | Remote `origin` = `github.com/DinhDuong1610/dao-tri-thuc` (riêng tư, PM tạo); chỉ push `dev` và nhánh task; `main` PM tự tạo | Q-05 | **PM Accepted 28/11** |
| P-26 | GM-1: việc nhiều vòng (Blender, xem ảnh, UI) chạy trong **Antigravity tương tác** do PM mở (model `neon`); headless `gemini-task.sh` dùng `gemini-2.5-pro` sau khi PM đăng nhập lại Gemini CLI | Q-04 | **PM Accepted 28/11** |
| P-27 | Chưa chốt ngày pilot (Q-15): kế hoạch tính theo tuần tương đối từ G0a (W1 = 30/11/2026); tránh thi HK I và Tết 06/02/2027 khi PM chốt | Q-15 | PM 28/11: chưa chốt |
| P-28 | **GAME_RULES v0.1 duyệt** (Q-24); các mặc định gắn Q-07, Q-08, Q-10, Q-11, Q-17, Q-21, Q-22 áp dụng theo khuyến nghị CL-1 cho tới khi PM đổi | PM trả lời "Duyệt cả ba" | **PM Accepted 28/11** |
| P-29 | 0.1 dùng **một chiến trường `standard`**; bỏ anh hùng triệu hồi và chọn phong cách đảo của bản cũ (Q-25) | Giảm phạm vi art/level | **PM Accepted 28/11** |
| P-30 | Attempt bỏ dở > 12 giờ tự đóng (giữ kết quả học, không thưởng chiến đấu); nhiệm vụ quá hạn vẫn làm được, báo cáo ghi "trễ" (Q-26) | Vận hành lớp đơn giản | **PM Accepted 28/11** |
| P-31 | Codex: model **`gpt-6.2-sol`** (PM gọi "sol2"), reasoning medium; `codex-task.sh` tự chuyển hồ sơ 1→2→3→1 khi hết hạn mức, hồ sơ hết hạn mức nghỉ 5 giờ; mã 75 chỉ khi cả 3 hết. Thay P-08 phần "không tự đổi hồ sơ" | D-24; đã thử thật 3 hồ sơ + kịch bản hết hạn mức 09/12 | **PM Accepted 09/12** |
| P-32 | GM-1 chạy trong **Antigravity** (Gemini 4 Neon Medium, Blender MCP 12 công cụ); CL-1 giao việc bằng computer-use: mỗi task một Project trỏ vào worktree riêng, kết quả đọc từ báo cáo/ảnh trong worktree. Thay P-26 | D-24; kiểm kết nối 09/12: GM1_PING_OK | **PM Accepted 09/12** |
| P-33 | **rev 2 (PM 10/12):** Model 3D **dựng trực tiếp trong Blender PM đang mở** qua Blender MCP, đặt ảnh concept đã duyệt làm tham chiếu cùng góc, chụp `look` so sánh và chỉnh nhiều vòng tới khi giống concept; được dùng mọi kỹ thuật (chỉnh đỉnh, bevel, subdivision, curve, boolean, texture vẽ thêm). **Bản gốc là file `.blend` từng món** (LFS, `art/blender/**`), không bắt buộc dựng lại từ script. Xuất FBX vào `unity/Assets/_Project/Art/Models/**`; ngân sách P-34 giữ nguyên. Công cụ sinh/tải (`generate_3d`, `generate_image`, `search_assets`, `import_asset`) vẫn chờ Q-27. (rev 1 09/12: dựng hoàn toàn bằng script — PM bỏ vì model không giống concept.) | Model phải giống concept đã chốt (GC); PM xem trực tiếp | PM / CL-1 (10/12) |
| P-34 | **Ngân sách hiệu năng 3D — rev 3 (10/12, theo số đo S-06 trên Iris Xe)**. **Tiêu chí chính là FPS** đo bằng bản build Windows với `tools/build/run-perf.ps1` (cảnh `PerfIsland`: đảo + 3 công trình + 8 nhà + 5 robot + 13 quái đi + cây rải, camera game lia vòng 30 s): **High** (máy PM) ≥ 60 fps trung bình **và** ≥ 45 fps 1% thấp ở 1920×1080; **Low** (phòng máy, Q-13) ≥ 30 fps trung bình ở 1280×720. **Bóng**: `shadowDistance` tính theo khung camera game để phủ cả đảo (hiện ~150 m); High 2 cascade mềm, Low 1 cascade cứng. **Trần theo bộ đếm Unity (`Triangles/Batches Count`, đã gồm pass bóng)**: High ≤ 900k tam giác, ≤ 450 batch; Low ≤ 500k, ≤ 300 batch. Low: render scale 0.8, bỏ bloom/vignette, LOD bias 0.6. Ngân sách từng model giữ nguyên rev 2: công trình 3–12k (Nhà chính ≤ 18k), robot 6–12k (≤ 40 bone), quái 4–8k, cây 1–4k, đạo cụ 0,2–2k, khối đảo 30–80k, đảo thu nhỏ 2–5k; ≤ 2 material/model; palette 256–1024², texture chi tiết ≤ 1024² (địa hình ≤ 2048²); model > 8k có LOD1 ~50%; hình khối bo tròn, smooth shading. **Đo lại** khi cảnh trận thêm VFX/UI lớn hoặc trước mỗi mốc G. Số đo S-06: High 1080p 113 fps (1% 54), Low 720p 343 fps (1% 233), 743k/460k tam giác gồm bóng, 387/249 batch. (rev 2 09/12: ≤ 500k tam giác hiển thị, ≤ 250 batch, bóng ≤ 50 m — bóng 50 m không phủ được đảo từ camera game; rev 1: 1,5 triệu tam giác.) | Số đo thật S-06 dư ~1,9× FPS mục tiêu; bộ đếm Unity tính cả pass bóng nên trần rev 2 sai thước đo | CL-1 (10/12), PM chốt |
| P-35 | Giao việc GM-1 bằng **lệnh `agentapi`** của Antigravity (`language_server.exe agentapi new-conversation/send-message/get-conversation-metadata`) qua `tools/agents/agy-task.sh`, không điều khiển màn hình; worktree cố định `dtt-wt/GM1-slot` + một Project; báo xong bằng file `.done`. Thay phần computer-use của P-32 | PM 09/12: "dùng lệnh để Antigravity lắng nghe sự kiện từ Claude"; đã thử: hội thoại tạo bằng lệnh, đúng Project, Neon Medium, gọi Blender MCP, ghi file trong ~20 s | **PM Accepted 09/12** |
| P-36 | Color space dự án Unity: **Linear** (thay Gamma mặc định) | URP + ánh sáng/hậu kỳ ART_BIBLE §7 tính theo Linear; Gamma làm palette cháy sáng (T-118) | CL-1 |
