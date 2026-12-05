# D12 — Nghiên cứu

**Đặc tả gameplay đang xây dựng | 2026-12-05 | 50/50 quyết định thiết kế (17 trực tiếp, 33 ủy quyền).** D12.01–10 giữ theo checkpoint trên main; D12.11–17 do người dùng chọn trực tiếp trong hội thoại. Các con số, tên nhánh và giao diện là đề xuất, chưa phải luật. Tham khảo: [Nghiên cứu tham khảo 2026-12-05 §9](../Research/RESEARCH_2026-12-05.md).

## 1. Mô hình nghiên cứu — D12.01 D
Nghiên cứu tổ chức thành **cây theo thời đại**, khớp kiến trúc theo thời đại của D04.01 và mốc nhà chính. Mỗi thời đại có các **nhánh theo nhóm**: kinh tế, rồng, chiến đấu, khám phá (bốn nhánh đã chốt tại D12.12). Người chơi thấy rõ "đang ở thời đại nào" và những gì sẽ mở ở thời đại sau.

- Thời đại mới mở theo cấp nhà chính; nghiên cứu trong thời đại không vượt mốc nhà chính.
- Trong một thời đại, người chơi tự chọn thứ tự nhánh (tự chủ); một số nút có tiên quyết trong cùng nhánh.
- Không reset cây, không nghiên cứu theo mùa.

~~~mermaid
flowchart LR
 subgraph T1[Thời đại 1]
  E1[Kinh tế] --> E2[...]
  R1[Rồng] --> R2[...]
 end
 subgraph T2[Thời đại 2]
  E3[Kinh tế] --> E4[...]
  R3[Rồng] --> R4[...]
  C3[Chiến đấu]
 end
 T1 -->|Nhà chính đạt mốc| T2
~~~
Tên nút và các cạnh chỉ minh họa; số thời đại chốt là 5 theo D12.11.

**D12.06 C đã chốt:** ưu tiên nút **mở khóa** (công trình chuyên biệt, slot, tính năng, hàng chờ) xen giữa các nút tăng chỉ số; tránh chuỗi dài +1%/+2% khó cảm nhận. Các nút tăng chỉ số tuân thủ trần và chống đếm trùng của D04.41, D09.42, D10.44.

## 2. Nơi nghiên cứu — D12.02 B
Một công trình **Học viện** duy nhất, đúng tinh thần D04.42 (không mỗi tính năng một tòa nhà). Học viện có cấp, không vượt cấp nhà chính (D04.10). Không có phòng nghiên cứu chuyên ngành riêng. Footprint, mốc mở khóa Học viện và hiệu ứng mỗi cấp chưa chốt.

## 3. Số nghiên cứu chạy cùng lúc — D12.03 D
Bắt đầu với **1 slot nghiên cứu**. **Slot thứ 2 mở bằng tiến trình** (đề xuất: Học viện đạt một cấp mốc), không bán bằng kim cương. Tối đa 2 slot. Hàng chờ nghiên cứu theo quy tắc chung D04.34–35 và D11.41–43 (đặt trước 100% khi xếp hàng, trừ khi bắt đầu, hủy trước khi bắt đầu giải phóng toàn bộ, sau khi bắt đầu hoàn 50%).

## 4. Chi phí nghiên cứu — D12.04 D
Chi phí theo nhóm để mọi tài nguyên cơ bản đều có chỗ dùng (đề xuất ánh xạ):

| Nhóm | Tài nguyên chính |
|---|---|
| Kinh tế | Gỗ, đá |
| Rồng | Thức ăn, vàng |
| Chiến đấu | Vàng, đá |
| Khám phá | Gỗ, thức ăn |
| Nút cao cấp | Thêm tinh thể |
| Nút hiếm | Thêm vật phẩm đặc biệt (từ khám phá, sự kiện, thành tựu) |

Không bắt buộc kim cương. Chi phí trừ khi bắt đầu (D11.41). Bảng giá cụ thể chốt ở D24.

## 5. Thời gian và tăng tốc — D12.05 C
Thời gian tăng theo thời đại và độ sâu nút. Tăng tốc bằng vật phẩm hoặc kim cương; **hoàn thành miễn phí khi thời gian còn lại dưới ngưỡng**, ngưỡng tăng theo cấp nhà chính, giống D04.28–29. Liên minh giúp giảm thời gian nghiên cứu để D16 quyết định. Đường cong thời gian tham khảo khuyến nghị §4 của báo cáo nghiên cứu: phút ở đầu game, giờ ở giữa, tối đa khoảng 1–2 ngày ở cuối.

## 6. Hiệu ứng nút — D12.06 C
Cây xen kẽ hai loại nút. **Nút mở khóa** mở công trình, slot, tính năng hoặc cấp mới, là cột mốc chính của mỗi nhánh. **Nút chỉ số** cộng % nhưng mỗi nút đủ lớn để cảm nhận (đề xuất ≥5%), không làm chuỗi +1%. Đề xuất mỗi nhánh trong một thời đại có ít nhất một nút mở khóa. Trần tổng chỉ số và quy tắc không cộng trùng với công trình/kỹ năng do D24 cân bằng.

## 7. Nghiên cứu và rồng — D12.07 C
Nhánh Rồng mở hoặc nâng các hệ đã nhắc trong D07/D08: phân tích gen (D07.41), slot ấp thêm (D07.47), điều kiện tiến hóa liên quan nghiên cứu (D08.04). Rồng không phải phân công vào Học viện và không tăng tốc nghiên cứu, nên không thêm việc phải quản lý.

## 8. Không có nút loại trừ — D12.08 A
Mọi nút đều mở được theo thời gian, không chọn một bỏ một. Sự lựa chọn hướng đi nằm ở chuyên môn công trình (D04.31) và nhánh tiến hóa (D08), tránh người chơi hối hận vì chọn sai.

## 9. Nâng cấp Học viện — D12.09 B
Nâng cấp Học viện không làm dừng nghiên cứu đang chạy; nghiên cứu tiếp tục theo chỉ số cấp cũ đến khi xong, giống luật công trình D04.26. Cấp mới chỉ áp cho nghiên cứu bắt đầu sau khi nâng xong.

## 10. Giao diện cây — D12.10 C
Tab theo thời đại; trong tab nhóm theo nhánh (kinh tế, rồng, chiến đấu, khám phá). Nút mở khóa có khung nổi bật. Chọn nút hiện chi phí, thời gian, hiệu ứng và tiên quyết còn thiếu (bấm để nhảy tới). Không gợi ý tự động hay đánh dấu "nên làm", nhất quán D10.47. Thiết kế cho màn ngang điện thoại.

## 11. Thời đại và nhánh — D12.11 B, D12.12 C
Chốt 5 thời đại, 4 nhánh mỗi thời đại; tổng 20 nhóm nội dung trong một cây chung. Mở thời đại theo nhà chính; không reset cây, không tự hoàn thành công nghệ, vẫn nghiên cứu được thời đại cũ nếu đáp ứng điều kiện. Tên và mốc đề xuất dưới đây tận dụng tiến trình đảo D03–D04, chưa là mốc nghiên cứu đã chốt.

| Thời đại (tên đề xuất) | Nhà chính (mốc đề xuất) | Đảo theo D03–D04 |
|---|---:|---:|
| I — Khởi nguyên | 1 | 32 × 32 |
| II — Khai phá | 5 | 40 × 40 |
| III — Phát triển | 10 | 48 × 48 |
| IV — Thịnh vượng | 18 | 56 × 56 |
| V — Đỉnh cao | 25 | 64 × 64 |

Bốn nhánh đã chốt: **Kinh tế, Rồng, Chiến đấu, Khám phá**. Phạm vi diễn giải: Kinh tế (sản xuất, xây dựng, lưu trữ, khai thác); Rồng (sinh học, di truyền, tiến hóa, điều kiện học kỹ năng); Chiến đấu (tấn công, phòng thủ, chiến thuật, bổ trợ nguyên tố); Khám phá (di chuyển, vận chuyển, thám hiểm). Danh sách công nghệ cụ thể chưa chốt. Không tăng cấp kỹ năng trực tiếp bằng nghiên cứu (D10.12), không bổ trợ nguyên tố phi chiến đấu (D09), không cấp sức mạnh riêng cho thủ lĩnh (D01), không chuyển đổi tài nguyên (D11). D12.07 C vẫn không phân công rồng vào Học viện. Học viện duy nhất, tối đa hai slot, slot thứ hai mở qua tiến trình, không bán.

## 12. Quy mô và cấp công nghệ — D12.13 E, D12.14 E
Không áp số lượng công nghệ cố định cho từng nhóm. Phân bổ theo nhu cầu thực tế, ưu tiên nút mở khóa có ý nghĩa xen kẽ nút chỉ số, tránh tạo nội dung chỉ để đủ số. Có thể bổ sung công nghệ qua phiên bản mà vẫn giữ năm thời đại và bốn nhánh hiện hành. Ví dụ phân bổ từ mô phỏng (không phải chỉ tiêu sản xuất):

| Thời đại | Kinh tế | Rồng | Chiến đấu | Khám phá | Tổng |
|---|---:|---:|---:|---:|---:|
| I | 4 | 3 | 3 | 2 | 12 |
| II | 5 | 5 | 4 | 3 | 17 |
| III | 6 | 7 | 6 | 5 | 24 |
| IV | 6 | 8 | 7 | 6 | 27 |
| V | 5 | 7 | 8 | 7 | 27 |
| Tổng | 26 | 30 | 28 | 23 | 107 |

Số cấp tùy chức năng/thời đại/giới hạn. Nút mở tính năng, công trình, slot thường một cấp; nút chỉ số có thể nhiều cấp (ví dụ 3–5, chưa chốt). Không lấy cấp nhà chính/Học viện làm cấp công nghệ, không tự tăng cấp công nghệ khi nâng Học viện. Đề xuất mỗi ID có bảng cấp, hiệu quả, giá và điều kiện tương ứng; người chơi lưu cấp hiện tại. Nâng từng cấp phải qua nghiên cứu theo quy tắc chi phí/thời gian; minh họa tức thời không phải gameplay thật.

## 13. Điều kiện và liên kết — D12.15 E, D12.16 E
Điều kiện cấu hình theo từng công nghệ/cấp: thời đại, nhà chính, Học viện, công nghệ tiền đề, cấp công trình liên quan, phát triển rồng, thành tựu, khám phá và điều kiện đặc biệt. Công nghệ cơ bản nên ít điều kiện; không bắt buộc đủ mọi nhóm. Chọn nút hiển thị điều kiện đạt/chưa đạt và liên kết đến tiền đề theo D12.10; không gợi ý tự động. Đủ điều kiện mở khóa không đồng nghĩa đủ chi phí hoặc slot.

Cho phép tiền đề cùng nhánh, khác nhánh, thời đại trước và nhiều tiền đề. Ví dụ giả định: công nghệ Khai thác nâng cao yêu cầu Kỹ thuật khai thác (Kinh tế), Chuyên môn lao động (Rồng), Kỹ thuật vận chuyển (Khám phá). Không tạo phụ thuộc vòng lặp hoặc yêu cầu hoàn thành toàn bộ nhánh không liên quan. Mọi nút có đường mở hợp lệ, không loại trừ vĩnh viễn D12.08. Đề xuất kiểm tra cả phụ thuộc chéo với điều kiện công trình/rồng và không đặt tiền đề không thể đạt do thứ tự mở thời đại.

~~~mermaid
flowchart LR
 A[Kỹ thuật khai thác] --> D[Khai thác nâng cao]
 B[Chuyên môn lao động] --> D
 C[Kỹ thuật vận chuyển] --> D
 D --> E[Kiểm tra chi phí và slot]
~~~
Sơ đồ chỉ là ví dụ, không chốt tên nút.

## 14. Tăng trưởng chi phí — D12.17 E
Chi phí theo cấu hình chung, phụ thuộc thời đại, cấp công nghệ, chức năng, giá trị mở khóa, lợi ích và cân bằng kinh tế. Giữ D12.04 về nhóm tài nguyên, thêm tinh thể cho nút cao cấp và vật phẩm đặc biệt cho nút hiếm khi phù hợp; không bắt buộc kim cương. Không tăng giá riêng vì tài khoản giàu, không AI định giá động. Chi phí và thời lượng là công cụ riêng; D12.18 về thời lượng cơ sở chưa chọn. Điều chỉnh bảng giá theo phiên bản; chính sách job đang chạy/đặt trước khi đổi cấu hình chưa chốt. D12.05 tăng tốc và ngưỡng miễn phí giữ nguyên; D11.41–43 và mục 3 về đặt trước/thanh toán/hủy giữ nguyên.

Ví dụ minh họa mô phỏng nhánh Kinh tế: gỗ = làm tròn(5.000 × 1,8^(thời đại−1) × 1,5^(cấp đích−1) × hệ số loại), hệ số loại 1 cho chỉ số hoặc 1,5 cho mở khóa; đá = 80% gỗ; tinh thể = 5% gỗ ở thời đại III trở lên. Tất cả hệ số, ánh xạ tài nguyên và mốc tinh thể chỉ là ví dụ, không đưa vào cân bằng thật. Giá chính thức D24.

## 15. Dữ liệu, UI và kiểm thử bổ sung — đề xuất
Một danh mục chung, không sao chép cây cho từng tài khoản. Mỗi công nghệ có ID, era_id, branch_id, cấp tối đa, điều kiện, tiền đề và bảng hiệu quả/giá theo cấp/phiên bản. Trạng thái người chơi lưu cấp hiện tại, job và hàng chờ; suy ra thời đại từ cấp nhà chính khi phù hợp. Dùng bộ kiểm tra điều kiện chung, đánh giá lại khi dữ liệu liên quan đổi hoặc khi yêu cầu; đồ thị phụ thuộc có hướng không chu trình (DAG) kiểm tra lúc phát hành cấu hình; không quét toàn cây mỗi giây. Tính trước bảng giá; server kiểm tra phiên/quyền/điều kiện/slot/số dư và giao dịch nguyên tử. Không tạo backend riêng cho 20 nhóm. UI tab 5 thời đại và 4 nhánh, hiển thị rõ cấp công nghệ, yêu cầu còn thiếu, giá, thời gian, hiệu ứng; giữ nguyên không gợi ý tự động.

Kiểm thử bổ sung:
- 5 thời đại, 4 nhánh; mở thời đại không hoàn thành nút hoặc mất tiến trình cũ.
- Số nút/cấp có thể khác theo nhóm và chức năng; nâng Học viện không nâng công nghệ.
- Điều kiện đa nhóm chỉ yêu cầu theo cấu hình; kiểm tra lại lúc bắt đầu; đủ điều kiện vẫn kiểm tra slot/chi phí.
- Phụ thuộc chéo nhánh/thời đại hợp lệ; cấu hình vòng lặp hoặc không có đường mở phải bị phát hiện trước phát hành.
- Cùng công nghệ/cấp/phiên bản có giá như nhau cho mọi tài khoản hợp lệ; không bắt buộc kim cương; retry không khấu trừ hai lần.
- Không hồi quy D12.03, .05, .07–10 và các giới hạn gameplay D01/D09/D10/D11.
Chưa kiểm thử thực tế Unity/backend.

## 16. Kiểm thử đề xuất (D12.01–10)
- Nút ở thời đại chưa mở không bắt đầu được, kèm lý do.
- Slot thứ 2 chỉ mở bằng tiến trình; không có API mua slot.
- Đặt trước, hủy trước/sau bắt đầu trả đúng quy tắc D11.
- Ngưỡng miễn phí áp đúng theo cấp nhà chính; retry không trừ hai lần.
- Nút tăng chỉ số không vượt trần tổng, không cộng trùng với công trình/kỹ năng.
- Nâng Học viện khi đang nghiên cứu: nghiên cứu không dừng, dùng chỉ số cấp cũ.
- Không tồn tại cặp nút loại trừ; mọi nút đều có đường mở.

## 17. Thiết kế bottom-up — D12.18–50 (quyết định được ủy quyền)
Người dùng giao toàn bộ quyền quyết định phần còn lại, 2026-12-05. Giữ D12.01–17 nguyên văn; thông số mới là baseline thiết kế để triển khai thử, không phải kết quả cân bằng đo được.

Luồng: chọn cấp đích → kiểm tra điều kiện/cost/slot → đặt trước hoặc trừ khi bắt đầu → job active với end_at → hoàn thành nguyên tử → cấp công nghệ và effect version → job tiếp theo. Khi mạng mất, server vẫn xử lý thời điểm hiệu lực; sau đăng nhập lấy delta. Khi loot làm mất tiền chờ, không đụng job active đã trả.

### TECH-CATALOG — danh mục khởi điểm
Mỗi ô chứa các nút khác nhau (U = mở khóa, S = chỉ số); ID dạng `era-branch-slug`. Nút S mặc định 3 cấp, mỗi cấp +5% chỉ số có trần D24; nút U 1 cấp. Ngoại lệ/cấp yêu cầu riêng cấu hình; U không cấp lại tính năng đã mở bởi D01–11. Không khóa vòng lặp tân thủ. Công nghệ từng thời đại kế thừa tiền đề liên quan, không yêu cầu toàn bộ nhánh.

| Thời đại | Kinh tế | Rồng | Chiến đấu | Khám phá |
|---|---|---|---|---|
| I | Canh tác S, khai khoáng vàng S, kỹ thuật xây S, bảo quản S | Dinh dưỡng S, phân tích gen cơ bản U, hồi năng lượng S | Tấn công S, phòng thủ S, hồi HP sau trận S | Thăm dò địa hình S, sức tải S |
| II | Sản lượng gỗ/đá S, hàng chờ xây thêm U | Slot ấp thứ hai U, phân tích phả hệ nâng cao U | Kháng chiến đấu S, công trình hỗ trợ phòng thủ U | Tốc độ hành trình S, tiếp cận di tích II U |
| III | Tinh thể S, hàng chờ nghiên cứu thêm U, ngưỡng bảo vệ S | Phân tích tiềm năng U, hàng chờ tiến hóa thêm U, hiệu quả chăm sóc S | Hộ vệ S, gia cố công trình S | Khai thác nâng cao S (tiền đề sức tải + khai khoáng + dinh dưỡng), di tích III U |
| IV | Hiệu suất công trình S, sức chứa đệm S | Dự báo gen nâng cao U, slot ấp thứ ba U | Xuyên kháng S, phối hợp phòng thủ S | Sức tải nâng cao S, di tích IV U |
| V | Tối ưu sản xuất S, bảo vệ tinh thể S | Phân tích di truyền hoàn chỉnh U, hàng chờ tiến hóa thêm U | Khống chế kháng hiệu ứng S, hỗ trợ chiến đấu S | Thám hiểm cao cấp U, vận chuyển cao cấp S |

Chỉ số sản xuất/kho/chiến đấu là modifier thống nhất, không nhân chồng cùng mục tiêu. Không thêm nguyên tố phi chiến đấu, không đổi trần cấp kỹ năng, không thay điều kiện tự nhiên của gen. Các mở khóa D07.41/47 và D08.33 là chức năng mở rộng đã được phép; không biến phân tích gen thành sửa gen. Khung giá thử nghiệm D24 dùng bảng theo thời đại, giá từng cấp chuẩn hóa theo nguồn cung, không dùng công thức ví dụ cũ làm giá thật. Slot chờ cơ sở 2, mở thêm 2 ở công nghệ III; dòng D12.28 “I/III” hiểu là cơ sở I và mở rộng III.

### Kiểm thử bắt buộc bổ sung
- Job hoàn thành trong lúc logout; retry/đồng thời không cấp hai lần; hai slot không chạy cùng công nghệ.
- Đổi version giữa job active không kéo dài; job chờ không trừ giá mới khi chưa đồng ý.
- 100% đặt trước vẫn chịu loot; blocked skip đúng quyền; hủy đúng 50%/giải phóng.
- Công nghệ U cấp đúng một lần; S cộng đúng cap; thời đại V không khóa vòng lặp ở nhà chính 25.
- Học viện nâng cấp không ngắt job, rồng không bị gán làm việc; khóa vùng không tạo tiền đề chết.
- Danh mục khởi điểm là phạm vi thiết kế, chưa đo giá/giờ/hiệu quả qua chơi thử.

## 18. Truy vết
|ID|Chọn|Nội dung|
|---|---|---|
|D12.01|D|Cây nghiên cứu theo thời đại, mỗi thời đại có nhánh theo nhóm (kinh tế, rồng, chiến đấu, khám phá); mở thời đại theo nhà chính.|
|D12.02|B|Một Học viện duy nhất; không phòng nghiên cứu chuyên ngành riêng.|
|D12.03|D|Một slot nghiên cứu, mở slot thứ hai bằng tiến trình; không bán slot.|
|D12.04|D|Chi phí theo nhóm tài nguyên, thêm tinh thể cho nút cao cấp và vật phẩm đặc biệt cho nút hiếm; không bắt buộc kim cương.|
|D12.05|C|Tăng tốc bằng vật phẩm/kim cương, miễn phí khi thời gian còn lại dưới ngưỡng theo nhà chính; liên minh giúp để D16.|
|D12.06|C|Xen kẽ nút mở khóa (công trình, slot, tính năng) và nút cộng chỉ số; ưu tiên nút mở khóa, tránh chuỗi +% nhỏ.|
|D12.07|C|Nghiên cứu mở/nâng hệ rồng (phân tích gen D07.41, slot ấp D07.47, điều kiện tiến hóa D08.04); rồng không trực tiếp làm việc nghiên cứu.|
|D12.08|A|Không có nút loại trừ; mọi nút đều mở được dần.|
|D12.09|B|Nâng cấp Học viện không dừng nghiên cứu đang chạy; nghiên cứu theo cấp cũ đến khi xong (giống D04.26).|
|D12.10|C|Giao diện tab theo thời đại, nhóm theo nhánh, đánh dấu rõ nút mở khóa và tiên quyết còn thiếu; không gợi ý tự động (D10.47).|
|D12.11|B|Năm thời đại công nghệ; mở theo tiến trình nhà chính; tiếp tục nghiên cứu thời đại cũ, không reset. Tên và mốc mở cụ thể chưa chốt.|
|D12.12|C|Bốn nhánh trong mỗi thời đại: kinh tế, rồng, chiến đấu, khám phá.|
|D12.13|E|Số lượng công nghệ thích ứng theo nội dung, nhu cầu mở khóa, đặc điểm nhánh và thời đại; không ép các nhóm bằng nhau.|
|D12.14|E|Số cấp công nghệ theo chức năng, thời đại và giới hạn; nút mở khóa thường một cấp, nút chỉ số có thể nhiều cấp; độc lập cấp Học viện/nhà chính.|
|D12.15|E|Điều kiện thích ứng theo công nghệ: nhà chính, Học viện, thời đại, tiền đề, công trình liên quan, rồng, thành tựu, khám phá và điều kiện đặc biệt; không bắt buộc mọi nhóm, không khóa vĩnh viễn.|
|D12.16|E|Liên kết tiền đề thích ứng cùng nhánh, khác nhánh, khác thời đại, nhiều tiền đề; không phụ thuộc vòng lặp, mọi công nghệ có đường mở hợp lệ.|
|D12.17|E|Chi phí thích ứng theo thời đại, cấp, chức năng, giá trị mở khóa/hiệu quả và cân bằng kinh tế; cấu hình chung theo phiên bản, không định giá theo tài sản cá nhân; giữ D12.04 không bắt buộc kim cương.|
|D12.18|Ủy quyền|Thời lượng cơ sở thích ứng theo thời đại, cấp đích, độ sâu và giá trị; khung I 1–30 phút, II 30 phút–2 giờ, III 2–8 giờ, IV 8–24 giờ, V 12–48 giờ là baseline thử nghiệm D24.|
|D12.19|Ủy quyền|Năm thời đại Khởi nguyên, Khai phá, Phát triển, Thịnh vượng, Đỉnh cao mở theo nhà chính 1/5/10/18/25; tên hiển thị có thể bản địa hóa.|
|D12.20|Ủy quyền|Học viện mở ở nhà chính 3, footprint 3×3 cố định, công nghệ thời đại I chỉ chạy khi có Học viện.|
|D12.21|Ủy quyền|Slot thứ hai mở vĩnh viễn ở Học viện cấp 10; không cấp qua tiền, tối đa hai job đang chạy.|
|D12.22|Ủy quyền|Mỗi cấp Học viện mở điều kiện theo cấu hình; không cộng tốc độ tự động mỗi cấp để tránh tăng kép; D12.09 giữ nguyên.|
|D12.23|Ủy quyền|Một cấp công nghệ có thời gian và giá riêng; nâng tuần tự, không bỏ cấp và không hoàn thành tự động khi lên thời đại.|
|D12.24|Ủy quyền|Nghiên cứu thành công 100% khi đủ điều kiện và hết thời gian; không RNG, không thất bại do rời game.|
|D12.25|Ủy quyền|Nghiên cứu chạy trong lúc không đăng nhập dựa giờ máy chủ, không cần Unity mở.|
|D12.26|Ủy quyền|Mỗi công nghệ chỉ có một job đang chạy hoặc một lần xuất hiện trong hàng chờ tại cùng cấp đích; cấp tiếp theo chỉ chạy sau tiền đề.|
|D12.27|Ủy quyền|Hàng chờ nghiên cứu riêng với xây và tiến hóa, dùng chung job engine; sức chứa 2 chờ, mở thành 4 qua công nghệ I/III theo danh mục.|
|D12.28|Ủy quyền|Xếp hàng khi đủ toàn bộ chi phí và điều kiện hiện tại hoặc tiền đề đã xếp trước; đặt trước 100%, hiển thị điều kiện còn thiếu.|
|D12.29|Ủy quyền|Khi slot rảnh, tự khởi động job đã được người chơi ủy quyền; kiểm tra tiền đề, số dư, slot và trạng thái phiên bản nguyên tử.|
|D12.30|Ủy quyền|Người chơi kéo thứ tự job chờ; không cắt ngang job đang chạy, không tạo phụ thuộc nghịch thứ tự.|
|D12.31|Ủy quyền|Thiếu tiền đặt trước do cướp thì giữ trạng thái blocked, không âm; cho job hợp lệ khác chạy trước, tự bù chỉ nếu đã được phép theo D11.|
|D12.32|Ủy quyền|Hủy job chờ trả quyền sử dụng phần đặt trước còn lại; hủy job đã chạy hoàn 50% chi phí theo quy tắc D04/D12 đã lưu, không hoàn thời gian tăng tốc.|
|D12.33|Ủy quyền|Tăng tốc từng job bằng vật phẩm phù hợp hoặc kim cương có xác nhận; không vượt thời gian còn lại, không tự tiêu kim cương.|
|D12.34|Ủy quyền|Hoàn thành miễn phí khi dưới ngưỡng D04.29, baseline phút 1/3/5/10/15 theo thời đại; server xét thời gian còn lại.|
|D12.35|Ủy quyền|Hỗ trợ liên minh áp D16, chỉ job hoạt động, giới hạn theo job; không cộng trùng với vật phẩm tăng tốc.|
|D12.36|Ủy quyền|Chi phí và thời lượng snapshot lúc bắt đầu; job chờ giữ báo giá phiên bản đã đặt trước nếu còn tương thích, nếu cần đổi phải xác nhận lại.|
|D12.37|Ủy quyền|Hoàn thành tự ghi cấp và hiệu ứng đúng một lần, không cần bấm nhận; slot giải phóng cùng giao dịch và đánh giá job chờ.|
|D12.38|Ủy quyền|Hiệu ứng kinh tế áp từ thời điểm hoàn thành; quyết toán đoạn thời gian cũ trước khi đổi tốc độ.|
|D12.39|Ủy quyền|Hiệu ứng chiến đấu áp cho snapshot trận mới, không thay giữa trận; nghiên cứu không nâng kỹ năng trực tiếp.|
|D12.40|Ủy quyền|Hiệu ứng di truyền/tiến hóa chỉ mở điều kiện hoặc điều chỉnh ngân sách hợp lệ, không sửa genome, không bỏ xác suất đã chốt.|
|D12.41|Ủy quyền|Hiệu ứng mở khóa có khóa sở hữu vĩnh viễn; cấu hình mới không thu hồi tài sản hợp lệ.|
|D12.42|Ủy quyền|Cộng chỉ số cùng nhóm dạng cộng có trần D24, không nhân nhiều lớp một hiệu ứng; chỉ số tổng hợp dùng chung D09/D10.|
|D12.43|Ủy quyền|Nút nghiên cứu không yêu cầu tính năng bị tắt theo vùng để mở lõi; có tuyến tương đương không mất tiến trình.|
|D12.44|Ủy quyền|Công nghệ không bán trực tiếp bằng tiền; F2P có đủ nguồn tài nguyên và vật phẩm đặc biệt.|
|D12.45|Ủy quyền|Giao diện giữ 5 tab thời đại, 4 nhánh; tìm theo tên, hiện cấp/cap, tiền đề và trước-sau; không gợi ý tự động.|
|D12.46|Ủy quyền|Hàng chờ và slot hiển thị thời gian hiện tại, lý do chặn, chi phí đặt trước; không dự báo kinh tế.|
|D12.47|Ủy quyền|Không thêm lịch sử nghiên cứu dài; hiện cấp hiện tại, job chờ/chạy và log máy chủ khi cần truy vết.|
|D12.48|Ủy quyền|Thông báo hoàn thành gom nhóm trong inbox nếu bật; không tạo push riêng mặc định, không lặp mỗi job.|
|D12.49|Ủy quyền|Danh mục bất biến theo phiên bản, DAG kiểm tra trước phát hành, server dùng chung condition/effect/job; client chỉ countdown và hiển thị.|
|D12.50|Ủy quyền|Danh mục khởi điểm theo bảng TECH-CATALOG bên dưới; chỉ triển khai lần lượt theo phụ thuộc, không ép 107 nút; cân bằng D24 phải qua thử nghiệm.|
