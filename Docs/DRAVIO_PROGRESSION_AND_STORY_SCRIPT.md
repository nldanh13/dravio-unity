# DRAVIO — KỊCH BẢN MỞ KHÓA THẾ GIỚI THEO ĐIỀU KIỆN TIÊN QUYẾT (PREREQUISITE PROGRESSION SPEC)

Tài liệu này định nghĩa **chuỗi mở khóa thế giới thuần túy theo điều kiện tiên quyết (Prerequisite-Driven Progression)** — hoàn toàn **không phụ thuộc vào thời gian chơi**. Mọi công trình, ô `HabitatPlot`, tầng địa hình và góc camera chỉ mở ra khi người chơi đạt đủ **điều kiện nhân quả rõ ràng** (cấp khu bảo tồn, số rồng, độ trưởng thành, công trình tiền đề, nghiên cứu hoàn tất, số habitat đã xây).

Thiết kế này ánh xạ trực tiếp với kiến trúc của [**dravio-unity**](https://github.com/nldanh13/dravio-unity): tầng nghiệp vụ thuần [`Assets/Dravio/Domain`](https://github.com/nldanh13/dravio-unity/tree/main/Assets/Dravio/Domain) (`Sanctuary`, `Progression`, `Biology`, `Breeding`, `Health`, `Economy`, `Expedition`, `Battle`, `World/Travel.cs`) quyết định trạng thái mở khóa, còn tầng trình diễn [`Assets/Dravio/Scripts`](https://github.com/nldanh13/dravio-unity/tree/main/Assets/Dravio/Scripts) (`PlayerJourneyPlanner.cs`, `ConnectedWorldController.cs`, `IslandCamera.cs`, `HabitatPlots.cs`) chỉ đọc trạng thái đó để vén mây, dựng công trình và nới góc camera.

## 1. Sơ đồ quan hệ nhân quả (Why X Unlocks Y)

Mỗi bước mở khóa đều có **lý do logic chặt chẽ cả về cốt truyện (*The Lost Migration*) lẫn cơ chế gameplay**:

1. **Ấp nở rồng đầu tiên + xây `PLOT_M01` + cho ăn** → Khu bảo tồn có sự sống trở lại → **Mở `PLOT_M02` & hồi sinh sân cỏ**.
2. **Đủ 2 rồng + 2 Habitat Đồng Cỏ + Cấp 2** → Có nhu cầu trao đổi vật phẩm & chăm sóc nhiều rồng → **Dựng Sạp vải chợ, Cầu gỗ hồ sen & mở `PLOT_M03`**.
3. **Đủ 2 rồng trưởng thành + 3 Habitat Đồng Cỏ + Cấp 3** → Cần phân tích gen, lai tạo và giải mã bản đồ cổ → **Khôi phục Nhà kính + Tháp quan sát (`LM_GreenhouseTower`) & mở `PLOT_M04`**.
4. **Có Nhà kính + hoàn thành nghiên cứu *"Dòng Chảy Cổ Đại"* + Cấp 4** → Giải mã được cách khơi thông mạch nước bị tắc ở sườn Tây → **Thác nước đổ xuống, tan mây mở Zone 2 Bậc 1 (Bờ Cát & Rừng Đước — `PLOT_A01`, đúng cơ chế `entranceOnly: true` trong `Travel.cs`)**.
5. **Xây Habitat Thủy trên `PLOT_A01` + có 1 Rồng hệ Thủy + Cấp 5** → Rồng Thủy ổn định dòng nước trên bậc cát, nước tràn xuống tầng giữa → **Mở Zone 2 Bậc 2 (Đầm San Hô — `PLOT_A02`, `PLOT_A03`)**.
6. **Xây đủ 3 Habitat Thủy (`A01–A03`) + có 2 Rồng hệ Thủy + vượt qua 1 sự kiện chăm sóc/sức khỏe (`Health`) + Cấp 7** → Hệ sinh thái nước đủ mạnh và ổn định để tiếp cận đáy vực → **Tan sương tối, thắp sáng Đền Pha Lê (`LM_CrystalShrine`), mở Zone 2 Bậc 3 (`PLOT_A04`) & Rồng nước phát quang**.
7. **Đã thắp sáng Đền Pha Lê + xây `PLOT_A04` + hoàn thành nghiên cứu *"Cộng Hưởng Cổng Mặt Trời"* + 4 loài rồng khác nhau + Cấp 9** → Năng lượng từ Đền Pha Lê truyền ngược lên mặt đảo, đánh thức **Cổng Mặt Trời (`LM_SunArchway`)** → **Phóng Dải gió trời thổi tan mây, mở Zone 3A (Đảo Cối Xay Gió — `PLOT_S01`)**.
8. **Xây Habitat Gió trên `PLOT_S01` + có 1 Rồng hệ Gió + Cấp 11** → Cánh buồm gió vận hành, khuếch đại luồng khí sang cụm đảo kế cận → **Mở Zone 3B (Cụm Đảo Đôi + Cầu đá vòm — `PLOT_S02`, `PLOT_S03`)**.
9. **Xây đủ 3 Habitat Gió (`S01–S03`) + có 2 Rồng hệ Gió + lai tạo thành công 1 Rồng Hiếm/Đa nguyên tố + hoàn thành nghiên cứu *"Bản Đồ Tinh Tú"* + Cấp 13** → Luồng gió vươn tới đỉnh cao nhất, mở ranh giới trời đêm → **Mở Zone 3C (Bầu trời sao + Đảo Cổng Tinh Tú — `PLOT_S04` + Hộ chiếu rồng)**.
10. **Đã mở cả 3 tầng (`Act 5`) + tổng số Habitat đã xây `>= 10` + có ít nhất 3 Rồng trưởng thành khác nguyên tố + Cấp 15** → Khu bảo tồn đã đủ đội hình 3 nguyên tố vững mạnh để vượt qua màn sương khắc nghiệt → **Lùi sương mở Zone 4 (Cao Nguyên Phế Tích — Thám hiểm & Chiến đấu PvE) + mở khóa toàn cảnh `Overview`**.

## 2. Bảng ma trận điều kiện tiên quyết đầy đủ (Stage 0 → Stage 6)

| Mã Giai đoạn (`Stage`) | Tiền đề bắt buộc (`Requires Stage`) | Điều kiện cứng (`Hard Prerequisites`) | Cảnh quan & Công trình mở khóa | Camera & Mây thay đổi |
| :--- | :--- | :--- | :--- | :--- |
| **`Act0_FirstEgg`** | *(Mặc định New Save)* | Khởi tạo game mới | Sân cỏ lõi, Tổ trứng (1 trứng Emberling), Cây anh đào, Hồ sen tĩnh, Nhà gỗ sơ khai, Cổng Mặt Trời tắt sáng, **`PLOT_M01`** | `Meadow_Intro` (`Dist 28m`, `FOV 26°`, Pan `±10m`); 4 màn mây che kín Zone 2, 3, 4; `_AstralMask = 0` |
| **`Act0B_FirstHome`** | `Act0_FirstEgg` | `HatchedDragons >= 1` **AND** `HasBuilt(PLOT_M01)` **AND** `FeedActions >= 1` | Nở hoa dại quanh sân, đèn Nhà gỗ sáng ấm, mở **`PLOT_M02`** | Nới nhẹ `MaxDist = 34m`, Pan `±14m` |
| **`Act1A_MeadowCompanion`** | `Act0B_FirstHome` | `SanctuaryLevel >= 2` **AND** `BuiltMeadowPlots >= 2` **AND** `TotalDragons >= 2` | Xuất hiện **Rồng xanh nhỏ + Bướm vàng**, dựng **Sạp vải chợ**, hàng rào gỗ, cầu gỗ Hồ sen, mở **`PLOT_M03`** | Mở rộng `Pan Bounds` toàn Đảo Chính (`±18m`, `MaxDist = 38m`) |
| **`Act1B_Greenhouse`** | `Act1A_MeadowCompanion` | `SanctuaryLevel >= 3` **AND** `AdultDragons >= 2` **AND** `BuiltMeadowPlots >= 3` | Khôi phục **Nhà kính + Tháp vải cam (`LM_GreenhouseTower`)**, mở **Nghiên cứu & Lai tạo**, mở **`PLOT_M04`** | `Veil_Zone2_Upper` mỏng đi 30% (gợi mở mép bãi cát phía Tây) |
| **`Act2A_CoastalMangrove`** | `Act1B_Greenhouse` | `SanctuaryLevel >= 4` **AND** `HasResearch("R_ANCIENT_STREAM")` **AND** `PayClearCost(Zone2A)` | Thác đổ xuống Bậc 1, lộ **Bãi cát, cây đước, Chòi gỗ (`LM_MangroveDock`)**, mở **`PLOT_A01`** | Tan hẳn `Veil_Zone2_Upper`; nới `MinX = -28`, `MaxDist = 44m` |
| **`Act2B_CoralReef`** | `Act2A_CoastalMangrove` | `SanctuaryLevel >= 5` **AND** `HasBuilt(PLOT_A01)` **AND** `WaterDragons >= 1` | Nước tràn xuống Bậc 2, lộ **Đầm San Hô (`LM_CoralSanctuary`)**, mở **`PLOT_A02`** (xây xong `A02` tự mở `PLOT_A03`) | Nới `MinX = -36`, `MinZ = -20`, `MaxDist = 48m`; ánh sáng cyan lóe nhẹ dưới `Veil_Zone2_Abyss` |
| **`Act3_AbyssCrystal`** | `Act2B_CoralReef` | `SanctuaryLevel >= 7` **AND** `BuiltAquaticPlots >= 3` (`A01–A03`) **AND** `WaterDragons >= 2` **AND** `ResolvedHealthEvents >= 1` | **Đền Pha Lê (`LM_CrystalShrine`)** bừng sáng Bloom cyan, nấm phát sáng bật đèn, mở **`PLOT_A04`** & **Rồng nước phát quang** | Tan hẳn `Veil_Zone2_Abyss`; `MinZ = -26`, `MaxDist = 52m`; chân Cổng Mặt Trời lóe sáng vàng |
| **`Act4A_SunGateWindmill`** | `Act3_AbyssCrystal` | `SanctuaryLevel >= 9` **AND** `HasBuilt(PLOT_A04)` **AND** `UniqueSpecies >= 4` **AND** `HasResearch("R_SUN_GATE")` | **Cổng Mặt Trời bừng sáng vàng**, phóng **Dải gió trời**, lộ **Đảo Cối Xay Gió (`LM_WindmillOutpost`)**, mở **`PLOT_S01`** | Tan nửa dưới `Veil_Zone3_Sky`; nới `MaxX = +28`, `MaxZ = +24`, `MaxDist = 56m`; `_AstralMask = 0.15` |
| **`Act4B_TwinSkyIslands`** | `Act4A_SunGateWindmill` | `SanctuaryLevel >= 11` **AND** `HasBuilt(PLOT_S01)` **AND** `SkyDragons >= 1` | Dải gió nối sang **Cụm Đảo Đôi**, dựng **Cầu đá vòm (`SM_StoneBridge_Arch`)**, thác đổ vào mây, mở **`PLOT_S02`**, **`PLOT_S03`** | Tan phần còn lại `Veil_Zone3_Sky`; `MaxX = +38`, `MaxZ = +32`, `MaxDist = 60m`; `_AstralMask = 0.35` |
| **`Act5_AstralPortal`** | `Act4B_TwinSkyIslands` | `SanctuaryLevel >= 13` **AND** `BuiltSkyPlots >= 3` (`S01–S03`) **AND** `SkyDragons >= 2` **AND** `RareOrHybridDragons >= 1` **AND** `HasResearch("R_ASTRAL_CHART")` | Mở **Đảo Cổng Tinh Tú (`LM_AstralPortal`)**, xoáy sao tím-xanh, mở **`PLOT_S04`** & **Hộ chiếu rồng (Passport)** | Skybox chuyển mượt `_AstralMask: 0.35 → 1.00` (bầu trời đêm sao góc trên-phải); `MaxX = +44`, `MaxZ = +36`, `MaxDist = 64m` |
| **`Act6_RuinsAndFullView`** | `Act5_AstralPortal` | `SanctuaryLevel >= 15` **AND** `TotalBuiltPlots >= 10` **AND** `AdultElementVariety >= 3` (Đủ 3 rồng trưởng thành khác nguyên tố) | Lộ **Cao Nguyên Phế Tích (`LM_RuinedGates`)**, mở tuyến **Thám hiểm (`Expedition`) & Chiến đấu PvE (`Battle`)** | Lùi sương `Veil_Zone4_Ruins`; mở khóa hoàn toàn góc **`Overview`** (`MaxDist = 70m`) toàn cảnh đúng ảnh mẫu |

## 3. Kịch bản trải nghiệm chi tiết theo từng ngưỡng mở khóa

### Giai đoạn Mở đầu (`Act0_FirstEgg` → `Act0B_FirstHome`)
* **Trạng thái khi mới vào game:** Người chơi chỉ thấy một khung cảnh nhỏ ấm áp, dễ hiểu: 1 tổ trứng có quả trứng Emberling rung nhẹ, 1 cây anh đào, 1 hồ sen tĩnh, 1 nhà gỗ nhỏ, 1 ô đất trống `PLOT_M01` và Cổng Mặt Trời tắt sáng. Toàn bộ các vùng khác chìm sau biển mây trắng.
* **Chuỗi hành động bắt buộc:**
  1. Chạm tổ trứng → nở **Rồng đỏ Emberling** (`HatchedDragons = 1`).
  2. Chạm `PLOT_M01` → đặt Habitat Đồng Cỏ đầu tiên (`HasBuilt(PLOT_M01) = true`).
  3. Cho Emberling ăn lần đầu (`FeedActions = 1`).
* **Kết quả mở khóa:** Ngay khi hoàn tất cả 3 điều kiện, hoa dại mọc thêm quanh bãi cỏ, đèn Nhà gỗ sáng rực ấm áp và ô `PLOT_M02` bật viền sáng mời xây dựng.

### Giai đoạn Phát triển Đảo Chính (`Act1A_MeadowCompanion` → `Act1B_Greenhouse`)
* **Chuỗi điều kiện `Act1A`:** Người chơi nâng cấp khu bảo tồn lên **Cấp 2**, xây xong `PLOT_M02` và ấp nở chú rồng thứ 2 (**Rồng xanh nhỏ**).
  * **Thay đổi trên đảo:** Sạp vải chợ dựng lên bên trái Nhà gỗ, hàng rào gỗ và cầu gỗ Hồ sen xuất hiện, bướm vàng bay lượn trước rồng xanh nhỏ, mở `PLOT_M03` và nới camera ra hết mặt Đảo Chính.
* **Chuỗi điều kiện `Act1B`:** Đạt **Cấp 3**, nuôi đủ **2 rồng trưởng thành** và xây xong `PLOT_M03`.
  * **Thay đổi trên đảo:** Nền đá gờ trên-trái bừng sáng và dựng lên **Nhà kính vòm + Tháp quan sát mái vải cam (`LM_GreenhouseTower`)**, mở tính năng **Nghiên cứu & Lai tạo** cùng ô `PLOT_M04`. Đồng thời mây góc dưới-trái hơi giãn mỏng để người chơi chạm vào xem được checklist mở khóa Thủy Vực.

### Giai đoạn Khai mở Thủy Vực & Vực Sâu (`Act2A` → `Act2B` → `Act3`)
* **Bước 1 — Bờ Cát (`Act2A_CoastalMangrove`):** Khi đạt **Cấp 4** và hoàn thành nghiên cứu *"Dòng Chảy Cổ Đại"* trong Nhà kính, nút **"Khơi thông dòng nước"** xuất hiện ngay trên mép mây phía Tây. Khi bấm kích hoạt, camera lia sang trái (2.5 giây), `Veil_Zone2_Upper` tan ra, thác nước đổ xuống Bậc 1 để lộ bãi cát, nhà chòi đước và ô `PLOT_A01` (đúng nguyên tắc `entranceOnly: true` — mở cửa ngõ trước, không mở tràn lan cả vùng).
* **Bước 2 — Đầm San Hô (`Act2B_CoralReef`):** Chỉ khi người chơi đã xây xong `PLOT_A01`, nuôi được **1 Rồng hệ Thủy** và đạt **Cấp 5**, dòng nước mới đủ lưu lượng tràn xuống Bậc 2 để lộ Đầm San Hô rực rỡ và mở lần lượt `PLOT_A02` → `PLOT_A03`.
* **Bước 3 — Vực Sâu Pha Lê (`Act3_AbyssCrystal`):** Khi đã phủ kín 3 ô Thủy (`A01–A03`), có **2 Rồng hệ Thủy**, xử lý thành công **1 sự kiện sức khỏe/chăm sóc (`Health`)** và đạt **Cấp 7**, lớp sương tối `Veil_Zone2_Abyss` tan biến. Đền Pha Lê bừng sáng cyan (`HDR 3.0`), mở ô `PLOT_A04` và đánh thức Rồng nước phát quang. Một luồng năng lượng từ Đền Pha Lê bay ngược lên chạm vào chân Cổng Mặt Trời — báo hiệu điều kiện mới cho tầng Trời.

### Giai đoạn Đánh thức Quần Đảo Gió & Tinh Tú (`Act4A` → `Act4B` → `Act5`)
* **Bước 1 — Cổng Mặt Trời & Đảo Cối Xay (`Act4A_SunGateWindmill`):** Yêu cầu đã thắp sáng Vực Sâu + xây `PLOT_A04` + sưu tập đủ **4 loài rồng khác nhau** + hoàn thành nghiên cứu *"Cộng Hưởng Cổng Mặt Trời"* + **Cấp 9**. Khi kích hoạt, phù điêu Mặt Trời trên đỉnh cổng bừng sáng vàng, phóng **Dải gió trời** thổi tan mây phía trên-phải để lộ Đảo Cối Xay Gió và `PLOT_S01`.
* **Bước 2 — Cụm Đảo Đôi (`Act4B_TwinSkyIslands`):** Yêu cầu xây `PLOT_S01` + có **1 Rồng hệ Gió** + **Cấp 11**. Cánh buồm quay đẩy dải gió sang Cụm Đảo Đôi, dựng Cầu đá vòm, mở thác nước đổ vào biển mây và mở `PLOT_S02`, `PLOT_S03`.
* **Bước 3 — Bầu Trời Sao & Cổng Tinh Tú (`Act5_AstralPortal`):** Yêu cầu xây đủ `S01–S03` + có **2 Rồng hệ Gió** + lai tạo thành công **1 Rồng Hiếm/Đa nguyên tố** + hoàn thành nghiên cứu *"Bản Đồ Tinh Tú"* + **Cấp 13**. Góc trên-phải Skybox chuyển dần sang **đêm đầy sao (`_AstralMask = 1.0`)**, Đảo Cổng Tinh Tú bừng sáng khe năng lượng cyan, mở `PLOT_S04` và hệ thống Hộ chiếu rồng.

### Giai đoạn Thám hiểm & Toàn Cảnh (`Act6_RuinsAndFullView`)
* **Điều kiện:** Đã mở xong `Act5`, có tổng cộng **ít nhất 10 Habitat đang hoạt động**, sở hữu **ít nhất 3 Rồng trưởng thành thuộc 3 nguyên tố khác nhau** (đủ đội hình chiến đấu/thám hiểm) và đạt **Cấp 15**.
* **Kết quả:** Sương xám `Veil_Zone4_Ruins` lùi lại lộ **Cao Nguyên Phế Tích (`LM_RuinedGates`)**, mở tuyến **Thám hiểm & Chiến đấu PvE**. Camera thực hiện cú zoom-out điện ảnh (4.5 giây) ra góc **`Overview`** toàn cảnh — người chơi chính thức chiêm ngưỡng trọn vẹn bức tranh khu bảo tồn hoành tráng đúng như ảnh mẫu.

## 4. Trải nghiệm tương tác trên Màn Mây bị khóa (Locked Veil Tooltip)

Để người chơi **không bao giờ bị mơ hồ về việc cần làm tiếp theo**, mỗi màn mây che phủ (`BiomeCloudVeil`) đều có Collider nhẹ cho phép chạm/click vào. Khi chạm vào một vùng đang bị mây che, `IslandHud.cs` hiện một thẻ nhỏ gọn (phong cách giấy da ấm – gỗ) hiển thị **Checklist điều kiện thời gian thực**:

* Ví dụ khi chạm vào mây góc dưới-trái lúc đang ở `Act1B`:
  * **Tiêu đề:** *Thủy Vực Cổ Đại (Đang bị mây che)*
  * `[✓]` Đã khôi phục Nhà kính
  * `[✓]` Cấp khu bảo tồn: `4 / 4`
  * `[ ]` Hoàn thành nghiên cứu: *Dòng Chảy Cổ Đại* *(nút tắt: Mở Nhà kính)*
* Khi tất cả điều kiện đều `[✓]`, màn mây chuyển sang viền lấp lánh và hiện nút **"Khơi thông / Vén mây"** để người chơi chủ động bấm xem cutscene mở vùng (tạo cảm giác làm chủ thay vì bị ngắt ngang đột ngột).

## 5. Đặc tả kỹ thuật cho AI lập trình (Deterministic Evaluator)

### 5.1 Hàm đánh giá thuần C# (`SanctuaryStageEvaluator.cs`)
Đặt logic kiểm tra điều kiện thành một hàm thuần (không phụ thuộc thời gian thực hay `MonoBehaviour`) để viết được unit test trong `Assets/Dravio/Tests`:

```csharp
public readonly struct SanctuaryProgressSnapshot
{
    public readonly int SanctuaryLevel;
    public readonly int HatchedDragons;
    public readonly int TotalDragons;
    public readonly int AdultDragons;
    public readonly int UniqueSpeciesCount;
    public readonly int WaterDragons;
    public readonly int SkyDragons;
    public readonly int RareOrHybridDragons;
    public readonly int AdultElementVariety;
    public readonly int FeedActions;
    public readonly int ResolvedHealthEvents;
    public readonly int BuiltMeadowPlots;
    public readonly int BuiltAquaticPlots;
    public readonly int BuiltSkyPlots;
    public readonly int TotalBuiltPlots;
    public readonly IReadOnlyCollection<string> BuiltPlotIds;
    public readonly IReadOnlyCollection<string> CompletedResearchIds;
    public readonly IReadOnlyCollection<string> ClearedGateIds;
}
```

* **Nguyên tắc đánh giá tuần tự (Strict Chain):** `EvaluateHighestUnlockedStage(snapshot)` kiểm tra từ `Act0_FirstEgg` đi lên theo đúng thứ tự chuỗi tiên quyết; nếu thiếu bất kỳ điều kiện nào của bước `N`, dừng ngay tại `N - 1` (không bao giờ cho nhảy cóc từ Đồng Cỏ thẳng lên Đảo Tinh Tú).
* **Tách trạng thái "Đủ điều kiện" (`CanUnlockNext`) và "Đã bấm vén mây" (`ClearedGateIds`):** Với các vùng lớn (`Act2A`, `Act3`, `Act4A`, `Act5`, `Act6`), khi đủ điều kiện chỉ bật trạng thái sẵn sàng mở trên màn mây để người chơi tự bấm kích hoạt cutscene, sau đó ghi ID cổng vào save (`Persistence`).

### 5.2 Đồng bộ Camera, Mây & Debug Switcher
* **Dynamic Camera Bounds:** `IslandCamera.cs` nhận trực tiếp bảng `MinX/MaxX/MinZ/MaxZ/DefaultDist/MaxDist` tương ứng với `CurrentVisualStage` đang hoạt động (từ `Dist 28m, Pan ±10m` ở `Act0` nới dần tới `Dist 70m, X ∈ [-38, +44], Z ∈ [-26, +36]` ở `Act6`).
* **Hiệu ứng vén mây (`BiomeCloudVeil.cs`):** Coroutine `2.2s` đẩy cụm mây trượt ra ngoài ±8m kết hợp giảm `_Alpha` (`1.0 → 0.0`, `EaseInOutCubic`), rồi `SetActive(false)` để tiết kiệm draw call.
* **Editor Debug Tool:** Thêm menu **`Dravio > Visual Stage > Jump to Stage (Act0 .. Act6)`** trong Unity Editor để lập trình viên và người thiết kế chuyển đổi tức thì giữa cảnh người chơi mới (`Act0_FirstEgg`) và cảnh toàn bộ khu bảo tồn (`Act6_RuinsAndFullView`) mà không cần cày lại điều kiện.
