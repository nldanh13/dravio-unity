# Đối chiếu 3 đặc tả mới với code hiện tại (29/11/2026)

Áp dụng cho:
- [`DRAVIO_SAVE_PERFORMANCE_AND_RELEASE_SPEC.md`](DRAVIO_SAVE_PERFORMANCE_AND_RELEASE_SPEC.md)
- [`DRAVIO_IMAGE_TO_3D_IMPORT_PIPELINE.md`](DRAVIO_IMAGE_TO_3D_IMPORT_PIPELINE.md)
- [`DRAVIO_ECONOMY_AND_OFFLINE_SPEC.md`](DRAVIO_ECONOMY_AND_OFFLINE_SPEC.md)

Ba tài liệu trên được lưu nguyên văn như bản thiết kế định hướng.

**Cập nhật sau khi merge #137, #138 và #139 (29/11):**
- #138 đã thêm công cụ import (`Editor/DravioDioramaImportTool.cs`) với **đúng tên shader** (`Dravio/Diorama/SG_Dravio_StylizedSurface`, `Dravio/Character/Stylized Lit`), cùng 3 mức đồ họa Low/Medium/High (`Dravio > Quality > Create URP Quality Tiers`, sinh ra từ `PC_RPAsset`). Các dòng tương ứng trong bảng dưới đã được xử lý.
- #137 đã thêm kỹ năng rồng (Ô 1/2/3, trạng thái, hệ Astral) dưới dạng khối save tùy chọn `dragonSkills`, schema vẫn là 10.
- Còn mở: #136 (cấp người chơi, cấp rồng 1–30, Habitat Tier), chờ chủ dự án quyết định.

Phần chưa triển khai: Dưới đây là các điểm vênh với code ở commit `df70c8b`, cần chủ dự án quyết định trước khi code theo. Quy tắc của README vẫn giữ: không âm thầm đổi ID hay luật canonical.

## 1. Save, hiệu năng, bản địa hóa

| Đặc tả | Code hiện tại | Hệ quả |
|---|---|---|
| `schemaVersion` "nâng lên v3", migration `v1 → v2 → v3` | `ContentInfo.SchemaVersion = 10` (`Domain/Catalog/Catalogs.cs`), bản TS là `4`. Chuỗi migration đã có trong `Persistence/Schema/Migrations.cs`. | Không được đánh lại số. Nội dung v1→v2 và v2→v3 của đặc tả (PlayerLevel, DragonSkillInstance, …) phải đi thành bước **v10 → v11** và tiếp theo. |
| `LastSavedUtcUnixSeconds` cho offline | Domain đã có `ClockState` (`LastProcessedAtMs`, `HighWaterAtMs`) tính bằng ms | Dùng trường sẵn có, không thêm trường giây trùng lặp. |
| Ghi file `save.json.tmp` → `.bak` → rename | `FileSaveStore` đã ghi nguyên tử theo thế hệ (generation) + `*.tmp`, có test SIGKILL trong CI | Đã đạt mục tiêu. Đổi sang mô hình `.bak` là thay đổi tùy chọn, không bắt buộc. |
| 3 URP Asset Low / Medium / High | Hiện có 2: `PC_RPAsset`, `Mobile_RPAsset` | **Đã xử lý ở #138**: menu sinh 3 asset. Cần chạy menu trong Unity rồi commit các asset được sinh ra. |
| `vi.json` / `en.json`, key `<MODULE>.<SCREEN>.<KEY>` | Không có file này. `Domain/Text` chỉ chứa `GraphemeCounter` và `NicknameRules`. Chuỗi UI hiện viết trong code. | Cần một đợt chuyển chuỗi ra bảng key, rồi mới viết được test CI so khớp key. |
| Font TextMeshPro SDF | UI hiện dùng UGUI; đã có `UI/Runtime/VietnameseGlyphs.cs` | Cần quyết định có chuyển sang TMP hay không. |
| Domain không có `using UnityEngine` | Đúng: chỉ một comment trong `Rng.cs` nhắc tới `UnityEngine.Random` | Một lệnh grep đơn giản sẽ báo nhầm. Test nên kiểm tra assembly references hoặc `using`, không kiểm tra chuỗi tự do. |

## 2. Pipeline Image-to-3D

| Đặc tả | Code hiện tại | Hệ quả |
|---|---|---|
| `Shader.Find("Shader Graphs/SG_Dravio_StylizedSurface")` | Shader thật là file `.shader` viết tay, tên `Dravio/Diorama/SG_Dravio_StylizedSurface` | **Đã xử lý ở #138**: công cụ trong repo dùng đúng tên. Chỉ đoạn mẫu trong đặc tả là còn sai. |
| `SG_Dravio_DragonCharacter` | Không tồn tại | **Đã xử lý ở #138**: dùng `Dravio/Character/Stylized Lit`. |
| Gán Albedo vào `_BaseMap` của shader stylized | `DravioStylizedSurface.shader` có `_BaseMap` và `_BaseColor` | Khớp. Chỉ cần sửa tên shader. |
| `SK_Emberling_Red` cao 3.2 m | Pipeline GLB hiện tại chuẩn hóa Emberling về **0.90 m** (README, mục Source GLB) | `DioramaAssetManifest` ở #138 dùng **5.5 m**, nên hiện có 3 con số khác nhau (0.9 / 3.2 / 5.5). Cần chốt một bảng tỷ lệ chung. |
| Thư mục `Assets/Dravio/Art/DioramaAssets/` | Chưa có. Diorama hiện sinh bằng code (`Environment/WorldDiorama`) và nhận model từ Blender. | Đây là luồng mới. Cần quy định nó sống cạnh hay thay thế module Blender. |
| `importer.useFileScale = true` + `globalScale = 1` | — | Với GLB/FBX từ Tripo/Meshy, đơn vị thường lệch. Bước normalize chiều cao bù được, nhưng collider vẫn nên kiểm lại. |

## 3. Kinh tế & offline

| Đặc tả | Code hiện tại | Hệ quả |
|---|---|---|
| 3 tài nguyên: Essence / Food / Relic Shards | Domain dùng **Gold** (`MicroGold`, khởi đầu 150 G = `150_000_000` micro) | Đổi tên hoặc thêm tiền tệ là thay đổi canonical, làm vỡ golden vector đối chiếu TypeScript trong CI. Cách an toàn nhất: coi `Essence` là tên hiển thị của Gold, và thêm Food/Relic như dữ liệu mới ở schema 11+. |
| Quy ước `1,000,000 microG = 1 đơn vị` | Khớp với `MicroGold` | Không có vấn đề. |
| `MaxOfflineSeconds = 43,200` (12 giờ) | `TimeRules.OfflineCapMs = 24 giờ` (GDD 3.1) | Mâu thuẫn trực tiếp. Đổi trần sẽ làm vỡ parity test TS. |
| Đồng hồ lùi → `Delta = 0` | Đã có high-water mark, an toàn hơn đặc tả: không tính lại khoảng thời gian đã lùi | Đã đạt yêu cầu. |
| Offline cộng vào kho từng Habitat để người chơi tự thu hoạch | Hiện cộng qua `AdvanceTime` và hiện biên nhận offline | Đây là cơ chế mới (kho và trần theo Tier). |
| Rồng Lv 1→30, mỗi cấp 4 nấc cho ăn | Domain dùng vòng đời Baby/Juvenile/Adult + XP | Hệ cấp mới cần quyết định quan hệ với lifecycle. |
| Bond không xuống dưới 60 | Chưa thấy quy tắc sàn bond trong Domain | Cần thêm luật và test. |

## Đề xuất thứ tự làm

1. Chủ dự án chốt các điểm mâu thuẫn: trần offline 12 h hay 24 h, Gold hay Essence, tỷ lệ Emberling 0.9 m hay 3.2 m.
2. ~~Sửa tên shader~~ và ~~thêm URP tier thứ 3~~: đã xong ở #138. Còn phải chạy menu trong Unity.
4. Đưa chuỗi ra `vi.json`/`en.json`, kèm test so khớp key.
5. Các thay đổi Domain/Save (schema 11) làm thành PR riêng, có golden test.
