# Cài Đảo Tri Thức cho phòng máy Windows

## Trước buổi học

- Dùng Windows x64, tài khoản học sinh có quyền ghi và chạy ứng dụng trong thư mục cá nhân, Internet truy cập được máy chủ trường qua HTTPS. Chừa chỗ cho ZIP, bản giải nén và bản cũ nếu cần quay lui.
- Thử trên máy yếu nhất ở mức Low, 1280×720. Mục tiêu P-34 và T-605 là trung bình ít nhất 30 fps, game dùng dưới 2 GB RAM. Đây là mức sử dụng của game. Q-13 chưa chốt CPU, GPU, tổng RAM hay phiên bản Windows tối thiểu.
- Nhận gói và mã SHA-256 từ người phát hành. Xác nhận mã qua kênh tin cậy độc lập trước khi chép qua LAN hoặc USB. Mã đi kèm trên cùng USB chỉ giúp phát hiện lỗi sao chép nếu cả hai tệp bị thay thế.
- Quét gói và thư mục đã giải nén bằng Microsoft Defender. Bản phát hành chưa ký số nên SmartScreen có thể cảnh báo và không xác minh được nhà phát hành. Chỉ chọn **More info → Run anyway** khi đã xác thực nguồn, mã băm khớp, Defender không phát hiện mối đe dọa và trường cho phép. Nếu bị chặn hoặc sai mã, dừng và báo quản trị viên. Không tắt bảo vệ.

## Phân phối ZIP qua LAN hoặc USB

1. Giáo viên giải nén một bản đã kiểm tra. Sao chép `supabase.example.json` thành `supabase.json`, điền `url` HTTPS và `anonKey` công khai. Không dùng khóa quản trị, PIN hay thông tin học sinh. Bật hiển thị phần mở rộng để tránh đuôi `.json.txt`.
2. Đặt **một** tệp cấu hình đó cùng ZIP gốc và `.zip.sha256` trên thư mục LAN chỉ đọc cho học sinh hoặc USB do giáo viên quản lý. Giữ nguyên ZIP để dùng lại mã băm. Không chép thư mục hồ sơ Windows từ máy mẫu.
3. Đóng game. Chạy đoạn PowerShell dưới đây trong tài khoản sử dụng game trên từng máy, hoặc qua tác vụ đăng nhập của trường. Sửa đường dẫn nguồn (USB có thể là `E:\DTT`) và phiên bản theo gói. Mỗi bản dùng một thư mục mới, không cần quyền quản trị.

```powershell
$ErrorActionPreference = 'Stop'
$source = '\\may-giao-vien\DTT'
$version = '0.1.0'
$zip = Join-Path $source "DaoTriThuc-$version-win64.zip"
$expected = ((Get-Content -LiteralPath "$zip.sha256" -Raw) -split '\s+')[0]
if ((Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash -ne $expected) {
  throw 'Sai SHA-256. Dừng cài đặt.'
}
$dest = Join-Path $env:LOCALAPPDATA "DaoTriThuc-$version"
if (Test-Path -LiteralPath $dest) { throw 'Thư mục đích đã tồn tại.' }
Expand-Archive -LiteralPath $zip -DestinationPath $dest
Copy-Item -LiteralPath (Join-Path $source 'supabase.json') -Destination $dest
Start-Process -FilePath (Join-Path $dest 'DaoTriThuc.exe') -WorkingDirectory $dest
```

4. Kiểm tra phiên bản trên màn đăng nhập, thử đăng nhập bằng tài khoản thử của trường và đăng xuất. Nếu báo thiếu cấu hình, kiểm tra tên tệp, hai trường và vị trí cạnh exe, rồi mở lại. Sau khi kiểm tra máy mẫu, triển khai cả phòng và đổi lối tắt sang bản mới. Gỡ bản ZIP bằng cách đóng game, xóa lối tắt và đúng thư mục đã giải nén.

## Khi có bộ cài Inno Setup

Kiểm tra SHA-256 của `*-setup.exe` với `.exe.sha256` như trên. Chạy bộ cài bằng tài khoản học sinh, chép cấu hình chung vào `%LOCALAPPDATA%\DaoTriThuc`, rồi mở từ Desktop hoặc Start Menu. Đóng game trước khi cài bản mới lên cùng vị trí. Bộ cài không ghi đè `supabase.json`. Gỡ trong Settings → Apps → Installed apps → Đảo Tri Thức. Trình gỡ xóa tệp đã cài, lối tắt và cấu hình cạnh exe. Giữ bản cấu hình chung ở máy giáo viên.

## Hotfix bắt buộc

1. Người phát hành tăng `GameApp.ClientVersion` trong `unity/Assets/_Project/Scripts/Presentation/App/GameApp.cs`, ví dụ từ `0.1.0` lên `0.1.1`. Dùng ba số, không thêm chữ. [Build và đóng gói Release](../tech/BUILD.md) vào thư mục mới. Kiểm tra `version.json` và màn đăng nhập. Chỉ sửa tên ZIP hoặc `bundleVersion` sẽ không đổi phiên bản gửi lên máy chủ.
2. Thử gói mới trên máy mẫu, chuẩn bị sẵn gói cho cả phòng và chọn lúc ngoài giờ học. Kiểm tra cả client web dùng chung Edge Functions vì chúng cũng kiểm phiên bản trong `x-dtt-client`. Ghi lại giá trị cũ trước khi nâng ngưỡng, kể cả trường hợp chưa có dòng (mặc định `0.1.0`).
3. SQL mẫu dành cho người quản trị đúng môi trường. Chạy riêng câu đọc trước, chỉ áp dụng câu ghi khi đã sẵn sàng buộc cập nhật.

```sql
select value from public.app_config where key = 'min_client_version';

insert into public.app_config (key, value)
values ('min_client_version', to_jsonb('0.1.1'::text))
on conflict (key) do update
set value = excluded.value, updated_at = now()
returning key, value;
```

4. Đăng nhập lại bằng máy cũ. Khi máy chủ kiểm phiên bản, HTTP 426 `CLIENT_OUTDATED` đưa game về màn cần cập nhật với thông báo “Phiên bản game đã cũ. Em báo thầy cô cập nhật bản mới nhé.” Game không tự tải bản mới. Đóng game, triển khai gói đã kiểm tra, giữ cấu hình và xác nhận máy mới đăng nhập được.
5. Nếu gói lỗi, ngừng triển khai. Khi bản cũ vẫn tương thích và an toàn, quản trị viên dùng lại câu ghi với ngưỡng cũ, rồi chuyển lối tắt về thư mục cũ hoặc cài lại bộ cài cũ. Kiểm tra đăng nhập trước khi mở lại cho cả phòng.
