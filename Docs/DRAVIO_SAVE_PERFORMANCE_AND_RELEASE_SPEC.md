# DRAVIO — ĐẶC TẢ SAVE MIGRATION, CẤU HÌNH HIỆU NĂNG, BẢN ĐỊA HÓA & NGHIỆM THU VERTICAL SLICE (U6)

Tài liệu này khóa các tiêu chuẩn kỹ thuật cuối cùng để đưa [**Dravio — Unity Edition**](https://github.com/nldanh13/dravio-unity) từ bản thử nghiệm lên bản phát hành Alpha/Vertical Slice ổn định trên cả PC và Mobile, đồng bộ với `Assets/Dravio/Persistence`, `Assets/Dravio/Domain/Text` và `Assets/Dravio/Tests`.

## 1. Kiến trúc Lưu trữ & Save Migration (`Assets/Dravio/Persistence`)

Khi game cập nhật thêm Cấp độ người chơi, Nhiệm vụ 3 sao, Chỉ số & Kỹ năng rồng hay `ClearedGateIds`, file save cũ của người chơi **tuyệt đối không được lỗi hoặc mất tiến trình**.

### 1.1 Quy tắc `SaveSchemaVersion` & Pipeline nâng cấp tuần tự
* Mọi file JSON save đều chứa trường gốc `"schemaVersion": <int>` (hiện tại nâng lên `v3`).
* Khi tải save, chạy chuỗi migration tuần tự: `v1 → v2 → v3` bằng các hàm thuần C# (không ghi đè trực tiếp file gốc trước khi migration thành công):
  * **`v1 → v2`:** Tự khởi tạo `PlayerLevel = 1`, `PlayerXp = 0`, gán `DragonLevel = 1` và `Bond = 70` cho các rồng cũ, tính ngược `ClearedGateIds` dựa trên các vùng đã mở trước đó.
  * **`v2 → v3`:** Khởi tạo `DragonSkillInstance` mặc định theo loài & cấp rồng (`Rank = 1`), và thêm trường `LastSavedUtcUnixSeconds` phục vụ `Offline Catch-up`.
* **Ghi file an toàn (Atomic Write):** Luôn ghi ra `save.json.tmp` → xác thực đọc lại không rỗng → sao lưu bản trước sang `save.json.bak` → đổi tên `save.json.tmp` thành `save.json`. Nếu file chính lỗi khi khởi động, tự động khôi phục từ `save.json.bak`.

## 2. Cấu hình Hiệu năng 3 mức (PC & Mobile Quality Tiers)

Tạo 3 URP Pipeline Asset trong `Assets/Settings/` và gắn vào menu Cài đặt (`IslandHud`):

| Thông số kỹ thuật | **Low** *(Mobile phổ thông / Laptop yếu)* | **Medium** *(Mặc định cân bằng)* | **High** *(PC / Thiết bị mạnh — Chuẩn ảnh mẫu)* |
| :--- | :---: | :---: | :---: |
| **Render Scale** | `0.85` | `1.0` | `1.0` |
| **MSAA** | `Disabled` | `2x` | `4x` |
| **Shadow Resolution** | `1024` (Hard/Low Soft) | `2048` (Medium Soft) | `4096` (High Soft) |
| **Shadow Distance / Cascades** | `85m` / `2 Cascades` | `120m` / `4 Cascades` | `150m` / `4 Cascades` |
| **Post-Processing Bloom** | Bật (Fast Mode, không Scatter cao) | Bật (Standard) | Bật (High Quality Filtering) |
| **Mật độ Mây & VFX** | `50%` (tắt bớt hạt cánh hoa nhỏ) | `75%` | `100%` |
| **Mục tiêu FPS / Draw Calls** | `>= 30 FPS` / `< 100` batches | `60 FPS` / `< 130` batches | `60 FPS` / `< 150` batches |

* **Kỹ thuật tối ưu bắt buộc:**
  * Bật **SRP Batcher = ON** trên cả 3 URP Asset.
  * Gắn **LODGroup** (`LOD0: 100%`, `LOD1: 45%` ở khoảng cách `> 55m`) cho cây cối, vách đá và các công trình lớn.
  * Tắt `Cast Shadows` cho toàn bộ đèn phụ (`Point Lights`), hoa dại nhỏ, lá sen, san hô nhỏ và bọt thác.

## 3. Quy chuẩn Bản địa hóa Việt – Anh (`Domain/Text`)

* **Cấu trúc Key chuẩn:** `<MODULE>.<SCREEN>.<KEY>` (ví dụ: `UI.HUD.BUILD_BTN`, `QUEST.STORY.ACT0_TITLE`, `SKILL.EMBERLING.BASIC_NAME`, `VEIL.ZONE2A.LOCKED_HINT`).
* **Kiểm tra 100% không thiếu key (CI Check):** Thêm 1 unit test trong `Assets/Dravio/Tests` quét toàn bộ key tiếng Việt (`vi.json`) và tiếng Anh (`en.json`), báo fail CI nếu có key tồn tại ở ngôn ngữ này nhưng thiếu ở ngôn ngữ kia, hoặc chứa ký tự placeholder chưa dịch (`TODO`, `[MISSING]`).
* **Chống vỡ khung chữ tiếng Việt:** Mọi font TextMeshPro dùng SDF Atlas đầy đủ bộ ký tự tiếng Việt (Unicode `U+0020–007E`, `U+00C0–024F`, `U+1E00–1EFF`), chừa dư `25%` độ rộng nút bấm.

## 4. Checklist Nghiệm thu Vertical Slice (U6 — 15 phút đầu người chơi mới)

Một bản build chỉ được coi là **đạt chuẩn Vertical Slice** khi vượt qua trọn vẹn 8 tiêu chí sau:

1. **Khởi động sạch (`Act 0`):** Vào game mới mất `< 5 giây` load scene, mở thẳng góc `Meadow_Intro` (không bật popup Atlas che màn hình), thấy rõ tổ trứng rung nhẹ và `PLOT_M01`.
2. **Vòng lặp cốt lõi mượt (`Act 0 → Act 1B`):** Ấp nở Emberling → xây `PLOT_M01` → cho ăn 4 nấc lên cấp → nhận thưởng Nhiệm vụ lên Player Lv 2 → mở Sạp vải & Rồng xanh → lên Lv 3 dựng Nhà kính — toàn bộ chuỗi chạy liền mạch không kẹt tài nguyên, không cần giải thích ngoài game.
3. **Mở khóa nhân quả (`Act 2A`):** Nghiên cứu xong *"Dòng Chảy Cổ Đại"*, bấm vào màn mây góc dưới-trái thấy đủ `[✓]`, bấm **"Vén mây"** chạy cutscene tan mây lộ Bờ Cát & `PLOT_A01` mượt mà.
4. **Chiến đấu & Kỹ năng (`Battle`):** Đánh thử 1 trận PvE với rồng dùng Ô 1/Ô 2/Ô 3 có Cooldown, hiệu ứng trạng thái và số sát thương khớp 100% unit test.
5. **Save & Offline Catch-up:** Tắt hẳn game, mở lại sau khi giả lập lùi/tiến thời gian → giữ nguyên vị trí Habitat, cấp độ, nhiệm vụ, kỹ năng và hiện thẻ thu hoạch ngoại tuyến an toàn.
6. **Chuyển ngôn ngữ nóng:** Đổi Việt ↔ Anh trong Cài đặt → toàn bộ HUD, Hộ chiếu, Checklist màn mây và Kỹ năng đổi ngay không bị tràn/cắt chữ.
7. **Hiệu năng đạt chuẩn:** Mở chế độ Debug nhảy sang `Act 6` (toàn cảnh đủ 5 vùng + 12 Habitat + VFX + Rồng) đo trong Unity Profiler đạt `>= 60 FPS` (PC Medium/High) và `< 150` SetPass/Batches.
8. **CI Xanh 100%:** Toàn bộ workflow GitHub Actions (**Alpha QA tools**, **Domain & persistence tests**) pass xanh và `Assets/Dravio/Domain` không có bất kỳ `using UnityEngine` nào.
