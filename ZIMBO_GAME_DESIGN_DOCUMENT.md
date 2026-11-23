

## Quyết định kỹ thuật mới — Chuyển Zimbo.exe sang Online Authoritative (24/11/2026)

**[CHỈ ĐẠO MỚI NHẤT CỦA NGƯỜI DÙNG — GHI ĐÈ PHẠM VI SINGLE-PLAYER V1 TRONG Q110]** Sau khi yêu cầu mô tả luồng backend chống gian lận, người dùng xác nhận: “làm online. bây giờ bắt đầu làm tiếp đi. nhớ code để làm online”, sau đó bổ sung “dùng notcode”. Theo ngữ cảnh công nghệ Unity, “notcode” được hiểu là **Unity Netcode for GameObjects (NGO)**; không tự suy ra Netcode for Entities. Phạm vi triển khai từ nay là **Online có Game Server thực sự**, không tiếp tục xây theo giả định V1 chỉ chơi đơn.

**[MÔ HÌNH ĐÃ CHỌN TỪ YÊU CẦU]** Dedicated authoritative game server, Unity Client chỉ gửi ý định điều khiển/tương tác và trình bày kết quả. Server quyết định chuyển động hợp lệ, hành vi Zimbo, sát thương, vật phẩm, XP/level, World/Chunk và những thay đổi trạng thái gameplay. Client không được tự gửi kết quả HP, damage, inventory, loot để Server chấp nhận. Backend đăng nhập và dữ liệu bền vững sẽ được phát triển theo giai đoạn; việc chọn NGO **không có nghĩa** các dịch vụ này đã được triển khai.

**[NGO]** Bắt đầu với NGO 2.x tương thích Unity 6000.0.x và Unity Transport; không tự dùng NGO 3.x vốn yêu cầu Unity 6.7+. Bước đầu xác thực luồng Server/Client và Player movement server-authoritative bằng một scene/prefab kiểm thử tách biệt. Sau khi kiểm thử thành công mới tích hợp dần vào Player đang dùng, WorldSave, Chunk, Zimbo, combat, loot, inventory. Không tự tuyên bố multiplayer production-ready.

**[GIỮ GDD KHÁC]** Mọi quyết định khác (World Seed, Chunk prefab thủ công, Zimbo, Crafting, XP, thẻ, HouseCell, ngày/Blood Moon...) giữ nguyên trừ nơi thực sự xung đột với Online. Cơ chế Pause toàn World của Single-player khi mở bảng thẻ hoặc chết **không áp dụng trực tiếp cho World online đang có người chơi khác**; cần xử lý riêng theo GDD đã chốt về multiplayer. Chưa chốt số người/World, hosting/deployment, auth provider, database cụ thể, matchmaking, lobby và cân bằng lag. **Không đưa quyết định tương lai chưa chốt thành yêu cầu hiện tại.**

**[TRẠNG THÁI]** Đây là cập nhật thiết kế và ưu tiên triển khai. Chưa code/compile/test NGO trong Unity ở thời điểm quyết định; không tự commit code trên `main`.
