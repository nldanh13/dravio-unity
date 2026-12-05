# D11 — Kinh tế và tài nguyên: đặc tả chi tiết và số liệu

**Tài liệu bổ trợ cho [D11-Economy.md](D11-Economy.md) | 2026-12-05.** Không thêm quyết định mới. Tài liệu diễn giải D11.01–50 và cải tiến D11.25 thành thu nhập mỗi ngày theo giai đoạn, rồng lao động, khai thác thế giới, kim cương, tinh thể, cướp, đặt trước, hộp thư, dữ liệu và kiểm thử. Chi phí, sản lượng, đệm và ngưỡng bảo vệ lấy từ [bảng số liệu gốc](../Appendix/NUMBERS_BASELINE.md). Mọi con số là **đề xuất để chơi thử**; phần cướp phụ thuộc D13–14, cân bằng chốt ở D24.

---

## 1. Sáu tài nguyên (D11.01–06)

| Tài nguyên | Loại | Sản xuất ở đảo | Nguồn khác | Tiêu chính | Có thể bị cướp |
|---|---|---|---|---|---|
| Vàng | Cơ bản | Mỏ vàng (×2 từ nhà chính 18) | Khai thác, nhiệm vụ, cướp | Nhà chính, công trình, nghiên cứu Rồng/Chiến đấu, lai giống | Phần vượt ngưỡng |
| Thức ăn | Cơ bản | Nông trại (×2 từ nhà chính 10) | Khai thác, nhiệm vụ, cướp | Cho ăn, bồi dưỡng EXP, lai giống, nghiên cứu Rồng/Khám phá | Phần vượt ngưỡng |
| Gỗ | Cơ bản | Xưởng gỗ | Khai thác, dọn chướng ngại | Nhà chính (80%), công trình, nghiên cứu Kinh tế/Khám phá | Phần vượt ngưỡng |
| Đá | Cơ bản | Mỏ đá | Khai thác, dọn chướng ngại | Nhà chính (60%), công trình, nghiên cứu Kinh tế/Chiến đấu | Phần vượt ngưỡng |
| Tinh thể | Nâng cao | Công trình tinh thể (nhà chính 10) | Khai thác mỏ tinh thể, nhiệm vụ, sự kiện, liên minh, gói ngày | Nhà chính từ cấp 10 (2%), nghiên cứu thời đại III+ (5%), tiến hóa | Phần vượt ngưỡng kho tinh thể |
| Kim cương | Cao cấp | Không | Cửa hàng, nhiệm vụ, thành tựu, sự kiện, tiến trình | Tăng tốc, thợ 4–5, sách kỹ năng, lượt tiến hóa thêm | Không bao giờ |

- Lưu trữ: số nguyên 64 bit, không âm. Hiển thị rút gọn từ 10.000 (ví dụ 145K, 1,32M), chi tiết ở D21.
- Kim cương ghi nội bộ hai số dư `paid` và `free`, HUD hiện một tổng. Tiêu `free` trước để người trả tiền giữ lâu phần đã mua (đề xuất; kiểm tra luật hoàn tiền theo từng khu vực ở GEN-REGION-COMPLIANCE).

---

## 2. Thu nhập mỗi ngày theo giai đoạn (D11.07–25)

Giả định: mọi công trình kinh tế cùng cấp với nhà chính; người chơi thu hoạch ít nhất 3 lần mỗi ngày (đệm 8 giờ không bao giờ đầy); chưa tính rồng hỗ trợ, nghiên cứu, khai thác, nhiệm vụ.

| Nhà chính | Vàng/ngày | Thức ăn/ngày | Gỗ/ngày | Đá/ngày | Tinh thể/ngày | Giá vàng nâng nhà chính | Ngày vàng để nâng |
|---:|---:|---:|---:|---:|---:|---:|---:|
| 1 | 7.200 | 7.200 | 6.720 | 5.280 | | 800 | 0,1 |
| 3 | 10.000 | 10.000 | 9.360 | 7.350 | | 1.520 | 0,15 |
| 5 | 14.000 | 14.000 | 13.000 | 10.200 | | 2.900 | 0,2 |
| 8 | 22.900 | 22.900 | 21.400 | 16.800 | | 7.630 | 0,3 |
| 10 | 31.900 | 63.900 (2 nông trại) | 29.800 | 23.400 | 1.280 | 14.500 | 0,5 |
| 13 | 52.500 | 105.000 | 49.000 | 38.500 | 2.100 | 38.200 | 0,7 |
| 15 | 73.100 | 146.000 | 68.200 | 53.600 | 2.920 | 72.700 | 1,0 |
| 18 | 240.000 (2 mỏ) | 240.000 | 112.000 | 88.000 | 4.800 | 191.000 | 0,8 |
| 20 | 334.000 | 334.000 | 156.000 | 123.000 | 6.690 | 364.000 | 1,1 |
| 22 | 465.000 | 465.000 | 217.000 | 171.000 | 9.310 | 693.000 | 1,5 |
| 24 | 648.000 | 648.000 | 302.000 | 238.000 | 13.000 | 1.320.000 | 2,0 |

"Ngày vàng để nâng" chỉ tính tiền nâng nhà chính. Người chơi còn phải nâng công trình kinh tế (40% giá nhà chính mỗi cái), nghiên cứu (25–35% thu nhập nhánh) và nuôi rồng, nên tổng thời gian thực mỗi cấp nhà chính khoảng **3–4 lần** cột này. Đây là lý do mục tiêu nhà chính 10 sau ~2 tuần, 18 sau ~2 tháng (bảng gốc §2).

### 2.1 Phân bổ chi tiêu mục tiêu (người chơi đều đặn, thời đại III)
| Hạng mục | Tỷ lệ thu nhập vàng + gỗ + đá |
|---|---:|
| Nhà chính | 20–25% |
| Công trình kinh tế và kho | 30–35% |
| Nghiên cứu | 25–35% |
| Lai giống, tiến hóa, dọn đảo, đường | 10–15% |

Thức ăn: duy trì đàn 45–86% sản lượng nông trại tùy giai đoạn ([D06 chi tiết §2.2](D06-Biology-Detail.md)); phần còn lại cho bồi dưỡng EXP, lai giống và nghiên cứu.

---

## 3. Rồng lao động ở công trình kinh tế (D11.19–24)

| Thông số | Giá trị |
|---|---|
| Rồng mỗi công trình | 1 (D11.19) |
| Hỗ trợ sản xuất | +10/20/30/40/50% theo sao năng lực ([D05 chi tiết §5](D05-Dragons-Detail.md)) |
| Hiệu quả theo sinh học | No ≥ 40 và năng lượng ≥ 40: 100%; năng lượng < 40 khi bị đánh thức: 75%; đói: 50% (D06 chi tiết §2.3) |
| Tiêu năng lượng | 4/giờ; 100 năng lượng làm được 25 giờ |
| Khi đệm đầy | Rồng ngừng tiêu năng lượng, đứng nghỉ tại chỗ |
| Tự luân phiên | Năng lượng < 15 thì đổi sang rồng rảnh có năng lượng ≥ 60 (cùng ngưỡng D04 chi tiết §2.3) |
| Cộng dồn | `sản_lượng = cơ_sở × (1 + hỗ_trợ_rồng + nghiên_cứu + sự_kiện)`, cộng rồi chặn **+120%** |
| Đệm nội bộ | Bằng 8 giờ sản lượng **hiện tại** (đã tính hỗ trợ), để nhịp thu 3 lần/ngày vẫn nhận đủ phần tăng. Tính lại khi đổi rồng hoặc nghiên cứu xong; số đã tích không bị cắt |

Ví dụ: mỏ vàng cấp 10 (1.330/giờ), rồng 4 sao (+40%), nghiên cứu Sàng vàng cấp 3 (+15%): 1.330 × 1,55 = 2.060/giờ. Đệm thành 16.500, vẫn đầy sau 8 giờ. Một ngày thu 3 lần: 49.500 vàng, gấp 1,55 lần bảng §2. Rồng rời đi thì đệm về 10.645; nếu đang giữ 14.000 thì giữ nguyên 14.000 nhưng ngừng tích cho đến khi thu.

Trần +120% chia: rồng tối đa +50%, nghiên cứu tối đa +50% (D12 chi tiết §4.4), sự kiện và vật phẩm tối đa +20%.

---

## 4. Khai thác thế giới (D11.26–35)

### 4.1 Chuyến và đội
| Nhà chính | 3 | 8 | 13 | 18 | 23 |
|---|---:|---:|---:|---:|---:|
| Số chuyến cùng lúc | 1 | 2 | 3 | 4 | 5 (trần D11.30) |

| Nhà chính | 1–9 | 10–17 | 18–24 | 25 |
|---|---:|---:|---:|---:|
| Rồng tối đa mỗi chuyến | 2 | 3 | 4 | 5 |

Nghiên cứu Khám phá có thể mở trước một chuyến, nhưng không vượt 5.

### 4.2 Sức tải, tốc độ, năng lượng
| Thông số | Công thức |
|---|---|
| Sức tải một rồng | `sao_tải (100/150/200/250/300) × cấp_rồng` đơn vị |
| Tốc độ khai thác một rồng | `50 × cấp_rồng × hệ_số_tốc (1,0–1,6)` đơn vị/giờ |
| Sức tải chuyến | Tổng các rồng, cộng nghiên cứu tối đa +30% |
| Năng lượng | 6/giờ khi đi, khai thác và về |
| Di chuyển (đề xuất, chốt D15) | Vùng gần 5 phút, vùng giữa 15 phút, vùng xa 30 phút mỗi chiều |
| Không tốn tài nguyên | Chuyến không tốn vàng hay thức ăn (rồng ăn theo D06 như bình thường) |

Rồng 3 sao tải và tốc độ ×1,3 lấp đầy tải trong `200 / (50 × 1,3) ≈ 3,1 giờ` ở mọi cấp, nên một vòng ở vùng giữa khoảng **3,6 giờ**. Vì vậy cấp rồng tăng lượng hàng, còn nhịp chơi giữ ổn định.

### 4.3 Điểm tài nguyên
| Cấp điểm | Nhà chính gợi ý | Trữ lượng (vàng, thức ăn, gỗ, đá) | Mỏ tinh thể | Tái xuất hiện |
|---:|---:|---:|---:|---|
| 1 | 1 | 3.000 | | 30 phút sau khi cạn, ngẫu nhiên trong vùng |
| 2 | 4 | 6.000 | | 30 phút |
| 3 | 7 | 12.000 | | 45 phút |
| 4 | 10 | 20.000 | 1.000 | 45 phút |
| 5 | 13 | 35.000 | 1.750 | 1 giờ |
| 6 | 16 | 60.000 | 3.000 | 1 giờ |
| 7 | 19 | 100.000 | 5.000 | 2 giờ |
| 8 | 22 | 160.000 | 8.000 | 2 giờ |

Không có mỏ kim cương (D11.27). Rồng khai thác tinh thể chậm bằng 1/20 so với tài nguyên cơ bản (cùng tỷ lệ sản lượng 12/240 của bảng gốc).

### 4.4 Thu nhập khai thác so với sản xuất (rồng 3 sao, 3 vòng mỗi ngày)
| Nhà chính | Chuyến × rồng | Cấp rồng TB | Hàng mỗi vòng | Hàng/ngày | Sản xuất cơ bản/ngày | Tỷ lệ |
|---:|---|---:|---:|---:|---:|---:|
| 5 | 1 × 2 | 10 | 4.000 | 12.000 | 51.200 | 23% |
| 10 | 2 × 3 | 20 | 24.000 | 72.000 | 149.000 | 48% |
| 18 | 4 × 4 | 32 | 102.000 | 307.000 | 680.000 | 45% |
| 25 | 5 × 5 | 45 | 225.000 | 675.000 | 2.170.000 | 31% |

Khai thác là nguồn bổ sung đáng kể (25–50%), nhất là gỗ và đá vốn chỉ có một công trình. Người chơi chỉ vào 1–2 lần mỗi ngày nhận khoảng nửa cột "Hàng/ngày".

### 4.5 Quy tắc
- Hàng nhập kho một lần khi về, toàn bộ, kể cả vượt ngưỡng (D11.34, D11.37).
- Cạn nguồn giữa chừng: đội về với số đã có. Người khác khai thác cùng nguồn thường: ai đến trước giữ quyền, người sau nhận thông báo "Nguồn đã có chủ" và đội về (D11.28).
- Nguồn cá nhân: trữ lượng riêng mỗi người chơi, 1 nguồn cá nhân mỗi ngày từ nhiệm vụ.

---

## 5. Ngưỡng bảo vệ, tràn kho và cướp (D11.10, D11.36–40)

### 5.1 Ví dụ ở nhà chính 10, kho 10
Ngưỡng mỗi tài nguyên cơ bản 21.780 (bảng gốc §5); tinh thể theo kho tinh thể `25 × 1,38^(L−1)` (đề xuất, bằng ~1,5 lần giá tinh thể nâng nhà chính).

| | Vàng | Thức ăn | Gỗ | Đá |
|---|---:|---:|---:|---:|
| Số dư | 60.000 | 30.000 | 18.000 | 25.000 |
| An toàn | 21.780 | 21.780 | 18.000 | 21.780 |
| Có rủi ro | 38.220 | 8.220 | 0 | 3.220 |

### 5.2 Công thức cướp (đề xuất, chốt D13–14)
```
lấy_mỗi_loại = phần_rủi_ro × tỷ_lệ_kết_quả
tỷ_lệ_kết_quả: thắng hoàn toàn 30%, thắng một phần 15%, thua 0%
tổng_lấy ≤ sức_tải_đội_tấn_công     (chia theo tỷ lệ các loại nếu vượt)
thiệt_hại_24h ≤ 50% phần_rủi_ro tại lần bị cướp đầu tiên trong cửa sổ 24 giờ
```
Ví dụ trên, thắng hoàn toàn: vàng 11.470, thức ăn 2.470, đá 970. Tổng 14.900; đội tải 12.000 thì nhận 9.230 / 1.990 / 780.

| Bảo vệ | Đề xuất |
|---|---|
| Khiên tân thủ | 3 ngày hoặc đến nhà chính 6, tùy cái đến trước (D14 chốt) |
| Khiên sau khi bị cướp | 4 giờ, nếu mất ≥ 10% phần rủi ro |
| Số lần bị cướp tối đa | 3 lần mỗi 24 giờ |
| Kim cương, phần trong ngưỡng | Không bao giờ mất |

---

## 6. Đặt trước, thanh toán và hoàn trả (D11.41–44)

| Hành động | Lúc trừ | Hoàn khi hủy |
|---|---|---|
| Xây, nâng cấp | Khi bắt đầu | 50%, làm tròn xuống ([D04 chi tiết §3.4](D04-Buildings-Detail.md)) |
| Hàng chờ xây/tiến hóa | Đặt trước 100% | 100% nếu chưa bắt đầu |
| Nghiên cứu | Khi bắt đầu | 50% |
| Lai giống | Khi bắt đầu | 50% |
| Tiến hóa đang chạy | Khi bắt đầu | 50% |
| Học kỹ năng, mua vật phẩm | Khi xác nhận | Không |
| Nâng kỹ năng | Chỉ sách, khi thử | Không |

Ví dụ thiếu đặt trước: tổng vàng 200.000, đặt trước 120.000, ngưỡng 100.000. Bị cướp 90.000 → còn 110.000, đặt trước thiếu 10.000. Hàng chờ cuối danh sách bị đánh dấu "Thiếu 10.000 vàng", tạm dừng; hàng chờ đầu vẫn chạy. Thứ tự đánh dấu: từ mục được thêm gần nhất (đề xuất cho phần "chưa chốt" D11.44).

### 6.1 Hộp thư và phần thưởng chờ
| Loại | Hết hạn |
|---|---|
| Thưởng sự kiện, thành tựu, bồi thường | 7 ngày (D11.12) |
| Biên nhận mua kim cương | Không hết hạn |
| Hoàn trả hệ thống | Nhập thẳng, không qua hộp thư |
Hộp thư tối đa 100 thư; thư cũ nhất đã nhận bị xóa trước.

---

## 7. Kim cương

### 7.1 Nguồn miễn phí (người chơi đều đặn)
| Nguồn | Kim cương |
|---|---:|
| Khởi đầu | 50 |
| Hành trình đầu tiên (D02 chi tiết) | 30 |
| Liên kết tài khoản (một lần) | 100 |
| Nhiệm vụ ngày | 10/ngày (70/tuần) |
| Rương tuần | 30/tuần |
| Thành tựu | ~40/tuần trong 3 tháng đầu, sau đó ít dần |
| Sự kiện | ~30/tuần trung bình |
| Thưởng hoàn thành thời đại | 100/200/300/500 (II–V) |
| **Tổng đều đặn** | **~170/tuần (~24/ngày)** |

### 7.2 Các chỗ tiêu
| Mục | Giá | Người chơi miễn phí cần |
|---|---|---|
| Thợ 4 | 250 | ~1,5 tuần |
| Thợ 5 | 750 | ~4,5 tuần thêm |
| Xong ngay | 1–480 theo bảng D04 chi tiết §3.2 | |
| Sách kỹ năng | 20/40/60, tối đa 3/ngày | Sách thứ nhất mỗi ngày (140/tuần) gần hết thu nhập |
| Lượt tiến hóa thêm | 300, tối đa +1 mỗi rồng (IMP §3) | ~2 tuần |
| Gói tinh thể | 30, tối đa 1/ngày, bằng 6 giờ sản lượng tinh thể ở cấp nhà chính | |

Không bán thợ 3, slot nghiên cứu, tài nguyên cơ bản hay sức mạnh trực tiếp (D12.03–04).

---

## 8. Lịch sử và thông báo (D11.48–49)
| Thông số | Giá trị |
|---|---|
| Lịch sử người chơi xem | 30 ngày; bị cướp, hoàn trả, mua kim cương |
| Log máy chủ | 180 ngày (hỗ trợ, chống gian lận) |
| Thông báo đẩy kinh tế | Tối đa 1/ngày, không gửi 22:00–8:00 giờ thiết bị |

## 9. Dữ liệu (D11.50)
| Bảng | Cột chính |
|---|---|
| `player_resource_balance` | player_id, res, amount (int64), gems_paid, gems_free |
| `resource_reservation` | id, player_id, job_id, res, amount, short_by |
| `production_state` | building_id, level, rate_base, support_pct, buffer, last_settle_at |
| `world_node` | node_id, zone, level, res, remaining, owner_type, respawn_at |
| `gathering_job` | job_id, player_id, node_id, dragon_ids, load, phase, phase_end_at |
| `transaction_receipt` | id, player_id, kind, deltas (json), ref, idempotency_key, at |
| `mailbox` | id, player_id, payload (json), expires_at, claimed_at |

## 10. Kiểm thử chấp nhận
- Mỏ vàng cấp 10, không rồng: sau 8 giờ có 10.645; sau 72 giờ vẫn 10.645.
- Có rồng +40% và nghiên cứu +15%: đệm 16.500, đầy sau 8 giờ; rồng rời đi không cắt số đã tích; tổng hỗ trợ không vượt +120%.
- Số dư 60.000, ngưỡng 21.780: cướp thắng hoàn toàn lấy 11.466 vàng (làm tròn xuống); lần cướp thứ 4 trong 24 giờ bị từ chối.
- Thiệt hại 24 giờ không vượt 50% phần rủi ro ở lần đầu.
- Chuyến 3 rồng 3 sao cấp 20 mang tối đa 12.000; cạn nguồn ở 8.000 thì về với 8.000.
- Hai đội cùng tới nguồn thường: chỉ đội đến trước khai thác; trữ lượng không âm.
- Hủy xây hoàn 50% làm tròn xuống; retry cùng idempotency_key không hoàn hai lần.
- Kim cương `free` bị trừ trước `paid`.
- Gói tinh thể thứ 2 trong ngày bị từ chối.
