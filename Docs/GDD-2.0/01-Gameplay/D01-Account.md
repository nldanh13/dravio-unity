# D01 — Tài khoản và thủ lĩnh

**Đặc tả gameplay đang xây dựng | 2026-12-04.** Nguồn: [checkpoint quyết định](../CHECKPOINT_2026-12-04.md). Phần diễn giải và luồng được phát triển từ lựa chọn đã chốt; mọi UI, mô hình dữ liệu, kiểm thử và quy tắc ghi là đề xuất chưa được duyệt riêng. Không phải bản chép nguyên văn hội thoại.

## 1. Mục đích và trải nghiệm
Người chơi phải có thể bắt đầu ngay trên Android bằng tài khoản khách online, không bị buộc liên kết trước khi trải nghiệm đảo và rồng. Tài khoản khách không phải bản lưu local/offline: danh tính và tiến trình do máy chủ quản lý. Khi tham gia tính năng tương tác nhiều người, hệ thống yêu cầu liên kết tài khoản để bảo vệ quyền sở hữu và tính công bằng.

## 2. Luồng vào game (D01.01–02; GDD 1.0)
1. Người chơi mở ứng dụng; kiểm tra kết nối và phiên.
2. Người chơi mới chọn bắt đầu khách, máy chủ cấp UID và dữ liệu khởi tạo; đưa đến D02. Người chơi cũ khôi phục dữ liệu tài khoản.
3. Người chơi quản lý đảo, rồng và các hoạt động được phép khi vẫn là khách.
4. Khi mở PvP, liên minh hoặc giao thương, kiểm tra liên kết. Chưa liên kết thì chuyển đến giao diện liên kết, không thực hiện hành động nhiều người.
5. Liên kết thành công giữ UID và tiến trình; phần thưởng liên kết chỉ nhận một lần cho mỗi tài khoản.
6. Một tài khoản chỉ có một phiên hoạt động; cơ chế thiết bị tin cậy, thay đổi/thu hồi phiên theo GDD 1.0. Khi mất mạng không tiếp tục chơi local.

Các chi tiết như nhà cung cấp đăng nhập, quy trình hợp nhất khi tài khoản liên kết đã có dữ liệu, thời hạn phiên và khôi phục danh tính khách chưa chốt. Không tự động ghi đè dữ liệu đảo.

## 3. Thủ lĩnh (D01.03–05)
Hồ sơ bao gồm tên, vương quốc, avatar, huy hiệu, danh hiệu, thành tựu, UID ổn định. Tách thông tin nhận diện khỏi chỉ số sức mạnh và quá trình phát triển. Thủ lĩnh tích lũy EXP, cấp độ, thiên phú, trang bị/di vật và định hướng chuyên môn; dẫn dắt thợ xây và rồng, có năng lực riêng. Danh sách nhánh thiên phú, số ô trang bị, công thức EXP chưa được duyệt.

Sức mạnh hiển thị của người chơi được cấu thành bởi **rồng + công trình + công nghệ + năng lực thủ lĩnh**. Không thêm lượng vàng, thức ăn hay sản lượng như thành phần sức mạnh kinh tế độc lập. Đây là cấu trúc tính điểm, chưa phải công thức cộng với hệ số cố định. Khi công nghệ tăng năng lực công trình hoặc rồng, phải có quy tắc tránh đếm cùng lợi ích hai lần.

## 4. Giao diện và dữ liệu — đề xuất triển khai
- Màn hình vào game: kết nối, khôi phục phiên, khách/liên kết, trạng thái tải; thông báo rõ nếu mất kết nối.
- Hồ sơ: avatar/tên/UID, tổng sức mạnh và bốn thành phần, cấp độ/EXP, thiên phú, trang bị, danh hiệu/thành tựu.
- Quản lý tài khoản: trạng thái liên kết, thiết bị/phiên, thao tác bảo mật.
- Dữ liệu logic: Account, LeaderProfile, Session, AccountLink, LeaderProgression, LinkRewardClaim. Tên cấu trúc minh họa, không phải schema đã duyệt. Máy chủ kiểm tra quyền, phiên, phần thưởng một lần; Unity không tự cấp UID hay quyết định sức mạnh.

## 5. Kiểm thử chấp nhận — đề xuất
| Tình huống | Kết quả mong đợi |
|---|---|
| Khách mới có mạng | Có tài khoản máy chủ, bắt đầu D02 |
| Khách vào PvP | Yêu cầu liên kết; không khởi tạo trận |
| Liên kết lặp lại | Không nhận thêm phần thưởng |
| Mở game trên thiết bị thứ hai | Không có hai phiên được phép thao tác đồng thời |
| Mất mạng | Không tạo tiến trình chơi local mới |
| Vàng tăng, mọi thành phần sức mạnh giữ nguyên | Không tự cộng sức mạnh kinh tế |

## Phụ lục — truy vết quyết định
| ID | Chọn | Nội dung đã ghi nhận |
|---|---|---|
|D01.01|A|Khách online, ID/save máy chủ, liên kết sau.|
|D01.02|E|Bắt buộc liên kết tài khoản trước PvP/liên minh/giao thương, thưởng liên kết một lần/tài khoản.|
|D01.03|D|Hồ sơ thủ lĩnh: tên, vương quốc, huy hiệu, danh hiệu, thành tựu, avatar, UID ổn định.|
|D01.04|Tùy chỉnh|Sức mạnh gồm rồng, công trình, công nghệ, năng lực thủ lĩnh; không tính kinh tế riêng.|
|D01.05|E|Thủ lĩnh có EXP/cấp độ, thiên phú, trang bị/di vật, chuyên môn.|
