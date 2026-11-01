# Hội thoại thực tế

Đường dẫn: `conversations/YYYY/MM/DD/<session-id>/`

Một phiên nên gồm `summary.md` và `metadata.json`. `messages.jsonl` và `attachments/` **tùy chọn**, chỉ khi có dữ liệu thật và quyền chia sẻ. Không tự sinh nhật ký toàn văn từ một bản summary.

Dùng `python3 AI-Memory/tools/memory_session.py new --source codex --title "Tên việc"` hoặc sao chép mẫu trong `templates/`.

**Múi giờ:** `Asia/Ho_Chi_Minh` (+07:00). Session ID chứa timestamp và UUID ngắn để tránh trùng khi nhiều thành viên/AI làm việc đồng thời.

Commit phiên đúng nhánh khi được phép, không đẩy sang `main` hoặc `ai-context` trong đợt thử nghiệm bộ nhớ này.
