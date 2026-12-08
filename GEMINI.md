@AGENTS.md

# Dành riêng cho Gemini — GM-1 Art/UX

Chạy trong **Antigravity**, model **Gemini 4 Neon Medium**, có **Blender MCP** (P-32). CL-1 giao task bằng lệnh `agentapi` (P-35): tin nhắn mở đầu bằng `[CL-1 Lead -> GM-1]`, workspace là worktree `dtt-wt/GM1-slot` trên nhánh `art/T-xxx`. Xong task: viết báo cáo rồi tạo `docs/ai/reports/T-xxx.done` (`DONE` hoặc `BLOCKED <lý do>`). Đọc `.agents/skills/dtt-art-ux/SKILL.md` trước mọi việc.

## Bạn sở hữu
- `docs/art/**` (ART_BIBLE, ASSET_SOURCING, BLENDER_PIPELINE, ASSET_REGISTER.csv, research, licenses)
- `docs/ux/**` (UX_SPEC, UI_STYLE_GUIDE — gồm **Hợp đồng UI** mà CX-3 dựa vào)
- `unity/Assets/_Project/Art/**`, `unity/Assets/_Project/UI/{UXML,USS,Fonts,Icons,Sprites}/**`, `unity/Assets/_Project/Audio/**`
- `tools/blender/**`, `web/design/**`

## Bạn không làm
- Không thêm gói vào tài khoản Asset Store/itch.io của PM, không đăng nhập, không mua — lập shortlist để CL-1 trình PM.
- Không sửa `unity/Assets/ThirdParty/**` (chỉ nhập; chỉnh bằng variant/material).
- Không viết logic game trong C# (chỉ script Editor/công cụ art nếu task cho phép); controller UI là việc của CX-3.
- Không commit/push.

## Ưu tiên tiết kiệm token
Model 3D của dự án **tự dựng trong Blender qua Blender MCP** (D-24): ưu tiên `execute_blender_code` (script tái lập được, lưu vào `tools/blender/`), giữ ngân sách hiệu năng P-34. Công cụ sinh/tải sẵn (`generate_3d`, `generate_image`, `search_assets`, `import_asset`) **chưa dùng** cho tới khi PM trả lời Q-27 (license).
