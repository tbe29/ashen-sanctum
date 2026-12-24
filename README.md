# ASHEN SANCTUM — Unity 3D Dark Fantasy Arena Survival

Dự án game 3D Isometric Dark Fantasy / Gothic sinh tồn (phong cách *Vampire Survivors / Brotato 3D*) được xây dựng hoàn toàn tự động bởi **AI Game Studio 5-Agent** (100% procedural 3D, hiệu ứng VFX, giao diện và âm thanh tổng hợp PCM — không cần file ngoài, không cần kéo thả trong Unity).

## Cách mở và chơi ngay (không cần biết code)

1. **Cài Unity Hub & Unity Editor (nếu máy chưa có):**
   - Tải **Unity Hub** tại `https://unity.com/download` và cài đặt.
   - Mở Unity Hub → mục **Installs** → **Install Editor** → chọn **Unity 2022.3 LTS** hoặc **Unity 6** (chỉ cần bản mặc định cho Windows, không cần chọn module phụ).
2. **Mở dự án game:**
   - Trong Unity Hub → mục **Projects** → bấm **Add** → **Add project from disk** → chọn thư mục:
     `d:\game tbe\AshenSanctum`
   - Bấm mở dự án (nếu dùng Unity 6 sẽ có hộp thoại nâng cấp dự án, cứ bấm **Continue / Confirm**).
3. **Bấm Play để chơi:**
   - Mở cảnh `Assets/Scenes/MainArena.unity` (hoặc trên thanh menu trên cùng chọn **Ashen Sanctum → Play Ashen Sanctum**).
   - Bấm nút **Play (▶)** và tận hưởng game!

## Phím điều khiển trong game
- **W A S D** hoặc **Phím mũi tên:** Di chuyển
- **Space** hoặc **Shift:** Lướt né bóng tối (*Shadow Dash*, có khoảnh khắc bất tử)
- **Tự động ngắm & đánh:** Toàn bộ vũ khí & phép thuật tự động khai hỏa
- **1 / 2 / 3** (hoặc click chuột): Chọn thẻ nâng cấp khi lên cấp
- **Esc:** Tạm dừng & xem chỉ số nhân vật
- **M:** Bật / Tắt âm thanh

## Cấu trúc Workspace
- `AshenSanctum/` — Dự án Unity 3D hoàn chỉnh (27 script C#, 2 scene, cấu hình Unity sẵn sàng)
- `ai-studio/` — Hệ thống điều phối 5 AI Agent (`STUDIO_SYSTEM.md`, `AGENT_ROSTER.json`, `TASK_BOARD.md`)
- `docs/` — Tài liệu thiết kế game (`GDD.md`), kiến trúc C# (`ARCHITECTURE.md`) và báo cáo kiểm định (`QA_REPORT.md`)
