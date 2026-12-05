# Changelog — GDD 2.0

## 2026-12-05 — Đồng bộ văn bản đặc tả với quyết định mới
- Viết lại các đoạn diễn giải cũ còn trái D01/D09/D10/D11 trong D04, D05, D06, D07. Không đổi lựa chọn nào; sổ truy vết giữ nguyên ID và nội dung lịch sử.
- D05: bỏ tầng chỉ số "liên kết thủ lĩnh", điều kiện "liên kết tối thiểu" khi đổi đại diện và nhóm đồng hành theo cấp/thiên phú thủ lĩnh (D01.18–35); mục kỹ năng theo D10 (Lv5, vật phẩm chung, một loadout, không EXP/preset kỹ năng).
- D06: bỏ đoạn bond thủ lĩnh–rồng và nút vuốt ve riêng (D01.18–20).
- D07: bỏ "nguyên tố ẩn" trong mô tả di truyền (D09.08).
- D04: ghi ngoại lệ một công trình mỗi loại cho 7 công trình kinh tế (D11).
- Người dùng chốt: D05.31 đổi rồng đại diện chỉ cần cooldown, không điều kiện khác; D06.41 bỏ hẳn dự báo (khớp D11.47), D06.44 cảnh báo không dựa dự báo. Không tăng tổng số quyết định.

## 2026-12-05 — Hoàn tất đồng bộ đến D11.47
- Thêm 179 quyết định: D01.06–50 + 1 lựa chọn thiết kế độc lập (46), D08.18–50 (33), D09 (50), D10 (50). Tổng 496 mục, 10 nhóm hoàn thành; D11 47/50.
- Đặc tả thủ lĩnh thuần hình ảnh, không bond/buff; EXP chỉ nhiệm vụ/thành tựu. Tiến hóa một job active, đóng băng sinh học, không tăng tốc. Nguyên tố chỉ bổ trợ rồng; không nguyên tố ẩn hoặc ảnh hưởng phi chiến đấu. Kỹ năng Lv5, chỉ vật phẩm, không EXP/rarity, một loadout ô chung, kiến trúc đơn giản.
- Master GDD, sổ truy vết và ghi chú ưu tiên thay diễn giải cũ. Phần mới tái dựng từ tóm tắt quyết định, không phải nguyên văn; chưa khôi phục mọi mô phỏng gốc.
- Chỉ tài liệu; không code, schema, backend, build/deploy. Chưa chạy kiểm thử game.

## 2026-12-05 — Đồng bộ từng phần D11
- Thêm đặc tả D11.01–47 và sổ truy vết 47 ID; tổng GitHub 317 ID. D11.48–50 chưa chọn.
- D11.36 F theo ý người dùng, D11.37–39: nhập toàn bộ vượt sức chứa, sức chứa là ngưỡng bảo vệ tuyệt đối; không kho phụ/giữ rồng, phần vượt có nguy cơ bị cướp. D11.45 không chuyển đổi trực tiếp, D11.46 cân bằng theo phiên bản, D11.47 HUD đơn giản.
- D01/D08/D09/D10 mở rộng chưa đồng bộ trong đợt này. Các checkpoint lịch sử giữ nguyên. Không cập nhật code, schema, backend, build hoặc deploy; kiểm thử là đề xuất.

## 2026-12-04 — Đặc tả mở rộng
- Giữ checkpoint lịch sử 267 quyết định (PR #240), bổ sung D08.15 E, D08.16 E, D08.17 A: tổng 270.
- D01–D08 có tài liệu gameplay riêng với luồng, luật, UI, dữ liệu logic, ngoại lệ và test đề xuất; D08.18 chưa chọn.
- Thêm MASTER_GDD, sổ truy vết, phụ lục mô phỏng. Các mockup là tái dựng minh họa; chưa đầy đủ toàn bộ mô phỏng cũ.
- Tôn trọng lựa chọn sửa D08.11 D và D08.13 A; D08.17 A ưu tiên khi rà soát các nội dung kỹ năng cũ.
- Chỉ thay tài liệu, không đổi gameplay, schema, backend, build hoặc deploy.
