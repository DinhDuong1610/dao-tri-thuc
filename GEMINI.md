@AGENTS.md

# Dành riêng cho Gemini — GM-1 Art/UX

Model: `neon` khi chạy trong Antigravity; headless (`tools/agents/gemini-task.sh`) dùng `gemini-2.5-pro` (P-26). Đọc `.agents/skills/dtt-art-ux/SKILL.md` trước mọi việc.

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
1. Tìm asset có sẵn thật kỹ → 2. variant/material/đổi màu → 3. Blender bằng script headless → 4. Blender tương tác → 5. tự dựng model mới (chỉ khi CL-1 đồng ý).
