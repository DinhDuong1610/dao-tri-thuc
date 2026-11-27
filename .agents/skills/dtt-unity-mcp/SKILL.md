---
name: dtt-unity-mcp
description: Điều khiển Unity Editor của Đảo Tri Thức qua MCP for Unity (com.coplaydev.unity-mcp) — kiểm trạng thái Editor, đọc Console, chụp Game view, chạy test, thao tác scene/prefab an toàn. Dùng cho CL-2, CX-3, GM-1 khi cần Editor đang mở.
---

# Unity qua MCP

Hướng dẫn chung đầy đủ của gói: skill `unity-mcp-orchestrator` (Codex: `~/.codex/skills/unity-mcp-skill/`). File này chỉ ghi quy tắc riêng của dự án.

## Trước khi thao tác
1. Đọc tài nguyên trạng thái Editor; xác nhận **đúng instance** (đường dẫn project là worktree của bạn, không phải checkout tích hợp nếu bạn không phải CL-2).
2. Đang compile / import → đợi xong. Đọc Console, ghi lại lỗi có sẵn trước khi sửa.

## Khi thao tác
- Chỉ sửa scene/prefab ghi trong task. Lưu chủ động (save scene/prefab).
- Di chuyển/đổi tên asset bằng lệnh của Editor (giữ `.meta`).
- Không sửa `Assets/ThirdParty/**`.
- Sau mỗi thay đổi script: đợi compile, đọc Console.

## Bằng chứng
- Chụp Game view (task UI: 5 độ phân giải theo DoD; task art: 1920×1080 + 1280×720); lưu `docs/ai/reports/T-xxx/`.
- Không khẳng định "đã chạy" nếu chỉ đọc file.

## Đã biết từ dự án cũ
- Chụp ảnh qua MCP khi đang Play từng gây cảnh báo PlayerLoop của gói → ưu tiên script chụp của dự án (`tools/unity/capture.ps1` / lệnh Editor `DaoTriThuc/Capture`) khi Play.
- Server MCP báo 0 instance → bật phiên trong cửa sổ MCP for Unity của Editor.
