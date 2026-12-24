# ASHEN SANCTUM — Game Design Document (Milestone 1: Vertical Slice)

> **Thể loại:** 3D Isometric Dark Fantasy / Gothic Arena Survival (phong cách *Vampire Survivors* / *Brotato 3D*)  
> **Nền tảng mục tiêu:** PC (Windows / macOS) — Unity 3D (Built-in Render Pipeline, tương thích Unity 2022.3 LTS & Unity 6)  
> **Phương pháp sản xuất:** 100% Procedural 3D (Mesh, Material, Arena, VFX, Audio, UI khởi tạo hoàn toàn bằng code C#)  
> **Thời lượng một lượt chơi (Run):** ~4–5 phút (cao trào tại phút 3:30 với Final Boss)

---

## 1. Tầm Nhìn & Bầu Không Khí Gothic (Game Concept & Atmosphere)

### 1.1 Ý tưởng cốt lõi (High Concept)
Trong **Ashen Sanctum**, người chơi hóa thân thành **Ashen Warden** — người gác đền cuối cùng bị mắc kẹt trong sân thánh đường đổ nát giữa đêm **Nguyệt Thực Máu (Blood Eclipse)**. Trong vòng 5 phút, các binh đoàn vong linh, quỷ hầm mộ, tu sĩ huyết giáo và tượng đá ma ám tràn ra từ màn sương tro tàn. Người chơi phải không ngừng di chuyển, né đòn bằng **Shadow Dash**, để hệ thống vũ khí huyền bí tự động tung chiêu tiêu diệt kẻ địch, thu thập **Soul Shards** để thăng cấp và xây dựng tổ hợp trang bị (build) đủ sức đánh bại trùm cuối **Lord Malakor, The Ashen Archon**.

### 1.2 Phong cách thị giác & Bầu không khí (Dark Fantasy Gothic Pillars)
- **Kiến trúc sân đấu:** Sân trong nhà thờ Gothic kích thước **56m × 56m** (`ArenaHalfSize = 28f`, mặt sàn tại `y = 0`). Nền lát đá cuội cổ nứt vỡ, trung tâm khắc vòng ấn Nguyệt Thực phát sáng sắc đỏ sẫm, bao quanh bởi hàng cột đá Gothic, vòm cửa kính vỡ ở phía Bắc (`+Z`), hàng rào sắt rèn thoáng tầm nhìn ở phía Nam (`-Z`), và những chậu lửa hừng hực tỏa ánh sáng cam ấm tương phản với ánh trăng lạnh màu xanh tím.
- **Bảng màu tương phản cao (Readability-First Gothic Palette):**
  - *Nền môi trường tối:* Đá hắc diện (`#1B1920`), đá xám rêu (`#22202A`), sương mù tím đen (`#0B0910`).
  - *Điểm nhấn gameplay rực sáng (Emissive):* Huyết đỏ (`#E01E37`) cho Blood Scythe & đòn đánh nguy hiểm; Lục lam linh hồn (`#3BF4FB`) cho Soul Lanterns & EXP; Tím vực sâu (`#9D4EDD`) cho Abyssal Bolts; Vàng thánh quang (`#FFD166`) cho Cathedral Lightning; Cam lưu huỳnh (`#FF5E1A`) cho Cursed Flame.
- **Chuyển biến khí quyển:** Khi đồng hồ điểm **3:30** và Lord Malakor giáng lâm, ánh sáng và sương mù toàn sân đấu chuyển sâu sang sắc đỏ Nguyệt Thực Máu, đồng thời nền âm thanh Organ Gothic trầm tăng thêm tầng nhịp bass dồn dập.

---

## 2. Vòng Lặp Cốt Lõi & Điều Khiển (Core Loop & Controls)

### 2.1 Core Gameplay Loop
1. **Di chuyển & Thả diều (Kite & Evade):** Lách qua bầy quái đang khép vòng quanh 8 trụ đá chiến thuật của sân thánh đường; sử dụng **Shadow Dash** đúng thời điểm để vượt qua vòng vây hoặc né cầu huyết / đòn dậm đất của Boss.
2. **Tự động ngắm & Tấn công (Auto-Aim / Auto-Attack):** Toàn bộ vũ khí đã mở khóa tự động kích hoạt theo thời gian hồi chiêu (`Cooldown`), ưu tiên mục tiêu gần nhất hoặc vùng dày đặc nhất.
3. **Thu thập Soul Shards (EXP Gems):** Kẻ địch bị hạ gục rơi tinh thể linh hồn phát sáng; khi tiến vào bán kính hút (`PickupRadius`), tinh thể bay nhanh về phía nhân vật kèm hiệu ứng âm thanh leo cao độ theo chuỗi.
4. **Thăng cấp & Chọn thẻ Gothic (Level-Up Choice):** Đạt mốc EXP sẽ tạm dừng trận đấu (`Time.timeScale = 0`), mở bảng **Soul Ascension** gồm **3 thẻ nâng cấp ngẫu nhiên** (mở khóa vũ khí mới, nâng cấp vũ khí Lv 1–5, hoặc thu thập/nâng cấp Passive Relics Lv 1–5).
5. **Chinh phục Final Boss (3:30):** Đánh bại **Lord Malakor, The Ashen Archon** để kích hoạt **Chiến Thắng (Victory)** và xem bảng tổng kết lượt chơi.

### 2.2 Sơ đồ điều khiển (Controls)

| Thao tác | Phím điều khiển | Mô tả kỹ thuật |
| :--- | :--- | :--- |
| **Di chuyển 8 hướng** | `W A S D` hoặc `Phím mũi tên` | Di chuyển mượt trên mặt phẳng XZ (`MoveSpeed` cơ bản `6.5 m/s`), tự xoay hướng nhân vật mượt theo vector chạy. |
| **Shadow Dash** | `Space` hoặc `Left/Right Shift` | Lướt nhanh theo hướng đang di chuyển (hoặc hướng mặt) tốc độ `19.5 m/s` trong `0.22s` (~4.3m). Có **0.30s bất tử (i-frames)**, hiệu ứng bóng ma (`DashTrail`), hồi chiêu cơ bản `2.6s`. |
| **Chọn thẻ Level-Up** | `Click chuột` hoặc phím `1`, `2`, `3` | Chọn nhanh 1 trong 3 thẻ nâng cấp Gothic. |
| **Tạm dừng / Tiếp tục** | `Esc` | Chuyển đổi giữa trạng thái `Playing` và `Paused`. |
| **Tắt/Bật âm thanh nhanh** | `M` hoặc nút trên HUD | Bật/tắt toàn bộ âm thanh tổng hợp. |

### 2.3 Thông số cơ bản nhân vật (Player Base Stats)
- **Máu tối đa (Max HP):** `100`
- **Tốc độ di chuyển (Move Speed):** `6.5 m/s`
- **Bất tử sau trúng đòn (Hit i-frames):** `0.65s` (nhấp nháy hình ảnh + đẩy nhẹ khỏi nguồn sát thương)
- **Bán kính hút linh hồn (Pickup Radius):** `3.2m`
- **Bán kính va chạm (Collision Radius):** `0.55m`
- **Vũ khí khởi đầu:** `BloodScythe` (Lv 1)
- **Công thức EXP thăng cấp:**
  $$\text{EXP}_{\text{next}}(L) = \text{Round}\left(15 + (L - 1) \times 12 + (L - 1)^{1.35} \times 4\right)$$
  *(Lv 1→2: 15 EXP ~ 12 giây đầu; Lv 2→3: 31 EXP; Lv 3→4: 49 EXP; tạo nhịp thăng cấp dồn dập trong phút đầu để người chơi sớm có 2–3 vũ khí.)*

---

## 3. Kho Vũ Khí Gothic (5 Distinct Weapons — Lv 1–5)

Mỗi vũ khí đều có ngoại hình 3D procedural riêng, hiệu ứng VFX/SFX đặc trưng và thăng tiến rõ rệt về cảm giác uy lực từ Lv 1 đến Lv 5. Sát thương thực tế nhân với `DamageMultiplier`, thời gian hồi nhân với `CooldownMultiplier`.

### 3.1 Blood Scythe (`BloodScythe`) — Vũ khí khởi đầu
- **Bản sắc:** Phóng lưỡi hái trăng khuyết huyết đỏ xoay tròn về phía kẻ địch gần nhất, chém xuyên toàn bộ mục tiêu trên đường bay. Từ **Lv 3 trở lên**, lưỡi hái có hiệu ứng **Boomerang** quay ngược trở về nhân vật để gây sát thương lần hai!
- **Bảng thông số Lv 1–5:**

| Cấp | Sát thương | Hồi chiêu | Số lưỡi | Tầm / Bán kính chém | Đặc tính nâng cấp |
| :---: | :---: | :---: | :---: | :---: | :--- |
| **Lv 1** | 24 | 1.25s | 1 | Tầm 6.2m / R 1.35m | 1 lưỡi hái xuyên thẳng về mục tiêu gần nhất |
| **Lv 2** | 30 | 1.15s | 2 | Tầm 6.6m / R 1.45m | Phóng 2 lưỡi hái hình quạt lệch góc 24° |
| **Lv 3** | 38 | 1.05s | 2 | Tầm 7.2m / R 1.55m | **Boomerang:** Lưỡi hái uốn vòng quay về người chơi |
| **Lv 4** | 46 | 0.95s | 3 | Tầm 7.8m / R 1.65m | Quạt 3 lưỡi hái Boomerang càn quét rộng |
| **Lv 5** | 58 | 0.85s | 4 | Tầm 8.5m / R 1.80m | Bão 4 đại lưỡi hái huyết thực càn quét diện rộng |

### 3.2 Soul Lanterns (`SoulOrbs`) — Đèn Lồng Linh Hồn
- **Bản sắc:** Triệu hồi các quả cầu linh hồn xanh-vàng xoay liên tục quanh người chơi, tạo vòng bảo vệ chặt chém và đẩy nhẹ kẻ địch chạm phải (mỗi mục tiêu nhận sát thương mỗi `0.45s` trên cùng quỹ đạo).
- **Bảng thông số Lv 1–5:**

| Cấp | Sát thương / chạm | Tốc độ xoay (°/s) | Số cầu | Bán kính quỹ đạo | Đặc tính nâng cấp |
| :---: | :---: | :---: | :---: | :---: | :--- |
| **Lv 1** | 16 | 150°/s | 2 | 2.6m | 2 đèn lồng hộ thể đối xứng |
| **Lv 2** | 20 | 175°/s | 3 | 2.8m | +1 đèn lồng & tăng tốc độ xoay |
| **Lv 3** | 25 | 200°/s | 4 | 3.0m | Vòng 4 đèn lồng phòng thủ vững chắc |
| **Lv 4** | 31 | 230°/s | 5 | 3.2m | 5 đèn lồng xoay nhanh nghiền nát bầy quái áp sát |
| **Lv 5** | 40 | 265°/s | 6 | 3.45m | Bão 6 linh hồn thánh đường bất khả xâm phạm |

### 3.3 Abyssal Bolts (`AbyssalBolts`) — Tiễn Vực Sâu
- **Bản sắc:** Tự động bắn loạt đạn ma thuật tím đen có khả năng truy đuổi (`Homing`) vào mục tiêu gần nhất. Tốc độ bắn cao, cực mạnh khi hạ gục Acolyte hoặc dồn sát thương đơn mục tiêu vào Boss.
- **Bảng thông số Lv 1–5:**

| Cấp | Sát thương | Hồi chiêu | Số tia / loạt | Xuyên (Pierce) | Đặc tính nâng cấp |
| :---: | :---: | :---: | :---: | :---: | :--- |
| **Lv 1** | 18 | 0.95s | 2 | 1 | Loạt 2 tia truy đuổi mục tiêu gần nhất |
| **Lv 2** | 22 | 0.85s | 3 | 1 | Loạt 3 tia bắn liên thanh nhanh hơn |
| **Lv 3** | 27 | 0.78s | 4 | 2 | Xuyên qua 2 mục tiêu, lực truy đuổi mạnh hơn |
| **Lv 4** | 33 | 0.70s | 5 | 2 | Mưa 5 tia vực sâu áp chế đàn quái |
| **Lv 5** | 42 | 0.60s | 6 | 3 | Loạt 6 tia xuyên 3 kẻ địch với tốc độ siêu thanh |

### 3.4 Cathedral Lightning (`CathedralLightning`) — Thiên Lôi Thánh Đường
- **Bản sắc:** Gọi những cột sét vàng-đỏ thánh nộ giáng thẳng từ bầu trời xuống các kẻ địch ngẫu nhiên trong phạm vi `13m`, tạo sóng xung kích nổ AoE và làm choáng nhẹ (knockback hướng tâm).
- **Bảng thông số Lv 1–5:**

| Cấp | Sát thương AoE | Hồi chiêu | Số cột sét | Bán kính nổ | Đặc tính nâng cấp |
| :---: | :---: | :---: | :---: | :---: | :--- |
| **Lv 1** | 42 | 2.30s | 1 | 2.4m | 1 tia thiên lôi nổ lan sát thương lớn |
| **Lv 2** | 52 | 2.10s | 2 | 2.6m | Giáng liên tiếp 2 cột sét xuống kẻ địch |
| **Lv 3** | 64 | 1.90s | 3 | 2.9m | 3 cột sét mở rộng vùng sóng xung kích |
| **Lv 4** | 78 | 1.70s | 4 | 3.2m | Cơn thịnh nộ 4 tia sét càn quét cụm đông |
| **Lv 5** | 96 | 1.50s | 5 | 3.6m | Bão 5 đại thiên lôi thiêu rụi toàn sân |

### 3.5 Cursed Flame (`CursedFlame`) — Hỏa Độc Nguyền Rủa
- **Bản sắc:** Ném lọ thủy tinh chứa lửa địa ngục theo đường vòng cung về phía cụm kẻ địch gần đó; khi chạm đất vỡ tung tạo thành **vũng lửa lưu huỳnh (Brimstone Pool)** cháy âm ỉ gây sát thương theo thời gian (`DoT` mỗi `0.40s`). Tuyệt vời để kiểm soát khu vực khi thả diều!
- **Bảng thông số Lv 1–5:**

| Cấp | Sát thương / tick (0.4s) | Hồi chiêu | Số lọ | Bán kính vũng | Thời gian cháy |
| :---: | :---: | :---: | :---: | :---: | :---: |
| **Lv 1** | 10 (25 DPS) | 2.80s | 1 | 2.3m | 3.5s |
| **Lv 2** | 13 (32.5 DPS) | 2.60s | 1 | 2.7m | 4.2s |
| **Lv 3** | 16 (40 DPS) | 2.40s | 2 | 3.0m | 4.6s |
| **Lv 4** | 20 (50 DPS) | 2.20s | 2 | 3.3m | 5.2s |
| **Lv 5** | 26 (65 DPS) | 2.00s | 3 | 3.7m | 5.8s |

---

## 4. Cổ Vật Bị Động (5 Passive Relics — Lv 1–5)

Mỗi Cổ Vật có thể nâng từ Lv 1 đến Lv 5, cộng dồn trực tiếp vào `PlayerStats`:

| Cổ vật (`RelicType`) | Tên hiển thị | Hiệu ứng mỗi cấp | Tổng cộng tại Lv 5 |
| :--- | :--- | :--- | :--- |
| `VampiricChalice` | **Vampiric Chalice** | `+25 Max HP` (hồi ngay 25 HP khi nâng) & `+4%` tỷ lệ hút `2 HP` khi hạ kẻ địch | `+125 Max HP` (225 HP), `20%` tỷ lệ hút máu |
| `ShadowBoots` | **Shadow Boots** | `+10% Move Speed` & `-0.28s` hồi chiêu Dash | `+50% Move Speed` (9.75 m/s), Dash hồi `1.20s` |
| `ExecutionerSeal` | **Executioner's Seal** | `+18%` sát thương toàn bộ vũ khí | `+90%` tổng sát thương (`1.90x`) |
| `HourglassOfAsh` | **Hourglass of Ash** | `-9%` thời gian hồi chiêu / tăng tốc độ tấn công | `-45%` Cooldown (`0.55x`, tốc độ đánh gần gấp đôi) |
| `SoulMagnet` | **Soul Magnet** | `+1.1m` bán kính hút EXP & `+14%` lượng EXP nhận được | `8.7m` tầm hút, `+70%` EXP thu được |

> **Cơ chế dự phòng khi đạt tối đa (Max-Out Fallback):** Nếu người chơi nâng tối đa gần hết cả 5 vũ khí và 5 cổ vật, các ô thẻ còn trống sẽ hiển thị **Sanctum Elixir** (`EmergencyHeal`): hồi lập tức `40% Max HP` và tăng vĩnh viễn `+8%` sát thương.

---

## 5. Danh Sách Kẻ Địch & Trùm Cuối (5 Archetypes + 1 Boss)

| Loại (`EnemyType`) | Tên & Hình dáng 3D | HP gốc | Tốc độ | Sát thương | Kháng đẩy lùi | EXP | Hành vi chiến đấu |
| :--- | :--- | :---: | :---: | :---: | :---: | :---: | :--- |
| `SkeletonThrall` | **Skeleton Thrall** — Chiến binh xương cầm rìu rỉ | 30 | 3.1 m/s | 9 | 0% | 3 (Tier 0) | Áp sát đều đặn theo bầy đông, gây áp lực vòng vây. |
| `CryptGhoul` | **Crypt Ghoul** — Quỷ hầm mộ gù lưng xanh xám | 19 | 5.1 m/s | 8 | 0% | 3 (Tier 0) | Lao nhanh cắt góc buộc người chơi luôn di chuyển hoặc Dash. |
| `BloodAcolyte` | **Blood Acolyte** — Tu sĩ áo choàng đỏ sẫm lơ lửng | 42 | 2.6 m/s | 11 (đạn) | 15% | 6 (Tier 1) | Giữ khoảng cách `7.5–10m`, dừng nhẹ và bắn cầu huyết đỏ tốc độ `9.5 m/s` (né được). |
| `IronGargoyle` | **Iron Gargoyle** — Tượng đá có cánh giáp sắt to lớn | 125 | 2.2 m/s | 18 | 75% | 12 (Tier 2) | Xe tăng chậm nhưng cực trâu, khó bị đẩy lùi, ép đổi hướng thả diều. |
| `WraithStalker` | **Wraith Stalker** — Oan hồn lam tím lướt sát mặt đất | 55 | 4.3 m/s | 13 | 30% | 8 (Tier 1) | Lướt vòng cung bên sườn (`Flank Offset`) chặn đường rút lui của người chơi. |
| `BossMalakor` | **LORD MALAKOR, THE ASHEN ARCHON** — Chúa tể khổng lồ mang vương miện hắc kim & áo choàng huyết thực | **3,200** | 3.4 m/s | 24 (chạm) / 16 (cầu) / 30 (dậm) | **100%** | — (Victory) | Xuất hiện tại **3:30** với thanh máu Boss trên đỉnh màn hình, thông báo bi tráng và 2 kỹ năng đặc trưng. |

### Chi tiết kỹ năng Trùm Cuối — Lord Malakor, The Ashen Archon
1. **Crimson Eclipse Nova (Vòng Cầu Nguyệt Thực):** Mỗi `5.5s` (giảm còn `4.0s` khi dưới 50% HP), Malakor dừng `0.45s` tích tụ năng lượng rồi phóng ra vòng tròn **10 cầu huyết đỏ** (**14 cầu** khi dưới 50% HP) bay tỏa ra 360° với tốc độ `8.8 m/s`, người chơi phải luồn lách qua khe hở hoặc Shadow Dash xuyên qua.
2. **Ashen Cataclysm Slam (Thiên Thạch Tro Tàn):** Mỗi `7.5s` (giảm còn `5.5s` khi dưới 50% HP), Malakor chiếu vòng cảnh báo đỏ rực (`BossSlamTelegraph`, bán kính `4.6m`) ngay dưới vị trí người chơi trong `1.25s`, sau đó giáng chấn động nổ (`BossSlamExplosion`) gây `30` sát thương và rung màn hình dữ dội nếu người chơi không kịp thoát ra ngoài.
3. **Blood Frenzy (sau 5:00):** Nếu trận chiến kéo dài quá mốc `5:00`, Nguyệt Thực đạt đỉnh khiến Malakor tăng `+25%` tốc độ di chuyển và giảm `20%` hồi chiêu cho đến khi bị hạ gục.

---

## 6. Bảng Nhịp Độ Wave 5 Phút (5-Minute Wave Pacing Table)

| Giai đoạn | Thời gian | Tên Wave | Tỷ lệ xuất hiện quái | Chu kỳ spawn | Tối đa trên sân | Hệ số HP | Hệ số DMG | Mục tiêu trải nghiệm |
| :---: | :---: | :--- | :--- | :---: | :---: | :---: | :---: | :--- |
| **Wave 1** | `0:00 – 0:55` | *The Stirring Crypt* | 85% Skeleton, 15% Ghoul | `1.10s` | 28 | `1.00x` | `1.00x` | Làm quen di chuyển, Dash, cảm giác chém Blood Scythe và đạt Lv 3–4 nhanh. |
| **Wave 2** | `0:55 – 1:50` | *Risen Choir* | 45% Skeleton, 30% Ghoul, 25% Acolyte | `0.88s` | 42 | `1.25x` | `1.05x` | Xuất hiện đạn tầm xa từ Acolyte; có đợt tràn nhỏ lúc `1:25` (+8 Ghoul). |
| **Wave 3** | `1:50 – 2:45` | *Stone & Shadow* | 25% Ghoul, 25% Acolyte, 25% Gargoyle, 25% Wraith | `0.74s` | 56 | `1.55x` | `1.15x` | Áp lực đa dạng: Gargoyle cản đường, Wraith bọc sườn; build bắt đầu thành hình. |
| **Wave 4** | `2:45 – 3:30` | *Eclipse Rising* | 15% Skeleton, 20% Ghoul, 20% Acolyte, 20% Gargoyle, 25% Wraith | `0.60s` | 70 | `1.85x` | `1.25x` | Cao trào trước Boss, lượng EXP dồi dào giúp đẩy vũ khí chủ lực lên Lv 4–5. |
| **Wave 5 (BOSS)** | `3:30 – 5:00+` | *Blood Eclipse: Lord Malakor* | **Lord Malakor** + quân hộ tống (40% Skeleton, 30% Ghoul, 30% Acolyte) | `1.65s` (hộ tống) | 34 + Boss | `2.00x` (hộ tống) | `1.25x` | Đại chiến trùm cuối: né Nova & Cataclysm Slam, hạ Malakor để chiến thắng! |

---

## 7. Trải Nghiệm Âm Thanh, Phản Hồi & UI (Juice & Polish)

- **Game Feel / Juice:**
  - *Hit Flash:* Quái trúng đòn chớp sáng trắng `0.09s` kèm số sát thương bay nổi (`FloatingTextManager`), số lớn màu vàng-cam cho đòn uy lực.
  - *Camera Shake:* Rung nhẹ khi chém trúng số đông hoặc bị đánh; rung mạnh khi Thiên Lôi giáng xuống, Boss xuất hiện, và Boss tung Cataclysm Slam.
  - *Procedural Gothic Audio:* Tổng hợp trực tiếp bằng sóng DSP — tiếng vung lưỡi hái sắc lạnh, tiếng tia ma thuật, tiếng sấm nổ trầm, tiếng tinh thể EXP cao dần theo chuỗi nhặt, chuông trầm Gothic báo Boss xuất hiện, và nền nhạc Organ tối (D Minor Drone) chuyển sắc độ khi vào pha Boss.
- **Giao diện (Gothic UI):**
  - **Màn hình Tiêu đề (Title):** Hiển thị trực tiếp sân thánh đường 3D xoay nhẹ phía sau lớp phủ tối trang nhã, tiêu đề **ASHEN SANCTUM**, bảng hướng dẫn phím ngắn gọn và nút **ENTER THE SANCTUM**.
  - **HUD trong trận:** Thanh máu + Thanh hồi Dash + Danh sách vũ khí/cổ vật đang sở hữu (góc trái trên); Đồng hồ 05:00 + Tên Wave + Thanh máu Boss (giữa trên); Số quái tiêu diệt + Nút Tạm dừng/Âm thanh (góc phải trên); Thanh EXP chạy hết cạnh dưới.
  - **Màn hình Level-Up / Pause / Victory / Game Over:** Trình bày rõ ràng, nút bấm có hiệu ứng hover, chơi lại ngay lập tức không tải lại scene (`ResetForNewRun()`).
