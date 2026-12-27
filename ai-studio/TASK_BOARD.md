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
| T-11 | Cài Unity 6.3 LTS + iOS Support, biên dịch thật (sửa 1 lỗi `VerticalWrapMode`), xuất Xcode & build thành công `AshenSanctum-v0.1.0-unsigned.ipa` (31 MB) trên Cloud Mac | `Orchestrator + Cloud Mac` | DONE |

## Sprint 3: Blood Eclipse Overdrive v0.2.0 (Âm thanh `.wav` Giao hưởng thật + Khí quyển Mưa máu/Sấm chớp + HDR Bloom + VFX & Combat Bùng nổ)

| ID | Nhiệm vụ | Agent phụ trách | Trạng thái |
|---|---|---|---|
| T-12 | Mở rộng `GameEnums.cs` & `GameEvents.cs` cho Storm Flash, Weather, Hitstop, FOV Punch, Crit & Kill-Streak | `Orchestrator` | DONE |
| T-13 | Phòng thu DSP Node.js xuất **31 file `.wav` Stereo thật** (3 stem nhạc Dark Orchestral + Choir + War Drums & 28 SFX đa biến thể có Reverb thánh đường) + Mixer động 3 lớp | `audio-composer-agent` | DONE |
| T-14 | Nâng cấp sân đấu Gothic: Bão tro → Mưa máu xối xả, Sấm chớp lóe sáng đổ bóng toàn sân khi chuyển Wave/Boss, Lửa đuốc rực 3x & HDR Emissive | `atmosphere-weather-agent` | DONE |
| T-15 | Shader `GothicBloom.shader` (HDR GPU Dual-Pass Bloom cho iOS Metal), `IsometricCamera` FOV Zoom Punch & `CombatJuiceManager` (Micro-Hitstop & Kill-Streak) | `camera-postfx-agent` | DONE |
| T-16 | Bùng nổ `VFXManager`: 16 Dynamic Point Lights, Bóng ma 3D khi Shadow Dash, Sét phân nhánh 3D, Xác quái vỡ tung 3D + vệt máu cháy & chữ Crit nảy lớn | `vfx-explosion-agent` | DONE |
| T-17 | Chí mạng + Nổ Linh Hồn dây chuyền (`SoulDetonation`), nâng cấp 5 vũ khí, sấm sét chuyển Wave, rung Haptic Boss iOS & bảng Combo Blood Frenzy trên HUD | `combat-overdrive-ui-agent` | DONE |
| T-18 | Kiểm định biên dịch thật trên Unity 6.3 LTS (0 lỗi, Metal shader pass), đẩy Cloud Mac build `AshenSanctum-v0.2.0-unsigned.ipa` (34.4 MB) & tải về `d:\game tbe\builds\` | `Orchestrator + Cloud Mac` | DONE |

## Sprint 4: Seven Deadly Sins & Megabonk Ascension v0.3.0

| ID | Nhiệm vụ | Agent phụ trách | Trạng thái |
|---|---|---|---|
| T-19 | Chốt hợp đồng kiến trúc v0.3.0 (`ARCHITECTURE_V030.md`) & mở rộng `GameEnums`/`GameEvents` | `Orchestrator` | DONE |
| T-20 | 7 Tướng Thất Hình Đại Tội, lưu Bạc vĩnh viễn (`PlayerPrefs`), 7 Lõi Hiếm & hệ thống nâng cấp Tiến Hóa | `sin-heroes-meta-agent` | DONE |
| T-21 | 2 vũ khí mới (`BloodChains`, `FrostMire`) + 7 Tiến Hóa MAX Lv 5 "Phá Màn Hình" | `weapons-evolution-agent` | DONE |
| T-22 | Bảng màu sáng rõ kiểu *Hades/Torchlight*, mở rộng bản đồ `110m × 110m` & 3 tông màu Ải | `hades-visuals-arena-agent` | DONE |
| T-23 | 4 loại Trụ Megabonk, Rương Báu, Cổng 3 Ải + Endless Mode, Quái Tinh Anh & 3 Boss đa pha | `world-megabonk-agent` | DONE |
| T-24 | Model 3D riêng 7 Đại Tội, 2 Boss mới, Trụ/Rương/Cổng 2.5D có cột sáng, VFX Tiến Hóa & Audio hooks | `vfx-models-audio-agent` | DONE |
| T-25 | Màn hình Chọn 7 Tướng, HUD 2.5D có la bàn chỉ hướng Rương/Trụ/Cổng & 3 modal Trụ/Rương/Endless | `megabonk-ui-hud-agent` | DONE |
| T-26 | Biên dịch Unity 6.3 LTS (0 lỗi/0 cảnh báo), đẩy Cloud Mac build `AshenSanctum-v0.3.0-unsigned.ipa` & tải về máy | `Orchestrator + Cloud Mac` | IN_PROGRESS |

## Ý tưởng gợi ý cho Milestone 2 (Bạn chỉ cần nhắn để Studio tự làm)
- Thêm hệ thống chọn 3 nhân vật khởi đầu (Thợ Săn Tro Tàn / Pháp Sư Huyết Nguyệt / Hiệp Sĩ Đen)
- Thêm cơ chế Tiến Hóa Vũ Khí (Weapon Evolution) khi đạt Lv 5 + Di vật tương ứng
- Thêm Rương Kho Báu rơi từ quái Tinh Anh & hệ thống nâng cấp vĩnh viễn ngoài trận (Meta Progression)
- Thêm Màn 2 (Hầm Mộ Băng Giá) và Boss mới
