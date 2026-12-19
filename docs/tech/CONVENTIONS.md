# Quy ước code và repo

## Chung
- Code, tên định danh, commit: tiếng Anh. Tài liệu, UI text: tiếng Việt có dấu (UTF-8, không BOM; `.cs` UTF-8 có BOM được chấp nhận theo mặc định Unity).
- Không chuỗi UI cứng trong code: dùng bảng chuỗi `Assets/_Project/Data/Localization/vi.json` (khóa `screen.element.purpose`).
- ID dữ liệu (`requirementId`, `buildingTypeId`, `unitTypeId`…) là chuỗi kebab-case ổn định, không dùng tên hiển thị làm khóa.

## C# (Unity + sim)
- Theo .NET naming: `PascalCase` cho type/method/property, `_camelCase` field private, `camelCase` tham số/biến cục bộ; `I` cho interface.
- Domain: bất biến khi có thể (`record`/readonly struct), không `UnityEngine`, không `DateTime.Now` (dùng `IClock`), không `System.Random` trực tiếp (dùng `IRandom` có seed), không float trong sim chiến đấu (số nguyên/fixed-point).
- Một file một type chính; namespace theo thư mục: `DaoTriThuc.Domain.Learning`, `DaoTriThuc.Domain.Combat`…
- `.editorconfig` ở root là chuẩn định dạng; `dotnet format sim/` phải sạch.
- Không dùng `FindObjectOfType` trong vòng lặp, không `Update()` rỗng, không singleton tĩnh mới ngoài `GameRoot` composition root.
- Async: Domain/Application dùng `Task` + `CancellationToken` (không `Awaitable` — đó là UnityEngine); `Awaitable` chỉ ở Presentation/Infrastructure. Không `async void` trừ event handler UI.
- Ngôn ngữ cho Domain/Application: **C# 9, .NET Standard 2.1** (giống Unity). Viết `record Foo(...)` — không `record class`/`record struct` (C# 10), file-scoped namespace, global using, `Random.Shared`, `ArgumentNullException.ThrowIfNull`, `DateOnly`, LINQ `Chunk`. `sim/` biên dịch đúng ràng buộc này nên vi phạm sẽ lỗi ngay.
- Domain reload tắt (Enter Play Mode Options): mọi static/event phải reset trong `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]`; hủy `CancellationTokenSource` khi thoát Play.
- Naming `_camelCase` được ép qua `.editorconfig` + `<EnforceCodeStyleInBuild>true</EnforceCodeStyleInBuild>` trong `sim/`.

## Unity
- Project Settings: Asset Serialization = **Force Text**, Version Control = **Visible Meta Files**, Enter Play Mode Options bật (không reload domain) — code phải reset state tĩnh đúng cách.
- Không sửa file trong `Assets/ThirdParty/**`. Muốn đổi: tạo prefab variant / material bản sao trong `Assets/_Project/Art/**`.
- Giữ `.meta` khi di chuyển file: di chuyển bằng Editor/MCP, hoặc di chuyển cả cặp file + `.meta`.
- File/thư mục mới tạo **ngoài Unity** (CX-1 viết `.cs` trong sim, GM-1 viết UXML) phải có `.meta` sinh ngay bằng `python tools/unity/gen-meta.py <đường dẫn>` (GUID ngẫu nhiên) và commit cùng file — nếu không, mỗi worktree Unity sẽ tự sinh GUID khác nhau và xung đột. Hook pre-commit chặn file thiếu `.meta` và `.meta` mồ côi.
- Project Settings › Editor › Line Endings For New Scripts = **Unix**.
- FontAsset TextCore dynamic ghi atlas vào `.asset` mỗi lần mở Editor: dùng atlas tĩnh đã bake bộ ký tự tiếng Việt (fallback dynamic), bật "Clear Dynamic Data on Build", không commit thay đổi atlas ngẫu nhiên.
- Scene: ít và mỏng — `Boot`, `RegionMap`, `Island` (PvE diễn ra trên đảo), `Dev/ArtCheck`, `Dev/Beauty`, `Sandbox/*` (thử nghiệm, không vào build). Nội dung động sinh từ prefab + ScriptableObject cấu hình.
- Mỗi scene/prefab dùng chung có **một chủ** tại một thời điểm (ghi trong task). Ưu tiên prefab nhỏ lồng nhau thay vì scene lớn.
- ScriptableObject cấu hình (catalog công trình, chỉ số quân, đợt quái) là dữ liệu chuẩn; bản server lưu cùng `configVersion`.
- Tên asset: `PascalCase_Variant` ví dụ `Robot_Archer_Blue.prefab`, `M_Island_Sand.mat`, `T_Icon_Material.png`, `UXML`: `UXML/SCR-LOGIN.uxml` (mã màn viết hoa, thư mục phẳng), template ở `UXML/Components/`.

## Git / LFS
- `.gitattributes`: mặc định `text=auto eol=lf` (`.ps1/.bat/.cmd` CRLF); LFS cho ảnh, model, âm thanh, font, `.docx/.webp/.zip/.dll`; YAML Unity là text, merge bằng UnityYAMLMerge; `LightingData.asset` binary.
- Mỗi máy/clone chạy một lần: `tools/agents/setup-git.sh` (LFS, UnityYAMLMerge, `core.autocrlf=false`, `core.hooksPath=tools/git-hooks`). Thiếu driver thì git lặng lẽ merge YAML như text — script kiểm tra đường dẫn.
- Quota GitHub LFS Free ≈ 1 GB lưu trữ + 1 GB băng thông/tháng → chỉ commit asset **đang dùng**, đã cắt bỏ phần thừa; gói gốc để ngoài repo (`D:/IT/TRAINING/UNITY/dtt-asset-sources/`), tải lại được từ tài khoản PM. CL-2 kiểm `git lfs ls-files -s` trước mỗi merge có asset.
- Hook `tools/git-hooks/pre-commit`: thiếu/thừa `.meta`, file > 5 MB ngoài LFS, chuỗi giống bí mật, file sinh tự động.

## Backend (Supabase)
- Migration SQL đánh số theo thời gian, không sửa migration đã merge; viết migration mới.
- Mọi bảng bật RLS; policy có test pgTAP.
- Ghi tiền/thưởng chỉ qua function `SECURITY DEFINER` (có `SET search_path = ''`, revoke `PUBLIC`/`anon`) hoặc Edge Function; khóa idempotency `UNIQUE(user_id, key)`. Chi tiết: ARCHITECTURE mục 6.
- Bí mật (`service_role`, mật khẩu) chỉ trong `.env.local` (gitignore) hoặc secret của Supabase; không bao giờ vào client hay repo.
- Sửa validator bộ đề tại `web/src/content/`. Khi đổi validator, kiểu phụ thuộc, `content/schema/question-set.schema.json` hoặc `content/config/learning.json`, chạy `python tools/backend/sync-content-validator.py` từ gốc repo và đưa các bản sinh vào cùng PR. Thư mục `backend/supabase/functions/_shared/content/` giữ cấu trúc đường dẫn gốc để `content-import` đóng gói được cả hai file JSON. Kiểm tra bằng `deno test --allow-read backend/supabase/functions/content-import/bundle_test.ts`.

## Web
- TypeScript strict; ESLint + Prettier; component theo shadcn/ui; gọi dữ liệu qua lớp `api/` duy nhất.

## Nội dung học
- Giáo viên soạn bằng file Excel mẫu (Q-12); công cụ chuyển sang JSON theo schema `content/schema/question-set.schema.json`; validator `tools/content/validate.py` phải PASS (gồm chuẩn hóa NFC, ≥ 2 biến thể/requirement, đúng một đáp án đúng với câu một lựa chọn).
- Không đưa tên/số liệu học sinh thật vào repo, fixture, ảnh chụp.
