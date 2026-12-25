# SURVIVAL TERMINAL — Game Design Document (GDD)

> **Phiên bản:** v1.0 (Pre-production)  
> **Thể loại:** HD-2D Action-Survival / Creature Taming / Base Building  
> **Phong cách đồ họa:** HD-2D (Pixel-Art 2D Sprites trong thế giới 3D URP kiểu *Ash of Light* & *Octopath Traveler*)  
> **Chủ đề:** Hậu tận thế Sci-Fi (Post-Apocalyptic Sci-Fi) pha sinh học tiền sử (Bio-Mechanical Dinosaurs)  
> **Nền tảng mục tiêu:** PC (Steam / Windows) — Engine: **Unity (C# / URP)**  
> **Nguồn cảm hứng chính:** *Ash of Light* (đồ họa, combat nhịp nhanh, Chain Skills, Boss HUD), *ARK: Survival Evolved* (thuần hóa, cưỡi thú, xây dựng, triệu hồi Boss qua Obelisk)

---

## 1. Tổng quan Dự án & 4 Trụ cột Thiết kế (Core Pillars)

![Concept Art — Survival Terminal HD-2D](assets/concept_hd2d.png)

**Survival Terminal** là game sinh tồn hành động góc nhìn trên cao nghiêng (Tilted Top-Down HD-2D). Người chơi tỉnh dậy trong một khu công nghiệp đổ nát bị thiên nhiên nuốt chửng — nơi các loài khủng long đã bị lai tạo cơ khí (Bio-Mechanical) lang thang dưới ánh sáng của những tháp **Terminal Obelisk** cổ đại.

### 4 Trụ cột Thiết kế (Core Pillars)

| Trụ cột | Mô tả ngắn | Giá trị trải nghiệm |
| :--- | :--- | :--- |
| **1. Không khí HD-2D Hậu tận thế** | Kết hợp sprite pixel art sắc nét với địa hình/tàn tích 3D, đổ bóng thời gian thực, normal-mapped lighting và hiệu ứng neon bloom kiểu *Ash of Light*. | Hình ảnh giàu tương phản, vừa hoài cổ vừa hiện đại, dễ mở rộng bằng pipeline hỗ trợ AI. |
| **2. Thuần hóa & Đồng hành kiểu ARK** | Làm choáng / EMP / cho ăn để thuần hóa khủng long cơ khí, cưỡi, farm tài nguyên, mang đi combat và lắp module nâng cấp (Cyber-Augments). | Cảm giác trưởng thành rõ rệt: từ kẻ sống sót cầm giáo sắt đến chỉ huy đội hình khủng long. |
| **3. Xây dựng & Phòng thủ Căn cứ** | Lắp ghép căn cứ dạng lưới 3D (Snap-to-Grid) từ phế liệu đến năng lượng Tek, trang bị máy phát điện và tháp pháo tự động chống bão **Ion Storm**. | Tạo nơi trú ẩn an toàn, trạm chế tạo trung tâm và lý do chiến thuật để thu thập tài nguyên. |
| **4. Combat Hành động & Boss Raid** | Chuyển vũ khí mượt, né đòn có i-frames, kết hợp **Dino Chain Skills** để bùng nổ sát thương và đánh Boss nhiều phase với cảnh báo vùng đánh (Telegraphs). | Mỗi trận Boss là đỉnh cao của cả vòng lặp sinh tồn — kiểm tra kỹ năng lẫn đội hình đã nuôi. |

---

## 2. Thế giới & Định hướng Mỹ thuật (World Lore & HD-2D Art Direction)

### 2.1. Bối cảnh — *The Terminal Collapse*
Hàng trăm năm sau khi mạng lưới AI kiểm soát khí hậu **PROJECT TERMINAL** sụp đổ, các khu vực thử nghiệm sinh học – cơ khí tràn ra ngoài. Khủng long được tái tạo mang lõi năng lượng (**Bio-Core**) và lớp giáp bán kim loại. Các tháp **Terminal Obelisk** vẫn phát tín hiệu xanh lam (cyan) lên bầu trời, đóng vai trò vừa là cột mốc dẫn đường, vừa là cổng triệu hồi các thực thể **Apex Boss** giữ mã nguồn khởi động lại thế giới.

### 2.2. Công thức Đồ họa HD-2D (Phong cách *Ash of Light*)
- **Sprite Pixel Art (2D):** Nhân vật, khủng long, Boss, VFX chiêu thức, bụi cỏ nhỏ. Tỷ lệ chuẩn `32 PPU` (Pixels Per Unit), `Point Filtering`, viền tối tinh gọn (selective outline) để tách bật khỏi nền.
- **Môi trường 3D (URP):** Mặt đất phân tầng, tường bê tông nứt, dầm thép rỉ, ống dẫn công nghiệp, tháp Terminal. Texture 3D được vẽ/giảm độ phân giải dạng **pixel art seamless** để đồng nhất texel density với sprite.
- **Ánh sáng tương phản mạnh (High-Contrast Lighting):**
  - Nguồn sáng ấm (Warm Orange `#FF7A2F`): lửa trại, lò rèn, lỗ thông nhiệt trên Boss cơ khí.
  - Nguồn sáng lạnh (Cold Cyan `#22E5FF`): tháp Terminal, mắt khủng long đã thuần hóa, năng lượng Tek.
  - Nguồn sáng cảnh báo (Danger Magenta/Red `#FF2E63`): bức xạ, telegraph chiêu Boss, đợt tấn công Ion Storm.
- **Hậu kỳ (Post-Processing):** Bloom chọn lọc cho Emission, bóng mềm thời gian thực từ Directional Light + Point Lights, sương mù (exponential fog) tạo chiều sâu, Depth of Field kiểu tilt-shift nhẹ.
- **Chu kỳ Ngày/Đêm & Thời tiết:**
  - *Ban ngày (Day):* Ánh sáng xiên ấm nhạt, tầm nhìn rõ, thuận lợi farm và thuần hóa.
  - *Hoàng hôn / Ban đêm (Twilight / Night):* Giảm tầm nhìn, ánh sáng lửa trại và đèn căn cứ bùng sáng, quái săn mồi mạnh hơn, tài nguyên phát quang dễ thấy hơn.
  - *Bão Ion (Ion Storm):* Thời tiết đặc biệt gây nhiễu radar, tăng bức xạ ngoài trời, kích thích đàn quái lao vào tấn công nguồn phát điện căn cứ.

### 2.3. Bảng màu & 4 Quần xã (Biomes)

| Biome | Tông màu chủ đạo | Đặc trưng môi trường | Nguy hiểm & Tài nguyên chính |
| :--- | :--- | :--- | :--- |
| **1. Overgrown Scraplands** *(Khu khởi đầu — MVP)* | Xanh rêu, nâu gỉ sắt, vàng ấm lửa trại, cyan Terminal | Tàn tích nhà xưởng phủ dây leo, xe tải bỏ hoang, bãi đất nứt | Nguy hiểm thấp. Gỗ mục, Đá, Phế liệu (Scrap), Dâu rừng, Dầu thô nhẹ. |
| **2. Neon Fungal Marsh** *(Đầm lầy nấm phát quang)* | Tím đậm, xanh ngọc lục bảo, sương xám | Đầm lầy nhiễm chất hóa học, nấm khổng lồ phát sáng, đường ống vỡ | Bức xạ nhẹ, độc. Polymer sinh học, Tinh thể, Thịt đột biến, Artifact 1. |
| **3. Cinder Foundry** *(Lò luyện kim tro tàn)* | Đỏ cam nham thạch, đen than chì, thép xám | Nhà máy luyện kim sụp đổ, dòng xỉ nóng, ống khói khổng lồ | Nhiệt cao, quái giáp dày. Quặng Sắt/Hợp kim (Alloy), Lưu huỳnh, Lõi nhiệt, Artifact 2. |
| **4. Apex Terminal Core** *(Lõi tháp cổ đại)* | Xanh cyan đậm, trắng neon, đen obsidian | Đấu trường hình lục giác lơ lửng, cột dữ liệu hologram, mặt sàn kính rạn | Khu vực Endgame / Triệu hồi Boss cuối. Terminal Core, Element Shard, Artifact 3. |

---

## 3. Vòng lặp Gameplay cốt lõi (Core Gameplay Loop)

Game vận hành trên 3 tầng vòng lặp lồng vào nhau: **Micro** (sinh tồn từng phút), **Meso** (xây căn cứ & xây đội hình khủng long), và **Macro** (thu thập Artifact & chinh phục Boss).

```mermaid
flowchart LR
    subgraph Micro["Vòng lặp Micro (Mỗi 2–5 phút)"]
        A["Khám phá Biome"] --> B["Thu thập tài nguyên"]
        B --> C["Sống sót (Ăn/Uống/Bức xạ)"]
        C --> D["Chế tạo trang bị"]
    end

    subgraph Meso["Vòng lặp Meso (Mỗi 20–40 phút)"]
        E["Xây & nâng cấp căn cứ"] --> F["Thuần hóa khủng long"]
        F --> G["Lắp yên cưỡi & Cyber-Augment"]
        G --> H["Đánh trại quái / Phòng thủ Ion Storm"]
    end

    subgraph Macro["Vòng lặp Macro (Mục tiêu dài hạn)"]
        I["Thu thập Artifact & Apex Drop"] --> J["Kích hoạt Terminal Obelisk"]
        J --> K["Đánh Apex Boss (Normal / Hard)"]
        K --> L["Mở khóa công nghệ Tek Tier"]
    end

    D --> E
    H --> I
    L --> A
```

---

## 4. Hệ thống Sinh tồn & Chế tạo (Survival & Crafting)

### 4.1. Chỉ số Sinh tồn của Người chơi (Player Vitals)
| Chỉ số | Vai trò | Nguồn giảm | Cách hồi phục |
| :--- | :--- | :--- | :--- |
| **HP (Máu)** | Sống/chết | Quái đánh, đói/khát về 0, bức xạ | Băng gạc, thịt nướng, thuốc hồi sinh học |
| **Stamina (Thể lực)** | Chạy nhanh, né (dodge), đánh vũ khí, chặt/đập | Hành động thể chất | Tự hồi nhanh khi đứng yên/đi bộ |
| **Hunger (Đói)** | Duy trì thể lực & máu | Theo thời gian, hồi Stamina | Dâu rừng, thịt nướng, khẩu phần đóng hộp |
| **Hydration (Khát)** | Duy trì tốc độ & hồi Stamina | Theo thời gian, vùng nhiệt độ cao | Nước lọc, bình nước (Canteen), trái mọng |
| **Radiation (Bức xạ)** | Giảm HP tối đa tạm thời khi vượt 50% | Biome ô nhiễm, bão Ion Storm | Thuốc giải (Rad-Gel), ở trong nhà kín |
| **Weight (Trọng lượng)** | Kiểm soát lượng đồ mang theo | Nhặt tài nguyên nặng (Đá, Quặng) | Cất vào rương, dùng thú thồ (Ankylo/Trike) |

### 4.2. 4 Cấp độ Công nghệ (Tech Tiers)
1. **Scrap Tier (Phế liệu):** Công cụ đá – sắt vụn, giáo thô, cung dây, nhà tôn rỉ, lửa trại.
2. **Alloy Tier (Hợp kim):** Rìu/cuốc cơ khí, nỏ thuốc mê (Tranq Crossbow), tường thép gia cố, máy phát điện mini, yên cưỡi bọc thép.
3. **Bio-Tek Tier (Sinh học – Cơ khí):** Giáo năng lượng, lưỡi hái plasma, đạn EMP làm tê liệt thú cơ khí, phòng thí nghiệm Bio-Chem, tháp pháo tự động (Auto-Turret).
4. **Terminal Core Tier (Endgame — mở khóa sau Boss):** Vũ khí lõi Plasma, giáp chống bức xạ tuyệt đối, cổng năng lượng, máy dịch chuyển và module Augment huyền thoại cho khủng long.

### 4.3. Các Trạm Chế tạo (Crafting Stations)
- **`Campfire` (Lửa trại):** Nấu thịt, đun nước sạch, tỏa sáng + giữ ấm ban đêm.
- **`Scrap Workbench` (Bàn chế tạo phế liệu):** Vũ khí sơ cấp, công cụ farm, đạn dược, yên cưỡi cơ bản, cấu kiện nhà Scrap/Alloy.
- **`Bio-Chem Lab` (Phòng thí nghiệm sinh hóa):** Thuốc mê (Narcotic / Tranq), Rad-Gel, Kibble thức ăn thuần hóa cao cấp, lựu đạn EMP.
- **`Augment Forge` (Lò nâng cấp cơ khí):** Chế tạo và gắn module `Cyber-Augment` cho khủng long (lõi tăng tốc, giáp gai phản sát thương, nòng bắn plasma phụ).
- **`Terminal Fabricator` (Trạm chế tạo Tek):** Chỉ mở khóa sau khi hạ **Boss 1 (Titan-Vex)** — dùng `Terminal Core` để chế đồ Endgame.

---

## 5. Hệ thống Chiến đấu (Action Combat & Dino Chain Skills)

### 5.1. Cơ chế Điều khiển & Cảm giác Đánh (Game Feel)
- **Di chuyển 8 hướng** (WASD) + hướng nhắm theo con trỏ chuột (Cursor Aim).
- **Né đòn (Dodge Roll — Space):** Có khung bất tử ngắn (`i-frames: 0.22s`), tốn Stamina, để lại dư ảnh pixel màu cyan.
- **Đổi vũ khí nhanh (Phím 1–4):** Hỗ trợ 4 dòng vũ khí chính có hiệu ứng pixel VFX riêng biệt:
  1. **Cyber-Spear (Giáo năng lượng):** Đâm tầm trung, chuỗi 3 đòn, giữ chuột để phóng/lướt xuyên mục tiêu.
  2. **Tranq Crossbow / EMP Launcher (Nỏ gây mê / Phóng EMP):** Tích **Torpor** (độ choáng) cực nhanh để thuần hóa thú, làm gián đoạn chiêu nạp năng lượng của quái cơ khí.
  3. **Plasma Scythe (Lưỡi hái plasma):** Chém vòng cung rộng (AoE), phù hợp dọn quái nhỏ xung quanh thú đang tame hoặc add trong trận Boss.
  4. **Pulse Rifle (Súng xung điện):** Bắn tầm xa liên thanh, DPS ổn định lên Boss khi phải giữ khoảng cách tránh vùng telegraph.
- **Phản hồi va chạm (Juice):** Hit-stop ngắn (`40–60ms` khi chí mạng), flash trắng trên sprite (`_FlashAmount`), rung camera nhẹ theo hướng va chạm, số sát thương bay nổi bật (trắng = thường, vàng = crit, tím/cyan = torpor/EMP).

### 5.2. Hệ thống **Dino Chain Skills** (Lấy cảm hứng từ *Ash of Light*)
Người chơi có thể mang theo tối đa **2 thú đồng hành** đang kích hoạt (`Active Squad`, phím `Q` và `E`). Khi đánh trúng địch, thanh **Chain Gauge** tích đầy; khi kích hoạt chiêu của thú đúng nhịp sau đòn đánh của người chơi sẽ tạo **Chain Skill** tăng thêm 35–50% hiệu quả và kèm hiệu ứng chuyển cảnh chớp sáng ngắn:

- **Combo Phá giáp (`Trike` + `Cyber-Spear`):** Trike húc choáng mục tiêu -> Người chơi lướt giáo xuyên giáp gây `Armor Break` (+30% sát thương nhận vào trong 6 giây).
- **Combo Sốc điện (`Volt-Raptor` + `Plasma Scythe`):** Người chơi quét lưỡi hái đánh dấu tĩnh điện -> Raptor lao zic-zac nối sét giữa tối đa 4 kẻ địch.
- **Combo Bức xạ / Nhiệt (`Bio-Rex` + `Pulse Rifle`):** Đạn xung điện kích nổ khí quá nhiệt sau tiếng gầm của Bio-Rex gây sát thương AoE lớn.

---

## 6. Hệ thống Thuần hóa Khủng long (ARK-Style Taming & Companions)

### 6.1. Hai Phương thức Thuần hóa
1. **Knockout / Override Taming (Gây mê & Ghi đè lõi):**
   - Dùng `Tranq Crossbow`, `EMP Arrow` hoặc bẫy điện để đưa thanh **Torpor** của khủng long lên `100%`.
   - Khi khủng long gục xuống (`Unconscious`), tiếp cận mở giao diện tame để nạp **thức ăn phù hợp** (Thịt / Dâu / Kibble) hoặc **Pin Ghi đè (Override Cell)**.
   - Trong thời gian chờ thanh **Taming Progress** đạt 100%, người chơi phải **bảo vệ thú** khỏi thú ăn thịt hoang dã kéo tới và duy trì Torpor không tụt về 0.
   - Bonus **Taming Efficiency**: Gây càng ít sát thương thừa lên máu và cho ăn món yêu thích (Kibble) thì thú nhận được càng nhiều cấp bonus khi thuần hóa xong.
2. **Passive Taming (Thuần hóa thụ động):**
   - Dành cho các loài nhút nhát hoặc dễ kích động (ví dụ: *Scrap-Dodo* hoặc thú nhỏ sau MVP). Người chơi lén tiếp cận từ phía sau không gây tiếng động và bấm `F` cho ăn từng đợt.

### 6.2. Lệnh Đội hình (Whistle Commands) & Nâng cấp Thú
- **Lệnh nhanh (Phím tắt hoặc Wheel):** `Follow Me` (Theo sau), `Stay` (Đứng canh), `Attack My Target` (Tập trung tấn công), `All Passive / Neutral / Aggressive` (Thái độ chiến đấu).
- **Cưỡi thú (Mount / Dismount — `R`):** Cho phép điều khiển trực tiếp thú lớn (*Trike*, *Ankylo*, *Ptera*, *Bio-Rex*), sử dụng đòn đánh riêng và tận dụng tốc độ / trọng lượng mang vác.
- **Yên cưỡi & Cyber-Augment:** Mỗi thú có `1` slot Yên (Saddle — tăng giáp) và `2` slot **Cyber-Augment** (lắp ở `Augment Forge`), ví dụ: *Overclock Leg* (+20% tốc chạy), *Arc Coil* (tăng sát thương Chain Skill), *Cargo Frame* (+50% sức mang).

### 6.3. Danh sách 6 Loài Khủng long MVP (MVP Dino Roster)

| Loài (Species) | Kích cỡ & Vai trò | Phương thức Tame | Chuyên môn Farm / Tiện ích | Chain Skill | Mốc xuất hiện |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **Scrap-Dodo** *(Dodo phế liệu)* | Nhỏ — Pet khởi đầu / Sản sinh tài nguyên | Passive (Dâu rừng) | Đẻ trứng làm Kibble & rơi Scrap vụn tại căn cứ | *Decoy Squawk* (thu hút quái nhỏ 3s) | Biome 1 (MVP) |
| **Volt-Raptor** *(Raptor tích điện)* | Trung — Sát thủ / Cưỡi nhanh | Knockout (Tranq / EMP) | Thu thịt, da, di chuyển cơ động, hộ vệ | *Chain Dash* (lao chém nối tia sét) | Biome 1 (M3) |
| **Iron-Trike** *(Tam giác long bọc thép)* | Lớn — Tanker / Cưỡi húc | Knockout (Bắn vào thân, tránh đầu cứng) | Thu gỗ mục, dâu rừng, sợi thực vật, thồ hàng | *Bastion Ram* (húc ngã + Phá giáp) | Biome 1 (M3) |
| **Forge-Ankylo** *(Giáp long lò rèn)* | Lớn — Thợ mỏ chuyên dụng | Knockout (Đạn EMP hiệu quả cao) | Farm đá, phế liệu kim loại, quặng Alloy giảm 50% trọng lượng | *Quake Slam* (đập đất AoE hất tung) | Biome 1–3 (M3) |
| **Aero-Ptera** *(Dực long cánh phản lực)* | Trung–Lớn — Trinh sát bay | Knockout (Cần bẫy lưới / Bola trước) | Bay qua vách đá, tránh bức xạ đất, kéo đồ nhanh | *Ion Dive* (bổ nhào từ trên cao) | Biome 2 (M5) |
| **Bio-Rex** *(Bạo chúa đột biến)* | Rất lớn — DPS Chủ lực đánh Boss | Knockout (Cần lượng lớn EMP + bẫy thép) | Vua săn thịt & Apex Drop, chịu đòn cực tốt | *Thermal Roar* (gầm buff 25% dmg + cháy nổ) | Biome 3 (M5) |

---

## 7. Hệ thống Xây dựng & Phòng thủ Căn cứ (Base Building & Raid Defense)

### 7.1. Danh mục Cấu kiện (Snap-to-Grid 3D — Ô chuẩn `2m x 2m`)
- **Kết cấu cơ bản:** `Foundation` (Móng), `Wall` (Tường), `Doorway` (Khung cửa + Cửa), `Ramp` (Dốc), `Roof / Ceiling` (Mái/Sàn tầng 2), `Dino Gate` (Cổng lớn cho thú cỡ Trike/Rex).
- **Tiện ích sinh tồn:** `Storage Box` (Rương chứa), `Respawn Pod` (Trạm hồi sinh — thay thế giường kiểu Sci-Fi), `Trạm chế tạo` (Campfire, Workbench, Bio-Chem Lab, Augment Forge).
- **Phòng thủ & Năng lượng:** `Solar / Scrap Generator` (Máy phát điện), `Worklight` (Đèn chiếu sáng chống bóng tối), `Auto-Turret` (Tháp pháo tự động bắn quái).

### 7.2. 3 Cấp Vật liệu
1. **Scrap Wood (Gỗ & Tôn vụn):** Nhẹ, dễ làm ở ngày đầu, máu thấp, chống quái nhỏ.
2. **Reinforced Steel (Thép gia cố):** Chịu đòn tốt trước thú lớn và mảnh nổ, yêu cầu nguyên liệu Alloy.
3. **Energy Barrier (Vật liệu Tek / Năng lượng):** Mở khóa sau Boss 1, tự hồi khiên nếu kết nối nguồn điện Terminal, chống bức xạ bão Ion Storm tuyệt đối.

### 7.3. Sự kiện Phòng thủ: *Ion Storm / Blood Signal*
- Định kỳ mỗi **4–5 ngày trong game** (hoặc khi người chơi cố ý kích hoạt Beacon để cày loot), bão **Ion Storm** tràn về.
- Bầu trời chuyển đỏ/tím, ánh sáng đèn và Auto-Turret bùng lên rực rỡ.
- Đàn quái cơ khí nhiễm lỗi (Corrupted Dinos) lao về phía căn cứ có máy phát điện. Phòng thủ thành công rơi **Override Cells**, **Bio-Core** và vật liệu hiếm phục vụ triệu hồi Boss.

---

## 8. Hệ thống Boss & Endgame (Terminal Boss Encounters)

### 8.1. Cách Triệu hồi & Chế độ Khó
- Người chơi mang **Artifact** + **Apex Drops** đến **Terminal Obelisk** tương ứng.
- Giao diện Terminal cho phép chọn **Normal Mode** (đề xuất Lv 15+, 2–3 thú mạnh) hoặc **Hard Mode** (kiểu *Ash of Light* — Boss nhanh hơn, thêm chiêu mới, phần thưởng `Terminal Core` gấp đôi và skin neon độc quyền).

### 8.2. Thiết kế Chi tiết Boss 1 (MVP): **TITAN-VEX** *(Mecha-Tyrannosaurus / Alpha Warden)*
- **Địa điểm:** Đấu trường lõi của *Overgrown Scraplands Terminal*.
- **Nguyên liệu triệu hồi:** 1× *Scraplands Artifact*, 5× *Volt Capacitor* (từ Volt-Raptor Alpha), 3× *Hardened Plate* (từ Iron-Trike Alpha).
- **Trình diễn (Boss HUD kiểu *Ash of Light*):** Thanh máu lớn ở đỉnh màn hình chia 3 vạch Phase, tên Boss + trạng thái `STAGGER / ENRAGED`, thanh phá giáp vàng (Break Bar — bị đầy khi trúng **Dino Chain Skills**).

| Phase | Ngưỡng HP | Hành vi & Bộ chiêu thức (Có Telegraph trên sàn 3D) | Cách khắc chế |
| :--- | :--- | :--- | :--- |
| **Phase 1: Patrol Protocol** | 100% – 65% | **1. Hydraulic Stomp:** Đập chân tạo vòng đỏ AoE bán kính 4m.<br>**2. Scrap Charge:** Khóa đường thẳng đỏ rồi lao xuyên đấu trường.<br>**3. Tail Sweep:** Quét nửa vòng tròn phía sau. | Né ngang theo telegraph, dùng *Trike* phá giáp hoặc *Volt-Raptor* đánh sườn để đầy Break Bar. |
| **Phase 2: Overheat Surge** | 65% – 30% | **1. Plasma Barrage:** Bắn 6 quả cầu lửa cam rơi xuống các vòng sáng.<br>**2. Summon Scrap-Drones:** Triệu hồi 3 drone bay bảo vệ (nối tia khiên cho Boss).<br>**3. Magma Vent:** Xả hơi nóng quanh thân. | Dùng *Plasma Scythe* hoặc *Pulse Rifle* dọn nhanh drone để cắt khiên; giữ thú lùi lại bằng lệnh `Follow` rồi tung **Chain Skill** khi Boss quá nhiệt. |
| **Phase 3: Core Meltdown (Enrage)** | 30% – 0% | Tốc độ tăng +25%, đấu trường tối lại chỉ còn ánh sáng cam/cyan rực rỡ.<br>**1. Orbital Laser Grid:** 2 tia laser quét chữ thập.<br>**2. Leap Slam + Shockwave:** Nhảy đập giữa sân tạo sóng tròn phải chạy ra rìa hoặc né i-frames. | Quản lý Stamina né sóng xung kích, dồn toàn bộ **Dino Chain Skill** + vũ khí tầm xa kết liễu. |

- **Phần thưởng hạ Boss:** Mở khóa `Terminal Fabricator`, bản thiết kế `Energy Barrier`, `Plasma Core Weapon`, và rơi **TITAN-VEX Core** (dùng mở khóa cổng đến Biome 2/3 & Augment Huyền thoại).

### 8.3. Tổng quan Boss 2 & Boss 3 (Mở rộng M5)
- **Boss 2 — *LEVIATHAN CORE* (*Neon Fungal Marsh*):** Boss sinh học – xúc tu điện từ trên mặt đầm lầy, cơ chế thay đổi vùng an toàn liên tục và giải độc.
- **Boss 3 — *OMEGA GIGANOTOSAURUS* (*Apex Terminal Core*):** Boss cuối tổng hợp cơ chế từ cả 2 Boss trước, yêu cầu đội hình đầy đủ *Bio-Rex*, *Aero-Ptera* hoặc thú Endgame với Cyber-Augment tối đa.

---

## 9. UI/UX & Âm thanh (Interface & Audio Direction)

### 9.1. Giao diện Diegetic Sci-Fi Terminal HUD
- **Tối giản, gọn góc, tôn hình ảnh HD-2D ở trung tâm:**
  - **Góc dưới trái:** Thanh máu/thể lực/đói/khát/bức xạ thiết kế dạng vạch neon mỏng + chỉ báo nhiệt độ/bức xạ.
  - **Góc dưới giữa:** Hotbar 8 ô (1–4 Vũ khí/Công cụ, 5–8 Vật phẩm tiêu hao / Công trình nhanh) + thanh `Chain Gauge` phát sáng khi đủ điều kiện nối chiêu.
  - **Góc dưới phải:** Thẻ nhỏ 2 **Active Dinos** (Avatar pixel, HP, icon trạng thái `F/S/A`, vòng cooldown kỹ năng `Q`/`E`).
  - **Góc trên phải:** Minimap vuông kiểu radar quét, đồng hồ chu kỳ Ngày/Đêm và biểu tượng thời tiết (`Clear / Night / Ion Storm`).
  - **Đỉnh giữa (Chỉ khi đánh Boss):** Boss Health Bar + Break Bar + Badge độ khó (`NORMAL` / `HARD`).
- **Màn hình quản lý (Tab):** Inventory dạng lưới kết hợp Craft nhanh, **Engram Tech Tree** dạng sơ đồ mạch điện, bảng quản lý toàn bộ khủng long đã thuần hóa.

### 9.2. Định hướng Âm thanh (Audio Direction)
- **BGM:** Pha trộn giữa *ambient synth hậu tận thế*, tiếng gió qua kim loại đổ nát (khi khám phá yên tĩnh) và *industrial synth-rock dồn dập* (khi đánh Boss hoặc Ion Storm).
- **SFX:** Âm thanh pixel-crisp kết hợp lớp bass hiện đại — tiếng búa/cuốc đập thép, tiếng nạp năng lượng EMP, tiếng gầm cơ khí có độ vang kim loại của khủng long, tiếng "ting" giòn khi nối thành công **Dino Chain Skill**.
