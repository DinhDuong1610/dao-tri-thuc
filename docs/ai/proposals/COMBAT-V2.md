# Đề xuất: Trận đánh v2 — quân xuống sân, tháp máy, quái phá công trình

CL-1, 12/12/2026. Trạng thái: **PM duyệt 12/12 → D-29** (sửa: công trình hư sau trận, sửa tốn vật liệu có trần; phù chú để sau 0.1; số quái chốt sau S-07) — **S-07 12/12: chốt 20/30/40 quái mỗi đợt** (thay GAME_RULES §3 và P-16/P-29 khi được duyệt).

## 1. Vì sao đổi
- PM thấy trận v1 (5 robot đứng trên bệ, quái đi một hàng trên một đường tới Nhà chính) **rải rác, ít vui**.
- Tham khảo thể loại "phòng thủ đông quân" (PM gửi video quảng cáo một game di động 12/12): quái tràn thành đám, quân của mình **xuống sân đánh giáp lá cà**, tháp tự bắn, quái **đập tường/nhà** trên đường tới căn cứ, có chiêu diện rộng.
- Ta làm **lối chơi cùng thể loại**, giữ nhân vật, bối cảnh, hình ảnh của mình (robot gạch trắng, quái tím, đảo học sinh). Không chép tên, nhân vật, bản đồ, hình ảnh của game tham khảo.
- Mô phỏng trận (T-205) **chưa viết** → đổi bây giờ chưa mất công code.

## 2. Lối chơi đề xuất (PvE)

### 2.1 Pha trận giữ nguyên khung học
`Questions(nhóm w) → Deploying(w) → WaveRunning(w)` × 3 đợt, như v1. Câu hỏi và triển khai **dừng** trận (bất biến #4, #7). Tiếp viện vẫn thuộc lượt, server tính (bất biến #3, #6).

### 2.2 Ba lớp phòng thủ
| Lớp | v1 | v2 đề xuất |
| --- | --- | --- |
| **Tháp máy** (đứng yên) | — | 5 ô cố định cũ thành **tháp máy tự bắn**: Tháp nỏ (đơn mục tiêu, nhanh), Tháp pháo (vùng, xuyên giáp), Tháp băng (làm chậm). Đặt và nâng bằng tiếp viện như quân v1 (giữ bảng giá/nâng P-16). |
| **Quân robot** (di chuyển) | 5 robot trên bệ | Robot **xuống sân**: xuất từ cổng doanh trại/Nhà chính theo **tiểu đội** (vd. 3 xạ thủ / 2 pháo thủ / 2 pháp sư băng / mới: 4 **cận vệ** khiên-kiếm). Tự tìm quái gần nhất, có máu, bị hạ thì mất (trong trận). Mua tiểu đội bằng tiếp viện trong `Deploying`. Số tiểu đội tối đa theo cấp Doanh trại (tiến độ lâu dài, không ảnh hưởng contest — giống quy tắc Xưởng). |
| **Chiêu** | — | Mỗi requirement **đạt lần đầu** trong nhóm câu cho 1 **phù chú** (thay một phần tiếp viện): Mưa thiên thạch (vùng), Băng giá toàn sân (làm chậm), Khiên Nhà chính. Dùng phù chú **khi trận đang dừng** (đầu `Deploying` hoặc nút tạm dừng) để chọn chỗ — không đua tốc độ bấm (bất biến #4). |

### 2.3 Quái
- Đợt đông hơn: **~20 / 30 / 40** quái (v1: 7/11/13), máu mỗi con thấp hơn để tổng sức tương đương.
- Không còn đi một hàng: sinh ở **2–3 cổng/bến** (cổng quái + thuyền đổ bộ ở bờ), đi theo **trường hướng** (flow field) trên lưới 24×14 về Nhà chính.
- **Phá công trình**: công trình và tường có máu **chỉ trong trận**. Quái gặp công trình/tường chắn hoặc trong tầm thì đập; công trình hết máu → **đổ nát tạm** (không còn chắn, không còn hiệu ứng như tháp canh). **Hết trận mọi công trình hồi nguyên vẹn** — không mất tài sản (bất biến #5).
- Loại quái mới đề xuất: **Phá thành** (chậm, đánh công trình ×3), **Bay** (bỏ qua tường, chỉ tháp nỏ/xạ thủ bắn được) — thêm dần sau khi lõi chạy.
- Thua: Nhà chính hết máu (giữ). Thắng: hết quái đợt cuối.

### 2.4 Công trình có vai trò trong trận (lý do để xây nhiều)
| Công trình | Trong trận v2 |
| --- | --- |
| Tường + cổng | Chắn đường, quái phải đập hoặc vòng |
| Tháp canh | Tự bắn yếu (mỗi tháp canh = 1 tháp nỏ nhỏ) |
| Doanh trại | Nơi xuất quân; cấp → thêm 1 tiểu đội |
| Xưởng | +% sát thương (giữ v1, tắt trong contest) |
| Nhà dân, kho, cây, thùng… | Vật cản / mồi nhử quái (máu), không bắn |

Contest giữ **chuẩn hóa** như v1 (bố cục `standard`, cấp công trình chuẩn) để công bằng.

## 3. Ảnh hưởng
| Phần | Việc |
| --- | --- |
| Luật | Viết lại GAME_RULES §3 (3.2–3.9), `combat.json` schema 2; P-16 (quân/nâng) và P-29 (mẫu `standard`) sửa; thêm quyết định D-29. |
| Sim C# (CX-1) | Mô phỏng tất định số nguyên: lưới + flow field, đơn vị hai phe có máu, nhắm mục tiêu, va chạm đơn giản (tách đám), công trình có máu. Khó hơn v1 ~2×. Server audit giữ nguyên ý (seed + lệnh triển khai + `simHash`, chạy lại sau buổi). |
| Xác thực C+ | Quy tắc "máu mất khớp số quái lọt" không còn đúng → thay bằng kiểm biên (máu Nhà chính không tăng, số quái chết ≤ sinh, phù chú dùng ≤ phù chú có) + `simHash` + audit lại. |
| Client (CX-3) | Hiển thị đám đông: GPU instancing + LOD/impostor cho quái xa, animator tắt ở xa (`CullCompletely` đã có), thanh máu gộp. Chọn chỗ thả quân/phù chú. |
| Hiệu năng (P-34) | Mục tiêu Iris Xe High 1080p ≥ 60/45 fps với **60 quái + 20 robot + 5 tháp** cùng lúc. Cần spike S-07 trước khi chốt số lượng. |
| Art (GM-1, Blender) | Danh sách mục 4. |
| Lịch | G2 chậm ~1–2 tuần; bù bằng làm song song (art + spike S-07 trong lúc CX-1 viết sim). |

## 4. Model đề xuất thêm (GM-1 + Blender MCP, PM duyệt concept trước như GC)
Ưu tiên A = cần cho trận v2; B = làm game sinh động hơn.

| Ưu tiên | Model | Ghi chú |
| --- | --- | --- |
| A | Tháp nỏ, Tháp pháo, Tháp băng × 3 cấp | Thay robot trên bệ; dùng chung chân bệ hiện có |
| A | Robot **Cận vệ** (khiên + kiếm) Lv1–3 | Lớp quân đỡ đòn ở tiền tuyến |
| A | Trạng thái **đổ nát** cho mọi công trình + đoạn tường | Một biến thể "vỡ" mỗi công trình (gạch rơi, khói) |
| A | **Thuyền đổ bộ** của quái | Quái lên bờ từ biển |
| A | Quái **Phá thành** (cầm búa/đầu húc) | Đánh công trình mạnh |
| B | Quái **Bay** (dơi máy/bọ cánh) | Bỏ qua tường |
| B | Trùm cuối đợt 3 (quái to) | Điểm nhấn mỗi trận |
| B | Công trình mới: **Tháp chuông/Thư viện** (+phù chú), **Lò rèn** (+máu quân), **Vườn hoa/Đài phun nước** (trang trí), **Cối xay gió**, **Cầu cảng lớn** | Đa dạng đảo, có lý do xây |
| B | Đạo cụ: hàng rào gỗ dài, cờ lớp, tượng học sinh, đuốc, xe chở hàng | Mật độ chi tiết |

## 5. Câu PM cần chốt
1. Duyệt hướng v2 (mục 2) — hay chỉ một phần (vd. giữ bệ, thêm quân xuống sân)?
2. Công trình bị phá **chỉ trong trận, hết trận hồi lại** — đồng ý? (Phương án khác vi phạm bất biến #5.)
3. Phù chú từ câu trả lời đúng — có làm ở 0.1 không?
4. Số quái mục tiêu (20/30/40) — chấp nhận làm spike S-07 đo trước rồi mới chốt?
5. Danh sách model mục 4: duyệt nhóm A ngay, nhóm B sau?

## 6. Kế hoạch nếu duyệt
1. CL-1: D-29 + viết lại GAME_RULES §3 + `combat.json` v2 (PM duyệt).
2. Song song: CX-3 spike **S-07** đám đông (instancing, 60 quái + 20 robot trên đảo thật, đo Iris Xe); GM-1 concept nhóm A → PM duyệt → dựng.
3. CX-1: sim v2 (thay T-205a–c), balance runner; CX-2: cập nhật xác thực C+.
4. CX-3: client trận v2 trên sim; G2 như cũ.
