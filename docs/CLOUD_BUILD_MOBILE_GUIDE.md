# Hướng dẫn Auto-Build & Test Game Unity trên Điện thoại (GitHub Actions)

> Bạn **không cần máy tính hay cài Unity Hub**. Mọi lần build game **Unity 6 (`6000.0.x` URP)** đều chạy miễn phí trên máy chủ cloud của GitHub (**GitHub Actions**) và xuất ra:
> - **Unity WebGL** (chơi qua link trên **cả iPhone Safari lẫn Android Chrome**)
> - **Android `.apk`** (tải trực tiếp từ **GitHub Releases**, cài chơi mượt trên Android)

---

## Cài đặt 1 lần duy nhất trên Điện thoại (~3 phút)

### Bước 1: Tạo tài khoản Unity ID miễn phí
1. Mở trình duyệt điện thoại vào **[https://id.unity.com](https://id.unity.com)**.
2. Đăng ký tài khoản **Unity Personal (miễn phí)** bằng email của bạn và xác nhận email.
3. *(Lưu ý quan trọng)* Nếu tài khoản bật xác thực 2 bước (2FA), hãy tạm tắt hoặc dùng 1 tài khoản Unity ID phụ không bật 2FA riêng cho GitHub Actions để `buildalon/activate-unity-license` kích hoạt tự động không bị kẹt.

### Bước 2: Lưu thông tin Unity ID vào GitHub Secrets
1. Mở repo **`walevmn001/Survival-Terminal`** trên trình duyệt điện thoại (hoặc app GitHub).
2. Vào **Settings → Secrets and variables → Actions → New repository secret**.
3. Tạo đúng **2 secrets** sau:
   - **`UNITY_USERNAME`**: Email tài khoản Unity ID của bạn.
   - **`UNITY_PASSWORD`**: Mật khẩu tài khoản Unity ID của bạn.

> **An toàn:** GitHub Secrets được mã hóa và ẩn hoàn toàn khỏi log công khai. Không bao giờ ghi mật khẩu vào file code.

### Bước 3: Bật GitHub Pages (chỉ cần nếu muốn chơi link Unity WebGL)
1. Trong repo GitHub, vào **Settings → Pages**.
2. Ở mục **Build and deployment → Source**, chọn **`GitHub Actions`**.

---

## Cách Chạy Build & Chơi thử trên Điện thoại

### Cách A: Chơi bản **Unity WebGL** (iPhone & Android)
1. Vào tab **Actions** trong repo GitHub.
2. Chọn workflow **`Build Unity WebGL (GitHub Pages)`**.
3. Nhấn **Run workflow → Run workflow**.
4. Chờ khoảng **10–15 phút** (lần đầu tải Unity & cache `Library`; các lần sau chỉ khoảng **4–7 phút**).
5. Khi chạy xong (dấu tích xanh), mở link được hiển thị ở bước **`deploy-pages`**:  
   `https://walevmn001.github.io/Survival-Terminal/`

### Cách B: Tải file **Android `.apk`** cài trực tiếp (Android — mượt nhất)
1. Vào tab **Actions** trong repo GitHub.
2. Chọn workflow **`Build Unity Android APK`**.
3. Nhấn **Run workflow** (giữ nguyên tick `publish_release = true`) → **Run workflow**.
4. Khi chạy xong, vào tab **Releases → `latest-android`** trên điện thoại.
5. Chạm tải **`SurvivalTerminal.apk`** → mở file cài đặt (cho phép *"Cài đặt ứng dụng không xác định"* từ trình duyệt nếu Android hỏi) → chơi ngay!

---

## Điều khiển Cảm ứng trong bản Unity M0
- **Cần kéo trái:** Di chuyển nhân vật 8 hướng theo góc camera.
- **`DODGE`:** Né nhanh (i-frame roll + flash cyan).
- **`RUN`:** Bật/tắt chạy nhanh.
- **`FLASH`:** Test hiệu ứng Hit-Flash lên cả *Survivor* và *Volt-Raptor*.
- **Thanh trên cùng:** Xem giờ/buổi & FPS, **`TIME`** đổi nhanh `Hoàng hôn → Đêm → Bình minh → Trưa`, **`PAUSE`** dừng/chạy đồng hồ, **`-`/`+`** zoom camera.

---

## Xử lý nhanh nếu build lỗi
- **Lỗi kích hoạt License (`unity-license-exhausted` / 2FA):** Kiểm tra lại `UNITY_USERNAME` / `UNITY_PASSWORD`, đảm bảo tài khoản không bị kẹt 2FA khi chạy headless trên Linux.
- **Lần build WebGL mở màn hình đen trên iOS Safari:** Đợi 5–10 giây để giải nén `Gzip` fallback; nếu vẫn lỗi hãy vào **Actions → bấm vào lần chạy gần nhất** và gửi ảnh/dòng lỗi cuối cùng để mình sửa ngay.
- **Hết phút miễn phí GitHub Actions (repo private):** Repo public có phút GitHub Actions **không giới hạn** miễn phí; repo private được miễn phí **2.000 phút/tháng**.
