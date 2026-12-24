# Hướng dẫn xuất file `.ipa` cho iPhone tự động trên Cloud (Không cần Mac, không cần cài Unity, không cần biết code)

Hướng dẫn này giúp bạn đứng trên máy tính **Windows** bình thường, sử dụng máy chủ miễn phí của **GitHub Actions** (Linux + Cloud macOS Xcode) để tự động biên dịch game **Ashen Sanctum** ra file cài đặt iOS thật (**`AshenSanctum-v0.1.0-unsigned.ipa`**) cài trực tiếp lên iPhone / iPad qua **Sideloadly**, **AltStore**, **TrollStore** hoặc **ESign**.

> **Ưu điểm:**
> - **0 đồng chi phí:** Không cần máy Mac, không cần tài khoản Apple Developer ($99/năm).
> - **Không cần cài Unity trên Windows:** Toàn bộ Unity 2022.3 LTS và Xcode chạy tự động trên đám mây.
> - **Làm 1 lần dùng mãi mãi:** Chỉ cần thiết lập Bước 1 và Bước 2 một lần duy nhất; về sau mỗi khi muốn xuất file `.ipa` mới chỉ cần bấm 1 nút!

---

## Bước 1: Tạo kho lưu trữ (Repository) GitHub miễn phí & tải thư mục game lên

1. Truy cập `https://github.com`, đăng nhập (hoặc tạo tài khoản GitHub miễn phí).
2. Bấm dấu **`+`** ở góc trên bên phải → chọn **New repository**.
3. Đặt tên repo tùy thích, ví dụ: `ashen-sanctum`.
4. **Rất quan trọng — Chọn chế độ `Public`:**
   - Với kho **Public**, GitHub Actions chạy máy chủ Linux và **macOS miễn phí hoàn toàn, không giới hạn số phút**.
   - Nếu chọn **Private**, tài khoản miễn phí chỉ có 2.000 phút/tháng và máy macOS bị tính hệ số **×10** (1 lần build 6 phút macOS bị trừ tới 60 phút!).
   - *Yên tâm về bảo mật:* Mật khẩu và file License Unity ở Bước 2 được lưu trong mục **Secrets** (GitHub mã hóa kín tuyệt đối, người ngoài không thể xem kể cả khi repo là Public).
5. Bấm **Create repository**.

### Đẩy thư mục `d:\game tbe` lên GitHub

Chọn **1 trong 2 cách** dưới đây (khuyên dùng **Cách A** nếu bạn chưa từng dùng lệnh):

#### Cách A — Dùng GitHub Desktop (Chỉ bấm chuột, dễ nhất)
1. Tải và cài **GitHub Desktop** tại `https://desktop.github.com`, sau đó đăng nhập tài khoản GitHub của bạn.
2. Vào menu **File → Add local repository...** → chọn đường dẫn `d:\game tbe`.
   - Nếu hiện thông báo *"This directory does not appear to be a Git repository"*, bấm vào dòng màu xanh **create a repository** → giữ nguyên đường dẫn → bấm **Create Repository**.
3. Ở góc dưới bên trái, gõ tên commit bất kỳ (ví dụ `Initial Ashen Sanctum`) → bấm **Commit to main**.
4. Bấm nút **Publish repository** ở thanh trên cùng:
   - Nhớ **bỏ dấu tick** ở ô *"Keep this code private"* để giữ chế độ **Public** (miễn phí Cloud macOS).
   - Bấm **Publish repository** và chờ tải lên xong.

#### Cách B — Dùng lệnh Git trong PowerShell (nếu máy đã cài Git)
Mở PowerShell, chạy lần lượt các lệnh sau (thay `TEN_GITHUB_CUA_BAN` bằng tên tài khoản GitHub của bạn):

```powershell
cd "d:\game tbe"
git init
git branch -M main
git add .
git commit -m "Initial Ashen Sanctum iOS CI pipeline"
git remote add origin https://github.com/TEN_GITHUB_CUA_BAN/ashen-sanctum.git
git push -u origin main
```

*(File `.gitignore` đã được cấu hình sẵn để tự động bỏ qua thư mục nặng của Unity và chặn không cho đẩy nhầm file License `.alf` / `.ulf` lên mạng.)*

---

## Bước 2: Lấy file License Unity Personal miễn phí

Bạn cần 1 tài khoản Unity miễn phí (nếu chưa có, đăng ký miễn phí tại `https://id.unity.com`). Chọn **1 trong 2 cách** dưới đây để lấy file `.ulf` (khuyên dùng **Cách 1** theo chuẩn mới nhất của GameCI v4):

### Cách 1 (Khuyên dùng — Chuẩn GameCI v4, không cần cài bộ Unity Editor 10 GB!)
1. Tải và cài **Unity Hub** (chỉ ~150 MB, **không cần** cài Unity Editor!) tại `https://unity.com/download`.
2. Mở **Unity Hub** → đăng nhập tài khoản Unity miễn phí của bạn.
3. Vào **Preferences (⚙️) → Licenses → Add → Get a free personal license** (bấm xác nhận để Unity Hub tạo file license trên máy).
4. Mở File Explorer, dán đường dẫn sau vào thanh địa chỉ để lấy file **`Unity_lic.ulf`**:
   - **Windows:** `C:\ProgramData\Unity\Unity_lic.ulf`
   - **macOS:** `/Library/Application Support/Unity/Unity_lic.ulf`
5. *(Khuyên làm)* Sau khi copy xong file `Unity_lic.ulf`, bạn có thể **Sign out** khỏi Unity Hub để giải phóng slot license cho máy chủ Cloud.

### Cách 2 (Dự phòng — Tạo file `.alf` trực tiếp trên Cloud GitHub)
1. Mở trang repo GitHub của bạn → bấm vào tab **Actions** ở thanh menu trên cùng.
   *(Nếu GitHub hỏi có bật Actions không, bấm nút xanh **I understand my workflows, go ahead and enable them**.)*
2. Ở cột danh sách bên trái, bấm chọn **`Generate Unity Manual Activation File (.alf)`**.
3. Bấm nút **`Run workflow`** ở góc phải → bấm tiếp nút xanh **`Run workflow`** để xác nhận.
4. Chờ khoảng **1–2 phút** cho đến khi dòng chạy hiện **dấu tích xanh (✅)** → tải artifact **`unity-activation-alf`** → giải nén lấy file `Unity_v2022.3.40f1.alf`.
5. Truy cập `https://license.unity3d.com/manual`, tải file `.alf` lên để đổi sang file **`.ulf`**. *(Lưu ý: Nếu cổng web Unity chỉ cho phép kích hoạt thủ công với bản Pro/Enterprise, hãy dùng **Cách 1** ở trên cho tài khoản Personal miễn phí.)*

### Dán file `.ulf` vào mục bí mật (Secrets) trên GitHub:
1. Nhấp chuột phải vào file **`.ulf`** vừa lấy được → chọn **Open with → Notepad**.
2. Bấm **Ctrl + A** (chọn toàn bộ nội dung XML) rồi **Ctrl + C** (sao chép).
3. Quay lại trang GitHub repo của bạn → bấm tab **Settings** → ở cột trái chọn **Secrets and variables → Actions**.
4. Bấm nút xanh **New repository secret** và tạo lần lượt **3 Secret** sau (gõ ĐÚNG chữ IN HOA):

| Tên Secret (`Name`) | Giá trị dán vào (`Secret`) |
| :--- | :--- |
| `UNITY_LICENSE` | Dán **toàn bộ** nội dung file `.ulf` vừa copy từ Notepad |
| `UNITY_EMAIL` | Địa chỉ email đăng nhập tài khoản Unity của bạn |
| `UNITY_PASSWORD` | Mật khẩu tài khoản Unity của bạn |

> **Lưu ý an toàn:** Không bao giờ upload file `.alf` hoặc `.ulf` trực tiếp vào thư mục code của repo. Chỉ dán vào **Settings → Secrets and variables → Actions**.

---

## Bước 3: Chạy Cloud Build tạo file `.ipa` tự động

1. Trên trang repo GitHub, bấm vào tab **Actions**.
2. Ở cột danh sách bên trái, bấm chọn **`Build iOS Unsigned IPA (Ashen Sanctum)`**.
3. Bấm nút **`Run workflow`**:
   - Ô `App version string`: có thể giữ nguyên mặc định **`0.1.0`** (hoặc đổi thành `0.2.0`, `1.0.0`, v.v.).
   - Bấm nút xanh **`Run workflow`**.
4. Hệ thống sẽ tự động chạy 2 giai đoạn nối tiếp nhau:
   - **Giai đoạn 1 (`Export iOS Xcode Project`):** Máy chủ Linux dùng Unity `2022.3.40f1` tự cấu hình iOS, giữ đầy đủ 7 shader nền và xuất dự án Xcode (~5–8 phút).
   - **Giai đoạn 2 (`Compile Xcode Project & Package Unsigned IPA`):** Máy chủ **Cloud macOS** mở Xcode biên dịch bản Release cho chip ARM64 của iPhone (không cần chứng chỉ Apple Developer) và đóng gói thành file `.ipa` (~5–7 phút).
5. Tổng thời gian chờ khoảng **10–15 phút** cho lần đầu tiên (từ lần sau sẽ nhanh hơn nhờ cache).

*(Mẹo nâng cao: Nếu bạn tạo tag Git bắt đầu bằng chữ `v`, ví dụ `v0.2.0`, rồi đẩy lên GitHub, hệ thống cũng sẽ tự động build ngay file `AshenSanctum-v0.2.0-unsigned.ipa`!)*

---

## Bước 4: Tải file `.ipa` và cài lên iPhone / iPad

1. Khi cả 2 giai đoạn đều hiện **dấu tích xanh (✅)**, bấm vào lần chạy đó.
2. Kéo xuống phần **Artifacts** ở dưới cùng → bấm vào **`AshenSanctum-iOS-IPA`** để tải file `.zip` về máy tính (file được lưu sẵn trong 30 ngày).
3. Giải nén file `.zip`, bạn sẽ nhận được file cài đặt iPhone thật:
   **`AshenSanctum-v0.1.0-unsigned.ipa`**

### Cách cài file `.ipa` lên iPhone (chọn 1 công cụ bạn đang dùng)

- **Cách 1 — Sideloadly (Khuyên dùng trên Windows, miễn phí, không cần Jailbreak):**
  1. Tải Sideloadly miễn phí tại `https://sideloadly.io` (nhớ cài thêm iTunes & iCloud bản web từ Apple nếu Windows chưa có).
  2. Cắm cáp iPhone vào máy tính Windows, bấm **Tin cậy máy tính này** trên màn hình iPhone.
  3. Mở Sideloadly → kéo thả file `AshenSanctum-v0.1.0-unsigned.ipa` vào ô IPA → nhập Apple ID của bạn → bấm **Start**.
  4. Chờ báo **Done** là biểu tượng **Ashen Sanctum** đã xuất hiện trên màn hình chính iPhone!

- **Cách 2 — AltStore / SideStore:**
  1. Gửi file `AshenSanctum-v0.1.0-unsigned.ipa` sang iPhone (qua iCloud Drive, Zalo, Telegram hoặc AirDrop).
  2. Mở ứng dụng **AltStore** trên iPhone → chọn tab **My Apps** → bấm dấu **`+`** ở góc trên trái → chọn file `.ipa`.

- **Cách 3 — TrollStore (Cài vĩnh viễn, không hết hạn 7 ngày trên các máy iOS hỗ trợ):**
  1. Gửi file `.ipa` vào ứng dụng **Tệp (Files)** trên iPhone.
  2. Bấm vào file `.ipa` → chọn **Chia sẻ → TrollStore** → bấm **Install**.

- **Cách 4 — ESign / Scarlet (nếu bạn có chứng chỉ ký riêng):**
  1. Mở **ESign** → chọn **Import** file `.ipa` → vào mục **Apps** → chọn **Signature (Ký)** → bấm **Install**.

---

## Bước 5: Hướng dẫn điều khiển cảm ứng trên iPhone

Game **Ashen Sanctum** đã được tối ưu sẵn giao diện cảm ứng cho màn hình ngang trên iPhone / iPad:

- **Giữ máy nằm ngang (Landscape):** Game tự động xoay ngang toàn màn hình, ẩn thanh trạng thái và giảm nhạy thanh vuốt Home ở cạnh dưới để bạn không bị thoát nhầm khi chiến đấu căng thẳng.
- **Di chuyển (Nửa trái màn hình):** Chạm và giữ ngón tay kéo theo bất kỳ hướng nào ở **nửa bên trái màn hình** để điều khiển nhân vật di chuyển 360 độ (cần điều khiển ảo sẽ bám theo vị trí ngón tay của bạn).
- **Lướt né — Shadow Dash (Nửa phải màn hình):** Bấm vào **nút tròn `DASH`** ở góc dưới bên phải để lướt né nhanh qua đạn và quái vật (có khoảnh khắc bất tử trong lúc lướt).
- **Tự động ngắm & tấn công:** Toàn bộ vũ khí và phép thuật đều tự động ngắm kẻ địch gần nhất và khai hỏa — bạn chỉ cần tập trung di chuyển, né đòn và gom ngọc kinh nghiệm!
- **Chọn thẻ nâng cấp khi lên cấp:** Chạm trực tiếp vào 1 trong 3 thẻ nâng cấp hiện ra trên màn hình.
- **Tạm dừng & Âm thanh:** Chạm biểu tượng Tạm dừng hoặc Loa ngay trên góc màn hình chơi.

---

## Xử lý sự cố thường gặp

### 1. Mở game trên iPhone báo *"Nhà phát triển không được tin cậy (Untrusted Developer)"*
Đây là thông báo bình thường của Apple khi cài bằng **Sideloadly / AltStore**:
- Vào **Cài đặt (Settings) → Cài đặt chung (General) → Quản lý VPN & Thiết bị (VPN & Device Management)**.
- Bấm vào email Apple ID của bạn → bấm **Tin cậy (Trust)** → xác nhận **Tin cậy**.

### 2. iPhone dùng iOS 16 trở lên báo yêu cầu *"Chế độ Nhà phát triển (Developer Mode)"*
- Vào **Cài đặt (Settings) → Quyền riêng tư & Bảo mật (Privacy & Security)** → kéo xuống cuối chọn **Chế độ Nhà phát triển (Developer Mode)** → gạt **Bật** → khởi động lại iPhone theo hướng dẫn trên màn hình.

### 3. Sau 7 ngày mở game bị văng ra ngoài (khi dùng Sideloadly / AltStore)
- Đây là giới hạn của tài khoản Apple ID miễn phí (chữ ký miễn phí có hiệu lực 7 ngày).
- Chỉ cần cắm iPhone vào máy tính chạy lại Sideloadly (hoặc bấm **Refresh** trong AltStore — giữ nguyên tiến trình, không cần xóa app). Nếu máy hỗ trợ **TrollStore**, cài qua TrollStore sẽ dùng vĩnh viễn không cần ký lại.

### 4. Lỗi hết phút GitHub Actions khi chạy Cloud macOS
- Kiểm tra lại trang chủ repo GitHub của bạn ở góc trên bên trái xem nhãn đang là **`Public`** hay **`Private`**.
- Nếu đang là **Private**: vào **Settings → kéo xuống cuối cùng mục Danger Zone → Change repository visibility → Change to public**. Sau khi đổi sang **Public**, Cloud macOS được miễn phí hoàn toàn!

### 5. Lỗi `Unity license secrets are missing!` ở Bước 3
- Kiểm tra lại mục **Settings → Secrets and variables → Actions** xem đã có đúng tên **`UNITY_LICENSE`** (viết HOA toàn bộ, không có khoảng trắng thừa) chưa.
- Mở lại file `.ulf` bằng Notepad và đảm bảo bạn đã copy **trọn vẹn từ đầu đến cuối** (bắt đầu bằng `<?xml ...>` và kết thúc bằng `</root>`).

### 6. Lỗi kích hoạt Unity License khi build (do file `.ulf` cũ hoặc đổi mật khẩu Unity)
- Chỉ cần chạy lại **Bước 2** để tải file `.alf` mới, đổi sang `.ulf` mới tại `https://license.unity3d.com/manual`, rồi cập nhật lại giá trị cho Secret `UNITY_LICENSE` (và `UNITY_PASSWORD` nếu bạn vừa đổi mật khẩu Unity).
