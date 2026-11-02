# Bản phản hồi AI chuẩn bị — phân biệt các nhóm nâng cấp và chọn thẻ đã sở hữu

- Ngày: 2026-11-02 (theo ngữ cảnh; không phải timestamp chính thức)
- Trạng thái: `message.prepared` / `partial`, không có callback `message.completed`
- Liên hệ: tin nhắn "tôi muốn làm rõ hiệu ứng và cơ chế đặc biệt và chỉ số và cách khi chọn các thẻ đã có"
- Ghi chú: giữ bản nội dung chuẩn bị dưới dạng Markdown; giao diện minh họa tương tác có thể có khác biệt khi phát hành

## Văn bản phản hồi dự kiến

Để thiết kế hệ thống thẻ nâng cấp của **Zimbo.exe** rõ ràng và dễ mở rộng, chúng ta cần phân biệt ba khái niệm: **chỉ số**, **hiệu ứng đặc biệt** và **cơ chế đặc biệt**.

Trong GDD hiện tại, hiệu ứng và cơ chế đặc biệt đang được xếp chung một nhóm. Tôi đề xuất phân biệt chúng về mặt thiết kế, sau đó làm rõ cách chúng phát triển khi Player chọn lại thẻ đã sở hữu.

### 1. Phân biệt ba loại tác dụng nâng cấp

**A. Chỉ số (Stats):** Thay đổi một giá trị đã tồn tại trong hệ thống Player hoặc vũ khí, không tạo ra quy tắc gameplay mới. Ví dụ: tăng 10% tốc độ di chuyển, tăng MaxHP, tăng tốc độ bắn hoặc tăng sát thương.

**B. Hiệu ứng đặc biệt (Special Effects):** Một tác dụng có điều kiện kích hoạt, thời gian tồn tại, xác suất hoặc phạm vi ảnh hưởng. Ví dụ: khi nhận sát thương, Player được tăng tốc trong 3 giây; khi bắn trúng Zimbo, có 20% xác suất làm chậm mục tiêu. Không chỉ là Particle/VFX mà tác động gameplay.

**C. Cơ chế đặc biệt (Special Mechanics):** Thêm hoặc thay đổi cách một hành động, hệ thống hay tương tác hoạt động. Ví dụ: đạn có khả năng xuyên thêm mục tiêu; một lần bắn tạo thêm đạn phụ; một đòn Bat có thêm sóng phụ. Cơ chế có thể chứa các chỉ số và hiệu ứng riêng để nâng cấp tiếp.

Các ví dụ trên chỉ minh họa cách phân loại, **chưa phải danh sách thẻ được duyệt**.

### 2. Điều gì xảy ra khi chọn lại thẻ đã có?

Ví dụ minh họa thẻ Tăng tốc độ Max Level 3: chọn đầu tiên nhận cấp 1; chọn lại lần 2 nhận cấp 2; chọn lại lần 3 nhận cấp 3. Cấp 3/3 là MAX; thẻ không xuất hiện trong những lượt chọn hoặc reroll tiếp theo.

- **Chưa sở hữu:** Chọn lần đầu thì nhận nâng cấp cấp 1.
- **Đã sở hữu, chưa Max:** Chọn lại cùng loại thì tăng một cấp cho nâng cấp hiện có, không tạo bản sao.
- **Đã Max:** Loại thẻ đó khỏi danh sách xuất hiện.
- **Nâng cấp vô hạn:** Có thể tiếp tục xuất hiện và tăng cấp.

Trong một bộ ba thẻ, cùng loại nâng cấp không xuất hiện hai lần, nhưng **thẻ Player đã sở hữu vẫn có thể xuất hiện** nếu chưa Max.

### 3. Mỗi loại nâng cấp phát triển khi tăng cấp như thế nào?

| Loại | Cấp 1 | Khi chọn lại |
|---|---|---|
| Chỉ số | Nhận chỉ số tăng | Chỉ số tiếp tục tăng |
| Hiệu ứng | Nhận hiệu ứng | Hiệu lực tăng mỗi cấp |
| Cơ chế | Mở cơ chế | Cơ chế mạnh hơn mỗi cấp |
| Kết hợp | Nhận nhiều tác dụng | Các thành phần phát triển theo thiết kế của thẻ |

GDD đã chốt rằng hiệu ứng đặc biệt mạnh hơn ở mỗi cấp hợp lệ, nhưng chưa chốt cách tính cụ thể. Chẳng hạn, hiệu ứng làm chậm có thể mạnh hơn do tăng mức làm chậm, kéo dài thời gian hoặc tăng xác suất kích hoạt. Không nhất thiết phải tăng cả ba.

Với cơ chế đặc biệt, chúng ta còn cần làm rõ việc tăng cấp chỉ cải thiện cơ chế đã mở hay có thể bổ sung chức năng mới.

### Câu hỏi GDD kế tiếp

**Khi Player chọn lại một thẻ có cơ chế đặc biệt, cách tăng cấp nào phù hợp?**

A. Chỉ tăng sức mạnh/thông số của cơ chế đã mở ở cấp 1.
B. Có thể vừa tăng sức mạnh từng cấp, vừa mở thêm tính năng liên quan ở một số cấp.
C. Linh hoạt theo từng loại thẻ, không áp cùng một cách cho tất cả.
D. Khác / Chưa quyết định.

Có thể kèm ghi chú tùy chọn. Chưa lựa chọn nào được chốt hoặc ghi vào GDD chính thức.
