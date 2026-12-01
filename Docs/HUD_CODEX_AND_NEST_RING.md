# HUD — Đồ giám rồng và vòng tiến độ Tổ ấp

## Đồ giám rồng (`DragonCodexPolicy`, `CornerHud.Codex.cs`)
Mở từ công trình **Bách khoa** trên đảo và nút **Đồ giám** trong Kho rồng. Tab theo hệ (Tất cả, Lửa, Nước, …), mỗi loài một thẻ:
- bảng tên màu theo hệ chính, hệ, sao độ hiếm, số đang nuôi;
- 3 giai đoạn Nhỏ → Thiếu niên → Trưởng thành, lớn dần: giai đoạn đã gặp (Codex `ObservedStages`) hiện chân dung, chưa gặp hiện "?";
- **tỉ lệ từ gói trứng**: tỉ lệ độ hiếm của gói ÷ số loài cùng độ hiếm có trong gói, đúng như `PackRolls.RollSpecies` (tổng mỗi gói = 100%);
- cách có khác (trứng thưởng thế giới, lai tạo) lấy từ `SanctuaryCollection`.
Loài chưa khám phá giấu tên. Nút **Hồ sơ nghiên cứu** vẫn mở trang Sinh học cũ (các bước hướng dẫn mở thẳng trang này, không đi qua Đồ giám).

## Vòng tiến độ trên Tổ ấp (`ActiveTaskPolicy.Nest`, `IslandHud`)
Bảng tên **Tổ ấp** trên đảo có vòng tròn tiến độ khi trứng đang ấp, kèm giờ còn lại; khi trứng nở được, vòng đầy màu vàng và ghi "Nở được!". Không có trứng thì chỉ hiện tên.

Chỉ đổi giao diện, không đổi luật hay save. Phần UI chưa được chạy trong Unity.
