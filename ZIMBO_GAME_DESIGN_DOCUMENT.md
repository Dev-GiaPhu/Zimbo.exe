

## Quyết định kỹ thuật mới — Chuyển Zimbo.exe sang Online Authoritative (24/11/2026)

**[CHỈ ĐẠO MỚI NHẤT CỦA NGƯỜI DÙNG — GHI ĐÈ PHẠM VI SINGLE-PLAYER V1 TRONG Q110]** Sau khi yêu cầu mô tả luồng backend chống gian lận, người dùng xác nhận: “làm online. bây giờ bắt đầu làm tiếp đi. nhớ code để làm online”, sau đó bổ sung “dùng notcode”. Theo ngữ cảnh công nghệ Unity, “notcode” được hiểu là **Unity Netcode for GameObjects (NGO)**; không tự suy ra Netcode for Entities. Phạm vi triển khai từ nay là **Online có Game Server thực sự**, không tiếp tục xây theo giả định V1 chỉ chơi đơn.

**[MÔ HÌNH ĐÃ CHỌN TỪ YÊU CẦU]** Dedicated authoritative game server, Unity Client chỉ gửi ý định điều khiển/tương tác và trình bày kết quả. Server quyết định chuyển động hợp lệ, hành vi Zimbo, sát thương, vật phẩm, XP/level, World/Chunk và những thay đổi trạng thái gameplay. Client không được tự gửi kết quả HP, damage, inventory, loot để Server chấp nhận. Backend đăng nhập và dữ liệu bền vững sẽ được phát triển theo giai đoạn; việc chọn NGO **không có nghĩa** các dịch vụ này đã được triển khai.

**[NGO]** Bắt đầu với NGO 2.x tương thích Unity 6000.0.x và Unity Transport; không tự dùng NGO 3.x vốn yêu cầu Unity 6.7+. Bước đầu xác thực luồng Server/Client và Player movement server-authoritative bằng một scene/prefab kiểm thử tách biệt. Sau khi kiểm thử thành công mới tích hợp dần vào Player đang dùng, WorldSave, Chunk, Zimbo, combat, loot, inventory. Không tự tuyên bố multiplayer production-ready.

**[GIỮ GDD KHÁC]** Mọi quyết định khác (World Seed, Chunk prefab thủ công, Zimbo, Crafting, XP, thẻ, HouseCell, ngày/Blood Moon...) giữ nguyên trừ nơi thực sự xung đột với Online. Cơ chế Pause toàn World của Single-player khi mở bảng thẻ hoặc chết **không áp dụng trực tiếp cho World online đang có người chơi khác**; cần xử lý riêng theo GDD đã chốt về multiplayer. Chưa chốt số người/World, hosting/deployment, auth provider, database cụ thể, matchmaking, lobby và cân bằng lag. **Không đưa quyết định tương lai chưa chốt thành yêu cầu hiện tại.**

**[TRẠNG THÁI]** Đây là cập nhật thiết kế và ưu tiên triển khai. Chưa code/compile/test NGO trong Unity ở thời điểm quyết định; không tự commit code trên `main`.


## 04/12/2026 — Nguồn Loot gắn với vật chứa và bề mặt đồ vật (CORE-05/M11)

**[YÊU CẦU THIẾT KẾ TRỰC TIẾP]** Người dùng xác nhận: “tôi muốn item không được spawn random trên mặt đất mà nó phải được tạo ra bằng cách đạp các box hoặc thùng hoặc mở container gì đó và nó sẽ nảy ra như lúc vứt đồ. ngoài ra nó cũng phải spawn ở trên các object như bàn thùng kệ gì đó cho hợp lí chứ không chỉ rơi trên đất”.

- Không sinh Loot môi trường ngẫu nhiên trực tiếp trên mặt đất trống. Thay phương án Loot Point trên đất đã đề xuất trước đó.
- Loot từ Box/thùng/vật chứa có thể được giải phóng khi phá hoặc mở vật chứa tương ứng; vật phẩm bật ra ngoài bằng cơ chế văng đồ hiện có. Không mặc định mọi vật trang trí có thể bị phá.
- Loot có thể xuất hiện trực tiếp trên các bề mặt hợp lý của đồ vật như bàn, mặt thùng, kệ; vị trí được gắn với bề mặt/đồ vật thực tế, không phải một tọa độ ngẫu nhiên trên đất. Vật phẩm này có thể được nhặt trực tiếp.
- Phân biệt Loot tự sinh trong môi trường với vật phẩm đã được Player thả hoặc bật ra từ vật chứa: các vật phẩm đã thả/rơi vẫn có thể nằm trên đất như trước; giữ quy tắc nhặt, gộp, số lượng và Save/Load đã chốt.
- Server chịu trách nhiệm sinh và giải phóng Loot, xác thực tương tác, lưu trạng thái nguồn theo World/Chunk; không cho Client tự quyết định kết quả hoặc sinh lại khi unload/reload. Xác suất, bảng Loot, số lượng, cách chọn bề mặt, HP và phương thức phá/mở cụ thể, khả năng tái tạo theo World Time chưa được chốt. Không mặc định một phím mới, loại asset cụ thể hoặc thông số cân bằng.

**[TRẠNG THÁI]** Thiết kế mới được ghi nhận từ yêu cầu người dùng; chưa có code hoặc kiểm thử Unity cho nguồn Loot mới. Phần GDD gốc trước bổ sung Online vẫn cần đối chiếu commit `90d4516ce3bb8a8b7dd555b9b95175da0c9c6436`; không tự khôi phục hay ghi đè lịch sử thiếu.

## 16/12/2026 — Khai thác quặng, săn bắn, nấu nướng/nung và lưới điện

**[YÊU CẦU THIẾT KẾ TRỰC TIẾP]** Chủ dự án yêu cầu: thêm cối xoay gió, quặng kim loại các loại, lò nung, tủ lạnh, động vật hoang dã và nguyên liệu mới; bếp để chế biến đồ ăn sống thành chín, đồ nằm trong bếp chờ thời gian mới chín; các thiết bị điện phải nối dây với cối xoay gió để lấy điện; dây điện không đặt ra mà chỉ hiện khi vào chế độ nối dây, mỗi đoạn dây có độ dài tối đa, xa hơn phải dùng cột điện.

- **Vòng chơi mới:** đập mỏ quặng (đồng, sắt, vàng, than) trong World → nung thành thỏi ở Lò nung → chế dây đồng và thiết bị ở Workbench theo cấp; săn hươu/thỏ/lợn rừng lấy thịt sống, da, mỡ → nấu chín ở Bếp củi/Bếp điện (thịt chín no hơn và hồi máu).
- **Chế biến theo thời gian:** đồ đặt trong máy và tự chín/nung sau một khoảng thời gian do Server tính, kể cả khi người chơi đi xa; Bếp củi và Lò nung cần nhiên liệu (gỗ, than, mỡ).
- **Điện:** cối xoay gió phát điện mạnh hơn khi mưa/bão; tủ lạnh, đèn điện, bếp điện cần được nối vào lưới. Thiếu điện thì thiết bị lắp sau bị cắt trước. Dây chỉ nhìn thấy trong chế độ nối dây (phím riêng), mỗi đoạn tối đa 10 m, nối tiếp qua cột điện.
- **Động vật hoang:** đi lang thang, chạy khi người chơi đến gần; lợn rừng chủ động húc. Không ảnh hưởng tới số lượng Zimbo.
- **Chưa chốt / để cân bằng sau:** số liệu thời gian nấu, công suất điện, tỉ lệ rơi, có lưu động vật vào Save hay không, XP khi săn và khai thác.

**[TRẠNG THÁI]** Đã code trên working tree của `main` (xem mục 16/12/2026 trong `ZIMBO_PROJECT_CONTEXT.md`); chưa test trong Unity, chưa commit gameplay.
