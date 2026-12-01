# HUD — danh sách việc đang chạy (góc trên trái)

Danh sách gọn dưới huy hiệu cấp khu bảo tồn của `CornerHud`: mỗi bộ đếm thời gian mà save thật sự có là một dòng.

- Nguồn dữ liệu (`Scripts/ActiveTaskPolicy.cs`, thuần C#, có test): `Expedition`, `BreedingNest`, `HealthCases` đang `Active` đã bắt đầu chăm sóc. Ca `Queued` không có đồng hồ nên không hiện.
- Thứ tự: việc đã xong trước (đang chờ người chơi), rồi việc sắp xong nhất. Tối đa 4 dòng.
- Mỗi dòng: tiêu đề, trạng thái ("Còn 12 phút 3s" / "Đã về · nhận thưởng" / "Sẵn sàng nở" / "Xong · cần lượng giá"), thanh tiến độ. Dòng xong có nền vàng.
- Chạm dòng: camera focus rồng nếu nó đang ở trên đảo, rồi mở modal sở hữu hành động (Quản lý / Tổ trứng / Chăm sóc). Không nhận thưởng hay gửi command từ danh sách.
- Chạm tiêu đề để thu gọn/mở. Ẩn khi đang mở modal, chế độ xây dựng, ảnh/zen, hoặc khi không có việc nào.

Không đổi Domain, Persistence hay schema. UI (`Scripts/CornerHud.ActiveTasks.cs`) chưa được chạy trong Unity.
