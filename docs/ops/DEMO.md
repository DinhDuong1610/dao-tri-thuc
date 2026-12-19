# Demo Python lớp 8 trên hai máy

## CL-1 chuẩn bị dữ liệu

Dùng project **dev** đã có migration và Edge Functions tương ứng với bản game, gồm luật ô cấm D-33 và chức năng contest. Trên máy tin cậy, chuẩn bị Python, Node, Supabase CLI đã đăng nhập và cấu hình ở gốc repo theo [DEV_ENV.md](DEV_ENV.md). `SUPABASE_DEV_REF` phải trỏ đúng project dev và `DTT_PIN_PEPPER` phải khớp với Edge Functions. Tắt ghi màn hình, debug và ghi log SQL trong lúc seed.

Từ gốc repo chạy

```powershell
python tools/backend/seed-demo.py
```

Script gọi CLI như seed dev. File SQL tạm chứa thông tin nhạy cảm, chỉ dùng trên máy tin cậy. Mở riêng `.env.demo-accounts` bằng trình soạn thảo. Dòng `TEACHER_EMAIL` và `TEACHER_PASSWORD` dành cho Cô Nguyễn Thu Hà. Các dòng dạng `ten.ho` chứa PIN bốn chữ số, giữ cả số 0 đầu nếu có. Chỉ cấp cho từng người thông tin của tài khoản được chọn. Không chép file tài khoản hoặc cấu hình bí mật sang máy học sinh.

Lớp **Lớp 8A1** (`dtt-demo-8a1`) có 12 học sinh hư cấu, mỗi đảo có 8–12 công trình và 1.500–3.000 vật liệu. Bộ “Ôn tập Python lớp 8” có 8 yêu cầu, 32 câu và ngưỡng đạt 6/8. Nhiệm vụ thường đến hạn sau 7 ngày. Contest **Thử thách Python 8A1** chờ giáo viên mở, thời lượng 15 phút. Ba huy hiệu đến từ một contest cũ đã lưu trữ.

## Chạy thử cùng lúc

1. Chép trọn thư mục `D:/IT/TRAINING/UNITY/dtt-play-dev` sang cả hai máy, gồm thư mục dữ liệu game và `supabase.json` cạnh `DaoTriThuc.exe`. Cấu hình chỉ chứa URL và anon key công khai của cùng project dev. Kiểm tra không có cờ `mock` hoặc cấu hình cục bộ trỏ sang project khác.
2. Trên máy giáo viên, cấu hình Vite trong `web/.env.local` với `VITE_API_MODE=supabase`, `VITE_SUPABASE_URL` và `VITE_SUPABASE_ANON_KEY` của cùng project. Từ gốc repo chạy các lệnh sau, bỏ qua `npm ci` nếu đã cài đúng phụ thuộc.

   ```powershell
   Set-Location web
   npm ci
   npm run dev -- --port 5173 --strictPort
   ```

3. Mở [web giáo viên](http://localhost:5173), đăng nhập bằng `teacher@dtt-demo-8a1.dtt.invalid` và mật khẩu đã lưu. Chọn **Lớp 8A1**, tìm “Thử thách Python 8A1” trong danh sách bài giao và bấm **Contest**.
4. Mở game trên hai máy, đăng nhập riêng bằng `an.nguyen` và `linh.tran`. Kiểm tra khu vực có đủ 12 đảo. Có thể xem đảo, nâng cấp hoặc xây thử trước giờ thi. Trong contest, hai máy dùng bố cục chiến đấu chuẩn.
5. Khi cả hai sẵn sàng, giáo viên bấm **Mở contest** và xác nhận. Chờ game cập nhật rồi vào cùng contest trên hai máy. Kiểm tra web đã ghi nhận hai lượt, cho hai em trả lời khác nhau để so sánh điểm.
6. Muốn chốt ngay, bấm **Đóng contest** và xác nhận. Lượt còn dở sẽ bị khóa. Xem bảng điểm và huy hiệu trên web sau khi chốt. Đăng xuất trên cả hai máy.

## Chuẩn bị lượt demo tiếp theo

Chạy lại lệnh thường giữ nguyên PIN, tiến độ, hạn và trạng thái contest. Để tạo lại một lượt chờ mở, đóng game và đăng xuất web. Chỉ khi có thể bỏ toàn bộ tiến độ lớp demo, chạy từ gốc repo

```powershell
python tools/backend/seed-demo.py --reset
```

Reset cấp PIN và mật khẩu mới, giữ phiên bản đề bất biến và không tác động lớp `dtt-dev-8a`. Nếu seed báo lỗi, kiểm tra project, CLI, migration, quyền ghi file và tài khoản đã lưu. Nếu thiếu file tài khoản của lớp đã tồn tại hoặc đã đổi PIN, lệnh thường sẽ dừng. Reset cũng dừng nếu danh sách học sinh khác mẫu hoặc giáo viên dùng chung với lớp khác. Không bật log SQL để tìm lỗi.
