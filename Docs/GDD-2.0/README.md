# Dravio — GDD 2.0: Bộ thiết kế gameplay

**Bản đang xây dựng, checkpoint 2026-12-05.** 547 quyết định đã đồng bộ GitHub (545 câu có số và 2 lựa chọn độc lập); 11/24 nhóm hoàn thành lựa chọn (D01–D11), D12 đến 47/50. Đây là đặc tả thiết kế, chưa phải bản phát hành cuối cùng.

## Đọc theo thứ tự
- [MASTER_GDD.md](MASTER_GDD.md): tầm nhìn, vòng lặp, giao diện, liên kết các hệ thống và tiêu chuẩn kỹ thuật.
- Đặc tả gameplay từng nhóm bên dưới: mục tiêu, cơ chế, luồng, ngoại lệ, dự liệu UI/kỹ thuật, kiểm thử, truy vết từng quyết định.
- [Cải tiến 2026-12-05](01-Gameplay/IMP-2026-12-05-Improvements.md): đặc tả chi tiết 11 cải tiến đã duyệt (luồng, bảng số đề xuất, UI, ngoại lệ, kiểm thử).
- [Nghiên cứu tham khảo 2026-12-05](Research/RESEARCH_2026-12-05.md): đối chiếu D01–D11 với số liệu ngành, game cùng thể loại, quy định pháp lý và tài liệu kỹ thuật.
- [Bảng số liệu gốc](Appendix/NUMBERS_BASELINE.md): chi phí, thời gian, sản lượng, ngưỡng bảo vệ dùng chung cho mọi tài liệu `*-Detail.md`, sinh từ [baseline.py](Simulations/Numbers/baseline.py).
- [DESIGN_DECISIONS.md](DESIGN_DECISIONS.md): sổ 547 mục và phương án, dùng truy vết, không thay thế đặc tả.
- [Phụ lục mô phỏng](Appendix/UI-Simulations.md): hình và HTML minh họa tương tác.
- [Checkpoint gốc](CHECKPOINT_2026-12-04.md): bản sao lịch sử 267 quyết định, giữ nguyên.

|Nhóm|Đặc tả|Đã chốt|Trạng thái|
|---|---|---:|---|
|D01|[Tài khoản và thủ lĩnh](01-Gameplay/D01-Account.md) · [chi tiết](01-Gameplay/D01-Account-Detail.md)|50 + 1|Hoàn thành lựa chọn|
|D02|[Tân thủ](01-Gameplay/D02-Tutorial.md) · [chi tiết](01-Gameplay/D02-Tutorial-Detail.md)|18|Hoàn thành lựa chọn|
|D03|[Hòn đảo](01-Gameplay/D03-Island.md) · [chi tiết](01-Gameplay/D03-Island-Detail.md)|30|Hoàn thành lựa chọn|
|D04|[Công trình](01-Gameplay/D04-Buildings.md) · [chi tiết](01-Gameplay/D04-Buildings-Detail.md)|50|Hoàn thành lựa chọn|
|D05|[Rồng](01-Gameplay/D05-Dragons.md) · [chi tiết](01-Gameplay/D05-Dragons-Detail.md)|50|Hoàn thành lựa chọn|
|D06|[Sinh học](01-Gameplay/D06-Biology.md) · [chi tiết](01-Gameplay/D06-Biology-Detail.md)|50|Hoàn thành lựa chọn|
|D07|[Di truyền](01-Gameplay/D07-Genetics.md) · [chi tiết](01-Gameplay/D07-Genetics-Detail.md)|50|Hoàn thành lựa chọn|
|D08|[Tiến hóa](01-Gameplay/D08-Evolution.md) · [chi tiết](01-Gameplay/D08-Evolution-Detail.md)|50|Hoàn thành lựa chọn|
|D09|[Nguyên tố](01-Gameplay/D09-Elements.md) · [chi tiết](01-Gameplay/D09-Elements-Detail.md)|50|Hoàn thành lựa chọn|
|D10|[Kỹ năng](01-Gameplay/D10-Skills.md) · [chi tiết](01-Gameplay/D10-Skills-Detail.md)|50|Hoàn thành lựa chọn|
|D11|[Kinh tế](01-Gameplay/D11-Economy.md) · [chi tiết](01-Gameplay/D11-Economy-Detail.md)|50|Hoàn thành lựa chọn|
|D12|[Nghiên cứu](01-Gameplay/D12-Research.md) · [chi tiết](01-Gameplay/D12-Research-Detail.md)|47|Đang thiết kế (47/50)|

## Quy ước trạng thái
- **Đã chốt:** lựa chọn của người dùng; lựa chọn mới nhất ưu tiên nếu thay đổi.
- **Diễn giải:** cụ thể hóa lựa chọn thành cơ chế gameplay, không thêm thông số chính thức.
- **Đề xuất triển khai/UI/kiểm thử:** cần xác nhận nếu bổ sung quy tắc; tên dữ liệu, thuật toán, điều kiện, con số và mockup không phải bản đã duyệt.
- **Chưa chốt:** giữ nguyên vấn đề mở, không tự chọn phương án.

Các đặc tả mở rộng D01/D08/D09/D10 được tái dựng từ tóm tắt quyết định hội thoại và checkpoint cũ; D11 từ hội thoại/tóm tắt. Không có bản chép nguyên văn đầy đủ mọi lượt và mọi mockup gốc. Các mô phỏng lịch sử có nhãn, không phải tài sản Unity cuối. Chưa đối chiếu toàn bộ Unity/DB, chưa kiểm thử Android.

## Tiếp tục
Tiếp tục D12.48–50, sau đó D13–D24. Không còn quyết định tồn đọng đến D12.47. Khi lưu checkpoint mới, cập nhật đặc tả, sổ quyết định, mockup liên quan và ghi chú thay đổi; không ghi đè lịch sử. Khi đủ 24 nhóm, rà soát chéo, hoàn thiện tài liệu kỹ thuật, cân bằng, roadmap, test/release criteria và bản Word/PDF theo yêu cầu. Không tự động triển khai code hoặc chạy build chỉ vì cập nhật tài liệu.
