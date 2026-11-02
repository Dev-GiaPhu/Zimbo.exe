# Assistant message prepared — stronger special effects at each level

- Recorded date: 2026-11-02; exact host publication time unavailable
- Actor: assistant
- Status: message.prepared, capture_status=partial; not a host-confirmed message.completed event
- Related user: AI-Memory/pending/20261102-special-effect-strength-every-level-user.md
- Pending Archive v2 integration

## User-visible text (prepared)

<row align="center" gap={2}>
  <icon name="check-circle" color="success" size="lg"/>
  **GDD — ĐÃ CHỐT PHƯƠNG ÁN A**
</row>

Đối với mỗi loại nâng cấp có hiệu ứng hoặc cơ chế đặc biệt, **hiệu ứng sẽ mạnh lên ở mỗi cấp nâng cấp**.

- Khi Player chọn lại cùng loại thẻ, nâng cấp tăng thêm 1 cấp và hiệu ứng cũng được tăng sức mạnh.
- Nâng cấp có Max Level chỉ tăng đến giới hạn đã thiết kế.
- Nâng cấp không giới hạn cấp có thể tiếp tục tăng sức mạnh khi được chọn lại.
- Thẻ chỉ tăng chỉ số không bắt buộc phải có hiệu ứng đặc biệt.

**Chưa chốt:** Công thức tăng sức mạnh, mức tăng cụ thể và thông số nào của từng hiệu ứng sẽ được cải thiện.

**Đã lưu và xác minh trên GitHub:**

- GDD và Project Context trên `ai-context`: commit `af09fa4`.
- Tin nhắn gốc trên nhánh bộ nhớ: commit `fe44f01`, tại vùng chờ hợp nhất.
- Không thay đổi `main`; chưa triển khai hoặc kiểm thử Unity.

### GDD — Cách tăng sức mạnh hiệu ứng ở từng cấp

Khi hiệu ứng đặc biệt mạnh lên, hệ thống nên tính mức tăng như thế nào?

<box gap={2}>
  <button block variant="outline" color="primary" onClick={() => GenUI.issueNewTurn("GDD — Công thức tăng sức mạnh hiệu ứng: A. Mỗi loại hiệu ứng có mức tăng cố định riêng ở mỗi cấp")}>A. Mỗi loại hiệu ứng tăng một lượng cố định mỗi cấp</button>
  <button block variant="outline" color="primary" onClick={() => GenUI.issueNewTurn("GDD — Công thức tăng sức mạnh hiệu ứng: B. Mỗi cấp tăng theo phần trăm sức mạnh của cấp trước")}>B. Mỗi cấp tăng theo phần trăm của cấp trước</button>
  <button block variant="outline" color="primary" onClick={() => GenUI.issueNewTurn("GDD — Công thức tăng sức mạnh hiệu ứng: C. Linh hoạt theo từng loại nâng cấp, có thể tăng cố định, theo phần trăm hoặc theo bảng giá trị từng cấp")}>C. Linh hoạt theo từng nâng cấp: cố định, phần trăm hoặc bảng từng cấp</button>
  <button block variant="outline" color="secondary" onClick={() => GenUI.issueNewTurn("GDD — Công thức tăng sức mạnh hiệu ứng: D. Khác / Chưa quyết định")}>D. Khác / Chưa quyết định</button>
</box>

Có thể thêm **Ghi chú:** để quy định cách tăng riêng cho từng hiệu ứng.
