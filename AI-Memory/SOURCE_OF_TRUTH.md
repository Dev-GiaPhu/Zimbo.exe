# Nguồn sự thật — không trộn thiết kế, code và bộ nhớ

## Tài liệu chính thức (nhánh `ai-context`, chỉ đọc trong lượt này)
- [GDD sống](https://github.com/Dev-GiaPhu/Zimbo.exe/blob/ai-context/ZIMBO_GAME_DESIGN_DOCUMENT.md)
- [Project Context kỹ thuật](https://github.com/Dev-GiaPhu/Zimbo.exe/blob/ai-context/ZIMBO_PROJECT_CONTEXT.md)
- [Quy tắc AI](https://github.com/Dev-GiaPhu/Zimbo.exe/blob/ai-context/AI_PROJECT_WORKING_RULES.md)

## Mã nguồn/asset Unity
- [`main` — code đã push](https://github.com/Dev-GiaPhu/Zimbo.exe/tree/main).
- **Ưu tiên file Unity local mới nhất người dùng gửi** khi code trên GitHub cũ hoặc khác. Không viết đè code đã hoạt động chỉ vì repository chưa cập nhật.
- Không tuyên bố “đã test Unity” chỉ vì đọc script hoặc thấy commit.

## Vai trò bộ nhớ thử nghiệm
Thư mục `AI-Memory/` trên `feature/ai-project-memory` ghi ngắn những điểm cần nạp nhanh, liên kết sang bằng chứng gốc. **Không sao chép toàn văn** GDD/Context 375k ký tự vào đây vì tạo hai phiên bản dễ mâu thuẫn.

## Thứ tự xử lý khi mâu thuẫn
1. Yêu cầu hoặc đính chính mới nhất trực tiếp từ người dùng.
2. GDD/Context chính thức trên `ai-context` cho quyết định thiết kế đã chốt và lịch sử.
3. File Unity local mới nhất người dùng cung cấp cho hiện trạng code cần sửa.
4. Code/asset đã commit trên `main`, có ghi rõ HEAD và thời điểm kiểm tra.
5. Bộ nhớ ngắn ở `AI-Memory/` cho việc tìm nhanh.
6. Suy đoán AI — **không coi là dữ kiện**.

Không lấy thứ tự này để tự giải quyết xung đột giữa ý định thiết kế và hiện trạng code: báo rõ chênh lệch. GDD v1.0 duyệt **khung**, không chứng minh Game V1 đã hoàn thành.

## Mốc tham khảo khi khởi tạo (2026-11-02; phải kiểm tra lại khi dùng)
- `main`: `d7a6cc427a86f0af32f64de695d58f95f1719730`.
- `ai-context`: `bc62c826916d357dcf7860fe416a24af5754bd8e`.
- Nhánh bộ nhớ trước lần bổ sung này: `98a030edeacb46d405c83c5b674f68feea95b4e9`.
Các SHA chỉ là mốc kiểm toán **không phải HEAD cố định** cho mọi chat sau.

## Phạm vi ghi
Yêu cầu trong lượt tạo bộ nhớ này **chỉ cho phép cập nhật `feature/ai-project-memory`**. Không ghi `ai-context`, `main`, nhánh gameplay hay repository khác. Mọi tác vụ ghi tương lai cần xác nhận quyền và nhánh trước khi thực hiện.
