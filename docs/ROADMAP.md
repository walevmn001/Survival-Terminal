# SURVIVAL TERMINAL — Lộ trình Phát triển (Development Roadmap)

> Lộ trình này được chia thành **6 Milestone (`M0` → `M5`)** theo nguyên tắc **"Thấy đẹp trước – Chơi vui sớm – Mở rộng sau"**.  
> Mục tiêu ngắn hạn quan trọng nhất là đạt **Playable Vertical Slice (`M4`)** trong **~12 tuần**, nơi người chơi có thể trải nghiệm trọn vẹn vòng lặp: sinh tồn → xây căn cứ → thuần hóa khủng long → hạ **Boss 1 (Titan-Vex)**.

---

## 1. Tổng quan Lộ trình

```mermaid
flowchart LR
    M0["M0 (Tuần 1-2): HD-2D Visual Slice"] --> M1["M1 (Tuần 3-4): Survival & Crafting"]
    M1 --> M2["M2 (Tuần 5-6): Combat & Base Building"]
    M2 --> M3["M3 (Tuần 7-9): Dino Taming & Chain Skills"]
    M3 --> M4["M4 (Tuần 10-12): Titan-Vex Boss & Vertical Slice"]
    M4 --> M5["M5 (Tháng 4-6+): Expansion, Polish & Demo"]
```

---

## 2. Chi tiết các Milestone

### M0 (Tuần 1–2): Unity URP HD-2D Visual Slice
> **Trạng thái code:** Hoàn thành — đã build **Unity 6 WebGL** thành công (`0 errors`, `0 warnings`, `13.96 MB`) và deploy lên GitHub Pages (`https://walevmn001.github.io/Survival-Terminal/`).
- **Mục tiêu chính:** Chốt thành công "chất hình" HD-2D kiểu *Ash of Light* trên Unity URP trước khi viết bất kỳ logic sinh tồn nào.
- **Deliverables cụ thể:**
  - Shader code `HD2D_LitSprite.shader` (`UniversalForward`, `ShadowCaster`, `DepthOnly`, `DepthNormals`) hỗ trợ Normal Map, Emission Bloom, Alpha Clip, Hit-Flash và đổ bóng 2 mặt.
  - Core contracts (`GameConstants.cs`, `Interfaces.cs`), rendering scripts (`HD2DBillboard.cs`, `HD2DSpriteShadowSetup.cs`, `SpriteHitFlash.cs`, `DayNightCycleController.cs`, `LightFlicker.cs`, `TerminalObeliskPulse.cs`).
  - Player & camera rig (`PlayerMovementController.cs`, `PlayerSpriteAnimator.cs`, `HD2DCameraRig.cs`).
  - Sprite mẫu (`Survivor`, `Volt-Raptor`, `Campfire`, `ScrapGrass` kèm `_NormalMap` & `_EmissionMap`) + texture 3D seamless (`ScrapGround`, `RuinMetal`, `Obelisk`).
  - Tool Editor 1-click (`HD2DAssetImportPostprocessor.cs`, `M0SandboxSceneBuilder.cs`) tự tạo `Dev_HD2D_Sandbox.unity` và `Volume_HD2D_Global.asset`.
- **Definition of Done (Tiêu chí nghiệm thu trong Unity Editor):**
  - [x] Build Unity 6 WebGL (`0 errors`, `0 warnings`) và deploy tự động lên GitHub Pages.
  - [ ] Nghiệm thu trên thiết bị thật: bóng đổ sprite lên sàn 3D, ánh sáng nóng/lạnh, Bloom emission và độ mượt FPS.

---

### M1 (Tuần 3–4): Core Survival, Gathering & Crafting
> **Trạng thái code:** Đã triển khai đầy đủ assets, ScriptableObjects, scripts và HUD di động — đang trigger build Unity 6 WebGL để playtest trên điện thoại.
- **Mục tiêu chính:** Tạo được vòng lặp thu thập tài nguyên -> quản lý sinh tồn -> chế tạo cơ bản.
- **Deliverables cụ thể:**
  - Hệ thống `PlayerVitals` (HP có trần giảm bởi Radiation > 50%, Stamina, Hunger, Hydration, Radiation, Weight encumbrance, respawn).
  - `ResourceNode` (`IHarvestable`, `IInteractable`): cây mục, tảng đá, bãi phế liệu, bụi dâu rừng, hộp tiếp tế (rung + flash khi đập, thưởng công cụ `x1.8`, rơi `WorldItemPickup` tự hút sau `0.45s` và respawn theo thời gian).
  - `InventorySystem` (20 ô, ô 1–6 là Hotbar, chống nhân đôi/mất đồ nguyên tử) + `CraftingSystem` dựa trên `ItemDataSO` (14 vật phẩm) & `RecipeSO` (8 công thức).
  - 2 trạm chế tạo đầu tiên: `Campfire` (nấu thịt, lọc nước, giữ sáng, giảm bức xạ) và `Scrap Workbench` (chế Rìu/Cuốc/Giáo Scrap), có thể tự đặt thêm ra thế giới bằng `StationPlacer`.
  - Vùng nguy hiểm `RadiationZone` cạnh Terminal Obelisk (chứa xác cơ giới rơi Scrap hiếm + Rad-Gel).
  - Mobile HUD Sci-Fi (`MobileTouchHUD` + `InventoryCraftingPanelUI`): thanh vitals, 6 ô Hotbar, nút `ACT` động, Toast feed, modal túi đồ 20 ô đổi chỗ chạm-chọn và tab chế tạo theo trạm.
- **Definition of Done (Tiêu chí nghiệm thu):**
  - [ ] Người chơi có thể đi farm Gỗ/Đá/Phế liệu/Dâu, đặt lửa trại, nấu thịt hồi đói và chế tạo Rìu/Cuốc/Giáo Scrap trên bản build WebGL.
  - [ ] Đói/khát tụt theo thời gian, về 0 trừ máu và hồi sinh sạch khi HP về 0.
  - [ ] Không có null error hoặc bug nhân đôi/mất vật phẩm khi đổi ô / gộp stack / chế tạo.

---

### M2 (Tuần 5–6): Action Combat & Base Building
> **Trạng thái code:** Đã triển khai đầy đủ — build chung cùng M1 & M3 trong bản Unity 6 WebGL (`0.3.0-m3`).
- **Mục tiêu chính:** Hoàn thiện cảm giác đánh nhau đã tay và hệ thống xây căn cứ lưu lại được.
- **Deliverables cụ thể:**
  - Hệ thống chiến đấu thời gian thực: `Dodge Roll` (i-frames + dư ảnh), `Cyber-Spear`, `Tranq Crossbow`, `Plasma Scythe` (kèm hit-stop, hit-flash, camera shake, damage numbers qua Object Pool).
  - `GridManager` + `BuildPreviewController` (snap-to-grid `2m x 2m`, xoay 90°, kiểm tra va chạm + đủ đồ).
  - Bộ cấu kiện Tier 1 (`Scrap Wood`): `Foundation`, `Wall`, `Doorway`, `Roof`, `Ramp`, `Storage Box`, `Respawn Pod`.
  - `SaveManager` (JSON Save/Load): lưu vị trí nhân vật, túi đồ, vitals và toàn bộ công trình đã xây.
- **Definition of Done (Tiêu chí nghiệm thu):**
  - [ ] Xây được một căn nhà khép kín có cửa, rương chứa đồ và trạm hồi sinh; thoát game mở lại mọi cấu kiện còn nguyên vị trí.
  - [ ] Đánh thử vào dummy/quái mẫu có đủ phản hồi hit-stop, chớp trắng và số sát thương bay.
  - [ ] Đạn gây mê cộng đúng thanh **Torpor** riêng biệt với HP.

---

### M3 (Tuần 7–9): Dino AI, Taming, Mounting & Chain Skills
> **Trạng thái code:** Đã triển khai đầy đủ — build chung cùng M1 & M2 trong bản Unity 6 WebGL (`0.3.0-m3`).
- **Mục tiêu chính:** Đưa "linh hồn ARK" + "Chain Skill kiểu *Ash of Light*" vào game.
- **Deliverables cụ thể:**
  - `DinoAI` State Machine (`WildWander`, `WildFlee`, `WildAggro`, `UnconsciousTaming`, `TamedFollow`, `TamedStay`, `TamedCombat`, `Mounted`, `Dead`) tích hợp `NavMeshSurface`.
  - Vòng lặp thuần hóa đầy đủ: bắn ngã -> bảo vệ thú -> cho ăn/Override Cell -> tăng Taming Progress & Efficiency.
  - 3 loài khủng long cốt lõi đầu tiên trong `World_Scraplands`:
    1. **Volt-Raptor** (Sát thủ cơ động, cưỡi nhanh, Chain Skill *Chain Dash*)
    2. **Iron-Trike** (Tanker, farm gỗ/dâu, Chain Skill *Bastion Ram*)
    3. **Forge-Ankylo** (Thợ mỏ farm đá/phế liệu, giảm trọng lượng quặng, Chain Skill *Quake Slam*)
  - Lệnh đội hình (`Follow`, `Stay`, `Attack`, `Stance`), giao diện `SquadHUD`, cơ chế cưỡi thú (`R`) và `ChainSkillManager` (phím `Q`/`E`).
  - Bổ sung `Augment Forge` cơ bản (1 slot saddle + 1–2 module nâng cấp thử nghiệm).
- **Definition of Done (Tiêu chí nghiệm thu):**
  - [ ] Thuần hóa được cả 3 loài thú mà không lỗi trạng thái kẹt AI hay rơi khỏi map.
  - [ ] Cưỡi được Trike đi húc cây farm gỗ và cưỡi Ankylo đi đập bãi phế liệu.
  - [ ] Kích hoạt thành công ít nhất 2 **Dino Chain Skills** với hiệu ứng bùng nổ sát thương và phản hồi âm thanh/hình ảnh.
  - [ ] Save/Load lưu và khôi phục chính xác danh sách thú đã thuần hóa.

---

### M4 (Tuần 10–12): Terminal Boss & Playable Vertical Slice
- **Mục tiêu chính:** Hoàn tất một bản chơi thử hoàn chỉnh từ phút đầu đến hết trận Boss lớn đầu tiên (có thể gửi tester chơi 30–60 phút).
- **Deliverables cụ thể:**
  - Khu vực `World_Scraplands.unity` thiết kế hoàn chỉnh (bãi đáp an toàn, tàn tích nguy hiểm, mỏ quặng, vị trí **Terminal Obelisk**).
  - Giao diện triệu hồi Boss (cần Artifact + Apex Drop, có công tắc **Normal / Hard Mode**).
  - **Boss 1 — TITAN-VEX** với đầy đủ **3 phase**, **Telegraph Decal** trên sàn 3D, triệu hồi drone bảo vệ, thanh Break Bar, Boss HUD trên đỉnh màn hình.
  - Phần thưởng Tek Tier đầu tiên (`Terminal Fabricator`, `Energy Barrier`, vũ khí lõi Plasma).
  - Audio Pass cơ bản (BGM nền + BGM Boss + SFX combat/gầm thú) & Build `.exe` độc lập.
- **Definition of Done (Tiêu chí nghiệm thu):**
  - [ ] Chơi trọn vòng lặp từ tay trắng -> xây nhà -> tame *Raptor/Trike* -> triệu hồi & hạ **TITAN-VEX** ở cả Normal và Hard Mode.
  - [ ] Không có lỗi blocker / crash / mất save trong 3 lượt playtest liên tiếp.
  - [ ] Đạt `>= 60 FPS` ở `1080p` trong bản build Windows độc lập.

---

### M5 (Tháng 4–6+): Content Expansion, Polish & Demo Release
- **Mục tiêu chính:** Mở rộng quy mô nội dung thành game hoàn chỉnh hoặc bản Demo công khai (Steam Next Fest / Itch.io).
- **Deliverables cụ thể:**
  - 3 Biome còn lại: *Neon Fungal Marsh*, *Cinder Foundry*, *Apex Terminal Core*.
  - Bổ sung các loài thú còn thiếu: *Scrap-Dodo*, *Aero-Ptera* (cơ chế bay), *Bio-Rex* (boss killer).
  - Bổ sung **Boss 2 (*Leviathan Core*)** và **Boss 3 (*Omega Giganotosaurus*)**.
  - Sự kiện phòng thủ căn cứ **Ion Storm / Blood Signal** + `Auto-Turret` & máy phát điện.
  - Menu cài đặt (đồ họa, âm thanh, rebind phím), tối ưu hiệu năng nâng cao, trailer & trang Steam/Itch.io.
- **Definition of Done (Tiêu chí nghiệm thu):**
  - [ ] Toàn bộ 4 biome, 6 loài thú, 3 Boss hoạt động trọn vẹn trong bản build phát hành.
  - [ ] Vượt qua vòng QA kiểm thử cân bằng tài nguyên, độ khó Normal/Hard và độ ổn định FPS dài hạn.

---

## 3. Scope Guardrails (Quy tắc Kiểm soát Phạm vi)

Để tránh dự án rơi vào "bẫy tính năng" (feature creep) giống các game sinh tồn thế giới mở cỡ lớn, các tính năng sau **CHỦ ĐỘNG TRÌ HOÃN** cho tới sau khi hoàn thành **M4 (Vertical Slice)**:

| Tính năng trì hoãn | Lý do chưa làm ngay |
| :--- | :--- |
| **Multiplayer / Co-op / PvP** | Đồng bộ building grid, Dino AI và boss telegraph qua mạng làm tăng gấp 3–4 lần độ phức tạp kiến trúc. Làm Single-player thật hay trước (nhưng giữ code decoupled theo Interface/Event để mở rộng sau). |
| **Di truyền & Lai tạo thú (Breeding / Mutations)** | Phức tạp về dữ liệu & UI nhưng không ảnh hưởng vòng lặp cốt lõi ở bản Vertical Slice. |
| **Bản đồ vô hạn sinh ngẫu nhiên (Infinite Procedural)** | Bản đồ thiết kế tay (handcrafted) cho `World_Scraplands` tạo được điểm nhấn HD-2D, bố trí ánh sáng và di tích chuẩn điện ảnh hơn rất nhiều. |
| **Hội thoại lồng tiếng đầy đủ (Full Voice Acting)** | Ưu tiên SFX chất lượng, text log ngắn kiểu Terminal và ambient storytelling qua tàn tích. |
| **Xây dựng nhiều tầng tự do siêu lớn** | Ở M2–M4 chỉ cần hỗ trợ 1–2 tầng chuẩn ổn định với snap socket rõ ràng. |

---

## 4. Đề xuất Bước tiếp theo (Chuyển sang M0)

Sau khi duyệt bộ tài liệu này, chúng ta có thể bắt đầu ngay **Milestone M0** bằng cách:
1. Tạo Unity Project URP 3D trên máy cá nhân theo hướng dẫn trong [UNITY_HD2D_SETUP_GUIDE.md](UNITY_HD2D_SETUP_GUIDE.md).
2. Sinh bộ **Core C# Scripts** cho M0 trực tiếp vào repo này:
   - `HD2DBillboard.cs` & `HD2DSpriteShadowSetup.cs`
   - `DayNightCycleController.cs` & `LightFlicker.cs`
   - `PlayerMovementController.cs` (New Input System, 8 hướng)
   - `Core/Interfaces.cs` (`IDamageable`, `ITorporable`, `IInteractable`, `IHarvestable`, `IMountable`)
3. Chuẩn bị 1 bộ sprite test (`Player` + `Campfire` + `Volt-Raptor`) để kiểm chứng ánh sáng Normal Map & Bloom ngay trong Unity Editor.
