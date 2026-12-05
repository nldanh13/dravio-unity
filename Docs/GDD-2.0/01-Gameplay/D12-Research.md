# D12 — Nghiên cứu

**Đặc tả gameplay đang xây dựng | 2026-12-05 | 45/50 đã chốt.** D12.01–45 do người dùng chốt theo đề xuất trong thread. Các con số, tên nhánh và giao diện là đề xuất, chưa phải luật. Tham khảo: [Nghiên cứu tham khảo 2026-12-05 §9](../Research/RESEARCH_2026-12-05.md).

## 1. Mô hình nghiên cứu — D12.01 D
Nghiên cứu tổ chức thành **cây theo thời đại**, khớp kiến trúc theo thời đại của D04.01 và mốc nhà chính. Mỗi thời đại có các **nhánh theo nhóm**: kinh tế, rồng, chiến đấu, khám phá (danh sách nhóm là đề xuất). Người chơi thấy rõ "đang ở thời đại nào" và những gì sẽ mở ở thời đại sau.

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
Tên nút và số thời đại chỉ minh họa.

**Đề xuất từ nghiên cứu tham khảo (chưa chốt):** ưu tiên nút **mở khóa** (công trình chuyên biệt, slot, tính năng, hàng chờ) xen giữa các nút tăng chỉ số; tránh chuỗi dài +1%/+2% khó cảm nhận. Các nút tăng chỉ số tuân thủ trần và chống đếm trùng của D04.41, D09.42, D10.44.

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

## 11. Thời đại, nhánh và số nút — D12.11 B, D12.12 C, D12.13 D
- **5 thời đại**, mỗi thời đại gắn một dải cấp nhà chính. Mốc cấp cụ thể chốt ở D20/D24. Thời đại mới có thể thêm qua cập nhật mà không đổi cấu trúc.
- **5 nhánh chính thức**: Kinh tế, Rồng, Khám phá, Chiến đấu, Phòng thủ. Kinh tế và Rồng có từ thời đại 1; Khám phá, Chiến đấu và Phòng thủ xuất hiện khi tính năng tương ứng (D15, D13, D14) mở. Nhánh chưa mở không hiện trong cây, để người mới không bị ngợp. Danh sách này thay danh sách "kinh tế, rồng, chiến đấu, khám phá" minh họa ở §1.
- **Số nút tăng dần**: khoảng 8 ở thời đại 1, tăng đến khoảng 20–25 ở thời đại 5. Mỗi nhánh mỗi thời đại có ít nhất một nút mở khóa (D12.06).

## 12. Nút có điều kiện đặc biệt — D12.14 D
Chỉ **nút hiếm** có điều kiện ngoài tài nguyên: sở hữu rồng thuộc hệ hoặc cấp tiến hóa nhất định (D08), hoặc hoàn thành thành tích/nhiệm vụ. Điều kiện luôn hiện rõ trên nút, kèm tiến độ. Nút trên đường chính không bao giờ yêu cầu điều kiện đặc biệt. Điều kiện không đòi rồng hiếm chỉ có từ mua bằng tiền (nhất quán GEN-REGION-COMPLIANCE và quy tắc không trả tiền để mạnh hơn).

## 13. Nghiên cứu và thợ xây — D12.15 B
Nghiên cứu **độc lập hoàn toàn** với thợ xây và hàng chờ xây: Học viện có slot riêng (D12.03), bắt đầu nghiên cứu không chiếm thợ, nâng Học viện thì vẫn dùng thợ như mọi công trình (D12.09). Nghiên cứu có thể mở thêm sức chứa hàng chờ xây theo D04.34.

## 14. Hàng chờ và slot thứ 2 — D12.16 B, D12.17 C
- Mỗi slot nghiên cứu cho **đặt trước 1 nút**. Tài nguyên được giữ chỗ khi đặt, trừ khi nút bắt đầu; hủy trước khi bắt đầu giải phóng toàn bộ, sau khi bắt đầu hoàn 50%, giống D04.35. Nút đặt trước tự bắt đầu khi nút hiện tại xong, kể cả khi người chơi offline (máy chủ xử lý).
- **Slot thứ 2** là một nút mở khóa trong nhánh Kinh tế ở thời đại 3 (cụ thể hóa D12.03). Không bán slot.

## 15. Thưởng hoàn thành thời đại — D12.18 B
Nghiên cứu hết mọi nút của một thời đại nhận **một món trang trí đảo hoặc danh hiệu** riêng của thời đại đó, không có tác dụng sức mạnh (D04.41: ngoại hình không sức mạnh). Không bắt buộc hoàn thành để lên thời đại sau.

## 16. Bắt kịp thời đại cũ — D12.19 B
Khi người chơi đã ở thời đại cao hơn, nút của thời đại thấp hơn **giảm thời gian nghiên cứu** (đề xuất 50%, chốt ở D24). Chi phí tài nguyên giữ nguyên. Giảm này áp trước ngưỡng miễn phí D12.05.

## 17. Thông báo — D12.20 B
Nghiên cứu xong có **thông báo đẩy, mặc định tắt**; người chơi tự bật trong cài đặt. Trong game luôn có chấm đỏ trên Học viện. Không tính vào giới hạn 1 thông báo/ngày của D11.49 vì do người chơi chủ động bật.

## 18. Nội dung từng nhánh — D12.21–24
|Nhánh|Nút mở khóa|Nút chỉ số|Có từ|
|---|---|---|---|
|Kinh tế (D12.21 C)|Chuyên môn công trình D04.31, sức chứa hàng chờ xây D04.34, slot nghiên cứu 2 (thời đại 3)|Sản lượng, sức chứa kho|Thời đại 1|
|Rồng (D12.22 B)|Phân tích gen D07.41, slot ấp D07.47, điều kiện tiến hóa D08.04|Tốc độ ấp, hồi năng lượng|Thời đại 1|
|Khám phá (D12.23 B)|Vùng bản đồ, loại nguồn mới (chi tiết D15)|Sức tải, tốc độ khai thác D11.31–32|Khi khai thác/bản đồ mở|
|Chiến đấu (D12.24 B)|Mỗi thời đại 1 khả năng mới (ví dụ đội hình)|Chỉ số chiến đấu có trần|Khi D13 mở|
|Phòng thủ (D12.24 B)|Mỗi thời đại 1 khả năng mới (ví dụ loại phòng thủ)|Chỉ số phòng thủ có trần|Khi D14 mở|

Chỉ số chiến đấu của rồng chỉ nằm ở nhánh Chiến đấu, không ở nhánh Rồng. Khám phá không tăng số chuyến khai thác đồng thời (giữ trần 5 của D11.30). Nội dung chi tiết Chiến đấu/Phòng thủ chốt ở D13/D14.

## 19. Trần chỉ số — D12.25 B
Mỗi loại chỉ số có **trần riêng** cho phần đến từ nghiên cứu (ví dụ sản lượng tối đa +50%; số cụ thể ở D24). Các nút cùng loại **cộng dồn**, không nhân với nhau. Phần nghiên cứu cộng với công trình/kỹ năng theo quy tắc không đếm trùng D04.41, D09.42, D10.44. Màn hình nút hiện "đang có X% / trần Y%".

## 20. Người mới và liên minh — D12.26 B, D12.27 B
- Chuỗi "Hành trình đầu tiên" có một bước **nghiên cứu nút đầu tiên**: miễn phí, xong ngay, dạy cách mở cây và đọc nút trong một bước.
- **Công nghệ liên minh là cây riêng** của liên minh (chi tiết D16). Cây cá nhân không có nút nào yêu cầu liên minh, nên khi mô-đun liên minh bị tắt theo khu vực (GEN-REGION-COMPLIANCE) người chơi vẫn nghiên cứu trọn vẹn.

## 21. Áp hiệu ứng và lịch sử — D12.28 B, D12.29 B
- Khi nút xong: chỉ số liên tục (sản lượng, sức chứa, hồi năng lượng) **áp ngay**; việc đã bắt đầu (xây, ấp, chuyến khai thác) **giữ chỉ số lúc bắt đầu**, giống D12.09.
- Lịch sử chỉ là trạng thái "đã xong" trên cây; không nhật ký riêng, nhất quán D11.48.

## 22. Kiến trúc máy chủ — D12.30 A
Máy chủ lưu mỗi slot: nút đang chạy, thời điểm bắt đầu, thời điểm kết thúc, nút đặt trước. Khi người chơi mở game hoặc gửi lệnh, máy chủ **tính lười**: nút nào đã đến giờ thì đánh dấu xong, áp hiệu ứng tại thời điểm kết thúc, rồi bắt đầu nút đặt trước từ đúng thời điểm đó. Không cần tác vụ quét định kỳ, phù hợp gói miễn phí (D11.50). Mọi lệnh có khóa chống gửi lặp để không trừ tài nguyên hai lần.

## 23. Cấp Học viện — D12.31 C
Mở thời đại mới cần **cả mốc nhà chính và cấp Học viện** tương ứng (mốc cụ thể D20/D24). Mỗi cấp Học viện giảm nhẹ thời gian nghiên cứu (đề xuất 2–3% mỗi cấp, có trần theo D12.25). Học viện không vượt cấp nhà chính.

## 24. Nghiên cứu và chiến đấu — D12.32 B, D12.33 C
- Chiến đấu **không bao giờ** làm dừng, chậm hay mất tiến độ nghiên cứu, kể cả khi Học viện bị phá (phần công trình bị phá do D14 quyết).
- Tài nguyên **giữ chỗ** cho nút đặt trước vẫn nằm trong kho và tính vào phần có thể bị cướp theo D11. Nếu bị cướp làm thiếu, nút đặt trước **chờ** đến khi đủ rồi tự bắt đầu; không tự hủy. Tài nguyên của nút **đang chạy** đã trừ nên không bị cướp. Quy tắc này chặn mánh đặt trước để giấu tài nguyên rồi hủy sau trận.

## 25. Sự kiện và hiển thị — D12.34 B, D12.35 B
- **Sự kiện định kỳ** giảm thời gian nghiên cứu (ví dụ −20% cuối tuần); không giảm giá kim cương hay vật phẩm tăng tốc. Lịch sự kiện chốt ở D20. Giảm của sự kiện cộng dồn với D12.19, D12.31 trong trần chung về thời gian.
- Người khác chỉ thấy **huy hiệu thời đại** trên hồ sơ; không thấy chi tiết cây hay chỉ số từ nghiên cứu.

## 26. Tăng tốc và vật phẩm — D12.36 B, D12.37 B
- Nghiên cứu dùng **chung vật phẩm tăng tốc** với xây dựng (D04.28); người chơi tự chọn dùng cho việc nào.
- **Tinh thể** và **vật phẩm đặc biệt** của D12.04 có từ khai thác, nhiệm vụ và sự kiện. Cửa hàng bán được nhưng **giới hạn mỗi ngày** (số cụ thể D24), giống sách kỹ năng ở bản cải tiến 2026-12-05. Người chơi miễn phí vẫn đi hết cây.

## 27. Thời gian, nút ẩn và xem trước — D12.38 C, D12.39 A, D12.40 B
- Thời gian gốc tối đa một nút là **48 giờ**, trước khi áp các giảm của D12.19, D12.31, D12.34.
- **Không có nút ẩn**: mọi nút của thời đại đã mở đều hiện rõ, kể cả nút hiếm (điều kiện hiện theo D12.14).
- **Xem trước thời đại kế tiếp** ở dạng mờ: thấy tên, hiệu ứng, chi phí; không bắt đầu hay đặt trước được; chỉ hiện các nhánh đã mở (D12.12).

## 28. Thời gian thực và tuân thủ — D12.41 A, D12.42 A
- Ở khu vực có giới hạn giờ chơi (ví dụ hồ sơ `vn`, người dưới 18 tuổi 60 phút/ngày theo NĐ 147/2024), nghiên cứu **vẫn chạy theo thời gian thực**; giới hạn chỉ tính thời gian đăng nhập. Không có tính năng nghiên cứu nào phải tắt theo khu vực.
- Đồng hồ đếm ngược trên máy hiển thị theo **giờ máy chủ**; đổi giờ điện thoại không ảnh hưởng kết quả.

## 29. Hủy, tổng hợp và nhánh mở muộn — D12.43 B, D12.44 B, D12.45 A
- Hủy nút đang chạy **hỏi xác nhận một lần**, hiện rõ số tài nguyên được hoàn (50%, D04.35). Hủy nút đặt trước không cần xác nhận vì hoàn 100%.
- **Trang tổng hợp**: mỗi loại chỉ số hiện "đang có X% / trần Y%" (D12.25), bấm để nhảy tới các nút liên quan còn chưa nghiên cứu.
- Khi một nhánh mở muộn (ví dụ Chiến đấu mở ở thời đại 3), **hiện đủ nút của các thời đại cũ** trong nhánh đó; các nút này được giảm thời gian theo D12.19.

## 30. Kiểm thử đề xuất
- Nút ở thời đại chưa mở không bắt đầu được, kèm lý do.
- Slot thứ 2 chỉ mở bằng tiến trình; không có API mua slot.
- Đặt trước, hủy trước/sau bắt đầu trả đúng quy tắc D11.
- Ngưỡng miễn phí áp đúng theo cấp nhà chính; retry không trừ hai lần.
- Nút tăng chỉ số không vượt trần tổng, không cộng trùng với công trình/kỹ năng.
- Nâng Học viện khi đang nghiên cứu: nghiên cứu không dừng, dùng chỉ số cấp cũ.
- Không tồn tại cặp nút loại trừ; mọi nút đều có đường mở.
- Nhánh chưa mở tính năng không hiện; khi tính năng mở, nhánh xuất hiện đúng thời đại.
- Nút đường chính không có điều kiện đặc biệt; nút hiếm hiện điều kiện và tiến độ.
- Bắt đầu nghiên cứu khi mọi thợ xây bận vẫn thành công.
- Nút đặt trước tự bắt đầu khi offline; hủy trả đúng 100%/50%.
- Giảm thời gian thời đại cũ áp trước ngưỡng miễn phí; không giảm chi phí.
- Thông báo đẩy nghiên cứu mặc định tắt.
- Tổng phần nghiên cứu của một chỉ số không vượt trần; các nút cộng dồn, không nhân.
- Không nút Khám phá nào tăng số chuyến khai thác đồng thời.
- Tắt mô-đun liên minh không làm khóa nút nào trong cây cá nhân.
- Offline nhiều ngày: tính lười cho kết quả giống chạy liên tục (nút xong, nút đặt trước bắt đầu đúng thời điểm).
- Thời đại chỉ mở khi đủ cả nhà chính và Học viện.
- Bị tấn công không đổi thời điểm kết thúc nghiên cứu.
- Bị cướp làm thiếu tài nguyên giữ chỗ: nút đặt trước chờ, không tự hủy, không âm kho.
- Hồ sơ công khai không lộ nút đã nghiên cứu.
- Không nút nào có thời gian gốc vượt 48 giờ.
- Giới hạn mua tinh thể/vật phẩm đặc biệt mỗi ngày được máy chủ kiểm.
- Nút thời đại xem trước không bắt đầu hay đặt trước được.
- Đổi giờ máy không làm nghiên cứu xong sớm.
- Hồ sơ giới hạn giờ chơi: nghiên cứu vẫn xong đúng giờ khi đã thoát game.
- Nhánh mở muộn hiện đủ nút thời đại cũ với thời gian đã giảm.

## 31. Chưa chốt
D12.46–50: danh sách nút cụ thể, lịch sử/thông báo/kiến trúc.

## 32. Truy vết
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
|D12.11|B|5 thời đại, mỗi thời đại gắn một dải cấp nhà chính; mốc cụ thể chốt ở D20/D24; có thể thêm thời đại qua cập nhật.|
|D12.12|C|5 nhánh: Kinh tế, Rồng có từ đầu; Khám phá, Chiến đấu, Phòng thủ mở khi tính năng tương ứng mở.|
|D12.13|D|Số nút tăng dần theo thời đại, khoảng 8 ở thời đại đầu đến 20–25 ở thời đại cuối; số chính xác ở D24.|
|D12.14|D|Chỉ nút hiếm có điều kiện ngoài tài nguyên (rồng hệ/cấp tiến hóa, thành tích/nhiệm vụ); điều kiện luôn hiện rõ.|
|D12.15|B|Nghiên cứu độc lập hoàn toàn với thợ xây; Học viện có slot riêng.|
|D12.16|B|Đặt trước 1 nút nghiên cứu; giữ chỗ tài nguyên như hàng chờ xây D04.35.|
|D12.17|C|Slot nghiên cứu thứ 2 mở bằng một nút mở khóa trong nhánh Kinh tế, thời đại 3.|
|D12.18|B|Hoàn thành một thời đại thưởng trang trí đảo hoặc danh hiệu, không tăng sức mạnh.|
|D12.19|B|Nút ở thời đại thấp hơn thời đại hiện tại giảm thời gian nghiên cứu (đề xuất 50%); chi phí giữ nguyên.|
|D12.20|B|Thông báo đẩy khi nghiên cứu xong, mặc định tắt, người chơi tự bật; nhất quán D11.49.|
|D12.21|C|Nhánh Kinh tế: mở chuyên môn công trình (D04.31), sức chứa hàng chờ xây (D04.34), slot nghiên cứu 2; xen nút sản lượng và sức chứa kho.|
|D12.22|B|Nhánh Rồng: mở hệ D12.07 và chỉ số chăm sóc (tốc độ ấp, hồi năng lượng); không chỉ số chiến đấu.|
|D12.23|B|Nhánh Khám phá: sức tải, tốc độ khai thác (D11.31–32) và mở vùng bản đồ/loại nguồn mới (chi tiết D15); giữ trần 5 chuyến D11.30.|
|D12.24|B|Nhánh Chiến đấu/Phòng thủ: chỉ chốt khung, mỗi thời đại mở 1 khả năng mới và chỉ số có trần; chi tiết ở D13/D14.|
|D12.25|B|Trần theo từng loại chỉ số (ví dụ sản lượng tối đa +50%); các nút cộng dồn, không nhân; không đếm trùng (D04.41).|
|D12.26|B|Nghiên cứu đầu tiên là một bước của chuỗi "Hành trình đầu tiên"; nút đầu miễn phí, xong ngay.|
|D12.27|B|Cây công nghệ liên minh riêng (chi tiết D16); cây cá nhân không phụ thuộc liên minh.|
|D12.28|B|Chỉ số liên tục (sản lượng, sức chứa) áp ngay khi xong; việc đã bắt đầu (xây, ấp) giữ chỉ số lúc bắt đầu.|
|D12.29|B|Lịch sử là trạng thái "đã xong" trên cây; không nhật ký riêng (D11.48).|
|D12.30|A|Máy chủ lưu trạng thái nút và thời điểm bắt đầu/kết thúc, tính hoàn thành khi có yêu cầu; nút đặt trước tự bắt đầu tính cùng cách (D11.50).|
|D12.31|C|Mở thời đại mới cần cả mốc nhà chính và cấp Học viện; mỗi cấp Học viện giảm nhẹ thời gian nghiên cứu.|
|D12.32|B|Chiến đấu không làm dừng, chậm hay mất tiến độ nghiên cứu.|
|D12.33|C|Tài nguyên giữ chỗ cho nút đặt trước vẫn trong kho, có thể bị cướp; thiếu thì nút đặt trước chờ đến khi đủ.|
|D12.34|B|Sự kiện định kỳ giảm thời gian nghiên cứu (ví dụ −20% cuối tuần), không giảm giá kim cương; lịch ở D20.|
|D12.35|B|Người khác chỉ thấy thời đại hiện tại (huy hiệu hồ sơ), không thấy chi tiết cây.|
|D12.36|B|Dùng chung vật phẩm tăng tốc với xây dựng (D04.28); không có vật phẩm tăng tốc riêng cho nghiên cứu.|
|D12.37|B|Tinh thể và vật phẩm đặc biệt có từ khai thác, nhiệm vụ, sự kiện; mua được nhưng giới hạn mỗi ngày.|
|D12.38|C|Thời gian tối đa một nút 48 giờ (trước giảm).|
|D12.39|A|Không có nút ẩn; mọi nút của thời đại đã mở đều hiện rõ.|
|D12.40|B|Xem trước thời đại kế tiếp dạng mờ, không bắt đầu được, chỉ hiện nhánh đã mở.|
|D12.41|A|Ở khu vực giới hạn giờ chơi, nghiên cứu vẫn chạy theo thời gian thực; giới hạn chỉ tính thời gian đăng nhập.|
|D12.42|A|Đếm ngược hiển thị theo giờ máy chủ; lệch thì lấy máy chủ làm chuẩn.|
|D12.43|B|Hủy nút đang chạy hỏi xác nhận một lần, hiện số tài nguyên hoàn (50%, D04.35).|
|D12.44|B|Trang tổng hợp chỉ số từ nghiên cứu so với trần theo từng loại.|
|D12.45|A|Nhánh mở muộn hiện đủ nút thời đại cũ, được giảm thời gian theo D12.19.|
