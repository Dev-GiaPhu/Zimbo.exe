# PAM Archive v2 — Bộ nhớ sự kiện Zimbo.exe

Đây là **kho dữ liệu máy đọc được**, không phải nơi duy trì GDD, quy tắc làm việc, tiến độ, hồ sơ kỹ thuật hay prompt bàn giao.

- Nguồn luật và GDD: `ai-context` (đọc trực tiếp khi bắt đầu chat mới).
- Code Unity thật: `main` (không được công cụ bộ nhớ sửa).
- Kho này: `feature/ai-project-memory/AI-Memory/` (chỉ dữ liệu sự kiện và công cụ lưu/truy xuất).

## Cấu trúc dữ liệu
```text
AI-Memory/
  project.json
  conversations/YYYY/MM/DD/<session-id>/
    session.json
    events.jsonl
    segments/*.jsonl
  objects/sha256/<prefix>/<hash>
  indexes/sessions.json
  schemas/{event,session}.schema.json
  imports/
  tools/{event_store,record_cli,commit_turn,import_chatgpt,validate_memory}.py
  tests/
  docs/
```

**Quy tắc mới ngày 02/11/2026: lưu ngay từng tin nhắn, không chờ kết thúc lượt.** Mỗi tin nhắn người dùng được ghi vào event và commit/push riêng ngay khi có nguồn nội dung và quyền GitHub. Câu trả lời AI cũng cần commit riêng khi có nội dung nguồn, nhưng không gắn nhãn `message.completed` khi chưa được host xác nhận gửi. Tool `commit_turn.py` cũ vẫn là **legacy** và **không đáp ứng quy tắc mới**; không xem việc có tool cũ là đã tự động lưu chat.

## Trình tự ghi tin nhắn theo chính sách mới

1. Khi một **tin nhắn người dùng** có trong nguồn thực: ghi nguyên văn bằng `message.created` và **commit/push ngay**, không đợi AI trả lời, xác minh SHA remote.
2. Khi **tin nhắn AI** có bản chính thức từ host: ghi `message.completed` rồi commit/push riêng. Nếu chỉ biết bản soạn sẵn trước khi gửi, ghi `message.prepared`/partial, không tuyên bố đã xác nhận final.
3. Các sự kiện `tool.*`, tệp và UI ghi khi có nguồn; không được trì hoãn commit tin nhắn để chờ đầy đủ cả lượt.
4. Duy trì `session.json`, `events.jsonl`, `indexes/sessions.json`, SHA-256, `capture_gaps` và kiểm tra SHA branch sau mỗi commit.
5. Khi chưa có adapter tự nghe ChatGPT chính thức, việc ghi ngay chỉ làm được **khi AI/host thực sự được kích hoạt và gọi công cụ có quyền GitHub**. Không có khả năng ghi tin nhắn tự động khi không có adapter đang chạy.

`record_cli.py` và `commit_turn.py` hiện là bộ công cụ từ chính sách theo lượt trước đó, chưa tự hỗ trợ đầy đủ quy trình mới; cần bổ sung adapter và kiểm thử per-message trước khi công bố hoạt động tự động.

Xem [Hợp đồng dữ liệu](docs/ARCHIVE_FORMAT.md), [giới hạn thu thập](docs/CAPTURE_LIMITS.md), [quy trình vận hành](docs/SYNC_PROTOCOL.md).

## Trạng thái
**Đã có:** lưu event dạng JSONL, lưu file theo hash/chia khối, đọc/tìm/kiểm tra, nhập ChatGPT export, lệnh commit theo lượt, bài kiểm thử.

**Chưa có:** adapter/host hook tự nhận **mọi tin nhắn** ChatGPT chính thức khi gửi/nhận; quy trình CLI per-message hoàn chỉnh. Đã có bằng chứng **ghi thủ công ngay một tin nhắn thật vào GitHub** trong phiên `20261102T065851-d45dc08f`, nhưng đây không phải hệ thống tự lắng nghe mọi cuộc trò chuyện. Vì vậy không tuyên bố bộ nhớ đã tự ghi mọi lần chat. Không thể phục dựng dữ liệu nền tảng không cung cấp.

Không lưu API key, mật khẩu, dữ liệu cá nhân hoặc transcript của nhóm chưa được phép chia sẻ. Một GitHub repository private không phân quyền đọc theo branch.
