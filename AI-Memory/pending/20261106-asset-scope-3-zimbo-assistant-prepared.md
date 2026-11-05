# Phản hồi AI chuẩn bị — Chốt ba loại Zimbo từ ZIP asset

- Ngày theo phiên: 2026-11-06.
- Vai trò: assistant.
- Trạng thái: message.prepared, chưa xác minh trạng thái message.completed hoặc thời điểm gửi.
- Tin user nguyên văn: “3 loại theo asset”, đã lưu tại commit 52b84022ce22da4ef3484aa7dd089cfe68665fbb trên feature/ai-project-memory.
- Đã cập nhật ba tài liệu tại ai-context commit 4f63cd3929d63bd0676675c2b3f52e01893fb624: ZIMBO_GAME_DESIGN_DOCUMENT.md, ZIMBO_PROJECT_CONTEXT.md và ZIMBO_ASSET_PACK_AUDIT_V1_1_2.md. Main không thay đổi.

## Kết luận chuẩn bị phản hồi

Dựa theo ZIP PostApocalypse v1.1.2 và lựa chọn mới nhất của user, phạm vi Game V1 chính thức gồm ba loại zombie nhân vật: Zombie_Small, Zombie_Big, Zombie_Axe. Shot chỉ có hiệu ứng hình, không phải zombie thứ tư. No-Axe là trạng thái hình ảnh của Zombie_Axe.

GDD Q397–Q402: giữ lịch sử lựa chọn, nhưng các cụm “4 loại” và “Zimbo Shot” ở phần lịch sử đã bị đính chính bởi câu “3 loại theo asset”. Q398–Q402 vẫn áp dụng cho ba loại: Small từ ngày World đầu, Big và Axe mỗi loại có mốc ngày riêng tùy chỉnh Inspector, mở theo ngày World và không reset khi hồi sinh trong cùng World; loại đã mở không mất; trọng số Spawn cố định riêng. Chưa triển khai/test Unity.

Q403 chưa được user xác nhận, có thể đề xuất câu hỏi sửa lại cho 3 loại dựa trên các animation thực tế (Small/Big có hai kiểu Attack; Axe có animation có/không rìu, đòn và rìu ném). Không tự chốt hành vi từ hình ảnh.
