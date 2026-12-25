# SURVIVAL TERMINAL — Kiến trúc Kỹ thuật Unity (C# / URP HD-2D)

> Tài liệu này định nghĩa kiến trúc kỹ thuật chuẩn cho **Survival Terminal** trong **Unity (URP 3D)**, tối ưu cho phong cách đồ họa **HD-2D** (*2D pixel-art sprites trong thế giới 3D có ánh sáng, bóng đổ và bloom*) cùng hệ thống sinh tồn – thuần hóa – xây dựng – Boss mở rộng theo dữ liệu (`Data-Driven`).

---

## 1. Tech Stack & Phiên bản Khuyến nghị

| Thành phần | Lựa chọn | Ghi chú lý do |
| :--- | :--- | :--- |
| **Game Engine** | **Unity 6 (`6000.0 LTS`)** hoặc **Unity `2022.3 LTS`** | Ưu tiên Unity 6 LTS nếu bắt đầu mới (URP cải tiến Render Graph & GPU Resident Drawer). |
| **Render Pipeline** | **Universal Render Pipeline (URP 3D)** | Đủ nhẹ, hỗ trợ Shader Graph, bóng đổ thời gian thực, Bloom/DoF tốt cho HD-2D. |
| **Input** | **New Input System** (`com.unity.inputsystem`) | Dễ bind phím tắt linh hoạt (PC + hỗ trợ Gamepad sau này), quản lý Input Map sạch (Gameplay / Build / UI / Mounted). |
| **Camera** | **Cinemachine 3.x** (`com.unity.cinemachine`) | Theo dõi mượt, chuyển đổi nhanh giữa camera đi bộ, camera cưỡi thú lớn, và camera zoom đánh Boss. |
| **UI** | **uGUI + TextMeshPro** *(hoặc UI Toolkit cho menu phức tạp)* | Dễ tạo HUD Sci-Fi diegetic, world-space health bar và tooltip. |
| **2D Tooling** | **2D Sprite (`com.unity.2d.sprite`)** | Cắt sprite sheet pixel art, quản lý pivot đáy (`Bottom`) và Secondary Textures (`_NormalMap`, `_EmissionMap`). |
| **Serialization** | **Newtonsoft.Json** (`com.unity.nuget.newtonsoft-json`) | Lưu `Dictionary`, đa hình dữ liệu công trình và inventory ổn định hơn `JsonUtility`. |
| **AI Pathfinding** | **Unity AI Navigation (`NavMeshSurface`)** | Bake động / cập nhật theo công trình người chơi đặt để khủng long né tường căn cứ. |

---

## 2. Cấu trúc Thư mục Unity Project (`Assets/_Project/`)

Toàn bộ tài nguyên riêng của game đặt trong `Assets/_Project/` để không trộn lẫn với asset từ Asset Store hoặc package bên ngoài.

```text
Assets/
└── _Project/
    ├── Art/
    │   ├── Sprites/
    │   │   ├── Player/          # Sheet 8 hướng + NormalMap + EmissionMap
    │   │   ├── Dinos/           # Theo từng loài: Raptor, Trike, Ankylo, Dodo...
    │   │   ├── Bosses/          # TitanVex/
    │   │   ├── VFX/             # Slash, plasma, dust, explosions (pixel art)
    │   │   └── Icons/           # Item, weapon, skill, engram icons
    │   ├── Models3D/            # Ruins, modular building pieces, terminal obelisk
    │   ├── Textures3D/          # Pixel-art seamless textures (ground, rust metal, moss)
    │   └── Materials/           # URP Lit materials & HD-2D sprite materials
    ├── Audio/
    │   ├── BGM/
    │   └── SFX/
    ├── Data/
    │   └── ScriptableObjects/
    │       ├── Items/
    │       ├── Recipes/
    │       ├── Weapons/
    │       ├── Dinos/
    │       ├── Buildables/
    │       └── Bosses/
    ├── Prefabs/
    │   ├── Player/
    │   ├── Dinos/
    │   ├── Building/
    │   ├── Resources/           # Trees, Scrap Piles, Ore Nodes
    │   ├── Bosses/
    │   ├── VFX/
    │   └── UI/
    ├── Scenes/
    │   ├── Boot.unity           # Load managers, save index
    │   ├── MainMenu.unity
    │   ├── Dev_HD2D_Sandbox.unity # Scene test ánh sáng, shader & sprite M0
    │   └── World_Scraplands.unity # Map chính Vertical Slice
    ├── Scripts/
    │   ├── Core/                # GameManager, EventChannels, Interfaces, ObjectPool
    │   ├── Rendering/           # HD2DBillboard, HD2DSpriteShadowSetup, DayNightCycle
    │   ├── Player/              # PlayerController, Vitals, Interactor, Dodge
    │   ├── Combat/              # WeaponHandler, Projectile, HitFlash, ChainSkillManager
    │   ├── Inventory/           # InventorySystem, CraftingSystem, LootTable
    │   ├── Dinos/               # DinoAI, DinoStates/, DinoTaming, DinoMount, DinoSquad
    │   ├── Building/            # GridManager, BuildPreviewController, BuildingPiece
    │   ├── Boss/                # BossController, BossPhases, TelegraphSystem
    │   ├── World/               # ResourceNode, WeatherIonStorm, TerminalObelisk
    │   ├── Save/                # SaveManager, SaveDataModels
    │   └── UI/                  # HUD, HotbarUI, SquadUI, BossHUD, CraftingUI
    ├── Shaders/
    │   ├── SG_HD2D_LitSprite.shadergraph
    │   └── SG_TelegraphDecal.shadergraph
    └── Settings/
        ├── URP_HD2D_Asset.asset
        └── Volume_HD2D_Global.asset
```

---

## 3. Kiến trúc Đồ họa HD-2D trong Unity URP

### 3.1. Camera Rig (Tạo cảm giác 2.5D kiểu *Ash of Light*)
- **Projection:** `Perspective` (KHÔNG dùng Orthographic để giữ hiệu ứng chiều sâu/parallax chân thực của các cột nhà, tháp Terminal và sương mù).
- **Field of View (FOV):** `32° – 38°` (đủ thấp để tránh méo hình ở mép màn hình, vẫn giữ khối 3D rõ nét).
- **Pitch (Góc nghiêng X):** `35° – 42°` (khuyến nghị `38°`).
- **Follow Offset mẫu (Cinemachine):** `(0, 11.5, -14.5)` so với Player; khi cưỡi thú lớn hoặc đánh Boss, script tự blend FOV/offset lùi xa hơn ~20–30%.

### 3.2. Lit Pixel Sprite Pipeline
Mọi sprite nhân vật, khủng long và cây bụi nhỏ đều đi qua pipeline chuẩn sau:
1. **Texture Import:** `Pixels Per Unit = 32`, `Filter Mode = Point (no filter)`, `Compression = None`, `Pivot = Bottom`.
2. **Secondary Textures:** Mỗi sprite sheet đi kèm:
   - `_NormalMap`: Giúp sprite bắt ánh sáng 3D có hướng (một bên sáng vàng ấm khi đứng cạnh lửa trại, một bên tối xanh lam khi quay lưng lại).
   - `_EmissionMap`: Đánh dấu mắt robot, lõi năng lượng, lưỡi giáo plasma để **HDR Bloom** chỉ làm phát sáng đúng những pixel đó.
3. **Shader `SG_HD2D_LitSprite`:**
   - URP Lit Target, `Alpha Clipping = On` (`Threshold = 0.5`), `Render Face = Both`.
   - Nhận bóng 3D (`Receive Shadows`) và đổ bóng 2 mặt (`Cast Shadows = Two Sided`) xuống mặt sàn 3D.
   - Expose thuộc tính `_FlashAmount` (`0..1`) và `_FlashColor` để chớp trắng/đỏ khi trúng đòn mà không tạo material instance mới (dùng `MaterialPropertyBlock`).
4. **Orient Script (`HD2DBillboard.cs`):**
   - Xoay sprite theo **trục Y** để luôn hướng mặt về camera (hoặc giữ cố định góc nghiêng X theo pitch của camera — *Upright vs Camera-Facing Tilt* tùy lựa chọn mỹ thuật; khuyến nghị **match góc Y camera** hoặc nghiêng nhẹ `-15°` để nhân vật không bị "dẹt" dưới góc nhìn 38°).
5. **Hoạt ảnh 4 hoặc 8 hướng:**
   - Dùng bộ sprite 4 hướng (Front/Back/Left/Right) + lật trục X (`flipX`) cho tối ưu công sức sản xuất MVP. Sau khi ổn định có thể nâng cấp nhân vật chính lên 8 hướng.

> [!WARNING]
> **Pitfall quan trọng của Unity `SpriteRenderer`:** Mặc định trong Inspector bình thường của Unity, `SpriteRenderer` **ẩn** hai thuộc tính `Cast Shadows` và `Receive Shadows`. Bắt buộc phải bật chúng thông qua **Inspector Debug Mode** hoặc gắn một component tự động khi khởi chạy (`HD2DSpriteShadowSetup.cs`):
> ```csharp
> var sr = GetComponent<SpriteRenderer>();
> sr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.TwoSided;
> sr.receiveShadows = true;
> ```

### 3.3. Đồng nhất Môi trường 3D & Sprite (Texel Density Matching)
- Quy tắc vàng để game không bị "giả" như dán ảnh 2D lên khối 3D trơn:
  - Toàn bộ texture trên mesh 3D (mặt đất, tường bê tông, mái tôn) phải ở độ phân giải pixel art (ví dụ `64x64` hoặc `128x128` cho mỗi tile `2m x 2m`, tức ~`32–64 texel/meter`), dùng `Filter Mode = Point (no filter)`.
  - Các mô hình 3D nên là **low-poly cạnh cứng/góc vát đơn giản** (beveled modular blocks), tránh mesh quá mịn.
  - Bổ sung `Decal Projector` hoặc lớp cỏ pixel 2D xen kẽ chân tường để xóa ranh giới cứng giữa mặt đất và công trình.

### 3.4. Hệ thống Ánh sáng & Hậu kỳ (`DayNightCycleController`)
- **Directional Light (Sun/Moon):** Nội suy góc xoay, màu sắc và cường độ theo `timeOfDay` (`0..24h`).
- **Point Lights Cục bộ:** Lửa trại có script `LightFlicker.cs` (Perlin noise nhẹ), tháp Terminal và mắt Boss dùng Spot/Point light tạo tương phản nóng – lạnh.
- **Global Volume (Post-Processing):**
  - `Tonemapping`: **ACES** (cho vùng sáng neon rực mà không cháy trắng bệch).
  - `Bloom`: Threshold `1.0 – 1.1`, Intensity `0.45 – 0.7`, Scatter `0.65`.
  - `Depth of Field`: Chế độ `Bokeh` hoặc `Gaussian`, lấy nét theo khoảng cách camera đến Player, làm mờ nhẹ hậu cảnh xa và mép dưới tiền cảnh để đạt chất lượng "diorama" của HD-2D.
  - `Vignette`: Rất nhẹ (`0.2 – 0.25`), tăng nhẹ hoặc đổi màu tím/đỏ khi bức xạ cao / bão Ion Storm.

---

## 4. Kiến trúc Hệ thống C# (Data-Driven & Decoupled)

### 4.1. Sơ đồ Phụ thuộc Hệ thống

```mermaid
flowchart TD
    subgraph Data["Tầng Dữ liệu (ScriptableObjects)"]
        SO1["ItemDataSO & RecipeSO"]
        SO2["WeaponDataSO"]
        SO3["DinoSpeciesSO"]
        SO4["BuildableSO"]
        SO5["BossConfigSO"]
    end

    subgraph Core["Tầng Gameplay Core (Decoupled C#)"]
        P["PlayerController & Vitals"]
        C["Combat & ChainSkillManager"]
        I["Inventory & CraftingSystem"]
        D["DinoAI & TamingSystem"]
        B["GridManager & BuildingSystem"]
        BS["BossController & TelegraphSystem"]
        W["World (DayNight / IonStorm / Save)"]
    end

    subgraph Bus["Tầng Giao tiếp"]
        EV["SO Event Channels / C# Events"]
    end

    subgraph View["Tầng Trình diễn"]
        UI["HUD / Hotbar / Squad / BossHUD"]
        VFX["ObjectPool VFX & CameraShake"]
        AUD["AudioManager"]
    end

    Data --> Core
    Core --> EV
    EV --> View
```

### 4.2. Định nghĩa ScriptableObject Cốt lõi
- **`ItemDataSO`**: `id`, `displayName`, `icon`, `maxStack`, `weight`, `category` (`Resource / Food / Consumable / Ammo / Artifact / Augment`), `nutritionalValue`, `radReduction`.
- **`RecipeSO`**: `resultItem`, `resultCount`, `ingredients[]` (`ItemDataSO`, `amount`), `stationType` (`Hand / Workbench / BioChemLab / AugmentForge / TerminalFab`), `craftTime`, `unlockTier`.
- **`WeaponDataSO`**: `weaponId`, `weaponType` (`Spear / Crossbow / Scythe / Rifle`), `damage`, `torporDamage`, `empFactor`, `attackCooldown`, `range`, `staminaCost`, `comboMultipliers[]`, `projectilePrefab`, `hitStopSeconds`.
- **`DinoSpeciesSO`**: `speciesId`, `displayName`, `baseMaxHP`, `baseTorpor`, `baseDamage`, `moveSpeed`, `carryWeight`, `tamingMethod` (`Knockout / Passive`), `favoriteFood`, `tamingDurationBase`, `isMountable`, `harvestMultipliers`, `chainSkillConfig`, `spriteSet`.
- **`BuildableSO`**: `buildId`, `pieceType` (`Foundation / Wall / Doorway / Roof / Ramp / Gate / Turret / Station`), `materialTier` (`Scrap / Steel / Energy`), `maxHP`, `gridSize`, `previewPrefab`, `placedPrefab`, `requiredItems[]`, `requiresPower`.
- **`BossConfigSO`**: `bossId`, `displayName`, `summonCost[]`, `phases[]` (`hpThreshold`, `attackPatterns[]`, `enrageMultiplier`), `normalRewards[]`, `hardRewards[]`.

### 4.3. Core Interfaces
Tất cả thực thể tương tác trong thế giới giao tiếp qua Interface để tránh phụ thuộc chéo (tight coupling):
- `IDamageable`: `void TakeDamage(DamageInfo info);` (`DamageInfo` gồm `amount`, `torporAmount`, `empAmount`, `damageType`, `source`, `hitPoint`).
- `ITorporable`: `void ApplyTorpor(float amount); bool IsUnconscious { get; }`
- `IInteractable`: `string GetPromptText(); void Interact(GameObject interactor);`
- `IHarvestable`: `HarvestResult Harvest(ToolType tool, float power);`
- `IMountable`: `void Mount(PlayerController rider); void Dismount();`

### 4.4. Máy trạng thái AI Khủng long (`DinoAI` State Machine)

```mermaid
stateDiagram-v2
    [*] --> WildWander
    WildWander --> WildFlee : "Bị đánh (loài nhút nhát)"
    WildWander --> WildAggro : "Thấy con mồi / Bị đánh (loài dữ)"
    WildAggro --> WildWander : "Mất mục tiêu"
    WildWander --> UnconsciousTaming : "Torpor >= 100%"
    WildFlee --> UnconsciousTaming : "Torpor >= 100%"
    WildAggro --> UnconsciousTaming : "Torpor >= 100%"

    UnconsciousTaming --> WildWander : "Torpor tụt về 0%"
    UnconsciousTaming --> TamedFollow : "Taming Progress >= 100%"

    TamedFollow --> TamedStay : "Lệnh Stay"
    TamedStay --> TamedFollow : "Lệnh Follow"
    TamedFollow --> TamedCombat : "Địch tấn công / Lệnh Attack"
    TamedStay --> TamedCombat : "Phát hiện địch trong tầm (Neutral/Aggr)"
    TamedCombat --> TamedFollow : "Diệt xong mục tiêu"
    TamedFollow --> Mounted : "Người chơi bấm R (Cưỡi)"
    TamedStay --> Mounted : "Người chơi bấm R (Cưỡi)"
    Mounted --> TamedFollow : "Người chơi xuống thú"

    WildWander --> Dead : "HP <= 0"
    WildAggro --> Dead : "HP <= 0"
    UnconsciousTaming --> Dead : "HP <= 0"
    TamedCombat --> Dead : "HP <= 0"
    Dead --> [*]
```

### 4.5. Hệ thống Xây dựng Lưới 3D (`Building Grid System`)
- **`GridManager`:**
  - Ô lưới chuẩn: `CELL_SIZE = 2.0f` (ngang X/Z), `HEIGHT_STEP = 2.5f` (cao Y).
  - Lưu trữ trạng thái bằng `Dictionary<GridSlotKey, BuildingPiece>` (`GridSlotKey` gồm `Vector3Int cellCoord` + `SlotType` như `Foundation / WallNorth / WallEast / Roof / Prop` để 1 ô có thể vừa có móng, vừa có 4 tường quanh cạnh, vừa có mái).
- **`BuildPreviewController`:**
  - Raycast từ con trỏ chuột xuống mặt đất hoặc collider của công trình có sẵn.
  - Tính toán điểm **snap socket** gần nhất, xoay 90° bằng phím `T` hoặc cuộn chuột.
  - Kiểm tra va chạm (`Physics.OverlapBoxNonAlloc`) và đủ vật liệu trong túi -> Đổi màu hologram preview (Xanh cyan = hợp lệ, Đỏ = bị chặn / thiếu nguyên liệu).
- Sau khi đặt hoặc phá công trình, gọi `NavMeshSurface.BuildNavMesh()` bất đồng bộ theo vùng nhỏ (Local Bounds Update) để khủng long tự tìm đường qua cổng `Dino Gate` thay vì đâm vào tường.

### 4.6. Kiến trúc Trận Boss (`Boss Encounter System`)
- **`BossController`:** Điều phối FSM theo từng phase (`BossPhaseData`), khóa biên đấu trường tạm thời khi triệu hồi, đồng bộ sự kiện lên `BossHUD`.
- **`BossAttackPatternSO`:** Định nghĩa thời gian chuẩn bị (`telegraphDuration`), hình dạng cảnh báo (`Circle / Cone / Line / Cross`), sát thương, tốc độ, prefab VFX và trạng thái nghỉ hồi chiêu.
- **`TelegraphDecalSystem`:** Vẽ vùng cảnh báo phát sáng trực tiếp lên sàn đấu trường 3D bằng shader `SG_TelegraphDecal` với tiến trình `fillAmount` chạy từ `0` đến `1` khớp chính xác khung hình ra đòn.

### 4.7. Cấu trúc Lưu/Tải (`SaveData` JSON Schema)
Lưu tại `Application.persistentDataPath + "/saves/slot_{index}.json"` thông qua `Newtonsoft.Json`.

```json
{
  "saveVersion": 1,
  "timestamp": "2026-12-25T10:00:00Z",
  "world": {
    "dayCount": 4,
    "timeOfDay": 18.5,
    "weather": "Clear",
    "defeatedBossIds": ["titan_vex_normal"]
  },
  "player": {
    "position": [12.4, 0.0, -8.2],
    "hp": 100.0,
    "stamina": 100.0,
    "hunger": 82.5,
    "hydration": 76.0,
    "radiation": 12.0,
    "unlockedRecipeIds": ["scrap_spear", "campfire", "tranq_crossbow"],
    "inventory": [
      { "itemId": "scrap_metal", "count": 24 },
      { "itemId": "meat_cooked", "count": 5 }
    ],
    "hotbar": ["cyber_spear", "tranq_crossbow", null, null, "meat_cooked"]
  },
  "tamedDinos": [
    {
      "instanceId": "dino_001",
      "speciesId": "volt_raptor",
      "nickname": "Spark",
      "level": 12,
      "position": [14.0, 0.0, -9.0],
      "hp": 180.0,
      "stance": "Neutral",
      "isInActiveSquad": true,
      "saddleId": "leather_saddle",
      "augmentIds": ["overclock_leg"]
    }
  ],
  "structures": [
    {
      "buildId": "foundation_scrap",
      "coord": [6, 0, -4],
      "slotType": "Foundation",
      "rotationY": 0,
      "hp": 250.0,
      "storageItems": []
    }
  ]
}
```

---

## 5. AI-Assisted Asset Pipeline (Phong cách quy trình *Ash of Light*)

Vì dự án tận dụng phong cách pixel art có thể mở rộng nhanh nhờ công cụ hỗ trợ AI, quy trình chuẩn hóa giúp mọi sprite **không bị lạc tông hay nhòe pixel**:

1. **Bước 1 — Tạo concept & sprite thô (AI Generation):**
   - Dùng prompt cố định kèm khóa phong cách: `side/top-down 2D pixel art game sprite, clean dark outline, post-apocalyptic sci-fi dinosaur, solid flat background, consistent light from top-left`.
   - Khóa bảng màu (**Color Palette Lock**) gồm khoảng 32–48 màu chủ đạo cho từng biome/phe.
2. **Bước 2 — Hậu kỳ & Chuẩn hóa trong Aseprite / Pixel Studio:**
   - Thu về kích thước canvas chuẩn (nhân vật: `48x48` hoặc `64x64`; thú nhỏ: `64x64`; thú lớn: `96x96`–`128x128`; Boss: `192x192`+).
   - Lượng tử hóa bảng màu (`Palette Quantization`), xóa pixel rác (mixels), làm sạch viền và canh **Pivot chính xác dưới chân nhân vật**.
   - Xuất Sprite Sheet PNG nền trong suốt.
3. **Bước 3 — Sinh Normal Map & Emission Map tự động:**
   - Dùng **Laigter** (miễn phí, mã nguồn mở) hoặc **SpriteIlluminator** để tạo `_NormalMap` (bắt sáng 3D chuẩn khối) và tự tô `_EmissionMap` (vùng mắt phát sáng, lõi plasma, bảng điều khiển).
4. **Bước 4 — Texture 3D Seamless Pixel Art:**
   - Tạo texture `64x64` / `128x128` cho đất nứt, rêu, thép rỉ; kiểm tra nối lặp (`Offset Filter`) trước khi đưa vào Material URP 3D.

---

## 6. Tối ưu Hiệu năng (Performance Budgets)

| Hạng mục | Ngân sách / Giải pháp kỹ thuật |
| :--- | :--- |
| **Object Pooling** | Bắt buộc dùng Pool (`ObjectPool<T>` của Unity) cho đạn, số sát thương bay, hạt tia lửa/bụi, telegraph decal. Tránh `Instantiate`/`Destroy` liên tục trong combat. |
| **Cỏ & chi tiết nhỏ** | Dùng **GPU Instancing** (`Graphics.DrawMeshInstanced`) hoặc Terrain Detail Instancing cho hàng trăm bụi cỏ pixel rung theo gió. |
| **Shadow Distance** | Giới hạn `Shadow Distance = 45m – 60m` (đủ bao phủ khung camera nghiêng 38°), `Shadow Cascades = 2` hoặc `4` tùy FPS. |
| **AI & Vật lý** | Thú hoang ở cách người chơi `> 80m` chuyển sang chế độ ngủ / cập nhật tick chậm (`0.5s – 1.0s` thay vì mỗi frame). |
| **Material Batching** | Dùng `MaterialPropertyBlock` cho hit-flash/đổi tint để không phá vỡ batching của SRP Batcher. |
| **Mục tiêu FPS** | `60 FPS` ổn định ở `1080p` trên GPU tầm trung (GTX 1650 / RTX 3050 hoặc tương đương). |
