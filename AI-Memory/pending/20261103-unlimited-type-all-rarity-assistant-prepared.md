Ngày ngữ cảnh: 2026-11-03. Actor: assistant. Event: message.prepared; capture_status: partial; chưa có host message.completed.

User event: AI-Memory/pending/20261103-unlimited-card-type-all-rarity-user.md

Dự kiến phản hồi: Đã chốt A, cờ Inspector IsUnlimited đặt theo loại thẻ, tất cả phiên bản rarity thuộc loại đó cùng được phép rút và chọn lặp lại không giới hạn. Loại tắt cờ bị loại khỏi pool sau ngưỡng tổng lượt chọn (mặc định 50 lần hoàn tất chọn thẻ từ cả lên level và thẻ nhặt trong World), không phân biệt rarity. Quy tắc rarity vẫn theo sức mạnh bộ hiệu ứng phiên bản với bốn bậc 60/25/12/3. Một loại thẻ không được hiện đồng thời hai phiên bản trong cùng ba ô. Nếu cùng một loại có Max Level hữu hạn và IsUnlimited bật, đây là xung đột thiết kế cần quyết định cách xử lý, chưa tự chọn một quyền ưu tiên.

GDD: https://github.com/Dev-GiaPhu/Zimbo.exe/commit/8417ad3d5722b5db1fb79cb81ce9f14133081a3a
Context: https://github.com/Dev-GiaPhu/Zimbo.exe/commit/b35074963fd7df0333c621d515350b6c75678201

Không có code/test Unity, main không chỉnh.

Câu hỏi GDD tiếp theo: Nếu một loại thẻ đã bật vô hạn nhưng đồng thời cấu hình Max Level hữu hạn thì xử lý thế nào? A: vô hạn ưu tiên, bỏ Max Level; B: Max Level ưu tiên; C: chặn cấu hình mâu thuẫn trong Inspector; D: khác/chưa quyết định. Có ghi chú tự do.
