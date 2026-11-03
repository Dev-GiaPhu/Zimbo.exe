# GDD Q317 — Bản phản hồi AI chuẩn bị gửi

- Ngày ngữ cảnh: 2026-11-04 (Asia/Ho_Chi_Minh)
- Trạng thái `message.prepared`, `capture_status=partial`; không có xác nhận host `message.completed`, message ID hoặc thời gian gửi gốc
- Tin người dùng: `AI-Memory/pending/20261104-gdd-q317-user.md`
- GDD chính thức: commit `5b17062e8d7bde402452eec1d55da92022bded9a`
- Context bàn giao: commit `d30c375e54070e8b362131256aaf88fc988c623a`

## Nội dung chuẩn bị

Q317 B đã chốt: tiền rơi từ Zimbo vẫn đếm thời gian tồn tại dựa trên thời gian World trong lúc Chunk unload; hết hạn sẽ không còn khi Chunk load lại. Thời lượng mặc định Q316 là 60 giây chỉnh Inspector; Q315 giữ lại vật tiền chưa hết hạn qua Chunk unload/Save/Load, không reset đếm. Chưa thay đổi code Unity hoặc nhánh main.

Câu GDD kế tiếp Q318 — số vật tiền do một Zimbo rơi khi kiểm tra xác suất thành công; có lựa chọn một vật chứa toàn bộ số tiền, nhiều vật chia số tiền, phân chia theo giá trị, hoặc khác/chưa quyết định. Đây là câu hỏi chưa được trả lời và chưa phải quyết định đã chốt.
