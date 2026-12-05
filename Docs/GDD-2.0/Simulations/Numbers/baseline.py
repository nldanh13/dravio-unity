"""Dravio GDD 2.0 — bảng số liệu gốc (đề xuất, chốt ở D24).
Chạy: python3 baseline.py > ../../Appendix/NUMBERS_BASELINE.md
"""
import math

def nice(x):
    if x < 100: return int(round(x))
    d = 10 ** (int(math.log10(x)) - 2)  # 3 chữ số có nghĩa
    return int(round(x / d) * d)

def vn(n):
    return f"{n:,}".replace(",", ".")

def dur(h):
    if h * 60 < 1: return f"{round(h * 3600)} giây"
    m = round(h * 60)
    if m < 60: return f"{m} phút"
    if m % 60 == 0 and m < 48 * 60: return f"{m // 60} giờ"
    if m < 48 * 60: return f"{m // 60} giờ {m % 60} phút"
    d, r = divmod(m // 60, 24)
    return f"{d} ngày" + (f" {r} giờ" if r else "")

ERA = lambda hq: 1 if hq < 5 else 2 if hq < 10 else 3 if hq < 18 else 4 if hq < 25 else 5
ISLAND = {1: 32, 2: 40, 3: 48, 4: 56, 5: 64}
HQ_TIME_H = [1/60, 5/60, 15/60, 30/60, 1, 2, 3, 4, 6, 8, 10, 12, 14, 16, 18, 20, 24, 30, 36, 42, 48, 54, 60, 72]
CAP_POINTS = {1: 4, 3: 6, 5: 10, 8: 13, 10: 16, 13: 20, 15: 23, 18: 28, 20: 31, 23: 35, 25: 40}

def dragon_cap(hq):
    ks = sorted(CAP_POINTS)
    best = max(k for k in ks if k <= hq)
    return CAP_POINTS[best]

def hq_cost(n):  # chi phí nâng n -> n+1
    g = 800 * 1.38 ** (n - 1)
    return dict(gold=nice(g), wood=nice(0.8 * g), stone=nice(0.6 * g) if n >= 2 else 0,
                crystal=nice(0.02 * g) if n >= 10 else 0)

PROD_BASE = dict(gold=300, food=300, wood=280, stone=220)
PROD_GROWTH = 1.18
def prod(res, lvl): return nice(PROD_BASE[res] * PROD_GROWTH ** (lvl - 1))
def crystal_prod(lvl): return nice(12 * PROD_GROWTH ** (lvl - 1))

def protect_hq(n): return nice(500 * 1.38 ** (n - 1))
def protect_store(l): return nice(700 * 1.38 ** (l - 1)) if l > 0 else 0

out = []
p = out.append
p("# Bảng số liệu gốc — GDD 2.0")
p("")
p("**Đề xuất để chơi thử, chốt ở D24.** Sinh tự động bằng [Simulations/Numbers/baseline.py](../Simulations/Numbers/baseline.py); muốn đổi số thì sửa hệ số trong script rồi chạy lại, không sửa tay bảng. Mọi tài liệu `*-Detail.md` dùng chung bảng này. Số làm tròn 3 chữ số có nghĩa.")
p("")
p("## 1. Hệ số chung")
p("| Hệ số | Giá trị | Ý nghĩa |")
p("|---|---|---|")
p("| Chi phí nhà chính | `800 × 1,38^(n−1)` vàng; gỗ 80%, đá 60% (từ cấp 2), tinh thể 2% (từ cấp 10) | Nâng từ cấp n lên n+1 |")
p("| Sản lượng | `cơ_sở × 1,18^(L−1)` mỗi giờ; cơ sở: vàng 300, thức ăn 300, gỗ 280, đá 220, tinh thể 12 | Công trình kinh tế cấp L, chưa tính rồng hỗ trợ và nghiên cứu |")
p("| Đệm nội bộ | 8 giờ sản lượng (tinh thể 24 giờ) | Đầy thì dừng (D11.17–18) |")
p("| Ngưỡng bảo vệ | `500 × 1,38^(n−1)` từ nhà chính + `700 × 1,38^(L−1)` từ kho cấp L | Mỗi tài nguyên cơ bản tính riêng (D11.10, D11.39). Thiết kế ≈ 1,5 lần chi phí nâng nhà chính cùng cấp |")
p("| Cấp tối đa công trình | Bằng cấp nhà chính | |")
p("| Chi phí nâng công trình kinh tế | 40% chi phí nhà chính cùng cấp, đổi sang tài nguyên khác loại sản xuất | §4 |")
p("| Thời gian nâng công trình kinh tế | 50% thời gian nhà chính cùng cấp | |")
p("")
p("## 2. Nhà chính")
p("| Cấp | Thời đại | Đảo | Trần rồng | Nâng lên cấp sau: vàng | gỗ | đá | tinh thể | thời gian |")
p("|---:|---|---|---:|---:|---:|---:|---:|---|")
tot_t = 0
for n in range(1, 26):
    e = ERA(n); isl = ISLAND[e]
    if n < 25:
        c = hq_cost(n); t = HQ_TIME_H[n - 1]; tot_t += t
        p(f"| {n} | {['I','II','III','IV','V'][e-1]} | {isl}×{isl} | {dragon_cap(n)} | {vn(c['gold'])} | {vn(c['wood'])} | {vn(c['stone'])} | {vn(c['crystal'])} | {dur(t)} |")
    else:
        p(f"| 25 | V | 64×64 | 40 | tối đa | | | | |")
p("")
p(f"Tổng thời gian nâng nhà chính 1 → 25 (chưa tăng tốc): **{dur(tot_t)}**. Thực tế bị giới hạn bởi tài nguyên; mục tiêu người chơi đều đặn đạt cấp 10 sau ~2 tuần, cấp 18 sau ~2 tháng, cấp 25 sau ~4–5 tháng.")
p("")
p("## 3. Sản lượng mỗi giờ theo cấp công trình")
p("| Cấp | Vàng | Thức ăn | Gỗ | Đá | Tinh thể | Đệm vàng (8 giờ) |")
p("|---:|---:|---:|---:|---:|---:|---:|")
for L in [1,2,3,4,5,6,8,10,12,15,18,20,22,25]:
    p(f"| {L} | {vn(prod('gold',L))} | {vn(prod('food',L))} | {vn(prod('wood',L))} | {vn(prod('stone',L))} | {vn(crystal_prod(L))} | {vn(nice(prod('gold',L)*8))} |")
p("")
p("Công trình tinh thể mở ở nhà chính 10 (thời đại III, cùng lúc nghiên cứu bắt đầu cần tinh thể). Nông trại #2 mở ở nhà chính 10, mỏ vàng #2 ở cấp 18 (D11.25).")
p("")
p("**Thời gian tích đủ vàng để nâng nhà chính** (cả 2 mỏ vàng cùng cấp với nhà chính, chưa tính thưởng, khai thác, cướp):")
p("| Nhà chính | Chi phí vàng | Sản lượng vàng/giờ | Giờ sản xuất | Thời gian nâng |")
p("|---:|---:|---:|---:|---|")
for n in [3,5,8,10,13,15,18,20,22,24]:
    mines = 2 if n >= 18 else 1
    g = prod('gold', n) * mines
    p(f"| {n} | {vn(hq_cost(n)['gold'])} | {vn(g)} | {f"{hq_cost(n)['gold']/g:.1f}".replace(".", ",")} | {dur(HQ_TIME_H[n-1])} |")
p("")
p("## 4. Nâng công trình kinh tế (cấp L → L+1)")
p("| Công trình | Tài nguyên trả |")
p("|---|---|")
p("| Mỏ vàng | Gỗ 40%, đá 40% của giá vàng nhà chính cấp L |")
p("| Nông trại | Vàng 40%, gỗ 30% |")
p("| Xưởng gỗ | Vàng 40%, đá 30% |")
p("| Mỏ đá | Vàng 40%, gỗ 30% |")
p("| Kho cơ bản | Vàng 30%, gỗ 30%, đá 30% |")
p("| Công trình/kho tinh thể | Vàng 40%, đá 40%, tinh thể 2% |")
p("")
p("| L → L+1 | Ví dụ mỏ vàng: gỗ | đá | Thời gian |")
p("|---:|---:|---:|---|")
for L in [1,2,3,5,8,10,13,15,18,20,24]:
    g = 800 * 1.38 ** (L - 1)
    p(f"| {L} → {L+1} | {vn(nice(0.4*g))} | {vn(nice(0.4*g))} | {dur(HQ_TIME_H[L-1]*0.5)} |")
p("")
p("## 5. Ngưỡng bảo vệ mỗi tài nguyên cơ bản")
p("| Nhà chính n = kho L | Từ nhà chính | Từ kho | Tổng | Chi phí vàng nâng nhà chính | Tỷ lệ |")
p("|---:|---:|---:|---:|---:|---:|")
for n in [1,3,5,8,10,13,15,18,20,22,24,25]:
    a = protect_hq(n); b = protect_store(n); c = hq_cost(min(n,24))['gold']
    p(f"| {n} | {vn(a)} | {vn(b)} | {vn(a+b)} | {vn(c)} | {f"{(a+b)/c:.1f}".replace(".", ",")}× |")
p("")
p("Tinh thể: ngưỡng = 5% ngưỡng vàng cùng cấp. Kim cương không bị cướp (D11.39).")
p("")
p("## 6. Thợ xây (IMP §1)")
p("| Thợ | Cách mở | Thời điểm |")
p("|---:|---|---|")
p("| 1–2 | Có sẵn | Phút 0 |")
p("| 3 | Hoàn thành Hành trình đầu tiên, hoặc nhà chính 4 | ~45–60 phút |")
p("| 4 | 250 kim cương | Bất kỳ |")
p("| 5 | 750 kim cương | Sau thợ 4 |")
p("")
p("## 7. Chi phí và thời gian nghiên cứu (D12)")
p("Chi phí gắn với sản lượng để nghiên cứu luôn chiếm khoảng 25–35% thu nhập tài nguyên chính của nhánh. Thay ví dụ `5.000 × 1,8^…` của D12.17 (ví dụ đó ghi rõ không dùng cho cân bằng).")
p("")
p("```")
p("T_gốc(h)   = min(48, T_min(thời đại) × 1,6^(cấp−1) × hệ_số_loại)      hệ_số_loại: chỉ số 1,0 | mở khóa 1,5")
p("chi_phí_1  = max(sàn(thời đại), giá_giờ(thời đại) × T_gốc(h))         tài nguyên chính của nhánh")
p("chi_phí_2  = 80% chi_phí_1                                              tài nguyên phụ")
p("tinh_thể   = 5% chi_phí_1 từ thời đại III")
p("```")
p("| Thời đại | Nhà chính mở | T_min | Giá mỗi giờ (= 40% sản lượng cấp mở) | Sàn mỗi lần | Ví dụ: mở khóa cấp 1 | Ví dụ: chỉ số cấp 3 |")
p("|---|---:|---|---:|---:|---|---|")
RS = [(1,1,1/60,150),(2,5,0.5,500),(3,10,2,2000),(4,18,8,15000),(5,25,16,60000)]
for e,hq,tmin,floor in RS:
    rate = nice(0.4*prod('gold',hq))
    def job(t): return max(floor, nice(rate*t))
    tu = min(48, tmin*1.5); ts = min(48, tmin*1.6**2)
    p(f"| {['I','II','III','IV','V'][e-1]} | {hq} | {dur(tmin)} | {vn(rate)} | {vn(floor)} | {dur(tu)}, {vn(job(tu))} + {vn(nice(job(tu)*0.8))} | {dur(ts)}, {vn(job(ts))} + {vn(nice(job(ts)*0.8))} |")
p("")
p("Nhánh và tài nguyên: Kinh tế gỗ + đá; Rồng thức ăn + vàng; Chiến đấu vàng + đá; Khám phá gỗ + thức ăn.")
print("\n".join(out))
