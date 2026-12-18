# Supabase dev cho lớp thử

CL-1 chạy từ gốc repo bằng Supabase CLI 3.7.0 đã đăng nhập, Python 3.10+ và PowerShell 7. Chỉ dùng project dev dành cho dữ liệu giả. Kiểm tra project đã liên kết trong `backend` trước khi deploy. Không reset database cloud.

## Deploy

Trong `.env` ở gốc repo, đặt riêng mỗi biến trên một dòng `KEY=value`, không thêm chú thích cuối dòng. Cần `SUPABASE_DEV_REF` (ref 20 ký tự của dev) và `DTT_PIN_PEPPER` trùng secret của Edge Functions. PIN cộng pepper tối đa 72 byte UTF-8. Không đưa file này vào Git.

```powershell
npx supabase --version
npx supabase db query --help
npx supabase db push --workdir backend --remote --yes
npx supabase functions deploy --workdir backend --remote --yes
```

Nếu cần đặt secret lần đầu, chuẩn bị file riêng ngoài repo chỉ có dòng `DTT_PIN_PEPPER=...` giống trong `.env`. Xóa file riêng sau khi dùng. Không gửi toàn bộ `.env` lên Supabase.

```powershell
npx supabase secrets set --workdir backend --remote --yes --env-file "$HOME/dtt-dev-pepper.env"
```

Giữ đăng ký công khai ở trạng thái tắt. Khi nâng phiên bản combat, đồng bộ `app_config.config_version` với bundle Edge Functions. Migration 018 khởi tạo `1.2.1` nếu chưa có cấu hình.

## Nạp lớp

```powershell
python tools/backend/seed-dev.py
```

CLI 3.7.0 dùng `db query --remote=<ref> --yes --workdir backend -f <file>` thay cho `--linked`. Script nhắm thẳng tới ref trong `.env`, không dùng khóa dịch vụ. File SQL chứa thông tin đăng nhập nằm trong thư mục tạm hệ thống và được dọn sau khi CLI trả về. Chỉ chạy trên máy tin cậy, không bật debug, ghi màn hình hoặc lưu log SQL. Giới hạn quyền xem lịch sử truy vấn của project.

Lần đầu, lưu PIN của `hs01` đến `hs06` từ màn hình hoặc xem lại trong `.env.dev-accounts` cục bộ. Giữ nguyên số 0 đầu. Giáo viên dùng `teacher@dtt-dev-8a.dtt.invalid` và `TEACHER_PASSWORD` trong cùng file. Chạy lại giữ tiến độ, PIN và mốc đóng contest. Nếu CLI báo lỗi, kiểm tra phiên đăng nhập, quyền ghi database, ref, migration, pepper và file tài khoản. Nếu tên đăng nhập hoặc mã đề trùng dữ liệu khác, giao dịch sẽ hủy. Không xóa dữ liệu khác để xử lý trùng.

Chỉ khi cần làm mới lớp thử, dừng các phiên thử rồi chạy lệnh sau. Lệnh xóa tiến độ, tài khoản học sinh, nhiệm vụ và contest của lớp thử, cấp lại mật khẩu giáo viên và PIN, giữ phiên bản đề bất biến. Dùng cách này nếu mất file PIN. Lệnh từ chối reset khi danh sách lớp không còn đúng sáu tài khoản thử.

```powershell
python tools/backend/seed-dev.py --reset-class
```

Lớp Thử 8A có một nhiệm vụ và một contest. Riêng seed đặt `closes_at` sau `opened_at` hai giờ. Cột `duration_minutes` giữ mức tối đa 45 theo ràng buộc hiện tại. Server dùng `closes_at` để kết thúc contest. Muốn mở lại sau khi hết giờ, reset lớp nếu có thể bỏ tiến độ.

## Thử bằng curl

Đặt biến môi trường `SUPABASE_ANON_KEY` của dev trong phiên PowerShell. Các lệnh sau chỉ in cấu hình và danh sách nhiệm vụ. PIN được truyền qua stdin và token đăng nhập được giữ trong phiên.

```powershell
$accounts = Get-Content .env.dev-accounts -Raw | ConvertFrom-StringData
$url = "https://$($accounts.SUPABASE_DEV_REF).supabase.co"
$headers = @('-H', "apikey: $env:SUPABASE_ANON_KEY", '-H', 'Content-Type: application/json', '-H', 'x-dtt-client: game/0.1.0')
curl.exe -fsS @headers -d '{}' "$url/rest/v1/rpc/get_app_config"
$body = @{username='hs01'; pin=$accounts.hs01; clientVersion='0.1.0'} | ConvertTo-Json -Compress
$login = $body | curl.exe -fsS @headers --data-binary '@-' "$url/functions/v1/auth-login" | ConvertFrom-Json
if (!$login.session.accessToken) { throw 'Đăng nhập thất bại' }
curl.exe -fsS @headers -H "Authorization: Bearer $($login.session.accessToken)" -d '{}' "$url/rest/v1/rpc/get_missions"
Remove-Variable login, body, accounts
```

Mong đợi cấu hình có `minClientVersion`, `configVersion`, `serverTime`, `pollIntervalSeconds`. Trong `items` có nhiệm vụ “Toán tử Python” và contest trạng thái `open` trong hai giờ đầu.
