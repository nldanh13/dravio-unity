# D04 — Công trình và thợ xây: đặc tả chi tiết và số liệu

**Tài liệu bổ trợ cho [D04-Buildings.md](D04-Buildings.md) | 2026-12-05.** Không thêm quyết định mới. Tài liệu diễn giải D04.01–50 và cải tiến D04.14 thành danh mục công trình, công thức tốc độ thợ, hỗ trợ của rồng, tăng tốc, ngưỡng miễn phí, hàng chờ, chuyên môn, dữ liệu và kiểm thử. Chi phí và thời gian nhà chính, công trình kinh tế lấy từ [bảng số liệu gốc](../Appendix/NUMBERS_BASELINE.md). Mọi con số là **đề xuất để chơi thử**, chốt ở D24.

---

## 1. Danh mục công trình

| Công trình | Nhóm | Ô | Mở ở nhà chính | Số lượng | Cấp tối đa | Xây cấp 1 | Thời gian cấp 1 |
|---|---|---|---:|---:|---|---|---|
| Nhà chính | Quản lý | 5 × 5 | Có sẵn | 1 | 25 | | |
| Nhà thợ xây | Quản lý | 2 × 2 | Có sẵn | 1 | Không cấp (D04.16) | | |
| Tổ rồng | Rồng | 3 × 3 | Có sẵn | 1 | = nhà chính | | |
| Nông trại | Kinh tế | 3 × 3 | 1 (tân thủ) | 1; 2 từ nhà chính 10 | = nhà chính | Miễn phí lần đầu | Xong ngay |
| Xưởng gỗ | Kinh tế | 3 × 3 | 1 | 1 | = nhà chính | 250 vàng | 1 phút |
| Mỏ đá | Kinh tế | 3 × 3 | 1 | 1 | = nhà chính | 250 vàng, 100 gỗ | 1 phút |
| Mỏ vàng | Kinh tế | 3 × 3 | 1 | 1; 2 từ nhà chính 18 | = nhà chính | 200 gỗ, 100 đá | 1 phút |
| Kho cơ bản | Kinh tế | 3 × 3 | 1 | 1 | = nhà chính | 300 vàng, 300 gỗ | 2 phút |
| Học viện | Nghiên cứu | 4 × 4 | 2 | 1 | = nhà chính | 400 vàng, 300 gỗ | 2 phút |
| Công trình tinh thể | Kinh tế | 3 × 3 | 10 | 1 | = nhà chính | 10.000 vàng, 8.000 đá | 4 giờ |
| Kho tinh thể | Kinh tế | 2 × 2 | 10 | 1 | = nhà chính | 8.000 vàng, 6.000 đá | 3 giờ |
| Phòng thủ, chiến đấu | Phòng thủ | | | | | Chờ D13/D14 | |
| Bến viễn chinh, khai thác | Khám phá | | | | | Chờ D15 | |
| Chợ, liên minh | Xã hội | | | | | Chờ D16/D17 | |

- Công trình thứ hai (nông trại #2, mỏ vàng #2) có giá xây bằng cấp 1 nhân hệ số thời đại (IMP §7): nông trại #2 khoảng 4,5 × (200 vàng, 150 gỗ) = 900 vàng, 680 gỗ; mỏ vàng #2 khoảng 17 × (200 gỗ, 100 đá) = 3.400 gỗ, 1.700 đá. Nâng #2 lên tới cấp của #1 được giảm 30%.
- Cấp tối đa của mọi công trình không vượt cấp nhà chính (D04.10).

### 1.1 Chi phí nâng cấp (cấp L lên L+1)
Lấy `G(L) = 800 × 1,38^(L−1)`, tức giá vàng nâng nhà chính ở cùng cấp, và `T(L)` là thời gian nâng nhà chính ở cùng cấp (bảng gốc §2).

| Công trình | Tài nguyên | Thời gian |
|---|---|---|
| Mỏ vàng | Gỗ 0,4 G, đá 0,4 G | 0,5 T |
| Nông trại | Vàng 0,4 G, gỗ 0,3 G | 0,5 T |
| Xưởng gỗ | Vàng 0,4 G, đá 0,3 G | 0,5 T |
| Mỏ đá | Vàng 0,4 G, gỗ 0,3 G | 0,5 T |
| Kho cơ bản | Vàng 0,3 G, gỗ 0,3 G, đá 0,3 G | 0,5 T |
| Công trình/kho tinh thể | Vàng 0,4 G, đá 0,4 G, tinh thể 0,02 G | 0,5 T |
| Học viện | Vàng 0,4 G, gỗ 0,4 G (thêm tinh thể 0,02 G từ cấp 10) | 0,6 T |
| Tổ rồng | Vàng 0,3 G, thức ăn 0,4 G | 0,5 T |

**Ví dụ** (làm tròn):
| Cấp | Nông trại: vàng / gỗ | Học viện: vàng / gỗ / tinh thể | Tổ rồng: vàng / thức ăn | Thời gian (0,5 T) |
|---|---|---|---|---|
| 1 → 2 | 320 / 240 | 320 / 320 / 0 | 240 / 320 | 30 giây |
| 5 → 6 | 1.160 / 870 | 1.160 / 1.160 / 0 | 870 / 1.160 | 30 phút |
| 10 → 11 | 5.810 / 4.360 | 5.810 / 5.810 / 290 | 4.360 / 5.810 | 4 giờ |
| 15 → 16 | 29.100 / 21.800 | 29.100 / 29.100 / 1.450 | 21.800 / 29.100 | 9 giờ |
| 20 → 21 | 145.000 / 109.000 | 145.000 / 145.000 / 7.270 | 109.000 / 145.000 | 21 giờ |
| 24 → 25 | 528.000 / 396.000 | 528.000 / 528.000 / 26.400 | 396.000 / 528.000 | 36 giờ |

---

## 2. Thợ xây (D04.12–19)

### 2.1 Mở thợ
| Thợ | Cách mở | Ghi chú |
|---:|---|---|
| 1–2 | Có sẵn | |
| 3 | Hoàn thành Hành trình đầu tiên, hoặc nhà chính 4 | IMP §1 |
| 4 | 250 kim cương | |
| 5 | 750 kim cương | Sau thợ 4 |

### 2.2 Nhiều thợ cùng một dự án (D04.17–18)
| Số thợ trên dự án | Hệ số tốc độ | Thời gian còn lại so với 1 thợ |
|---:|---:|---:|
| 1 | 1,00 | 100% |
| 2 | 1,60 | 63% |
| 3 | 2,00 | 50% |
| 4 | 2,25 | 44% |
| 5 | 2,40 | 42% |

- Thêm hoặc rút thợ giữa chừng: máy chủ chốt tiến độ tại thời điểm đổi, rồi tính lại thời điểm xong.
- Rút hết thợ thì tạm dừng, giữ tiến độ (D04.19).
- Ví dụ: nâng nhà chính 17 → 18 mất 24 giờ với 1 thợ, 15 giờ với 2 thợ, 12 giờ với 3 thợ. Người chơi tự cân nhắc giữa dồn thợ vào một việc và chạy nhiều việc song song.

### 2.3 Rồng hỗ trợ (D04.20–23)
| Thông số | Giá trị |
|---|---|
| Số rồng mỗi dự án | 1 (D04.21) |
| Tăng tốc | +10% đến +40%, theo năng lực xây dựng của rồng (D05 chi tiết) |
| Tiêu năng lượng | 5 năng lượng mỗi giờ; năng lượng tối đa 100 (D06 chi tiết) |
| Hết năng lượng | Rồng dừng hỗ trợ, thợ vẫn làm (D04.22) |
| Tự luân chuyển | Khi năng lượng dưới 15, tự đổi sang rồng rảnh có năng lượng ≥ 60, nếu người chơi bật |
| Trần tổng tốc độ | Hệ số thợ × (1 + hỗ trợ rồng) × (1 + nghiên cứu) ≤ 3,0 |

---

## 3. Tăng tốc và ngưỡng miễn phí (D04.28–29)

### 3.1 Ngưỡng hoàn thành miễn phí
| Nhà chính | 1–4 | 5–9 | 10–17 | 18–24 | 25 |
|---|---:|---:|---:|---:|---:|
| Ngưỡng | 5 phút | 10 phút | 15 phút | 20 phút | 30 phút |

Áp cho xây, nâng cấp và nghiên cứu (D12.05). Khi thời gian còn lại dưới ngưỡng, nút "Xong" miễn phí xuất hiện.

### 3.2 Giá kim cương để xong ngay
| Thời gian còn lại | 1 phút | 15 phút | 1 giờ | 3 giờ | 8 giờ | 24 giờ | 72 giờ |
|---|---:|---:|---:|---:|---:|---:|---:|
| Kim cương | 1 | 8 | 20 | 45 | 90 | 200 | 480 |
Giữa các mốc thì nội suy tuyến tính, làm tròn lên. Mỗi lần dùng kim cương có hộp xác nhận nếu giá ≥ 50.

### 3.3 Vật phẩm tăng tốc (dùng chung với nghiên cứu, D12.40)
| Vật phẩm | Giảm | Nguồn chính |
|---|---|---|
| Tăng tốc 5 phút | 5 phút | Nhiệm vụ ngày |
| Tăng tốc 15 phút | 15 phút | Nhiệm vụ ngày, thành tựu |
| Tăng tốc 1 giờ | 1 giờ | Rương nhiệm vụ ngày, sự kiện |
| Tăng tốc 3 giờ | 3 giờ | Sự kiện, thành tựu |
| Tăng tốc 8 giờ | 8 giờ | Sự kiện |
| Tăng tốc 24 giờ | 24 giờ | Sự kiện lớn, mốc tiến trình |
Người chơi đều đặn nhận khoảng 1–1,5 giờ tăng tốc mỗi ngày (đề xuất, chốt D20).

### 3.4 Hủy (D04.27, D04.35)
Hoàn 50% mỗi tài nguyên, **làm tròn xuống**. Mục trong hàng chờ chưa bắt đầu thì giải phóng 100%.

---

## 4. Hàng chờ xây (D04.34–39)

| Thông số | Giá trị |
|---|---|
| Sức chứa cơ bản | 2 mục |
| Nghiên cứu KT1-04 (thời đại I) | +1 (tổng 3) |
| Nghiên cứu KT2-05 (thời đại II) | +1 (tổng 4) |
| Nghiên cứu "Sổ điều phối thợ III" (thời đại IV) | +1 (tổng 5) |
| Giữ chỗ | 100% tài nguyên khi xếp (D11.41); phần vượt ngưỡng bảo vệ vẫn có thể bị cướp (D11.42) |
| Thứ tự | Người chơi kéo thả để đổi ưu tiên (D04.37) |
| Thợ tự nhận việc | Bật thì thợ rảnh tự lấy mục đầu hàng chờ đủ điều kiện (D04.36) |
| Cấp mục tiêu | Chọn "lên cấp 8" thì hàng chờ thêm từng cấp 5 → 6 → 7 → 8; mỗi cấp chiếm 1 mục (D04.39) |
| Thiếu tài nguyên vì bị cướp | Mục chuyển sang "chờ tài nguyên", các mục sau đủ điều kiện vẫn chạy trước (D11.43) |

---

## 5. Chuyên môn công trình (D04.31–33)

Mở bằng nghiên cứu KT2-01 (thời đại II); cấp 2 mở ở thời đại IV. Mỗi công trình chọn **1 trong 2** chuyên môn và đổi được bất cứ lúc nào.

| Công trình | Chuyên môn A | Chuyên môn B |
|---|---|---|
| Nông trại, mỏ vàng, xưởng gỗ, mỏ đá | **Thâm canh**: sản lượng +15% (cấp 2: +25%) | **Kho đệm lớn**: đệm nội bộ 8 → 12 giờ (cấp 2: 16 giờ), sản lượng giữ nguyên |
| Công trình tinh thể | Sản lượng +15% (+25%) | Đệm 24 → 36 giờ (48 giờ) |
| Kho cơ bản | **Ưu tiên**: ngưỡng bảo vệ của 1 tài nguyên chọn trước +20% (+35%) | **Cân bằng**: cả 4 tài nguyên +8% (+12%) |
| Tổ rồng | Tốc độ ấp +10% (+20%) | Kho trứng +4 (+8) |
| Học viện | Thời gian nghiên cứu −5% (−10%), tính trong trần 60% của D12 | Ngưỡng hoàn thành miễn phí của nghiên cứu +5 phút (cấp 2: +10 phút) |

- Đổi chuyên môn: tốn **20%** giá nâng cấp hiện tại của công trình và **2 giờ** (thời đại II–III) hoặc **6 giờ** (IV–V); không cần thợ. Chuyên môn cũ chạy đầy đủ đến khi đổi xong (D04.33).
- Kho đệm lớn giúp người chơi ít online vẫn không phí sản lượng khi ngủ; Thâm canh dành cho người online thường xuyên. Đây là lựa chọn phong cách chơi, không có lựa chọn nào luôn tốt hơn.
- Nguyên tố chức năng (D04.31) không cộng sản xuất (D09.32–33); chỉ áp cho công trình phòng thủ, chờ D14.

---

## 6. Dữ liệu và lệnh

| Bảng | Cột chính |
|---|---|
| `building` | building_id, player_id, def_id, level, specialization, spec_job_end_at |
| `build_job` | job_id, building_id, target_level, start_at, progress_s, rate, end_at, state |
| `job_builder` | job_id, builder_idx |
| `job_dragon` | job_id, dragon_id |
| `build_queue` | player_id, position, def_id/building_id, target_level, reserved (json) |

| Lệnh | Kiểm tra | Lỗi |
|---|---|---|
| `build.start(def, pos)` / `build.upgrade(id)` | Nhà chính đủ, chưa vượt số lượng, tài nguyên, ≥ 1 thợ rảnh, ô hợp lệ | `HQ_LOW`, `LIMIT`, `INSUFFICIENT`, `NO_BUILDER`, `INVALID_POS` |
| `build.assign(job, builders[])` | Thợ thuộc người chơi; không đang ở job khác (hoặc rút từ job khác) | `BUILDER_BUSY` |
| `build.support(job, dragon)` | Rồng rảnh, năng lượng > 0, đúng tuổi (D06.31) | `DRAGON_BUSY`, `NO_ENERGY` |
| `build.queue(...)` / `build.reorder(...)` | Hàng chờ còn chỗ | `QUEUE_FULL` |
| `build.cancel(job)` | Có job | Hoàn 50% |
| `build.speedup(job, item/gems)` / `build.finish_free(job)` | Như D12 §6 | |
| `building.specialize(id, spec)` | Đã mở nghiên cứu | `LOCKED` |

Tiến độ tính lười như D12 §7: lưu `progress_s` và `rate` tại mỗi lần thay đổi thợ hay rồng.

## 7. Trường hợp biên
1. **Rồng hỗ trợ hết năng lượng lúc offline**: máy chủ tính thời điểm năng lượng về 0 và đổi `rate` tại đúng thời điểm đó.
2. **Hai job cùng xong một giây**: xử lý theo `end_at`, rồi theo `job_id`.
3. **Nâng kho xong làm ngưỡng bảo vệ tăng trong lúc đang bị tấn công**: trận dùng ngưỡng lúc bắt đầu trận (D14).
4. **Rút thợ khỏi job nhà chính để làm job ngắn**: job nhà chính tạm dừng, giữ tiến độ, không hoàn tiền.
5. **Cấp mục tiêu vượt cấp nhà chính**: chỉ xếp tới cấp bằng nhà chính hiện tại; phần còn lại báo "cần nhà chính X".

## 8. Kiểm thử chấp nhận
- Hệ số 2/3/4/5 thợ đúng bảng §2.2; tổng tốc độ không vượt 3,0.
- Rút hết thợ thì job dừng; thêm lại thợ thì tiếp tục đúng tiến độ.
- Ngưỡng miễn phí đúng theo cấp nhà chính.
- Giá kim cương: 1 giờ = 20, 24 giờ = 200; giữa mốc nội suy.
- Hủy hoàn 50% làm tròn xuống; hàng chờ hủy trả 100%.
- Hàng chờ tối đa 5 sau 3 nghiên cứu; không vượt.
- Đổi chuyên môn: chuyên môn cũ chạy tới khi xong.
- Công trình thứ hai không xây được trước nhà chính 10 (nông trại) và 18 (mỏ vàng).
