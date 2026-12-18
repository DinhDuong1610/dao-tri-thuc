# Build Windows x64

Dùng Unity 6000.0.85f1 có Windows Build Support và Mono. Đóng Editor của worktree, để cấu hình Supabase ngoài Assets và chạy từ gốc repo. Biến môi trường `DTT_UNITY_EXE` cho phép đổi đường dẫn Unity. Mỗi lần build chọn thư mục trống.

```powershell
./tools/build/build.ps1 -Config Development -Out unity/Builds/Dev
./tools/build/build.ps1 -Config Release -Out unity/Builds/Release
./tools/build/check-release.ps1 -Out unity/Builds/Release
```

Cạnh `DaoTriThuc.exe` có `version.json` ghi phiên bản client, bundle Unity, commit HEAD và configVersion. Script Release tự kiểm tra DLL dự án và StreamingAssets. Giữ log build để chẩn đoán, bỏ log khi phân phối.

## Đóng gói Release

```powershell
./tools/build/package.ps1 -Build unity/Builds/Release -Out unity/Builds/Packages
```

Script chạy lại `check-release.ps1`, lấy `version` từ `version.json` và tạo `DaoTriThuc-<version>-win64.zip` cùng tệp `.zip.sha256`. Dùng thư mục đầu ra mới nếu đã có gói cùng phiên bản. ZIP chứa player Mono, hướng dẫn và mẫu cấu hình. Log build và cấu hình kết nối riêng ở cạnh exe được loại khỏi gói.

Nếu tìm thấy `ISCC.exe` trong PATH, Program Files hoặc LocalAppData/Programs của Inno Setup, script tạo thêm `DaoTriThuc-<version>-win64-setup.exe` cùng `.exe.sha256`. Khi thiếu trình biên dịch, script thông báo bỏ qua bộ cài. Xem [cài phòng máy và phát hành hotfix](../ops/INSTALL_LAB.md).

## Kết nối

Tạo `supabase.json` cạnh exe khi dùng Supabase. Điền trường `url` bằng URL HTTPS của dự án và `anonKey` bằng khóa công khai. Không dùng khóa quản trị. Không đưa file này vào Git. Release luôn dùng Supabase. Nếu thiếu hoặc sai file, sửa cấu hình rồi mở lại game.

Development mặc định dùng mock. Mở Nhiệm vụ, chọn contest sắp mở rồi nhấp ba lần vào tiêu đề để mở contest thử.

```powershell
./unity/Builds/Dev/DaoTriThuc.exe -backend mock -perfProbe -perfOut perf.json
./unity/Builds/Dev/DaoTriThuc.exe -backend supabase
```

`-perfProbe` bỏ qua 3 giây đầu, đo 30 giây trong game và ghi trung vị cùng p95 thời gian khung hình (ms). Mặc định ghi `perf.json` trong thư mục làm việc. Game tiếp tục chạy. Dùng `build-perf.ps1` cho phép đo riêng cảnh S-06.
