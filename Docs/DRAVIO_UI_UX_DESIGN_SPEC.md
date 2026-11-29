# DRAVIO — ĐẶC TẢ THIẾT KẾ LUỒNG UI/UX (COZY ANCIENT FANTASY)

Tài liệu này quy định chi tiết hệ thống giao diện người dùng (UI Design System), bố cục 6 màn hình cốt lõi và luồng tương tác UX cho dự án [**Dravio — Unity Edition**](https://github.com/nldanh13/dravio-unity), xây dựng trên **Unity uGUI (`2.6.0`)** ([Packages/manifest.json](https://github.com/nldanh13/dravio-unity/blob/main/Packages/manifest.json)), đồng bộ trực tiếp với bảng màu vàng/ngọc lam trong `DravioVectorSkin.cs` và hệ thống điều phối trong `IslandHud.cs`, `JourneyBanner.cs`, `ResearchDiscoveryPanel.cs`, `ChronicleView.cs` ([`Assets/Dravio/Scripts`](https://github.com/nldanh13/dravio-unity/tree/main/Assets/Dravio/Scripts)).

## 1. Hệ thống thiết kế trực quan (`DravioVectorSkin.cs` Design Tokens)

* **Nguyên tắc vàng:**
  * **Ưu tiên sân khấu Diorama:** Ở trạng thái chơi bình thường (HUD chính), ít nhất **75% diện tích trung tâm màn hình phải hoàn toàn trống thoáng** để người chơi ngắm rồng và thế giới 3D.
  * **Chất liệu Cozy Ancient Fantasy:** Giao diện mô phỏng **sổ tay nhà thám hiểm & biển gỗ cổ** (nền giấy da kem ấm, khung gỗ vát bo tròn, viền vàng đồng cổ, nút hành động xanh ngọc lam) — tuyệt đối không dùng phong cách dark-mode sci-fi, góc vuông sắc nhọn hay nền đen đục.
  * **Lộ diện dần theo tiến trình (Progressive Disclosure):** Khớp với `DRAVIO_PROGRESSION_AND_STORY_SCRIPT.md`, nút của tính năng nào **chỉ xuất hiện khi tính năng/công trình đó đã mở khóa** (ở `Act 0` ẩn toàn bộ nút Nhà kính, Bản đồ vùng, Hộ chiếu và Thám hiểm).

### 1.1 Bảng mã màu chuẩn UI (`DravioVectorSkin.cs`)

| Token tên màu | Mã Hex | Vai trò sử dụng |
| :--- | :--- | :--- |
| `Surface_Parchment` | `#F7EBD2` | Nền chính của Modal, Hộ chiếu, Thẻ checklist |
| `Surface_ParchmentAlt` | `#EDE0C2` | Nền thẻ con, ô chọn rồng, hàng xen kẽ |
| `Surface_Locked` | `#D8C7A4` | Nền thẻ/nút đang khóa hoặc chưa đủ điều kiện |
| `Border_WoodDark` | `#6E472B` | Khung viền ngoài dày (3–4px) của bảng và thanh HUD |
| `Border_WoodLight` | `#9C6B43` | Viền phụ, đường phân cách, thanh cuộn |
| `Accent_AntiqueGold` | `#D9A74A` | Viền nhấn cổ điển, huy hiệu cấp độ, ngôi sao hoàn thành |
| `Action_TealPrimary` | `#2EA6A2` | Nút hành động chính (Xây dựng, Ấp nở, Lai tạo, Nghiên cứu) |
| `Action_TealHover` | `#3BC2BD` | Trạng thái di chuột / nhấn của nút chính |
| `Action_UnlockGold` | `#E8B23B` | Nút đặc biệt khi đủ điều kiện **Vén mây / Khai mở vùng** |
| `Action_WarmDanger` | `#C75B3E` | Nút đóng, hủy hoặc cảnh báo thiếu tài nguyên |
| `Text_InkPrimary` | `#3B281B` | Chữ tiêu đề và nội dung chính (tương phản cao trên nền giấy da) |
| `Text_InkSecondary` | `#755A44` | Chữ mô tả phụ, ghi chú, chỉ số thứ cấp |
| `Status_Success` | `#4C9A3F` | Dấu tick `[✓]` đạt điều kiện, thanh sức khỏe đầy |
| `Status_Astral` | `#6458C8` | Nhấn màu riêng cho huy hiệu và rồng vùng Tinh Tú |
| `Backdrop_Dim` | `#142238` (Alpha `35%`) | Lớp phủ nền mềm khi mở Modal (vẫn nhìn thấy mờ đảo phía sau) |

### 1.2 Typography, Tỷ lệ & Bố cục Canvas
* **Canvas Scaler:** `UI Scale Mode = Scale With Screen Size`, `Reference Resolution = 1920 × 1080`, `Screen Match Mode = Match Width Or Height`, `Match = 0.5`.
* **Safe Area & Spacing:** Lề an toàn cách mép màn hình tối thiểu `24px`; khoảng cách giữa các nút `12px`; padding bên trong panel `20–24px`; bo góc (9-slice) `16px` cho khung lớn và `10px` cho nút bấm.
* **Font chữ (TextMeshPro, hỗ trợ đầy đủ tiếng Việt có dấu):**
  * **Tiêu đề / Tên vùng / Tên rồng:** Font Serif cổ điển ấm (như *Lora Bold* hoặc *Merriweather Bold*), cỡ `28–36pt`.
  * **Nội dung / Nút bấm / Checklist:** Font Sans bo tròn dễ đọc (như *Nunito SemiBold* hoặc *Quicksand Medium*), cỡ `18–22pt` (không bao giờ nhỏ hơn `16pt`).
* **Kích thước vùng chạm:** Mọi nút tương tác tối thiểu `52 × 52px` để bấm thoải mái trên cả chuột PC lẫn cảm ứng.

## 2. Quy tắc điều hướng & Trạng thái màn hình

* **Single-Modal Rule:** Tại một thời điểm chỉ mở **tối đa 1 Modal toàn phần** (Tổ trứng, Nhà kính, Hộ chiếu, Biên niên sử). Mở Modal mới tự động đóng Modal đang mở.
* **Đóng nhanh tự nhiên:** Chạm ra vùng nền mờ bên ngoài Modal hoặc nhấn phím `ESC` sẽ đóng Modal ngay lập tức và trả quyền điều khiển camera về Diorama.
* **Phân tầng ưu tiên hiển thị (Canvas Sort Order):**
  1. `Order 10`: Nhãn không gian nhẹ (icon báo thu hoạch, dấu chấm than chăm sóc rồng, nút vén mây trên màn mây).
  2. `Order 20`: HUD chính 4 góc (`IslandHud`) và Thanh chăm sóc nhanh (`QuickCareBar`).
  3. `Order 30`: Chế độ Xây dựng (`IslandHud.Build`) & Thẻ Checklist màn mây (`LockedVeilTooltip`).
  4. `Order 40`: Các Modal chính (Tổ trứng, Nhà kính, Hộ chiếu, Biên niên sử).
  5. `Order 50`: `JourneyBanner`, Toast thông báo (`SanctuaryFeedback`) và Cutscene chữ dẫn.

## 3. Đặc tả chi tiết 6 Màn hình cốt lõi

### 3.1 Màn hình 1 — HUD Chính (`IslandHud.cs` & `JourneyBanner.cs`)

Toàn bộ cụm nút ép gọn sát 4 góc, giữ trống trung tâm màn hình:

| Vị trí | Thành phần hiển thị | Hành vi & Lộ diện theo tiến trình |
| :--- | :--- | :--- |
| **Góc trên-trái** | Huy hiệu **Cấp Khu Bảo Tồn** (khung tròn viền vàng + thanh EXP vòng cung) + Tên khu bảo tồn + nút mở **Hộ chiếu / Bộ sưu tập** | Luôn hiện từ `Act 0`; nút Hộ chiếu hiện rõ từ `Act 1` (và mở thêm huy hiệu Tinh tú ở `Act 5`). |
| **Góc trên-giữa** | **`JourneyBanner`** — dải ruy-băng giấy da mảnh (cao `44px`), hiện 1 dòng gợi ý mục tiêu tiếp theo | Tự trượt xuống khi có sự kiện mới hoặc thu gọn thành icon chấm tròn nhỏ để không che đỉnh cây/núi. |
| **Góc trên-phải** | Thanh 3 tài nguyên gọn (`Thức ăn / Trái cây`, `Tinh chất / Vàng`, `Số rồng hiện có / Sức chứa`) + nút **Cài đặt / Âm thanh** | Chạm vào từng tài nguyên hiện tooltip nhỏ ghi nguồn thu hoạch. |
| **Góc dưới-trái** | **Thanh chuyển nhanh 5 vùng** (`Toàn cảnh`, `Đồng Cỏ`, `Thủy Vực`, `Đảo Gió`, `Phế Tích`) dạng các viên thuốc gỗ nhỏ | **Ẩn hoàn toàn ở `Act 0–1`**; chỉ xuất hiện khi người chơi mở khóa vùng thứ 2 (`Act 2A`), vùng nào chưa mở hiện icon ổ khóa/mây mờ. |
| **Góc dưới-phải** | Cụm nút hành động chính dạng tròn viền gỗ: **Xây dựng (`Build`)**, **Nhà kính (`Greenhouse`)**, **Biên niên sử (`Chronicle`)**, **Thám hiểm (`Expedition`)** | `Build` hiện từ `Act 0`; `Greenhouse` chỉ hiện từ `Act 1B`; `Expedition` chỉ hiện từ `Act 6`. |

### 3.2 Màn hình 2 — Tổ Trứng & Ấp Nở (`NestModal`)

Mở khi người chơi chạm trực tiếp vào `LM_DragonNest` trên đảo chính (hoặc nút tắt khi có trứng sẵn sàng nở):

* **Bố cục 2 cột (khung giấy da `980 × 580px`):**
  * **Cột trái (45% — Sân khấu quả trứng):** Khung xem trước 3D (RenderTexture từ camera phụ) cho phép xoay quả trứng bằng chuột/tay; phía dưới là tên giống dự kiến (hoặc *"Trứng bí ẩn"* nếu chưa từng sở hữu), thẻ nguyên tố và **thanh tiến trình ấp nở** (hiển thị theo hành động chăm sóc/ủ ấm, không ép chờ đợi vô nghĩa).
  * **Cột phải (55% — Kho trứng & Tương tác):** Lưới tối đa 6 ô trứng đang chờ trong tổ; bên dưới là khu vực hành động gồm 2 nút lớn: **"Ủ ấm / Chăm trứng"** (màu gỗ ấm) và **"Ấp nở ngay!"** (nút xanh ngọc phát sáng khi đạt 100%).
* **Khoảnh khắc nở rồng (Hatch Celebration):** Khi bấm **"Ấp nở ngay!"**, Modal thu gọn, camera zoom nhẹ vào `LM_DragonNest` trên đảo thật, trứng nứt kèm hiệu ứng ánh sáng vàng, hiện thẻ nhỏ **Đặt tên cho rồng mới** (có sẵn nút gợi ý tên ngẫu nhiên + nút **"Chào đón"**).

### 3.3 Màn hình 3 — Nhà Kính: Nghiên Cứu & Lai Tạo (`ResearchDiscoveryPanel.cs`)

Mở khi chạm vào `LM_GreenhouseTower` hoặc nút Nhà kính ở góc dưới-phải (chỉ khả dụng từ `Act 1B`). Dùng chung 1 khung Modal `1120 × 640px` với **2 Tab lớn ở cạnh trên** kiểu thẻ sổ tay:

* **Tab 1 — Nghiên cứu (`ResearchDiscoveryView`):**
  * Chia 3 hàng ngang ứng với 3 nhánh: **Nhánh Đồng Cỏ**, **Nhánh Thủy Vực**, **Nhánh Gió & Tinh Tú**.
  * Mỗi thẻ nghiên cứu (`240 × 150px`) hiển thị: Icon vẽ tay, Tên nghiên cứu (ví dụ *"Dòng Chảy Cổ Đại"*), Trạng thái (`Đã xong` / `Sẵn sàng` / `Cần mở vùng trước`), Chi phí tài nguyên và **1 dòng kết quả mở khóa rõ ràng** (ví dụ *"Mở khóa: Bờ Cát Thủy Vực"*).
  * Chạm thẻ để xem chi tiết ở thanh đáy và bấm nút **"Bắt đầu nghiên cứu"** (xanh ngọc).
* **Tab 2 — Lai tạo (`BreedingView` — nối `Domain/Biology` & `Domain/Breeding`):**
  * **Phần trên:** Hai bệ chọn rồng **Rồng 1 (Bố/Mẹ)** và **Rồng 2 (Bố/Mẹ)** nối nhau bằng biểu tượng trái tim/DNA phát sáng ở giữa. Chạm vào mỗi bệ mở danh sách dọc chỉ lọc các rồng **đã trưởng thành và đang khỏe mạnh** (kèm icon nguyên tố và gen nổi bật).
  * **Phần giữa (Dự báo di truyền):** Khi chọn đủ 2 rồng, khung dự báo tự động tính từ `Domain/Breeding` để hiện **2–4 hình bóng/nguyên tố trứng có thể nở kèm tỷ lệ % trực quan** (giúp người chơi cảm thấy hệ thống di truyền Mendel có chiều sâu và chiến lược).
  * **Phần dưới:** Nút **"Lai tạo"** (xanh ngọc) → sinh ra quả trứng mới bay về biểu tượng Tổ trứng.

### 3.4 Màn hình 4 — Chăm sóc nhanh & Hộ Chiếu Rồng (`DragonCarePreview.cs` & `DragonPassportModal`)

Tách làm **2 cấp độ** để không bao giờ cản tầm nhìn khi người chơi chỉ muốn vuốt ve hoặc cho rồng ăn nhanh:

* **Cấp 1 — Thanh Chăm sóc nhanh (`QuickCareBar` — khi chạm vào 1 con rồng trên đảo):**
  * Camera nghiêng/zoom nhẹ theo con rồng, không làm tối màn hình.
  * Một thanh gỗ bo tròn gọn (`560 × 104px`) trượt lên sát **cạnh dưới màn hình**:
    * Bên trái: Tên rồng + Giai đoạn (*Trứng / Nhỏ / Trưởng thành*) + 3 thanh mini (**No bụng**, **Vui vẻ**, **Sức khỏe**).
    * Bên phải: 3 nút thao tác 1 chạm: **Cho ăn** (hiện số thức ăn), **Vuốt ve** (rồng nhảy vui + tim bay), và **Mở Hộ chiếu** (icon quyển sổ).
* **Cấp 2 — Cuốn Hộ Chiếu Rồng (`DragonPassportModal` — `1040 × 620px`):**
  * Thiết kế như **quyển sổ mở đôi** có gáy sổ ở giữa:
    * **Trang trái (Hồ sơ cá thể):** Khung ảnh 3D/chân dung rồng đang đứng thở nhẹ, nút sửa tên, **con dấu mực vùng sinh sống** (*Origin Meadow*, *Coral Reef*, *Abyss*, *Sky Islands*), nguyên tố, ngày nở và chỉ số trưởng thành.
    * **Trang phải (Di truyền & Hành trình):** Sơ đồ **Cây phả hệ 2 đời** (Cha – Mẹ → Cá thể này), 2–3 thẻ đặc điểm gen/tính cách (`Biology`), danh sách huy hiệu thám hiểm/thành tựu đã đạt và nút **"Đến vị trí rồng"**.

### 3.5 Màn hình 5 — Checklist Màn Mây bị khóa (`LockedVeilTooltip` & `GateUnlockModal`)

Mở khi người chơi chạm vào bất kỳ màn mây che vùng nào (`Veil_Zone2_Upper`, `Veil_Zone2_Abyss`, `Veil_Zone3_Sky`, `Veil_Zone4_Ruins`) hoặc vùng bị khóa trên thanh chuyển vùng:

* **Khung thẻ gọn (`460 × 360px`):**
  * **Header:** Tên vùng bí ẩn (ví dụ *"Thủy Vực Cổ Đại"*) + 1 câu mô tả gợi mở theo cốt truyện *Lost Migration*.
  * **Body (Checklist điều kiện từ `SanctuaryStageEvaluator.cs`):** Mỗi điều kiện là 1 hàng rõ ràng với biểu tượng `[✓]` màu xanh lá (`#4C9A3F`) hoặc `[ ]` màu đỏ đất (`#B8533E`), hiển thị tiến độ số (ví dụ `Cấp khu bảo tồn: 3 / 4`, `Habitat Đồng Cỏ: 3 / 3`).
  * **Nút đi tắt (`Go To`):** Với mỗi điều kiện chưa đạt, đặt 1 nút mũi tên nhỏ bên phải giúp nhảy thẳng tới nơi cần làm (ví dụ mở tab Nghiên cứu trong Nhà kính hoặc lia camera về ô đất trống).
  * **Footer:**
    * Khi **chưa đủ điều kiện:** Nút bị khóa màu `#D8C7A4` ghi *"Hoàn thành các điều kiện trên để khai mở"*.
    * Khi **đủ 100% điều kiện:** Nút đổi sang màu vàng phát sáng `#E8B23B` ghi **"Vén mây & Khai mở vùng"** — bấm vào sẽ đóng thẻ và chạy ngay cutscene vén mây.

### 3.6 Màn hình 6 — Chế độ Xây dựng (`IslandHud.Build.cs`)

Mở khi bấm nút **Xây dựng** hoặc chạm trực tiếp vào một ô `HabitatPlot` trống trên đảo:

* **Trạng thái HUD:** Tạm ẩn góc trên-trái và góc dưới-trái để giải phóng tối đa màn hình; góc trên-phải giữ thanh tài nguyên + nút **"Xong / Thoát xây dựng"**.
* **Phản hồi trên 3D Diorama:** Tất cả `HabitatPlot` trống thuộc vùng đã mở khóa đồng loạt bật viền sáng mềm (`#FFE37D` trên Đảo chính/Đảo gió, `#3AF2FF` ở Vực sâu).
* **Dải thẻ chọn Habitat ở đáy màn hình (cao `150px`):** Cuộn ngang danh sách Habitat theo nguyên tố (*Đồng Cỏ*, *Thủy Vực*, *Vực Pha Lê*, *Đảo Gió*, *Tinh Tú*). Mỗi thẻ hiện ảnh thu nhỏ, sức chứa rồng, chi phí tài nguyên.
* **Thao tác 2 bước an toàn:** Chạm thẻ Habitat + chạm ô đất trống → hiện bóng mờ 3D xem trước kèm 2 nút nổi ngay trên ô đất: **`✓ Xác nhận`** (xanh ngọc) và **`✕ Hủy`** (cam đất).

## 4. Chuyển động vi mô, Phản hồi & Bản địa hóa

### 4.1 Thông số Animation UI (`SanctuaryFeedback.cs`)
* **Mở Modal:** `Duration = 0.22s`, `Scale 0.92 → 1.0` (`EaseOutBack`), `CanvasGroup.alpha 0 → 1`.
* **Đóng Modal:** `Duration = 0.14s`, `Scale 1.0 → 0.95` (`EaseInQuad`), `alpha 1 → 0`.
* **Nút bấm (Button Press):** Khi nhấn xuống co nhẹ `Scale = 0.94` trong `0.06s`, thả ra bật về `1.0` trong `0.10s`.
* **Bay tài nguyên & Tim:** Khi thu hoạch hoặc cho ăn, sinh 3–5 icon nhỏ từ vị trí 3D (`Camera.WorldToScreenPoint`) bay theo đường cong Bezier về đúng ô tài nguyên trên HUD trong `0.55s`.

### 4.2 Chuẩn Song ngữ Việt – Anh (`Domain/Text`)
* **Cấm hardcode chữ trong Prefab/C#:** Mọi nhãn UI đều gắn component đọc key từ bảng chuỗi `Domain/Text` (hỗ trợ chuyển nóng Việt ↔ Anh trong menu Cài đặt).
* **Phòng chống tràn chữ tiếng Việt:** Mọi nút bấm phải chừa dư tối thiểu **25% chiều rộng** so với bản tiếng Anh; bật `TextMeshPro Auto Size` với khoảng an toàn (ví dụ `Min = 15pt, Max = 20pt`) và `Overflow = Ellipsis` cho tên rồng do người chơi tự đặt.

## 5. Cấu trúc tệp & Tiêu chí nghiệm thu cho AI triển khai

### 5.1 Tổ chức thư mục đề xuất trong `Assets/Dravio/UI/`
* `Assets/Dravio/UI/Skin/DravioVectorSkin.asset` (ScriptableObject lưu toàn bộ bảng màu Hex ở Mục 1.1 để đổi theme tập trung 1 chỗ).
* `Assets/Dravio/UI/Prefabs/HUD/` (`PF_IslandHud.prefab`, `PF_JourneyBanner.prefab`, `PF_QuickCareBar.prefab`, `PF_BuildTray.prefab`).
* `Assets/Dravio/UI/Prefabs/Modals/` (`PF_NestModal.prefab`, `PF_GreenhouseModal.prefab`, `PF_DragonPassportModal.prefab`, `PF_LockedVeilTooltip.prefab`).

### 5.2 Checklist nghiệm thu UX bắt buộc
1. **Không che trung tâm:** Chụp màn hình ở trạng thái HUD mặc định (`16:9` 1920×1080 và `4:3`) đảm bảo toàn bộ sân cỏ chính, tổ trứng, rồng và hồ sen không bị bất kỳ nút UI nào đè lên.
2. **Đúng Progressive Disclosure:** Chuyển debug sang `Act 0` → chỉ thấy HUD tối giản (không thấy nút Nhà kính, Thanh chuyển vùng, Thám hiểm); chuyển sang `Act 6` → hiện đủ toàn bộ nút.
3. **Không xung đột đầu vào (Input Blocking):** Khi con trỏ/ngón tay nằm trên bất kỳ panel UI nào (`EventSystem.IsPointerOverGameObject()`), **khóa pan/zoom và khóa click xuyên xuống `HabitatPlot`/rồng** phía sau.
4. **Sạch kiến trúc:** Toàn bộ dữ liệu hiển thị (tài nguyên, gen, checklist điều kiện) chỉ đọc qua API của `Assets/Dravio/Domain` và `SanctuaryStageEvaluator.cs`; mọi test trong `Assets/Dravio/Tests` vẫn xanh.
