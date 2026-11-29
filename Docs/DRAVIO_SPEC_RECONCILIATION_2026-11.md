# Đối chiếu 3 đặc tả mới với code hiện tại (29/11/2026)

Áp dụng cho:
- [`DRAVIO_SAVE_PERFORMANCE_AND_RELEASE_SPEC.md`](DRAVIO_SAVE_PERFORMANCE_AND_RELEASE_SPEC.md)
- [`DRAVIO_IMAGE_TO_3D_IMPORT_PIPELINE.md`](DRAVIO_IMAGE_TO_3D_IMPORT_PIPELINE.md)
- [`DRAVIO_ECONOMY_AND_OFFLINE_SPEC.md`](DRAVIO_ECONOMY_AND_OFFLINE_SPEC.md)

Ba tài liệu trên được lưu nguyên văn như bản thiết kế định hướng. Chúng **chưa được triển khai**. Dưới đây là các điểm vênh với code ở commit `df70c8b`, cần chủ dự án quyết định trước khi code theo. Quy tắc của README vẫn giữ: không âm thầm đổi ID hay luật canonical.

## 1. Save, hiệu năng, bản địa hóa

| Đặc tả | Code hiện tại | Hệ quả |
|---|---|---|
| `schemaVersion` "nâng lên v3", migration `v1 → v2 → v3` | `ContentInfo.SchemaVersion = 10` (`Domain/Catalog/Catalogs.cs`), bản TS là `4`. Chuỗi migration đã có trong `Persistence/Schema/Migrations.cs`. | Không được đánh lại số. Nội dung v1→v2 và v2→v3 của đặc tả (PlayerLevel, DragonSkillInstance, …) phải đi thành bước **v10 → v11** và tiếp theo. |
| `LastSavedUtcUnixSeconds` cho offline | Domain đã có `ClockState` (`LastProcessedAtMs`, `HighWaterAtMs`) tính bằng ms | Dùng trường sẵn có, không thêm trường giây trùng lặp. |
| Ghi file `save.json.tmp` → `.bak` → rename | `FileSaveStore` đã ghi nguyên tử theo thế hệ (generation) + `*.tmp`, có test SIGKILL trong CI | Đã đạt mục tiêu. Đổi sang mô hình `.bak` là thay đổi tùy chọn, không bắt buộc. |
| 3 URP Asset Low / Medium / High | Hiện có 2: `PC_RPAsset`, `Mobile_RPAsset` | Cần thêm 1 asset và ánh xạ lại QualitySettings. |
| `vi.json` / `en.json`, key `<MODULE>.<SCREEN>.<KEY>` | Không có file này. `Domain/Text` chỉ chứa `GraphemeCounter` và `NicknameRules`. Chuỗi UI hiện viết trong code. | Cần một đợt chuyển chuỗi ra bảng key, rồi mới viết được test CI so khớp key. |
| Font TextMeshPro SDF | UI hiện dùng UGUI; đã có `UI/Runtime/VietnameseGlyphs.cs` | Cần quyết định có chuyển sang TMP hay không. |
| Domain không có `using UnityEngine` | Đúng: chỉ một comment trong `Rng.cs` nhắc tới `UnityEngine.Random` | Một lệnh grep đơn giản sẽ báo nhầm. Test nên kiểm tra assembly references hoặc `using`, không kiểm tra chuỗi tự do. |

## 2. Pipeline Image-to-3D

| Đặc tả | Code hiện tại | Hệ quả |
|---|---|---|
| `Shader.Find("Shader Graphs/SG_Dravio_StylizedSurface")` | Shader thật là file `.shader` viết tay, tên `Dravio/Diorama/SG_Dravio_StylizedSurface` | Script mẫu sẽ trả về `null` nên **không đổi được material nào**. Cần sửa tên trước khi dùng. |
| `SG_Dravio_DragonCharacter` | Không tồn tại | Script rơi về shader surface, hoặc `null` nếu lỗi tên ở trên chưa được sửa. |
| Gán Albedo vào `_BaseMap` của shader stylized | `DravioStylizedSurface.shader` có `_BaseMap` và `_BaseColor` | Khớp. Chỉ cần sửa tên shader. |
| `SK_Emberling_Red` cao 3.2 m | Pipeline GLB hiện tại chuẩn hóa Emberling về **0.90 m** (README, mục Source GLB) | Tỷ lệ rồng/nhà/tổ sẽ lệch so với scene hiện có. Cần chốt một bảng tỷ lệ chung. |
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
2. Sửa tên shader trong pipeline import. Việc này độc lập, rủi ro thấp.
3. Thêm URP tier thứ 3 và test SRP Batcher.
4. Đưa chuỗi ra `vi.json`/`en.json`, kèm test so khớp key.
5. Các thay đổi Domain/Save (schema 11) làm thành PR riêng, có golden test.
