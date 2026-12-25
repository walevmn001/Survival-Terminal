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

- **Chơi thử trực tiếp trên điện thoại / trình duyệt:** https://walevmn001.github.io/Survival-Terminal/
- **Giai đoạn:** `Milestone M1 + M2 + M3 (Combined Unity 6 WebGL Build)`
  - **M1 (Survival & Crafting):** `PlayerVitals`, `ResourceNode`, `WorldItemPickup`, `InventorySystem` (20 ô + Hotbar 6 ô), `CraftingSystem` (21 vật phẩm / 15 công thức), `Campfire` / `Scrap Workbench`, `RadiationZone`.
  - **M2 (Combat, Base Building & Save):** `Cyber-Spear` (combo 3 đòn), `Tranq Crossbow` (bắn Torpor), `Plasma Scythe` (AoE), `HitStop`, `DodgeAfterimage`, `FloatingNumberPool`, `CombatDummy`, `GridManager` 2m×2m (7 cấu kiện Tier 1 có Cửa xoay, Rương đồ, Respawn Pod), và `SaveManager` (JSON Save/Load qua `PlayerPrefs` trên WebGL).
  - **M3 (Dino AI, Taming, Mounting & Chain Skills):** FSM 9 trạng thái với `NavMeshSurface`, thuần hóa Knockout/Override Cell, cưỡi thú farm gỗ/đá/scrap (`Iron-Trike`, `Forge-Ankylo`, `Volt-Raptor`), `DinoSquadManager` (Whistle commands + Saddle/ArcCoil augments), `ChainSkillManager` (`Chain Dash`, `Bastion Ram`, `Quake Slam`) và `WorldStatusOverlayUI`.
- **Bước tiếp theo:** Playtest trọn vòng lặp **M1–M3** trên điện thoại → triển khai **Milestone M4 (Boss TITAN-VEX & Vertical Slice)**.
