# HUD — cửa sổ Thám hiểm (thẻ tuyến + bảng khởi hành)

Mở từ: Khác → Thám hiểm, và dòng thám hiểm trong danh sách việc đang chạy. Nút "Quản lý & thám hiểm" ở Xây dựng vẫn mở trang Quản lý cũ.

- **Thẻ tuyến** (trái): mỗi tuyến trong catalog một thẻ: ảnh, tên · vùng, thời gian · yêu cầu di chuyển, vật liệu có thể nhận (khoảng min–max của catalog), trạng thái ("Sẵn sàng khởi hành" / lý do bị chặn / "Chưa có rồng phù hợp"). Chạm để chọn.
- **Bảng khởi hành** (phải): tối đa 6 rồng (đủ điều kiện trước, khỏe nhất trước; rồng bị chặn bị làm mờ), dòng chi tiết rồng đang chọn kèm lý do, "Lượng thu dự kiến" (chỉ là khoảng), nút "Chọn rồng phù hợp" (gợi ý rồng khỏe nhất đủ điều kiện, không tự khởi hành) và nút "Khởi hành · 00:15:00".
- **Chuyến đang chạy** (trên cùng): đếm ngược, thanh tiến độ, nút "Nhận thưởng". Phần thưởng chính xác chỉ hiện khi Domain báo `Ready`.

Logic: `Scripts/ExpeditionPlannerPolicy.cs` (test trong `Tests/Integration~/ExpeditionPlannerPolicyTests.cs`). Đủ điều kiện luôn lấy từ `Ecosystem`; trước khi gửi `StartExpeditionCommand` kiểm tra lại `ExpeditionPresentation.CanStart`. Vẫn 1 slot, không đổi luật, Domain hay schema.
UI (`Scripts/CornerHud.Expedition.cs`) chưa được chạy trong Unity.
