# Dravio — GDD 2.0: Bộ thiết kế gameplay

**Baseline GDD 2.0 — 2026-12-05.** Hoàn thành phạm vi quyết định 24/24 nhóm: 1.150 mục (1.148 ID đánh số + 2 lựa chọn độc lập), gồm 517 quyết định trước đó và 633 quyết định mới được người dùng ủy quyền. Đây là thiết kế để triển khai và thử nghiệm, không phải game đã phát hành.

## Đọc theo thứ tự
- [MASTER_GDD.md](MASTER_GDD.md): tầm nhìn, vòng lặp, giao diện, liên kết các hệ thống và tiêu chuẩn kỹ thuật.
- Đặc tả gameplay từng nhóm bên dưới: mục tiêu, cơ chế, luồng, ngoại lệ, dự liệu UI/kỹ thuật, kiểm thử, truy vết từng quyết định.
- [Cải tiến 2026-12-05](01-Gameplay/IMP-2026-12-05-Improvements.md): đặc tả chi tiết 11 cải tiến đã duyệt (luồng, bảng số đề xuất, UI, ngoại lệ, kiểm thử).
- [Nghiên cứu tham khảo 2026-12-05](Research/RESEARCH_2026-12-05.md): đối chiếu D01–D11 với số liệu ngành, game cùng thể loại, quy định pháp lý và tài liệu kỹ thuật.
- [DESIGN_DECISIONS.md](DESIGN_DECISIONS.md): sổ 1.150 mục và phương án, dùng truy vết, không thay thế đặc tả.
- [Phụ lục mô phỏng](Appendix/UI-Simulations.md): hình và HTML minh họa tương tác.
- [Checkpoint gốc](CHECKPOINT_2026-12-04.md): bản sao lịch sử 267 quyết định, giữ nguyên.

|Nhóm|Đặc tả|Đã chốt|Trạng thái|
|---|---|---:|---|
|D01|[Tài khoản và thủ lĩnh](01-Gameplay/D01-Account.md)|50 + 1|Hoàn thành lựa chọn|
|D02|[Tân thủ](01-Gameplay/D02-Tutorial.md)|18|Hoàn thành lựa chọn|
|D03|[Hòn đảo](01-Gameplay/D03-Island.md)|30|Hoàn thành lựa chọn|
|D04|[Công trình](01-Gameplay/D04-Buildings.md)|50|Hoàn thành lựa chọn|
|D05|[Rồng](01-Gameplay/D05-Dragons.md)|50|Hoàn thành lựa chọn|
|D06|[Sinh học](01-Gameplay/D06-Biology.md)|50|Hoàn thành lựa chọn|
|D07|[Di truyền](01-Gameplay/D07-Genetics.md)|50|Hoàn thành lựa chọn|
|D08|[Tiến hóa](01-Gameplay/D08-Evolution.md)|50|Hoàn thành lựa chọn|
|D09|[Nguyên tố](01-Gameplay/D09-Elements.md)|50|Hoàn thành lựa chọn|
|D10|[Kỹ năng](01-Gameplay/D10-Skills.md)|50|Hoàn thành lựa chọn|
|D11|[Kinh tế](01-Gameplay/D11-Economy.md)|50|Hoàn thành lựa chọn|
|D12|[Nghiên cứu](01-Gameplay/D12-Research.md)|50|Hoàn thành (17 trực tiếp + 33 ủy quyền)|
|D13|[Chiến đấu](01-Gameplay/D13-Combat.md)|50|Hoàn thành theo ủy quyền|
|D14|[Phòng thủ](01-Gameplay/D14-Defense.md)|50|Hoàn thành theo ủy quyền|
|D15|[Bản đồ](01-Gameplay/D15-WorldMap.md)|50|Hoàn thành theo ủy quyền|
|D16|[Liên minh](01-Gameplay/D16-Alliance.md)|50|Hoàn thành theo ủy quyền|
|D17|[Giao thương](01-Gameplay/D17-Trade.md)|50|Hoàn thành theo ủy quyền|
|D18|[Island Skin](01-Gameplay/D18-IslandSkin.md)|50|Hoàn thành theo ủy quyền|
|D19|[Vật phẩm](01-Gameplay/D19-Items.md)|50|Hoàn thành theo ủy quyền|
|D20|[Tiến trình](01-Gameplay/D20-Progression.md)|50|Hoàn thành theo ủy quyền|
|D21|[Giao diện](01-Gameplay/D21-Interface.md)|50|Hoàn thành theo ủy quyền|
|D22|[Âm thanh](01-Gameplay/D22-Audio.md)|50|Hoàn thành theo ủy quyền|
|D23|[Máy chủ](01-Gameplay/D23-Server.md)|50|Hoàn thành theo ủy quyền|
|D24|[Cân bằng](01-Gameplay/D24-Balance.md)|50|Hoàn thành theo ủy quyền|

## Quy ước trạng thái
- **Đã chốt trực tiếp:** 517 mục trước đó; giữ nguyên sổ lịch sử. Lựa chọn người dùng mới nhất ưu tiên nếu thay đổi.
- **Ủy quyền:** 633 quyết định mới do trợ lý chọn theo yêu cầu làm toàn bộ từ dưới lên. Không giả định người dùng đã chọn từng phương án A–E. Số liệu baseline cần kiểm chứng bằng mô phỏng/playtest.
- **Diễn giải:** cụ thể hóa lựa chọn thành cơ chế gameplay, không thêm thông số chính thức.
- **Triển khai/UI/kiểm thử:** tên dữ liệu, thuật toán và mockup là đặc tả logic; đối chiếu repo hiện hành, đo và test trước áp dụng.
- **Còn cần kiểm chứng:** bảng giá/XP/giờ, nội dung chi tiết, art/audio, schema thực tế, hiệu năng và pháp lý theo khu vực. Không đánh đồng đủ ID với hoàn thành triển khai.

Các đặc tả mở rộng D01/D08/D09/D10 được tái dựng từ tóm tắt quyết định hội thoại và checkpoint cũ; D11 từ hội thoại/tóm tắt. Không có bản chép nguyên văn đầy đủ mọi lượt và mọi mockup gốc. Các mô phỏng lịch sử có nhãn, không phải tài sản Unity cuối. Chưa đối chiếu toàn bộ Unity/DB, chưa kiểm thử Android.

## Tiếp tục triển khai
Đi theo [roadmap P0–P4 và release gates](01-Gameplay/D24-Balance.md) từ dưới lên: kiểm toán repo/schema hiện hành → nền dữ liệu/phiên/ledger/job → vòng đảo/rồng → công nghệ/map/PvE → phòng thủ/xã hội → tối ưu, playtest và phát hành có kiểm soát. [D23](01-Gameplay/D23-Server.md) chứa schema logic/API contract, kiểm thử và mục tiêu tải. Không có thay đổi code/schema/backend/APK trong lần hoàn thiện GDD. Không tự động phát sinh chi phí hoặc bật PvP/market khi chưa đạt gate.
