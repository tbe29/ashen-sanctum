# Ashen Sanctum — Bảng Nhiệm Vụ AI Studio (Milestone 1: Playable Vertical Slice)

| ID | Nhiệm vụ | Agent phụ trách | Trạng thái |
|---|---|---|---|
| T-01 | Thiết kế GDD đầy đủ (Cốt truyện, 5 Vũ khí, 5 Di vật, 5 Quái + Boss, Wave 5 phút) | `game-designer` | DONE |
| T-02 | Chốt hợp đồng kiến trúc C# (`docs/ARCHITECTURE.md`) để 3 team code song song | `game-designer` | DONE |
| T-03 | Xây dựng Core Engine, Player, 5 Vũ khí tự đánh, Quái, Boss, Wave, EXP & Nâng cấp | `core-engineer` | DONE |
| T-04 | Xây dựng Sân đấu Gothic 3D, Model 3D Low-poly Procedural, VFX & Âm thanh PCM | `art-vfx-engineer` | DONE |
| T-05 | Xây dựng UI Dark Fantasy, GameBootstrap tự động & Dự án Unity hoàn chỉnh | `ui-scene-engineer` | DONE |
| T-06 | Soát lỗi toàn dự án (phát hiện & tự sửa 12 lỗi biên), xác minh Unity 2022.3 / Unity 6 | `qa-reviewer` | DONE |

## Sprint 2: Điều khiển cảm ứng iOS & Hệ thống tự động xuất `.ipa` trên Cloud Mac

| ID | Nhiệm vụ | Agent phụ trách | Trạng thái |
|---|---|---|---|
| T-07 | Tạo `MobileInputBridge.cs` & tích hợp di chuyển analog + Shadow Dash cảm ứng vào `PlayerController.cs` | `core-engineer` | DONE |
| T-08 | Xây dựng Joystick ảo đa chạm, nút DASH vòng tròn 360°, `SafeAreaFitter`, `link.xml` chống IL2CPP stripping & 60 FPS | `ui-scene-engineer` | DONE |
| T-09 | Tạo `BuildIOS.cs`, workflow GitHub Actions Cloud macOS đóng gói unsigned `.ipa` & hướng dẫn tiếng Việt | `ios-build-engineer` | DONE |
| T-10 | Kiểm định Sprint 2 (tự phát hiện & sửa 7 lỗi gồm deprecated activation action, xoay ngang 2 chiều, Apple Silicon `usymtoolarm64`) | `qa-reviewer` | DONE |

## Ý tưởng gợi ý cho Milestone 2 (Bạn chỉ cần nhắn để Studio tự làm)
- Thêm hệ thống chọn 3 nhân vật khởi đầu (Thợ Săn Tro Tàn / Pháp Sư Huyết Nguyệt / Hiệp Sĩ Đen)
- Thêm cơ chế Tiến Hóa Vũ Khí (Weapon Evolution) khi đạt Lv 5 + Di vật tương ứng
- Thêm Rương Kho Báu rơi từ quái Tinh Anh & hệ thống nâng cấp vĩnh viễn ngoài trận (Meta Progression)
- Thêm Màn 2 (Hầm Mộ Băng Giá) và Boss mới
