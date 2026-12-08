# T-001 — Danh sách dọn đĩa an toàn (kiểm kê lại 09/12/2026)

CL-1 quét chỉ đọc (`robocopy /L`, `docker system df`); không xóa gì. Trống lúc quét: **C: 12.4 GB, D: 6.3 GB**. Mục tiêu: C ≥ 10 GB, **D ≥ 25 GB** (cần thêm ~19 GB ở D:).

"An toàn" = cache/tạm/thư mục sinh lại tự động; **không mất dữ liệu, code, cài đặt**. Cái giá duy nhất ghi ở cột "Hệ quả". Đóng ứng dụng liên quan trước khi xóa.

## Ổ D: — an toàn

| # | Mục | GB | Hệ quả |
| --- | --- | --- | --- |
| D1 | Docker build cache (trong `docker_data.vhdx`) | ~17.0 | Lần `docker build` sau chậm hơn. Container, image đang dùng, volume giữ nguyên. **Phải nén vhdx** mới lấy lại chỗ trên D: |
| D2 | `Library/` của project Unity không mở thường xuyên: `D:/IT/TRAINING/UNITY/game-ly/sunny-farm/Library` (2.29), `D:/SpaceShip/SpaceShip/Library` (2.14), `D:/IT/TRAINING/UNITY/_game-release/code/MySpace/Library` (1.96), `D:/IT/TRAINING/UNITY/island-of-knowledge/island/Library` (0.62), `D:/IT/TRAINING/UNITY/island-of-knowledge/.validation-run/island/Library` (0.23) | 7.2 | Unity import lại khi mở project lần sau (vài phút) |
| D3 | `Library/` của game-bon: `game-bon-wt/codex/ridgeroot/Library` (2.03), `game-bon-wt/gemini/ridgeroot/Library` (1.83), `game-bon/ridgeroot/Library` (1.79) | 5.7 | Như D2; dự án đang làm (01/12) → chỉ xóa khi Unity **không** mở project đó |
| D4 | `node_modules` dự án cũ: `D:/IT/JOB/web/story` (1.24), `D:/IT/JOB/app/code-destroyer` (1.05), `D:/IT/JOB/app/attendance-app` (0.64), `D:/DOC/VKU/23SE3-2026-2027/UX-UI/code` (0.42), `D:/IT/JOB/company-agents/projects/expense-app` (0.30), `D:/IT/TRAINING/VIBE/ViasualizationRanking` (0.13), `D:/IT/JOB/web/NAM-story/story-ui` (0.11) | 3.9 | Chạy `npm install` lại khi mở dự án |
| D5 | `D:/IT/TRAINING/UNITY/tmp/*_BurstDebugInformation_DoNotShip` | nhỏ | Không |

## Ổ C: — an toàn

| # | Mục | GB | Hệ quả |
| --- | --- | --- | --- |
| C1 | `%USERPROFILE%/.gradle/caches` + `.gradle/wrapper/dists` | 3.8 | Build Android lần sau tải lại |
| C2 | `%LOCALAPPDATA%/Temp` (trừ `Temp/claude` — phiên Claude đang dùng) | ~0.5 | Không; file đang mở sẽ bị bỏ qua |
| C3 | Cache Chrome (Cache, Code Cache, Service Worker CacheStorage) | 1.1 | Trang web tải lại lần đầu; **xóa qua Chrome** (Cài đặt › Quyền riêng tư › Xóa dữ liệu duyệt web › chỉ "Hình ảnh và tệp đã lưu"), không mất đăng nhập |
| C4 | VS Code extension bản cũ `anthropic.claude-code-2.1.337-win32-x64` | 0.37 | Không (bản mới hơn đã cài) |
| C5 | `%LOCALAPPDATA%/npm-cache` | 0.21 | `npm install` tải lại |
| C6 | `C:/Windows/Temp` | 0.23 | Không (cần quyền Admin) |

## Không nằm trong danh sách an toàn (PM tự quyết)

| Mục | GB | Lý do |
| --- | --- | --- |
| `%LOCALAPPDATA%/Programs/Python/Python311` | 5.38 | Có TensorFlow — dự án AI khác có thể dùng |
| `.venv` của `vku-chatbox` (`D:/IT/JOB/web`, `D:/IT/JOB/ai-for-life`) | 4.0 | Dự án đang làm; cài lại cần đúng phiên bản gói |
| `node_modules` dự án đang làm (`tutor_bridge`, frontend `ai-for-life`) | ~1.5 | Đang dùng gần đây |
| `D:/huggingface-cache` | 2.63 | Model AI tải lại rất lâu |
| `D:/AppData/Roaming/Code/User/workspaceStorage` | 1.78 | Trạng thái/lịch sử từng workspace VS Code |
| `D:/tb-tmp` | 1.50 | Không rõ ứng dụng, có file mới hôm nay |
| `%USERPROFILE%/.cache/codex-runtimes` | 1.49 | Runtime Codex đang dùng |
| `D:/IT/TRAINING/UNITY/tmp` (apk, zip, profiler) | 1.76 | File build của PM |
| `D:/SpaceShip.zip`, `D:/Zalo Data`, `D:/2022.3.62f3` | 1.1 / 15.8 / 14.0 | Dữ liệu / phần mềm của PM |

## Tổng

- **D: an toàn ≈ 33.8 GB** (D1 17.0 + D2 7.2 + D3 5.7 + D4 3.9) → D: ~40 GB trống. Chỉ D1 + D2 (24.2 GB) đã đạt mục tiêu.
- **C: an toàn ≈ 6.2 GB** → C: ~18.6 GB trống.

Lệnh: xem câu trả lời CL-1 ngày 09/12 trong phiên chat (PM tự chạy).

## Kết quả dọn 09/12/2026 (PM duyệt, PM + CL-1 thực hiện)

| Mục | Kết quả |
| --- | --- |
| D1 Docker build cache | `docker builder prune` xong (build cache còn dọn được: 0 B; image 35.7 → 20.1 GB trong vhdx). `Optimize-VHD -Mode Full` (UAC) OK nhưng **vhdx vẫn 54.0 GB** — khối trống trong ext4 chưa được trim. Cần `fstrim` trong VM Docker rồi nén lại (chờ PM duyệt) |
| D2, D4 | PM xóa; CL-1 xóa nốt `attendance-app/node_modules` (đường dẫn dài, dùng `\?\`) |
| D3 `Library` game-bon ×3 | CL-1 xóa (+5.75 GB; Unity tắt, không lockfile) |
| C2 Temp | CL-1 xóa (+0.53 GB; 45 mục đang khóa giữ nguyên; giữ `Temp/claude`) |
| C5 npm-cache | CL-1 xóa |
| C1 Gradle cache | **Hoãn**: 8 tiến trình Java/Gradle đang chạy (dự án Java trong VS Code) — xóa khi đóng dự án đó |
| C3 Chrome cache | Hoãn: Chrome đang mở — PM xóa qua cài đặt Chrome |
| C4 extension cũ Claude Code | Giữ: `claude.exe` bản cũ đang chạy |
| C6 `C:/Windows/Temp` | Bỏ qua: cần quyền Admin |

**Sau dọn: C: 13.6 GB, D: 27.1 GB** (đạt mục tiêu D ≥ 25 GB, C ≥ 10 GB). T-001 Done; còn tùy chọn trim + nén vhdx (~25–30 GB).

## Trim + nén vhdx 09/12/2026 (PM duyệt)

- `docker run --rm --privileged --pid=host --entrypoint nsenter redis:7-alpine -t 1 -m -u -n -i -- fstrim -av` → trim `/mnt/docker-desktop-disk`. vhdx (sparse) **54.0 → 36.4 GB** ngay sau trim; `Optimize-VHD -Mode Full` (UAC) không cắt thêm.
- **Kết quả cuối: D: 44.6 GB, C: 13.3 GB trống.** Docker giữ nguyên 18 image, 12 container, 21 volume.
- **Lỗi lặp lại của máy (không do dọn đĩa):** mỗi lần Docker Desktop 4.52 tắt, file socket AF_UNIX (`%LOCALAPPDATA%/Docker/run/dockerInference`, `userAnalyticsOtlpHttp.sock`, `%LOCALAPPDATA%/docker-secrets-engine/engine.sock`) bị kẹt ("The file cannot be accessed by the system") → lần bật sau Docker báo "An unexpected error occurred". Cách xử lý: tắt Docker, đổi tên 2 thư mục đó (vd `run.stale-<ngày>`) rồi bật lại. Máy đã có các thư mục `run.broken-2026-11-17`, `run.stale-20261122`, `run.stale-20261205-0433` từ những lần trước.
