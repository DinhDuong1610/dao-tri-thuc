# Concept Brief — Đảo Tri Thức (T-140)

- **Ngày chốt**: 09/12/2026 (PM xác nhận `"chốt brief"` sau phỏng vấn 9 nhóm + 21 ảnh minh họa trực quan).
- **Chủ sở hữu**: GM-1 (Art/UX). **Duyệt**: PM, CL-1.
- **Quyết định liên quan**: D-24 (GM-1 dựng model 3D bằng Blender MCP), D-25 (concept trước, duyệt toàn bộ rồi mới dựng), P-34 (ngân sách hiệu năng máy PM Intel Iris Xe & phòng máy).
- **Mục đích**: Chuẩn phong cách duy nhất cho toàn bộ ảnh concept 3D (**T-141**) và giao diện (**T-142**). Mọi cập nhật sang `ART_BIBLE.md` / `UI_STYLE_GUIDE.md` sẽ thực hiện ở task riêng sau khi PM duyệt xong bộ concept.
- **Ràng buộc bất biến (PROJECT_BRIEF §6 & P-34)**:
  - Chỉ dùng asset miễn phí, nguồn và giấy phép rõ ràng (bất biến #8, P-14); ảnh sinh AI chỉ dùng làm concept/tham khảo, **không** đưa vào game (D-25).
  - Model 3D dựng tái lập được bằng script Blender (P-33), giữ ngân sách hiệu năng P-34 (**High** máy PM Iris Xe ≤ 500k tris / ≤ 250 batch, **Low** phòng máy ≤ 250k tris LOD1; công trình 3–12k, Nhà chính ≤ 18k, robot 6–12k, quái 4–8k, khối đảo 30–80k, đảo thu nhỏ 2–5k).
  - Các tính năng hoãn bản 0.1 (PvP, Boss, mở khóa bản thiết kế theo mốc) ẩn hoàn toàn (P-15).

---

## 1. Cảm xúc & Đối tượng

- **Quyết định của PM**:
  - Đối tượng: học sinh THCS (11–15 tuổi) ôn Python trong tiết học 20–30 phút.
  - Ấn tượng đầu tiên khi vào game: ***"công trình đồ sộ, binh lính dồi dào"*** — tạo cảm giác hoành tráng, tự hào về thành quả học và xây đảo.
  - Định hướng đồ họa chủ đạo: ***"phong cách đồ họa LEGO"*** (tạo bản sắc lắp ghép "từng viên gạch tri thức", dễ chuẩn hóa tỉ lệ và đồng bộ tuyệt đối giữa mọi asset).
  - Bài học từ bản cũ: ***"asset sơ sài và không đồng bộ"*** là điểm trừ lớn nhất, tuyệt đối không lặp lại.
- **Ảnh tham khảo PM đã chọn**: Toàn bộ nhóm ảnh nền B2 đã chọn ở mục 2–5 (khởi nguồn từ `docs/art/concepts/brief/Q2-2-lego-lai-stylized.webp` và `Q2-5-nhua-li-nang-chieu.webp`).
- **Điều cấm**:
  - Trộn nhiều phong cách khác nhau (realistic, low-poly cạnh sắc rời rạc, asset sơ sài không cùng tỉ lệ).
  - Tạo cảm giác hòn đảo trống trải, công trình nhỏ bé hoặc lính thưa thớt thiếu sức sống.
- **Câu hỏi còn mở**: Không.

---

## 2. Phong cách 3D

- **Quyết định của PM**:
  - Chọn **Phương án B → Biến thể B2 (LEGO lai Stylized)**:
    - **Địa hình, biển, bãi cát, vách đá, cây cối**: phong cách stylized hoạt hình mềm mại (nhẹ tam giác, mượt mà cho Intel Iris Xe / phòng máy theo P-34).
    - **Công trình, tường thành, nhân vật (Robot & Quái)**: phong cách **LEGO** lắp ghép khối rõ ràng, đồng bộ tỉ lệ.
  - **Chất liệu & chốt LEGO (studs)**: **Nhựa lì (matte-satin)** dịu mắt, bề mặt gạch lát phẳng có vát cạnh nhẹ, **ít lộ chốt tròn** (chỉ điểm chốt ở đế, gờ mái, rìa công trình để giữ chất LEGO mà không gây rối mắt hay tăng tam giác).
  - **Ánh sáng & thời điểm**: **Nắng chiều vàng ấm** (golden afternoon daylight), bóng đổ dài mềm màu xanh-tím lạnh.
  - **Đường viền & bóng đổ**: **Không viền đen (no cel-outline)**; chỉ dùng viền phát sáng cyan (`#3FE0FF`) khi chọn công trình hoặc ô đặt quân.
- **Ảnh tham khảo PM đã chọn**:
  - `docs/art/concepts/brief/Q2-2-lego-lai-stylized.webp` (chọn hướng lai B)
  - `docs/art/concepts/brief/Q2-5-nhua-li-nang-chieu.webp` (chốt chất liệu nhựa lì + ánh sáng nắng chiều ấm + không viền đen)
- **Điều cấm**:
  - Không dùng LEGO phủ chốt dày đặc trên toàn bộ địa hình/biển (loại `Q2-1`) để tránh rối mắt và nặng lưới.
  - Không dùng nhựa bóng chói gắt (`Q2-4`) hay viền mực đen truyện tranh (`Q2-6`).
  - Không dùng PBR realistic hay low-poly phẳng cạnh sắc.
- **Câu hỏi còn mở**: Không.

---

## 3. Thế giới & Đảo

- **Quyết định của PM**:
  - Chọn **Đảo B — Pháo đài bằng phẳng rộng rãi**: sân bãi rộng tối đa cho lưới xây dựng 16×10 ô, đặt được công trình đồ sộ và đội quân đông đảo; tường thành đá LEGO bao quanh chu vi pháo đài, cổng thành nối đường đá phòng thủ từ bến gỗ; cây cọ nhiệt đới đặt gọn ở 4 góc/rìa đảo để không che công trình và lính.
  - Khí hậu: nhiệt đới nắng chiều ấm, biển xanh ngọc trong có bọt trắng viền bờ.
  - **Bản đồ khu vực 16 đảo (`SCR-REGION`)**: quần đảo rải tự nhiên trên đại dương xanh ngọc; đảo nâng cấp càng cao thì mô hình thu nhỏ càng hoành tráng; đảo của học sinh nổi bật bằng vòng sáng cyan + cờ xanh cao.
- **Ảnh tham khảo PM đã chọn**:
  - `docs/art/concepts/brief/Q3-2-dao-phang-can-cu.webp` (chốt hình dáng đảo pháo đài sân rộng)
  - `docs/art/concepts/brief/Q3-3-ban-do-16-dao.webp` (mẫu bản đồ khu vực 16 đảo)
- **Điều cấm**:
  - Không chia cắt đảo thành quá nhiều tầng hẹp gây thiếu chỗ đặt công trình/lính (loại `Q3-1`).
  - Không đặt cây cối rậm rạp che khuất đường đi quái, ô đặt quân hoặc mặt tiền công trình.
  - Không lộ mép biển ở 5 độ phân giải kiểm thử (1920×1080, 1280×720, 1366×768, 1440×900, 1280×1024).
- **Câu hỏi còn mở**: Không (mẫu chiến trường `standard` giữ 1 tuyến đường + 5 ô đặt quân theo P-29 / GAME_RULES §3.2).

---

## 4. Công trình

- **Quyết định của PM**:
  - Chọn **Kiến trúc A — Học viện & Pháo đài cổ điển LEGO**:
    - Tường kem / đá xám, cột trụ, cửa vòm, khung gỗ nâu, cờ/banner biểu tượng sách.
    - Mã màu mái rõ ràng: **mái xanh dương** cho Nhà chính, **mái cam** + bánh răng cơ khí cho Xưởng, **thành đá xám + cờ xanh** cho Doanh trại, **gỗ + đá** cho Kho.
  - **Tiến hóa cấp 1 → cấp tối đa**: Chốt theo nhịp `Q4-2` — tăng chiều cao/tầng, thêm cột, tháp canh hai bên, đồng hồ, cờ, viền vàng và biểu tượng sách phát sáng cyan ở cấp cao nhất *(áp dụng theo `GAME_RULES §6.2`: Nhà chính cấp 2→3→4; Xưởng/Doanh trại/Kho cấp 1→2→3)*.
  - **Công trình điểm nhấn**:
    1. **Nhà chính (`town_hall`)**: tâm điểm đồ sộ nhất toàn đảo.
    2. **Doanh trại (`barracks`)**: ưu tiên đầu tư độ hoành tráng số 2 (pháo đài nơi binh lính tề tựu).
  - Đồ trang trí nhỏ (`dock`, `watchtower`, `house`, `crystal`, `tree`, `crate`): cùng chất liệu gạch LEGO lì B2 nhưng thiết kế gọn nhẹ để làm nền tôn công trình chính.
- **Ảnh tham khảo PM đã chọn**:
  - `docs/art/concepts/brief/Q4-1-kien-truc-hoc-vien-co-dien.webp` (chốt bộ kiến trúc cổ điển LEGO)
  - `docs/art/concepts/brief/Q4-2-tien-hoa-cap-1-den-4.webp` (chốt nhịp tiến hóa cấp 1→4)
- **Điều cấm**:
  - Không chuyển sang kiến trúc Sci-Fi công nghệ tương lai toàn phần (loại `Q4-3`).
  - Không làm các cấp nâng cấp nhìn gần giống hệt nhau (chỉ đổi màu) — phải thấy rõ sự đồ sộ tăng lên (làm bằng module/prop gắn thêm để tiết kiệm ngân sách P-34).
- **Câu hỏi còn mở**: Không.

---

## 5. Nhân vật (Robot & Quái)

- **Quyết định của PM**:
  - **Tỉ lệ Robot quân ta**: Chọn **LEGO Minifigure kinh điển** (hàng trên `Q5-1`) — thân trắng, mặt kính đen bóng + mắt LED xanh lơ, khớp tay chân hình khối LEGO chuẩn.
  - **Phân biệt 3 vai trò (bản 0.1)**: Giữ màu nhấn + vũ khí rõ silhouette từ góc camera trên cao:
    - **Xạ thủ (`archer`)**: nhấn **xanh dương**, cầm nỏ/cung năng lượng cyan.
    - **Pháo thủ (`cannon`)**: nhấn **cam**, đeo pháo vai hạng nặng.
    - **Pháp sư băng (`frost`)**: nhấn **xanh băng**, cầm trượng tinh thể băng.
  - **3 mức nâng cấp tạm thời trong trận (P-16)**: Chốt nhịp `Q5-2` áp dụng lên thân Minifigure — **Lv1** cơ bản → **Lv2** thêm giáp vai đậm màu + lõi ngực/mắt sáng mạnh hơn + vũ khí nâng → **Lv3** thêm cánh/ăng-ten lưng, hào quang cyan nhẹ, điểm viền vàng *(làm bằng material variant + phụ kiện gắn socket `head`/`back`, không cần model tách rời)*.
  - **Quái**: ***"Quái cũng nên theo phong cách LEGO Minifigure kinh điển"*** — đồng bộ 100% hệ tỉ lệ với Robot quân ta! Ba loại theo `GAME_RULES §3.5` (màu tím chủ đạo):
    - **Thường (`normal`)**: Minifigure quái tím chuẩn, sừng/mắt sáng.
    - **Nhanh (`fast`)**: Minifigure quái tím dáng gọn/thấp, gai nhọn/tư thế lao nhanh.
    - **Trâu (`tank`)**: Bigfig / Minifigure quái tím cỡ lớn có giáp đá xám & vai gai (thể hiện rõ đặc tính có giáp).
- **Ảnh tham khảo PM đã chọn**:
  - `docs/art/concepts/brief/Q5-1-robot-minifig-vs-chibi.webp` (**chỉ chọn Hàng trên — Minifigure kinh điển**)
  - `docs/art/concepts/brief/Q5-2-robot-nang-cap-3-muc.webp` (nhịp nâng cấp 3 mức Lv1→Lv2→Lv3; **quy đổi về tỉ lệ Minifigure**)
- **Điều cấm**:
  - Không dùng tỉ lệ Chibi đầu to (`Q5-1` hàng dưới) cho Robot.
  - Không làm Quái dạng thú tròn/golem tách rời khỏi hệ Minifigure (`Q5-3` chỉ dùng làm tham khảo bảng màu tím & phân biệt 3 vai trò Thường/Nhanh/Trâu; ở T-141 phải vẽ lại Quái theo chuẩn LEGO Minifigure/Bigfig).
  - Không vượt ngân sách P-34 (Robot 6–12k tris ≤ 40 bone; Quái 4–8k tris vì tối đa 13 con cùng lúc).
- **Câu hỏi còn mở**: Ở T-141 Vòng 1 sẽ lên ảnh concept bộ 3 Quái LEGO Minifigure/Bigfig để PM duyệt dáng trực tiếp trước khi dựng.

---

## 6. Hiệu ứng & Vật phẩm

- **Quyết định của PM**:
  - **Hiệu ứng chiến đấu, xây xong & nhận thưởng (VFX)**: **Không cần kiểu LEGO** — dùng **VFX 3D stylized** đẹp mắt (kiểu hàng dưới `Q6-1`), **ưu tiên tìm gói VFX 3D miễn phí có sẵn trên Unity Asset Store** (theo đúng quy trình D-02, P-09, P-14: GM-1 lập shortlist → PM duyệt → CL-1 tải) cho đẹp và tiết kiệm công.
  - **Icon Vật liệu, Tiếp viện & Cúp/Huy hiệu Contest**: **Pha giữa LEGO và cổ điển** (kết hợp hàng trên và hàng dưới của `Q6-2`):
    - **Vật liệu**: chồng gạch LEGO vàng-cam (khớp chủ đề xây đảo LEGO).
    - **Tiếp viện**: tia sét xanh cyan phát sáng (nhận diện tức thì trên HUD).
    - **Cúp & Huy hiệu Contest (Vàng / Bạc / Đồng)**: dáng cúp/huy chương cổ điển sắc nét có biểu tượng quyển sách và điểm nhấn khối cạnh LEGO tinh tế (luôn kèm chữ `"Hạng 1/2/3"` theo UX_SPEC).
- **Ảnh tham khảo PM đã chọn**:
  - `docs/art/concepts/brief/Q6-1-hieu-ung-chien-dau-va-xay.webp` (**chọn hướng Hàng dưới — VFX 3D stylized**, tìm gói miễn phí trên Unity Asset Store)
  - `docs/art/concepts/brief/Q6-2-vat-pham-huy-hieu-icon.webp` (**pha giữa Hàng trên LEGO và Hàng dưới Cổ điển**)
- **Điều cấm**:
  - Không tự dựng hiệu ứng nổ gạch LEGO nặng lưới gây tụt fps trên Iris Xe.
  - Không dùng gói VFX có license cấm thương mại/NC/ND/SA hoặc không rõ nguồn (P-14).
  - Không chỉ dùng màu để phân biệt đúng/sai hoặc hạng huy hiệu (luôn kèm icon + chữ).
- **Câu hỏi còn mở**: Shortlist gói VFX 3D miễn phí trên Unity Asset Store sẽ trình PM duyệt theo P-09 ở giai đoạn asset/T-142 hoặc đợt nhập gói tiếp theo.

---

## 7. Giao diện game (UI Game)

- **Quyết định của PM**:
  - **Nguồn giao diện**: ***"UI thì cũng chọn pack asset có sẵn cho đẹp nhé, thay vì tự làm mất công"*** — tìm và chọn **gói UI kit miễn phí chất lượng cao** trên Unity Asset Store / itch.io (shortlist → PM duyệt → CL-1 tải theo P-09/P-14), tinh chỉnh màu/sprite qua variant dự án để hợp với thế giới đảo LEGO B2.
  - **Bố cục & trải nghiệm**: Giữ nguyên Hợp đồng UI (`UI_STYLE_GUIDE §7`) và bố cục 3 vùng dễ đọc cho phòng máy 1280×720 & 1920×1080 (HUD trên, câu hỏi + khối code Python nền tối tô màu cú pháp bên phải, khay quân/menu dưới); bộ font tiếng Việt OFL (**Baloo 2 / Be Vietnam Pro / JetBrains Mono**).
  - Tông màu ưu tiên khi chọn pack: **navy đậm / viền vàng hoặc xanh tương phản cao** (như Concept 02/03 & `Q7-1`) để chữ và code Python nổi rõ, dịu mắt học sinh trong tiết học 20–30 phút.
- **Ảnh tham khảo PM đã chọn**:
  - `docs/sources/concept-art/02-game-pve-cau-hoi.webp`, `03-game-dao-xay-dung.webp` (chuẩn bố cục & mật độ thông tin)
  - `docs/art/concepts/brief/Q7-1-ui-game-navy-vang.webp` (tham chiếu tông navy–vàng trên nền đảo LEGO B2)
- **Điều cấm**:
  - Không dựng UI phẳng sơ sài bằng code như bản cũ.
  - Không phá Hợp đồng UI (tên phần tử `name`, `GamePanelSettings.asset` 1280×720).
  - Không hiện nút tính năng hoãn bản 0.1 ("Đánh boss", "Thách đấu" — P-15).
- **Câu hỏi còn mở**: Shortlist gói UI kit miễn phí sẽ gửi kèm trong **T-142** để PM chọn gói ưng ý trước khi lắp UXML/USS.

---

## 8. Web giáo viên

- **Quyết định của PM**:
  - ***"Website thì chỉ cần dùng template component dashboard có sẵn là được nhé"*** — dùng trực tiếp các block/template dashboard có sẵn của **Tailwind CSS + shadcn/ui** (theme sáng sạch gọn, phạm vi 0.1 tối thiểu theo P-17: lớp học, tài khoản học sinh, nhập file đề Excel→JSON, giao bài, mở/đóng contest, ma trận báo cáo & xuất CSV/Excel).
  - Không cần đầu tư thiết kế đồ họa cầu kỳ; ưu tiên tốc độ thao tác, bảng dữ liệu rõ ràng và chữ tiếng Việt chuẩn (**Be Vietnam Pro + JetBrains Mono**).
- **Ảnh tham khảo PM đã chọn**:
  - `docs/art/concepts/brief/Q8-1-web-gv-tim-xanh.webp` và `Q8-2-web-gv-xanh-duong-toi-gian.webp` (tham chiếu mức độ gọn sạch của template dashboard shadcn/ui; bám tinh thần `docs/sources/concept-art/01-web-giao-vien-lo-trinh.webp`).
- **Điều cấm**:
  - Không làm Dark Mode hay custom visual phức tạp tốn công trong bản 0.1.
  - Không đưa tính năng ngoài 0.1 lên web (timeline lộ trình khóa học, ngân hàng câu hỏi sửa trên web, duyệt đề trên web — P-17).
- **Câu hỏi còn mở**: Không.

---

## 9. Ưu tiên & Giới hạn

- **Quyết định của PM**:
  - **Thứ tự ưu tiên đầu tư độ đẹp**:
    1. **Công trình đồ sộ** (Nhà chính, Doanh trại, Xưởng, Kho…) **& Màn đảo**
    2. **Binh lính Robot & Quái LEGO Minifigure**
    3. **Bản đồ khu vực 16 đảo**
    4. **Web giáo viên**
    *(UI game và VFX 3D dùng gói asset miễn phí có sẵn trên Unity Asset Store / itch.io.)*
  - **Các hạng mục chấp nhận đơn giản** (nhẹ máy theo P-34, nhanh tiến độ):
    - Đồ trang trí nhỏ (`tree`, `crate`, `crystal`, `house`).
    - Đảo thu nhỏ trên bản đồ khu vực 16 đảo.
    - Web giáo viên (template dashboard có sẵn).
  - **Quy trình duyệt concept (T-141 & T-142)**: **2 vòng**:
    - **Vòng 1**: Duyệt tổng thể theo từng nhóm lớn (đảo, bộ công trình, bộ robot, bộ quái, bản đồ 16 đảo, shortlist gói UI/VFX).
    - **Vòng 2**: Chốt chi tiết từng món (từng cấp công trình, từng vai trò & cấp robot, từng loại quái, từng màn UI chính) trước khi bắt đầu dựng model trong Blender.
- **Ảnh tham khảo PM đã chọn**: Không (mục quy trình).
- **Điều cấm**:
  - Không bắt đầu dựng model Blender trước khi PM duyệt xong Vòng 2 của T-141/T-142 (D-25).
  - Không vượt ngân sách P-34 khi thiết kế chi tiết cho các mục ưu tiên 1–2.
- **Câu hỏi còn mở**: Không.

---

## 10. Danh sách Prompt Chuẩn cho T-141 & T-142

Mọi ảnh concept sinh ở **T-141** (asset 3D) và **T-142** (giao diện/minh họa) phải dùng chung **Style Prompt gốc** bên dưới để giữ đồng bộ 100% phong cách **B2** đã chốt.

### 10.1 Style Prompt dùng chung (Core Style Anchor)
```text
3D game concept art in hybrid LEGO + stylized cartoon style (B2): matte-satin ABS plastic LEGO bricks with smooth beveled tiles and minimal subtle round studs only on bases/edges (never cluttered studs), paired with smooth stylized tropical terrain and turquoise ocean. Warm golden afternoon sunlight from top-left, soft long cool blue-violet shadows, vibrant balanced saturation, NO dark comic outlines, NO photorealistic PBR grime, NO sharp low-poly facets. Isometric three-quarter game camera (FOV 32 deg, pitch 52 deg, yaw 45 deg), clean readable silhouettes, game-ready proportions optimized for real-time rendering.
```

### 10.2 Bảng màu chuẩn gắn kèm prompt
- **Biển & cát & cỏ**: turquoise shallow `#4FD6D2`, deep sea `#1E8CC8`, warm sand `#F1DCA2`, lush grass `#86C845` / `#4F9A2F`.
- **Kiến trúc LEGO**: cream stone wall `#F0E2C4`, fortress grey `#9CA4A8`, warm wood `#8A5A34`, royal-blue Town Hall roof `#2F5DB5`, orange Workshop roof `#E2733A`, golden trim `#E8B84A`, glowing cyan emblem `#3FE0FF`.
- **Nhân vật LEGO Minifigure**: crisp white body `#F3F6FA`, dark glossy visor `#18213D`, glowing cyan LED eyes `#5CE4FF`; roles — Archer blue `#2E7BF0`, Cannon orange `#F08A24`, Frost ice-blue `#8FE0FF`; Monsters — purple `#8C4FD6` / dark purple `#552A97` + stone grey armor.

### 10.3 Prompt mẫu theo nhóm asset (T-141)

1. **Công trình đơn lẻ / tiến hóa cấp** *(nền studio kem sạch)*:
```text
[CORE STYLE ANCHOR] Classic Grand Academy & Fortress LEGO architecture (cream stone walls, grey fortress masonry, classical columns, arched doorways, book banners). Subject: <BUILDING_NAME & LEVEL_STAGE> on a clean light beige studio background (#EDE3D2), subtle contact shadow, monumental grand proportions, clear level progression silhouette. No text labels, no UI.
```

2. **Đảo pháo đài (Màn Đảo & Màn PvE)**:
```text
[CORE STYLE ANCHOR] Wide flat tropical fortress island surrounded by stylized turquoise sea with white shore foam, fortified grey LEGO stone seawalls and corner battlements, spacious courtyard for monumental classic LEGO buildings (blue-roofed Town Hall, fortified stone Barracks, orange-roofed Workshop, timber Storage), winding paved stone defense road from wooden dock to main gate, tidy stylized palm trees only at outer corners, abundant classic LEGO minifigure white-and-blue robot soldiers patrolling. No text labels, no UI.
```

3. **Robot LEGO Minifigure (3 vai trò & 3 mức nâng cấp)**:
```text
[CORE STYLE ANCHOR] Classic LEGO Minifigure proportions (articulated blocky legs/arms, cylindrical head with dark glossy visor and glowing cyan LED eyes, matte-satin white plastic body). Subject: <ROLE: Blue Archer with cyan energy crossbow | Orange Cannoner with heavy shoulder cannon | Ice-blue Frost Mage with crystal staff>, <UPGRADE: Lv1 basic | Lv2 heavier colored shoulder armor + bright glowing chest core | Lv3 golden trim accents + back wing/antenna attachment + subtle cyan halo>. Clean light beige studio background (#EDE3D2), three-quarter front view, no text labels.
```

4. **Quái LEGO Minifigure / Bigfig (3 loại: Thường / Nhanh / Trâu)**:
```text
[CORE STYLE ANCHOR] Classic LEGO Minifigure & Bigfig proportions matching the player's robot scale (matte-satin purple ABS plastic #8C4FD6 / #552A97, glowing eyes, playful-yet-menacing silhouette suitable for middle-schoolers). Subject: <TYPE: Normal purple minifigure monster with small horns | Fast sleek leaning purple minifigure scout with sharp spikes | Tank oversized LEGO Bigfig purple brute with grey stone brick armor plates and heavy fists>. Clean light beige studio background (#EDE3D2), three-quarter front view, no text labels.
```

5. **Bản đồ khu vực 16 đảo (`SCR-REGION`)**:
```text
[CORE STYLE ANCHOR] High-angle isometric ocean archipelago map showing 16 miniature tropical fortress islands scattered naturally across bright turquoise sea with soft white clouds at corners. Each miniature island displays tiny matte-satin LEGO buildings reflecting different upgrade tiers; the player's island is highlighted with a glowing cyan water ring and tall blue banner. Clean game map view, no text labels.
```

6. **Icon vật phẩm & Cúp/Huy hiệu (pha LEGO – cổ điển)**:
```text
[CORE STYLE ANCHOR] Clean 3D game icon render on neutral light beige studio background, hybrid LEGO + classic game icon style: <ITEM: stack of golden-orange 2x4 LEGO building bricks for Material | glowing cyan lightning emblem for Reinforcement | sculpted classic Gold/Silver/Bronze Contest Trophy & Medal featuring a book crest and subtle LEGO-brick base>. High readability at small HUD sizes, no text labels.
```
