# Kiến trúc kỹ thuật

Trạng thái: **đề xuất của CL-1, 28/11/2026, đã qua rà soát vòng 1**. Mục `[PM]` cần PM xác nhận (DECISIONS, phần Proposed). Context sản phẩm: [PROJECT_BRIEF](../context/PROJECT_BRIEF.md). Hợp đồng API: [API_CONTRACT.md](API_CONTRACT.md) (viết ở T-011). Mô hình dữ liệu: [DATA_MODEL.md](DATA_MODEL.md) (T-011).

## 1. Tổng quan

```text
┌──────────────────────┐      HTTPS: REST/RPC + Edge Functions            ┌──────────────────────────────┐
│ Game Unity (Windows) │ ───────────────────────────────────────────────▶ │ Supabase (Free)               │
│  Presentation (UITK) │                                                   │  Auth (GV: email; HS: tài    │
│  Application         │ ◀────── polling 3–5 s: khu vực, xếp hạng ──────── │   khoản do GV cấp)            │
│  Domain (C# thuần)   │                                                   │  Postgres + RLS               │
└──────────────────────┘                                                   │  RPC SQL (giao dịch nguyên tử)│
┌──────────────────────┐                                                   │  Edge Functions (TS): chấm,   │
│ Web giáo viên (React)│ ───────────────────────────────────────────────▶ │   attempt, contest, tài khoản │
└──────────────────────┘                                                   └──────────────────────────────┘
```

**Máy chủ là nguồn sự thật** cho: chấm câu, tiếp viện được cấp, phần thưởng, số dư, công trình, xếp hạng, đồng hồ contest, ngày luyện tập. Client hiển thị, gửi lệnh có khóa chống trùng, và chạy sim trận để hiển thị.

**Không nhân đôi logic không cần thiết:** chấm câu và ghi tiền chỉ ở server (TS/SQL). C# Domain giữ: tiến trình nhóm câu (để điều khiển UI), sim PvE, preview chi phí/điểm, và **mock backend** cho Development. Dữ liệu dùng chung (bảng giá, catalog công trình, chỉ số quân/quái, luật thưởng) nằm trong `content/config/*.json` có `configVersion`, được cả C#, TS và SQL seed đọc. Vector chấm/chi phí/thưởng (`content/test-vectors/{grading,costs,rewards}.json`) chạy ở C#, TS và Unity EditMode; vector `sim*.json` chỉ chạy ở C# (sim + `--audit`, P-07).

## 2. Lựa chọn công nghệ

| Hạng mục | Lựa chọn | Lý do / lưu ý | Trạng thái |
| --- | --- | --- | --- |
| Engine | Unity **6000.0.85f1 LTS** | Đã cài; LTS | P-01 |
| Render | **URP** (fallback Built-in) | Unity 6 mặc định URP; T-004a/b tạo project URP ngay, S-04 xác nhận; PM bác thì đổi lúc project còn rỗng | P-02 `[PM]` |
| UI game | **UI Toolkit** (UXML/USS) | Text → agent viết/review/merge được. Unity 6.0 **không** có UI Toolkit world-space (có từ 6.2): nhãn trên đảo là phần tử screen-space đặt mỗi `LateUpdate` bằng `RuntimePanelUtils.CameraTransformWorldToPanel`. Không box-shadow/gradient → sprite 9-slice. Font: TextCore FontAsset SDF | P-03 |
| Input | Input System; `InputSystemUIInputModule` không cần cho UI Toolkit, nhưng click 3D phải kiểm `panel.Pick` trước raycast | | Đề xuất |
| JSON | `com.unity.nuget.newtonsoft-json` | | Đề xuất |
| Backend | **Supabase Free**: 2 project (dev, pilot) | Transaction + unique; Free tạm dừng sau 7 ngày không hoạt động, không backup tự động, DB trực tiếp chỉ IPv6 (sao lưu qua Session pooler) | P-04 `[PM]` |
| Dev backend | Test backend chạy **trên CI** (runner Ubuntu có Docker: `supabase start` trên runner → `db reset` → `test db` → `deno test` → `stop`; phiên bản CLI/Deno cố định; không bao giờ reset project cloud). Project Supabase **dev trên cloud** để chạy thử game/web. Docker Desktop trên máy **không** dùng mặc định (WSL VHDX trên C:, 3–5 GB) | R-01 | P-18 |
| Cập nhật khu vực | **Polling REST 3–5 s** (hoạt động, xếp hạng) + cột `last_seen` cho online. Realtime WebSocket chỉ khi cần sau pilot | 10 học sinh; tránh phụ thuộc thư viện Realtime C# (System.Reactive, IL2CPP link.xml) | P-19 |
| Client HTTP | `UnityWebRequest` sau interface `IBackendClient` | | Đề xuất |
| Web giáo viên | React + Vite + TS strict + Tailwind + shadcn/ui + supabase-js; host tĩnh miễn phí | | P-05 |
| Test C# ngoài Unity | `sim/`: 2 thư viện **`netstandard2.1`, `LangVersion 9.0`**, `ImplicitUsings disable` (soi gương 2 asmdef) + test NUnit `net10.0` (P-24) | Tránh code chạy ở .NET 10 nhưng Unity (C# 9, .NET Standard 2.1) không biên dịch | P-06 |
| Build | Windows x64, **Mono** (IL2CPP cần VS C++ workload nhiều GB trên C:). Phát hành: zip + shortcut hoặc Inno Setup (chốt ở T-606) | | P-23 |
| CI | GitHub Actions: `dotnet build/test/format sim`, backend tests, web lint/test; `actions/checkout` với `lfs: false` (giữ quota băng thông) | | P-20 |

## 3. Cấu trúc repo

```text
dao-tri-thuc/
  unity/                       Unity project
    Assets/_Project/
      Scripts/Domain/          asmdef DaoTriThuc.Domain (noEngineReferences)
      Scripts/Application/     asmdef DaoTriThuc.Application (noEngineReferences) → Domain
      Scripts/Infrastructure/  asmdef DaoTriThuc.Infrastructure → Application (Supabase client, Mock backend, lưu cục bộ)
      Scripts/Presentation/    asmdef DaoTriThuc.Presentation → Infrastructure (MonoBehaviour, UI controllers, camera, VFX, audio)
      Tests/EditMode/ Tests/PlayMode/
      UI/{UXML,USS,Fonts,Icons,Sprites} Art/… Audio/ Scenes/ Settings/ Data/Localization/vi.json
    Assets/ThirdParty/<Vendor>/<Pack>/   gói nhập; được xóa file thừa, không sửa nội dung
  sim/
    Domain/DaoTriThuc.Domain.csproj            netstandard2.1, C# 9, EnableDefaultCompileItems=false,
                                               Compile Include="../../unity/Assets/_Project/Scripts/Domain/**/*.cs"
    Application/DaoTriThuc.Application.csproj  như trên, → Domain (ProjectReference một chiều)
    Tests/DaoTriThuc.Tests.csproj              net10.0, NUnit
    BalanceRunner/BalanceRunner.csproj         net10.0
    DaoTriThuc.Sim.sln                         (mỗi project một thư mục → không chung obj/)
  backend/supabase/{migrations,functions,tests,seed}
  web/                         web giáo viên
  content/{schema,config,test-vectors,examples,sets}
  tools/{agents,git-hooks,unity,blender,content,ops,build}
  docs/  .agents/skills/  .github/workflows/
```

`record`/`init` trong C# 9 cần shim `IsExternalInit` (bọc `#if !NET5_0_OR_GREATER`). Viết `record Foo(...)` (C# 9, là class) — **không** viết `record class`/`record struct` (C# 10), không file-scoped namespace, không global using.

## 4. Mô hình miền (tóm tắt — chi tiết ở DATA_MODEL)

| Khối | Thực thể chính |
| --- | --- |
| Tổ chức | `Class`↔`Region` (1–1), `Teacher`, `Student` (≤ 16 đảo/khu vực trong 0.1), `Island` (1–1 học sinh) |
| Nội dung | `QuestionSet` (`rewardScopeId` ổn định), `Requirement`, `Question` + `QuestionVersion` (gốc/biến thể, ≥ 2 biến thể/requirement để luyện tập không cạn) |
| Giao việc | `Assignment` (bộ đề → lớp, hạn), `Contest` (Draft→Scheduled→Open→Closed→Finalized; finalize tự động khi đóng) |
| Lượt chơi | `Attempt` (seed do server cấp), `AnswerSubmission`, `RequirementResult` (FirstTry/AfterRetry/NotMet), `WaveCheckpoint`, `CombatCommandLog` |
| Kinh tế | `Wallet`, `LedgerEntry` (append-only, `UNIQUE(student_id, idempotency_key)`), `RewardClaim` (unique theo phạm vi) |
| Đảo | `Building` (loại, cấp, ô, xoay, cất), catalog từ `content/config` |
| Khu vực | `ActivityEvent` (ghi sau commit), view xếp hạng (`security_invoker = true`), `Badge` |
| Vận hành | `ClientError` (log lỗi client), `PilotEvent` (đo hoàn thành/quay lại/phiên), `app_config.min_client_version` |

Luật chính thức: `docs/design/GAME_RULES.md` (T-010, M0).

## 5. Tính xác thực của trận PvE

Bối cảnh: thưởng chiến đấu 20/100, chơi trong lớp có giáo viên; bất biến #6: client không tự khai thắng.

| Phương án | Mô tả |
| --- | --- |
| **C+ (PM chấp nhận cho pilot 28/11, P-07)** | Server cấp `seed` khi `attempt-start`; server tự tính ngân sách tiếp viện từ câu đã chấm; **lệnh triển khai gửi và được server kiểm trước mỗi đợt** (`wave-start`: đủ tiếp viện, ô hợp lệ, cấp ≤ 3, đúng pha); client báo kết quả từng đợt (`wave-checkpoint`), server từ chối kết quả không thể và gắn cờ kết quả đáng ngờ (GAME_RULES 3.7), **lưu `combat_commands` + `wave_checkpoints`**. Công cụ `sim/BalanceRunner --audit` chạy lại log bằng sim C# chuẩn để phát hiện sai lệch sau buổi học. |
| A (bảo đảm đầy đủ) | Bản sim TS trong Edge Function chạy lại toàn bộ trước khi phát thưởng chiến đấu; khớp C# bằng golden vectors. Tốn thêm khoảng 1 tuần CX-1/CX-2. |

**Lưu ý (rà soát vòng 2):** C+ **không** chứng minh được kết quả thắng tại thời điểm phát thưởng — client vẫn có thể khai một kết quả "hợp lý" sai; audit chỉ phát hiện sau buổi học. Bất biến #6 vì vậy chỉ được giữ một phần. PM đã chọn C+ cho pilot (Q-23, 28/11/2026); A làm sau pilot.

Spike S-03 chỉ cần chứng minh: sim C# tất định, log lệnh đủ để chạy lại, audit phát hiện được kết quả bị sửa. Yêu cầu tất định (cũng là điều kiện để làm A sau này): tick cố định, số nguyên/fixed-point, chia nguyên rõ ràng (`Math.trunc` khi port), PRNG uint32 tự viết, không duyệt `Dictionary/HashSet` để ra quyết định, sort luôn có khóa phụ (sort C# không ổn định), `checked` hoặc biên nhỏ chống tràn int32.

## 6. Bảo mật Supabase (bắt buộc)

- Tắt **"Allow new users to sign up"**. Tài khoản học sinh tạo bằng admin API trong Edge Function (`email_confirm: true`, email nội bộ dạng `<username>@<class-slug>.dtt.invalid`, không hiển thị).
- Đăng nhập học sinh qua Edge Function `auth-login`: nhận username + PIN, ghép pepper bí mật thành mật khẩu Supabase (vì mật khẩu tối thiểu 6 ký tự), khóa tạm sau N lần sai; cấu hình rate limit vì cả phòng máy chung một IP NAT.
- Mọi bảng bật RLS. Hàm `SECURITY DEFINER`: `SET search_path = ''`, `REVOKE EXECUTE … FROM PUBLIC, anon, authenticated`. Hai loại: **RPC công khai** (client gọi) → `GRANT … TO authenticated` và **tự kiểm** `auth.uid()`, vai trò, lớp, chủ sở hữu trong hàm; **RPC nội bộ** (chỉ Edge Function gọi) → chỉ `GRANT … TO service_role`. API_CONTRACT ghi loại của từng hàm.
- Giáo viên đầu tiên: PM/CL-1 tạo bằng admin API (T-310); quên mật khẩu qua email khôi phục của Supabase với URL web đã cấu hình.
- View công khai trong khu vực (xếp hạng, hoạt động): `WITH (security_invoker = true)`, chỉ cột công khai.
- Client chỉ có anon key; đề trả về không kèm đáp án; chấm ở server.
- Văn bản đề và câu trả lời chuẩn hóa **Unicode NFC** + trim trước khi lưu/chấm (validator, server).
- Bí mật (`service_role`, pepper) chỉ trong Supabase secrets / `.env.local` (gitignore).
- Không thu email/SĐT học sinh. Sau pilot: quy trình xóa/ẩn danh (T-707).

## 7. Mạng và khôi phục

- Mọi lệnh ghi có `idempotency key` (UUID client sinh), unique theo người dùng.
- Mất mạng → `Reconnecting`, khóa thao tác ghi, giữ UI; nối lại → tải trạng thái attempt từ server (checkpoint theo đợt).
- Đồng hồ contest, ngày luyện tập theo giờ server, múi giờ lớp (mặc định `Asia/Ho_Chi_Minh`).
- `min_client_version`: client cũ hơn bị yêu cầu cập nhật (hotfix giữa pilot).
- Mạng trường có thể chặn `*.supabase.co` → spike S-05 thử từ máy phòng máy sớm (M1).

## 8. Hiệu năng mục tiêu (giả định, đo ở T-605)

Máy phòng máy (Q-13): ≥ 30 fps ở 1280×720 chất lượng thấp, mục tiêu 60 fps ở 1080p trên máy tốt; RAM < 2 GB; bản cài < 1 GB; vào màn < 5 s. Độ phân giải kiểm: 1920×1080, 1366×768, 1440×900, 1280×1024, 1280×720.

## 9. Spike kỹ thuật

| Mã | Câu hỏi | Đầu ra |
| --- | --- | --- |
| S-01 | Project Supabase dev + GitHub Actions chạy được migration + pgTAP + deno test? | Pipeline xanh với 1 migration mẫu |
| S-02 | Đăng nhập username+PIN qua Edge Function và gọi RPC từ Unity | Prototype trong Unity Sandbox; ghi lựa chọn |
| S-03 | Sim C# tất định + log lệnh + audit | 100 lượt ngẫu nhiên chạy lại khớp; sửa 1 số trong log → audit phát hiện |
| S-04 | URP + UI Toolkit + FontAsset tiếng Việt (gõ Telex/VNI qua Unikey trong TextField) + 1 gói CC0 không cần tài khoản | Ảnh 1080p/720p, fps, xác nhận URP |
| S-05 | Mạng phòng máy tới Supabase (HTTPS/443) | Kết quả từ máy thật (PM hỗ trợ) |
