# D08 — Tiến hóa của rồng

**Đặc tả gameplay đang xây dựng | 2026-12-04.** Nguồn: [checkpoint quyết định](../CHECKPOINT_2026-12-04.md), lựa chọn D08.15–17 và mô phỏng trong hội thoại mới nhất. Nội dung diễn giải từ quyết định đã chốt; các UI, mô hình dữ liệu, kiểm thử và chi tiết ghi là đề xuất chưa được duyệt riêng. Không phải bản chép nguyên văn hội thoại.

## 1. Mô hình tổng thể — D08.01 E
Tiến hóa là hệ thống độc lập với cấp độ và tuổi sinh học. Nó khai mở hình thái và năng lực qua chủng loài, bộ gen, huyết thống, nguyên tố, chuyên môn, quá trình phát triển và điều kiện đặc biệt. Không phải mọi rồng đi đến cùng hình thái mạnh nhất. Người chơi chọn nhánh tương thích, không tự động tiến hóa. Quy tắc mới D08.17 A loại bỏ việc tự động thay đổi kỹ năng do tiến hóa hình thái.

## 2. Cấp bậc và cây — D08.02 E, D08.03 E
Mỗi loài có nền và giới hạn tự nhiên; gen, độ hiếm, huyết thống, đột biến, tiềm năng có thể mở cấp/nhánh đặc biệt, nhưng không mọi cá thể đạt cùng giới hạn. Dùng cây nền chung theo loài và điều kiện mở từng nút theo cá thể thay vì lưu cây độc lập hoàn toàn cho mỗi con rồng. Nhánh chuyên môn, nguyên tố, di truyền, huyết thống, đột biến có thể kết hợp. Cây không mặc nhiên là tuyến tính. Tên E0 nguyên bản, E1 thức tỉnh, E2 cường hóa, E3 siêu việt, E4 thăng hoa, E5 siêu thoát, EX đặc biệt chỉ là minh họa, số bậc chưa duyệt.

~~~mermaid
flowchart TD
 M[Rồng Mộc - hình thái nền] --> C[Chiến đấu]
 M --> H[Sinh mệnh]
 M --> P[Hộ vệ]
 C --> C2[Mộc Chiến Long]
 H --> H2[Thánh Mộc Long]
 P --> P2[Đại Địa Long]
 C2 -. Điều kiện đặc biệt .-> X[Nhánh hiếm]
 H2 -. Điều kiện đặc biệt .-> X
 P2 -. Điều kiện đặc biệt .-> X
~~~
Tên, số nhánh và các cạnh chỉ minh họa, không xác lập cây thật.

## 3. Điều kiện và thời điểm — D08.04 E, D08.05 E
Mỗi nhánh có tập điều kiện liên quan: cấp độ, tuổi, gen, nguyên tố, huyết thống, kỹ năng đã học, nghiên cứu, tài nguyên, trạng thái sinh học và điều kiện đặc biệt. Không bắt buộc áp tất cả cho mỗi nhánh. Tiến hóa thông thường dễ tiếp cận hơn nhánh hiếm. Thời điểm mở theo loài, tuổi, gen và nhánh; cấp cao thường cần trưởng thành. Rồng non có thể có ngoại lệ, thiếu niên có nhánh tương thích; không chốt ma trận tuổi cụ thể. Trứng không được mặc nhiên tiến hóa. Đủ điều kiện không bắt buộc thực hiện ngay, có thể trì hoãn; người chơi xác nhận trước. Tiến hóa không bỏ qua giai đoạn sinh học.

UI đề xuất hiển thị điều kiện đã đạt/chưa đạt, lý do chưa mở, preview hình thái, chỉ số, chi phí, thời gian, xác suất và bảo hộ; không lộ gen chưa khám phá. Ví dụ yêu cầu Lv30, trưởng thành, tương thích Mộc 70%, kỹ năng cấp 5, nghiên cứu Tiến hóa II là số minh họa, không phải điều kiện đã chốt.

## 4. Thời gian và chi phí — D08.06 E, D08.07 E
Thời gian phụ thuộc cấp bậc, loài, gen, độ phức tạp hình thái, nguyên tố, nghiên cứu, điều kiện đặc biệt. Hiện trước xác nhận, tiếp tục theo timestamp máy chủ khi không đăng nhập. Chi phí tùy nhánh/loài/cấp/gen: vàng, thức ăn, tinh thể nguyên tố, vật phẩm đặc biệt; không bắt buộc kim cương. Không dùng kim cương để mặc nhiên bỏ mọi yêu cầu. Thời lượng từng bậc, chi phí và hiệu quả nghiên cứu chưa chốt. Cần chốt điều kiện dùng tăng tốc và rồng đang tiến hóa có được làm nhiệm vụ khác không.

## 5. Xác suất và bảo hộ — D08.08 E, D08.09 E
Tiến hóa thông thường thành công 100% theo nội dung phương án E gốc. Tiến hóa đặc biệt có xác suất theo gen/huyết thống/nguyên tố/tương thích/nghiên cứu/vật phẩm; hiện trước xác nhận. Không nhầm với sinh sản D07.24 luôn thành công. Khi thất bại bảo toàn cá thể, hình thái, cấp, EXP, genome, đột biến, huyết thống, năng lực, kỹ năng và thành quả; không chết, bệnh, thoái hóa hoặc mất bộ gen. Hoàn một phần/toàn bộ tài nguyên tùy nhánh, tích lũy bảo hộ để tránh thất bại vô hạn. Tỷ lệ nền, bước tăng, giới hạn lần thất bại, loại tài nguyên hoàn và phạm vi tích lũy chưa chốt.

Ví dụ minh họa: xác suất nền 40%, mỗi thất bại +10 điểm phần trăm, sau hai thất bại là 60%. Đây không phải tỷ lệ thật. Xem mô phỏng HTML trong phụ lục.

## 6. Đổi nhánh và hoàn nguyên — D08.10 E, D08.11 D
Chuyển giữa nhánh tương thích, giữ thành quả phát triển, có chi phí/thời gian/hồi phục/điều kiện riêng. Một số hình thái đặc biệt có thể không chuyển được. Không chuyển tự do trước mọi trận để khai thác lợi thế. Phương án hoàn nguyên E cũ đã bị thay bằng **D. Hoàn nguyên có điều kiện**: cần tài nguyên, vật phẩm, hồi phục; người chơi xác nhận, không tự do tức thời. Đề xuất bảo toàn danh tính, cấp, EXP, gen, huyết thống khi hoàn nguyên nhưng quy tắc cụ thể của D08.11 chưa duyệt. D08.16 bảo toàn cấp/EXP khi tiến hóa, trường hợp trần thấp hơn khi hoàn nguyên/chuyển nhánh vẫn cần chốt. Không tự động cho hoàn nguyên mọi hình thái đã mở khóa; chưa chốt hình thái nào hợp lệ, thời gian/giá/cooldown và độ hiếm khi hoàn nguyên.

## 7. Hình thái và kích thước — D08.12 E, D08.13 A
Biến đổi hình thái thích ứng loài, gen, nguyên tố, huyết thống, đột biến, nhánh. Cánh, sừng, vảy, đuôi, tỷ lệ cơ thể, màu sắc, hiệu ứng và chuyển động có thể thay đổi, giữ đặc điểm nhận diện cá thể. D08.13 chốt kích thước giữ nguyên, không tăng/giảm do tiến hóa; tăng trưởng sinh học vẫn độc lập. Không làm thay đổi sức chứa đảo chỉ vì tiến hóa. Mô hình phải phù hợp bố cục nhỏ gọn của Dravio; ưu tiên mô-đun, rig/animation/material dùng chung nếu tương thích, LOD, giới hạn hiệu ứng trên Android. Cần test silhouette/footprint; không coi hình vẽ trong hội thoại là model chính thức.

## 8. Độ hiếm — D08.14 E
Độ hiếm có thể xác định lại theo loài, gen, huyết thống, đột biến và hình thái tiến hóa; không tự tăng mỗi lần. Một rồng Common có thể tiến hóa nhiều lần mà vẫn Common. Tách độ hiếm, cấp, cấp tiến hóa và sức mạnh thực. Bảy bậc theo D05.03. Ví dụ Rare→Rare khi tiến hóa thường, Rare→Epic khi điều kiện đặc biệt, Epic→Legendary với huyết thống, Mythic→Mythic với chuyên môn chỉ minh họa. Ngưỡng nâng và quy tắc hoàn nguyên chưa chốt.

## 9. Chỉ số và vai trò — D08.15 E
Sau tiến hóa, tính lại năng lực theo nhánh/hình thái, gen, nguyên tố, huyết thống, đột biến và chuyên môn. Có thể đổi vai trò chính và thiên hướng phụ. Các nhánh chiến đấu, phòng thủ, sản xuất, hỗ trợ, khám phá có lợi thế/hạn chế khác nhau, không phải mọi nhánh cùng mạnh tất cả. Tuân thủ ngân sách tiềm năng tổng, không cộng dồn chỉ số khi đổi hoặc hoàn nguyên. Không thay cấp/EXP hoặc kích thước chỉ vì đổi chỉ số.

Ví dụ giả định từ mô phỏng hội thoại:
| Chỉ số | Trước | Chiến đấu | Phòng thủ | Sản xuất | Hỗ trợ | Khám phá | Cân bằng |
|---|---:|---:|---:|---:|---:|---:|---:|
| Tấn công |50|90|50|35|35|50|60|
| Phòng thủ |50|60|95|45|50|40|60|
| Sản xuất |50|35|40|95|45|35|60|
| Hỗ trợ |50|40|40|55|95|55|60|
| Khám phá |50|55|55|50|55|95|60|
| Tổng minh họa |250|280|280|280|280|275|300|

Các tổng minh họa không đồng nhất và không phải ngân sách đã duyệt; cần cân bằng trọng số/giới hạn trước triển khai. Không dùng chúng trực tiếp trong game. Mô phỏng radar tương tác tái dựng ở phụ lục.

## 10. Cấp độ và giới hạn — D08.16 E
Bảo toàn cấp độ hiện tại, EXP; tiến hóa không tự tăng cấp, người chơi tiếp tục huấn luyện để đạt giới hạn mới. Trần tùy chủng loài, gen, rarity, tiềm năng, huyết thống/đột biến và nhánh, không bắt buộc tăng sau mỗi lần; phải kiểm soát trần tổng. Ví dụ Lv35, trần 40, sau tiến hóa có thể giữ 40 hoặc mở 60/80/100, không phải trần thật. Điểm phát triển bảo tồn là định hướng đề xuất. Cần quyết định khi hoàn nguyên/chuyển nhánh có trần thấp hơn cấp hiện tại; không tự giảm cấp hoặc xóa EXP khi chưa chốt.

## 11. Kỹ năng — D08.17 A
**Giữ nguyên toàn bộ kỹ năng.** Tiến hóa không tự động thay thế, nâng cấp hoặc mở khóa kỹ năng. Bảo toàn kỹ năng đã học, cấp và kinh nghiệm kỹ năng. Phát triển kỹ năng do hệ thống kỹ năng riêng quản lý. Trong phạm vi câu hỏi kỹ năng, tiến hóa chỉ thay đổi hình thái và chỉ số; không hủy các quyết định riêng về độ hiếm, trần cấp, nguyên tố đang chờ. Các câu D05.41–46 từng có khả năng tiến hóa hình thái làm đổi kỹ năng phải rà soát theo lựa chọn mới này. D10 cần xác định độc lập điều kiện học/kích hoạt/hợp nhất và số ô, không lấy tiến hóa hình thái làm trigger tự động thay đổi kỹ năng.

## 12. Luồng thực hiện và bảo toàn dữ liệu — đề xuất kỹ thuật
~~~mermaid
flowchart TD
 A[Chọn nhánh] --> B[Preview điều kiện, chỉ số, giá, thời gian, xác suất]
 B --> C{Người chơi xác nhận?}
 C -->|Có| D[Máy chủ kiểm tra lại điều kiện]
 C -->|Không| A
 D --> E[Tiêu tài nguyên và tạo tiến trình]
 E --> F[Hoàn thành theo timestamp]
 F --> G{Thành công?}
 G -->|Có| H[Cập nhật hình thái / chỉ số / giới hạn theo quy tắc]
 G -->|Không| I[Giữ cá thể và tích lũy bảo hộ]
 H --> J[Unity cập nhật hình ảnh]
 I --> J
~~~
Máy chủ lưu dữ liệu nguồn và kết quả có thẩm quyền; dùng event/version công thức, job ID, trạng thái và giao dịch idempotent để không trừ tài nguyên hoặc tính kết quả lặp. Unity chỉ preview và hiển thị model, animation, timer. Dữ liệu logic: EvolutionTreeDefinition, EvolutionNodeRequirement, DragonEvolutionState, EvolutionJob, ProtectionProgress, EvolutionHistory. Không phải schema. Cần quyết định lúc khóa xác suất và chi phí, cancel/pause, cooldown và rồng được phép làm việc gì trong lúc tiến hóa.

## 13. Kiểm thử đề xuất
- Cùng loài khác gen có nhánh khả dụng khác nhau; không tự tiến hóa khi đủ điều kiện.
- Công khai điều kiện/chi phí/thời gian/xác suất, kiểm tra lại khi xác nhận.
- Tiến hóa thường 100%; đặc biệt thất bại không mất rồng/cấp/gen/kỹ năng và bảo hộ tăng đúng.
- Không gọi lại để reroll hoặc nhận trùng lợi ích.
- Đổi nhánh đúng tương thích; hoàn nguyên cần tài nguyên/vật phẩm/hồi phục, không tự do.
- Hình thái đổi nhưng kích thước không đổi; không tự nâng rarity mọi lần.
- Chỉ số tính lại theo nhánh, không cộng dồn; cấp và EXP bảo tồn; kỹ năng giữ nguyên.
- Reconnect khi đang tiến hóa, hoàn thành đúng một lần; Unity không tự quyết kết quả.
- Kiểm tra FPS và bố cục ở đảo đông rồng sau biến đổi hình thái.

## 14. Điểm tiếp tục — D08.18 (CHƯA CHỐT)
Ảnh hưởng của tiến hóa đến nguyên tố:
- A. Giữ nguyên nguyên tố (loại, số lượng, độ tương thích).
- B. Cường hóa nguyên tố hiện có.
- C. Mở khóa nguyên tố tiềm ẩn.
- D. Chuyển đổi nguyên tố theo nhánh.
- E. Nguyên tố tiến hóa thích ứng đa tầng: kết hợp cường hóa, kích hoạt nguyên tố tiềm ẩn và đổi nguyên tố chủ đạo theo gen/huyết thống/nhánh tương thích.
E chỉ là đề xuất, chưa chọn. Mô phỏng Mộc/Nước/Ánh sáng không phải luật. D08.17 A vẫn áp dụng cho kỹ năng dù chọn nguyên tố thế nào.

## Phụ lục — truy vết quyết định
| ID | Chọn | Nội dung đã ghi nhận |
|---|---|---|
|D08.01|E|Tiến hóa thích ứng thông minh đa tầng: loài/gen/huyết thống/nguyên tố/chuyên môn/phát triển/điều kiện đặc biệt; độc lập cấp độ và tuổi.|
|D08.02|E|Cấp bậc thích ứng: giới hạn theo loài/gen/hiếm/huyết thống/đột biến/tiềm năng, ngoại lệ đặc biệt, không cùng trần cho mọi rồng.|
|D08.03|E|Cây tiến hóa nền theo loài, nhánh chuyên môn/nguyên tố/gen/huyết thống/đột biến; dùng cấu trúc chung mở khóa theo cá thể.|
|D08.04|E|Điều kiện theo nhánh: cấp/tuổi/gen/nguyên tố/huyết thống/kỹ năng/nghiên cứu/tài nguyên/đặc biệt, không phải mọi nhánh đều cần tất cả, người chơi xác nhận.|
|D08.05|E|Thời điểm mở khóa thích ứng theo loài/tuổi/gen/nhánh, cấp cao thường cần trưởng thành; không ép tiến hóa, có thể trì hoãn; không bỏ giai đoạn sinh học.|
|D08.06|E|Thời gian thích ứng theo cấp/loài/gen/hình thái/nguyên tố/nghiên cứu/đặc biệt; báo trước và timestamp máy chủ.|
|D08.07|E|Chi phí thích ứng vàng/thức ăn/tinh thể/vật phẩm theo nhánh, không bắt buộc kim cương, công khai trước.|
|D08.08|E|Tiến hóa thường 100% (nội dung phương án E gốc); đặc biệt có xác suất theo gen/huyết thống/nghiên cứu/xúc tác, hiện trước.|
|D08.09|E|Bảo hộ khi thất bại: giữ cá thể/cấp/gen/năng lực/hình thái, hoàn tài nguyên theo nhánh, tích lũy bảo đảm, không thất bại vô hạn.|
|D08.10|E|Chuyển nhánh tương thích, bảo tồn thành quả, chi phí/thời gian/hồi phục/điều kiện riêng, có hình thái không chuyển được.|
|D08.11|D|Hoàn nguyên có điều kiện: tài nguyên/vật phẩm/thời gian hồi phục, xác nhận; thay thế E. Bảo tồn cấp/EXP/gen/huyết thống là đề xuất tiếp theo, chưa chốt chi tiết.|
|D08.12|E|Biến đổi hình thái thích ứng theo loài/gen/nguyên tố/huyết thống/đột biến/nhánh, giữ đặc điểm nhận diện, mô-đun/rig/animation dùng chung khi tương thích.|
|D08.13|A|Giữ nguyên kích thước khi tiến hóa; vẫn tăng trưởng theo tuổi, ngoại hình có thể đổi, không đổi sức chứa chỉ do tiến hóa.|
|D08.14|E|Độ hiếm tiến hóa thích ứng, có thể xác định lại theo loài/gen/huyết thống/đột biến/hình thái, không tự tăng mỗi lần, độc lập cấp/tiến hóa/sức mạnh.|
|D08.15|E|Chỉ số và vai trò tiến hóa thích ứng đa tầng, tính lại theo nhánh/gen/nguyên tố/huyết thống/đột biến/chuyên môn, trong ngân sách tiềm năng.|
|D08.16|E|Giới hạn cấp độ tiến hóa thích ứng đa tầng; giữ cấp/EXP, không tự tăng cấp, trần theo cá thể và nhánh, không bắt buộc tăng.|
|D08.17|A|Giữ nguyên toàn bộ kỹ năng; không tự động thay thế, nâng cấp, mở khóa; bảo toàn cấp và EXP kỹ năng, phát triển kỹ năng riêng.|
