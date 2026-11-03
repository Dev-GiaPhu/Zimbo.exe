# Phản hồi AI — chuẩn bị gửi

Trạng thái: message.prepared; chưa có xác nhận message.completed. Ngày: 2026-11-03. Tin người dùng: AI-Memory/pending/20261103-gdd-xp-magnet-pickup-user.md.

Đã chốt GDD: Zimbo chết thả vật XP; khi vào phạm vi hút của Player, XP di chuyển từ từ về Player và chỉ cộng XP khi vật chạm Player. Phạm vi hút cơ bản chỉnh Unity Inspector; các nâng cấp có thể tăng phạm vi này. Không suy ra tốc độ hút, chỉ số tăng, hoặc hành vi mất/tồn tại của XP khi unload/load World.

Đã đồng bộ GDD commit 054d0d69a6e4dea2552bd0f48350588668047938 và Context commit 969d0fc38aea4172e40f5a01f8117fa66a2f35fa. Tin người dùng commit efabd5ed192cea737d2d3e5fb405374660136cde. Main không đổi, chưa code hoặc kiểm thử Unity.

Câu hỏi còn mở từ GDD Save/Load và World Chunk: XP rơi chưa nhặt sẽ được giữ như thế nào sau Chunk unload hoặc tải lại Save? A. Giữ qua Chunk unload và Save/Load của cùng World; B. Giữ trong phiên chơi hiện tại nhưng không qua tải lại Save; C. Có thể mất khi Chunk unload hoặc thoát phiên; D. Khác hoặc chưa quyết định. Cần lựa chọn trực tiếp kèm ghi chú tùy chọn.
