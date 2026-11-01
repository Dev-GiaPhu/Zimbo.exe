# Những gì có thể và không thể lưu

## Có thể lưu khi môi trường hoặc người dùng cung cấp
- Toàn bộ tin nhắn và phản hồi người dùng nhìn thấy, gồm code, Markdown, bảng, công thức và dữ liệu cấu trúc.
- Lệnh gọi tool, arguments, kết quả, lỗi, các sự kiện phê duyệt, đường dẫn đọc/ghi, diff/commit và trạng thái thực thi **nếu host xuất được**.
- Tệp tải lên, đầu ra AI tạo ra, hình/audio/video, checksum, nội dung nhị phân **nếu có file gốc và quyền chia sẻ**.
- Timeline với hai loại thời gian: thời gian nguồn (có thể thiếu) và thời gian bộ ghi quan sát.
- Phân nhánh hội thoại và các chỉnh sửa khi nguồn có metadata.

## Không thể khẳng định có
- Suy luận riêng tư/chain-of-thought hay hướng dẫn nội bộ không được nền tảng cung cấp.
- Thao tác tool trong ChatGPT chính thức khi bản export không bao gồm.
- Binary gốc của tệp nếu bản xuất chỉ chứa một tham chiếu hết hạn.
- Những phiên đã bị xóa hoặc nền tảng không xuất được.
- AI biết cùng lúc mọi phiên không giới hạn trong cửa sổ ngữ cảnh.

## Chính sách lưu
1. Không thu thập hoặc commit nội dung riêng tư của các thành viên khi chưa được phép.
2. Không lưu token, cookie, session key, HTTP Authorization headers, mật khẩu, khóa riêng hay thông tin đăng nhập, kể cả nếu tool result tình cờ chứa chúng. Người dùng phải rà soát/loại trừ trước khi nhập.
3. Không đưa bản xuất **toàn tài khoản** lên repo nhóm. Lọc chính xác conversation ID và dự án trước khi nhập; lựa chọn `--approved` có nghĩa người thực hiện đã kiểm tra quyền chia sẻ.
4. Lưu `capture.gap` rõ ràng nếu chỉ có metadata/URL mà không có bytes. Không dựng dữ liệu giả.
5. Repo có giới hạn thực tế về dung lượng và tần suất push. Recorder chia đoạn JSONL và binary 8 MiB để tránh vượt giới hạn *mỗi đối tượng*, không có nghĩa tổng dung lượng GitHub là vô hạn.
6. Các bộ ghi và import chạy cục bộ; không tự push GitHub hay tự gửi dữ liệu ra dịch vụ bên ngoài.

## Khả năng nền tảng
- **ChatGPT:** tài khoản đủ điều kiện có thể yêu cầu xuất dữ liệu (Settings → Data controls → Export); dùng `import_chatgpt.py` với ID hội thoại cụ thể. Bản export **không bảo đảm** tool trace, file gốc hoặc UI payload đầy đủ.
- **Codex:** nguồn sự kiện có thể xây qua Codex SDK/app-server hoặc một host do người dùng điều khiển. Recorder hiện là thư viện/CLI nhận sự kiện; **chưa có adapter tự động hoàn chỉnh**.
- **MCP:** có thể bổ sung công cụ đọc/ghi kho nhớ ở giai đoạn tiếp theo, nhưng file bàn giao không tự cài kết nối MCP hoặc cấp quyền.

## Bất biến
- `main`: chỉ code/gameplay thực.
- `ai-context`: tài liệu làm việc/GDD/luật/tiến độ chính thức.
- Nhánh bộ nhớ: chỉ kho dữ liệu, cấu trúc, công cụ lưu/truy xuất. **Không sử dụng bộ nhớ để tự chỉnh hai nhánh còn lại.**
