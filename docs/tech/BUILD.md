# Build Windows x64

Dùng Unity 6000.0.85f1 có Windows Build Support và Mono. Đóng Editor của worktree, để cấu hình Supabase ngoài Assets và chạy từ gốc repo. Biến môi trường `DTT_UNITY_EXE` cho phép đổi đường dẫn Unity. Mỗi lần build chọn thư mục trống.

```powershell
./tools/build/build.ps1 -Config Development -Out unity/Builds/Dev
./tools/build/build.ps1 -Config Release -Out unity/Builds/Release
./tools/build/check-release.ps1 -Out unity/Builds/Release
```

Cạnh `DaoTriThuc.exe` có `version.json` ghi phiên bản client, bundle Unity, commit HEAD và configVersion. Script Release tự kiểm tra DLL dự án và StreamingAssets. Giữ log build để chẩn đoán, bỏ log khi phân phối.

## Kết nối

Tạo `supabase.json` cạnh exe khi dùng Supabase. Điền trường `url` bằng URL HTTPS của dự án và `anonKey` bằng khóa công khai. Không dùng khóa quản trị. Không đưa file này vào Git. Release luôn dùng Supabase. Nếu thiếu hoặc sai file, sửa cấu hình rồi mở lại game.

Development mặc định dùng mock. Mở Nhiệm vụ, chọn contest sắp mở rồi nhấp ba lần vào tiêu đề để mở contest thử.

```powershell
./unity/Builds/Dev/DaoTriThuc.exe -backend mock -perfProbe -perfOut perf.json
./unity/Builds/Dev/DaoTriThuc.exe -backend supabase
```

`-perfProbe` bỏ qua 3 giây đầu, đo 30 giây trong game và ghi trung vị cùng p95 thời gian khung hình (ms). Mặc định ghi `perf.json` trong thư mục làm việc. Game tiếp tục chạy. Dùng `build-perf.ps1` cho phép đo riêng cảnh S-06.
