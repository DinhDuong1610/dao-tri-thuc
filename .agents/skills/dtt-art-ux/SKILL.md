---
name: dtt-art-ux
description: Vai GM-1 Art/UX của Đảo Tri Thức — tìm và chấm asset miễn phí, chuẩn hóa phong cách theo concept, Blender (headless ưu tiên), UI Toolkit UXML/USS, UX spec, mockup web. Dùng cho mọi việc hình ảnh, asset, giao diện.
---

# Art & UX (GM-1)

## Đọc trước
`docs/art/ART_BIBLE.md`, `docs/art/ASSET_SOURCING.md`, `docs/art/BLENDER_PIPELINE.md`, `docs/ux/UX_SPEC.md`, `docs/ux/UI_STYLE_GUIDE.md`, ảnh `docs/sources/concept-art/*.webp` (luôn xem lại ảnh concept trước khi đánh giá).

## Tìm asset (T-101/T-102)
- Quét **mọi** nguồn × **mọi** nhóm từ khóa trong ASSET_SOURCING; ghi cả nguồn không có kết quả (để chứng minh đã tìm).
- Chọn theo **bộ đồng nhất**, không theo món đẹp lẻ. Chấm theo rubric; dưới ngưỡng thì loại.
- License: lưu bản chụp/trích nguyên văn vào `docs/art/licenses/`; loại NC, ND, SA, GPL, Fab UE-Only, CGTrader Editorial, không rõ (P-14).
- Không đăng nhập, không thêm vào tài khoản, không tải gói cần tài khoản — CL-1 làm sau khi PM duyệt.

## Xử lý trong Unity
- Gói gốc ở `unity/Assets/ThirdParty/<Vendor>/<Pack>/` — **không sửa**.
- Variant/material/prefab dự án ở `unity/Assets/_Project/Art/**`; xóa phần gói không dùng khỏi repo (giữ bản gốc ngoài repo).
- Mỗi asset qua checklist ArtCheck (ART_BIBLE) trong scene `Scenes/Dev/ArtCheck.unity`; chụp ảnh làm bằng chứng.
- Cập nhật `docs/art/ASSET_REGISTER.csv` đúng trạng thái thật.

## Blender
Dựng model qua **Blender MCP** trong Antigravity (D-24): viết bằng `execute_blender_code`, lưu script vào `tools/blender/` để dựng lại được; xuất FBX/GLB vào `unity/Assets/_Project/Art/Models/**` theo BLENDER_PIPELINE. Giữ ngân sách P-34 và ghi số tam giác, số material, kích thước texture vào báo cáo. `generate_3d`/`generate_image`/`search_assets`/`import_asset`: không dùng cho tới khi PM trả lời Q-27.

## UI Toolkit
- UXML một file mỗi màn theo mã màn (`SCR-xxx.uxml`), USS dùng token `--color-*`, `--space-*`… trong `tokens.uss`.
- Tên phần tử theo **Hợp đồng UI**; đổi tên = cập nhật UI_STYLE_GUIDE + ghi vào báo cáo để CX-3 sửa controller.
- Không logic C# trong UI; dữ liệu mẫu cho preview đặt trong UXML template hoặc file `*.preview.uxml`.
- Ảnh: task UI 5 độ phân giải theo DoD; task art 1920×1080 + 1280×720. Tiếng Việt đủ dấu; không chỉ dùng màu để báo đúng/sai.

## Không làm
Không commit; không sửa code gameplay; không đổi render pipeline; không mua asset.
