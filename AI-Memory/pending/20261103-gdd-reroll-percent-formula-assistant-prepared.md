# Phản hồi AI — quyết định công thức Reroll theo phần trăm

- Loại: `message.prepared`
- Ngày chuẩn bị: 2026-11-03 (Asia/Ho_Chi_Minh)
- Message ID/timestamp phát hành và callback hoàn tất: không được cung cấp
- Capture: `partial`; đã có phần trả lời đầu hiển thị, phần kết thúc dưới đây được chuẩn bị trước khi gửi.
- Tin người dùng liên quan: `AI-Memory/pending/20261103-gdd-reroll-percent-formula-user.md`
- GDD đã đồng bộ: commit `e19f23deba6e3530e5131c0ca569186eb586e33a` trên `ai-context`
- Context đã đồng bộ: commit `f98e037cb0c257d6774003d2b6ecfc791f44d640` trên `ai-context`

## Nội dung phản hồi AI đã/chuẩn bị hiển thị

**[ĐÃ CHỐT GDD] — Phương án B: Giá Reroll tăng theo tỷ lệ phần trăm sau mỗi lần mua.**

Quy tắc được xác định như sau:

- Giá Reroll tiếp theo tăng theo tỷ lệ % so với giá trước đó.
- **Giá khởi điểm** và **tỷ lệ tăng (%)** đều chỉnh được trong Unity Inspector.
- Chỉ tính những lần mua Reroll thành công.
- Tổng số lần mua được cộng dồn trong World hiện tại.
- Sang World mới, bộ đếm được đặt lại.
- Mỗi vị trí thẻ vẫn chỉ được mua thêm tối đa một Reroll sau lượt miễn phí.

Công thức dự kiến triển khai: `P_n = P_0 (1+r/100)^n`, trong đó `P_0` là giá khởi điểm, `r` là phần trăm tăng sau mỗi lần mua và `n` là tổng số lượt mua thành công trước đó trong World. Giá trị cụ thể và quy tắc làm tròn chưa chốt.

Đã cập nhật GitHub trên `ai-context`: GDD commit `e19f23deba6e3530e5131c0ca569186eb586e33a`, Project Context commit `f98e037cb0c257d6774003d2b6ecfc791f44d640`. Tin nhắn lựa chọn của người dùng đã được ghi vào `feature/ai-project-memory` (commit `6816974a2d1d6b82c5386c564fb481d9aa3cf80d`). Nhánh `main` không thay đổi. Chưa triển khai hoặc kiểm thử Unity.

Câu hỏi GDD tiếp theo: Làm tròn giá Reroll khi giá tính ra số lẻ? A. Làm tròn lên; B. Làm tròn số nguyên gần nhất; C. Làm tròn xuống; D. Khác / Chưa quyết định. Có thể trả lời bằng một chữ cái kèm ghi chú.
