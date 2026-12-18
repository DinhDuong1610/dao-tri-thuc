# Thiết kế giao diện Web Giáo viên — Đảo Tri Thức (0.1)

Chủ sở hữu: GM-1 (Art/UX). Phiên bản: v0.1 (19/12/2026).
Tham chiếu: [UI_STYLE_GUIDE.md](UI_STYLE_GUIDE.md) (§8), [UX_SPEC.md](UX_SPEC.md) (§3), [ART_BIBLE.md](../art/ART_BIBLE.md) (§6), ảnh concept [01-web-giao-vien-lo-trinh.webp](../sources/concept-art/01-web-giao-vien-lo-trinh.webp).

---

## 1. Định hướng thẩm mỹ

Web giáo viên dùng cho giáo viên Tin học THCS quản lý lớp, tạo tài khoản học sinh, nhập bộ đề Python, giao bài, mở contest và đọc báo cáo kết quả trên máy tính phòng máy hoặc laptop cá nhân.

- **Sạch, thoáng, ưu tiên đọc nhanh số liệu**: nền sáng xám-xanh rất dịu (`--dtt-bg`), bề mặt thẻ và sidebar trắng (`--dtt-surface`), chữ navy đậm có độ tương phản cao (`--dtt-text`), không trang trí rườm rà.
- **Giữ chất "đảo" của game một cách tiết chế, không trẻ con**: mượn bảng màu phụ từ thế giới *Đảo Tri Thức* — **xanh biển ngọc** (`--dtt-sea`, `--dtt-sea-deep`), **cát ấm** (`--dtt-sand`), **vàng cờ** (`--dtt-flag`) và **xanh lá đảo** (`--dtt-island-green`) — chỉ xuất hiện ở logo, thanh nhấn nhẹ, hình minh họa SVG và badge thành tích. Toàn bộ thao tác chính giữ màu nhấn **indigo học thuật** (`--dtt-primary` `#5B4BE8`) đúng tinh thần concept 01.
- **Một hệ trạng thái nhất quán, không chỉ dựa vào màu**: mọi nhãn trạng thái (Đang mở, Đạt ngay, Sau sửa, Chưa đạt, Đã khóa) luôn đi kèm **icon + chữ**; thao tác quan trọng (Mở/Đóng contest, Giao bộ đề, Khóa tài khoản, Đặt lại PIN) luôn có dialog xác nhận nêu rõ hệ quả.
- **Không dùng tên/logo thương hiệu bên thứ ba** (không dùng logo rắn Python; biểu trưng lập trình dùng ký hiệu `</>` hoặc khối mã trung lập).

---

## 2. Hệ thống Token (`--dtt-*` & Tailwind)

Định nghĩa tại `web/src/styles/tokens.css` (hoặc nhập vào `globals.css`). Khi dùng cùng shadcn/ui, ánh xạ các biến `--dtt-*` sang biến nền của shadcn (`--background`, `--card`, `--primary`…) để giữ đồng nhất với [UI_STYLE_GUIDE.md §8](UI_STYLE_GUIDE.md).

### 2.1. Bảng màu

| Nhóm | CSS Variable | Hex | Gợi ý class Tailwind | Mục đích sử dụng |
| --- | --- | --- | --- | --- |
| Nền trang | `--dtt-bg` | `#F6F7FB` | `bg-[#F6F7FB]` / `bg-dtt-bg` | Nền vùng nội dung chính |
| Bề mặt | `--dtt-surface` | `#FFFFFF` | `bg-white` / `bg-dtt-surface` | Thẻ, sidebar, bảng, modal, sheet |
| Bề mặt phụ | `--dtt-surface-subtle` | `#F0F3F9` | `bg-[#F0F3F9]` / `bg-dtt-surface-subtle` | Header bảng, vùng hover nhẹ, nền ô "Chưa làm" |
| Viền chuẩn | `--dtt-border` | `#E5E7EF` | `border-[#E5E7EF]` / `border-dtt-border` | Viền thẻ, input, đường kẻ bảng |
| Viền đậm | `--dtt-border-strong` | `#CBD2E1` | `border-[#CBD2E1]` | Viền input khi hover, khung đường cắt phiếu in |
| Chữ chính | `--dtt-text` | `#1E2240` | `text-[#1E2240]` / `text-dtt-text` | Tiêu đề, nội dung chính (tương phản ≈ 14.3:1 trên trắng) |
| Chữ phụ | `--dtt-text-muted` | `#5B6282` | `text-[#5B6282]` / `text-dtt-muted` | Mô tả, phụ đề, nhãn cột (tương phản ≈ 5.8:1 trên trắng) |
| Chữ mờ | `--dtt-text-subtle` | `#8A91AD` | `text-[#8A91AD]` | Placeholder, timestamp phụ, icon trang trí |
| Primary | `--dtt-primary` | `#5B4BE8` | `bg-[#5B4BE8]` / `bg-dtt-primary` | Nút hành động chính, tab active, viền chọn |
| Primary hover | `--dtt-primary-hover` | `#4A3BD1` | `hover:bg-[#4A3BD1]` | Trạng thái hover nút chính |
| Primary mềm | `--dtt-primary-soft` | `#ECEBFF` | `bg-[#ECEBFF]` | Nền mục sidebar đang chọn, badge chủ đề |
| Primary chữ nhấn | `--dtt-primary-ink` | `#3F31C9` | `text-[#3F31C9]` | Chữ trên nền `--dtt-primary-soft` |
| Focus ring | `--dtt-ring` | `#7C6DF2` | `focus-visible:ring-[#7C6DF2]` | Viền focus bàn phím (2px offset 2px) |
| Success | `--dtt-success` | `#16A34A` | `text-[#16A34A]` | Đạt ngay, Đang mở, Hợp lệ, Online |
| Success nền | `--dtt-success-bg` | `#E7F7EE` | `bg-[#E7F7EE]` | Nền chip / ô ma trận Đạt ngay |
| Success viền | `--dtt-success-border` | `#A7E3BF` | `border-[#A7E3BF]` | Viền chip / alert thành công |
| Warning | `--dtt-warning` | `#D97706` | `text-[#D97706]` | Đạt sau sửa, Sắp hết hạn, Chờ xử lý |
| Warning nền | `--dtt-warning-bg` | `#FEF3E2` | `bg-[#FEF3E2]` | Nền chip / ô ma trận Đạt sau sửa |
| Warning viền | `--dtt-warning-border` | `#F6CE8B` | `border-[#F6CE8B]` | Viền alert cảnh báo |
| Danger | `--dtt-danger` | `#DC2626` | `text-[#DC2626]` | Chưa đạt, Khóa tài khoản, Đóng contest, Lỗi nhập file |
| Danger nền | `--dtt-danger-bg` | `#FDECEC` | `bg-[#FDECEC]` | Nền chip / ô ma trận Chưa đạt, banner lỗi |
| Danger viền | `--dtt-danger-border` | `#F7B4B4` | `border-[#F7B4B4]` | Viền input lỗi, alert lỗi |
| Info | `--dtt-info` | `#2563EB` | `text-[#2563EB]` | Theo lịch, thông tin hướng dẫn, đồng bộ |
| Info nền | `--dtt-info-bg` | `#E8F0FE` | `bg-[#E8F0FE]` | Nền chip thông tin |
| **Chất đảo — Biển nông** | `--dtt-sea` | `#4FD6D2` | `text-[#4FD6D2]` | Điểm nhấn minh họa, vạch trang trí login/banner |
| **Chất đảo — Biển sâu** | `--dtt-sea-deep` | `#1E8CC8` | `text-[#1E8CC8]` | Biểu tượng vùng biển, badge lớp học |
| **Chất đảo — Cát ấm** | `--dtt-sand` | `#F1DCA2` | `bg-[#F1DCA2]` | Nền minh họa, điểm nhấn ấm |
| **Chất đảo — Cờ vàng** | `--dtt-flag` | `#E8B84A` | `text-[#E8B84A]` | Huy hiệu Hạng 1, điểm nhấn cờ đảo |
| **Chất đảo — Cỏ đảo** | `--dtt-island-green` | `#86C845` | `text-[#86C845]` | Chi tiết minh họa SVG |
| Thẻ thống kê 1–4 | `--dtt-stat-1` .. `--dtt-stat-4` | `#EEF0FF`, `#E8F4FA`, `#FFF6E0`, `#E9F7EF` | `bg-[#EEF0FF]` … | Nền 4 thẻ thống kê đầu trang (tím nhạt, biển nhạt, cát nhạt, lá nhạt) |

### 2.2. Bo góc, bóng đổ, khoảng cách, kiểu chữ

| Hạng mục | CSS Variable | Giá trị | Gợi ý class Tailwind | Dùng cho |
| --- | --- | --- | --- | --- |
| Bo góc nhỏ | `--dtt-radius-sm` | `6px` | `rounded-md` | Ô ma trận, tag nhỏ, kbd |
| Bo góc vừa | `--dtt-radius-md` | `8px` | `rounded-lg` | Nút bấm, input, select, mục sidebar |
| Bo góc lớn | `--dtt-radius-lg` | `12px` | `rounded-xl` | Thẻ nội dung, bảng, dialog |
| Bo góc tròn | `--dtt-radius-pill` | `9999px` | `rounded-full` | Chip trạng thái, badge, avatar |
| Bóng thẻ | `--dtt-shadow-sm` | `0 1px 2px rgba(30, 34, 64, 0.05), 0 1px 3px rgba(30, 34, 64, 0.04)` | `shadow-sm` | Thẻ thống kê, thẻ bảng |
| Bóng nổi | `--dtt-shadow-md` | `0 4px 12px rgba(30, 34, 64, 0.08)` | `shadow-md` | Dropdown, popover, thẻ hover |
| Bóng modal/sheet | `--dtt-shadow-lg` | `0 12px 32px rgba(30, 34, 64, 0.14)` | `shadow-lg` | Dialog xác nhận, Sheet cấu hình phải |
| Khoảng cách | `--dtt-space-1` .. `--dtt-space-7` | `4, 8, 12, 16, 24, 32, 48px` | `p-1`, `p-2`, `p-3`, `p-4`, `p-6`, `p-8`, `p-12` | Lưới bội 4 px; padding thẻ `20–24px` (`p-5`/`p-6`), khoảng giữa thẻ `16px` (`gap-4`) |
| Chiều rộng sidebar | `--dtt-sidebar-w` | `240px` (thu gọn `72px` dưới `1280px`) | `w-[240px] xl:w-[240px]` | Thanh điều hướng trái |
| Nội dung tối đa | `--dtt-container-max` | `1440px` | `max-w-[1440px]` | Khung nội dung trung tâm |
| Panel phải (Sheet) | `--dtt-sheet-w` | `420px` | `w-[420px]` | Form tạo/giao bài/xem chi tiết |

### 2.3. Khối CSS Variables mẫu (`tokens.css`)

```css
:root {
  /* Màu nền & bề mặt */
  --dtt-bg: #F6F7FB;
  --dtt-surface: #FFFFFF;
  --dtt-surface-subtle: #F0F3F9;
  --dtt-border: #E5E7EF;
  --dtt-border-strong: #CBD2E1;

  /* Chữ */
  --dtt-text: #1E2240;
  --dtt-text-muted: #5B6282;
  --dtt-text-subtle: #8A91AD;

  /* Nhấn chính */
  --dtt-primary: #5B4BE8;
  --dtt-primary-hover: #4A3BD1;
  --dtt-primary-soft: #ECEBFF;
  --dtt-primary-ink: #3F31C9;
  --dtt-ring: #7C6DF2;

  /* Trạng thái */
  --dtt-success: #16A34A;
  --dtt-success-bg: #E7F7EE;
  --dtt-success-border: #A7E3BF;
  --dtt-warning: #D97706;
  --dtt-warning-bg: #FEF3E2;
  --dtt-warning-border: #F6CE8B;
  --dtt-danger: #DC2626;
  --dtt-danger-bg: #FDECEC;
  --dtt-danger-border: #F7B4B4;
  --dtt-info: #2563EB;
  --dtt-info-bg: #E8F0FE;

  /* Chất đảo (điểm nhấn tiết chế) */
  --dtt-sea: #4FD6D2;
  --dtt-sea-deep: #1E8CC8;
  --dtt-sand: #F1DCA2;
  --dtt-flag: #E8B84A;
  --dtt-island-green: #86C845;

  /* Thẻ thống kê */
  --dtt-stat-1: #EEF0FF;
  --dtt-stat-2: #E8F4FA;
  --dtt-stat-3: #FFF6E0;
  --dtt-stat-4: #E9F7EF;

  /* Hình học & bóng */
  --dtt-radius-sm: 6px;
  --dtt-radius-md: 8px;
  --dtt-radius-lg: 12px;
  --dtt-radius-pill: 9999px;
  --dtt-shadow-sm: 0 1px 2px rgba(30, 34, 64, 0.05), 0 1px 3px rgba(30, 34, 64, 0.04);
  --dtt-shadow-md: 0 4px 12px rgba(30, 34, 64, 0.08);
  --dtt-shadow-lg: 0 12px 32px rgba(30, 34, 64, 0.14);

  /* Spacing */
  --dtt-space-1: 4px;
  --dtt-space-2: 8px;
  --dtt-space-3: 12px;
  --dtt-space-4: 16px;
  --dtt-space-5: 24px;
  --dtt-space-6: 32px;
  --dtt-space-7: 48px;

  /* Typography */
  --dtt-font-sans: 'Be Vietnam Pro', system-ui, -apple-system, 'Segoe UI', sans-serif;
  --dtt-font-mono: 'JetBrains Mono', ui-monospace, SFMono-Regular, Consolas, monospace;
  --dtt-text-page: 1.75rem;    /* 28px */
  --dtt-text-section: 1.125rem;/* 18px */
  --dtt-text-body: 0.875rem;   /* 14px */
  --dtt-text-label: 0.8125rem; /* 13px */
  --dtt-text-caption: 0.75rem; /* 12px */
}
```

---

## 3. Typography

| Vai trò | Font | Cỡ / Line-height | Weight | Gợi ý class Tailwind | Ghi chú |
| --- | --- | --- | --- | --- | --- |
| Tiêu đề trang (H1) | Be Vietnam Pro | `28px / 36px` | `700` | `text-[28px] leading-9 font-bold tracking-[-0.01em]` | Mỗi màn chỉ có 1 H1 |
| Tiêu đề thẻ / mục (H2) | Be Vietnam Pro | `18px / 26px` | `600` | `text-lg font-semibold` | Header card, tiêu đề dialog |
| Tiêu đề nhỏ (H3) | Be Vietnam Pro | `15px / 22px` | `600` | `text-[15px] font-semibold` | Nhóm form, tiêu đề tab |
| Thân văn / ô bảng | Be Vietnam Pro | `14px / 22px` | `400` | `text-sm leading-[22px]` | Mặc định toàn ứng dụng |
| Nhãn form / nút / chip | Be Vietnam Pro | `13px / 18px` | `500–600` | `text-[13px] font-medium` | Không dùng nhỏ hơn `12px` |
| Chú thích / breadcrumb | Be Vietnam Pro | `12px / 16px` | `500` | `text-xs font-medium text-dtt-muted` | Chữ viết hoa nhóm sidebar dùng `tracking-wider` |
| Số liệu / đồng hồ / điểm | Be Vietnam Pro | theo ngữ cảnh | `600–700` | `tabular-nums` | Bắt buộc `tabular-nums` để cột số thẳng hàng |
| Mã lớp / tên đăng nhập / PIN / code Python | JetBrains Mono | `13–15px` | `500–600` | `font-mono` | Phân biệt rõ `0/O`, `1/I/l` trên phiếu in |

Nguồn tải font: Google Fonts subset `vietnamese` (`Be Vietnam Pro:400,500,600,700` và `JetBrains Mono:400,500,600`), hoặc self-host bản OFL 1.1 để dùng ổn định trong phòng máy mạng yếu.

---

## 4. Khung ứng dụng chung (App Shell)

Áp dụng cho mọi màn sau đăng nhập (`WEB-HOME` → `WEB-REPORTS`):

```text
+--------------------+--------------------------------------------------------------+
|  [logo.svg]        |  Breadcrumb: Lớp học / Lớp Python P01      [Avatar] Cô Thảo v|
|--------------------|--------------------------------------------------------------|
|  KHÔNG GIAN GV     |  [H1 Tiêu đề trang]                     [Nút phụ] [+ Chính]  |
|  [ ] Tổng quan     |  Mô tả ngắn 1 dòng mục đích màn hình                         |
|  [*] Lớp học       |                                                              |
|  [ ] Bộ đề         |  +--------------------------------------------------------+  |
|  [ ] Contest       |  |                 Vùng nội dung chính                    |  |
|  [ ] Báo cáo       |  |         (max-width: 1440px, padding: 24px)             |  |
|                    |  +--------------------------------------------------------+  |
|  ----------------  |                                                              |
|  [ ] Đăng xuất     |                                                              |
+--------------------+--------------------------------------------------------------+
  Sidebar 240px        Nội dung linh hoạt (nền --dtt-bg #F6F7FB)
```

- **Sidebar trái (`240px`, nền trắng, viền phải `--dtt-border`)**:
  - Đỉnh: `public/brand/logo.svg` (cao `32px`), click về `WEB-HOME`.
  - Nhóm `KHÔNG GIAN GIÁO VIÊN`: 5 mục điều hướng tương ứng phạm vi 0.1 (`Tổng quan`, `Lớp học`, `Bộ đề`, `Contest`, `Báo cáo`). Mục đang chọn có nền `--dtt-primary-soft`, chữ `--dtt-primary-ink`, viền trái nhỏ `3px` màu `--dtt-primary`.
  - Đáy: thông tin tài khoản GV gọn + nút `Đăng xuất`.
  - Màn `< 1280px`: sidebar thu gọn thành `72px` (dùng `logo-mark.svg` + icon + tooltip) và có nút mở rộng.
- **Topbar (`56px`, nền trắng, viền dưới `--dtt-border`)**: Breadcrumb trái + chỉ báo đồng bộ (nếu đang có contest mở) + tên giáo viên phải.

---

## 5. Bố cục từng màn (UX_SPEC §3.2)

### 5.1. `WEB-LOGIN` — Đăng nhập giáo viên

```text
+----------------------------------------------------------------------------------+
|                                                                                  |
|   +------------------------------------+   +--------------------------------+    |
|   |   [logo.svg]                       |   |  Đăng nhập Không gian Giáo viên|    |
|   |                                    |   |  Quản lý lớp, bộ đề và contest |    |
|   |        [login-hero.svg]            |   |                                |    |
|   |     (Minh họa đảo tri thức)        |   |  Email giáo viên               |    |
|   |                                    |   |  [ co.thao@truong.edu.vn     ] |    |
|   |   "Giao bài Python nhanh,          |   |  Mật khẩu                      |    |
|   |    theo dõi tiến độ từng em."      |   |  [ ••••••••••••       (mắt) ] |    |
|   |                                    |   |                                |    |
|   |   · Tối đa 16 học sinh/lớp (0.1)   |   |  [! Banner lỗi nếu có        ] |    |
|   |   · In phiếu đăng nhập A4          |   |                                |    |
|   +------------------------------------+   |  [      Đăng nhập (primary)  ] |    |
|     Cột giới thiệu (nền biển rất nhạt)     |  Quên mật khẩu? Liên hệ quản   |    |
|                                            |  trị trường để đặt lại.        |    |
|                                            +--------------------------------+    |
+----------------------------------------------------------------------------------+
```

- Màn hình căn giữa hai cột (`max-w-[960px]`), thẻ trắng bo `12px`, bóng `--dtt-shadow-md`. Dưới `900px` ẩn cột minh họa, giữ `logo.svg` trên đầu form.
- Nút chính: `Đăng nhập` (chiều cao `44px`, full-width). Khi pending: khóa input + spinner + `"Đang đăng nhập…"`.

### 5.2. `WEB-HOME` — Tổng quan

```text
+----------------------------------------------------------------------------------+
|  Tổng quan                                                [+ Tạo lớp mới]        |
|  Tình hình lớp học và contest đang diễn ra.                                      |
|                                                                                  |
|  [Contest đang mở — Banner nổi bật (chỉ hiện khi có contest Open)]               |
|  (●) Đang mở: Contest Tuần 4 — Lớp Python P01  | Còn 14:22 | 9/12 đã nộp [Mở ->] |
|                                                                                  |
|  +--------------+  +--------------+  +--------------+  +--------------+          |
|  | 3            |  | 34           |  | 5            |  | 1            |          |
|  | Lớp đang dạy |  | Học sinh     |  | Bộ đề đã giao|  | Contest mở   |          |
|  +--------------+  +--------------+  +--------------+  +--------------+          |
|    (--dtt-stat-1)    (--dtt-stat-2)    (--dtt-stat-3)    (--dtt-stat-4)          |
|                                                                                  |
|  +------------------------------------+  +------------------------------------+  |
|  | Lớp học gần đây        [Xem tất cả]|  | Hoạt động & hạn sắp tới            |  |
|  | · Lớp Python P01 (PY01) · 12/16 HS |  | · Bộ đề "Biến & kiểu" — hạn T6     |  |
|  | · Lớp Python P02 (PY02) · 14/16 HS |  | · Contest Tuần 3 — Đã chốt         |  |
|  +------------------------------------+  +------------------------------------+  |
+----------------------------------------------------------------------------------+
```

- Khi chưa có lớp nào: hiển thị trạng thái rỗng ở giữa vùng nội dung với `empty-classes.svg` + nút chính `Tạo lớp đầu tiên`.
- Banner contest đang mở dùng nền `--dtt-success-bg`, viền `--dtt-success-border`, chấm nhịp nhẹ (tắt khi `prefers-reduced-motion`).

### 5.3. `WEB-CLASSES` — Danh sách & tạo lớp

```text
+----------------------------------------------------------------------------------+
|  Lớp học                                                  [+ Tạo lớp mới]        |
|  Mỗi lớp tương ứng một vùng biển riêng (tối đa 16 học sinh trong bản 0.1).       |
|                                                                                  |
|  [ Tìm tên hoặc mã lớp... ]                                                      |
|                                                                                  |
|  +----------------------------------------------------------------------------+  |
|  | Tên lớp          | Mã lớp | Sĩ số   | Múi giờ        | Bộ đề | Thao tác    |  |
|  |------------------|--------|---------|----------------|-------|-------------|  |
|  | Lớp Python P01   | PY01   | 12 / 16 | Asia/Ho_Chi_...|   3   | Mở lớp  ... |  |
|  | Lớp Python P02   | PY02   | 14 / 16 | Asia/Ho_Chi_...|   2   | Mở lớp  ... |  |
|  +----------------------------------------------------------------------------+  |
+----------------------------------------------------------------------------------+
```

- Bấm `+ Tạo lớp mới` mở `Sheet` phải (`420px`) hoặc `Dialog` gồm: Tên lớp, Mã lớp (tự gợi ý, chữ in hoa `font-mono`), Múi giờ mặc định `Asia/Ho_Chi_Minh`.
- Click một hàng → vào không gian chi tiết lớp có **4 tab con** theo UX_SPEC: `Học sinh` (`WEB-CLASS-STUDENTS`), `Bộ đề đã giao` (`WEB-ASSIGN`), `Contest` (`WEB-CONTEST`), `Báo cáo` (`WEB-REPORTS`).

### 5.4. `WEB-CLASS-STUDENTS` — Tài khoản học sinh trong lớp

```text
+----------------------------------------------------------------------------------+
|  < Lớp học  |  Lớp Python P01   [PY01]   (12 / 16 học sinh)                      |
|  [ * Học sinh ]   [ Bộ đề đã giao ]   [ Contest ]   [ Báo cáo ]                  |
|                                                                                  |
|  [ Tìm học sinh... ]  [Lọc trạng thái v]   [In phiếu A4]  [+ Tạo hàng loạt]      |
|                                                                                  |
|  +----------------------------------------------------------------------------+  |
|  | Học sinh        | Tên đăng nhập | Trạng thái | Trực tuyến | Lần vào cuối   |  |
|  |-----------------|---------------|------------|------------|----------------|  |
|  | Nguyễn Minh An  | py01_an01     | [v Hoạt động]| ● Đang chơi| Vừa xong  ⋮ |  |
|  | Trần Gia Bảo    | py01_bao02    | [x Đã khóa]  | ○ Ngoại tuyến| 2 ngày  ⋮ |  |
|  +----------------------------------------------------------------------------+  |
+----------------------------------------------------------------------------------+
```

- **Tạo hàng loạt** mở `Sheet` phải (`420px`): ô textarea dán danh sách họ tên (mỗi dòng 1 em) hoặc tải CSV; hiện bộ đếm sống `"Sẽ tạo 4 tài khoản · Tổng lớp: 16/16"`. Nếu vượt 16 → báo lỗi inline `--dtt-danger` và khóa nút xác nhận.
- Sau khi tạo thành công → hiện hộp kết quả có bảng `Họ tên | Tên đăng nhập | PIN tạm` + nút nổi bật **`In phiếu đăng nhập (A4)`** kèm lưu ý `"PIN chỉ hiển thị đầy đủ lúc tạo hoặc đặt lại"`.
- Menu `⋮` từng học sinh: `Đặt lại PIN` (dialog xác nhận → hiện PIN mới + nút in 1 phiếu), `Khóa / Mở khóa tài khoản` (dialog xác nhận nêu rõ học sinh sẽ không đăng nhập được).

### 5.5. `WEB-SETS` — Danh sách bộ đề

```text
+----------------------------------------------------------------------------------+
|  Bộ đề                                                    [+ Nhập file bộ đề]    |
|  Các bộ đề Python đã duyệt và nhập vào hệ thống (đóng băng theo phiên bản).      |
|                                                                                  |
|  [ Tìm tên bộ đề... ]                                                            |
|                                                                                  |
|  +----------------------------------------------------------------------------+  |
|  | Tên bộ đề                | Phiên bản | Yêu cầu / Câu | Ngày nhập  | Thao tác|  |
|  |--------------------------|-----------|---------------|------------|---------|  |
|  | Python cơ bản — Biến     | v1.2      | 8 YC · 24 câu | 15/12/2026 | Giao  ⋮ |  |
|  | Phép toán & biểu thức    | v1.0      | 6 YC · 18 câu | 17/12/2026 | Giao  ⋮ |  |
|  +----------------------------------------------------------------------------+  |
+----------------------------------------------------------------------------------+
```

- Nút `Giao` trên từng dòng dẫn sang `WEB-ASSIGN` (hoặc mở Sheet giao bài chọn sẵn bộ đề đó). Bộ đề không sửa trực tiếp trên web (nhập phiên bản mới qua `WEB-IMPORT`).

### 5.6. `WEB-IMPORT` — Nhập file bộ đề (Excel → JSON validate)

```text
+----------------------------------------------------------------------------------+
|  < Bộ đề  |  Nhập file bộ đề                               [Tải file mẫu .xlsx]  |
|                                                                                  |
|  +----------------------------------------------------------------------------+  |
|  |                        [import-drop.svg]                                   |  |
|  |            Kéo thả file Excel (.xlsx) vào đây hoặc [Chọn file]             |  |
|  |                  Hỗ trợ mẫu chuẩn Đảo Tri Thức (tối đa 5 MB)               |  |
|  +----------------------------------------------------------------------------+  |
|                                                                                  |
|  [Trạng thái 1: Có lỗi — Banner đỏ]                                              |
|  ! Tìm thấy 3 lỗi cần sửa trong file. Sửa trên Excel rồi tải lại.                |
|  +----------------------------------------------------------------------------+  |
|  | Sheet      | Dòng | Cột       | Mô tả lỗi                                  |  |
|  |------------|------|-----------|--------------------------------------------|  |
|  | Questions  |  12  | answer_ok | Câu chọn một phải có đúng 1 đáp án đúng    |  |
|  | Questions  |  19  | explain   | Lời giải không được để trống               |  |
|  +----------------------------------------------------------------------------+  |
|                                                                                  |
|  [Trạng thái 2: Hợp lệ — Banner xanh]                                            |
|  ✓ File hợp lệ: "Điều kiện if" · 8 yêu cầu · 24 câu · Ngưỡng đạt 6/8             |
|  (Bảng xem trước rút gọn 5 câu đầu)                    [Hủy] [Lưu bộ đề (chính)] |
+----------------------------------------------------------------------------------+
```

- Vùng kéo thả viền nét đứt `2px` `--dtt-border-strong`; khi kéo file qua đổi viền `--dtt-primary`, nền `--dtt-primary-soft`.
- Mọi lỗi chỉ rõ **Sheet · Dòng · Cột · Mô tả tiếng Việt dễ hiểu**; chỉ bật nút `Lưu bộ đề` khi `0` lỗi.

### 5.7. `WEB-ASSIGN` — Giao bộ đề cho lớp

```text
+----------------------------------------------------------------------------------+
|  Bộ đề đã giao — Lớp Python P01                             [+ Giao bộ đề mới]   |
|                                                                                  |
|  +------------------------------------------------------+  +------------------+  |
|  | Danh sách đã giao                                    |  | Sheet: Giao bài  |  |
|  |                                                      |  |                  |  |
|  | +--------------------------------------------------+ |  | Bộ đề *          |  |
|  | | Python cơ bản — Biến (v1.2)        [Đang mở]     | |  | [Chọn bộ đề   v] |  |
|  | | Hạn: 22/12/2026 21:00 · Ngưỡng 6/8 YC            | |  | Lớp áp dụng *    |  |
|  | | Tiến độ lớp: [========----] 8/12 học sinh đạt    | |  | [Lớp Python P01] |  |
|  | +--------------------------------------------------+ |  | Hạn hoàn thành * |  |
|  |                                                      |  | [25/12/2026 21h] |  |
|  | +--------------------------------------------------+ |  |                  |  |
|  | | Phép toán & biểu thức (v1.0)       [Hết hạn]     | |  | ⓘ Phiên bản v1.2 |  |
|  | | Hạn: 18/12/2026 21:00 · 11/12 học sinh đạt       | |  | sẽ được khóa cố  |  |
|  | +--------------------------------------------------+ |  | định khi giao.   |  |
|  +------------------------------------------------------+  | [Hủy] [Xác nhận] |  |
|                                                            +------------------+  |
+----------------------------------------------------------------------------------+
```

- Bấm `Xác nhận` hiện dialog nhắc ngắn `"Giao bộ đề <tên> (vX.Y) cho Lớp <tên>? Học sinh sẽ thấy nhiệm vụ ngay trên đảo."`

### 5.8. `WEB-CONTEST` — Điều hành Contest

```text
+----------------------------------------------------------------------------------+
|  Contest — Lớp Python P01                                    [+ Tạo contest]     |
|                                                                                  |
|  +----------------------------------------------------------------------------+  |
|  | Contest Tuần 4 — Ôn vòng lặp    [● Đang mở]       Đồng hồ máy chủ: 14:22   |  |
|  | Bộ đề: Vòng lặp for (v1.0) · Thời lượng: 20 phút  (Đồng bộ 3s trước)       |  |
|  |                                                                            |  |
|  |  Đang làm: 3 HS  |  Đã nộp: 9 HS  |  Chưa vào: 0 HS     [Đóng contest]     |  |
|  +----------------------------------------------------------------------------+  |
|                                                                                  |
|  Bảng xếp hạng contest (tự cập nhật mỗi 3–5 giây)              [Xuất CSV/Excel]  |
|  +----------------------------------------------------------------------------+  |
|  | Hạng   | Học sinh        | Đạt ngay | Sau sửa | Máu căn cứ | Thắng | Điểm  |  |
|  |--------|-----------------|----------|---------|------------|-------|-------|  |
|  | #1 [★] | Nguyễn Minh An  | 8/8      | 0       | 9 / 10     |  ✓    | 109   |  |
|  | #2 [★] | Lê Thu Hà       | 7/8      | 1       | 8 / 10     |  ✓    | 104   |  |
|  +----------------------------------------------------------------------------+  |
+----------------------------------------------------------------------------------+
```

- Trạng thái rõ ràng theo vòng đời server: `Nháp (Draft)` → nút **`Mở contest`** (primary, có dialog xác nhận); `Đang mở (Open)` → đồng hồ máy chủ cỡ `24px` `tabular-nums` + nút **`Đóng contest`** (danger, có dialog nêu rõ `"Học sinh đang làm sẽ được lưu đến câu cuối cùng đã nộp"`). Khi đóng → tự chốt `Đã chốt (Finalized)` và phát thưởng hạng.
- Polling lỗi: giữ nguyên bảng cũ, hiện badge vàng nhỏ `"Đang đồng bộ lại…"` cạnh đồng hồ, không xóa dữ liệu đang xem.

### 5.9. `WEB-REPORTS` — Báo cáo lớp học

```text
+----------------------------------------------------------------------------------+
|  Báo cáo — Lớp Python P01        [Chọn bộ đề / Contest v]   [Xuất CSV] [Excel]   |
|  [ * Ma trận học sinh × yêu cầu ]  [ Yêu cầu hay sai ]  [ Contest ]  [ Thưởng ]  |
|                                                                                  |
|  Chú thích: [✓ Đạt ngay]  [↻ Sau sửa]  [✕ Chưa đạt]  [— Chưa làm]               |
|                                                                                  |
|  +----------------------------------------------------------------------------+  |
|  | Học sinh (cố định) | YC1  | YC2  | YC3  | YC4  | YC5  | YC6  | Tổng đạt    |  |
|  |--------------------|------|------|------|------|------|------|-------------|  |
|  | Nguyễn Minh An     | ✓ Đạt| ✓ Đạt| ↻ Sửa| ✓ Đạt| ✓ Đạt| ✓ Đạt| 6/6 (100%)  |  |
|  | Trần Gia Bảo       | ✓ Đạt| ✕ Chưa| —   | ✓ Đạt| ↻ Sửa| ✕ Chưa| 3/6 (50%)  |  |
|  +----------------------------------------------------------------------------+  |
+----------------------------------------------------------------------------------+
```

- Chi tiết quy tắc ma trận và biểu đồ xem §8.

---

## 6. Trạng thái Rỗng, Lỗi và Loading

### 6.1. Bảng ánh xạ minh họa SVG (`web/public/illustrations/`)

| Ngữ cảnh | File SVG | Tiêu đề mẫu | Hành động chính |
| --- | --- | --- | --- |
| Đăng nhập | `login-hero.svg` | *Đảo Tri Thức — Không gian Giáo viên* | Form đăng nhập |
| Chưa có lớp (`WEB-HOME`, `WEB-CLASSES`) | `empty-classes.svg` | *"Chưa có lớp học nào"* | `+ Tạo lớp đầu tiên` |
| Lớp chưa có học sinh (`WEB-CLASS-STUDENTS`) | `empty-students.svg` | *"Lớp chưa có học sinh"* | `+ Tạo tài khoản hàng loạt` |
| Chưa có bộ đề (`WEB-SETS`) | `empty-sets.svg` | *"Chưa có bộ đề nào"* | `+ Nhập file bộ đề` |
| Chưa có contest (`WEB-CONTEST`) | `empty-contest.svg` | *"Chưa có contest nào cho lớp này"* | `+ Tạo contest` |
| Chưa có dữ liệu báo cáo (`WEB-REPORTS`) | `empty-report.svg` | *"Chưa có lượt làm bài nào"* | `Xem bộ đề đã giao` |
| Vùng kéo thả file (`WEB-IMPORT`) | `import-drop.svg` | *"Kéo thả file Excel (.xlsx) vào đây"* | `Chọn file từ máy` |
| Lỗi tải dữ liệu / mất mạng | `error.svg` | *"Không tải được dữ liệu"* | `Thử lại` |

### 6.2. Quy tắc hiển thị từng trạng thái

- **Rỗng (Empty)**: khung căn giữa (`py-12 px-6`), ảnh minh họa rộng `160–200px` (`h-auto`), tiêu đề `16px/600`, mô tả 1 câu màu `--dtt-text-muted` (`max-w-md`), tối đa 1 nút chính.
- **Loading**: dùng **skeleton** khớp hình dáng thật (4 khối stat-card, 5 dòng bảng bo góc, chiều cao đúng dòng thật) với hiệu ứng `animate-pulse` màu `#E9ECF4`; không xoay spinner lớn che trắng cả màn hình. Tắt pulse khi `prefers-reduced-motion`.
- **Pending hành động ghi**: khóa nút bấm, hiện spinner `16px` bên trái nhãn (`"Đang lưu…"`, `"Đang tạo tài khoản…"`). Nếu kéo dài > 8 giây, hiện dòng nhắc nhỏ `"Mạng hơi chậm, vui lòng chờ thêm chút…"`.
- **Lỗi (Error)**:
  - Lỗi tải toàn trang/bảng: card giữa màn kèm `error.svg`, mô tả dễ hiểu (không lộ stack trace / mã lỗi thô), nút `Thử lại`.
  - Lỗi form / hành động ghi: banner đầu form nền `--dtt-danger-bg`, viền `--dtt-danger-border`, icon cảnh báo + chữ `--dtt-danger`; lỗi từng trường hiện ngay dưới ô input.
  - Mất kết nối khi đang polling (`WEB-CONTEST`): giữ nguyên dữ liệu cũ trên màn hình, hiện chip cảnh báo `"Mất kết nối — đang thử lại…"` ở góc phải trên.

---

## 7. Mẫu phiếu đăng nhập in A4 (8 phiếu / trang)

Dùng ở màn `WEB-CLASS-STUDENTS` khi giáo viên bấm **`In phiếu đăng nhập (A4)`** sau khi tạo tài khoản hàng loạt hoặc in lại cho lớp.

### 7.1. Thông số khổ giấy và lưới cắt

- Khổ giấy: **A4 dọc (`210mm × 297mm`)**, lề trang `@page { size: A4 portrait; margin: 10mm; }` → vùng in thực tế **`190mm × 277mm`**.
- Lưới: **2 cột × 4 hàng = 8 phiếu/trang**, khoảng hở `4mm` (`gap: 4mm`).
- Kích thước mỗi phiếu: **`93mm × 66mm`** (vừa tay học sinh THCS kẹp vào vở hoặc dán góc bàn, không tràn trang 2).
- Viền cắt: `1px dashed #94A3B8` (màu xám trung tính, in trắng đen vẫn rõ nét); biểu tượng kéo nhỏ `✂` ở góc trên trái mỗi phiếu.
- Khi lớp có 16 học sinh → tự ngắt trang sạch thành đúng **2 trang A4** (`break-inside: avoid` trên từng phiếu).

### 7.2. Bố cục một phiếu (`93mm × 66mm`)

```text
✂ - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
|  [logo-mark 20px]  ĐẢO TRI THỨC                Lớp Python P01    |
|  --------------------------------------------------------------  |
|  Học sinh:  Nguyễn Minh An                     Mã lớp: PY01      |
|                                                                  |
|  +----------------------------+  +----------------------------+  |
|  | Tên đăng nhập              |  | Mã PIN                     |  |
|  | py01_an01                  |  | 482917                     |  |
|  +----------------------------+  +----------------------------+  |
|                                                                  |
|  Mở game Đảo Tri Thức trên máy tính và nhập đúng 2 ô trên.       |
|  Giữ kín mã PIN — quên PIN báo thầy/cô để cấp lại.               |
- - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
```

### 7.3. Quy tắc trình bày & CSS `@media print`

- **Ưu tiên in trắng đen tiết kiệm mực**: nền phiếu luôn trắng (`#FFFFFF`), chữ đen đậm (`#111827`), không phủ nền màu lớn; chỉ dùng viền mảnh `1px solid #CBD2E1` cho 2 ô `Tên đăng nhập` và `Mã PIN`.
- `Tên đăng nhập` và `Mã PIN` bắt buộc dùng **`JetBrains Mono`, cỡ `14pt`, weight `700`, `letter-spacing: 0.06em`** để học sinh không nhầm `0`/`O`, `1`/`I`/`l`.
- Ẩn toàn bộ sidebar, topbar, nút bấm và toast bằng `@media print { .no-print { display: none !important; } }`.

```css
@page {
  size: A4 portrait;
  margin: 10mm;
}
@media print {
  body { background: #FFFFFF !important; }
  .print-sheet {
    display: grid;
    grid-template-columns: repeat(2, 93mm);
    grid-auto-rows: 66mm;
    gap: 4mm;
  }
  .login-slip {
    border: 1px dashed #94A3B8;
    border-radius: 3mm;
    padding: 4mm 5mm;
    break-inside: avoid;
    page-break-inside: avoid;
  }
}
```

---

## 8. Quy tắc bảng dữ liệu & biểu đồ báo cáo

### 8.1. Bảng dữ liệu chuẩn

- **Khung**: thẻ trắng bo `12px`, viền `1px solid --dtt-border`, bóng `--dtt-shadow-sm`, `overflow-x-auto` khi hẹp.
- **Header**: nền `--dtt-surface-subtle`, chữ `12px` `font-semibold` màu `--dtt-text-muted`, chiều cao `40px`, `position: sticky; top: 0` với bảng dài.
- **Dòng dữ liệu**: chiều cao tối thiểu `48px` (dễ bấm), đường kẻ ngang `1px solid --dtt-border`, hover nền `#F8FAFC`.
- **Căn lề**: chữ căn trái; số liệu, ngày giờ, tỉ lệ phần trăm **căn phải** + `tabular-nums`; chip trạng thái căn trái hoặc giữa nhất quán; cột thao tác căn phải.
- **Chip trạng thái**: bo tròn `rounded-full`, padding `2px 10px`, cỡ `12px/600`, luôn có **icon 14px + chữ** (không chỉ chấm tròn không nhãn).

### 8.2. Ma trận Học sinh × Yêu cầu (`WEB-REPORTS`)

Mỗi hàng là 1 học sinh (cột tên học sinh `sticky left-0` nền trắng + bóng mép phải khi cuộn ngang), mỗi cột là 1 yêu cầu (`YC1`, `YC2`… có tooltip hiện đầy đủ tên yêu cầu).

| Mức kết quả | Ký hiệu + chữ ngắn | Màu chữ / icon | Nền ô | Viền ô | Ý nghĩa & tooltip |
| --- | --- | --- | --- | --- | --- |
| **Đạt ngay** | `✓ Đạt` | `#15803D` (`--dtt-success`) | `#E7F7EE` (`--dtt-success-bg`) | `#A7E3BF` | Trả lời đúng ngay lần đầu |
| **Đạt sau sửa** | `↻ Sửa` | `#B45309` (`--dtt-warning`) | `#FEF3E2` (`--dtt-warning-bg`) | `#F6CE8B` | Sai câu đầu, đúng ở câu tương đương |
| **Chưa đạt** | `✕ Chưa` | `#B91C1C` (`--dtt-danger`) | `#FDECEC` (`--dtt-danger-bg`) | `#F7B4B4` | Sai cả câu chính và câu tương đương |
| **Chưa làm** | `—` | `#64748B` (`--dtt-text-muted`) | `#F1F3F8` (`--dtt-surface-subtle`) | `#E2E8F0` | Học sinh chưa nộp câu của yêu cầu này |

- **Khả năng tiếp cận**: độ tương phản chữ/nền mọi ô đều **≥ 4.5:1**; phân biệt rõ bằng **cả hình dáng icon (`✓`, `↻`, `✕`, `—`), nhãn chữ ngắn và màu nền** nên giáo viên mù màu hoặc in đen trắng vẫn đọc chính xác.
- **Kích thước ô**: tối thiểu `64px × 36px`, bo `6px` (`--dtt-radius-sm`), khoảng cách `4px`. Cột cuối `Tổng đạt` hiện dạng `6/8 (75%)` bằng `tabular-nums`.

### 8.3. Biểu đồ & bảng báo cáo bổ trợ

1. **Top yêu cầu hay sai nhất**: biểu đồ thanh ngang (horizontal bar chart) sắp giảm dần theo `% học sinh chưa đạt hoặc phải sửa`.
   - Thanh nền `#EEF1F7`, phần lỗi xếp chồng 2 đoạn rõ ràng: `Chưa đạt` (`#DC2626`) + `Đạt sau sửa` (`#F59E0B`), nhãn số đặt cuối thanh (`"5/12 HS · 42%"`, `tabular-nums`).
   - Không dùng biểu đồ tròn nhiều lát hay biểu đồ 3D.
2. **Bảng xếp hạng Contest**:
   - Top 3 gắn huy hiệu màu + **chữ bắt buộc**: `Hạng 1` (vàng `#E8B84A` trên `#FFF6E0`), `Hạng 2` (bạc `#64748B` trên `#F1F5F9`), `Hạng 3` (đồng `#B45309` trên `#FEF3E2`).
   - Hiển thị rõ dòng công thức ngay dưới tiêu đề bảng: `"Điểm = 10 × đạt ngay + 6 × đạt sau sửa + máu căn cứ (0–10) + 20 nếu thắng"`.
3. **Thưởng đã phát**: bảng liệt kê theo học sinh gồm `Tổng vật liệu đã nhận` (icon khối gạch ấm + số `tabular-nums`), `Huy hiệu contest` (chip liệt kê), `Nguồn thưởng` (nhiệm vụ / contest / luyện tập) và nút `Xuất CSV / Excel` đồng bộ ở góc trên phải mỗi tab báo cáo.

---

## 9. Danh mục tài nguyên thương hiệu & minh họa

| Đường dẫn | Kích thước chuẩn (`viewBox`) | Dùng tại |
| --- | --- | --- |
| `web/public/brand/logo.svg` | `0 0 220 44` | Sidebar mở rộng, trang đăng nhập |
| `web/public/brand/logo-mark.svg` | `0 0 64 64` | Sidebar thu gọn (`72px`), góc phiếu in A4 |
| `web/public/brand/favicon.svg` | `0 0 32 32` | Tab trình duyệt (`<link rel="icon">`) |
| `web/public/illustrations/login-hero.svg` | `0 0 420 320` | Cột minh họa `WEB-LOGIN` |
| `web/public/illustrations/empty-classes.svg` | `0 0 240 180` | Trạng thái rỗng `WEB-HOME`, `WEB-CLASSES` |
| `web/public/illustrations/empty-students.svg` | `0 0 240 180` | Trạng thái rỗng `WEB-CLASS-STUDENTS` |
| `web/public/illustrations/empty-sets.svg` | `0 0 240 180` | Trạng thái rỗng `WEB-SETS` |
| `web/public/illustrations/empty-report.svg` | `0 0 240 180` | Trạng thái rỗng `WEB-REPORTS` |
| `web/public/illustrations/empty-contest.svg` | `0 0 240 180` | Trạng thái rỗng `WEB-CONTEST` |
| `web/public/illustrations/error.svg` | `0 0 240 180` | Lỗi tải dữ liệu / mất mạng |
| `web/public/illustrations/import-drop.svg` | `0 0 240 160` | Vùng kéo thả Excel `WEB-IMPORT` |
