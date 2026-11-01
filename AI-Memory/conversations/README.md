# Conversation sessions

Tạo thư mục `YYYY/MM/DD/<session-id>/` cho mỗi phiên.

`summary.md`: mục tiêu, thay đổi, quyết định được chốt, câu hỏi còn mở, tài liệu tham chiếu.

`metadata.json`: session_id, project_id, started_at, source, author, summary_path.

`messages.jsonl` (tùy chọn): từng JSON object gồm timestamp, role, content và danh sách attachment references. Chỉ lưu khi được phép.

Không giả định AI có thể xuất toàn bộ lịch sử ChatGPT tự động.
