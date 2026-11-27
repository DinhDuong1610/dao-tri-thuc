---
name: dtt-asset-acquisition
description: CL-1 thêm asset miễn phí vào tài khoản PM (Unity Asset Store, Fab, Mixamo) và tải từ itch.io/Sketchfab/nguồn khác bằng trình duyệt đã đăng nhập, chỉ theo file đợt PM đã duyệt; lưu license, nhập vào Unity an toàn, cập nhật sổ asset.
---

# Thu thập asset bằng tài khoản PM (CL-1)

Quy trình đầy đủ và quy tắc license: `docs/art/ASSET_SOURCING.md`. Skill này là phần thao tác.

## Điều kiện trước
- Có `docs/art/shortlists/BATCH-xx.md` (GM-1 lập, CL-1 soát): mỗi dòng có `asset-id`, tên gói, URL chính chủ, giá **$0**, license, dung lượng, file `.cs/.dll` dự kiến (nếu biết), lý do.
- PM đã trả lời trong chat đúng mẫu: **"Duyệt BATCH-xx: <danh sách tên gói>. Đồng ý chấp nhận EULA và tải về."** Chỉ thao tác đúng các dòng đó.
- Đĩa đủ chỗ; cache Asset Store/UPM không nằm trên C: (T-001).

## Unity Asset Store / Fab
1. Mở trang gói bằng trình duyệt đã đăng nhập tài khoản PM (Claude in Chrome của PM; hoặc trình duyệt tích hợp nếu PM đã đăng nhập ở đó).
2. Kiểm lại: giá $0 (không phải giảm giá tạm sẽ thu phí), license (Asset Store: Standard EULA; Fab: Standard License, **loại "UE-Only"**), tương thích Unity 6.
3. "Add to My Assets" (Fab: "Add to My Library"). Hộp điều khoản: chấp nhận (nằm trong phê duyệt đợt). **Gặp bước thanh toán/nhập thẻ → dừng, báo PM.**
4. Nhập vào Unity Editor tích hợp (đăng nhập tài khoản PM): Package Manager → My Assets → Download → Import. Trong hộp Import **bỏ tick**: `ProjectSettings/`, `*.dll`, thư mục `Editor/` và script mẫu không cần, demo scene. Ghi các file `.cs/.dll` còn lại vào báo cáo đợt.
5. Chụp trang gói (tên, giá, license, ngày) → `docs/art/licenses/<asset-id>.png`, trích license → `docs/art/licenses/<asset-id>.md`.

## itch.io / Sketchfab / OpenGameArt / khác
1. Chỉ gói Free hoặc "Name your price" tải được với $0, license cho phép dùng thương mại (P-14: loại NC, ND, SA, GPL, "chỉ giáo dục/cá nhân").
2. itch.io: "Download" → "No thanks, just take me to the downloads". Lưu vào `D:/IT/TRAINING/UNITY/dtt-asset-sources/<asset-id>/`.
3. Chỉ nhận zip/unitypackage/fbx/glb/obj/png/wav/ogg/ttf/otf. **Không chạy** file .exe/.msi/.bat/script trong gói. Gói `.unitypackage` lạ: nhập thử vào project nháp trước, xem có `.cs/.dll` không.
4. Lưu license (trang + file LICENSE) như trên.

## Mixamo (animation)
Cần tài khoản Adobe của PM — chỉ CL-1, chỉ khi có trong đợt duyệt. Tải FBX "Without Skin" cho clip, lưu vào `dtt-asset-sources/<asset-id>/`. Được dùng trong game, không phân phối lại file thô.

## Sau khi thu thập
- `docs/art/ASSET_REGISTER.csv`: `status=acquired` → `imported` khi đã nhập.
- Giao GM-1 task chuẩn hóa (T-106…).

## Không bao giờ
Mua; nhập thẻ/thông tin thanh toán; nhập mật khẩu hay đăng nhập thay PM; tạo tài khoản mới; cấp quyền OAuth mới; tải từ mirror/reupload không chính chủ; thao tác ngoài danh sách đợt đã duyệt.
