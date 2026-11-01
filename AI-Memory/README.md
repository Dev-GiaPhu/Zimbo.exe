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

**Đơn vị lưu lịch sử là event; đơn vị commit là một lượt trao đổi hoàn chỉnh.** Một lượt bao gồm tin người dùng, câu trả lời AI hoàn tất và mọi sự kiện có thể quan sát của lượt đó. `commit_turn.py` từ chối commit khi thiếu hai đầu mút, khi có dữ liệu lẫn lượt khác hoặc khi đang ở nhánh sai. Commit được đẩy và kiểm tra SHA remote; không force-push.

## Trình tự tối thiểu
1. Có nguồn dữ liệu chat thật (host Codex có tích hợp, dữ liệu người dùng đưa, hoặc file ChatGPT export).
2. Dùng `record_cli.py` ghi `message.created`, `tool.*`, `attachment.*`, `ui.*` theo `turn_id`; sau khi **AI đã trả lời xong** ghi `message.completed`.
3. Gọi `commit_turn.py --session ... --turn-id ... --approved`; công cụ push đúng nhánh khi có Git credentials và kết nối.
4. Chat mới tra `indexes/sessions.json` và các event gốc, không suy đoán đã nạp hết lịch sử.

Xem [Hướng dẫn thực thi](docs/QUICK_START.md), [hợp đồng dữ liệu](docs/ARCHIVE_FORMAT.md), [giới hạn thu thập](docs/CAPTURE_LIMITS.md), [quy trình vận hành](docs/SYNC_PROTOCOL.md).

## Trạng thái
**Đã có:** lưu event dạng JSONL, lưu file theo hash/chia khối, đọc/tìm/kiểm tra, nhập ChatGPT export, lệnh commit theo lượt, bài kiểm thử.

**Chưa có:** dịch vụ/adapter đang chạy và quan sát **mọi** lượt ChatGPT chính thức ngay sau khi phản hồi kết thúc; kết nối Codex tự động hoàn thiện. Vì vậy không tuyên bố bộ nhớ đã tự ghi mọi lần chat. Không thể phục dựng dữ liệu nền tảng không cung cấp.

Không lưu API key, mật khẩu, dữ liệu cá nhân hoặc transcript của nhóm chưa được phép chia sẻ. Một GitHub repository private không phân quyền đọc theo branch.
