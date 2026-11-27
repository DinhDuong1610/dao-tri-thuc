---
name: dtt-unity-client
description: Unity client của Đảo Tri Thức — composition root, điều hướng màn, controller UI Toolkit gắn với UXML của GM-1, Supabase client, hiển thị sim, mất mạng/khôi phục, PlayMode test, build Windows. Dùng cho lane CX-3.
---

# Unity client (CX-3)

## Đọc trước
`docs/tech/ARCHITECTURE.md`, `docs/tech/CONVENTIONS.md` (Unity), `docs/ux/UX_SPEC.md` (màn + trạng thái), `docs/ux/UI_STYLE_GUIDE.md` mục **Hợp đồng UI**.

## Nơi viết
- `unity/Assets/_Project/Scripts/Presentation/**`, `.../Infrastructure/**`, `unity/Assets/_Project/Tests/**`, scene được ghi trong task (mỗi scene một chủ).
- Không sửa UXML/USS của GM-1 trừ khi task cho phép; cần thêm phần tử → ghi vào báo cáo để GM-1 cập nhật hợp đồng.

## Quy tắc
- Presentation chỉ gọi Application use case; không gọi Supabase trực tiếp từ MonoBehaviour.
- Controller UI: `Q<T>("ten-phan-tu")` theo hợp đồng; thiếu phần tử → log lỗi rõ tên, không NullReference.
- Trạng thái chờ server: khóa nút, hiện "Đang lưu…"; chỉ hiện thành công sau phản hồi server.
- Mất mạng: trạng thái `Reconnecting`, khóa ghi, nối lại thì tải lại trạng thái từ server.
- Trận: view nội suy từ sim Domain; không tự quyết thắng/thua ở view.
- Không mock trong Release build (`#if DEVELOPMENT_BUILD || UNITY_EDITOR`).
- Khu vực lớp: polling 3–5 s (P-19), dừng khi màn không hiển thị.
- Nhãn trên đảo/công trình: phần tử UI Toolkit screen-space, đặt mỗi `LateUpdate` bằng `RuntimePanelUtils.CameraTransformWorldToPanel`, ẩn khi ngoài màn hình/sau camera (Unity 6.0 không có UI world-space).
- Click đặt quân/xây: kiểm `panel.Pick(pos)` trước raycast 3D để không click xuyên UI.
- Static/event reset trong `[RuntimeInitializeOnLoadMethod(SubsystemRegistration)]` (domain reload tắt).
- File mới dưới `unity/Assets` tạo ngoài Editor → `python tools/unity/gen-meta.py <path>`.
- Unity batchmode/MCP **không** chạy được trong sandbox Codex: viết test, ghi lệnh trong báo cáo; CL-2 chạy và dán kết quả. Build dùng **Mono**.

## Kiểm tra
```powershell
tools/unity/run-tests.ps1 -ProjectPath <worktree>/unity -Platform EditMode
tools/unity/run-tests.ps1 -ProjectPath <worktree>/unity -Platform PlayMode
```
Ảnh màn: `tools/unity/capture.ps1` (CL-2 chạy lại khi review) — task UI: 5 độ phân giải theo DoD mục UI.
Build: `tools/build/build-windows.ps1 -Config Development|Release` (tạo ở T-410).

## Đĩa
Worktree Unity tốn vài GB `Library/`. Xong task, CL-2 xóa worktree. Không tạo bản sao project khác.
