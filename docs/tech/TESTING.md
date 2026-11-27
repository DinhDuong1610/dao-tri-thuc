# Chiến lược test

Mục tiêu: luật học/thưởng/kinh tế (sai là mất niềm tin) được test kỹ nhất ở **server**; lõi C# test bằng `dotnet` không cần Unity; hình ảnh kiểm bằng ảnh chụp + checklist; mọi thứ chạy lại được trên CI.

## Tầng test

| Tầng | Công cụ | Chạy ở đâu | Ai viết | Bắt buộc cho |
| --- | --- | --- | --- | --- |
| Unit Domain/Application | NUnit trong `sim/` (`dotnet test`) | worktree `--code-only`, CI | CX-1 | Tiến trình câu hỏi, tiếp viện, sim PvE, preview chi phí, điểm contest, mock backend |
| Vector dùng chung | `content/test-vectors/{grading,costs,rewards}.json` chạy ở C#, TS, Unity EditMode; `sim*.json` chỉ ở C# | sim, backend, unity | CX-1 tạo, CX-2 dùng | Mọi thay đổi luật/cấu hình |
| Cân bằng | `sim/BalanceRunner --matrix` (requirement đạt × chiến thuật × mẫu đường) | sim | CX-1 | Thay chỉ số; mục tiêu: 0–3/8 thua mọi chiến thuật mẫu, ≥ 6/8 thắng được, 8/8 thắng đủ máu |
| Audit trận | `sim/BalanceRunner --audit <log>` | sim | CX-1 | S-03, T-305 |
| SQL/RLS | pgTAP `supabase test db` | CI (job backend) | CX-2 | Mọi bảng, policy, RPC tiền/thưởng: gửi trùng, số âm, sai quyền, anon gọi hàm |
| Edge Functions | `deno test` | CI (job backend) | CX-2 | Chấm, attempt, contest, auth-login (khóa sau N lần sai) |
| Hợp đồng API | JSON mẫu từ test backend → test deserialize trong C# (EditMode) | backend + unity | CX-2 + CX-3 | Mọi DTO trong API_CONTRACT |
| Web | Vitest + Testing Library; Playwright **1–2 smoke e2e** (tạo lớp → cấp tài khoản → nhập đề → giao → xuất CSV; mở/đóng contest) | web, CI | CX-1 (từ M5) | |
| Unity EditMode | Unity Test Framework: adapter, DTO, controller; **`UiContractTests`** (mọi UXML có đủ tên phần tử theo Hợp đồng UI); **`FontAsset.HasCharacters`** với chuỗi tiếng Việt | worktree Unity, batchmode | CX-3 | |
| Unity PlayMode | Luồng chính trên mock backend: đăng nhập → khu vực → đảo → nhiệm vụ → kết quả | worktree Unity, batchmode | CX-3 | |
| Hình ảnh/UI | Ảnh ở 1920×1080, 1366×768, 1440×900, 1280×1024, 1280×720; checklist ArtCheck/UI_STYLE_GUIDE | checkout tích hợp | GM-1 chụp, CL-2 duyệt | Mọi task art/UI |
| Hiệu năng | Bộ đo fps/RAM trong Development build (`-perfProbe`) | máy phòng máy | CX-3 + CL-2 | T-605 |
| Nghiệm thu | `docs/plan/ACCEPTANCE.md` (nháp ở M0, dùng cho G2, chạy đủ ở M7) | build Windows | CL-2 | G2, G3 |

## Lệnh chuẩn

```bash
dotnet test sim/DaoTriThuc.Sim.sln
dotnet format sim/DaoTriThuc.Sim.sln --verify-no-changes
dotnet run --project sim/BalanceRunner -- --matrix default
# backend: chỉ CI (job backend) chạy supabase start/db reset/test db + deno test; CL-2 xem bằng `gh pr checks`
cd web && npm ci && npm run lint && npm test && npx playwright test
```

```powershell
tools/unity/run-tests.ps1 -ProjectPath <worktree>\unity -Platform EditMode   # tạo ở T-013
tools/unity/run-tests.ps1 -ProjectPath <worktree>\unity -Platform PlayMode
```

`run-tests.ps1`: gọi `Unity.exe -batchmode -nographics -projectPath … -runTests -testPlatform … -testResults …` (không kèm `-quit`), báo lỗi rõ nếu project đang mở trong Editor (`Temp/UnityLockfile`) hoặc Unity chưa kích hoạt license (Unity Hub phải đăng nhập).

## Ai chạy được gì

| Lệnh | Codex trong sandbox | CL-2 / CI |
| --- | --- | --- |
| `dotnet test` (sim) | ✅ (có mạng + `~/.nuget`) | ✅ |
| `npm test` (web) | ✅ | ✅ |
| `supabase test db`, `deno test` cần Docker/Supabase | ❌ → ghi lệnh trong báo cáo | CI ✅ (CL-2 đọc kết quả CI) |
| Unity batchmode | ❌ (license IPC, `%LOCALAPPDATA%`) → ghi lệnh | CL-2 ✅ |

## Quy tắc

- Test trước hoặc cùng lúc với code; báo cáo dán lệnh + tóm tắt (số pass/fail).
- Mỗi test kiểm một hành vi có thể sai; không test lặp tài liệu.
- Lỗi tìm thấy khi review → thêm test tái hiện trước khi sửa.
- Mock backend chỉ trong Development; test không cần mạng (trừ backend tests).
- Reviewer **chạy lại** test, không chỉ đọc báo cáo.
