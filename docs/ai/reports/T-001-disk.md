# T-001 — Kiểm kê đĩa (chỉ đọc), 28/11/2026

CL-1 quét bằng `robocopy /L` (không đọc nội dung, không xóa gì). Trống lúc quét: **C: 6.6 GB, D: 15.4 GB**. Mục tiêu (Q-01): **C ≥ 10 GB, D ≥ 25 GB** → cần thêm ~3.4 GB ở C: và ~9.6 GB ở D:.

Lưu ý: `%APPDATA%` (Roaming) của máy này nằm trên D: (`D:\AppData\Roaming`).

## Ổ D: — ứng viên (PM chọn)

| # | Đường dẫn | GB | Sửa lần cuối | Nhận xét | Rủi ro |
| --- | --- | --- | --- | --- | --- |
| D1 | `D:\DOCKER-BUILD\DockerDesktopWSL` | 54.3 | 01/10/2026 | Ổ ảo WSL của Docker Desktop. Dự án **không** dùng Docker (P-18). Dọn image/volume rồi nén, hoặc gỡ Docker nếu không cần | Mất image/container cũ |
| D2 | `D:\IT\JOB\web` | 38.2 | 13/11/2026 | Có thể chủ yếu là `node_modules`/build; xóa `node_modules` của dự án không dùng, cài lại khi cần | Thấp nếu chỉ xóa `node_modules` |
| D3 | `D:\IT\TRAINING\PYTHON\AI-FOR-LIFE` | 27.2 | 19/02/2025 | Cũ ~21 tháng; chuyển ra ổ ngoài/cloud | Tùy dữ liệu |
| D4 | `D:\IT\JOB\ai-for-life` | 15.2 | 26/11/2026 | Đang dùng gần đây | Cao — chỉ PM biết |
| D5 | `D:\Zalo Data` | 15.8 | 06/10/2025 | Dữ liệu Zalo; dọn trong ứng dụng Zalo (Cài đặt › Dung lượng) | Mất file chat cũ |
| D6 | `D:\2022.3.62f3` | 14.0 | 04/04/2026 | Unity 2022.3 — dự án mới dùng 6000.0.85f1 (P-01). Gỡ qua Unity Hub nếu không còn mở dự án 2022.3 | Không mở được dự án cũ cho tới khi cài lại |
| D7 | `D:\UnityCache` | 4.5 | 15/05/2026 | Cache Unity, tự tải lại | Thấp |
| D8 | `D:\Downloads` + `D:\DOWNLOAD` | 7.5 | 11/2026 | File tải về | PM xem |
| D9 | `D:\IT\TRAINING\UNITY\_game-release`, `game-ly`, `tmp` | 8.5 | 09–11/2026 | Dự án Unity khác; xóa `Library/` của dự án không mở thường xuyên (Unity tự sinh lại) | Thấp nếu chỉ `Library/` |
| D10 | `D:\IT\TRAINING\UNITY\island-of-knowledge` | 1.7 | 11/11/2026 | Dự án cũ; context đã chép sang `docs/sources/legacy-v1`, repo cũ còn trên GitHub | Thấp |
| D11 | `D:\huggingface-cache` | 2.6 | 16/11/2026 | Cache model, tải lại được | Thấp |

**Khuyến nghị CL-1:** D1 (dọn Docker) một mình đã đủ mục tiêu D:. Thêm D7 + `Library/` ở D9 nếu muốn dư.

## Ổ C: — ứng viên

| # | Đường dẫn | GB | Nhận xét | Rủi ro |
| --- | --- | --- | --- | --- |
| C1 | `%LOCALAPPDATA%\Temp` | 3.3 | File tạm (một thư mục GUID 2 GB từ 26/11) | Thấp; đóng ứng dụng trước |
| C2 | `%USERPROFILE%\.gradle` | 4.9 | Cache Gradle (Android), tải lại được | Thấp |
| C3 | `%LOCALAPPDATA%\Google\Chrome` | 6.4 | Chỉ xóa cache trong Chrome (Cài đặt › Xóa dữ liệu duyệt web › Ảnh và tệp đã lưu) | Thấp nếu chỉ cache |
| C4 | `%USERPROFILE%\.vscode` | 6.2 | Extension VS Code; gỡ extension không dùng | Thấp |
| C5 | `%LOCALAPPDATA%\Programs\Python` | 5.4 | Có thể nhiều bản Python; giữ 3.14 (dự án dùng) | Trung bình |
| C6 | `npm-cache` 1.1, `uv` 1.8, `.cache` 1.2 | 4.1 | Cache, tải lại được | Thấp |

**Khuyến nghị CL-1:** C1 + C2 (~8 GB) đủ mục tiêu C:. Giữ `ms-playwright` (web test cần ở M5).

## Lệnh tham khảo (PM tự chạy sau khi chọn — CL-1 không xóa)

Dọn Docker (D1) — **an toàn cho container đang chạy/đã dừng và volume**. `docker system df` lúc quét: 25 image (29.4 GB dọn được), 12 container (7 đang chạy), 20 volume, build cache 16.5 GB dọn được. **Không** dùng `docker system prune -a` (xóa container đã dừng), `--volumes` (xóa dữ liệu) hay "Purge data".
```powershell
docker builder prune
```
```powershell
docker image prune -a
```
Dọn xong file `.vhdx` **không tự nhỏ lại** → phải nén. Bước này **dừng tạm mọi container** (làm lúc không cần dự án Docker nào): thoát Docker Desktop, rồi chạy `wsl --shutdown`, sau đó (PowerShell quyền Administrator, cần Hyper-V):
```powershell
Optimize-VHD -Path "D:\DOCKER-BUILD\DockerDesktopWSL\disk\docker_data.vhdx" -Mode Full
```
Mở lại Docker Desktop, kiểm tra container cần thiết đã chạy lại (container không có restart policy phải bật tay).

Dọn cache (C1, C2, D7) — đóng mọi ứng dụng trước:
```powershell
Remove-Item "$env:LOCALAPPDATA\Temp\*" -Recurse -Force -ErrorAction SilentlyContinue
```
```powershell
Remove-Item "$env:USERPROFILE\.gradle\caches" -Recurse -Force
```

## Trạng thái
Chờ PM chọn mục (A-01). Sau khi PM dọn, CL-1 đo lại và cập nhật T-001.
