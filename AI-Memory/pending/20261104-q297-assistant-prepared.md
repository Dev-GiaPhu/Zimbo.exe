# Phản hồi AI chuẩn bị sau quyết định GDD Q297

Ngày ghi nhận: 04/11/2026.
Vai trò: assistant.
Trạng thái: message.prepared — chỉ là nội dung dự kiến trước khi phát hành; chưa có xác nhận message.completed hay message_id từ nền tảng.
Nguồn: cuộc trò chuyện hiện tại về GDD Zimbo.exe.

## Quyết định và kết quả thực hiện

Q297 A: XP cần lên Level kế tiếp tăng lũy tiến bằng tỷ lệ phần trăm của ngưỡng XP Level trước. Công thức `T(n+1) = ceil(T(n) × (1 + r/100))`; giá trị XP yêu cầu đã làm tròn lên của Level trước làm cơ sở theo Q295. XP cơ sở và tỷ lệ % chỉnh được trong Unity Inspector, chưa chốt giá trị mặc định. Giữ Q287, Q293, Q294 về tăng Level và XP dư.

Đã lưu GDD với commit `2103ddb083940bf1aadf0e67b289f2dcac3899c1`.
Đã lưu Project Context với commit `e391d14db2480a20f69b3fe882a1ac0bfe5f9472`.
Đã lưu nguyên văn lựa chọn user Q297 với commit `e6897e49f6ed5d0e39766015f9658fb4f75eed94`.
Đã xác minh GDD có Q297 và chỉ mục Q298, Context có Q297, nhánh main giữ HEAD `d7a6cc427a86f0af32f64de695d58f95f1719730`. Chưa code, compile, test Unity.

## Câu hỏi mới dự kiến

GDD Q298 — Phạm vi tỷ lệ tăng XP Zimbo theo ngày World: A. Một tỷ lệ chung cho mọi loại Zimbo (XP gốc từng loại vẫn khác nhau); B. Tỷ lệ riêng cho mỗi loại Zimbo; C. Hỗ trợ tỷ lệ chung và override riêng từng loại; D. Khác / Chưa quyết định. Có ghi chú tự do. Chỉ là câu hỏi dự kiến, chưa có quyết định.
