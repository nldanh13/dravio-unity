# DRAVIO — ĐẶC TẢ HỆ THỐNG GIAO CHIẾN 3v3 & TRANG BỊ CỔ VẬT RỒNG

Tài liệu này định nghĩa trọn gói **Hệ thống Giao Chiến `3v3` theo lượt** (và Boss `3v1`) cùng **Hệ thống 3 Ô Trang Bị Cổ Vật Rồng** cho [**Dravio — Unity Edition**](https://github.com/nldanh13/dravio-unity). Toàn bộ công thức dùng **toán số nguyên tất định (`int`)**, tích hợp trực tiếp vào [`Assets/Dravio/Domain/Battle`](https://github.com/nldanh13/dravio-unity/tree/main/Assets/Dravio/Domain) và nối liền mạch với `DRAVIO_DRAGON_SKILLS_SPEC.md` cùng `DRAVIO_BUILDINGS_MASTER_SPEC.md`.

## 1. Cấu trúc Trận đấu `3v3` (1 Hàng Trước + 2 Hàng Sau)

* **Đội hình chuẩn:** Mỗi bên ra sân **tối đa 3 rồng** (không có ô dự bị để giữ nhịp trận gọn trong `45 – 90 giây`; đầu game `Act 1` cho đánh `1v1` / `2v2` theo số rồng đang có).
* **Phân tầng vị trí:**
  * **Hàng Trước (1 vị trí — Đỡ đòn / Vanguard):** Giảm **`15%`** sát thương nhận vào, có ưu tiên thu hút đòn đánh thường của AI địch.
  * **Hàng Sau (2 vị trí — Sát thương & Hỗ trợ / Striker & Support):** An toàn hơn để tích Hợp Kích và hồi máu/buff. Nếu rồng Hàng Trước gục, rồng Hàng Sau có `HP` cao hơn tự động tiến lên Hàng Trước.
* **Trận Boss (`3v1`):** Ở ải Boss (`5, 10, 15`) và Boss Tuần, đội 3 rồng của bạn đối đầu **1 Rồng Cổ Đại khổng lồ** có thanh Phá Chiêu và kỹ năng diện rộng.
* **Thứ tự lượt (`Turn Order`):** Xếp theo chỉ số **`SPD` (Tốc độ)** cao đi trước (nếu bằng nhau ưu tiên phe người chơi).
* **Tùy chọn nhịp chơi:** Hỗ trợ **Auto-Battle** (AI tự chọn kỹ năng hợp hệ/hồi máu) và nút chuyển tốc độ **`1x` / `2x`**.

## 2. Hai cơ chế chiến thuật cốt lõi làm `3v3` cực cuốn

### 2.1 Cơ chế "Phá Chiêu" (`Elemental Break`)
* Trước khi Boss hoặc địch tinh anh tung kỹ năng mạnh ở lượt kế tiếp, trên đầu mục tiêu hiện trạng thái **Đang tụ lực** kèm **2 biểu tượng nguyên tố điểm yếu** (ví dụ `[Lửa] [Thủy]`).
* Khi đội bạn đánh trúng đủ 2 nguyên tố đó trước khi tới lượt địch → kích hoạt **`PHÁ CHIÊU!`**:
  1. Hủy hoàn toàn kỹ năng mạnh của địch và làm địch **mất 1 lượt (Choáng)**.
  2. Mục tiêu nhận thêm **`+35%` sát thương** cho đến hết lượt bị choáng.

### 2.2 Cơ chế "Hợp Kích Nguyên Tố" (`Elemental Combo`)
Khi 2 rồng thuộc 2 nguyên tố khác nhau tung kỹ năng nối tiếp lên cùng 1 mục tiêu đang mang trạng thái từ `DRAVIO_DRAGON_SKILLS_SPEC.md`:

| Điều kiện kích hoạt | Tên Hợp Kích | Hiệu ứng số nguyên tức thời |
| :--- | :--- | :--- |
| Địch đang bị `WarmBurn` *(Lửa)* + trúng kỹ năng hệ **Gió** | **Bão Lửa Ấm** | Lan `WarmBurn` sang toàn bộ địch còn lại & nổ thêm **`+25%` ATK** sát thương. |
| Địch đang bị `Undertow` *(Thủy)* + trúng kỹ năng hệ **Lửa** | **Sương Hơi Nước** | Nổ **`+20%` ATK** sát thương & giảm `-20% ATK` của mục tiêu trong `1` lượt. |
| Địch đang có bất kỳ Debuff nào + trúng kỹ năng hệ **Tinh Tú** | **Cộng Hưởng Sao** | Kích nổ ngay toàn bộ sát thương Debuff còn lại (`+30%` lực) & giảm `1` lượt Cooldown cho người tung chiêu. |

* **Chạm đúng nhịp cho Tuyệt chiêu (`Active Timing Tap`):** Khi tự tay bấm Tuyệt chiêu Ô 3 (tắt Auto), hiện vòng sáng thu nhỏ trong `0.8s` — chạm đúng tâm tăng **`+15%` sát thương** (đổi màu vàng rực + rung nhẹ `IslandFeel`).

## 3. Ba Chế độ Giao Chiến & Liên kết với Đảo Xây Dựng

| Chế độ | Mở khóa tại | Luật chơi & Phần thưởng chính |
| :--- | :--- | :--- |
| **1. Chiến dịch 15 Ải *Lost Migration*** | `Act 1B` *(xây Đài Giao Hữu)* | 15 ải theo 5 chủ đề địa hình (Đồng Cỏ, Bờ Cát, Vực Pha Lê, Đảo Gió, Phế Tích). Thắng lần đầu thưởng `Player XP`, `Essence`, `Relic Shards` và **Trứng Rồng Boss ở ải 5, 10, 15**. |
| **2. Đấu Trường Thân Thiện (`Arena`)** | `Act 2B` | Xếp 1 đội 3 rồng phòng thủ, đem đội 3 rồng giao đấu với đội hình AI/người chơi khác theo bậc hạng (*Đồng → Bạc → Vàng → Tinh Tú*) nhận **Huy hiệu Hộ chiếu**, `Relic Shards` và Đồ trang trí độc quyền. |
| **3. Boss Cổ Đại Hàng Tuần (`Cozy Raid`)** | `Act 4A` | Đánh `3v1` với 1 Rồng Cổ Đại tính tổng sát thương tích lũy trong tuần để mở rương quà Cổ Vật & Tinh chất (không phạt khi thua). |

* **Kết nối Đảo Xây Dựng (Bữa ăn trước trận — *Pre-Battle Feast*):** Cho rồng ăn 1 món đặc sản nấu từ **Sạp Bếp (`BLD_KitchenMarket`)** trước khi ra trận để nhận buff nhẹ trong `3` trận kế tiếp (ví dụ: *Bánh Quả Lửa* `+10% ATK`, *Súp Tảo Ngọc* `+15% MaxHP`, *Mật Hoa Gió* `+12% SPD`).
* **Quy tắc Cozy khi thua trận:** Thua trận **không mất rồng, không mất đồ, không khóa hồi máu lâu** — rồng chỉ hơi mệt và nghỉ 1 chút tại **Chòi Hồ Sen (`BLD_TrainingPavilion`)** hoặc ăn 1 quả là sẵn sàng đánh lại ngay.

## 4. Hệ thống 3 Ô Trang Bị Cổ Vật Rồng (Cozy Relics — Không RNG dòng phụ)

Mỗi con rồng có đúng **3 ô trang bị** hiển thị gọn trên trang phải **Hộ chiếu Rồng**, chỉ số cố định theo từng món và bậc nâng cấp (**tuyệt đối không gacha dòng phụ gây mệt mỏi**):

### 4.1 Ba ô trang bị & Chỉ số cộng

| Ô trang bị | Vai trò | Chỉ số cộng chính (`Lv 1 → Lv 5`) | Ví dụ Cổ Vật theo vùng |
| :--- | :--- | :--- | :--- |
| **Ô 1: Hộ Phù (`Amulet`)** | Phòng thủ & Sinh tồn | `+HP` (`+20 → +100`) và `+DEF` (`+4 → +20`) | *Hộ Phù Rêu Cổ*, *Vỏ Sò San Hô*, *Hộ Phù Pha Lê* |
| **Ô 2: Ấn Ký (`Crest`)** | Tấn công & Tốc độ | `+ATK` (`+5 → +25`) và `+SPD` (`+3 → +15`) | *Ấn Than Hồng*, *Lông Vũ Đảo Gió*, *Ấn Sao Băng* |
| **Ô 3: Bùa Đảo (`Charm`)** | Kinh tế & Hỗ trợ Cozy | `+HARVEST` (`+4 → +20`) và cộng thưởng `Bond` / Thám hiểm | *Chuông Hoa Anh Đào*, *Đá Phát Quang*, *La Bàn Phế Tích* |

### 4.2 Độ hiếm, Nâng cấp & Hiệu ứng Bộ 2 món (`2-Piece Set Bonus`)
* **4 bậc độ hiếm:** Thường (`×100%`) → Hiếm (`×125%`) → Sử Thi (`×155%`) → Tinh Tú (`×190%`).
* **Nâng cấp (`Lv 1 → Lv 5`):** Tốn `Relic Shards` + `Essence`; mỗi cấp tăng đều `+25%` chỉ số gốc của Cổ Vật.
* **Hiệu ứng Bộ 2 món (`Set Bonus`):** Đeo `2` Cổ Vật cùng bộ nguyên tố trên 1 con rồng kích hoạt ngay:
  * **Bộ Hoa Lửa (`Ember Set`):** Tăng `+15%` sát thương khi kích hoạt Hợp Kích hoặc đánh mục tiêu đang có `WarmBurn`.
  * **Bộ Pha Lê (`Crystal Set`):** Vào đầu trận tự nhận Khiên hấp thụ sát thương bằng `15% MaxHP` trong `2` lượt.
  * **Bộ Cánh Gió (`Zephyr Set`):** Tăng `+15% SPD` trong `2` lượt đầu trận.
  * **Bộ Tinh Tú (`Astral Set`):** Tăng `+20%` sát thương khi đánh vào mục tiêu đang bị **Phá Chiêu (`Break`)**.

## 5. Kiến trúc C# thuần (`Assets/Dravio/Domain/Battle/`) & Unit Tests

```csharp
public enum RelicSlot { Amulet = 0, Crest = 1, Charm = 2 }
public enum RelicRarity { Common = 0, Rare = 1, Epic = 2, Astral = 3 }
public enum BattleRow { Frontline = 0, Backline = 1 }

public readonly struct DragonRelicInstance
{
    public readonly string RelicId;
    public readonly RelicSlot Slot;
    public readonly RelicRarity Rarity;
    public readonly string SetId;
    public readonly int Level; // 1..5
}
```

### 5 Unit Test bắt buộc trong `Assets/Dravio/Tests`
1. `Battle3v3_FrontlineReducesIncomingDamageBy15Percent`: Rồng đứng `Frontline` nhận đúng `85%` sát thương so với `Backline`.
2. `ElementalBreak_HittingBothWeaknesses_StunsEnemyAndAdds35PercentDamage`: Đánh đủ 2 nguyên tố điểm yếu hủy chiêu tụ lực, làm choáng 1 lượt và cộng `+35%` sát thương.
3. `ElementalCombo_BurnPlusWind_SpreadsBurnAndDealsBonusDamage`: Kích hoạt đúng *Bão Lửa Ấm* bằng số nguyên tất định.
4. `DragonRelics_TwoPieceSetBonus_AppliesExactlyOnce`: Đeo 2 hoặc 3 món cùng `SetId` kích hoạt đúng 1 lần Set Bonus, cộng chính xác chỉ số vào `DragonStatsSnapshot`.
5. `AutoBattle_CompletesDeterministicMatchWithSameSeed`: Chạy Auto-Battle 2 lần với cùng đội hình và seed RNG cho ra diễn biến và kết quả giống hệt nhau 100%.

---

## 6. Đối chiếu với code hiện tại & thông tin bổ sung (29/11/2026)

Mục 1–5 ở trên là bản thiết kế gốc, giữ nguyên văn. Mục này ghi lại **những gì đã có trong code**, **chỗ vênh**, và **đề xuất làm rõ** để triển khai bằng số nguyên tất định. Các điểm đánh dấu **⚑** cần chủ dự án duyệt trước khi code.

Nền hiện có: `Docs/U7.1_TURN_BASED_BATTLE.md` (trận theo lượt 1–3 rồng, AI 3 mức, chiến dịch 15 màn, `ClaimBattleCommand` phát lại trận), `Docs/U7.2_DRAGON_SKILLS.md` (4 ô kỹ năng, 6 trạng thái, hệ Tinh Tú), `Docs/U8.1_PLAYER_PROGRESSION.md` mục U8.2 (chỉ số trận lấy từ `DragonStatRules`, ra sân từ Lv 5).

### 6.1 Đã có sẵn, chỉ cần nối
| Đặc tả | Code hiện có |
|---|---|
| Mỗi bên tối đa 3 rồng, `1v1` / `2v2` khi ít rồng | `BattleRules.CheckStart` nhận 1–3 rồng |
| Thứ tự lượt theo `SPD`, hòa thì phe người chơi trước | `BattleSession`: Tốc giảm dần → phe người chơi → ô nhỏ hơn |
| `WarmBurn`, `Undertow`, hệ Tinh Tú | `StatusEffectType`, `BattleElements.Of` (U7.2) |
| "Tuyệt chiêu Ô 3" | `DragonSkillSlot.Signature` (mở ở cấp rồng 10) |
| Auto-Battle | `BattleAi` (Rookie/Adept/Master) đã tất định theo seed; Auto cho người chơi = chạy `BattleAi.Master` cho phe Player |
| Thua không mất gì | Đúng như U7.1: trận thua không gửi lệnh, không đổi state |
| Chỉ số `HP / ATK / DEF / SPD / HARVEST` | `DragonStatsSnapshot` (`MaxHp`, `Attack`, `Defense`, `Speed`, `HarvestPerCycle`) |
| `Essence` | Theo `DRAVIO_ECONOMY_AND_OFFLINE_SPEC.md`, Tinh chất = đơn vị `MicroGold` hiện có (vàng `G`) |

### 6.2 Chỗ vênh với code
| # | Đặc tả | Code | Đề xuất |
|---|---|---|---|
| 1 | Hệ **Gió** trong Hợp Kích *Bão Lửa Ấm* | Không có hệ Gió. Hệ gần nhất là **Trời (Sky)** với bộ `wing_flap / gentle_breeze / petal_storm`, trạng thái `Tailwind` | ⚑ Hiểu "Gió" = `Sky`. Bộ `Zephyr Set` cũng gắn với `Sky` |
| 2 | Hàng Trước / Hàng Sau | `BattleSession` chỉ có ô 0..2, không có hàng | Ô 0 = `Frontline`, ô 1–2 = `Backline`. Thêm `BattleRow` dẫn xuất từ ô, không lưu |
| 3 | Boss `3v1` ở ải 5/10/15 | Trùm `meadow_5`, `ocean_5`, `sky_5` hiện là **3 rồng** (`BattleCampaign.cs`), đường cong khóa trong `BattleTests.Difficulty_curve` | ⚑ Đổi sang 1 Rồng Cổ Đại cần chỉnh lại HP/ATK trùm và test đường cong. Đề xuất: trùm HP ×3, ATK ×1,5 so với 1 rồng thường cùng cấp, đánh lan 60 % (như `sweep`), rồi cân lại bằng mô phỏng 20 seed |
| 4 | 5 chủ đề × 3 ải (Đồng Cỏ, Bờ Cát, Vực Pha Lê, Đảo Gió, Phế Tích) | 3 chặng × 5 màn: `meadow_1..5`, `ocean_1..5`, `sky_1..5` | ⚑ **Giữ nguyên ID màn** (đã nằm trong save, khối `battle.stars`). Chỉ đổi tên hiển thị `battle.stage.<id>`. Trùm vẫn ở 5/10/15 nên khớp |
| 5 | Thưởng `Player XP`, `Essence`, `Relic Shards`, **Trứng Rồng Boss** | Chỉ thưởng `G` + bond; U7.1 ghi rõ "không thưởng trứng hay loài mới". `Relic Shards` chưa tồn tại | ⚑ Trứng Boss chạm luật lai/kinh tế (parity TS) → phải đi sau cờ trong `playerProgress`. Shards là tài nguyên mới trong khối tùy chọn |
| 6 | Mở chế độ: Chiến dịch `Act 1B` *(xây Đài Giao Hữu)*, Arena `Act 2B`, Raid `Act 4A` | `Act1B_Greenhouse` trong kịch bản là Nhà kính; chưa có công trình "Đài Giao Hữu". `DRAVIO_BUILDINGS_MASTER_SPEC.md` **chưa có trong repo** | ⚑ Cần tài liệu công trình (`BLD_KitchenMarket`, `BLD_TrainingPavilion`, Đài Giao Hữu) trước khi nối điều kiện mở. Tạm thời dùng `PlayerLevels.RequiredLevelForAct("Act1B")` |
| 7 | Chạm đúng nhịp `+15%` | `ClaimBattleCommand` **phát lại** trận từ `seed + choices`; input thời gian thực không nằm trong replay | Thêm cờ `PerfectTap` vào `BattleChoice` (mặc định `false`, không đổi `ToString` cũ). Domain chỉ nhận cờ, UI quyết định đúng/sai. Auto-Battle luôn `false` |
| 8 | Bữa ăn trước trận (3 trận kế tiếp) | Chỉ có một kho `food` chung (U8.2), chưa có món ăn | ⚑ Cần danh mục món của Sạp Bếp. Buff lưu theo rồng: `{uid: {feastId, battlesLeft}}`, đề xuất chỉ trừ 1 lượt khi trận được ghi (thắng); trận thua không gửi lệnh nên không trừ, hợp tinh thần cozy |
| 9 | Arena đấu với người chơi khác | Chưa có server/đồng bộ | Làm bản AI trước: đội phòng thủ là `BattleUnitSpec` dựng sẵn; PvP bất đồng bộ để sau (giống Raid ở U7.1 mục 10) |
| 10 | Trận `45 – 90 giây` | Trần `DefaultMaxRounds = 30` | Giữ trần 30 vòng; thời lượng là việc của diễn hoạt (`1x/2x`) |

### 6.3 Làm rõ luật để code số nguyên tất định

**Thứ tự nhân sát thương** (chia nguyên sau mỗi bước, tối thiểu 1). Bắt đầu từ `dmg` của công thức U7.2 (đã gồm khắc hệ và `DEF`):
1. `× 135 / 100` nếu mục tiêu đang bị **Phá Chiêu**.
2. `× (100 + set%) / 100` — `Ember Set` (+15) hoặc `Astral Set` (+20) khi điều kiện đúng. Hai bộ không thể cùng lúc vì rồng chỉ có 3 ô.
3. `× 115 / 100` nếu `PerfectTap` trên Tuyệt chiêu Ô 3.
4. `× 85 / 100` nếu mục tiêu đứng `Frontline`.
5. `× 1 / 2` nếu mục tiêu đang được che chắn (`guard` / `bulwark`), như U7.1.
6. Khiên (`CrystalShield`, `Crystal Set`) hấp thụ trước HP. `WarmBurn` vẫn bỏ qua khiên.

Sát thương nổ thêm của Hợp Kích (`+25% / +20% / +30%`) là **một cú đánh riêng** tính từ `ATK` người tung chiêu × % → qua bước 1–6, **không** nhân hệ khắc, để test dễ khóa số.

**Hàng Trước**
- Tiến lên khi rồng ô 0 rời sân: chọn rồng Hàng Sau có **HP hiện tại** cao nhất; bằng nhau thì ô nhỏ hơn. Đổi chỗ ô, ghi một `BattleLogEntry` "promote".
- "Ưu tiên thu hút đòn thường": đòn đơn mục tiêu của AI nhắm `Frontline`, **trừ khi** AI Master thấy hạ gục được một rồng Hàng Sau trong đòn đó (giữ hành vi "ưu tiên hạ gục" của U7.1). Rookie vẫn ngẫu nhiên nhưng tỷ trọng Frontline 2 : 1 : 1.

**Phá Chiêu**
- "Kỹ năng mạnh" = kỹ năng Ô 3 (`Signature`) hoặc kỹ năng diện rộng của Boss. Địch tinh anh/Boss **báo trước 1 lượt** (trạng thái `Charging`), rồi tung ở lượt sau.
- 2 nguyên tố điểm yếu chọn tất định: 2 hệ khắc hệ chính của mục tiêu theo `ElementChart`; nếu chỉ có 1 thì thêm Tinh Tú. Không tiêu RNG.
- Đánh trúng = cú đánh có sát thương > 0 của hệ đó (đòn thường cũng tính). Cùng một rồng đánh cả 2 hệ vẫn tính.
- Choáng: bỏ qua đúng 1 lượt kế tiếp của mục tiêu; `+35%` hết khi lượt bị bỏ qua đó trôi qua.

**Hợp Kích**
- "Nối tiếp" = trạng thái do **đồng đội khác hệ** gây ra vẫn còn trên mục tiêu, và kỹ năng hiện tại (không phải đòn thường Ô 1) trúng mục tiêu đó. Không cần hai lượt liền kề.
- *Bão Lửa Ấm*: lan `WarmBurn` 1 tầng (2 lượt) sang địch còn lại; không cộng quá trần 2 tầng.
- *Sương Hơi Nước*: `−20% ATK` dùng chung cơ chế thời hạn của `StatusRules`, 1 lượt của mục tiêu. Gỡ `Undertow` (hơi nước đã nổ).
- *Cộng Hưởng Sao*: debuff hiện có là `WarmBurn` và `Undertow`. Sát thương "còn lại" = tổng tick `WarmBurn` chưa chạy (`tầng × lượt còn × 15 % ATK người gây`) × 130 / 100, rồi gỡ debuff đó. `Undertow` không có sát thương: chỉ gỡ. Giảm 1 hồi chiêu cho người tung (không xuống dưới 0).
- Mỗi cú đánh kích tối đa 1 Hợp Kích; ưu tiên theo thứ tự bảng ở mục 2.2.

### 6.4 Cổ Vật: chỗ số liệu cần chốt ⚑
- Bảng 4.1 ghi `+20 → +100` (gấp 5 ở Lv 5), nhưng 4.2 ghi "mỗi cấp `+25%` chỉ số gốc" (sẽ ra `+20 → +40`). **Hai câu mâu thuẫn.** Đề xuất theo bảng: `stat = base × level`, rồi `× rarity% / 100`. Ví dụ Hộ Phù Tinh Tú Lv 5: `HP = 20 × 5 × 190 / 100 = 190`.
- Tên độ hiếm **Tinh Tú (`Astral`)** trùng tên hệ và tên bộ `Astral Set`. Đề xuất giữ enum `RelicRarity.Astral` nhưng hiển thị "Tinh Tú ✦" để phân biệt.
- Thiếu bộ cho hệ **Thiên nhiên**. Cũng chưa có **nguồn rơi Cổ Vật** (chỉ có Shards), **chi phí nâng cấp** từng cấp, và việc **gỡ/đổi** Cổ Vật giữa các rồng.
- Ô 3 `+HARVEST` và thưởng `Bond` chạm kinh tế. Theo quy tắc parity TS: chỉ cộng khi bật cờ luật game trong `playerProgress` (như `BondRuleSet`).
- `Crystal Set`: khiên `15% MaxHP` trong 2 lượt — dùng chung `CrystalShield` (chỉ bị thay bởi khiên lớn hơn). `Zephyr Set`: `+15% SPD` 2 vòng đầu, tính lại thứ tự lượt ở đầu mỗi vòng.
- `DragonRelicInstance` ở mục 5 thiếu constructor; cần thêm `public DragonRelicInstance(string relicId, RelicSlot slot, RelicRarity rarity, string setId, int level)` và kiểm `Level` trong 1..5.

### 6.5 Save & lệnh (đề xuất)
- Khối JSON tùy chọn mới **`relics`** = `{ owned: [{id, relicId, rarity, level}], equipped: {uid: [ownedId|null ×3]}, shards }`, chỉ ghi khi có dữ liệu. **Không nâng Schema v10** (cùng cách `battle`, `dragonSkills`, `playerProgress`). Khối hỏng làm save bị từ chối.
- Lệnh: `EquipRelicCommand(uid, slot, ownedId|null)`, `UpgradeRelicCommand(ownedId)`, `EatFeastCommand(uid, feastId)`. Mã lỗi mới dạng `relic-*`.
- `ClaimBattleCommand` giữ nguyên chữ ký; replay tự đọc Cổ Vật và buff bữa ăn từ state lúc bắt đầu trận.

### 6.6 Thứ tự triển khai gợi ý
1. Hàng Trước/Sau + thứ tự nhân sát thương (test 1).
2. Cổ Vật + Set Bonus vào `DragonStatsSnapshot`, khối save `relics` (test 4).
3. Hợp Kích (test 3), rồi Phá Chiêu + trạng thái `Charging`/`Stun` (test 2).
4. Auto-Battle cho phe người chơi + `PerfectTap` trong `BattleChoice` (test 5).
5. Boss `3v1` + cân lại `Difficulty_curve`.
6. Bữa ăn trước trận, Arena (AI), Raid tuần — sau khi có tài liệu công trình.
