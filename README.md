# Survival Terminal

> **HD-2D Post-Apocalyptic Dinosaur-Taming Action-Survival** — phát triển trên **Unity (C# / URP)**  
> Lấy cảm hứng đồ họa & nhịp chiến đấu từ *Ash of Light*, kết hợp vòng lặp sinh tồn – thuần hóa – xây dựng – săn Boss của *ARK: Survival Evolved*.

![Concept Art — Survival Terminal HD-2D](docs/assets/concept_hd2d.png)

## 4 Trụ cột Chính

- **Đồ họa HD-2D Hậu tận thế:** Sprite pixel art sắc nét (`32 PPU`, `Point Filtering`, `_NormalMap`, `_EmissionMap`) hòa cùng thế giới 3D tàn tích công nghiệp, bóng đổ thời gian thực và hiệu ứng bloom neon.
- **Thuần hóa & Đồng hành kiểu ARK:** Gây mê / EMP để thuần hóa 6 loài khủng long cơ khí – đột biến (*Scrap-Dodo*, *Volt-Raptor*, *Iron-Trike*, *Forge-Ankylo*, *Aero-Ptera*, *Bio-Rex*), cưỡi, farm tài nguyên và gắn **Cyber-Augments**.
- **Xây dựng & Phòng thủ Căn cứ:** Hệ thống Snap-to-Grid 3D (`Scrap` → `Steel` → `Energy Barrier`), trang bị máy phát điện & `Auto-Turret` chống bão **Ion Storm**.
- **Combat Hành động & Terminal Boss:** Đổi vũ khí nhanh, né có `i-frames`, phối hợp **Dino Chain Skills** và triệu hồi **Apex Boss** qua tháp **Terminal Obelisk** (Normal / Hard Mode).

## Tài liệu Dự án

| Tài liệu | Nội dung chính |
| :--- | :--- |
| [GDD — Game Design Document](docs/GDD.md) | Bối cảnh, định hướng mỹ thuật HD-2D, vòng lặp gameplay, sinh tồn/chế tạo, combat & Chain Skills, 6 loài khủng long MVP, xây dựng, Boss *Titan-Vex*, UI/UX & âm thanh. |
| [Kiến trúc Kỹ thuật Unity (URP HD-2D)](docs/ARCHITECTURE_UNITY_HD2D.md) | Tech stack, cấu trúc thư mục `Assets/_Project/`, pipeline shader & lighting HD-2D, ScriptableObjects, Interfaces, Dino AI FSM, Building Grid, Boss System, Save JSON & AI-assisted asset pipeline. |
| [Lộ trình Phát triển (M0 → M5)](docs/ROADMAP.md) | 6 Milestone chi tiết kèm Definition of Done, Scope Guardrails chống feature creep, kế hoạch đạt Vertical Slice trong 12 tuần. |
| [Hướng dẫn Setup Unity Editor HD-2D](docs/UNITY_HD2D_SETUP_GUIDE.md) | Các bước cấu hình Unity Hub, Packages, URP Asset, Import Sprite + Secondary Textures, Shader Graph `SG_HD2D_LitSprite`, sửa pitfall ẩn bóng `SpriteRenderer`, Cinemachine & Global Volume. |
| [Hướng dẫn Cloud Build trên Điện thoại](docs/CLOUD_BUILD_MOBILE_GUIDE.md) | Cách tự động build **Unity WebGL** (GitHub Pages) và **Android `.apk`** (GitHub Releases) bằng **GitHub Actions** hoàn toàn không cần máy tính hay Unity Hub. |

## Trạng thái Hiện tại

- **Giai đoạn:** `Milestone M0 — Ready for Unity Cloud Build (WebGL & Android)` — đã hoàn thiện cấu trúc Unity 6 URP (`Packages/manifest.json`, `ProjectSettings/ProjectVersion.txt`), HUD cảm ứng đa điểm (`MobileTouchHUD` + `VirtualJoystickUI`), template WebGL di động và 2 workflow GitHub Actions.
- **Chạy thử không cần PC:** Xem [CLOUD_BUILD_MOBILE_GUIDE.md](docs/CLOUD_BUILD_MOBILE_GUIDE.md) để thêm `UNITY_USERNAME` / `UNITY_PASSWORD` vào GitHub Secrets và bấm **Run workflow**. *(Bản preview nhanh WebGL độc lập không cần Unity vẫn nằm tại `web-demo/index.html`.)*
- **Bước tiếp theo:** Test bản Unity M0 thật trên điện thoại → triển khai **Milestone M1 (Core Survival, Gathering & Crafting)**.
