# Phản hồi assistant chuẩn bị trong lượt chốt GDD Pause UI nâng cấp

- project_id: `zimbo-exe`
- message_role: `assistant`
- event_type: `message.prepared`
- captured_on: `2026-11-03`
- platform_message_id: `unavailable`
- source: `chatgpt-visible-current-conversation`
- capture_status: `partial` (không có callback `message.completed`; phần nội dung đã gửi khi đang thực hiện và phần chuẩn bị đều được ghi ở đây)
- relation: `AI-Memory/pending/20261103-gdd-upgrade-ui-pause-user.md`
- canonical GDD updated: `ai-context` commit `4bec82689ade129cb90e268a9f00e505f41dd877`
- canonical context updated: `ai-context` commit `96898004e7c8e1e2a188e74e5727fbfbcdb8810b`

## Nội dung phản hồi đã chuẩn bị/gửi (biểu đạt đầy đủ bằng văn bản)

**Đã ghi nhận quyết định GDD mới:** Quy tắc Pause phụ thuộc vào chế độ chơi.

| Chế độ | Khi mở bảng chọn thẻ |
|---|---|
| Single-player (V1) | Tạm dừng game để Zimbo không thể tiếp tục tấn công Player. |
| Online Multiplayer (sau V1) | Không Pause World. Player vẫn di chuyển được và các nâng cấp tự động bắn vẫn hoạt động. |

Bảng chọn thẻ vẫn chỉ mở khi Player chủ động nhấn vào biểu tượng nâng cấp hoặc phần Level, không tự bật khi lên cấp hay nhặt thẻ.

Quyết định này thay thế quy tắc cũ không Pause khi mở bảng nâng cấp. Các giao diện khác như Inventory và Crafting vẫn giữ quy tắc hiện hành, trừ khi có quyết định mới.

**Đã cập nhật và xác minh trên GitHub**, nhánh `ai-context`:
- GDD: commit `4bec8268`
- Project Context: commit `96898004`

Không chỉnh `main`. Đây là quyết định thiết kế, chưa lập trình hoặc kiểm thử Unity.

### Câu hỏi GDD tiếp theo

Trong **Online Multiplayer**, khi bảng chọn thẻ đang mở, Player đã được phép di chuyển và tự động bắn (nếu sở hữu nâng cấp tương ứng). Vậy **bắn thủ công** sẽ hoạt động như thế nào?

A. Khóa bắn thủ công khi bảng mở, nhưng nâng cấp tự động bắn vẫn hoạt động.

B. Vẫn cho bắn thủ công bằng click ngoài vùng UI; click trên thẻ/nút UI không gây bắn.

C. Khác / Chưa quyết định.

Có thể viết ghi chú thêm hoặc trả lời tự do. Chưa chọn phương án nào cho câu hỏi mới.
