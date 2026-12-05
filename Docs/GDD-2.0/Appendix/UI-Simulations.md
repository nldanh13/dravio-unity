# Phụ lục — UI và mô phỏng thiết kế

**Mục đích:** truyền đạt trực quan cơ chế gameplay và luồng thao tác cho người thiết kế, UI/UX và lập trình. Các bản này là tái dựng, không phải ảnh game đang chạy hoặc toàn bộ mô phỏng gốc.

![Tiến hóa bảo toàn thành quả](../Simulations/D08/Progression.svg)

## Mô phỏng tương tác

[Tải file HTML Dravio UI Lab](../Simulations/Dravio-UI-Lab.html). Trên GitHub, dùng Download raw file / tải file rồi mở bằng trình duyệt; GitHub không chạy JavaScript trực tiếp trong preview. File độc lập, không gọi server, không thư viện ngoài.

| Mã | Mô phỏng | Trạng thái |
|---|---|---|
| D03.05–10 | Mở rộng đảo, diện tích ô chướng ngại | Mốc đã chốt, hình minh họa |
| D07.47–48 | Slot ấp, hàng chờ và nghiên cứu | Số slot giả định |
| D08.09 | Xác suất bảo hộ tích lũy | Tỷ lệ giả định |
| D08.15 | Radar so sánh năng lực các nhánh | Chỉ số giả định, chưa cân bằng |
| D08.16 | Bảo toàn cấp, mở giới hạn | Trần giả định |
| D08.17 | Bảo toàn kỹ năng | A đã chốt; D10 bỏ EXP kỹ năng, giữ ID/cấp/pity; tên giả định |
| D08.18 | Thay đổi nguyên tố theo ba kịch bản | E đã chọn, nhưng mockup lịch sử; D09.08/40 ưu tiên (không nguyên tố ẩn, không gắn nguyên tố quyết định kỹ năng) |

Sơ đồ Mermaid trong các đặc tả bổ sung luồng tân thủ, xây dựng, chăm sóc, lai tạo, tiến hóa. SVG dùng nhúng Markdown và xuất sang Word/PDF khi hoàn thiện. HTML dùng tương tác trên trình duyệt. Cần tiếp tục tái dựng các mô phỏng cũ theo nguồn còn truy cập được, không khẳng định đã có đủ mọi hình trong cuộc trò chuyện. Mọi mô phỏng mới phải ghi mã quyết định, trạng thái đã chốt/chưa chốt và thông số giả định.


**Cập nhật 2026-12-05:** Các mô phỏng HTML/SVG cũ giữ nguyên như tư liệu lịch sử, chưa cập nhật toàn bộ luật D01/D08/D09/D10/D11. Không dùng chúng để suy ra thông số hay quy tắc triển khai trái đặc tả mới. Xem [Master GDD](../MASTER_GDD.md#7-phụ-thuộc-và-các-quyết-định-ưu-tiên).
