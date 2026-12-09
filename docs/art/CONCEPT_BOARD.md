# CONCEPT_BOARD — Bảng duyệt ảnh concept 3D & UI (T-141 / T-142)

- **Nguồn phong cách chuẩn**: `docs/art/CONCEPT_BRIEF.md` (D-26, phong cách lai gạch khối nhựa lì + địa hình stylized B2, nắng chiều vàng ấm, bóng xanh-tím mềm, không viền đen).
- **Quy trình duyệt 2 vòng** (`CONCEPT_BRIEF §9`):
  - **Vòng 1**: Duyệt tổng thể theo từng nhóm lớn (KEY, ENV theo bộ, bộ 3 quái, v.v.).
  - **Vòng 2**: Tách ảnh chi tiết từng món + turnaround (trước/bên/sau) sau khi PM chốt Vòng 1.
- **Ngân sách tam giác áp dụng**: P-34 (High máy PM Iris Xe ≤ 500k tris / ≤ 250 batch; Low phòng máy ≤ 250k tris LOD1; khối đảo 30–80k, đảo thu nhỏ 2–5k, công trình 3–12k, Nhà chính ≤ 18k, robot 6–12k, quái 4–8k).
- **Quy ước trạng thái**: `chờ duyệt (Vòng 1)` · `chờ Vòng 2` · `đã duyệt` · `cần sửa`.

---

## Phần 1 — Asset 3D: Lô 1 (KEY + ENV + Bộ 3 quái)

### 1.1 Ảnh tổng thể Vòng 1 (cần PM duyệt trước khi tách Vòng 2)

| Mã | Nhóm | Ảnh | Mô tả dựng (khối chính, kích thước m, màu token palette, chi tiết bắt buộc) | Ước lượng tris (P-34) | Trạng thái | Ghi chú PM |
| --- | --- | --- | --- | --- | --- | --- |
| `KEY-ISLAND` | KEY | `docs/art/concepts/3d/KEY/KEY-ISLAND.webp` | Toàn cảnh đảo pháo đài phẳng cấp cao (sân lưới 16×10 ô 2 m = 32×20 m, tổng khối đảo ~42×30 m): tường thành đá xám `#9CA4A8` + tháp góc, bến gỗ `#8A5A34` + thuyền phía trước, đường đá lát uốn khúc qua cổng chính tới Nhà chính L4 mái xanh `#2F5DB5` + viền vàng `#E8B84A` + biểu tượng sách cyan `#3FE0FF`, Doanh trại đá xám + cờ xanh, Xưởng mái cam `#E2733A` có bánh răng, Kho gỗ+đá; cây cọ stylized chỉ ở 4 góc rìa; đội quân robot trắng-xanh tuần tra. | Tổng cảnh ≤ 280k tris (trong ngân sách High ≤ 500k) | chờ duyệt (Vòng 1) | |
| `KEY-BATTLE` | KEY | `docs/art/concepts/3d/KEY/KEY-BATTLE.webp` | Toàn cảnh trận PvE trên layout `standard` (`combat.json`): đường đá rộng 2 m đi qua 6 waypoint từ cổng trái `(0,5 m)` đến Nhà chính phải `(26,10 m)`; bệ đặt quân có viền cyan `#3FE0FF` mang đội robot 3 vai trò (Xạ thủ xanh `#2E7BF0`, Pháo thủ cam `#F08A24`, Pháp sư băng `#8FE0FF`); làn sóng 3 loại quái tím `#8C4FD6`/`#552A97` đang hành tiến; hiệu ứng đạn & nổ VFX 3D stylized. *(Lưu ý dựng thật: chốt đúng 5 bệ theo `combat.json` và dùng tạo hình robot Pháp sư băng đầu visor thống nhất từ Lô 3.)* | Tổng cảnh chiến đấu ≤ 320k tris (tối đa 5 robot + 13 quái) | chờ duyệt (Vòng 1) | |
| `ENV-ISLAND` | ENV | `docs/art/concepts/3d/ENV/ENV-ISLAND.webp` | Mặt bằng đảo chuẩn gameplay (`island.json` 16×10 ô 2 m = 32×20 m phẳng cỏ `#86C845`/`#4F9A2F`): viền cát `#F1DCA2` + vách đá stylized + biển xanh ngọc `#4FD6D2`/`#1E8CC8`, tường thành bao chu vi `#9CA4A8`, cổng quái bên trái, đường đá `standard` rõ nét + đúng 5 bệ quân viền cyan dọc đường, quảng trường Nhà chính bên phải trống rõ; cây cọ chỉ đặt ngoài góc, không che lưới xây dựng. | 45k–65k tris (trong ngưỡng 30–80k) | chờ duyệt (Vòng 1) | |
| `ENV-REGION` | ENV | `docs/art/concepts/brief/Q3-3-ban-do-16-dao.webp` *(tái dùng từ brief theo chỉ đạo CL-1)* | Bản đồ khu vực 16 đảo (`SCR-REGION`) góc isometric cao: 16 đảo thu nhỏ phân tầng theo cấp đảo rải tự nhiên trên đại dương `#4FD6D2`→`#1E8CC8`, mây trắng mềm ở rìa màn hình; đảo học sinh nổi bật bằng vòng nước phát sáng cyan `#3FE0FF` + cờ xanh dương `#2F5DB5` cao. | 2k–4k tris / đảo thu nhỏ × 16 ≈ 45k–60k tris | chờ duyệt (Vòng 1) | Dùng lại ảnh brief `Q3-3` làm Vòng 1 |
| `ENV-KIT-TERRAIN` | ENV | `docs/art/concepts/3d/ENV/ENV-KIT-TERRAIN.webp` | Tờ tổng thể 4 cụm địa hình & cấu trúc chiến trường trên nền kem `#EDE3D2`: (1) `ENV-SHORE` bờ cát + vách đá + thác nước bọt trắng; (2) `ENV-PATH` mô-đun đường đá lát phẳng vát cạnh + thành thấp; (3) `ENV-PEDESTAL` bệ đặt quân bát giác/vuông 2×2 m có viền phát sáng cyan `#3FE0FF`; (4) `ENV-GATE` cổng vòm đá xám `#9CA4A8` có răng cưa tường thành. | Tổng 4 cụm: 1.5k–12k tris tùy mô-đun (chi tiết mục 1.2) | chờ duyệt (Vòng 1) | |
| `ENV-KIT-NATURE` | ENV | `docs/art/concepts/3d/ENV/ENV-KIT-NATURE.webp` | Tờ tổng thể bộ thiên nhiên stylized (tán lá bo mượt, đế tròn gọn) trên nền kem `#EDE3D2`: hàng trên 2 biến thể cọ (`ENV-PALM`), 2 biến thể cây tán tròn (`ENV-TREE`), 1 cây thông (`ENV-PINE`); hàng dưới 3 bụi hoa vàng/san hô/cyan (`ENV-BUSH`) và 3 cụm đá ven biển (`ENV-ROCK`); màu cỏ `#86C845`/`#4F9A2F`, thân gỗ `#8A5A34`, đá xám-nâu ấm. | 300–1.8k tris / món (chi tiết mục 1.2) | chờ duyệt (Vòng 1) | |
| `ENV-KIT-PROPS` | ENV | `docs/art/concepts/3d/ENV/ENV-KIT-PROPS.webp` | Tờ tổng thể 5 cụm đạo cụ & hậu cảnh môi trường trên nền kem `#EDE3D2`: hàng rào trụ đá + gỗ (`ENV-FENCE`), cột đèn lồng vàng phát sáng (`ENV-LAMP`), cờ đứng xanh dương `#2F5DB5` có biểu tượng quyển sách mở màu vàng `#E8B84A` (`ENV-BANNER`), luống rau bắp cải & cà rốt viền gỗ (`ENV-FIELD`), đảo đá xa + mây trắng mềm (`ENV-DISTANT`). | 250–2.5k tris / món (chi tiết mục 1.2) | chờ duyệt (Vòng 1) | |
| `CHR-MONSTER-TRIO` | CHR | `docs/art/concepts/3d/CHR/CHR-MONSTER-TRIO.webp` | Tờ tổng thể bộ 3 quái hệ minifigure/bigfig nhựa lì tím `#8C4FD6`/`#552A97` đứng cạnh nhau trên nền kem `#EDE3D2` (góc 3/4 trước): Trái = Thường (`normal`, minifigure chuẩn ~1,8 m, 2 sừng nhỏ, mắt sáng hồng-tím); Giữa = Nhanh (`fast`, minifigure dáng nghiêng lao tới ~1,65 m, mũ gai + vây lưng nhọn); Phải = Trâu (`tank`, bigfig đô con ~2,8 m, giáp đá xám `#9CA4A8` ở vai/ngực, nắm đấm vuông lớn). | Thường 4.5k–6k; Nhanh 4k–5.5k; Trâu 6.5k–8k (ngưỡng 4–8k) | chờ duyệt (Vòng 1) | |

---

### 1.2 Danh mục mã chi tiết Lô 1 (chờ tách ảnh riêng ở Vòng 2 sau khi PM duyệt Vòng 1)

| Mã | Nhóm | Ảnh Vòng 1 tham chiếu / Ảnh Vòng 2 đích | Mô tả dựng (khối chính, kích thước m, màu token palette, chi tiết bắt buộc) | Ước lượng tris (P-34) | Trạng thái | Ghi chú PM |
| --- | --- | --- | --- | --- | --- | --- |
| `ENV-SHORE` | ENV | V1: `ENV-KIT-TERRAIN.webp` → V2: `docs/art/concepts/3d/ENV/ENV-SHORE.webp` | Bờ cát thoải `#F1DCA2`, vách đá ven đảo stylized bo mượt + khe thác nhỏ đổ xuống biển `#4FD6D2` có dải bọt trắng; cao vách 2,5–3,5 m. | 6k–10k tris (gộp trong khối đảo 30–80k) | chờ Vòng 2 (theo `ENV-KIT-TERRAIN`) | |
| `ENV-PATH` | ENV | V1: `ENV-KIT-TERRAIN.webp` → V2: `docs/art/concepts/3d/ENV/ENV-PATH.webp` | Bộ mô-đun đường quái rộng 2,0 m (đoạn thẳng 2×2 m + khúc cua 90°): phiến đá lát xám `#9CA4A8` vát cạnh phẳng, gờ đá thấp hai bên, tối thiểu chốt tròn ở mép. | 400–800 tris / mô-đun | chờ Vòng 2 (theo `ENV-KIT-TERRAIN`) | |
| `ENV-PEDESTAL` | ENV | V1: `ENV-KIT-TERRAIN.webp` → V2: `docs/art/concepts/3d/ENV/ENV-PEDESTAL.webp` | Bệ đặt quân vuông-bát giác 2,0×2,0×0,45 m: bậc đá xám `#9CA4A8`, mặt phẳng đặt robot + vòng viền phát sáng cyan `#3FE0FF` nhận diện ô trống/chọn. | 900–1.5k tris | chờ Vòng 2 (theo `ENV-KIT-TERRAIN`) | |
| `ENV-GATE` | ENV | V1: `ENV-KIT-TERRAIN.webp` → V2: `docs/art/concepts/3d/ENV/ENV-GATE.webp` | Cổng quái vào đảo rộng 3,6 m, cao 4,2 m: khung đá xám `#9CA4A8`, vòm cổng tối sâu, tường răng cưa phía trên, xích sắt/chi tiết gắn tường đơn giản. | 2.5k–4k tris | chờ Vòng 2 (theo `ENV-KIT-TERRAIN`) | |
| `ENV-PALM` (×2) | ENV | V1: `ENV-KIT-NATURE.webp` → V2: `docs/art/concepts/3d/ENV/ENV-PALM.webp` | 2 biến thể cây cọ nhiệt đới (thân cong cao ~5,0 m và thân thẳng ~4,0 m): thân đốt nâu `#8A5A34`, 6–8 tàu lá cong stylized mượt `#86C845`/`#4F9A2F`, đặt ở góc rìa đảo. | 1.0k–1.6k tris / cây | chờ Vòng 2 (theo `ENV-KIT-NATURE`) | |
| `ENV-TREE` (×2) | ENV | V1: `ENV-KIT-NATURE.webp` → V2: `docs/art/concepts/3d/ENV/ENV-TREE.webp` | 2 biến thể cây tán tròn stylized (cao ~3,5 m và ~4,2 m): thân gỗ `#8A5A34`, tán cụm khối cầu mềm `#86C845`/`#4F9A2F`. | 800–1.4k tris / cây | chờ Vòng 2 (theo `ENV-KIT-NATURE`) | |
| `ENV-PINE` | ENV | V1: `ENV-KIT-NATURE.webp` → V2: `docs/art/concepts/3d/ENV/ENV-PINE.webp` | Cây thông ven biển stylized cao ~4,5 m: 3 tầng tán chóp bo mềm `#4F9A2F`, thân nâu gọn. | 700–1.2k tris | chờ Vòng 2 (theo `ENV-KIT-NATURE`) | |
| `ENV-BUSH` (×3) | ENV | V1: `ENV-KIT-NATURE.webp` → V2: `docs/art/concepts/3d/ENV/ENV-BUSH.webp` | 3 bụi cây hoa thấp đường kính 0,8–1,2 m: khối lá tròn mềm `#86C845` điểm nụ hoa vàng `#E8B84A`, san hô, cyan. | 300–600 tris / bụi | chờ Vòng 2 (theo `ENV-KIT-NATURE`) | |
| `ENV-ROCK` (×3) | ENV | V1: `ENV-KIT-NATURE.webp` → V2: `docs/art/concepts/3d/ENV/ENV-ROCK.webp` | 3 cụm đá ven bờ (nhỏ/vừa/lớn, 0,6–2,2 m): mặt vát mềm phong cách stylized, tông xám-nâu ấm đồng bộ vách đảo. | 250–700 tris / cụm | chờ Vòng 2 (theo `ENV-KIT-NATURE`) | |
| `ENV-FENCE` | ENV | V1: `ENV-KIT-PROPS.webp` → V2: `docs/art/concepts/3d/ENV/ENV-FENCE.webp` | Đoạn hàng rào mô-đun dài 2,0 m, cao 1,0 m: trụ đá xám `#9CA4A8` + thanh gỗ ngang `#8A5A34`, dáng gạch khối vát cạnh sạch. | 250–450 tris | chờ Vòng 2 (theo `ENV-KIT-PROPS`) | |
| `ENV-LAMP` | ENV | V1: `ENV-KIT-PROPS.webp` → V2: `docs/art/concepts/3d/ENV/ENV-LAMP.webp` | Cột đèn pháo đài cao 2,6 m: đế đá xám, thân kim loại tối, lồng đèn phát sáng vàng ấm `#E8B84A`. | 400–700 tris | chờ Vòng 2 (theo `ENV-KIT-PROPS`) | |
| `ENV-BANNER` | ENV | V1: `ENV-KIT-PROPS.webp` → V2: `docs/art/concepts/3d/ENV/ENV-BANNER.webp` | Cờ đứng cao 3,2 m: cột gỗ/đá, lá cờ xanh dương `#2F5DB5` in biểu tượng quyển sách mở màu vàng `#E8B84A`. | 350–600 tris | chờ Vòng 2 (theo `ENV-KIT-PROPS`) | |
| `ENV-FIELD` | ENV | V1: `ENV-KIT-PROPS.webp` → V2: `docs/art/concepts/3d/ENV/ENV-FIELD.webp` | Luống rau 2,0×2,0 m: khung viền gỗ thấp `#8A5A34`, luống đất nâu và cụm bắp cải/cà rốt stylized gọn nhẹ. | 600–1.1k tris | chờ Vòng 2 (theo `ENV-KIT-PROPS`) | |
| `ENV-DISTANT` | ENV | V1: `ENV-KIT-PROPS.webp` → V2: `docs/art/concepts/3d/ENV/ENV-DISTANT.webp` | Cụm đảo đá nhỏ xa bờ + mây trắng mềm đặt ngoài rìa đại dương (tránh lộ mép biển ở 5 độ phân giải kiểm thử). | 1.2k–2.5k tris / cụm | chờ Vòng 2 (theo `ENV-KIT-PROPS`) | |

---

*Ghi chú: Lô 2 (`BLD`), Lô 3 (`CHR`), Lô 4 (`PROP` + `SHORTLIST_VFX.md`) và phần UI (`T-142`) sẽ được bổ sung tiếp vào các phần sau của tài liệu này.*
