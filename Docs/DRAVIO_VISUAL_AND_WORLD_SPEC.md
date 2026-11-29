# DRAVIO — BẢN ĐẶC TẢ TỔNG THỂ THIẾT KẾ THẾ GIỚI, MÀU SẮC, SHADER & PIPELINE ĐỒ HỌA (ALL-IN-ONE AI SPEC)

> **Chỉ thị mở đầu dành cho AI Agent thực thi:** Bạn đang đóng vai trò **Lead Technical Artist & Senior Unity 6 URP Engineer** cho dự án [**Dravio — Unity Edition**](https://github.com/nldanh13/dravio-unity). Nhiệm vụ của bạn là tái tạo chính xác cấu trúc thế giới đa tầng, bảng màu, ánh sáng, chất liệu vẽ tay, hệ thống nước/mây/bầu trời và bố cục diorama của bức ảnh concept mục tiêu trực tiếp vào dự án Unity hiện có. **Ràng buộc bất biến:**
>
> 1. Chỉ chỉnh sửa hoặc bổ sung ở tầng trình diễn (`Assets/Dravio/Art`, `Assets/Dravio/Environment`, [`Assets/Dravio/Scenes`](https://github.com/nldanh13/dravio-unity/tree/main/Assets/Dravio/Scenes), [`Assets/Dravio/Scripts`](https://github.com/nldanh13/dravio-unity/tree/main/Assets/Dravio/Scripts), `Assets/Dravio/UI`) và pipeline Blender (`scripts/art/`).
>
> 2. **Tuyệt đối không phá vỡ** kiến trúc C# thuần trong [`Assets/Dravio/Domain`](https://github.com/nldanh13/dravio-unity/tree/main/Assets/Dravio/Domain) và phải giữ toàn bộ unit test trong `Assets/Dravio/Tests` luôn pass.
>
> 3. Toàn bộ shader, vật liệu và cấu hình render phải tương thích **Unity `6000.6.10f1`** ([ProjectVersion.txt](https://github.com/nldanh13/dravio-unity/blob/main/ProjectSettings/ProjectVersion.txt)) và **URP `17.6.0`** ([Packages/manifest.json](https://github.com/nldanh13/dravio-unity/blob/main/Packages/manifest.json)).

## 1. Triết lý mỹ thuật & Quy tắc thị giác bắt buộc

* **Phong cách mục tiêu:** **Stylized Hand-Painted 3D — Cozy Ancient Fantasy Diorama** (kết hợp sự trong trẻo, giàu sức sống của hoạt hình vẽ tay Studio Ghibli với bố cục mô hình đảo đa tầng sắc nét, dễ đọc của game xây dựng khu bảo tồn rồng).

* **Nguyên tắc tương phản nhiệt độ màu (Color Temperature Contrast):**

  * **Trung tâm (Đảo chính):** Nắng vàng ấm + cỏ xanh lục tươi + gỗ nâu ấm + hồng anh đào → tạo cảm giác an toàn, thân thiện, là tâm điểm thị giác.

  * **Góc dưới-trái (Thủy vực & Vực sâu):** Chuyển dần từ ngọc lam sáng sang xanh đại dương rồi chìm vào xanh tím đen phát quang cyan → tạo chiều sâu kịch tính và bí ẩn.

  * **Góc trên-phải (Đảo nổi & Tinh tú):** Trắng mây nhẹ nhàng chuyển sang xanh đêm đầy sao và tím thiên hà → tạo cảm giác bay bổng, kỳ ảo.

  * **Góc dưới-phải (Cao nguyên phế tích):** Xám lạnh, độ bão hòa thấp, phủ sương → tự nhiên lùi về nền phụ, báo hiệu vùng chưa mở khóa/thám hiểm mà không tranh sáng với trung tâm.

* **Quy tắc hình khối (Shape Language):**

  * Mọi cạnh đá, gỗ, bậc thang, mái nhà đều **vát cạnh mềm (bevel/chamfer)**, tỷ lệ hơi đậm khối (chunky silhouette) để đọc rõ ở khoảng cách camera 45–65m.

  * Tránh tuyệt đối chi tiết vụn siêu nhỏ, nhiễu PBR tả thực, bóng đổ đen kịt, hay độ bóng kim loại phản chiếu gắt.

## 2. Cấu trúc phân cấp Scene & Tọa độ không gian chi tiết

Quy ước hệ đo lường: **1 Unity unit = 1 mét**, mặt sân cỏ chính tại `Y = 0.0`. Trục nhìn chính của camera đi từ góc dưới-trái lên trên-phải.

### 2.1 Cây phân cấp chuẩn cho `AncientSanctuary.unity`

```
AncientSanctuary (Scene Root)
├── 00_Systems
│   ├── ConnectedWorldController
│   ├── IslandScenery
│   ├── HabitatPlotsManager
│   └── LivingSanctuaryPresentation
├── 01_Lighting_And_Sky
│   ├── Sun_DirectionalLight
│   ├── URP_GlobalVolume
│   ├── DualSky_Dome
│   └── LocalLights (WarmCottage, WarmGreenhouse, AbyssCrystal, AbyssShrooms, AstralPortal)
├── 02_Camera_Rig
│   ├── IslandCamera_Root (IslandCamera.cs + IslandFeel.cs)
│   └── CameraAnchors (Overview, Meadow, AquaticAbyss, SkyAstral, RuinedPlateau)
├── 03_Zone1_OriginMeadow (Y = 0.0 .. +4.5)
│   ├── Terrain_MainPlateau_And_Cliffs
│   ├── Landmarks (SunArchway, CherryBlossomTree, GreenhouseTower, SanctuaryCottage, MarketStall, DragonNest)
│   ├── LotusPond_And_Waterfall (WaterMesh, WoodenPier, PavilionDeck, WaterfallRibbon)
│   ├── Props (WoodenFences, Wildflowers, SteppingStones, Lanterns)
│   └── HabitatPlots_Zone1 (Plots 01..04)
├── 04_Zone2_AquaticAbyss (Y = -2.0 .. -18.0)
│   ├── Tier1_CoastalMangrove (Y = -2.0 .. -5.0)
│   ├── Tier2_CoralReefTerraces (Y = -6.0 .. -11.0)
│   ├── Tier3_BioluminescentCavern (Y = -12.0 .. -18.0)
│   ├── CascadingWaterfalls_Zone2 (3 bậc thác liên tiếp)
│   └── HabitatPlots_Zone2 (Plots 05..08)
├── 05_Zone3_SkyAstral (Y = +10.0 .. +26.0)
│   ├── Island_WindmillOutpost (Y = +11.0)
│   ├── Island_TwinBridge (Y = +16.0)
│   ├── Island_AstralPortal (Y = +24.0)
│   ├── SkyWindStreams (Spline Ribbons từ SunArchway lên đảo nổi)
│   └── HabitatPlots_Zone3 (Plots 09..12)
├── 06_Zone4_RuinedPlateau (Y = -6.0 .. -12.0)
│   ├── Cliffs_DarkSlate
│   ├── RuinedArches_And_DeadRoots
│   └── FogCurtain_LockMask
├── 07_Zone5_CloudSea_And_Vista
│   ├── CloudSea_LayerLow (Y = -6.0 .. -14.0)
│   ├── DistantMountains_LeftVista (Z = +70 .. +160)
│   └── DistantWaterfalls_Cards
├── 08_VFX_Atmosphere
│   ├── VFX_WaterfallFoam_All
│   ├── VFX_CherryPetals
│   ├── VFX_AbyssSpores
│   ├── VFX_AstralStars
│   └── VFX_GoldenButterfly
└── 09_Dragons_And_Navigation
    ├── NavMesh_Zone1_Meadow
    ├── Splines_Zone2_AquaticSwim
    ├── Splines_Zone3_SkyGlide
    └── HeroDragons (Emberling_Red, BabyDragon_Azure, WaterDragons_Abyss)

```

### 2.2 Tọa độ chi tiết các Công trình điểm nhấn (Hero Landmarks)

| Mã Landmark | Vùng | Tọa độ `(X, Y, Z)` | Kích thước ước lượng `(W × H × D)` | Mô tả hình khối & chi tiết thị giác bắt buộc | 
| ----- | ----- | ----- | ----- | ----- | 
| `LM_DragonNest` | Zone 1 | `(-4.5, 0.0, -4.0)` | `4.5 × 1.4 × 4.5` | Tổ đan bằng cành gỗ và viền đá tròn, bên trong đặt 4–5 quả trứng rồng cỡ lớn (0.8–1.1m) vỏ trắng kem có đốm xanh lam, vàng mật và hồng pastel. | 
| `LM_SunArchway` | Zone 1 | `(4.0, 0.2, 11.0)` | `7.5 × 8.0 × 2.5` | Cổng vòm đá cổ chạm khắc phù điêu, phủ dây leo và rêu xanh trên đỉnh; viên đá khóa (keystone) chạm **biểu tượng Mặt Trời phát sáng vàng ấm** (`#FFD966`); phía trước có 3 bậc thang đá dẫn vào thảm hoa. | 
| `LM_CherryBlossom` | Zone 1 | `(-5.5, 0.5, 10.5)` | `10.5 × 9.5 × 10.0` | Thân gỗ nâu sẫm uốn lượn rễ bám chắc vào nền đất, tán lá chia 5–7 khối mây hoa hồng phấn bồng bềnh tỏa bóng xuống sân rồng. | 
| `LM_GreenhouseTower` | Zone 1 | `(-14.5, 2.2, 7.5)` | `7.0 × 10.5 × 7.0` | Khối dưới là nhà kính vòm cong khung gỗ có ánh sáng vàng hắt ra từ bên trong; khối trên là chòi quan sát bằng gỗ có mái vải căng hình cánh buồm màu cam kem. | 
| `LM_SanctuaryCottage` | Zone 1 | `(16.5, 0.4, 6.0)` | `9.5 × 6.5 × 7.5` | Nhà gỗ cổ ấm cúng, mái ngói uốn cong màu xanh lam-ngọc (`#497A7E`), ống khói đá, cửa vòm gỗ tỏa sáng đèn lồng vàng; bên trái liền kề sạp vải kem có bàn gỗ trưng bày vật phẩm. | 
| `LM_LotusPond` | Zone 1 | `(9.5, -0.4, -7.5)` | `12.0 × 1.5 × 10.5` | Hồ nước trong xanh ngọc có lá sen, hoa sen hồng, cầu gỗ cong dẫn ra sàn chòi che vải kem nhô ra mép vực; rìa trước hồ mở miệng thác đổ thẳng xuống tầng mây. | 
| `LM_MangroveDock` | Zone 2 (Bậc 1) | `(-25.0, -3.2, -3.5)` | `6.5 × 4.5 × 6.5` | Sàn gỗ đóng cọc trên mặt nước cạn, mái vải trắng kem, xung quanh là 2 cây đước có bộ rễ cong cắm xuống bãi cát vàng sáng. | 
| `LM_CoralSanctuary` | Zone 2 (Bậc 2) | `(-31.0, -8.5, -13.5)` | `14.0 × 4.0 × 12.0` | Các thềm đá ngập nước cạn bao quanh bởi cụm san hô cành hồng, cam, tím; rồng nước lượn giữa dòng thác đổ từ bậc 1 xuống bậc 3. | 
| `LM_CrystalShrine` | Zone 2 (Bậc 3) | `(-28.0, -16.5, -23.0)` | `8.0 × 7.5 × 8.0` | Đài đá tròn chìm trong hang đá tối, chính giữa là cụm tinh thể pha lê xanh lam phát quang mạnh (`HDR 3.0`), vây quanh bởi nấm phát sáng tím-xanh và cổng vòm đá ngầm. | 
| `LM_WindmillOutpost` | Zone 3 | `(+19.0, 11.5, 20.0)` | `11.0 × 9.0 × 11.0` | Đảo đá nổi chóp ngược, đặt 2 cột cánh buồm/cối xay gió gỗ xoay chậm theo gió và luồng khí phát sáng uốn quanh chân đảo. | 
| `LM_TwinSkyIslands` | Zone 3 | `(+32.0, 16.5, 28.0)` | `22.0 × 12.0 × 15.0` | Hai đảo nổi nối nhau bằng cầu đá vòm cổ; khe giữa hai đảo có dòng thác đổ xuống biển mây trắng. | 
| `LM_AstralPortal` | Zone 3 | `(+48.0, 24.5, 38.0)` | `13.0 × 11.0 × 13.0` | Đảo đá trắng ngà ở góc xa trên-phải, chính giữa là đền vòm đá trắng với khe năng lượng xanh ngọc phát sáng (`HDR 3.2`) và vòng xoáy sương tím-trắng dưới đáy đảo. | 
| `LM_RuinedGates` | Zone 4 | `(+29.0, -8.0, -21.0)` | `18.0 × 8.0 × 16.0` | Cụm vòm đá gãy đổ, trụ rêu xám và rễ cây khô tối màu ẩn hiện trong làn sương xanh xám. | 

### 2.3 Danh sách 12 vị trí `HabitatPlots` chuẩn hóa

Mỗi ô `HabitatPlot` dùng prefab chuẩn `PF_HabitatPlot_Meadow` (viền gỗ + nền đất cát), `PF_HabitatPlot_Abyss` (viền đá khắc rune phát quang cyan), hoặc `PF_HabitatPlot_Sky` (viền đá sáng + cỏ vàng lục).

| Plot ID | Vùng | Tọa độ `(X, Y, Z)` | Góc quay `Y` | Kích thước | Trạng thái mặc định | 
| ----- | ----- | ----- | ----- | ----- | ----- | 
| `PLOT_M01` | Zone 1 (Gờ trái) | `(-14.0, 1.0, 0.5)` | `12°` | `6.5 × 6.5m` | Mở sẵn (U0/U1) | 
| `PLOT_M02` | Zone 1 (Sau trái) | `(-19.5, 1.8, 7.0)` | `18°` | `6.0 × 6.0m` | Mở sẵn | 
| `PLOT_M03` | Zone 1 (Rìa phải) | `(20.5, 0.2, -3.0)` | `-10°` | `6.5 × 6.5m` | Mở sẵn | 
| `PLOT_M04` | Zone 1 (Cạnh nhà) | `(13.5, 0.2, 1.0)` | `-8°` | `6.0 × 6.0m` | Mở sẵn | 
| `PLOT_A01` | Zone 2 (Bậc cát) | `(-21.5, -3.0, -7.5)` | `20°` | `6.0 × 6.0m` | Mở theo tiến trình Thủy | 
| `PLOT_A02` | Zone 2 (Bậc san hô 1) | `(-29.5, -7.8, -11.5)` | `15°` | `6.5 × 6.5m` | Mở theo tiến trình Thủy | 
| `PLOT_A03` | Zone 2 (Bậc san hô 2) | `(-36.5, -9.2, -16.5)` | `22°` | `6.0 × 6.0m` | Mở theo tiến trình Thủy | 
| `PLOT_A04` | Zone 2 (Vực pha lê) | `(-22.5, -15.2, -21.5)` | `-12°` | `6.5 × 6.5m` | Mở theo tiến trình Vực sâu | 
| `PLOT_S01` | Zone 3 (Đảo cối xay) | `(19.0, 11.7, 20.0)` | `-25°` | `6.5 × 6.5m` | Mở theo tiến trình Trời | 
| `PLOT_S02` | Zone 3 (Đảo đôi trái) | `(27.5, 16.8, 27.5)` | `-20°` | `6.0 × 6.0m` | Mở theo tiến trình Trời | 
| `PLOT_S03` | Zone 3 (Đảo đôi phải) | `(36.5, 16.8, 29.0)` | `-15°` | `6.0 × 6.0m` | Mở theo tiến trình Trời | 
| `PLOT_S04` | Zone 3 (Thềm Tinh tú) | `(46.5, 24.6, 36.5)` | `-30°` | `6.5 × 6.5m` | Mở theo tiến trình Tinh tú | 

## 3. Bảng màu chuẩn & Bố cục Texture Atlas dùng chung

### 3.1 Master Color Palette (Hex & thông số Material)

| Vật liệu / Đối tượng | Highlight (Hex) | Base Albedo (Hex) | Shadow Tint (Hex) | Emissive / Accent (Hex & HDR) | Smoothness | 
| ----- | ----- | ----- | ----- | ----- | ----- | 
| **Cỏ sân chính** | `#C8E264` | `#88C449` | `#46783F` | Hoa `#FFF7D6`, `#F4A6C8`, `#B39CFF` | `0.08` | 
| **Đất nền HabitatPlot** | `#E8CE9D` | `#D4B47E` | `#9E7D52` | Viền cỏ `#74AB43` | `0.05` | 
| **Đá vách đảo chính** | `#C4B3A0` | `#8F7E70` | `#5B525A` | Rêu mặt trên `#689E4A` | `0.12` | 
| **Gỗ công trình & rào** | `#C99563` | `#8F5E38` | `#543628` | Đèn cửa sổ `#FFC45C` (HDR `2.2`) | `0.18` | 
| **Mái ngói nhà chính** | `#6EA3A3` | `#497A7E` | `#2E4E59` | Viền kem `#E8D4B0` | `0.25` | 
| **Vải bạt / Chòi / Buồm** | `#FFF5DC` | `#EAD4A6` | `#B89C76` | Viền cam `#DF8C4E` | `0.10` | 
| **Tán cây xanh** | `#9DD454` | `#5FA13B` | `#2E6138` | Thân gỗ `#6E4C34` | `0.05` | 
| **Tán hoa anh đào** | `#FFD9EA` | `#F69DC2` | `#C86595` | Cánh hoa `#FFE6F2` | `0.08` | 
| **Rồng đỏ (Emberling)** | `#FF734D` | `#DF482C` | `#962925` | Bụng `#FCE0A6`, sừng `#F5B95B` | `0.32` | 
| **Rồng xanh nhỏ** | `#6CE0FF` | `#2FB2ED` | `#1C6FA8` | Bụng `#FFE27A`, bướm `#FFF08A` (HDR `2.0`) | `0.35` | 
| **Nước cạn & Hồ sen** | `#94F7FF` | `#2FD9E8` | `#1286B5` | Bọt trắng `#F2FDFF` | `0.85` | 
| **San hô đa sắc** | `#FF96AB` | `#F25C7E` | `#9E2E58` | Cam `#FF9C59`, Tím `#A46BFF` | `0.20` | 
| **Vách đá vực sâu** | `#1B3B66` | `#0F2342` | `#081226` | Tinh thể `#22F2FF` (HDR `3.0`), Nấm `#7A63FF` (HDR `2.4`) | `0.22` | 
| **Đảo nổi & Luồng gió** | `#C8E074` | `#92B852` | `#5E707A` | Dải gió `#78EDFF` (HDR `1.8`) | `0.15` | 
| **Vùng Tinh tú** | `#4B4799` | `#1C2359` | `#0D1236` | Đền trắng `#DCE8FF`, Khe sáng `#5CEBFF` (HDR `3.2`) | `0.28` | 
| **Cao nguyên phế tích** | `#6E7E85` | `#47545C` | `#2A343B` | Rêu xám `#4A5E52`, Sương `#7D90A6` | `0.10` | 
| **Biển mây & Bầu trời** | `#FFFDF7` | `#57A8EC` → `#CBEFFF` | `#9EB5DC` | Đường chân trời `#E4F6FF` | `0.00` | 

### 3.2 Quy chuẩn Texture Atlas dùng chung (`T_Dravio_WorldAtlas_2048.png`)

Để tối ưu SRP Batcher (gom hàng trăm prop vào dưới 150 draw call), toàn bộ props tĩnh dùng chung 1 tấm **Hand-Painted Trim/Gradient Atlas `2048×2048`** chia lưới `4×4` (mỗi ô `512×512`, bleed mép `8px`, lọc Bilinear, nén BC7/ASTC):

* **Hàng 1 (V: `0.75..1.00`):** Ô 1: Gradient cỏ nắng; Ô 2: Đất cát HabitatPlot; Ô 3: Đá ấm đảo chính (có nét cọ nhẹ); Ô 4: Đá cổ rêu (Cổng Mặt Trời).

* **Hàng 2 (V: `0.50..0.75`):** Ô 1: Ván gỗ ấm (cầu, rào, khung nhà); Ô 2: Ngói cong xanh lam; Ô 3: Vải bạt kem & cam; Ô 4: Đá trắng tinh tú & hoa văn vàng.

* **Hàng 3 (V: `0.25..0.50`):** Ô 1: Tán lá xanh (gradient gốc→ngọn); Ô 2: Hoa anh đào (gradient hồng đậm→phấn); Ô 3: San hô hồng/cam/tím; Ô 4: Đá vực sâu & đá phế tích xám.

* **Hàng 4 (V: `0.00..0.25`):** Ô 1: Tinh thể pha lê & nấm phát sáng; Ô 2: Lá sen & hoa sen; Ô 3: Đèn lồng/kính phát sáng; Ô 4: Hoa dại & chi tiết nhỏ.

## 4. Đặc tả Camera Diorama (`IslandCamera.cs` & `IslandFeel.cs`)

Cập nhật `IslandCamera.cs` ([`Assets/Dravio/Scripts`](https://github.com/nldanh13/dravio-unity/tree/main/Assets/Dravio/Scripts)) theo các thông số khóa sau:

* **Loại Camera:** Perspective, `Near Clip = 0.5`, `Far Clip = 350.0`.

* **Góc nhìn Diorama cố định:**

  * `DefaultFOV = 28.0°` | `MinFOV = 20.0°` (zoom sát xem rồng) | `MaxFOV = 34.0°` (nhìn toàn cảnh 5 vùng).

  * `DefaultDistance = 58.0m` | `MinDistance = 26.0m` | `MaxDistance = 72.0m`.

  * `Pitch = 35.5°` (khi zoom gần có thể hạ nhẹ xuống `29°` để nhìn rõ mặt rồng và kiến trúc nhà gỗ).

  * `Yaw = -38.0°` (khóa cứng hoặc chỉ cho nghiêng parallax theo vị trí chuột tối đa `±4.5°` để không làm lộ mặt sau núi nền).

* **Giới hạn Pan (World Bounds):** `X ∈ [-38, +44]`, `Z ∈ [-26, +36]`, damping mượt `SmoothDamp = 0.14s`, hỗ trợ kéo chuột trái/giữa và cảm ứng 1 ngón pan + 2 ngón pinch-zoom qua Unity Input System (`1.20.1`).

* **5 Điểm neo Camera chuyển vùng nhanh (Camera Anchors):**

  * `Overview`: Target `(2, 0, 2)`, Distance `64m`, FOV `30°` (khớp bố cục toàn cảnh của ảnh mẫu).

  * `Meadow`: Target `(0, 0.5, 1)`, Distance `36m`, FOV `26°`.

  * `AquaticAbyss`: Target `(-28, -10, -14)`, Distance `40m`, FOV `28°`.

  * `SkyAstral`: Target `(32, 17, 27)`, Distance `42m`, FOV `28°`.

  * `RuinedPlateau`: Target `(28, -8, -20)`, Distance `38m`, FOV `28°`.

## 5. Cấu hình URP, Ánh sáng, Skybox & Post-Processing

### 5.1 Thiết lập URP Pipeline Asset (`URP_Dravio_High.asset`)

* **Rendering:** `Depth Texture = ON` (bắt buộc cho Shader nước và biển mây), `Opaque Texture = ON`, `HDR = ON`, `MSAA = 4x`, `SRP Batcher = ON`.

* **Shadows:** `Main Light = Per Pixel`, `Cast Shadows = ON`, `Shadow Resolution = 4096` (hoặc `2048` trên mobile), `Max Distance = 150m`, `Cascade Count = 4` (`0.08, 0.22, 0.48`), `Depth Bias = 1.0`, `Normal Bias = 1.2`, `Soft Shadows = Medium`.

* **Additional Lights:** `Per Pixel`, `Per Object Limit = 4`, `Cast Shadows = OFF` (tất cả đèn cục bộ chỉ tạo màu không khí, không đổ bóng để giữ 60 FPS).

### 5.2 Bảng thông số Ánh sáng toàn cảnh

| Đèn | Loại | Vị trí / Góc quay | Màu (Hex) | Intensity | Range | Ghi chú | 
| ----- | ----- | ----- | ----- | ----- | ----- | ----- | 
| `Sun_DirectionalLight` | Directional | Rot `(42°, -48°, 0°)` | `#FFF1CC` | `1.40` | ∞ | Soft Shadows, Shadow Strength `0.62` | 
| `Env_Gradient` | Ambient Gradient | Global Lighting | Sky `#7CC2FF` / Eq `#D8ECFF` / Gnd `#5E70A0` | `1.0` | ∞ | Nhuộm bóng đổ sang xanh tím dịu | 
| `Light_Greenhouse` | Point | `(-14.5, 3.8, 7.5)` | `#FFB84D` | `2.4` | `9m` | Hắt ánh vàng ấm qua vòm kính | 
| `Light_Cottage` | Point | `(16.0, 2.2, 5.0)` | `#FFB84D` | `2.2` | `9m` | Chiếu sáng hiên nhà gỗ và sạp vải | 
| `Light_PondPavilion` | Point | `(12.5, 1.5, -9.0)` | `#FFC76E` | `1.6` | `7m` | Tạo điểm ấm bên mép hồ sen | 
| `Light_SunArch` | Point | `(4.0, 6.2, 11.0)` | `#FFE07D` | `1.8` | `8m` | Nhấn biểu tượng Mặt Trời trên cổng | 
| `Light_AbyssCrystal` | Point | `(-28.0, -14.5, -23.0)` | `#1EF2FF` | `5.0` | `20m` | Nguồn sáng chính cho toàn bộ vực sâu | 
| `Light_AbyssShrooms` | Point | `(-34.5, -15.0, -21.0)` | `#7A63FF` | `3.0` | `12m` | Tạo tương phản tím-xanh trên vách hang | 
| `Light_AstralPortal` | Point | `(+48.0, 27.5, 38.0)` | `#5CEBFF` | `4.2` | `16m` | Chiếu sáng đền đá trắng góc trên-phải | 

### 5.3 URP Global Volume (Post-Processing)

* **Tonemapping:** `Neutral` (ưu tiên giữ độ tươi của cỏ xanh và hoa hồng anh đào) hoặc `ACES` nếu giảm nhẹ Saturation xuống `+8`.

* **Color Adjustments:** `Post Exposure = +0.15`, `Contrast = +8`, `Saturation = +12`.

* **Shadows Midtones Highlights:** `Shadows = (0.94, 0.96, 1.04, 0)` (đẩy bóng sâu về lạnh nhẹ), `Highlights = (1.03, 1.01, 0.96, 0)` (đẩy vùng sáng về vàng ấm).

* **Bloom:** `Threshold = 1.08`, `Intensity = 0.42`, `Scatter = 0.65`, `Tint = #E6F8FF`, `High Quality Filtering = ON`.

* **Vignette:** `Color = #142238`, `Intensity = 0.14`, `Smoothness = 0.45`.

## 6. Đặc tả kỹ thuật & Mã HLSL cốt lõi cho 6 Shader URP

Đặt toàn bộ shader trong `Assets/Dravio/Art/Shaders/` và các file `.hlsl` dùng chung trong `Assets/Dravio/Art/Shaders/Includes/`.

### 6.1 File Include dùng chung (`DravioToonLighting.hlsl`)

Cung cấp hàm chiếu sáng Stylized 3-band cho mọi Shader Graph (qua Custom Function Node) hoặc Hand-written URP HLSL Shader:

```
#ifndef DRAVIO_TOON_LIGHTING_INCLUDED
#define DRAVIO_TOON_LIGHTING_INCLUDED

void DravioStylizedMainLight_float(
    float3 WorldPos,
    float3 WorldNormal,
    float3 ViewDir,
    float3 BaseColor,
    float3 ShadowTint,
    float RampThreshold,
    float RampSmoothness,
    float3 RimColor,
    float RimPower,
    float RimStrength,
    out float3 OutColor)
{
#ifdef SHADERGRAPH_PREVIEW
    float3 lightDir = normalize(float3(0.5, 0.7, 0.4));
    float3 lightColor = float3(1.0, 0.95, 0.85);
    float shadowAtten = 1.0;
#else
    float4 shadowCoord = TransformWorldToShadowCoord(WorldPos);
    Light mainLight = GetMainLight(shadowCoord);
    float3 lightDir = mainLight.direction;
    float3 lightColor = mainLight.color;
    float shadowAtten = mainLight.shadowAttenuation * mainLight.distanceAttenuation;
#endif

    float NdotL = dot(normalize(WorldNormal), lightDir);
    float litFactor = smoothstep(RampThreshold - RampSmoothness, RampThreshold + RampSmoothness, NdotL) * shadowAtten;

    // Pha màu vùng tối sang ShadowTint xanh tím thay vì nhân đen
    float3 shadedAlbedo = lerp(BaseColor * ShadowTint, BaseColor * lightColor, litFactor);

    // Rim Light chỉ hiện ở cạnh đón sáng
    float fresnel = pow(1.0 - saturate(dot(normalize(WorldNormal), normalize(ViewDir))), RimPower);
    float3 rim = RimColor * fresnel * RimStrength * saturate(NdotL + 0.25);

    OutColor = shadedAlbedo + rim;
}
#endif

```

### 6.2 Thông số chi tiết 6 Shader bắt buộc

| Tên Shader | Render Queue / Mode | Properties bắt buộc | Logic xử lý cốt lõi | 
| ----- | ----- | ----- | ----- | 
| **`SG_Dravio_StylizedSurface`** (Đá, cỏ, nhà, hàng rào) | Opaque / Alpha Clip OFF | `_BaseMap`, `_BaseColor`, `_ShadowTint (#5B6894)`, `_RampThreshold (0.15)`, `_RampSmoothness (0.18)`, `_TopColor (#72AE44)`, `_TopThreshold (0.62)`, `_TopSmoothness (0.15)`, `_AOStrength (0.35)` | Gọi `DravioStylizedMainLight`; pha `_TopColor` lên bề mặt có `WorldNormal.y > _TopThreshold` để rêu/cỏ tự động phủ đỉnh vách đá; nhân `VertexColor.r` làm AO khe đá; cộng thêm Additional Lights từ URP. | 
| **`SG_Dravio_DragonCharacter`** (Rồng & Trứng) | Opaque | `_BaseMap`, `_ShadowTint (#685B8C)`, `_RampThreshold (0.08)`, `_RampSmoothness (0.22)`, `_RimColor (#FFF3C4)`, `_RimPower (3.8)`, `_RimStrength (0.55)`, `_SubsurfaceColor (#FF5A36)` | Dùng `DravioStylizedMainLight` với độ mượt ramp cao hơn; thêm dải màu ấm `_SubsurfaceColor` ở vùng biên `NdotL ∈ [-0.1, 0.2]` để da và màng cánh rồng có sức sống. | 
| **`SG_Dravio_PainterlyFoliage`** (Cây xanh, anh đào, bụi hoa) | Alpha Clip (`Cutoff = 0.45`), Two-Sided | `_LeafAlphaMap`, `_BottomColor`, `_TopColor`, `_ShadowTint`, `_WindSpeed (1.6)`, `_WindStrength (0.12)` | Pha `_BottomColor` → `_TopColor` theo `ObjectPos.y` (hoặc `VertexColor.b`); dịch chuyển Vertex theo `sin(_Time.y * _WindSpeed + WorldPos.x * 0.7 + WorldPos.z * 0.5) * _WindStrength * VertexColor.g`; sử dụng Spherical Normal đã bake từ Blender. | 
| **`SG_Dravio_StylizedWater`** (Hồ sen, bãi cạn, đầm san hô, vực nước) | Transparent, `ZWrite OFF` | `_ShallowColor (#4EE8F2)`, `_DeepColor (#0E4D78)`, `_DepthMax (4.5)`, `_FoamColor (#F2FDFF)`, `_FoamDistance (0.45)`, `_CausticsSpeed (0.25)`, `_SparkleStrength (0.4)` | Tính `WaterDepth = LinearEyeDepth(SceneDepth) - ScreenPos.w`; nội suy `_ShallowColor` → `_DeepColor`; vẽ bọt bờ khi `WaterDepth < _FoamDistance` kết hợp Simple Noise cuộn UV; phủ 2 lớp Voronoi trượt ngược chiều cho tia sáng đáy nước. | 
| **`SG_Dravio_WaterfallAndWind`** (Thác bậc thang & Luồng gió trời) | Transparent, Additive/Alpha Blend, Two-Sided | `_NoiseTex`, `_MainColor`, `_FoamColor`, `_ScrollSpeed (1.2)`, `_FresnelPower (2.5)`, `_EmissiveBoost (1.0..1.8)` | Kéo giãn UV theo trục V (`UV.y * 0.4 - _Time.y * _ScrollSpeed`), kết hợp 2 tầng noise; dùng `VertexColor.a` làm mờ 2 đầu dải và tăng độ dày bọt ở mép rơi/chân thác; tăng `_EmissiveBoost` lên `1.8` cho dải gió trời Zone 3. | 
| **`SG_Dravio_CloudAndDualSky`** (Biển mây & Skybox kép) | Cloud: Transparent (`ZWrite OFF`); Sky: Background | `_DayZenith (#4598E6)`, `_DayHorizon (#DDF4FF)`, `_NightColor (#121A4A)`, `_NebulaTint (#9E7BFF)`, `_StarMaskTex`, `_AstralDir (normalize(0.65, 0.45, 0.6))`, `_SoftFadeDist (2.5)` | **Skybox:** Tính `dot(ViewDir, _AstralDir)` qua `smoothstep(0.45, 0.85)` để chuyển mượt góc trên-phải sang bầu trời đêm đầy sao lấp lánh theo thời gian. **Biển mây:** Dùng `SceneDepth` làm mờ giao tuyến (`Soft Particle`) khi mây ôm quanh vách đá đảo. | 

## 7. Pipeline Blender-to-Unity & Danh mục Asset Modular

Mở rộng trực tiếp thư mục `scripts/art/` ([dravio-unity](https://github.com/nldanh13/dravio-unity)) bằng các script Python (`bpy`) xuất FBX tự động với thông số chuẩn:

* **FBX Export Settings:** `global_scale = 1.0`, `apply_unit_scale = True`, `apply_scale_options = 'FBX_SCALE_ALL'`, `axis_forward = '-Z'`, `axis_up = 'Y'`, `mesh_smooth_type = 'FACE'`, `use_mesh_modifiers = True`, `bake_space_transform = True`.

* **Quy trình bắt buộc cho Tán cây Ghibli (Spherical Normal Transfer trong `bpy`):**

  1. Dựng cụm lá (leaf cards hoặc icosphere cụm nhỏ) thành 1 mesh `Canopy_Mesh`.

  2. Tạo 1 khối cầu mượt (`Canopy_NormalProxy`) bao bọc toàn bộ tán cây, bật `Shade Smooth`.

  3. Gắn `DataTransferModifier` lên `Canopy_Mesh` với `object = Canopy_NormalProxy`, `use_loop_data = True`, `data_types_loops = {'CUSTOM_NORMAL'}`, `loop_mapping = 'NEAREST_POLYNORMAL'`.

  4. Apply modifier trước khi export FBX và ẩn/xóa `Canopy_NormalProxy`. Trong Unity Import Settings, đặt `Normals = Import` (không để `Calculate`).

### Danh mục 28 Asset Modular tối thiểu cần có

| Nhóm | Mã Prefab / Mesh | Kích thước chuẩn | Ngân sách Tris (LOD0) | Material dùng chung | 
| ----- | ----- | ----- | ----- | ----- | 
| **Địa hình** | `SM_Cliff_Large_A/B/C/D` (4 biến thể vách đá) | `8×10×8m` | `1,200 – 2,200` | `M_Dravio_CliffWarm` / `M_Dravio_CliffAbyss` / `M_Dravio_CliffSlate` | 
| **Địa hình** | `SM_FloatingIsland_Base_A/B` (chóp đá ngược) | `12×9×12m` | `1,500 – 2,400` | `M_Dravio_CliffWarm` | 
| **Địa hình** | `SM_StoneBridge_Arch` (cầu vòm đảo đôi) | `8×3×3.5m` | `1,400` | `M_Dravio_AncientStone` | 
| **Cây cối** | `SM_Tree_Meadow_A/B` (cây tán xanh lớn) | `6×8×6m` | `2,200 – 3,200` | `M_Dravio_FoliageGreen` + `M_Dravio_Wood` | 
| **Cây cối** | `SM_Tree_CherryBlossom` (cây anh đào) | `10×9.5×10m` | `3,500` | `M_Dravio_FoliageCherry` + `M_Dravio_Wood` | 
| **Cây cối** | `SM_Tree_Mangrove` (cây đước rễ nổi) | `5×6×5m` | `2,000` | `M_Dravio_FoliageGreen` + `M_Dravio_Wood` | 
| **Thực vật** | `SM_Wildflower_Cluster`, `SM_Lotus_PadFlower` | `1.5×0.5×1.5m` | `120 – 280` | `M_Dravio_FoliageSmall` | 
| **Thủy vực** | `SM_Coral_Branch_A/B/C`, `SM_GlowMushroom_A/B` | `1.5×1.8×1.5m` | `250 – 500` | `M_Dravio_Coral` / `M_Dravio_AbyssEmissive` | 
| **Kiến trúc** | `SM_Arch_SunGate`, `SM_Arch_AstralPortal`, `SM_Arch_Ruined` | `7.5×8×2.5m` | `1,800 – 3,000` | `M_Dravio_AncientStone` + `M_Dravio_EmissiveGlow` | 
| **Kiến trúc** | `SM_Building_GreenhouseTower`, `SM_Building_Cottage` | `8×9×7.5m` | `3,500 – 4,800` | `M_Dravio_WorldAtlas` + `M_Dravio_WarmWindow` | 
| **Kiến trúc** | `SM_Prop_MarketStall`, `SM_Prop_WoodenPier`, `SM_Prop_Pavilion` | `4×3.5×4m` | `800 – 1,500` | `M_Dravio_WorldAtlas` | 
| **Kiến trúc** | `SM_Prop_WindmillSail`, `SM_Prop_FenceSegment` | `3×6×2m` / `2.5×1×0.3m` | `300 – 900` | `M_Dravio_WorldAtlas` | 
| **Gameplay** | `PF_HabitatPlot_Meadow/Abyss/Sky` (khung ô đặt habitat) | `6.5×0.6×6.5m` | `450` | `M_Dravio_WorldAtlas` + `M_Dravio_PlotHighlight` | 
| **Đạo cụ** | `SM_Prop_DragonNest`, `SM_Prop_DragonEgg_A/B/C`, `SM_Crystal_Shrine` | `4.5×1.4m` / `1m` / `5×7m` | `400 – 1,200` | `M_Dravio_WorldAtlas` / `M_Dravio_AbyssCrystal` | 
| **Sinh vật** | `SK_Emberling_Red`, `SK_Dragon_AzureBaby`, `SK_Dragon_WaterAbyss` | `5.5m` / `2.2m` / `4.0m` | `4,500 – 8,500` | `M_Dravio_DragonCharacter` | 

## 8. Đặc tả VFX môi trường & Sức sống nhân vật

### 8.1 Bộ 7 hiệu ứng VFX (`08_VFX_Atmosphere`)

1. **`VFX_WaterfallFoam`:** Đặt tại chân mọi thác nước (hồ sen, 3 bậc Zone 2, khe đảo đôi Zone 3); particle hình cầu mềm màu `#F2FDFF` nở ra rồi tan nhẹ (`Lifetime 1.2s`, `Rate 18/s`).

2. **`VFX_CherryPetals`:** Spawn trong bán kính `5m` quanh tán `LM_CherryBlossom`, cánh hoa hồng `#FFE6F2` xoay chậm rơi chéo theo hướng gió (`Gravity 0.08`, `Noise Strength 0.6`).

3. **`VFX_AbyssSpores`:** Các chấm sáng cyan (`#22F2FF`) và tím (`#9E7BFF`) bay lơ lửng ngược lên quanh `LM_CrystalShrine` (`Lifetime 4–6s`, kích thước `0.08–0.18m`).

4. **`VFX_SkyWindRibbons`:** Trail/Mesh ribbon chạy dọc spline nối `LM_SunArchway` → `LM_WindmillOutpost` → `LM_TwinSkyIslands` → `LM_AstralPortal`, dùng `SG_Dravio_WaterfallAndWind`.

5. **`VFX_AstralStarVortex`:** Vòng xoáy sương tím-xanh và hạt sao xoay chậm dưới đáy đảo `LM_AstralPortal`.

6. **`VFX_PondRipples`:** Vòng gợn sóng trắng rất mảnh nở rộng quanh chân cầu gỗ, lá sen và nơi rồng nước chạm mặt nước.

7. **`VFX_GoldenButterfly`:** 1–2 cánh bướm phát sáng vàng (`#FFF08A`) bay theo đường số 8 phía trước `SK_Dragon_AzureBaby` ở giữa bãi cỏ trung tâm.

### 8.2 Chuyển động & Phân tầng di chuyển của Rồng

* **Tầng đảo chính (`LivingSanctuaryPresentation.cs` & `DragonWanderPreview.cs`):** Dùng Unity NavMesh bake riêng cho mặt cỏ Zone 1 (loại trừ mặt hồ và vách đá). Rồng đỏ `Emberling` nghỉ/nằm gần tổ trứng và đi dạo chậm; rồng xanh nhỏ chạy nhảy/tương tác quanh bướm và bãi cỏ.

* **Tầng thủy vực (`Splines_Zone2_AquaticSwim`):** Rồng nước phát quang di chuyển dọc theo các đường Spline cong mượt trong đầm san hô và quanh Đền pha lê (có dao động nhấp nhô theo sóng `sin(time)`).

* **Tầng đảo nổi (`Splines_Zone3_SkyGlide`):** Rồng gió lượn vòng giữa các đảo nổi dọc theo dải luồng gió.

## 9. Tích hợp mã nguồn `dravio-unity` & Phong cách HUD

Ánh xạ trực tiếp vào các script sẵn có trong [`Assets/Dravio/Scripts`](https://github.com/nldanh13/dravio-unity/tree/main/Assets/Dravio/Scripts):

* **`ConnectedWorldController.cs` & `ConnectedWorldPolicy.cs`:** Khai báo cấu hình 4 vùng (`Meadow`, `AquaticAbyss`, `SkyAstral`, `RuinedPlateau`) gắn với 4 `CameraAnchor`, trạng thái mở khóa (`IsUnlocked`) và hiệu ứng tan sương ở `Zone 4` khi người chơi mở khóa thám hiểm (`ExpeditionPresentation.cs`).

* **`HabitatPlots.cs`:** Đăng ký đủ 12 `Plot ID` từ bảng Mục 2.3; khi người chơi chọn chế độ xây (`IslandHud.Build.cs`), bật viền phát sáng mềm (`#FFE37D` trên đảo thường, `#3AF2FF` ở vực sâu) trên các ô trống thuộc vùng đã mở khóa.

* **`IslandScenery.cs`:** Quản lý bật/tắt nhóm props, thác nước, đèn cục bộ và chuyển trạng thái bầu trời/mây theo chất lượng đồ họa (High/Medium).

* **`IslandHud.cs` & `DravioVectorSkin.cs`:** Đồng bộ màu UI với không khí *Cozy Ancient Fantasy*: nền giấy da kem (`#F7EBD2`), khung gỗ bo tròn (`#6E472B`), viền vàng cổ (`#D9A74A`), bóng đổ mềm; đẩy toàn bộ thanh công cụ ra sát 4 mép màn hình để giữ 75% trung tâm màn hình thông thoáng cho diorama.

## 10. Kế hoạch thực thi 5 Phase, Ngân sách hiệu năng & Checklist nghiệm thu

### Ngân sách hiệu năng mục tiêu (Performance Budget)

* **Frame Rate:** Ổn định `60 FPS` ở độ phân giải `1920×1080` trên PC tầm trung (và `>= 30–60 FPS` trên mobile khi tắt MSAA xuống 2x).

* **Draw Calls (SetPass / Batches):** `< 150` nhờ SRP Batcher + Texture Atlas `2048×2048`.

* **Visible Triangles:** `< 350,000` tris ở góc nhìn `Overview`.

### Trình tự 5 Phase thực thi (chỉ sang Phase kế tiếp khi đạt đủ tiêu chí)

1. **Phase 1 — Khóa bố cục 5 vùng, Camera & Ánh sáng (Greybox):**

   * Dựng đúng cây phân cấp Scene ở Mục 2.1 trong `AncientSanctuary.unity` ([`Assets/Dravio/Scenes`](https://github.com/nldanh13/dravio-unity/tree/main/Assets/Dravio/Scenes)).

   * Đặt khối địa hình 5 vùng đúng cao độ `Y`, đặt placeholder cho toàn bộ 13 Landmark (Mục 2.2) và 12 `HabitatPlots` (Mục 2.3).

   * Cấu hình `IslandCamera.cs` (Mục 4), `Sun_DirectionalLight`, `Env_Gradient` và `URP_GlobalVolume` (Mục 5).

   * **Nghiệm thu:** Góc máy `Overview` hiển thị đầy đủ 4 vùng gameplay + biển mây + núi xa đúng góc phần tư ảnh mẫu; bóng đổ có sắc xanh tím dịu.

2. **Phase 2 — Xây dựng 6 Shader URP & Bộ Material chuẩn màu:**

   * Tạo `DravioToonLighting.hlsl` và đủ 6 Shader ở Mục 6; tạo toàn bộ Material theo bảng màu Hex ở Mục 3.1 và áp lên khối greybox.

   * **Nghiệm thu:** Đỉnh vách đá tự chuyển sang cỏ/rêu mượt; nước có chuyển màu theo độ sâu + viền bọt trắng; tinh thể vực sâu & cổng tinh tú phát Bloom đúng ngưỡng mà cỏ trung tâm không bị cháy sáng.

3. **Phase 3 — Sản xuất & Thay thế bộ Asset Modular (Blender → Unity):**

   * Viết/mở rộng script trong `scripts/art/` dựng đủ 28 asset ở Mục 7, áp dụng **Spherical Normal Transfer** cho toàn bộ tán cây, UV-map vào `T_Dravio_WorldAtlas_2048.png`, export FBX và thay thế toàn bộ greybox.

   * **Nghiệm thu:** Tán cây anh đào và cây xanh đổ bóng thành khối bồng bềnh mượt mà; tỷ lệ `Emberling` đứng cạnh nhà gỗ, tổ trứng và cổng đá khớp ảnh mẫu.

4. **Phase 4 — Thác nước bậc thang, Biển mây, Skybox kép & 7 VFX:**

   * Dựng mesh thác nước liên tầng (Zone 1 → biển mây; Zone 2 qua 3 bậc; Zone 3 giữa đảo đôi), lớp biển mây Soft Particle ở `Y = -6..-14`, Skybox chuyển trời đêm đầy sao góc trên-phải và đủ 7 hệ thống VFX ở Mục 8.1.

   * **Nghiệm thu:** Ranh giới giữa vùng nắng ban ngày, vực sâu tối và bầu trời sao góc trên-phải hòa chuyển tự nhiên, không có vệt cắt cứng.

5. **Phase 5 — Tích hợp Gameplay, Rồng, HUD & Kiểm thử cuối:**

   * Kết nối `ConnectedWorldController.cs`, `HabitatPlots.cs`, `LivingSanctuaryPresentation.cs`, `IslandHud.cs` theo Mục 8.2 và Mục 9; đặt rồng đỏ `Emberling`, rồng xanh nhỏ và rồng nước với shader `SG_Dravio_DragonCharacter`.

   * **Nghiệm thu:** Toàn bộ test trong `Assets/Dravio/Tests` pass; `Assets/Dravio/Domain` không có phụ thuộc UnityEngine; Play Mode pan/zoom mượt, chọn được từng `HabitatPlot` và đạt ngân sách hiệu năng `< 150` draw call.

## 11. Nhật ký giám sát & Danh sách sửa lỗi thực tế (Visual QA Patch List)

Phần này tổng hợp toàn bộ các lỗi kỹ thuật và chi tiết mỹ thuật còn thiếu được phát hiện sau khi nghiệm thu ảnh chụp Game View (cả góc `Overview` và cận cảnh `Meadow`) để AI sửa dứt điểm trong 1 lượt:

### Nhóm A — Lỗi kỹ thuật bắt buộc sửa ngay (Ưu tiên cao nhất)

1. **Bật lại bóng đổ mềm trên toàn cảnh (`ShadowCaster` & `Receive Shadows`):** Đảm bảo mọi custom URP shader (`SG_Dravio_StylizedSurface`, `SG_Dravio_PainterlyFoliage`, `SG_Dravio_DragonCharacter`) có đủ `ShadowCaster` pass và khai báo `#pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE` + `_SHADOWS_SOFT`, để toàn bộ cây, nhà gỗ, nhà kính, cổng đá, hàng rào và rồng đổ bóng xanh tím mềm xuống thảm cỏ.

2. **Sửa 3 lỗi vật thể đè xuyên lên nhau (Collision / Overlap):**

   * Xóa hoặc dời đoạn hàng rào gỗ đang cắm giữa mặt nước hồ sen ra ngoài bờ cỏ.

   * Dịch Rồng đỏ `Emberling` sang nằm/đứng ngay cạnh tổ trứng (không đứng đè lên giữa tổ trứng).

   * Dời tảng đá xám tròn đang đè vào góc ô `HabitatPlot` trên bậc bãi cát bên trái (trước nhà chòi).

3. **Xóa đường viền đen mảnh (Seam/Outline Artifacts):** Dọn sạch các đường kẻ đen mỏng chạy quanh mép thềm đất phụ, quanh ô `HabitatPlot` và viền rìa bãi cát để mặt cỏ liền mạch.

4. **Kiểm tra bật `Post Processing` trên Camera:** Bật `Render Post Processing = true` trên Main Camera để Bloom hoạt động rõ cho tinh thể vực sâu, cổng Tinh tú, biểu tượng Mặt Trời và cửa sổ đèn lồng.

### Nhóm B — Chi tiết kiến trúc & cảnh quan còn thiếu so với ảnh mẫu

 5. **Bổ sung Tháp quan sát mái vải cam cho Nhà kính (`LM_GreenhouseTower`):** Khôi phục khối tháp gỗ + mái vải căng cam-kem phía trên/sát nhà kính vòm, và đổi màu kính từ xanh đặc sang kính bán trong có ánh đèn vàng ấm (`#FFC45C`) hắt ra từ bên trong.

 6. **Thêm Sạp vải chợ (`SM_Prop_MarketStall`) cạnh Nhà gỗ bên phải:** Đặt ngay bên trái hiên `LM_SanctuaryCottage` với mái vải kem và bàn gỗ nhỏ.

 7. **Khôi phục biểu tượng Mặt Trời vàng trên Cổng Cổ (`LM_SunArchway`):** Thay ô vuông xanh nhạt ở đỉnh vòm cổng bằng phù điêu Mặt Trời tròn phát sáng vàng ấm (`#FFD966`, HDR `2.0`).

 8. **Tự nhiên hóa Hồ sen (`LM_LotusPond`) & thêm Cầu gỗ cong:** Phá vỡ bố cục vòng đá viền đều tăm tắp (thay bằng đá lớn–nhỏ xen kẽ từng cụm), thêm lá sen xanh khía chữ V dưới các bông hoa sen hồng 3D, và thay miếng ván vuông bằng cầu gỗ ngắn có cọc/lan can dẫn ra sàn gỗ ven bờ.

 9. **Phóng to Cây hoa anh đào & làm giàu thảm cỏ trung tâm:** Tăng kích thước `LM_CherryBlossom` lên \~1.7x với thân hơi cong tự nhiên; thêm World-space low-frequency noise vào shader cỏ để phá độ phẳng màu, rải đá bước dặm (stepping stones) từ Cổng Mặt Trời vào sân chính và thêm bướm vàng phát sáng (`VFX_GoldenButterfly`) bay trước rồng xanh nhỏ.

10. **Hoàn thiện Đảo Đôi (Zone 3), Vực Sâu (Zone 2) & Núi xa (Zone 5):**

    * Thêm **cầu đá vòm (`SM_StoneBridge_Arch`)** bắc ngang khe thác nước giữa 2 đảo đôi ở Zone 3.

    * Bổ sung 3–4 cụm **nấm phát sáng tím-xanh**, cổng đá ngầm nhỏ và 1–2 **rồng nước phát quang** bơi quanh Đền pha lê ở Zone 2.

    * Hạ chiều cao dãy núi nền góc trên-trái xuống \~40%, đẩy lùi ra xa để hòa dịu vào mây chân trời và thay hình tam giác răng cưa đều bằng dáng dãy núi tự nhiên.