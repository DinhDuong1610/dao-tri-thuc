---
name: dtt-core-csharp
description: Viết và test lõi C# thuần của Đảo Tri Thức (Domain/Application: nội dung, tiến trình câu hỏi, tiếp viện, sim PvE tất định, preview kinh tế/đảo, điểm contest, mock backend) bằng dotnet test trong sim/, không mở Unity. Dùng cho lane CX-1.
---

# Lõi C# (CX-1)

## Đọc trước
`docs/context/PROJECT_BRIEF.md` mục 5–6, `docs/design/GAME_RULES.md`, `docs/tech/ARCHITECTURE.md` mục 1, 3–5, `docs/tech/CONVENTIONS.md` mục C#, `docs/tech/API_CONTRACT.md` (khi viết mock backend).

## Nơi viết
- Nguồn: `unity/Assets/_Project/Scripts/Domain/**`, `.../Application/**`, `.../Infrastructure/Mock/**` (nếu task ghi).
- `sim/Domain/DaoTriThuc.Domain.csproj` và `sim/Application/DaoTriThuc.Application.csproj` (`EnableDefaultCompileItems=false`) **link** nguồn từ thư mục Unity (không copy), `netstandard2.1`, `LangVersion 9.0`; test ở `sim/Tests/` (`net10.0`, NUnit — máy chỉ có .NET 10, P-24).
- Worktree `--code-only`; không mở Unity, không tạo `Library/`.
- **Mỗi file/thư mục mới dưới `unity/Assets`** → `python tools/unity/gen-meta.py <path>` ngay (hook pre-commit sẽ chặn nếu thiếu).

## Luật cứng
- C# 9 / .NET Standard 2.1: viết `record Foo(...)`; không `record class`/`record struct`, file-scoped namespace, global using, API .NET 6+. Sim biên dịch đúng ràng buộc này — lỗi ở sim = lỗi ở Unity.
- Không `UnityEngine`, `DateTime.Now`, `System.Random`, float/double trong sim chiến đấu → `IClock`, `IRandom(seed)` tự viết (uint32), số nguyên/fixed-point; không duyệt Dictionary/HashSet để ra quyết định; sort có khóa phụ.
- Học tách chiến đấu: kết quả học không đọc từ kết quả trận.
- Đếm theo `requirementId` khác nhau; câu gốc + biến thể chung requirement.
- **Chấm câu và ghi tiền là việc của server.** C# chỉ có: chấm cho mock backend (phải qua `content/test-vectors/grading.json`), preview chi phí/điểm, tiến trình UI.
- Cấu hình đọc từ `content/config/*.json` có `configVersion`; không hằng số rải rác.

## Kiểm tra
```bash
dotnet build sim/DaoTriThuc.Sim.sln -warnaserror
dotnet test sim/DaoTriThuc.Sim.sln
dotnet format sim/DaoTriThuc.Sim.sln --verify-no-changes
dotnet run --project sim/BalanceRunner -- --matrix default    # khi đụng combat/config
```
Đổi luật chấm/thưởng/chi phí → cập nhật vector tương ứng (`grading/costs/rewards.json`), ghi trong báo cáo để CX-2 chạy lại ở TS; vector sim chỉ C#.

## Báo cáo
Theo `docs/ai/TASK_TEMPLATE.md`; dán số test pass/fail; nêu interface công khai mới (CX-3 dùng) và vector thay đổi (CX-2 dùng).
