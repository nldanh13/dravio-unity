# DRAVIO — ĐẶC TẢ 4 TÍNH NĂNG COZY MỞ RỘNG (RADIANT, TRANG TRÍ, PHOTO MODE & ZEN MODE)

Tài liệu này mô tả gọn, sẵn sàng triển khai cho **4 tính năng giữ chân người chơi chi phí thấp — giá trị cảm xúc cao** của [**Dravio — Unity Edition**](https://github.com/nldanh13/dravio-unity). Toàn bộ phần hiển thị nằm ở [`Assets/Dravio/Scripts`](https://github.com/nldanh13/dravio-unity/tree/main/Assets/Dravio/Scripts) (`IslandCamera.cs`, `IslandHud.cs`, `IslandScenery.cs`), còn dữ liệu biến thể & vị trí trang trí lưu thuần số nguyên/JSON trong [`Assets/Dravio/Domain`](https://github.com/nldanh13/dravio-unity/tree/main/Assets/Dravio/Domain) và `Persistence`.

## 1. Biến thể Rồng Ánh Sắc Siêu Hiếm (`RadiantVariant`)

Tạo cảm hứng sưu tầm kiểu *Shiny / Gleamy* mà **không cần dựng thêm model 3D mới**:

* **Cơ chế dữ liệu (`Domain/Biology`):** Thêm 1 cờ `bool IsRadiant` (và tùy chọn `byte VariantPaletteId`) vào hồ sơ cá thể rồng, quyết định bằng RNG tất định khi tạo trứng trong `Domain/Breeding` hoặc nhận trứng từ Cổng Tinh Tú.
* **Tỷ lệ xuất hiện:**
  * Mặc định: **`3%`** (`30 / 1000`).
  * Có Bố/Mẹ đạt giai đoạn `Elder` (`Lv 20+`) hoặc `Bond >= 80`: cộng thêm **`+2%`**.
  * Có `Sky_Astral` kích hoạt nội tại *Phước Lành Tinh Tú*: cộng thêm **`+2%`**.
* **Hiệu ứng thị giác (`SG_Dravio_DragonCharacter`):** Dùng `MaterialPropertyBlock` (không nhân bản Material) chỉnh nhẹ `_HueShift` / tông ánh ngọc trai, tăng viền `_RimColor` sang vàng sao (`#FFF4B8`) hoặc xanh tinh tú (`#7CEEFF`) và gắn particle `VFX_RadiantSparkles` (6–8 hạt sao nhỏ xoay nhẹ quanh thân).
* **Phần thưởng nhẹ:** Tăng **`+10% HARVEST`** (không tăng chỉ số `Battle` để tránh mất cân bằng) và đóng con dấu ngôi sao vàng đặc biệt trên trang trái **Hộ chiếu Rồng (`DragonPassportModal`)**.

## 2. Hệ thống Trang trí Đảo Tự Do (`IslandDecorationController.cs`)

Cho phép người chơi cá nhân hóa khu bảo tồn của riêng mình quanh 12 ô `HabitatPlot`:

* **Quy tắc đặt đồ (Zero Conflict):**
  * Lưới bám mượt `0.5m`, cho xoay góc `45°` mỗi lần chạm nút xoay.
  * Tự động chặn đặt lên vùng `HabitatPlot`, đường đi chính trước Cổng Mặt Trời và mặt nước (trừ đồ trang trí thủy sinh).
  * Lưu gọn trong save dưới dạng mảng `{ propId, x, y, z, rotY }` (tọa độ quy đổi milimet `int` để giữ tính tất định).
* **Bộ 8 món đồ trang trí khởi đầu (không cộng sức mạnh chiến đấu):**

| Mã Prop | Tên hiển thị | Vùng phù hợp | Nguồn mở khóa |
| :--- | :--- | :--- | :--- |
| `DEC_StoneLantern` | Đèn lồng đá rêu *(sáng vàng ấm)* | Đảo Chính | Sạp vải chợ (`Act 1A`) |
| `DEC_FlowerSwing` | Xích đu gỗ dây hoa | Đảo Chính | Thành tựu *Người Gác Trứng ★* |
| `DEC_DragonStatue` | Tượng rồng đá cổ phủ rêu | Đảo Chính / Phế Tích | Thành tựu *Kiến Trúc Sư ★★* |
| `DEC_WoodSignpost` | Biển gỗ chỉ đường khu bảo tồn | Mọi vùng | Sạp vải chợ (`Act 1A`) |
| `DEC_CozyBench` | Băng ghế gỗ dưới tán cây | Đảo Chính / Đảo Gió | Sạp vải chợ (`Act 1B`) |
| `DEC_SakuraBush` | Bụi hoa anh đào mini | Đảo Chính | Nghiên cứu Đồng Cỏ |
| `DEC_AbyssLamp` | Cọc đèn pha lê phát sáng | Thủy Vực / Vực Sâu | Mở khóa `Act 3` |
| `DEC_SkyWindChime` | Chuông gió cánh buồm | Đảo Gió / Tinh Tú | Mở khóa `Act 4A` |

## 3. Chế độ Chụp ảnh & Bưu thiếp (`SanctuaryPhotoMode.cs`)

Biến khung cảnh diorama 5 tầng thành công cụ chia sẻ tự nhiên:

* **Kích hoạt:** Nút máy ảnh nhỏ trên `IslandHud` (hoặc phím `P`).
* **Tính năng trong Photo Mode:**
  * Ẩn toàn bộ HUD và icon trên đầu rồng; hiện duy nhất 1 thanh công cụ nhỏ mờ ở cạnh dưới (tự ẩn khi bấm chụp).
  * Mở rộng nhẹ giới hạn camera tạm thời: `Pitch 18°–42°`, `Yaw ±25°`, `FOV 20°–36°` và thanh chỉnh độ mờ nền (`Depth of Field` nhẹ).
  * **Nút chuyển nhanh không khí chụp:** *Nắng ấm* / *Gió cánh hoa* / *Mưa phùn cầu vồng* / *Hoàng hôn đèn lồng* (chỉ áp dụng tạm trong lúc chụp, thoát ra trả về thời tiết thật).
  * **Khung Bưu thiếp (`Postcard Frame`):** Tùy chọn bật/tắt viền giấy da cổ, tên khu bảo tồn của người chơi ở góc dưới-trái và con dấu *Dravio Sanctuary*.
  * **Lưu ảnh:** Chụp độ phân giải gốc (`1920×1080` hoặc độ phân giải màn hình hiện tại) qua `ScreenCapture.CaptureScreenshotIntoRenderTexture`, lưu `.png` vào thư mục ảnh của thiết bị kèm toast xác nhận.

## 4. Chế độ Ngắm đảo & Tập trung (`SanctuaryZenMode.cs`)

Biến Dravio thành người bạn đồng hành thư giãn khi người chơi học tập hoặc làm việc:

* **Kích hoạt:** Nút **Zen** (biểu tượng lá/trăng) ở góc trên-phải `IslandHud`.
* **Trải nghiệm:**
  * Ẩn 95% UI, chỉ giữ 1 nút mờ `Thoát Zen` ở góc trên-phải và 1 widget nhỏ tùy chọn bật/tắt **Đồng hồ tập trung Pomodoro (`25 phút làm việc / 5 phút nghỉ`)**.
  * Camera chuyển sang chế độ **trôi cực chậm** (hoặc bám theo 1 chú rồng người chơi chọn) trong khi nhạc nền thích ứng (`AdaptiveSanctuaryMusic`) và tiếng thác nước/lá cây vẫn phát êm dịu.
  * **Phần thưởng ấm áp không áp lực:** Hoàn thành 1 phiên tập trung 25 phút sẽ hiện chuông nhỏ dịu tai và tặng 1 giỏ quà nhỏ (`+30 Food`), không phạt nếu người chơi thoát sớm.

## 5. Checklist Kiểm thử nhanh (`Assets/Dravio/Tests`)
1. `RadiantRoll_IsDeterministicAndAppliesHarvestBonusOnly`: Cùng seed RNG cho ra cùng kết quả `IsRadiant`; rồng Radiant tăng đúng `+10% HARVEST` và không đổi `HP/ATK/DEF/SPD`.
2. `DecorationPlacement_RejectsHabitatPlotOverlap`: Không cho đặt đồ trang trí đè vào vùng collider của 12 `HabitatPlot`.
3. `PhotoAndZenMode_RestoreExactCameraBoundsOnExit`: Sau khi thoát Photo Mode hoặc Zen Mode, `IslandCamera.cs` phải khôi phục chính xác `Pan Bounds`, `FOV`, thời tiết thật và trạng thái HUD của `CurrentVisualStage`.

## 6. Trạng thái triển khai (2026-11)

| Mục | Đã làm | Ghi chú / khác spec |
| :--- | :--- | :--- |
| Radiant | `Domain/Progression/CozyExtras.cs` (`RadiantRules`), `playerProgress.radiant`, `RadiantDragonVisuals.cs`, con dấu ★ trên Hộ chiếu | Tung bằng băm `(saveId, uid)`, **không dùng RNG của lệnh** nên golden TS không đổi. Trứng hướng dẫn không tung. Phước Lành Tinh Tú = rồng dòng Sky_Astral đã mở ô nội tại (rồng Lv 15+). Shader nhân vật chưa có `_HueShift` nên chỉ đổi `_RimColor`/`_RimStrength` + 7 hạt sao (khối cầu nhỏ), chưa có `VFX_RadiantSparkles` riêng. |
| Trang trí | `IslandPropCatalog`/`IslandPropRules` (Domain), `IslandPropPlacementPolicy` + `IslandDecorationController.cs` | Lệnh `PlaceIslandPropCommand` / `RemoveIslandPropCommand`; save `playerProgress.islandProps` `{propId,x,y,z,rotY}` (mm). Miễn phí, tối đa 48 món. Mở khóa quy về dữ liệu Domain: Act 1A = có sẵn, Act 1B = cấp 3, Nghiên cứu Đồng Cỏ = `R_ANCIENT_STREAM`, Act 3 = mở vùng Thủy Vực, Act 4A = mở vùng Trời. Đường chính = nối Tổ Rồng → Cổng Vòm Mặt Trời, rộng 3 m. Model là khối cơ bản ghép, chưa có art. |
| Photo Mode | `SanctuaryPhotoMode.cs`, `PhotoModePolicy` | Phím **C** (P đang là Vuốt ve). Lưu bằng `ScreenCapture.CaptureScreenshotAsTexture` (bản `IntoRenderTexture` không chụp được UI khung bưu thiếp). Desktop: `Pictures/Dravio`; mobile: `persistentDataPath/Photos` (đưa vào thư viện ảnh máy cần plugin native). |
| Zen Mode | `SanctuaryZenMode.cs`, `ZenModePolicy`, `FocusRules` (Domain) | Phím **Z**. Phiên 25 phút do Domain đếm (`Start/Cancel/ClaimFocusSessionCommand`), +30 thức ăn, tối đa 8 giỏ/ngày UTC; thoát sớm = hủy phiên, không phạt. Nghỉ 5 phút chỉ là đồng hồ hiển thị. |
| Khôi phục camera | `IslandCamera.PoseOverride`, `CozyViewSession` | Hai chế độ không ghi vào rig camera, nên thoát ra giữ nguyên giới hạn pan/zoom, FOV; thời tiết, ánh sáng và HUD trả theo snapshot. |

Test: `Tests/Domain/CozyExtrasTests.cs` (`RadiantRoll_IsDeterministicAndAppliesHarvestBonusOnly`, trang trí, phiên tập trung),
`Tests/Integration~/CozyExtrasPolicyTests.cs` (`DecorationPlacement_RejectsHabitatPlotOverlap`, `PhotoAndZenMode_RestoreExactCameraBoundsOnExit`),
`Tests/Persistence/PlayerProgressSaveTests.cs` (save/load 3 khối mới). Phần MonoBehaviour chưa chạy trong Unity.
