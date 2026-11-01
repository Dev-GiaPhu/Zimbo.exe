# Conversations (nguồn gốc của bộ nhớ)

Archive v2 tạo một thư mục per session theo `YYYY/MM/DD/<session-id>/`. Mỗi phiên có **`session.json` và chuỗi `events.jsonl`/segments**. Tóm tắt, nếu có, chỉ là chỉ mục phụ và không thay nguyên bản sự kiện.

Mỗi event giữ role/actor, dữ liệu structured, timestamp nguồn nếu có, timestamp ghi thực tế, liên kết các bước và hash chain.

**Bản cũ:** `metadata.json`, `messages.jsonl`, `summary.md` vẫn có thể xuất hiện từ prototype, nhưng không được đọc nhầm chúng là dữ liệu full-fidelity của Archive v2.
