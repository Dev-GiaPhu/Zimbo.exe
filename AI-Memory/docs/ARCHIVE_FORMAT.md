# PAM Archive v2 — Đặc tả sự kiện có thể tái phát và kiểm chứng

## Nguyên tắc lưu
- **Append-only:** sự kiện đã ghi không sửa. Nếu đính chính, tạo sự kiện mới và liên kết `parent_event_id`/source ID.
- **Machine-native:** JSON Lines UTF-8; mỗi dòng là một JSON object độc lập. Giữ nguyên cấu trúc dữ liệu nguồn trong `payload` khi có, không rút gọn thành văn bản.
- **Đa phương thức:** text, Markdown, code, dữ liệu bảng, dữ liệu biểu đồ, UI payload, audio, video, ảnh, file và log đều có thể là `payload` hoặc bytes trong `objects/`.
- **Có căn cứ:** event cần có actor, loại, nguồn, timestamp ghi; timestamp sự kiện chỉ điền khi có. Không tự chế thời gian xảy ra.
- **Mọi thao tác có thể quan sát:** `tool.call`, `tool.result`, `tool.error`, `tool.approval`, `file.read`, `file.write`, `git.commit`, `ui.rendered`, `artifact.created`, `message.created`, `message.edited`, `attachment.imported`, `capture.gap` v.v. Đây là **loại sự kiện mở**, không phải danh sách loại được tất cả nền tảng cung cấp.
- **Không lặp nguồn sự thật:** GDD, luật phối hợp, roadmap, Context chuyên môn ở `ai-context`; nhánh bộ nhớ chỉ ghi các sự kiện và tham chiếu ID/đường dẫn tới nguồn đó.

## Bố cục mỗi phiên
```text
conversations/YYYY/MM/DD/<session-id>/
  session.json
  events.jsonl
  segments/
    000001.jsonl
    000002.jsonl
```
Phiên mới có `events.jsonl` rỗng. Khi file hiện tại đạt ngưỡng 8 MiB, bộ ghi chuyển nó vào `segments/NNNNNN.jsonl` rồi tiếp tục ghi file mới; chuỗi hash nối giữa các phân đoạn.

## Event mẫu (chỉ minh họa cú pháp)
```json
{
  "schema_version": "2.0",
  "event_id": "uuidhex",
  "session_id": "20261102T061500-aabbccdd",
  "sequence": 3,
  "kind": "tool.result",
  "actor": "tool",
  "time": {
    "recorded_at": "2026-11-02T06:15:03.000000+07:00",
    "recorded_at_utc": "2026-11-01T23:15:03.000000+00:00",
    "occurred_at": null
  },
  "links": {
    "turn_id": "turn-1",
    "parent_event_id": null,
    "tool_call_id": "call-9",
    "source_event_id": null
  },
  "capture_status": "captured",
  "payload": {
    "format": "application/json",
    "tool": "example_read_file",
    "result": {"exists": true}
  },
  "previous_hash": "<64 ký tự hex>",
  "hash": "<64 ký tự hex>"
}
```
Khi ghi thực, `hash` là SHA-256 của JSON chuẩn hóa (sắp khóa, UTF-8, không whitespace thừa) của event *không có trường hash*. `previous_hash` bằng hash sự kiện liền trước; sự kiện đầu dùng 64 số 0. Kiểm tra cả `session.json.event_count` và `last_event_hash`.

## Giữ kết quả AI phức tạp
- Dữ liệu UI/interactions nếu host xuất được: `kind=ui.rendered`, `payload` chứa dạng cấu trúc nguyên gốc; bản render có thể lưu dưới object binary nhưng **không thay dữ liệu cấu trúc**.
- Kết quả tool: `tool.call` với tên, arguments, thời gian và ID; `tool.result` chứa status, output, log/ảnh/file refs; cùng `tool_call_id`. Ghi `tool.error` hoặc `tool.approval` khi có.
- Code và file: lưu source path, SHA/commit, patch, artifact bytes nếu được phép. Không tự nói đã chạy/đã áp dụng chỉ vì AI đã viết.
- Dạng nhà cung cấp xuất: `payload.exported_message` giữ object gốc của thông điệp được phép, gồm content parts/metadata; `parent_node_id` và `child_node_ids` bảo toàn nhánh hội thoại.
- Streaming token delta: có thể ghi `message.delta` nếu adapter nhận được; ghi `message.completed` khi host xác nhận, không tự tái dựng delta bị thiếu.
- Metadata thiết bị/mô hình/tool version/usage: lưu trong `payload` **nếu có nguồn dữ liệu**, không bịa.
- Tệp lớn: chia nhị phân thành khối tối đa 8 MiB, lưu `objects/sha256/XX/<hash>`, metadata tệp gốc lưu SHA-256, size và danh sách chunk có thứ tự.

## Truy xuất cho AI
1. Đọc `indexes/sessions.json`, chọn các phiên liên quan theo timestamp/đề tài.
2. Tìm các sự kiện (`record_cli.py search`) và đọc nguyên event bằng `replay --all` hoặc truy xuất đoạn liên quan.
3. Ghép liên kết `turn_id`, `tool_call_id`, `parent_event_id`; đọc object bytes nếu cần.
4. Khi dữ liệu dài hơn ngữ cảnh AI, nạp theo từng phần, giữ source ID và checkpoint. Không tuyên bố đã đọc 100% nếu còn file/chunk chưa đọc.

## Tính toàn vẹn vs tính đầy đủ
- Hash/manifest giúp phát hiện thay đổi, thiếu bản ghi hoặc tệp hỏng **trong phạm vi đã ghi**.
- Nó không chứng minh ChatGPT/Codex đã xuất toàn bộ lượt chat. `session.json.capture_status` và `capture_gaps` phải phản ánh giới hạn thực tế.
- Git cũng lưu lịch sử commit; không tự coi một nhánh private là nơi an toàn cho mọi bí mật. Toàn bộ cộng tác viên được cấp quyền repo có thể đọc dữ liệu ở đó.

## Tương thích
`messages.jsonl`, `summary.md` và `metadata.json` từ prototype cũ là dữ liệu legacy. **Không tự tạo hoặc yêu cầu chúng cho Archive v2**. Không trộn summary thành transcript. Bảo toàn dữ liệu cũ cho đến khi người dùng cho phép di chuyển/dọn.

## Commit theo từng tin nhắn — chính sách 02/11/2026

- **Không chờ kết thúc cả lượt:** `message.created` của user được ghi, lập commit và đẩy ngay khi nguồn tin được cung cấp. Assistant `message.completed` được ghi bằng commit **riêng** khi host xác nhận đã phát hành; nếu chỉ có bản dự thảo thì dùng `message.prepared` và `capture_status=partial`.
- `session_id` nối các tin nhắn thuộc một phiên; `turn_id` nối user/AI/tool cùng lượt, nhưng không còn là đơn vị commit bắt buộc. Dùng ID tin nhắn có nguồn hoặc ID cục bộ đã đánh dấu để chống trùng.
- File `session.json` và `indexes/sessions.json` phản ánh **số sự kiện đã ghi ở commit hiện hành**, không mặc định sẽ có cả user và final ngay lúc ghi message đầu.
- Các tool events, binary và metadata được bổ sung theo thứ tự quan sát bằng commit sau; nguồn không có thì ghi `capture.gap`. Không sửa ngược lịch sử để khẳng định đã thu thập thông tin không có.
- `tools/commit_turn.py` và phần kiểm tra đủ hai đầu mút thuộc **quy trình cũ**, không phù hợp với chính sách mới cho từng tin nhắn. Cần bộ ghi per-message/host adapter độc lập và kiểm thử trước khi tuyên bố tự động.
- Chỉ push không force vào nhánh bộ nhớ; xác minh SHA remote trước khi báo đã lưu. Không tác động `main` hoặc nhánh điều hành AI `ai-context`.
