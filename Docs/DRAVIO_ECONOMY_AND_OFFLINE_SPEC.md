# DRAVIO — ĐẶC TẢ CÂN BẰNG KINH TẾ (`microG`) & TIẾN TRÌNH NGOẠI TUYẾN (COZY OFFLINE SPEC)

Tài liệu này quy định bảng cân bằng nguồn thu – nguồn chi (Faucets & Sinks) dùng **đơn vị số nguyên tất định (`microG` / `int` / `long`)** cho `Assets/Dravio/Domain/Economy`, và cơ chế **Tiến trình Ngoại tuyến thân thiện (Cozy Offline Catch-up)** cho [**Dravio — Unity Edition**](https://github.com/nldanh13/dravio-unity).

## 1. Hệ thống 3 Tài nguyên cốt lõi (Tối giản, Không gây rối)

Để giữ đúng chất *Cozy* và tránh lạm phát tiền tệ phức tạp, toàn bộ kinh tế game chỉ xoay quanh **3 tài nguyên chính** (lưu dưới dạng số nguyên `long` trong `Domain/Economy`):

| Tài nguyên | Vai trò chính | Nguồn sinh ra (Faucets) | Nơi tiêu thụ (Sinks) |
| :--- | :--- | :--- | :--- |
| **1. Tinh chất (`Essence` — đơn vị `microG`)** | Tiền tệ chính xây dựng, mở vùng, nghiên cứu và nâng cấp Habitat. | Thu hoạch từ các `HabitatPlot`, hoàn thành Nhiệm vụ/Thành tựu, Thám hiểm & Chiến đấu PvE. | Xây Habitat mới, Nâng cấp Habitat Tier 2/3, Mở vùng (`PayClearCost`), Nghiên cứu tại Nhà kính, Trồng/mua Thức ăn. |
| **2. Thức ăn (`Food`)** | Nuôi rồng lên cấp (`Lv 1 → Lv 30`, 4 nấc/cấp) và chăm sóc sự kiện `Health`. | Sạp vải chợ (`SM_Prop_MarketStall`), đổi từ Tinh chất, Nhiệm vụ Hàng ngày, Rương Thám hiểm. | Cho rồng ăn tăng cấp (`FoodPerStep`), hồi phục/chăm sóc rồng trong sự kiện `CloudMistEvent`. |
| **3. Mảnh Nguyên tố / Cổ vật (`Relic Shards`)** | Tài nguyên hiếm cho giai đoạn giữa–cuối game (không khóa người chơi mới). | Hoàn thành ải PvE (`Battle`), Thám hiểm dài (`Expedition`), Thành tựu ★★/★★★. | Nâng bậc Kỹ năng Rồng (`Rank 3 → 5`), Nghiên cứu nhánh Tinh Tú, Mở khóa đồ trang trí đảo. |

* **Quy ước hiển thị UI (`microG`):** Trong `Domain` lưu chính xác theo `long` (ví dụ `1,000,000 microG = 1.00 Essence` hoặc `1000` đơn vị nội bộ); trên `IslandHud.cs` luôn làm tròn hiển thị gọn (`125`, `1.4K`, `12.8K`) để người chơi không bao giờ thấy số thập phân rối mắt.

## 2. Bảng cân bằng Nguồn chi (Sinks) theo từng Giai đoạn

### 2.1 Chi phí Xây dựng & Nâng cấp Habitat (`HabitatPlots.cs`)

| Vùng / Loại Habitat | Xây mới (Tier 1) | Nâng Tier 2 *(Player Lv 5)* | Nâng Tier 3 *(Player Lv 10)* | Sức chứa rồng (`T1 / T2 / T3`) | Trần kho chứa Tinh chất (`T1 / T2 / T3`) |
| :--- | :---: | :---: | :---: | :---: | :---: |
| **Đồng Cỏ (`Meadow`)** | `100` *(ô đầu `M01` miễn phí)* | `450` | `1,600` | `1 / 2 / 3` | `180 / 420 / 900` |
| **Thủy Vực (`Aquatic`)** | `350` | `950` | `2,800` | `1 / 2 / 3` | `400 / 950 / 2,000` |
| **Vực Sâu (`Abyss`)** | `900` | `2,000` | `4,800` | `1 / 2 / 3` | `950 / 2,100 / 4,200` |
| **Đảo Gió (`Sky`)** | `1,500` | `3,200` | `6,800` | `1 / 2 / 3` | `1,500 / 3,400 / 6,500` |
| **Tinh Tú (`Astral`)** | `3,000` | `5,500` | `10,000` | `1 / 2 / 3` | `2,800 / 6,000 / 12,000` |

### 2.2 Chi phí Nghiên cứu, Mở vùng & Nuôi rồng
* **Nghiên cứu Nhà kính (`ResearchDiscoveryView`):**
  * *Nhánh Đồng Cỏ / Dòng Chảy Cổ Đại (`Act 2A`):* `400 Essence`.
  * *Nhánh Thủy Vực / Cộng Hưởng Cổng Mặt Trời (`Act 4A`):* `1,800 Essence` + `2 Relic Shards`.
  * *Nhánh Tinh Tú / Bản Đồ Tinh Tú (`Act 5`):* `4,200 Essence` + `5 Relic Shards`.
* **Quy tắc Chống kẹt tài nguyên (Anti Soft-Lock Guardrail):**
  * Ở `Act 0`: `PLOT_M01` giá `0`, tặng sẵn `60 Food` (đủ cho Emberling ăn lên `Lv 2` mà không cần chờ đợi).
  * Sạp vải chợ (`Act 1A`) luôn có gói đổi `Essence → Food` với tỷ lệ ổn định (`10 Essence = 15 Food`) để người chơi không bao giờ bị kẹt thiếu thức ăn.

## 3. Cơ chế Tiến trình Ngoại tuyến thân thiện (Cozy Offline Catch-up)

Khớp với tinh thần thư giãn (*Cozy*), người chơi có thể tắt game đi làm/đi học rồi quay lại mà **luôn nhận được niềm vui, tuyệt đối không bị phạt nặng**:

### 3.1 Những gì TỰ ĐỘNG chạy khi tắt game
1. **Tích lũy Tinh chất tại Habitat:** Khi mở lại game, tính `DeltaSeconds = Clamp(CurrentUtc - LastSavedUtc, 0, MaxOfflineSeconds)` với **`MaxOfflineSeconds = 43,200` (tối đa 12 giờ)** để tránh vỡ kinh tế nếu bỏ game cả tháng.
   * Lượng Tinh chất cộng thêm vào từng Habitat = `Min(HabitatCap, Stored + TotalDragonHarvestPerMinute * (DeltaSeconds / 60))`.
   * Không tự cộng thẳng vào ví — giữ sẵn trên từng ô Habitat kèm icon lấp lánh để người chơi tự bấm thu hoạch cực "đã tay"!
2. **Hoàn thành Chuyến Thám hiểm & Ủ trứng:** Nếu thời gian tắt máy lớn hơn thời gian còn lại của `Expedition` hoặc `Research`, tự động đánh dấu **Hoàn thành** để người chơi nhận thưởng ngay khi vào lại.
3. **Thẻ chào mừng trở lại (`WelcomeBackSummaryCard`):** Nếu người chơi vắng mặt `>= 30 phút`, hiển thị 1 thẻ giấy da nhỏ gọn báo tổng Tinh chất đang chờ thu hoạch và số chuyến thám hiểm đã về (1 nút **"Tuyệt vời!"** để đóng ngay).

### 3.2 Quy tắc "Không Phạt Nặng" (Zero-Punishment Cozy Guarantee)
* **Rồng KHÔNG BAO GIỜ chết, bỏ đi hay mất cấp** khi người chơi không mở game nhiều ngày.
* Chỉ số `Bond` (Gắn kết `0..100`) chỉ giảm tối đa về ngưỡng **`60`** (không bao giờ tụt về `0`) nếu vắng mặt lâu — chỉ cần vuốt ve hoặc cho ăn 2–3 lần là quay lại mức thưởng `>= 80`.
* **Chống gian lận đồng hồ máy (Clock Tamper Safety):** Nếu `CurrentUtc < LastSavedUtc` (người chơi chỉnh lùi giờ hệ thống), đặt `DeltaSeconds = 0` một cách im lặng, không crash và không phạt trừ âm tài nguyên.

## 4. Checklist Unit Test cho `Assets/Dravio/Tests`
1. `OfflineCatchup_ClampsAt12HoursAndHabitatCap`: Tắt game 72 giờ chỉ tích lũy tối đa 12 giờ và không vượt trần `HabitatCap`.
2. `OfflineCatchup_NegativeClockDelta_ReturnsZeroSafely`: Chỉnh lùi đồng hồ máy không gây âm tài nguyên hay lỗi ngoại lệ.
3. `Economy_Act0StarterFlow_NeverSoftLocks`: Bắt đầu từ New Save, người chơi đủ tài nguyên hoàn thành trọn vẹn `Act 0 → Act 0B` mà không cần chờ thời gian thực.
4. `BondDecay_NeverDropsBelowCozyFloor60`: Vắng mặt 30 ngày thì `Bond` dừng ở `60`, rồng vẫn khỏe mạnh.
