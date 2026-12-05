# D05 — Rồng: đặc tả chi tiết và số liệu

**Tài liệu bổ trợ cho [D05-Dragons.md](D05-Dragons.md) | 2026-12-05.** Không thêm quyết định mới. Tài liệu diễn giải D05.01–50 (đọc theo D01, D08, D09, D10 như ghi chú đầu D05) thành số liệu độ hiếm, cấp và EXP, chỉ số, năng lực công việc, trần đàn, thả rồng, rồng đại diện, trang bị, dữ liệu và kiểm thử. Số liệu kinh tế dùng [bảng số liệu gốc](../Appendix/NUMBERS_BASELINE.md). Mọi con số là **đề xuất để chơi thử**, chốt ở D24.

---

## 1. Nguyên tắc cân bằng

| Nguyên tắc | Cách thể hiện bằng số | Quyết định |
|---|---|---|
| Độ hiếm không quyết định tuyệt đối | Chênh lệch chỉ số giữa Common và Primordial cùng cấp **tối đa 25%**; chênh lệch trần cấp **10 cấp** | D05.04 |
| Rồng phổ biến đầu tư tốt vẫn có giá trị | Common cấp tối đa (52) mạnh hơn Legendary cấp 40 | D05.04 |
| Cấp là trục đầu tư chính | Mỗi cấp +4% chỉ số nền | D05.09 |
| Thức ăn là tài nguyên nuôi lớn | 1 thức ăn = 1 EXP | D05.10, D02.16 |

---

## 2. Độ hiếm (D05.03–05)

| Độ hiếm | Màu khung | Hệ số chỉ số | Trần cấp nền | Ô khảm trang bị tối đa | Tỷ lệ nền khi lai hai bố mẹ Common* |
|---|---|---:|---:|---:|---:|
| Common | Xám | 1,00 | 40 | 1 | 70% |
| Uncommon | Xanh lá | 1,04 | 42 | 1 | 22% |
| Rare | Xanh dương | 1,08 | 44 | 2 | 6,5% |
| Epic | Tím | 1,12 | 46 | 2 | 1,3% |
| Legendary | Cam | 1,16 | 48 | 3 | 0,2% |
| Mythic | Đỏ | 1,20 | 50 | 3 | 0% (chỉ qua tiến hóa, D08) |
| Primordial | Cầu vồng | 1,25 | 50 | 3 | 0% (điều kiện đặc biệt, D08.14) |

\* Tỷ lệ thực tế phụ thuộc độ hiếm và gen của bố mẹ, tính ở [D07 chi tiết](D07-Genetics-Detail.md). Nếu một nguồn trả tiền có kết quả ngẫu nhiên, phải công bố xác suất theo khu vực (GEN-REGION-COMPLIANCE).

---

## 3. Cấp và EXP (D05.09–10)

### 3.1 Trần cấp
`trần = trần_nền(độ hiếm) + 2 × số_lần_tiến_hóa_đã_làm + điều_chỉnh_tiềm_năng(−2…+2)`

| Ví dụ | Trần |
|---|---:|
| Common, chưa tiến hóa, tiềm năng trung bình | 40 |
| Common, tiến hóa 6 lần (3 nền + 3 mở rộng, IMP §3), tiềm năng tốt | 54 |
| Epic, tiến hóa 3 lần | 52 |
| Primordial, tiến hóa 6 lần, tiềm năng tốt | 64 |

### 3.2 EXP để lên cấp
`EXP(n → n+1) = làm_tròn(50 × n^1,7)`

| Lên cấp | EXP | Tổng từ cấp 1 | Thức ăn tương đương | Giờ sản lượng 1 nông trại cùng thời đại |
|---|---:|---:|---:|---|
| 1 → 2 | 50 | 50 | 50 | Lần cho ăn đầu (D02.16) |
| 4 → 5 | 528 | 1.064 | 1.064 | ~3,5 giờ (cấp 1) |
| 9 → 10 | 2.095 | 8.064 | 8.064 | ~14 giờ (cấp 5) |
| 19 → 20 | 7.462 | 56.297 | 56.297 | ~42 giờ (cấp 10) |
| 29 → 30 | 15.313 | 172.200 | 172.200 | ~57 giờ (cấp 15) |
| 39 → 40 | 25.338 | 378.762 | 378.762 | ~76 giờ (cấp 18) |
| 49 → 50 | 37.351 | 696.638 | 696.638 | ~44 giờ (cấp 25) |
| 59 → 60 | 51.218 | 1.144.930 | 1.144.930 | ~72 giờ (cấp 25) |

### 3.3 Nguồn EXP
| Nguồn | EXP | Ghi chú |
|---|---|---|
| Cho ăn | 1 EXP mỗi 1 thức ăn | Khi đã no (D06), thức ăn vẫn nhận làm "bồi dưỡng", chỉ cho EXP |
| Chiến đấu thắng | 30 × cấp vùng hoặc đối thủ, mỗi rồng tham gia | D13 chốt |
| Hỗ trợ xây, sản xuất | 10 EXP mỗi giờ làm việc | Theo D04, D11 |
| Khai thác, khám phá | 15 EXP mỗi giờ | D11, D15 |
| Huấn luyện | Chờ D13 | |
| Giao lưu với thủ lĩnh | 0 | D01.20 |
| EXP dư ở trần cấp | Không tích lũy | Giống D01.25 |

---

## 4. Chỉ số (D05.11–13)

### 4.1 Công thức
```
chỉ_số(L) = nền_vai_trò × (1 + 0,04 × (L − 1)) × hệ_số_độ_hiếm × hệ_số_gen(0,90…1,10) + điểm_phân_bổ
```

### 4.2 Nền theo vai trò chính (cấp 1, Common, gen trung bình)
| Vai trò | Máu | Tấn công | Phòng thủ | Tốc độ |
|---|---:|---:|---:|---:|
| Tấn công | 400 | 60 | 25 | 12 |
| Phòng thủ | 600 | 35 | 45 | 9 |
| Hỗ trợ | 450 | 40 | 30 | 11 |
| Khám phá | 420 | 40 | 28 | 14 |
| Sản xuất | 420 | 35 | 30 | 10 |

Chỉ số chiến đấu cụ thể (sát thương, khắc chế nguyên tố) chốt ở D13; D09.40 giới hạn nguyên tố chỉ bổ trợ chiến đấu.

### 4.3 Ví dụ so sánh
| Rồng | Cấp | Tấn công |
|---|---:|---:|
| Common vai trò Tấn công | 40 | 60 × 2,56 × 1,00 = 154 |
| Common, đã tiến hóa 6 lần | 52 | 60 × 3,04 = 182 |
| Legendary | 40 | 60 × 2,56 × 1,16 = 178 |
| Legendary | 48 | 60 × 2,88 × 1,16 = 200 |
| Primordial | 64 | 60 × 3,52 × 1,25 = 264 |

### 4.4 Điểm phân bổ
- Nhận **1 điểm mỗi cấp** từ cấp 2. Mỗi điểm cộng: máu +8, tấn công +1,2, phòng thủ +0,9 hoặc tốc độ +0,25.
- Reset (D05.13): lần đầu miễn phí; các lần sau 100 kim cương, hoặc 1 "Lọ quên lãng" (vật phẩm nhận từ sự kiện, thành tựu). Reset chỉ trả lại điểm đã phân bổ thủ công.

---

## 5. Năng lực công việc (D05.14–17)

Mỗi rồng có 4 năng lực, đánh giá 1–5 sao, do loài, gen và vai trò quyết định. Không phụ thuộc nguyên tố (D09.32–33).

| Sao | Hỗ trợ xây (D04) | Hỗ trợ sản xuất (D11) | Sức tải khai thác | Tốc độ khai thác |
|---:|---:|---:|---:|---:|
| 1 | +10% | +10% | 100 | ×1,0 |
| 2 | +17% | +20% | 150 | ×1,15 |
| 3 | +25% | +30% | 200 | ×1,3 |
| 4 | +32% | +40% | 250 | ×1,45 |
| 5 | +40% | +50% | 300 | ×1,6 |

- Sức tải là **đơn vị hàng mỗi cấp rồng**: tổng sức tải = giá trị bảng × cấp. Ví dụ rồng 4 sao cấp 20 chở 5.000 đơn vị (chi tiết D11 chi tiết).
- Tiêu năng lượng khi làm việc: xây 5/giờ, sản xuất 4/giờ, khai thác 6/giờ (D06 chi tiết).
- Một nhiệm vụ chủ động mỗi lúc (D05.15).

---

## 6. Sức chứa đàn (D05.18–20; IMP §6)

| Nhà chính | 1 | 3 | 5 | 8 | 10 | 13 | 15 | 18 | 20 | 23 | 25 |
|---|---|---|---|---|---|---|---|---|---|---|---|
| Trần rồng | 4 | 6 | 10 | 13 | 16 | 20 | 23 | 28 | 31 | 35 | 40 |

Tính cả rồng đi xa; trứng chưa nở không tính. Kho trứng ở [D07 chi tiết](D07-Genetics-Detail.md).

## 7. Thả rồng về tự nhiên (D05.18 cải tiến)

`nhận = hệ_số_tuổi × cấp × (20 thức ăn + 10 vàng) × hệ_số_thời_đại`

| Giai đoạn tuổi (D06) | Hệ số tuổi |
|---|---:|
| Non | 0,5 |
| Thiếu niên | 0,8 |
| Trưởng thành, già | 1,0 |

Hệ số thời đại: I 1; II 2; III 4,5; IV 17; V 53 (giống chướng ngại, D03 chi tiết). Ví dụ: rồng trưởng thành cấp 20 ở thời đại III nhận 1.800 thức ăn và 900 vàng, thấp hơn nhiều so với chi phí lai trung bình (D07 chi tiết), nên không thành vòng farm.
Thêm 1 vật phẩm nhỏ ngẫu nhiên từ danh sách cố định (ví dụ tăng tốc 5 phút) với rồng từ Rare trở lên. Không hoàn kim cương, Tinh hoa Tiến hóa hay sách kỹ năng đã dùng.

## 8. Rồng đại diện (D05.29–31)
| Thông số | Giá trị |
|---|---|
| Số lượng | 1 |
| Đổi | Thời gian chờ 24 giờ, không điều kiện khác |
| Lợi ích | Hiện trên hồ sơ và khung avatar; được đi cạnh thủ lĩnh khi dạo đảo. Không chỉ số, không EXP thêm |

---

## 9. Trang bị (D05.32–40)

### 9.1 Ô trang bị
| Ô | Mở khi rồng đạt cấp | Chỉ số chính |
|---|---:|---|
| Đầu (sừng, mão) | 5 | Tấn công |
| Cổ (vòng) | 15 | Máu |
| Thân (giáp vảy) | 25 | Phòng thủ |
| Vuốt (bọc vuốt) | 35 | Tốc độ, hoặc tấn công |

Trang bị không hiện trên mô hình 3D (D05.38). Không có độ bền (D05.36).

### 9.2 Độ hiếm trang bị
| Độ hiếm | Chỉ số chính cấp +0 (ô Đầu) | Số dòng phụ | Ô khảm |
|---|---:|---:|---:|
| Common | +8 tấn công | 0 | 0 |
| Uncommon | +11 | 1 | 0 |
| Rare | +15 | 1 | 1 |
| Epic | +20 | 2 | 1 |
| Legendary | +26 | 2 | 2 |
| Mythic | +33 | 3 | 2 |
| Primordial | +41 | 3 | 3 |

Số ô khảm thực tế = min(ô của trang bị, ô tối đa theo độ hiếm của rồng §2).

### 9.3 Cường hóa (D05.34–35)
| Bậc | Tỷ lệ thành công | Khi thất bại | Chỉ số chính mỗi bậc | Chi phí (vàng × hệ số thời đại; đá cường hóa) |
|---|---:|---|---:|---|
| +1 → +10 | 100% | | +6% | 200 × bậc; 1 |
| +11 | 80% | Giữ bậc, tích lũy +10% cho lần sau | +8% | 2.500; 3 |
| +12 | 70% | Như trên | +8% | 3.000; 3 |
| +13 | 60% | Như trên | +8% | 3.500; 4 |
| +14 | 50% | Như trên | +8% | 4.000; 4 |
| +15 | 40% | Như trên | +10% | 5.000; 5 |
| +16 → +20 | 35%, 30%, 25%, 20%, 15% | Như trên | +10% | 6.000 → 10.000; 6 → 10 |

- Tích lũy (bảo hộ) cộng dồn đến 100%, tức là luôn thành công sau tối đa vài lần thất bại. Ví dụ ở +20 (15%) cần tối đa 10 lần thử.
- Không bao giờ tụt bậc hay vỡ trang bị.
- Nâng độ hiếm trang bị: dùng 3 trang bị cùng ô và cùng độ hiếm → 1 trang bị độ hiếm cao hơn. Giữ bậc cường hóa cao nhất trong 3 cái.
- Khảm: ngọc +2% đến +8% một chỉ số; tháo ngọc miễn phí.

### 9.4 Chuyển và preset (D05.37–40)
- Chuyển trang bị giữa rồng: miễn phí khi ở đảo; giữ cường hóa và khảm; kiểm tra cấp và ô.
- Preset trang bị: 3 preset mỗi rồng; 1 preset hoạt động; một vật phẩm không dùng cho 2 rồng cùng lúc. Đổi preset khi rồng đang làm nhiệm vụ: cho phép, trừ khi đang trong trận.

---

## 10. Danh hiệu và hồ sơ rồng (D05.48–50)
| Tab hồ sơ | Nội dung |
|---|---|
| Tổng quan | Tên, loài, độ hiếm, cấp/EXP, tuổi, vai trò, trạng thái, nhiệm vụ hiện tại |
| Chỉ số | 4 chỉ số chiến đấu, 4 năng lực công việc, điểm phân bổ |
| Nguyên tố, gen | Theo D07, D09 |
| Trang bị, kỹ năng | Theo §9 và D10 |
| Lịch sử, phả hệ | 3 đời trước và sau; tối đa 20 mốc quan trọng |

Danh hiệu rồng (ví dụ "Cựu binh 100 trận"): một danh hiệu hiển thị; lợi ích nếu có tối đa +2% một năng lực công việc, không cộng chỉ số chiến đấu (D05.48, đề xuất).

## 11. Dữ liệu
| Bảng | Cột chính |
|---|---|
| `dragon` | dragon_id, player_id, species_id, name, rarity, role, level, exp, born_at, evo_count, evo_extra_bought, potential_adj, alloc (json), active_task_id, released_at |
| `dragon_aptitude` | dragon_id, build, produce, carry, mine (1–5) |
| `equipment` | item_id, player_id, slot, rarity, enhance, pity_pct, substats (json), sockets (json), equipped_dragon_id |
| `equip_preset` | dragon_id, preset_idx, items (json), active |
| `representative` | player_id, dragon_id, changed_at |

## 12. Trường hợp biên
1. **Tiến hóa làm tăng trần cấp khi đang đủ EXP dư**: EXP dư không tích lũy (§3.3), nên tiến hóa chỉ mở chỗ cho EXP mới.
2. **Hạ trần do đổi cấu hình**: giữ cấp hiện có, chỉ chặn lên thêm.
3. **Thả rồng đang mặc trang bị**: tự tháo về túi (D05.18 cải tiến).
4. **Cường hóa khi mất mạng**: kết quả quay theo `request_id`; gửi lại nhận cùng kết quả, không quay lại.
5. **Rồng đại diện bị thả**: không cho thả rồng đại diện (D05.18).

## 13. Kiểm thử chấp nhận
- Chênh lệch chỉ số cùng cấp giữa Common và Primordial đúng 25%.
- EXP đúng công thức; ở trần thì EXP không tăng.
- Rồng 3 sao hỗ trợ xây tăng tốc đúng 25%.
- Cường hóa +11 thất bại thì lần sau là 90%; không bao giờ tụt bậc.
- Thả rồng trả đúng công thức, không hoàn kim cương.
- Đổi đại diện trước 24 giờ bị từ chối.
