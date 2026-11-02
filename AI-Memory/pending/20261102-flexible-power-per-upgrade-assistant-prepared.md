# Prepared assistant reply — flexible per-card stat and effect design

- Recorded date: 2026-11-02; original publication timestamp unavailable
- Actor: assistant
- Event: message.prepared; capture_status=partial; not host-confirmed message.completed
- Related user message: AI-Memory/pending/20261102-flexible-power-per-upgrade-user.md
- Pending Archive v2 integration; not yet in events.jsonl

## Prepared user-visible response

<row align="center" gap={2}>
  <icon name="check-circle" color="success" size="lg"/>
  **GDD — ĐÃ CHỐT PHƯƠNG ÁN B**
</row>

Mỗi loại nâng cấp trong Zimbo.exe có thể được thiết kế theo một trong ba hướng: **chỉ tăng chỉ số**, **chỉ có hiệu ứng/cơ chế gameplay đặc biệt**, hoặc **kết hợp cả hai**.

Không bắt buộc mọi thẻ đều có đồng thời hai yếu tố. Ở cấp hệ thống, vẫn giữ định hướng bậc càng cao thì nâng cấp càng mạnh, cùng các quy tắc độ hiếm, rút thẻ, reroll và Max Level đã chốt.

**Đã cập nhật và xác minh GitHub:**

- GDD và Project Context trên `ai-context`: commit `af57f46`.
- Tin nhắn gốc trên nhánh bộ nhớ: commit `08d1583` (vùng chờ hợp nhất).
- Không sửa `main`; chưa triển khai hoặc kiểm thử Unity.

### GDD — Hiệu ứng đặc biệt phát triển thế nào khi nâng cấp lên cấp tiếp theo?

Khi Player chọn lại một loại nâng cấp có hiệu ứng đặc biệt và nâng cấp đó chưa Max Level, hiệu ứng nên phát triển ra sao?

<box gap={2}>
  <button block variant="outline" color="primary" onClick={() => GenUI.issueNewTurn("GDD — Phát triển hiệu ứng nâng cấp khi lên cấp: A. Tăng sức mạnh hiệu ứng ở mỗi cấp")}>A. Hiệu ứng mạnh lên ở mỗi cấp</button>
  <button block variant="outline" color="primary" onClick={() => GenUI.issueNewTurn("GDD — Phát triển hiệu ứng nâng cấp khi lên cấp: B. Hiệu ứng thay đổi hoặc mở thêm khả năng ở các mốc cấp xác định")}>B. Hiệu ứng mở rộng ở các mốc cấp nhất định</button>
  <button block variant="outline" color="primary" onClick={() => GenUI.issueNewTurn("GDD — Phát triển hiệu ứng nâng cấp khi lên cấp: C. Linh hoạt theo từng nâng cấp, có thể tăng mỗi cấp, theo mốc hoặc kết hợp")}>C. Linh hoạt theo loại nâng cấp, có thể dùng cả hai cách</button>
  <button block variant="outline" color="secondary" onClick={() => GenUI.issueNewTurn("GDD — Phát triển hiệu ứng nâng cấp khi lên cấp: D. Khác / Chưa quyết định")}>D. Khác / Chưa quyết định</button>
</box>

Bạn có thể thêm **Ghi chú:** hoặc đưa ra phương án riêng.
