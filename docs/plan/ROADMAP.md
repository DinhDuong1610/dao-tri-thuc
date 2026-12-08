# Lộ trình

Cập nhật 28/11/2026 (sau rà soát vòng 1). Chi tiết: [BACKLOG.md](BACKLOG.md) · [RISKS.md](RISKS.md) · [DEFINITION_OF_DONE.md](DEFINITION_OF_DONE.md) · [ACCEPTANCE.md](ACCEPTANCE.md) (T-014).

Thời lượng là **ước tính** với 3 Codex + 1 Gemini song song, chưa gồm thời gian chờ PM; không phải cam kết. Tổng trước pilot ≈ **10–12 tuần + 20% dự phòng**. PM chưa đặt ngày pilot (Q-15); lưu ý lịch trường: thi học kỳ I (tháng 12–1) và Tết (06/02/2027).

## Đích đến

Bản **0.1 Pilot**: một lớp ~10 học sinh Python THCS chơi 4–6 tuần trong phòng máy; web giáo viên tối thiểu; máy chủ thật; hình ảnh đạt concept. PvP, boss, khóa học/mốc trên web **không** thuộc 0.1.

## Các mốc

```text
G0a ─▶ M0 Nền móng ──┬─▶ M2 Lõi C# (CX-1) ──▶ M5 Web (CX-1) ──────────────┐
  (ngày 1)           ├─▶ M3 Backend (CX-2) ────────────────────────────┐  │
                     ├─▶ M4 Client (CX-3, trên mock từ sớm) ─────────────┼──┴─▶ M6 Nội dung & hoàn thiện ─▶ M7 ─▶ Pilot
                     └─▶ M1 3D + UX-UI (GM-1 Blender MCP, CX-3 Unity) ───┘
Gate:  G0a (ngày 1) · G0b (cuối M0) · GC (duyệt concept) · G1a (bộ mẫu 3D) · G1 (cuối M1) · G2 (cuối M4) · G3 (cuối M7)
```

| Mốc | Mục tiêu | Lane chính | Kiểm chứng | Ước tính |
| --- | --- | --- | --- | --- |
| **M0 Nền móng** | Repo + CI + hook; quy trình đa agent chạy thật (mỗi agent một task thật đầu tiên); Unity project URP; `sim/`; GAME_RULES; hợp đồng API/dữ liệu; 4 spike | cả đội | Mỗi agent đi đủ vòng giao → review → merge; spike có kết luận | 5–6 ngày |
| **M1 3D + UX-UI** | Model 3D tự dựng bằng Blender MCP (D-24): nền tảng → bộ mẫu chuẩn (G1a) → sản xuất → lắp vào game; UI kit + UXML | GM-1, CX-3 | G1a: bộ mẫu + số đo hiệu năng Iris Xe; G1: beauty shot ≥ 8/10 cạnh concept | ≈ 5 tuần (song song M2–M4) |
| **M2 Lõi C#** | Luật trong C# thuần + vector dùng chung + mock backend | CX-1 | `dotnet test` xanh; ma trận cân bằng đạt | 2 tuần (song song) |
| **M3 Backend** | Schema, RLS, tài khoản, chấm, attempt, thưởng, đảo, contest, sao lưu | CX-2 | pgTAP + deno test xanh trên CI | 2–3 tuần (song song) |
| **M4 Client** | Luồng đầy đủ: đăng nhập → khu vực → đảo → nhiệm vụ → kết quả → xây, contest | CX-3 (+GM-1) | Build Windows trên backend dev; ACCEPTANCE ca G2 (G2) | bắt đầu từ M0 trên mock; hoàn tất ~2 tuần sau M3 |
| **M5 Web** | Lớp, tài khoản, nhập đề, giao, contest, báo cáo, xuất | CX-1 | Smoke e2e xanh; giáo viên thử | 2 tuần (sau M2, song song M4) |
| **M6 Hoàn thiện** | Bộ đề thật + QA đáp án, cân bằng, UI mọi trạng thái, hiệu năng máy thật, bộ cài, tập huấn giáo viên | cả đội | Đo trên máy phòng máy; PM ký bộ đề | 2 tuần |
| **M7 Sẵn sàng** | Nghiệm thu, runbook, chính sách dữ liệu, đo pilot, chạy thử khô | CL-1, CL-2 | Checklist G3 | 1 tuần |
| **Pilot** | 4–6 tuần tại lớp | PM, CL-1 hỗ trợ | Số liệu trước/sau, sự cố | 4–6 tuần |

## Gate

| Gate | Điều kiện qua | Quyết |
| --- | --- | --- |
| **G0a** ngày 1 | PM trả lời Q-01…Q-06 (đĩa, URP, Supabase, Gemini `neon`, repo, duyệt asset theo đợt) + Q-15 | PM |
| **G0b** cuối M0 | Mỗi agent hoàn thành ≥ 1 task qua đủ quy trình; CI xanh; spike S-01…S-04 có kết luận; GAME_RULES được PM duyệt; đĩa đạt T-001 | PM (CL-1 trình) |
| **GC** sau 3D-C | PM duyệt ảnh concept của **toàn bộ** asset 3D và màn UI (CONCEPT_BOARD) — chưa dựng model nào trước gate này (D-25) | PM |
| **G1a** sau 3D-1 | Bộ mẫu (đảo, 3 công trình, robot Xạ thủ, quái) trong Unity cạnh concept + bảng hiệu năng S-06 trên máy PM | PM |
| **G1** cuối M1 | Beauty shot ≥ 8/10 ArtCheck đặt cạnh concept; bộ model 3D đủ danh mục; 3 màn UI mẫu PM duyệt | PM |
| **G2** cuối M4 | Build Windows chạy luồng chính trên backend dev; ca G2 của ACCEPTANCE đạt; không lỗi chặn | PM |
| **G3** cuối M7 | Nghiệm thu đạt; bộ đề thật đã ký; sao lưu/khôi phục thử thành công; runbook + chính sách dữ liệu PM duyệt; chạy thử khô không lỗi chặn | PM |

## Đường găng

`G0a → T-010 GAME_RULES → S-03 → T-205a–c → T-305a–b → T-406b/T-408 → G2 → T-605/T-606 → M7`
Nhánh song song phải theo dõi: **nội dung** `T-601 → T-602 → T-608 → T-603` (phụ thuộc giáo viên) và **art** `T-120 → T-121…T-124 → S-06 → G1a → T-125…T-131 → T-108 → G1` (cũ: `T-101a–c → T-102 → T-103 (PM) → T-104 → T-106a–c → T-108 → T-115 (G1)`. Nếu G1 trễ, M4 dùng UXML khung theo Hợp đồng UI và thay giao diện sau.

## Nhịp làm việc

- Mỗi ngày làm việc: CL-1 xem TASKS, giao việc cho lane trống, gom câu hỏi PM theo lô, cập nhật HANDOFF.
- Mỗi mốc: demo ngắn cho PM (ảnh/video/build), cập nhật ROADMAP/RISKS, bài học vào `docs/ai/RETRO.md`.
