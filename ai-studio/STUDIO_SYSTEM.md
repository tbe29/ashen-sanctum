# AI Game Studio — Hệ Thống Điều Phối Multi-Agent

Hệ thống này biến Antigravity thành một **Studio làm game tự động** gồm 1 Điều phối viên (Orchestrator) và 5 AI Agent chuyên trách. Bạn chỉ cần mô tả ý tưởng hoặc yêu cầu bằng tiếng Việt bình thường — điều phối viên sẽ tự phân rã việc, giao cho các agent chạy song song, và kiểm định trước khi bàn giao.

## Sơ đồ phối hợp Agent

```
                 [ BẠN — Game Director ]
                           │ (Yêu cầu bằng tiếng Việt)
                           ▼
             [ Orchestrator — Antigravity ]
                           │
        ┌──────────────────┼──────────────────┐
        ▼                  │                  ▼
[1. Game Designer]         │         [5. QA & Reviewer]
 (GDD, cân bằng,           │          (Kiểm tra compile,
  hợp đồng API C#)         │           logic, edge-case)
        │                  │                  ▲
        ▼                  ▼                  │
   ┌─────────────┬──────────────────┬─────────────────┐
   ▼             ▼                  ▼                 │
[2. Core Eng] [3. Art/VFX/Audio] [4. UI & Scene Eng] ─┘
 (Gameplay,    (3D Procedural,    (UI Gothic, Bootstrap,
  AI, Boss,     Lighting, VFX,     Unity Project/Scene,
  Vũ khí)       Âm thanh PCM)      Editor Setup)
```

## Quy trình sản xuất mỗi tính năng (Sprint Loop)
1. **Thiết kế & Chốt hợp đồng (`game-designer`):** Cập nhật `docs/GDD.md` và `docs/ARCHITECTURE.md` (chốt tên class, namespace, event, chỉ số cân bằng).
2. **Triển khai song song (`core-engineer`, `art-vfx-engineer`, `ui-scene-engineer`):** Mỗi agent sở hữu thư mục riêng trong `AshenSanctum/Assets/Scripts/`, tránh xung đột file.
3. **Kiểm định & Tự sửa lỗi (`qa-reviewer`):** Soát toàn bộ C#, kiểm tra tương thích Unity 2022.3 LTS / Unity 6, kiểm tra liên kết GUID/Scene/EventSystem và sửa ngay mọi lỗi tìm thấy.
4. **Cập nhật bảng công việc (`ai-studio/TASK_BOARD.md`):** Ghi lại trạng thái bản build và đề xuất bước phát triển tiếp theo.

## Cách bạn điều khiển Studio trong các lần chat tiếp theo
Bạn không cần biết code — chỉ cần nói những câu như:
- *"Gọi team thêm 2 vũ khí phép thuật mới kiểu gọi dơi hút máu và lưỡi hái xoay"*
- *"Làm thêm Boss màn 2 tên là Nữ Hoàng Xương và cho rơi rương nâng cấp"*
- *"Game hơi khó ở phút thứ 2, gọi team cân bằng lại quái và tăng tốc độ nhặt EXP"*
- *"Nâng cấp đồ họa sân đấu thêm mưa máu, sấm chớp và cột đá đẹp hơn"*
- *"Tạo thêm chế độ chọn nhân vật đầu game (Thợ Săn / Pháp Sư / Hiệp Sĩ Đen)"*
