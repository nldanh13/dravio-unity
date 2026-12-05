# D06 — Sinh học: đặc tả chi tiết và số liệu

**Tài liệu bổ trợ cho [D06-Biology.md](D06-Biology.md) | 2026-12-05.** Không thêm quyết định mới. Tài liệu diễn giải D06.01–50 và cải tiến "sinh học tối giản" (máy chủ chỉ lưu no, năng lượng, sức khỏe) thành thang đo, tốc độ, ngưỡng, vòng đời, ma trận hoạt động theo tuổi, ngày đêm, công thức tính lười và kiểm thử. Số liệu kinh tế dùng [bảng số liệu gốc](../Appendix/NUMBERS_BASELINE.md). Mọi con số là **đề xuất để chơi thử**, chốt ở D24.

---

## 1. Ba chỉ số máy chủ lưu

| Chỉ số | Thang | Giảm khi | Hồi khi | Hậu quả |
|---|---|---|---|---|
| No | 0–100 | Theo thời gian, nhanh hơn khi làm việc | Cho ăn | §2 |
| Năng lượng | 0–100 | Làm việc, chiến đấu | Nghỉ, ngủ | §3 |
| Sức khỏe | 0–100 | Chỉ khi đói nặng | Tự hồi khi no ≥ 50 | §4 |

Tâm trạng, tính cách và quan hệ không lưu dưới dạng chỉ số và không có hậu quả gameplay (IMP §9, D06.14–16).

---

## 2. No và cho ăn (D06.05–09)

### 2.1 Tốc độ giảm
| Cỡ loài | Nghỉ, rảnh | Đang làm việc | Mỗi ngày (rảnh / làm cả ngày) |
|---|---:|---:|---:|
| Nhỏ | 3/giờ | 4,5/giờ | 72 / 108 |
| Vừa | 4/giờ | 6/giờ | 96 / 144 |
| Lớn | 5/giờ | 7,5/giờ | 120 / 180 |
Rồng đang tiến hóa: đóng băng, không giảm (D08.28–29).

### 2.2 Giá cho ăn
`thức_ăn_cho_1_điểm_no = cấp_rồng`. Mỗi thức ăn cũng cho **1 EXP** ([D05 chi tiết §3.3](D05-Dragons-Detail.md)).

| Rồng | Thức ăn mỗi ngày (vừa, rảnh) | Thức ăn mỗi ngày (vừa, làm cả ngày) |
|---|---:|---:|
| Cấp 2 | 192 | 288 |
| Cấp 10 | 960 | 1.440 |
| Cấp 20 | 1.920 | 2.880 |
| Cấp 40 | 3.840 | 5.760 |

**Ngân sách cả đàn** (đàn cỡ vừa, nửa thời gian làm việc):
| Nhà chính | Trần rồng | Cấp trung bình | Thức ăn duy trì/ngày | Sản lượng nông trại/ngày (cấp bằng nhà chính) | Tỷ lệ |
|---:|---:|---:|---:|---:|---:|
| 5 | 10 | 10 | 12.000 | 14.000 | 86% |
| 10 | 16 | 20 | 38.400 | 31.900 (+ nông trại #2: 63.800) | 60% |
| 18 | 28 | 32 | 107.500 | 240.000 | 45% |
| 25 | 40 | 45 | 216.000 | 763.000 | 28% |

Đầu game thức ăn eo hẹp, nên nâng nông trại có ý nghĩa; cuối game phần dư dành cho bồi dưỡng EXP. Nông trại #2 ở nhà chính 10 (D11.25) giải quyết đúng điểm nghẽn này. Cần mô phỏng lại ở D24 cùng chuyên môn và rồng hỗ trợ sản xuất.

### 2.3 Ngưỡng đói (D06.08)
| No | Trạng thái | Hiệu quả công việc | Nhận nhiệm vụ mới | Khác |
|---|---|---:|---|---|
| 50–100 | Bình thường | 100% | Có | Sức khỏe tự hồi |
| 25–49 | Đói | 75% | Có | Biểu tượng nhỏ trên đầu |
| 10–24 | Rất đói | 50% | Không | Tự dừng nhiệm vụ sau khi xong phần đang làm |
| 0–9 | Bảo tồn | 0% | Không | Ngủ; sức khỏe −1/giờ, không dưới 30; **không chết** |

### 2.4 Tự cho ăn (D06.07, D06.40)
| Thiết lập | Mặc định |
|---|---|
| Bật/tắt | Bật |
| Cho ăn khi no dưới | 40 |
| Cho ăn đến | 100 |
| Dự trữ không đụng tới | 20% ngưỡng bảo vệ thức ăn |
| Khi thiếu: thứ tự ưu tiên | Bảo tồn → rất đói → đang làm nhiệm vụ → rồng non → còn lại |
| Không bao giờ đụng | Thức ăn đang giữ chỗ cho hàng chờ (D11) |

Bồi dưỡng EXP (cho ăn khi đã no) **luôn thủ công**, không tự động.

---

## 3. Năng lượng (D06.10–13)

| Hoạt động | Năng lượng |
|---|---:|
| Hỗ trợ xây | −5/giờ |
| Hỗ trợ sản xuất | −4/giờ |
| Khai thác, khám phá | −6/giờ |
| Một trận chiến | −15 |
| Nghỉ (rảnh, ban ngày) | +8/giờ |
| Ngủ | +15/giờ |

| Năng lượng | Hành vi |
|---|---|
| < 15 | Dừng việc, đi nghỉ; tự luân chuyển rồng khác vào nếu bật (D04, D11) |
| < 40 vào ban đêm | Đi ngủ |
| ≥ 60 | Đủ điều kiện được tự luân chuyển vào việc |
| ≥ 90 | Tự thức dậy |

Ví dụ: rồng hỗ trợ xây từ 100 năng lượng làm được 17 giờ; sau đó cần khoảng 6 giờ ngủ hoặc 11 giờ nghỉ để lên 100.

Đánh thức thủ công: rồng có năng lượng ≥ 40 làm việc ngay; dưới 40 thì làm với hiệu quả 75% (D06.11).

---

## 4. Sức khỏe (D06.09)

| Thông số | Giá trị |
|---|---|
| Giảm | −1/giờ khi ở trạng thái bảo tồn; dừng ở 30 |
| Hồi | +5/giờ khi no ≥ 50 |
| < 50 | Không đi viễn chinh chiến đấu (D13) |
| < 30 | Không thể xảy ra |
| Liên hệ HP chiến đấu | Không có (D06.09). HP chiến đấu hồi theo D13 |

---

## 5. Vòng đời (D06.26–34)

### 5.1 Thời gian các giai đoạn
| Cỡ loài | Trứng (ấp) | Non | Thiếu niên | Tổng đến trưởng thành |
|---|---|---|---|---|
| Nhỏ | Theo [D07 chi tiết](D07-Genetics-Detail.md) | 6 giờ | 18 giờ | 24 giờ |
| Vừa | | 12 giờ | 36 giờ | 48 giờ |
| Lớn | | 24 giờ | 72 giờ | 96 giờ |
Rồng Mộc tân thủ thuộc cỡ nhỏ.

**Tăng tốc lớn lên** (D06.29): tổng tối đa −50%, cộng dồn: no ≥ 80 suốt giai đoạn −10%; nghiên cứu Rồng −15%; vật phẩm "Sữa rồng" −25% (mỗi cái giảm 2 giờ, nhận từ nhiệm vụ). Không bỏ qua giai đoạn.

### 5.2 Hoạt động theo tuổi
| Hoạt động | Non | Thiếu niên | Trưởng thành |
|---|---|---|---|
| Hỗ trợ sản xuất | 50% hiệu quả | 75% | 100% |
| Hỗ trợ xây | Không (trừ nông trại tân thủ, D02.09) | 75% | 100% |
| Khai thác, khám phá | Không | Vùng gần, 75% | 100% |
| Chiến đấu, phòng thủ | Không | 75% chỉ số | 100% |
| Lai tạo | Không | Không | Có (D07.20) |
| Tiến hóa | Theo nhánh (D08.05) | Theo nhánh | Theo nhánh |

Sau trưởng thành, tuổi vẫn tăng để hiển thị, không có giai đoạn già, không suy giảm (D06.27–28).

---

## 6. Ngày đêm (D06.46–50)

| Thông số | Giá trị |
|---|---|
| Chu kỳ | 120 phút thực, đồng bộ toàn cầu theo giờ máy chủ (12 chu kỳ mỗi ngày) |
| Ban ngày | 75 phút (phút 0–75 của chu kỳ) |
| Hoàng hôn | 10 phút |
| Ban đêm | 25 phút |
| Bình minh | 10 phút |
| Ảnh hưởng | Rồng năng lượng < 40 đi ngủ ban đêm; sản xuất, chiến đấu không đổi |

---

## 7. Quan hệ xã hội (D06.21–23)

| Loại | Hình thành | Tối đa mỗi rồng |
|---|---|---:|
| Bố mẹ, con | Khi nở (D07) | Không giới hạn (là phả hệ) |
| Cùng ổ | Nở cùng lần lai | |
| Bạn đời | Đã lai với nhau ≥ 1 lần | 3 |
| Bạn | Cùng làm một công trình hoặc chuyến ≥ 24 giờ tích lũy | 5 |

Chỉ dùng để Unity chọn hành vi (đi cùng, chơi đùa). Không có hiệu ứng chỉ số.

---

## 8. Tính lười trên máy chủ

```
function evaluate(dragon, now):
  t = dragon.last_evaluated_at
  for mỗi đoạn [t, t_next) không đổi hoạt động/ngày đêm:      # đoạn đổi khi: hết năng lượng, đến ngưỡng no, đổi ngày/đêm, có lệnh
     no -= tốc_độ_no × giờ;  năng_lượng ± tốc_độ × giờ;  sức_khỏe theo §4
     nếu chạm ngưỡng (§2.3, §3): chốt thời điểm, đổi hoạt động, bắt đầu đoạn mới
     nếu bật tự cho ăn và no < 40: trừ kho tại thời điểm đó (trong giới hạn dự trữ)
  dragon.last_evaluated_at = now
```
- Chạy khi người chơi mở game, khi có lệnh liên quan, và trước khi tính sản lượng có rồng hỗ trợ.
- Vắng 7 ngày, 40 rồng: khoảng 40 × (số lần chạm ngưỡng) đoạn, thường < 2.000 phép tính. Không cần tác vụ định kỳ.

## 9. Dữ liệu
| Bảng | Cột chính |
|---|---|
| `dragon_bio` | dragon_id, fullness, energy, health, activity, last_evaluated_at, stage, stage_started_at, growth_boost_s |
| `care_policy` | player_id, auto_feed (bool), feed_below, feed_to, reserve_pct |
| `dragon_relation` | dragon_id, other_id, type, formed_at |

## 10. Trường hợp biên
1. **Kho thức ăn về 0 lúc offline**: các rồng lần lượt xuống "bảo tồn", không chết; vào lại thấy thông báo gộp một dòng.
2. **Tự cho ăn và hàng chờ cùng cần thức ăn**: hàng chờ đã giữ chỗ nên không bị đụng.
3. **Rồng đang tiến hóa**: đóng băng no, năng lượng, tuổi; không tính bù (D08.28–29).
4. **Đổi chu kỳ ngày đêm giữa lúc đang ngủ**: rồng ngủ tiếp đến khi năng lượng ≥ 90.
5. **Bị cướp mất thức ăn vượt ngưỡng**: tự cho ăn tính lại từ thời điểm trận.

## 11. Kiểm thử chấp nhận
- Vắng 7 ngày với kho 0: không rồng nào chết; sức khỏe dừng ở 30; kho không âm.
- Rồng vừa, rảnh: no giảm đúng 96/ngày.
- Năng lượng < 15 khi hỗ trợ xây: rồng dừng, thợ vẫn làm (D04.22).
- Tăng tốc lớn lên không vượt −50%.
- Hai máy ở hai múi giờ thấy cùng pha ngày đêm.
- Tâm trạng hay tính cách khác nhau không đổi bất kỳ chỉ số nào.
