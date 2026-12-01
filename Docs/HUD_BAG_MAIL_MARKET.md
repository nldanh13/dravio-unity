# HUD — Túi, Hộp thư, chọn số lượng, đội hình đấu trường

Lấy cảm hứng từ bố cục của game SLG tham khảo, giữ tinh thần cozy (không quà hội, không đồ có hạn dùng, không áp lực thời gian).

## Túi (`BagPolicy`, `CornerHud.Bag.cs`)
Mở từ Khác → Túi, Cửa hàng → Túi, hoặc các nút "Túi vật phẩm / Xem vật liệu" cũ. 4 tab: **Vật liệu** (thứ tự catalog, kể cả món đang 0, rồi các vật phẩm khác trong kho), **Thức ăn & vàng**, **Trứng** (tổ, gói, trứng thưởng đang chờ), **Trang trí** (đồ habitat + đồ đã đặt trên đảo). Lưới 4×3, ô có icon và số lượng ở góc. Chỉ xem, không dùng/bán từ đây.

## Hộp thư (`InboxPolicy`)
Nút **Thư (n)** cạnh tài nguyên góc phải, và Khác → Hộp thư. Gom mọi thứ đang chờ: rồng thám hiểm đã về, nhiệm vụ chương, sao thành tựu, việc hằng ngày, rương ngày (mỗi mục đúng một lệnh Domain có sẵn), cùng trứng chờ nở / trứng thưởng (chỉ dẫn tới Tổ trứng vì cần chọn chỗ ở). **Nhận tất cả** gửi lần lượt từng lệnh, dừng ở lệnh đầu tiên bị từ chối, tối đa 64 lần. Trước đây sao thành tựu, nhiệm vụ chương và việc hằng ngày chưa có nút nhận nào trong HUD góc.

## Chọn số lượng ở Cửa hàng (`QuantityPolicy`)
Thay 2 nút "15 / 75 thức ăn" bằng −, ô số, +, Tối đa (theo vàng hiện có và giới hạn 100 gói/lần), rồi một nút "Mua N thức ăn · G". Một `BuyFoodCommand` cho cả đơn.

## Đội hình đấu trường (`BattleUiPolicy`)
Khi bật Chiến thuật, rồng đã chọn ghi **Trước** (ô 1, hàng trước) / **Sau**. Rồng bận ghi rõ lý do: đang thám hiểm, đang được chăm sóc, đang lai tạo.

Chưa làm: "chọn 1 trong nhiều phần thưởng" — là luật mới, cần chủ dự án quyết định nội dung và phải đặt sau state trong `playerProgress`.
Không đổi Domain, Persistence hay schema. Phần UI chưa được chạy trong Unity.
