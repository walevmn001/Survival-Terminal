# Hướng dẫn Setup Scene HD-2D trên Unity Editor (URP)

> Hướng dẫn từng bước để dựng nhanh Scene test đồ họa HD-2D (`Dev_HD2D_Sandbox.unity`) mang lại chất hình tương phản mạnh, bóng đổ sắc nét và bloom neon kiểu *Ash of Light* trên **Unity URP**.

---

## Quickstart 1-Click cho Milestone M0 (Khuyến nghị)

Toàn bộ shader, scripts, sprite mẫu (`Survivor`, `Volt-Raptor`, `Campfire`, `ScrapGrass` kèm `_NormalMap` & `_EmissionMap`), texture 3D seamless và công cụ tạo scene tự động đã có sẵn trong **`Assets/_Project/`**. Bạn chỉ cần làm **3 bước**:

1. Tạo một project mới trong Unity Hub (**Unity `6000.0 LTS`** hoặc **`2022.3 LTS`**, template **3D (URP)**) và cấu hình **URP Asset** theo **Bước 3** bên dưới (`HDR = On`, `Depth Texture = On`, `Soft Shadows`, `Additional Lights = Per Pixel`, `Shadow Distance = 45–60`).
2. Copy thư mục `Assets/_Project/` từ repo này vào thư mục `Assets/` của Unity Project vừa tạo (chờ Unity biên dịch xong — không cần tạo thêm `.asmdef` hay `.inputactions` asset).
3. Trên thanh menu Unity Editor, bấm:
   - **`Survival Terminal → M0: Build HD-2D Sandbox Scene`**  
     *(Tự động import pixel art `32 PPU / Point`, nối `_NormalMap` & `_EmissionMap` vào Secondary Textures, tạo các Material + `Volume_HD2D_Global.asset`, dựng `Dev_HD2D_Sandbox.unity` đầy đủ ánh sáng hoàng hôn, lửa trại, tháp Terminal, nhân vật & Volt-Raptor.)*
4. Nhấn **Play** để test ngay:
   - **`WASD` / Mũi tên:** Di chuyển 8 hướng theo camera.
   - **`Shift`:** Chạy nhanh.
   - **`Space`:** Né đòn (i-frame dodge roll + cyan flash).
   - **Cuộn chuột:** Zoom camera.
   - **`H`:** Test hiệu ứng **Hit-Flash** (`MaterialPropertyBlock`).

> **Ghi chú:** Shader code **`Assets/_Project/Shaders/HD2D_LitSprite.shader`** đã được viết sẵn (tương thích Unity `2022.3 LTS` & `Unity 6 LTS`, đủ 4 pass `UniversalForward`, `ShadowCaster`, `DepthOnly`, `DepthNormals`). Các mục **Bước 4 – Bước 6** bên dưới giữ lại làm tài liệu tham chiếu nếu bạn muốn tự dựng lại bằng **Shader Graph** hoặc tinh chỉnh thủ công.

---

## Bước 1: Tạo Project mới trong Unity Hub

1. Mở **Unity Hub** -> chọn **New Project**.
2. Phiên bản khuyến nghị: **Unity 6 (`6000.0 LTS`)** hoặc **Unity `2022.3 LTS`**.
3. Chọn template: **3D (URP)** *(Universal 3D)* — **không** chọn template 2D vì thế giới cần camera phối cảnh 3D, Terrain, ánh sáng và bóng đổ thực.
4. Đặt tên project `Survival-Terminal` và tạo bên trong thư mục dự án (hoặc đồng bộ thư mục `Assets/_Project/` từ repo này).

---

## Bước 2: Cài đặt Packages cần thiết

Mở **Window → Package Manager** (`Unity Registry`), kiểm tra/cài đặt các package sau:
- **Input System** (`com.unity.inputsystem`) — khi được hỏi bật New Input System, chọn *Yes* (hoặc *Both* nếu cần tương thích tạm).
- **Cinemachine** (`com.unity.cinemachine` v3.x).
- **2D Sprite** (`com.unity.2d.sprite`) — để mở Sprite Editor và thêm Secondary Textures.
- **Shader Graph** (`com.unity.shadergraph`) — thường đã đi kèm URP.
- **TextMeshPro** — cài sẵn `TMP Essential Resources` khi được nhắc.
- **AI Navigation** (`com.unity.ai.navigation`) — dùng `NavMeshSurface` cho khủng long.
- **Newtonsoft Json** — cài qua nút `+` → *Add package by name...* → `com.unity.nuget.newtonsoft-json`.

---

## Bước 3: Cấu hình URP Asset cho HD-2D

Chọn file URP Asset (mặc định trong `Assets/Settings/PC_RPAsset.asset`, có thể đổi tên thành `URP_HD2D_Asset.asset`) và chỉnh các thông số quan trọng sau:

| Mục | Thông số khuyến nghị | Lý do |
| :--- | :--- | :--- |
| **Rendering → Depth Texture** | `On` | Bắt buộc cho hiệu ứng nước, sương mù, depth-based decals. |
| **Rendering → Opaque Texture** | `On` | Hỗ trợ hiệu ứng năng lượng / biến dạng / kính vỡ. |
| **Quality → HDR** | `On` | **Bắt buộc** để Bloom chỉ phát sáng trên pixel có Emission > 1. |
| **Quality → Anti Aliasing (MSAA)** | `2x` hoặc `4x` | Giữ cạnh mô hình 3D sạch mà không làm nhòe sprite pixel art. |
| **Shadows → Max Distance** | `45` – `60` | Bao trọn góc camera nghiêng 38° với độ phân giải bóng cao. |
| **Shadows → Main Light Resolution** | `2048` hoặc `4096` | Cho bóng nhân vật/công trình sắc đẹp trên mặt đất. |
| **Shadows → Soft Shadows** | `On` (`Medium` / `High`) | Giúp bóng đổ từ sprite hòa tự nhiên vào nền 3D. |
| **Shadows → Additional Lights** | `Per Pixel`, Max `8` | Cho phép nhiều đèn lửa trại / đèn Terminal chiếu đồng thời lên Normal Map của sprite. |

---

## Bước 4: Chuẩn Import Sprite Pixel Art & Secondary Textures

Với **mọi** sprite sheet nhân vật, khủng long, Boss, hoặc cây bụi:

1. Chọn file `.png` trong cửa sổ **Project**.
2. Trong **Inspector**, thiết lập:
   - `Texture Type`: **Sprite (2D and UI)**
   - `Sprite Mode`: **Multiple** (nếu là sprite sheet) hoặc **Single**
   - `Pixels Per Unit`: **32** *(quy chuẩn toàn dự án)*
   - `Mesh Type`: **Full Rect** *(hoặc Tight nhưng giữ chuẩn PPU — Full Rect an toàn hơn cho Shader Graph có Normal Map)*
   - `Filter Mode`: **Point (no filter)** *(giữ cạnh pixel sắc nét tuyệt đối)*
   - `Compression`: **None** *(tránh nén bẩn màu pixel)*
3. Mở **Sprite Editor**:
   - Cắt frame đều nhau (Grid by Cell Size, ví dụ `64x64`).
   - Đặt **Pivot = Bottom** (hoặc `Custom (0.5, 0.05)`) để chân nhân vật luôn chạm sát mặt sàn 3D.
4. **Gắn Normal Map & Emission Map (bắt sáng 3D & Bloom):**
   - Nhớ đặt Import cho file `_NormalMap` là `Texture Type: Normal Map`, `Filter Mode: Point`, `Compression: None`.
   - Trong Sprite Editor (góc trên trái), chuyển dropdown từ `Sprite Editor` sang **`Secondary Textures`**.
   - Bấm `+` thêm 2 dòng:
     - Name: `_NormalMap` → kéo texture normal map tương ứng vào.
     - Name: `_EmissionMap` → kéo texture phát sáng (mắt neon, lõi cơ khí) vào.
   - Bấm **Apply**.

> **Mẹo sản xuất nhanh:** Dùng **Laigter** (free) để sinh nhanh Normal Map từ sprite PNG, sau đó tự tô đen toàn bộ nền của `_EmissionMap` và chỉ giữ lại màu sáng ở mắt/lưỡi giáo/lõi năng lượng.

---

## Bước 5: Tạo Shader Graph `SG_HD2D_LitSprite` & Bật Đổ bóng

### 5.1. Công thức Shader Graph
1. Chuột phải trong `Assets/_Project/Shaders/` → **Create → Shader Graph → URP → Lit Shader Graph**, đặt tên `SG_HD2D_LitSprite`.
2. Mở **Graph Inspector → Graph Settings**:
   - `Surface Type`: **Opaque**
   - `Alpha Clipping`: **Checked** (`Threshold = 0.5`) *(Bắt buộc để sprite đổ bóng đúng theo hình dáng nhân vật thay vì bóng hình chữ nhật!)*
   - `Render Face`: **Both** *(Two Sided — đảm bảo bóng không mất khi xoay hướng)*
   - `Cast Shadows`: **Checked**
3. Tạo các **Properties** trong Blackboard (Reference phải **khớp chính xác** với Secondary Textures):
   - `Texture2D` — Name: `MainTex`, Reference: **`_MainTex`** (Default White)
   - `Texture2D` — Name: `NormalMap`, Reference: **`_NormalMap`** (Mode: `Normal`, Default Bump)
   - `Texture2D` — Name: `EmissionMap`, Reference: **`_EmissionMap`** (Default Black)
   - `Color` — Name: `EmissionColor`, Reference: `_EmissionColor` (**Mode: HDR**, default White)
   - `Float` — Name: `EmissionIntensity`, Reference: `_EmissionIntensity` (default `2.5`)
   - `Color` — Name: `FlashColor`, Reference: `_FlashColor` (**Mode: HDR**, default White)
   - `Float` — Name: `FlashAmount`, Reference: `_FlashAmount` (`Slider 0..1`, default `0`)
   - `Float` — Name: `AlphaCutoff`, Reference: `_AlphaCutoff` (default `0.5`)
4. Nối Node trong Graph:
   - `Sample Texture 2D (_MainTex)` (dùng `UV`) →:
     - `A` → `Fragment.Alpha` (còn `_AlphaCutoff` → `Fragment.Alpha Clip Threshold`).
     - `RGBA` → **Lerp** `(A = BaseTex, B = FlashColor, T = FlashAmount)` → `Fragment.Base Color`.
   - `Sample Texture 2D (_NormalMap)` (Type = `Normal`) → `Fragment.Normal (Tangent Space)`.
   - `Sample Texture 2D (_EmissionMap)` × `_EmissionColor` × `_EmissionIntensity` → `Fragment.Emission`.
5. Nhấn **Save Asset**, sau đó tạo Material `Mat_HD2D_LitSprite` từ shader này và gán cho mọi `SpriteRenderer` trong thế giới.

### 5.2. Pitfall Bắt buộc lưu ý: Bật Cast/Receive Shadows trên `SpriteRenderer`

> [!IMPORTANT]
> Mặc định trong Unity Inspector, component `SpriteRenderer` **ẩn** hai thuộc tính `Cast Shadows` và `Receive Shadows`. Nếu bạn không bật chúng bằng code hoặc Debug Mode, nhân vật HD-2D sẽ **không đổ bóng** xuống sàn 3D dù Shader đã cấu hình đúng!

Có 2 cách bật:
- **Cách 1 (Khuyến nghị — Tự động hóa):** Gắn script `HD2DSpriteShadowSetup.cs` lên prefab nhân vật/khủng long/cây:
  ```csharp
  using UnityEngine;
  using UnityEngine.Rendering;

  [RequireComponent(typeof(SpriteRenderer))]
  public class HD2DSpriteShadowSetup : MonoBehaviour
  {
      [SerializeField] private ShadowCastingMode shadowMode = ShadowCastingMode.TwoSided;
      [SerializeField] private bool receiveShadows = true;

      private void Awake() => Apply();
      private void OnValidate() => Apply();

      private void Apply()
      {
          var sr = GetComponent<SpriteRenderer>();
          if (sr == null) return;
          sr.shadowCastingMode = shadowMode;
          sr.receiveShadows = receiveShadows;
      }
  }
  ```
- **Cách 2 (Thủ công trong Editor):** Nhấn biểu tượng **3 chấm góc trên phải Inspector** → chọn **Debug**, sau đó chỉnh:
  - `Cast Shadows` = **Two Sided**
  - `Receive Shadows` = **Checked**

---

## Bước 6: Camera Cinemachine & Global Volume Profile

### 6.1. Camera Cinemachine (Tỉ lệ *Ash of Light*)
1. Thêm `Cinemachine Camera` vào Scene, đặt `Follow` là GameObject `Player`.
2. Trên **Main Camera**:
   - `Projection`: **Perspective**
   - `Field of View (FOV)`: **`35`**
3. Trên **Cinemachine Camera**:
   - Rotation X (Pitch): **`38°`** (có thể tinh chỉnh `35° – 42°`)
   - Body: `Follow` → `Follow Offset`: **`(0, 11.5, -14.5)`**
   - Damping: `(0.4, 0.4, 0.4)` để camera lướt theo êm ái.

### 6.2. Global Volume Post-Processing (`Volume_HD2D_Global`)
1. Tạo **GameObject → Volume → Global Volume**, bấm **New** để tạo Profile.
2. Thêm các Override sau:
   - **Tonemapping:** Mode = `ACES`
   - **Bloom:** Threshold = `1.05`, Intensity = `0.55`, Scatter = `0.65`, Tint = trắng hơi cyan nhạt
   - **Depth of Field:** Mode = `Bokeh` (hoặc `Gaussian` nếu muốn nhẹ GPU hơn), lấy nét đúng khoảng cách camera → Player (`~18.5m`), Aperture thấp để chỉ làm mờ nhẹ rìa xa và cận cảnh.
   - **Color Adjustments:** Post Exposure = `+0.1`, Contrast = `+12`, Saturation = `+8`.
   - **Vignette:** Intensity = `0.22`, Smoothness = `0.45`.
3. Vào **Window → Rendering → Lighting → Environment**:
   - Bật **Fog** (`Exponential Squared`), màu xám xanh hoàng hôn `#1B2834`, Density khoảng `0.012 – 0.018`.
   - Giảm ánh sáng môi trường (`Ambient Intensity`) xuống `0.5 – 0.7` để lửa trại và tháp Terminal nổi bật rực rỡ.

---

## Bước 7: Checklist Kiểm thử Scene HD-2D Đầu tiên (`Dev_HD2D_Sandbox`)

Trước khi chuyển sang Milestone M1, xác nhận đạt toàn bộ các mục sau trong Game View:

- [ ] **Đổ bóng thực:** Nhân vật và khủng long pixel art tạo bóng mềm rõ hình dáng xuống mặt đất 3D khi đứng dưới ánh nắng xiên.
- [ ] **Bắt sáng Normal Map:** Đứng bên trái lửa trại thì cạnh phải nhân vật sáng ánh cam ấm, cạnh trái chìm trong ánh xanh lạnh của môi trường.
- [ ] **Bloom chọn lọc:** Mắt cyan của khủng long, lưỡi giáo plasma và tháp Terminal phát hào quang neon rực rỡ, nhưng áo/tường thông thường không bị chói lóa.
- [ ] **Pixel sắc nét:** Khi phóng to màn hình, cạnh pixel vẫn vuông vắn rõ nét (`Point Filtering`), không có viền mờ hoặc răng cưa xám quanh Alpha Clip.
- [ ] **Không khí chiều sâu:** Hậu cảnh tàn tích xa mờ nhẹ bởi sương mù và Depth of Field kiểu diorama.
- [ ] **Hiệu năng:** Kiểm tra **Stats** trong Game View đạt ổn định `>= 60 FPS` ở độ phân giải `1920x1080`.
