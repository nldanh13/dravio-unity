# D12 — Nghiên cứu: đặc tả chi tiết

**Tài liệu bổ trợ cho [D12-Research.md](D12-Research.md) | 2026-12-05.** Tài liệu này không thêm quyết định mới. Nó diễn giải D12.01–47 thành công thức, danh sách nút nháp, luồng trạng thái, lệnh máy chủ, dữ liệu, giao diện và trường hợp biên. Mọi con số, tên nút và hệ số chỉ là **đề xuất để chơi thử**; số chính thức chốt ở D24. Số liệu kinh tế dùng chung [bảng số liệu gốc](../Appendix/NUMBERS_BASELINE.md). D12.48–50 chưa chốt nên phần liên quan được ghi rõ là "chờ".

Đã đối chiếu các ràng buộc từ D04 (D04.26, .28–29, .31, .34–35), D07.41, D07.47, D08.04, D10.12, D11 (D11.02–05, .30–32, .39–43, .48–50) và GEN-REGION-COMPLIANCE.

---

## 1. Mục tiêu trải nghiệm

| Mục tiêu | Cách D12 đáp ứng | Quyết định |
|---|---|---|
| Mỗi lần mở game đều có việc để làm | Phiên chơi trung vị 5–6 phút, khoảng 4 phiên/ngày. Thời đại I xong trong 1 phiên; thời đại II–III xong giữa 2 phiên; thời đại IV–V chạy qua đêm. Đặt trước 1 nút nên Học viện không trống khi offline | D12.18, .20 |
| Tiến trình có ý nghĩa, cảm nhận được | Ưu tiên nút mở khóa; nút chỉ số tối thiểu 5% mỗi cấp; có trần hiển thị | D12.06, .29, .47 |
| Tự chủ, không bị dắt | Không gợi ý tự động, không nút loại trừ, không công nghệ ẩn, thấy trước thời đại kế | D12.08, .10, .42, .43 |
| Không phạt, không làm phiền | Chiến đấu không ảnh hưởng nghiên cứu, thông báo đẩy mặc định tắt | D12.24, .36 |
| Trả tiền không mua sức mạnh tuyệt đối | Không bán slot, không bắt buộc kim cương, giới hạn mua tinh thể theo ngày, sự kiện không giảm giá kim cương | D12.03, .04, .38, .41 |
| Nhiều mục tiêu song song | 4 nhánh, 2 slot, nhiều tiền đề chéo nhánh: một nhánh bị chặn thì vẫn còn nhánh khác ("mật độ mục tiêu") | D12.12, .16, .21 |

**Bài học từ game tham khảo**
- **Rise of Kingdoms**: cây Kinh tế/Quân sự rất dài; người chơi miễn phí "rất khó" mở hết trong nhiều tháng đến nhiều năm, nên phải dùng tài khoản phụ hoặc tăng tốc. Dravio tránh điều này bằng trần 48 giờ mỗi cấp, giảm thời gian cho thời đại cũ, và mục tiêu hoàn thành toàn cây khoảng 3 tháng cho người chơi đều đặn (§3.4).
- **Clash of Clans**: phòng thí nghiệm chạy riêng, không chiếm thợ, điều mà D12.19 cũng chọn. Supercell nhiều lần phải cắt giảm thời gian và chi phí vì cuối game quá dài (nâng phòng thí nghiệm cấp 12 vẫn mất 11 ngày 12 giờ). Dravio đặt trần ngay từ đầu, thay vì cắt giảm về sau.
- **Mật độ mục tiêu** (ironSource): người chơi bỏ game khi bị kẹt; nhiều mục tiêu song song giúp giữ chân. Điều này ủng hộ việc dùng 4 nhánh, 2 slot và tiền đề chéo.

---

## 2. Thời đại và nhịp mở khóa

| Thời đại | Nhà chính | Số công nghệ (mô phỏng) | Thời gian gốc mỗi cấp | Slot | Tài nguyên chính | Nút mở khóa tiêu biểu |
|---|---:|---:|---|---:|---|---|
| I Khởi nguyên | 1 | 12 | 1–30 phút | 1 | Gỗ, đá, thức ăn, vàng | Hàng chờ xây +1, slot ấp +1, quan sát gen |
| II Khai phá | 5 | 17 | 30 phút – 4 giờ | 1 | Như trên | Chuyên môn công trình, nghi thức trưởng thành |
| III Phát triển | 10 | 24 | 2–12 giờ | **2** | Thêm tinh thể (~5%) | Slot nghiên cứu 2, vùng bản đồ mới |
| IV Thịnh vượng | 18 | 27 | 8–30 giờ | 2 | Tinh thể, vật phẩm đặc biệt cho nút hiếm | Chuyên môn cấp 2, phân tích gen sâu |
| V Đỉnh cao | 25 | 27 | 16–48 giờ | 2 | Như trên | Khả năng chiến đấu cuối, vùng xa nhất |

- Mốc nhà chính theo bảng §11 của D12-Research (chưa chốt, D20/D24).
- Slot 2 là nút KT3-01 (§4.3); nút này chỉ cần thời đại III và Học viện cấp 10, không cần tiền đề khác, để người chơi có thể lấy ngay khi vào thời đại III.

---

## 3. Công thức

### 3.1 Thời gian gốc
```
T_gốc(nút, cấp) = min(48 giờ, T_min(thời đại) × 1,6^(cấp − 1) × hệ_số_loại)
hệ_số_loại = 1,0 (chỉ số) | 1,5 (mở khóa)
T_min = I: 1 phút | II: 30 phút | III: 2 giờ | IV: 8 giờ | V: 16 giờ
```
Riêng nút đầu tiên của chuỗi "Hành trình đầu tiên" (KT1-01) có thời gian 0 và miễn phí (D12.30).

### 3.2 Giảm thời gian (D12.23, .35, .38)
```
giảm_tổng = min(60%, giảm_Học_viện + giảm_thời_đại_cũ + giảm_sự_kiện)
giảm_Học_viện   = 2,5% × (cấp Học viện − 1), tối đa 25%
giảm_thời_đại_cũ = 50% nếu thời đại của nút < thời đại hiện tại, ngược lại 0
giảm_sự_kiện    = 20% khi có sự kiện (D20)
T_thực = làm_tròn_lên_phút(T_gốc × (1 − giảm_tổng))
```
- Các khoản giảm **cộng dồn rồi chặn trần 60%**, không nhân với nhau, cùng quy tắc với D12.29.
- T_thực được **khóa lúc bắt đầu** (D12.32): sự kiện bắt đầu hay kết thúc giữa chừng không đổi thời điểm xong.
- Ngưỡng miễn phí (D12.05, D04.29) áp sau cùng: khi thời gian còn lại nhỏ hơn ngưỡng thì có thể bấm xong ngay.

**Ví dụ**: nút chỉ số thời đại II, cấp 3, Học viện cấp 9, người chơi đang ở thời đại III, có sự kiện:
T_gốc = 30 phút × 1,6² = 76,8 phút → giảm = 20% + 50% + 20% = 90%, chặn còn 60% → T_thực = 31 phút.

### 3.3 Chi phí (thay ví dụ minh họa của D12.17)
Chi phí gắn với sản lượng của [bảng số liệu gốc §7](../Appendix/NUMBERS_BASELINE.md), để nghiên cứu luôn chiếm khoảng 25–35% thu nhập tài nguyên chính của nhánh, ở mọi thời đại:
```
chi_phí_chính = max(sàn(thời đại), giá_giờ(thời đại) × T_gốc(giờ))
chi_phí_phụ   = 80% chi_phí_chính
tinh_thể      = 5% chi_phí_chính từ thời đại III
```
| Thời đại | Giá mỗi giờ nghiên cứu | Sàn mỗi lần | Mở khóa cấp 1 | Chỉ số cấp 3 |
|---|---:|---:|---|---|
| I | 120 | 150 | 2 phút: 150 + 120 | 3 phút: 150 + 120 |
| II | 233 | 500 | 45 phút: 500 + 400 | 77 phút: 500 + 400 |
| III | 532 | 2.000 | 3 giờ: 2.000 + 1.600 + 100 tinh thể | 5 giờ 7 phút: 2.720 + 2.180 + 136 tinh thể |
| IV | 2.000 | 15.000 | 12 giờ: 24.000 + 19.200 + 1.200 tinh thể | 20 giờ 29 phút: 41.000 + 32.800 + 2.050 tinh thể |
| V | 6.360 | 60.000 | 24 giờ: 153.000 + 122.000 + 7.650 tinh thể | 41 giờ: 261.000 + 209.000 + 13.050 tinh thể |

| Nhánh | Tài nguyên chính | Tài nguyên phụ |
|---|---|---|
| Kinh tế | Gỗ | Đá |
| Rồng | Thức ăn | Vàng |
| Chiến đấu | Vàng | Đá |
| Khám phá | Gỗ | Thức ăn |

- Nút hiếm ở thời đại IV–V cần thêm 1–3 vật phẩm đặc biệt (D12.04).
- Không bao giờ cần kim cương; kim cương chỉ để tăng tốc.
- Chi phí trừ **lúc bắt đầu** (D11.41). Cùng nút, cùng cấp, cùng phiên bản thì mọi tài khoản trả như nhau (D12.17).
- Kiểm tra: chi phí lớn nhất (thời đại V, 48 giờ, khoảng 305.000 gỗ) nhỏ hơn ngưỡng bảo vệ ở nhà chính 25 (2,73 triệu), nên người chơi luôn tích đủ mà không bị cướp.

### 3.4 Ước lượng tổng thời gian
Giả định trung bình 2,5 cấp mỗi công nghệ, Học viện chạy 80% thời gian, chưa tính các khoản giảm:

| Thời đại | Tổng giờ nghiên cứu | Slot | Số ngày |
|---|---:|---:|---:|
| I | ~3 giờ | 1 | <1 |
| II | ~60 giờ | 1 | ~3 |
| III | ~290 giờ | 2 | ~8 |
| IV | ~1.050 giờ | 2 | ~27 |
| V | ~1.870 giờ | 2 | ~49 |
| Tổng | | | **~87 ngày** |

Nhờ giảm thời gian của Học viện và thời đại cũ, con số thực tế khoảng 65–75 ngày. Thời đại mở theo nhà chính chứ không theo nghiên cứu, nên nghiên cứu là trục dài hạn chạy song song. D24 cần đối chiếu với tốc độ lên nhà chính.

---

## 4. Danh sách nút nháp — thời đại I–II

Theo D12.46, phần còn lại sẽ làm ở D24. Ở cột "Loại", MK là mở khóa, CS là chỉ số. "Thời gian gốc" là thời gian của cấp 1 → cấp tối đa. Tên nút là tên tạm.

### 4.1 Thời đại I

| ID | Nhánh | Tên tạm | Loại | Cấp | Hiệu ứng | Tiền đề / điều kiện | Thời gian gốc |
|---|---|---|---|---:|---|---|---|
| KT1-01 | Kinh tế | Nông cụ cải tiến | CS | 3 | Sản lượng thức ăn +5/10/15% | Không. Cấp 1 miễn phí, xong ngay (D12.30) | 0 → 2,6 phút |
| KT1-02 | Kinh tế | Đẽo đá | CS | 3 | Sản lượng đá +5/10/15% | KT1-01 c1 | 1 → 2,6 phút |
| KT1-03 | Kinh tế | Kho chắc chắn | CS | 3 | Sức chứa mọi kho +5/10/15% | KT1-01 c1 | 1 → 2,6 phút |
| KT1-04 | Kinh tế | Sổ điều phối thợ | MK | 1 | Hàng chờ xây +1 (D04.34) | KT1-02 c1, nhà chính 3 | 1,5 phút |
| R1-01 | Rồng | Sổ tay chăm sóc | CS | 3 | Hồi năng lượng +5/10/15% | Không | 1 → 2,6 phút |
| R1-02 | Rồng | Ổ ấm | MK | 1 | Slot ấp +1 (D07.47) | R1-01 c1 | 1,5 phút |
| R1-03 | Rồng | Quan sát gen | MK | 1 | Mở phân tích gen cấp 1: hiện 1 đặc điểm chưa biết, không đổi genome (D07.41) | R1-01 c1, có ít nhất 1 rồng trưởng thành | 1,5 phút |
| CĐ1-01…03 | Chiến đấu | (khung) | 1 MK + 2 CS | | Khả năng đầu tiên theo D13/D14 | | |
| KP1-01…02 | Khám phá | (khung) | 1 MK + 1 CS | | Vùng gần đảo, sức tải (D15, D11.31) | | |

### 4.2 Thời đại II

| ID | Nhánh | Tên tạm | Loại | Cấp | Hiệu ứng | Tiền đề / điều kiện | Thời gian gốc |
|---|---|---|---|---:|---|---|---|
| KT2-01 | Kinh tế | Nghề chuyên môn | MK | 1 | Mở chuyên môn công trình (D04.31) | KT1-04 | 45 phút |
| KT2-02 | Kinh tế | Sàng vàng | CS | 3 | Sản lượng vàng +5/10/15% | KT1-02 c2 | 30 → 77 phút |
| KT2-03 | Kinh tế | Cưa nước | CS | 3 | Sản lượng gỗ +5/10/15% | KT1-02 c2 | 30 → 77 phút |
| KT2-04 | Kinh tế | Kỹ thuật khai thác | CS | 3 | Tốc độ khai thác +5/10/15% (D11.32) | KT2-03 c1, **KP1 nút mở khóa** (chéo nhánh) | 30 → 77 phút |
| KT2-05 | Kinh tế | Sổ điều phối thợ II | MK | 1 | Hàng chờ xây +1 | KT2-01, nhà chính 8 | 45 phút |
| R2-01 | Rồng | Đá giữ nhiệt | CS | 3 | Tốc độ ấp +5/10/15% | R1-02 | 30 → 77 phút |
| R2-02 | Rồng | Ổ ấm II | MK | 1 | Slot ấp +1 | R2-01 c1, tổ ấp cấp 5 | 45 phút |
| R2-03 | Rồng | Phân tích gen II | MK | 1 | Phân tích gen cấp 2: hiện thêm đặc điểm lặn | R1-03 | 45 phút |
| R2-04 | Rồng | Nghi thức trưởng thành | MK | 1 | Đáp ứng điều kiện "nghiên cứu" cho nhánh tiến hóa đầu tiên (D08.04) | R2-03, có 1 rồng cấp đủ theo D08 | 45 phút |
| R2-05 | Rồng | Thư viện kỹ năng | MK | 1 | Mở điều kiện học kỹ năng thứ hai. **Không tăng cấp kỹ năng** (D10.12) | R1-01 c3 | 45 phút |

Thời đại I có 4 nút Kinh tế, 3 Rồng, 3 Chiến đấu, 2 Khám phá; thời đại II có 5, 5, 4, 3. Cả hai khớp bảng mô phỏng §12 của D12-Research. Mỗi nhánh mỗi thời đại có ít nhất 1 nút mở khóa (D12.06).

### 4.3 Nút đã định trước cho thời đại III–V
- **KT3-01 Học viện mở rộng** (MK): slot nghiên cứu thứ 2 (D12.21). Cần thời đại III và Học viện cấp 10, không cần tiền đề khác. Thời gian gốc 3 giờ.
- **R3/R4 Phân tích gen III–IV, Ổ ấm III**, nghi thức tiến hóa các nhánh sau (D08).
- **KT4 Chuyên môn cấp 2**, Sổ điều phối thợ III.

### 4.4 Trần chỉ số đề xuất cho phần nghiên cứu (D12.29)
| Chỉ số | Trần từ nghiên cứu | Tổng các nút dự kiến (I–V) |
|---|---:|---:|
| Sản lượng từng tài nguyên | +50% | ~+45% |
| Sức chứa kho | +40% | ~+35% |
| Tốc độ ấp | +40% | ~+35% |
| Hồi năng lượng | +40% | ~+35% |
| Tốc độ khai thác, sức tải | +40% mỗi chỉ số | ~+35% |
| Giảm thời gian nghiên cứu (§3.2) | 60% | |

Tổng các nút dự kiến luôn để thấp hơn trần một chút, để còn chỗ cho sự kiện và bản cập nhật (D12.48 đang chờ).

---

## 5. Trạng thái của một slot

~~~mermaid
stateDiagram-v2
 [*] --> Trống
 Trống --> ĐangChạy: Bắt đầu (trừ chi phí)
 ĐangChạy --> ĐangChạy_CóĐặtTrước: Đặt trước 1 nút (giữ chỗ)
 ĐangChạy_CóĐặtTrước --> ĐangChạy: Hủy đặt trước (giải phóng 100%)
 ĐangChạy --> Trống: Xong / hủy (hoàn 50%)
 ĐangChạy_CóĐặtTrước --> ĐangChạy: Xong / hủy, nút đặt trước đủ tài nguyên nên tự bắt đầu
 ĐangChạy_CóĐặtTrước --> ChờTàiNguyên: Xong, nút đặt trước thiếu tài nguyên
 ChờTàiNguyên --> ĐangChạy: Đủ tài nguyên (tự bắt đầu)
 ChờTàiNguyên --> Trống: Người chơi hủy
~~~

| Trạng thái | Ý nghĩa | Tài nguyên |
|---|---|---|
| Trống | Không có job | |
| Đang chạy | Có job, thời điểm kết thúc đã khóa | Đã trừ, không bị cướp (D11.42) |
| Đặt trước | Một nút chờ sau job hiện tại | Vẫn thuộc số dư; phần **vượt ngưỡng bảo vệ** có thể bị cướp (D11.39, D11.42, D12.37) |
| Chờ tài nguyên | Đến lượt nhưng thiếu, ví dụ vì bị cướp | Không giữ chỗ thêm, tự bắt đầu khi đủ (D11.43) |

---

## 6. Lệnh và kiểm tra trên máy chủ

Mọi lệnh có `request_id` để chống gửi lặp. Gửi lại cùng `request_id` thì nhận lại kết quả cũ, không trừ hai lần.

| Lệnh | Kiểm tra | Kết quả | Lỗi |
|---|---|---|---|
| `research.start(slot, tech, level)` | Slot trống, đúng thời đại, đủ điều kiện (D12.15), tiền đề, cấp = cấp hiện tại + 1, đủ tài nguyên | Trừ chi phí, lưu `start_at`, `end_at` | `SLOT_BUSY`, `ERA_LOCKED`, `REQ_MISSING`, `PREREQ_MISSING`, `LEVEL_INVALID`, `INSUFFICIENT` |
| `research.queue(slot, tech, level)` | Slot đang chạy, chưa có đặt trước, các điều kiện như trên với giả định job hiện tại đã xong | Giữ chỗ | `QUEUE_FULL`, như trên |
| `research.cancel(slot)` | Có job | Hoàn 50%; nếu có đặt trước thì bắt đầu ngay | `NO_JOB` |
| `research.unqueue(slot)` | Có đặt trước | Giải phóng 100% | `NO_QUEUE` |
| `research.speedup(slot, item | gems)` | Có job, vật phẩm hoặc kim cương hợp lệ | Lùi `end_at` | `NO_JOB`, `INSUFFICIENT` |
| `research.finish_free(slot)` | Thời gian còn lại ≤ ngưỡng (D04.29) | Xong ngay | `ABOVE_THRESHOLD` |
| `research.state()` | | Chạy tính lười (§7), trả về trạng thái | |

Không có lệnh mua slot, mua nút hay đặt lại cây.

---

## 7. Tính lười (D12.34)

```
function settle(player, now):
  for slot in player.research_slots:
    loop:
      if slot.job and slot.job.end_at <= now:
        apply_effect(slot.job, at = slot.job.end_at)        # chỉ số liên tục có hiệu lực từ end_at
        t = slot.job.end_at; slot.job = null
        if slot.queued:
          if can_pay(slot.queued, at = t): start(slot.queued, start_at = t); slot.queued = null
          else: slot.state = WAITING_RESOURCES; break
        else: break
      else if slot.state == WAITING_RESOURCES and can_pay(slot.queued, at = now):
        start(slot.queued, start_at = now); slot.queued = null
      else: break
```
- `settle` chạy khi người chơi mở game, trước mọi lệnh, và trước khi tính sản lượng hay cướp. Nhờ vậy hiệu ứng như "kho +15%" được áp đúng thời điểm khi tính lại D11.
- Offline nhiều ngày cũng chỉ cần 1 vòng lặp cho mỗi slot, không cần tác vụ quét định kỳ.
- Thời gian dùng đồng hồ máy chủ (D12.45). Máy chỉ hiển thị `end_at − now_server`.

---

## 8. Dữ liệu

**Danh mục chung, có phiên bản** (D12.17, §15 của D12-Research):
```json
{
  "catalog_version": 3,
  "techs": [{
    "id": "KT1-04", "era": 1, "branch": "economy", "kind": "unlock", "max_level": 1,
    "prereqs": [{"id": "KT1-02", "level": 1}],
    "requirements": [{"type": "hq_level", "min": 3}],
    "levels": [{"level": 1, "time_s": 90,
                "cost": {"wood": 150, "stone": 120},
                "effects": [{"type": "build_queue_capacity", "add": 1}]}]
  }]
}
```
**Trạng thái người chơi** (Supabase, mỗi bảng một khóa chính):
| Bảng | Cột chính |
|---|---|
| `player_tech` | player_id, tech_id, level, completed_at |
| `research_slot` | player_id, slot_idx, tech_id, level, start_at, end_at, catalog_version, queued_tech_id, queued_level, state |
| `request_log` | player_id, request_id, result (giữ 24 giờ) |

- Lúc phát hành cấu hình, kiểm tra đồ thị tiền đề không có chu trình (DAG) và mọi nút đều có đường mở.
- Hồ sơ công khai chỉ đọc `max(era)` từ `player_tech` (D12.39).

---

## 9. Giao diện

| Màn | Nội dung |
|---|---|
| Cây | Tab 5 thời đại; tab kế tiếp hiển thị mờ (D12.43). Mỗi tab có 4 cột nhánh. Nút mở khóa có khung vàng; nút chỉ số tròn và hiện "cấp 2/3" |
| Trạng thái nút | Đã xong (✓), đang chạy (vòng tiến độ), đặt trước (đồng hồ cát), đủ điều kiện (sáng), thiếu điều kiện (tối, có biểu tượng khóa), xem trước (mờ) |
| Chi tiết nút | Hiệu ứng cấp này → cấp sau; chi phí, kèm số đang có (đỏ nếu thiếu); thời gian gốc và thực, ghi rõ từng khoản giảm; điều kiện ✓/✗, bấm để nhảy tới; nút Bắt đầu hoặc Đặt trước |
| Thanh slot | 1–2 slot ở đầu màn hình, đếm ngược theo giờ máy chủ; nút tăng tốc; nút "Xong miễn phí" khi dưới ngưỡng |
| Tổng hợp | Mỗi chỉ số hiện "+30% / trần 50%", bấm để lọc các nút liên quan (D12.47) |
| Hủy | Hộp xác nhận một lần: "Hủy và nhận lại 1.360 gỗ, 1.090 đá (50%)?" (D12.46) |
| Ngoài cây | Chấm đỏ trên Học viện khi có slot trống hoặc job đã xong. Thông báo đẩy mặc định tắt (D12.24) |

Màn hình ngang điện thoại, mọi vùng bấm tối thiểu 44 pt. Không có nhãn "nên làm" (D12.10).

---

## 10. Liên kết với hệ khác

| Hệ | D12 cung cấp | D12 nhận |
|---|---|---|
| D04 Công trình | Hàng chờ xây +, chuyên môn | Học viện dùng thợ để nâng; luật D04.26, D04.35 |
| D07 Di truyền | Phân tích gen, slot ấp | Điều kiện "có rồng trưởng thành" |
| D08 Tiến hóa | Đáp ứng điều kiện "nghiên cứu" | Điều kiện "có rồng cấp X" cho nút hiếm |
| D10 Kỹ năng | Mở điều kiện học | Không bao giờ tăng cấp kỹ năng |
| D11 Kinh tế | Sản lượng, kho, khai thác | Chi phí, cướp theo D11.39–43 |
| D13/D14 | Khả năng, chỉ số chiến đấu có trần | Nội dung nhánh Chiến đấu |
| D15 Bản đồ | Vùng, loại nguồn mới | Nội dung nhánh Khám phá |
| D16 Liên minh | (Cây riêng) | Giúp giảm thời gian (D12.05) |
| D20 Tiến trình | Huy hiệu thời đại, nhiệm vụ đầu | Lịch sự kiện, mốc thời đại |
| GEN-REGION-COMPLIANCE | Không có tính năng nào cần tắt theo khu vực | Giới hạn giờ chơi chỉ tính lúc đăng nhập (D12.44) |

---

## 11. Trường hợp biên

1. **Lên thời đại mới khi đang nghiên cứu nút thời đại cũ**: thời gian đã khóa lúc bắt đầu nên không giảm thêm. Giảm 50% chỉ áp cho lần bắt đầu sau.
2. **Nâng Học viện xong giữa chừng**: không đổi job đang chạy (D12.09).
3. **Đặt trước nút có tiền đề là chính job đang chạy**: cho phép, vì lúc kiểm tra coi job hiện tại là đã xong.
4. **Hủy job đang chạy trong khi có đặt trước**: nút đặt trước bắt đầu ngay, nếu không đủ tiền đề thì bị trả lại 100%.
5. **Bị cướp làm thiếu tài nguyên của nút đặt trước**: chuyển sang chờ tài nguyên, không âm kho, không tự hủy.
6. **Đổi phiên bản cấu hình khi job đang chạy**: tạm thời giữ số cũ theo `catalog_version` của job. Luật chính thức chờ D12.48.
7. **Nút bị xóa hay đổi tiền đề qua cập nhật**: người chơi giữ cấp đã có, không mất hiệu ứng. Chờ D12.48.
8. **Hai máy cùng gửi lệnh bắt đầu**: khóa theo hàng `research_slot`; lệnh thứ hai nhận `SLOT_BUSY`.
9. **Tăng tốc vượt quá thời gian còn lại**: không hoàn phần vật phẩm thừa. Giao diện cảnh báo trước khi dùng.
10. **Tắt mô-đun liên minh theo khu vực**: không có nút nào bị khóa. Cây liên minh bị ẩn.
11. **Hồ sơ giới hạn giờ chơi hết giờ**: job vẫn xong đúng giờ; lần đăng nhập sau `settle` sẽ cộng hiệu ứng.
12. **Hệ thống sản lượng đọc chỉ số giữa hai lần `settle`**: luôn gọi `settle` trước, nên kho được tính lại đúng từ `end_at`.
13. **Kho bị giảm sức chứa**: không có nút nào làm giảm sức chứa, nên không phát sinh tài nguyên vượt kho.
14. **Đổi giờ trên điện thoại**: không ảnh hưởng, đồng hồ chỉ hiển thị.

---

## 12. Số liệu đo lường (chờ D12.49)
Đề xuất ghi lại, không gắn danh tính: thời điểm hoàn thành mỗi thời đại tính từ lúc vào thời đại; tỷ lệ thời gian Học viện trống; tỷ lệ job được tăng tốc và nguồn tăng tốc (vật phẩm hay kim cương); top 10 nút bị hủy. Ngưỡng cảnh báo cân bằng: Học viện trống hơn 30% thời gian ở thời đại I–II (thời gian quá ngắn), hoặc hơn 40% job thời đại IV–V được tăng tốc bằng kim cương (thời gian quá dài).

## 13. Rủi ro và cách giảm
| Rủi ro | Cách giảm |
|---|---|
| Cuối game quá dài, như các game 4X | Trần 48 giờ mỗi cấp, giảm thời gian thời đại cũ, theo dõi §12 |
| Chỉ số cộng dồn làm vỡ kinh tế | Trần theo từng loại chỉ số, không nhân, không đếm trùng |
| Đặt trước để giấu tài nguyên | Phần đặt trước vẫn bị cướp như số dư (D11.42) |
| Lạm dụng tăng tốc trả tiền | Giới hạn tinh thể theo ngày; không bán slot; sự kiện không giảm giá kim cương |
| Tiền đề chéo nhánh gây kẹt | Kiểm tra DAG lúc phát hành cấu hình; thời đại I chỉ có 1 tiền đề chéo |

## 14. Nguồn
- [Allclash: Rise of Kingdoms Academy research guide](https://www.allclash.com/rise-of-kingdoms-academy-research-guide-best-path/)
- [Supercell: Cost and time reductions, December 2023](https://supercell.com/en/games/clashofclans/blog/news/cost-and-time-reductions-december-2023/)
- [ironSource LevelUp: Density of goals](https://medium.com/ironsource-levelup/density-of-goals-2620113518bc)
- [Báo cáo nghiên cứu tham khảo 2026-12-05](../Research/RESEARCH_2026-12-05.md) (số liệu phiên chơi GameAnalytics, 4X trên Game Developer)

Chưa kiểm thử trên Unity hay backend. Tài liệu này chỉ là thiết kế.
