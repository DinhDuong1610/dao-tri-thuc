# Hướng dẫn soạn bộ đề cho giáo viên

Tài liệu này dành cho giáo viên soạn câu hỏi Python cho game Đảo Tri Thức. Bạn không cần biết lập trình JSON: soạn trong Excel, lưu CSV, chạy một lệnh để đổi sang file bộ đề và kiểm lỗi.

## 1. Bộ đề gồm những gì

- **Bộ đề**: một chủ đề (ví dụ "Danh sách trong Python"), gồm nhiều **yêu cầu kiến thức**.
- **Yêu cầu kiến thức**: một ý nhỏ cần nắm (ví dụ "chỉ số bắt đầu từ 0"). Game đếm kết quả học theo yêu cầu, không theo câu.
- Mỗi yêu cầu có **đúng 1 câu gốc** và **ít nhất 2 câu biến thể** (cùng kiến thức, khác số liệu). Học sinh làm câu gốc trước; sai thì xem lời giải rồi làm một biến thể. Luyện tập lại dùng các biến thể, nên càng nhiều biến thể càng tốt.
- Các yêu cầu chia thành **đợt** (trước mỗi đợt quái, học sinh làm một nhóm yêu cầu). Bộ mẫu: 8 yêu cầu, đợt 3/3/2, cần đạt 6.
- Học sinh **qua bộ đề** khi số yêu cầu đạt ≥ ngưỡng đạt và đạt mọi yêu cầu bắt buộc.

Ví dụ có sẵn: `examples/sets/demo-python-operators.json` (toán tử) và `examples/sets/demo-python-lists.json` (danh sách, nguồn là `examples/sets/demo-python-lists.csv`).

## 2. Ba dạng câu

| Dạng | Ghi ở cột `dang_cau` | Đáp án ghi ở cột `dap_an` | Cách chấm |
| --- | --- | --- | --- |
| Chọn một đáp án | `chọn` | chữ `a`, `b`, `c` hoặc `d` | Đúng khi chọn đúng lựa chọn. Cần 2–4 lựa chọn, không trùng chữ, chỉ một đáp án đúng. |
| Đúng/Sai | `đúng sai` | `Đúng` hoặc `Sai` | So đúng/sai. |
| Trả lời ngắn | `ngắn` | các đáp án chấp nhận, cách nhau bằng dấu `\|` | Bỏ khoảng trắng hai đầu, rồi so **nguyên chuỗi** với một đáp án chấp nhận. Phân biệt hoa/thường và khoảng trắng giữa chữ, trừ khi bật cờ bên dưới. |

Trả lời ngắn — mẹo:
- Liệt kê mọi cách viết đúng: `[1, 2, 5] | [1,2,5]`. Nếu đáp án có chứa dấu `|` thì viết `\|`.
- Cột `bo_qua_hoa_thuong` = `có`: không phân biệt chữ hoa/thường (chỉ dùng khi hoa/thường không quan trọng; Python thì `True` khác `true`).
- Cột `gop_khoang_trang` = `có`: nhiều khoảng trắng liền nhau tính như một.
- Không chấm bằng AI, không chạy code học sinh gõ: chỉ so chuỗi, nên đáp án phải đầy đủ.

## 3. Các cột của bảng tính

Mẫu: `examples/template/question-set-template.csv` (mở bằng Excel). **Một dòng = một câu.**

| Cột | Bắt buộc | Ý nghĩa |
| --- | --- | --- |
| `ma_yeu_cau` | dòng đầu của yêu cầu | Mã yêu cầu, viết liền không dấu, ví dụ `r01-index`. Các câu cùng yêu cầu phải nằm liền nhau; dòng sau được để trống (tự lấy yêu cầu phía trên). |
| `ten_yeu_cau` | dòng đầu của yêu cầu | Tên kiến thức hiển thị cho học sinh. |
| `dot` | dòng đầu của yêu cầu | Số đợt: 1, 2, 3… |
| `thu_tu` | dòng đầu của yêu cầu | Thứ tự yêu cầu trong cả bộ: 1, 2, 3… liên tục, không trùng. |
| `ma_cau` | có | Mã câu, không trùng trong cả bộ, ví dụ `q01`, `q01v1`. |
| `vai_tro` | có | `gốc` hoặc `biến thể`. |
| `dang_cau` | có | `chọn`, `đúng sai` hoặc `ngắn` (mục 2). |
| `de_bai` | có | Câu hỏi, ví dụ "Lệnh sau in ra giá trị nào?". |
| `ma_python` | không | Đoạn code hiển thị kèm đề. Xuống dòng trong ô bằng **Alt+Enter**; thụt lề bằng 4 dấu cách. |
| `lua_chon_a` … `lua_chon_d` | câu `chọn` | Nội dung lựa chọn; bỏ trống `c`, `d` nếu chỉ có 2–3 lựa chọn. |
| `dap_an` | có | Xem mục 2. |
| `hien_thi_dap_an` | không | Cách hiện đáp án đúng khi học sinh làm sai (thường dùng cho câu ngắn có nhiều đáp án). |
| `loi_giai` | có | Lời giải ngắn, hiện khi học sinh làm sai. Không được để trống. |
| `bo_qua_hoa_thuong`, `gop_khoang_trang` | không | Chỉ cho câu `ngắn`: để trống hoặc ghi `có`. |

Có thể thêm cột ghi chú riêng tên bắt đầu bằng `ghi_chu` (ví dụ `ghi_chu_gv`); công cụ bỏ qua cột này. Cột tên khác sẽ bị báo lỗi.

Thông tin chung của bộ đề không nằm trong bảng mà ghi trong lệnh chuyển (mục 5):

| Tham số lệnh | Trường trong file | Ý nghĩa |
| --- | --- | --- |
| `--code` | `code` | Mã bộ đề, ví dụ `py-lists`. |
| `--reward-scope-id` | `rewardScopeId` | Khóa thưởng lần đầu; mặc định bằng mã bộ đề. Giữ nguyên khi ra phiên bản mới để học sinh không nhận thưởng hai lần. |
| `--title` | `title` | Tên bộ đề. |
| `--grade` | `grade` | Khối lớp (số ≥ 1). |
| `--version` | `version` | Phiên bản, mặc định 1; tăng khi sửa bộ đã dùng. |
| `--pass-threshold` | `passThreshold` | Số yêu cầu cần đạt, từ 1 đến số yêu cầu. |
| `--mandatory` | `mandatoryRequirementCodes` | Mã yêu cầu bắt buộc, cách nhau bằng dấu phẩy; mặc định không có. |
| `--status` | `status` | `draft` (nháp, mặc định), `synthetic` (dữ liệu mẫu), `approved` (đã duyệt). |
| `--approved-by`, `--approved-at` | `approval` | Người duyệt và ngày duyệt `YYYY-MM-DD`; bắt buộc khi `approved`. |

Tự sinh: `schemaVersion` = 1, `subject` = `python`, `waveGroupSizes` (đếm số yêu cầu mỗi đợt), `trimEdges` = true cho câu ngắn. Chỉ bộ đề `approved` mới nhập được vào hệ thống; trạng thái này do PM ghi khi duyệt.

## 4. Soạn 5 câu — từng bước

File làm sẵn để đối chiếu: `examples/template/vi-du-5-cau.csv` (1 yêu cầu "Độ dài danh sách", 1 câu gốc + 4 biến thể).

1. Sao chép `examples/template/question-set-template.csv` thành file mới, ví dụ `bai-len.csv`, mở bằng Excel. Xóa 3 dòng ví dụ, giữ dòng tiêu đề.
2. Dòng 2 — câu gốc: `ma_yeu_cau` = `r01-len`, `ten_yeu_cau` = `Độ dài danh sách`, `dot` = 1, `thu_tu` = 1, `ma_cau` = `q01`, `vai_tro` = `gốc`, `dang_cau` = `ngắn`, `de_bai` = `Lệnh sau in ra giá trị nào?`, `ma_python` = `a = [4, 8, 15]` (Alt+Enter) `print(len(a))`, `dap_an` = `3`, `loi_giai` = `len(a) đếm số phần tử…`.
3. Dòng 3 — biến thể chọn: để trống 4 cột yêu cầu; `ma_cau` = `q01v1`, `vai_tro` = `biến thể`, `dang_cau` = `chọn`, code `b = [1, 2, 3, 4, 5]` / `print(len(b))`, lựa chọn a=`4`, b=`5`, c=`6`, `dap_an` = `b`.
4. Dòng 4 — biến thể đúng/sai: `q01v2`, `đúng sai`, đề "Lệnh sau in ra 0. Đúng hay sai?", code `c = []` / `print(len(c))`, `dap_an` = `Đúng`.
5. Dòng 5, 6 — thêm 2 biến thể nữa (`q01v3` dạng `ngắn`, `q01v4` dạng `đúng sai` với đáp án `Sai`).
6. **Tự chạy thử từng đoạn code** trong Python để chắc đáp án đúng.
7. Lưu: File → Save As → kiểu **CSV UTF-8 (Comma delimited) (*.csv)**. Không chọn "CSV (Comma delimited)" thường — chữ có dấu sẽ hỏng.
8. Chạy lệnh chuyển và kiểm (mục 5) với `--pass-threshold 1`. Thấy `Bộ đề hợp lệ.` là xong; gửi file JSON cho PM duyệt.

## 5. Lệnh chuyển và kiểm

Cần Python 3 (không cần cài thêm gói). Chạy ở thư mục gốc dự án:

```bash
python tools/content/csv_to_set.py bai-len.csv --out bai-len.json --code py-len --title "Độ dài danh sách" --grade 8 --pass-threshold 1
```

Lệnh ghi file JSON rồi tự kiểm. Mã thoát: `0` hợp lệ, `1` đã ghi nhưng còn lỗi nội dung, `2` lỗi bảng tính (không ghi file).

Kiểm lại một file JSON bất kỳ (ví dụ sau khi sửa tay):

```bash
python tools/content/validate.py content/examples/sets/demo-python-lists.json
python tools/content/validate.py bai-len.json --json   # kết quả dạng JSON cho máy đọc
```

## 6. Lỗi thường gặp và cách sửa

Lỗi bảng tính (mã thoát 2) ghi rõ dòng và cột, ví dụ `Dòng 4, cột vai_tro: dùng 'gốc' hoặc 'biến thể'.` Lỗi nội dung có dạng `đường_dẫn (dòng N): MÃ_LỖI: mô tả`:

| Mã lỗi | Nghĩa | Cách sửa |
| --- | --- | --- |
| `SCHEMA` | Thiếu trường bắt buộc, sai kiểu, trường lạ | Kiểm cột bắt buộc và tham số lệnh; số phải là số nguyên. |
| `NOT_NFC` | Chữ có khoảng trắng đầu/cuối hoặc dấu tiếng Việt gõ kiểu tổ hợp | Xóa khoảng trắng thừa; gõ lại bằng Unicode dựng sẵn (Unikey: bảng mã Unicode). Công cụ chuyển tự chuẩn hóa khi đi từ CSV. |
| `DUPLICATE_CODE` | Trùng mã yêu cầu hoặc mã câu | Đổi mã cho khác nhau. |
| `ORIGINAL_COUNT` | Yêu cầu không có hoặc có hơn 1 câu gốc | Mỗi yêu cầu đúng một dòng `gốc`. |
| `TOO_FEW_VARIANTS` | Yêu cầu có dưới 2 biến thể | Thêm biến thể. |
| `OPTION_COUNT` | Câu chọn có ít hơn 2 hoặc nhiều hơn 4 lựa chọn | Điền 2–4 ô `lua_chon_*`. |
| `OPTION_ID` | Mã lựa chọn sai | Chỉ dùng cột `lua_chon_a` … `lua_chon_d`. |
| `CORRECT_OPTION` | `dap_an` không trỏ tới lựa chọn có nội dung | Ví dụ ghi `c` mà ô `lua_chon_c` trống. |
| `DUPLICATE_OPTION_TEXT` | Hai lựa chọn giống nhau | Sửa cho khác nhau. |
| `EMPTY_ACCEPTED` | Câu ngắn có đáp án rỗng (ví dụ `5 \|` thừa dấu `\|`) | Bỏ dấu `\|` thừa. |
| `EMPTY_EXPLANATION` | Lời giải trống | Điền `loi_giai`. |
| `WAVE_GROUP_SIZE` | (Chỉ gặp khi sửa tay JSON) `waveGroupSizes` không khớp số yêu cầu mỗi đợt | Đếm lại. Đi từ CSV thì công cụ tự đếm, và báo lỗi bảng tính nếu cột `dot` bỏ cách (có 1 và 3, thiếu 2). |
| `ORDER` | `thu_tu` trùng hoặc không liên tục từ 1 | Đánh lại 1, 2, 3… |
| `THRESHOLD_RANGE` | Ngưỡng đạt < 1 hoặc lớn hơn số yêu cầu | Sửa `--pass-threshold`. |
| `MANDATORY_UNKNOWN` | Mã yêu cầu bắt buộc không có trong bảng | Sửa `--mandatory`. |
| `APPROVAL_MISSING` | Trạng thái `approved` nhưng thiếu người/ngày duyệt | Thêm `--approved-by` và `--approved-at`, hoặc để `draft`. |

## 7. Lưu ý

- Không ghi tên, lớp hay thông tin thật của học sinh vào đề.
- Đáp án trả lời ngắn phải giống hệt cái Python in ra (ví dụ `8 / 2` in `4.0`, không phải `4`).
- Bộ đề đã giao cho lớp không sửa tại chỗ: sửa xong tăng `--version`, giữ `--code` và `--reward-scope-id`.
