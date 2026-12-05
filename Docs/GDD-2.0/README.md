# Dravio — GDD 2.0: Bộ thiết kế gameplay

**Bản đang xây dựng, cập nhật từng phần 2026-12-05.** 317 quyết định đã đồng bộ GitHub; D11 đến 47/50. Các nhóm D01/D08/D09/D10 còn lựa chọn mới chưa đồng bộ, không coi số liệu bảng này là toàn bộ tiến độ hội thoại. Đây là tài liệu đặc tả thiết kế để phát triển, không phải chỉ là danh sách câu trả lời, và chưa phải bản phát hành cuối cùng.

## Đọc theo thứ tự
- [MASTER_GDD.md](MASTER_GDD.md): tầm nhìn, vòng lặp, giao diện, liên kết các hệ thống và tiêu chuẩn kỹ thuật.
- Đặc tả gameplay từng nhóm bên dưới: mục tiêu, cơ chế, luồng, ngoại lệ, dự liệu UI/kỹ thuật, kiểm thử, truy vết từng quyết định.
- [DESIGN_DECISIONS.md](DESIGN_DECISIONS.md): sổ 317 ID và phương án, dùng truy vết, không thay thế đặc tả.
- [Phụ lục mô phỏng](Appendix/UI-Simulations.md): hình và HTML minh họa tương tác.
- [Checkpoint gốc](CHECKPOINT_2026-12-04.md): bản sao lịch sử 267 quyết định, giữ nguyên.

|Nhóm|Đặc tả|Đã chốt|Trạng thái|
|---|---|---:|---|
|D01|[Tài khoản](01-Gameplay/D01-Account.md)|5|Hoàn thành lựa chọn|
|D02|[Tân thủ](01-Gameplay/D02-Tutorial.md)|18|Hoàn thành lựa chọn|
|D03|[Hòn đảo](01-Gameplay/D03-Island.md)|30|Hoàn thành lựa chọn|
|D04|[Công trình](01-Gameplay/D04-Buildings.md)|50|Hoàn thành lựa chọn|
|D05|[Rồng](01-Gameplay/D05-Dragons.md)|50|Hoàn thành lựa chọn|
|D06|[Sinh học](01-Gameplay/D06-Biology.md)|50|Hoàn thành lựa chọn|
|D07|[Di truyền](01-Gameplay/D07-Genetics.md)|50|Hoàn thành lựa chọn|
|D08|[Tiến hóa](01-Gameplay/D08-Evolution.md)|17|Checkpoint cũ (17/50 trên GitHub)|
|D11|[Kinh tế](01-Gameplay/D11-Economy.md)|47|Đang thiết kế (47/50)|

## Quy ước trạng thái
- **Đã chốt:** lựa chọn của người dùng; lựa chọn mới nhất ưu tiên nếu thay đổi.
- **Diễn giải:** cụ thể hóa lựa chọn thành cơ chế gameplay, không thêm thông số chính thức.
- **Đề xuất triển khai/UI/kiểm thử:** cần xác nhận nếu bổ sung quy tắc; tên dữ liệu, thuật toán, điều kiện, con số và mockup không phải bản đã duyệt.
- **Chưa chốt:** giữ nguyên vấn đề mở, không tự chọn phương án.

Bản mở rộng dựa trên checkpoint đã lưu và các lượt D08.15–17 trong hội thoại hiện có. Không có bản chép nguyên văn đầy đủ D01–D07 để khôi phục từng mô phỏng gốc. Các mockup mới là bản tái dựng có nhãn, không tuyên bố sao chép chính xác. Chưa đối chiếu toàn bộ mã nguồn Unity/DB và chưa kiểm thử Android.

## Tiếp tục
Tiếp tục D11.48–50. Đồng bộ riêng những quyết định đã chốt ngoài GitHub: phần mở rộng D01, D08.18–50, D09–D10; không hiểu trạng thái checkpoint cũ là câu hỏi chưa trả lời trong hội thoại. Khi lưu checkpoint mới, cập nhật đặc tả, sổ quyết định, mockup liên quan và ghi chú thay đổi; không ghi đè lịch sử. Khi đủ 24 nhóm, rà soát chéo, hoàn thiện tài liệu kỹ thuật, cân bằng, roadmap, test/release criteria và bản Word/PDF theo yêu cầu. Không tự động triển khai code hoặc chạy build chỉ vì cập nhật tài liệu.
