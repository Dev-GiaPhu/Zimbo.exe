# Quy trình ghi ngay từng tin nhắn — PAM Archive v2

**Nguồn quy tắc chính thức:** `ai-context:AI_PROJECT_WORKING_RULES.md` §10B đã đổi ngày 02/11/2026: **mỗi tin nhắn là một commit riêng; không chờ hoàn tất cả lượt**. Tài liệu này mô tả thao tác kỹ thuật, không thay thế quyền ghi của người dùng.

## Trình tự mục tiêu

1. Adapter hoặc lượt AI đang hoạt động nhận **tin nhắn người dùng thật** và tạo sự kiện `message.created` với nội dung nguyên văn, nguồn, timestamp ghi; thời điểm phát hành/id nền tảng chưa cung cấp thì để `null` hoặc ghi thiếu, không bịa.
2. **Commit/push ngay tin nhắn người dùng trên nhánh `feature/ai-project-memory`** bằng một Git commit chỉ có thay đổi `AI-Memory/`. Không đợi AI gọi tool, trả lời hay cung cấp sự kiện `message.completed`.
3. AI gửi một tin nhắn riêng: lưu đúng nội dung đã phát hành vào sự kiện `message.completed` khi host xác nhận, commit/push riêng. Nếu không có hook xác nhận mà chỉ có nội dung soạn trước, lưu `message.prepared` và đánh dấu `partial`, không nhận vơ đã ghi final.
4. Các thao tác `tool.call`, `tool.result`, file, ảnh/UI được lưu theo sự kiện có nguồn trong những lần commit tiếp theo; có `turn_id` để liên kết, không chặn commit của tin nhắn người dùng.
5. Cập nhật `session.json`, `events.jsonl`, `indexes/sessions.json`, chuỗi hash SHA-256 và `capture_gaps`; chỉ thông báo **ĐÃ LƯU GITHUB** sau khi SHA branch remote trùng commit đã ghi. Không force push.
6. Chống lặp bằng `session_id` và ID message thật nếu có; nếu dùng ID cục bộ phải nêu rõ. Không tạo lại hoặc sửa sự kiện quá khứ để giả vờ đầy đủ.
7. Không đưa tài liệu AI lên `main`, không mang transcript vào `ai-context`; kiểm tra dữ liệu nhạy cảm, quyền chia sẻ và phạm vi diff trước mỗi push.

## Trạng thái triển khai thực tế

- **Đã kiểm chứng bằng GitHub connector:** Tin nhắn người dùng ở phiên `20261102T065851-d45dc08f` được lưu ngay thành commit `3774760f2cc6d99e4d31e0fad06501b7e3a1b48a`, không chờ câu trả lời kết thúc.
- **Chưa tự động toàn hệ thống:** ChatGPT chính thức chưa cung cấp adapter ở đây để bắt mọi tin nhắn/chunk/tool/final sau khi phát hành mà không có lượt xử lý. `automatic_chat_capture` vẫn `false`.
- `tools/commit_turn.py` là công cụ **legacy**, yêu cầu cả user và AI final để commit theo lượt, **không dùng nó cho yêu cầu per-message mới**. Cần lập trình và kiểm thử bộ ghi per-message với host callback nếu muốn không bỏ sót bất kỳ message nào khi AI không gọi công cụ.

Đây không phải cam kết có thể chạy ngầm hoặc phục dựng những sự kiện mà nền tảng chưa cung cấp.
