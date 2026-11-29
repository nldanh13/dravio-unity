# Dravio — Gói Chủ đề (`SanctuaryThemePack`)

Lớp mỹ thuật (model 3D, texture, phông nền, ánh sáng, hậu kỳ, màu UI, nhạc) nằm trong **một asset** `SanctuaryThemePack`, tách khỏi code gameplay. Đổi concept hoặc bán Theme DLC = thêm 1 asset, không sửa code. Domain và save **không biết** theme tồn tại: theme đang dùng chỉ là cài đặt người chơi (`PlayerPrefs` `dravio.theme.active`, mặc định `ancient_meadow`).

## Thành phần

| File | Vai trò |
| :--- | :--- |
| `Scripts/Themes/SanctuaryThemePack.cs` | ScriptableObject (`Create > Dravio > Sanctuary Theme Pack`): định danh, phông nền & địa hình, ánh sáng & Volume, bảng màu UI, nhạc, ambience theo vùng, bảng `AssetKey → Prefab`, `BaseTheme` (fallback). |
| `Scripts/Themes/SanctuaryThemeController.cs` | Trên root `00_Systems` của `OriginDioramaGameplay` (tự thêm lúc chạy nếu thiếu). `ApplyTheme(pack)` / `ApplyTheme("id")`. |
| `Scripts/Themes/SanctuaryThemeCatalog.cs` | `Resources/Dravio/SanctuaryThemeCatalog.asset`: danh sách theme có trong bản build. |
| `Scripts/Themes/ThemeKeys.cs`, `ThemeSelection.cs` | Thuần C#: 32 `AssetKey`, tra cứu có fallback, chọn theme (có test). |
| `Editor/SanctuaryThemePackBuilder.cs` | Menu **Dravio > Themes > Create or Refresh Ancient Meadow Theme** và **Validate Active Theme Pack**. |

**32 AssetKey** (`ThemeKeys.All`): 20 model của `DioramaAssetManifest` (LM_*, SM_*, PF_HabitatPlot_Meadow, SK_* rồng), 4 model beauty-pass địa hình/cỏ/sen (`SM_ISLAND_Origin`, `SM_ENV_Grass`, `LM_LotusPond`, `SM_ENV_Flower`), 8 đồ trang trí (`DEC_*`).

## `ApplyTheme` làm gì

1. **Vật liệu dùng chung** (`MaterialBindings`): màu nước nông/sâu, đá phế tích (đế/đỉnh), bóng đồng cỏ; texture cỏ seamless và phông nền nếu theme có. Trong Editor, giá trị gốc được trả lại khi thoát Play (asset material không bị sửa vĩnh viễn).
2. **Ánh sáng**: màu + cường độ Directional Light, `RenderSettings.ambientSky/Equator/GroundColor`, `Volume.sharedProfile` toàn cục.
3. **UI & âm thanh**: ghi đè `DravioUiTokens` (HUD đọc khi dựng, nên đổi giữa chừng thấy đầy đủ sau khi tải lại scene); nhạc nền đổi qua `AdaptiveSanctuaryMusic.SetMainTheme` (fade 1,0 s); ambience theo vùng qua `SanctuarySpatialAmbience.ClipOverride`.
4. **Model 3D theo AssetKey**: ẩn renderer gốc và gắn model theme làm con (`ThemeVisual_<key>`), xóa collider/script của model mới. Vị trí `HabitatPlots`, collider, NavMesh và rồng đang sống giữ nguyên. Rồng (`SK_*`) không bị thay khi đang sống: model rồng đổi qua catalog hình ảnh rồng khi spawn. Đồ trang trí (`DEC_*`) dùng prefab của theme nếu có, không thì dùng model khối cơ bản có sẵn.

**Giữ nguyên diện mạo:** khi game khởi động với theme mặc định, controller **không ghi gì** lên scene (scene đúng như lúc dựng). Giá trị của Theme_AncientMeadow (chụp từ scene) chỉ được ghi khi người chơi quay lại từ theme khác, và làm nền fallback cho theme phụ. Chưa có catalog → controller không được thêm, game chạy như trước.

## Cách tạo 1 Concept/Theme mới trong 5 bước

1. **Tạo theme gốc một lần:** mở game 3D (**Dravio > Open Game**) rồi chạy **Dravio > Themes > Create or Refresh Ancient Meadow Theme**. Tool chụp ánh sáng, Volume, vật liệu, màu UI, nhạc (`Music_Main.wav`, không có thì `Stem_Meadow.wav`) và prefab của 32 key vào `Assets/Dravio/Art/Themes/Theme_AncientMeadow.asset`, đăng ký vào catalog và gắn controller vào `00_Systems`. Chạy lại mỗi khi dựng lại scene 3D.
2. **Tạo theme mới:** chuột phải `Assets/Dravio/Art/Themes` → **Create > Dravio > Sanctuary Theme Pack**, đặt `ThemeId` (ví dụ `winter_festival`), `DisplayNameKey`, và kéo `Theme_AncientMeadow` vào **`BaseTheme`**.
3. **Chỉ ghi đè cái thay đổi:** thêm prefab cho các `AssetKey` muốn đổi (model nên chuẩn hóa đúng kích thước manifest như `Prefabs_Normalized`); bật/tắt `OverrideSurfaceColors` / `OverrideLighting` / `OverrideUiPalette` và chỉnh màu; gán `ThemeMusic`, `GlobalVolumeProfile`, texture cỏ/phông nền nếu có. Ô để trống tự lấy từ theme gốc.
4. **Đăng ký & kiểm tra:** thêm asset vào `Packs` của `Assets/Dravio/Resources/Dravio/SanctuaryThemeCatalog.asset`, đặt `PlayerPrefs` `dravio.theme.active` = id mới (hoặc `SanctuaryThemeController.Instance.ApplyTheme("winter_festival")`), rồi chạy **Dravio > Themes > Validate Active Theme Pack**: log liệt kê key thiếu và reference null.
5. **Phát hành:** theme DLC chỉ là asset + model/texture của nó (có thể đưa vào Addressables / AssetBundle sau). Không sửa code, không đổi save: save cũ mở được với mọi theme.

## Giới hạn hiện tại

- Phông nền vẽ (`ScenicBackdrop`) chưa có trong scene hiện tại: theme cần một binding `ScenicBackdrop` lên material của phông nền khi có.
- `DravioVectorSkin` là hiệu ứng hình học của từng nút UI, không phải bảng màu; màu UI của theme nằm ở `ThemeUiPalette` (ghi đè `DravioUiTokens`).
- Phần MonoBehaviour/Editor chưa chạy trong Unity; phần thuần C# có test (`ThemePackPolicyTests`, `ThemeIsolationTests`).
