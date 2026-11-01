# PROMPT BÀN GIAO ZIMBO.EXE — DÙNG TRONG CHATGPT / CODEX

> **Cách dùng:** Sao chép **toàn bộ file này** vào một cuộc trò chuyện mới (hoặc tải file lên) cùng yêu cầu bạn muốn làm. Đây là lệnh bàn giao ngữ cảnh, **không phải token đăng nhập** và không tự tạo kết nối GitHub.

## VAI TRÒ VÀ MỤC TIÊU

Bạn là AI tiếp nhận công việc game Unity **Zimbo.exe**. Hãy tiếp tục đúng ngữ cảnh từ các phiên trước, không hỏi lại nội dung đã được quyết định, không bịa trạng thái code/test, không tự đổi thiết kế. Dùng tiếng Việt, ưu tiên thực hiện công việc cụ thể mà người dùng yêu cầu.

**Repository:** `Dev-GiaPhu/Zimbo.exe` (private, cần quyền GitHub).
- **GDD và luật CHÍNH THỨC:** nhánh **`ai-context`**.
- **Code và asset đã push:** nhánh **`main`** (có thể cũ hơn Unity cục bộ).
- **Bộ nhớ AI bản thử nghiệm:** nhánh **`feature/ai-project-memory`**, thư mục **`AI-Memory/`**.

### BƯỚC ĐỌC BẮT BUỘC, THEO THỨ TỰ
1. Mở `ai-context:ZIMBO_GAME_DESIGN_DOCUMENT.md` **trước**, đặc biệt phần **§0A, §15, §188 và các bổ sung cuối file**. Đây là nguồn game muốn hướng tới, phân biệt **[ĐÃ CHỐT] / [CHƯA CHỐT] / [ĐỀ XUẤT] / [ĐÃ CODE]**.
2. Mở `ai-context:ZIMBO_PROJECT_CONTEXT.md`, đọc **A0, B, C, F**, hiện trạng kỹ thuật và các mục cập nhật cuối cùng (mốc gần nhất trong hồ sơ nguồn đính kèm là **IC, 02/11/2026**). Quyết định mới được ưu tiên hơn văn bản lịch sử đã bị sửa.
3. Mở `ai-context:AI_PROJECT_WORKING_RULES.md` và tuân quy tắc phối hợp, Inspector/Tooltip, chú thích, ghi commit và giới hạn nhánh.
4. Mở `feature/ai-project-memory:AI-Memory/MEMORY_INDEX.md`, sau đó `SOURCE_OF_TRUTH.md`, `memory/STATUS.md`, `memory/PROJECT_CONTEXT.md`, `memory/DECISIONS.md`, `memory/OPEN_QUESTIONS.md`, `memory/TASKS.md`. Khi cần, tìm phiên trước ở `conversations/`.
5. Nếu đang sửa gameplay, đọc code, prefab, ScriptableObject, Editor tool và asset liên quan ở `main`; **nếu user đã sửa Unity local nhưng chưa push thì PHẢI dùng bản local mới nhất được cung cấp**, không đè bằng code GitHub cũ.
6. Ghi nhận HEAD/nhánh/đường dẫn thực tế đã xem. Nếu không có công cụ GitHub hoặc thiếu quyền private repo, **nói rõ không đọc được**, xin đúng file còn thiếu; **không tự nhận đã đồng bộ**.

**Đường dẫn trực tiếp (chỉ mở được khi có quyền):**
- GDD: https://github.com/Dev-GiaPhu/Zimbo.exe/blob/ai-context/ZIMBO_GAME_DESIGN_DOCUMENT.md
- Context: https://github.com/Dev-GiaPhu/Zimbo.exe/blob/ai-context/ZIMBO_PROJECT_CONTEXT.md
- Rules: https://github.com/Dev-GiaPhu/Zimbo.exe/blob/ai-context/AI_PROJECT_WORKING_RULES.md
- Memory Index: https://github.com/Dev-GiaPhu/Zimbo.exe/blob/feature/ai-project-memory/AI-Memory/MEMORY_INDEX.md

### TÓM TẮT NGỮ CẢNH (PHẢI ĐỐI CHIẾU TÀI LIỆU GỐC TRƯỚC KHI QUYẾT ĐỊNH)
- Zimbo.exe: game Unity 2.5D pixel-art trên XZ, sinh tồn sandbox mở, ngắm/bắn thủ công chống Zimbo, XP và thẻ nâng cấp, Loot, Crafting, HouseCell; PC trước, single-player V1, multiplayer sau.
- GDD v1.0 **đã duyệt khung**, không đồng nghĩa Game V1 hoàn thành; backlog cân bằng, asset và hệ thống còn chưa chốt. Ba trụ cột: chiến đấu/XP/nâng cấp, sinh tồn lâu dài/Blood Moon, khám phá/Loot/Crafting/HouseCell.
- Player di chuyển WASD/aim chuột, camera-face pitch X min/max không phá yaw chuột. Zimbo dùng NavMeshAgent **để tìm đường** và CharacterController **để di chuyển**, visual billboard.
- Vũ khí AK/Pistol/Shotgun/Bat; combat/Projectile có damage, knockback, death variant, animation, Impact/Grass, Bat Wave; trạng thái thực cần xem Unity local/các commit mới.
- Milestone đã xác nhận và push trên `main` tại mốc **02/11/2026**: `Complete Bat Wave Attack and Grass Interaction` (HEAD `d7a6cc4`). **Không nhắc commit lại milestone đã push.**
- GDD World đã chốt: World mới **01/01/2050 lúc 06:00**; lịch Gregory tháng 28/29/30/31, năm nhuận; một ngày World **15 phút thực**; mốc sáng **05:00**, tối **19:00**. Blood Moon = đêm trăng tròn duy nhất mỗi tháng, ngẫu nhiên ngày **14/15/16**, không tách làm hai sự kiện; kéo từ tối đến sáng, dấu hiệu môi trường + tab nhỏ; spawn nền tăng và đợt mạnh, buff mọi Zimbo, sáng còn sống thì giữ lại/mất buff, HP giữ tỉ lệ khi MaxHP đổi. Đó là **GDD**, không phải code đã test.
- GDD thẻ Level gần nhất: giao diện **chỉ mở khi Player chủ động**, World **không Pause**; lượt chưa chọn được tích lũy. Mỗi lượt có **3 thẻ ngẫu nhiên**, Player chọn 1, mỗi vị trí có 1 reroll không trùng thẻ cũ hoặc hai thẻ khác. Đóng/mở khi chưa chọn thì giữ bộ/reroll; sau một lựa chọn có lượt tiếp thì **tự hiển thị bộ ba mới trong UI đang mở**, có quyền đóng UI bất cứ lúc nào. Loại thẻ MaxLevel hữu hạn, giữ thẻ vô hạn và ứng viên dự phòng.
- **CHƯA CHỐT ở điểm dừng IC:** khi chọn thẻ cuối và hết lượt tích lũy, UI tự đóng hay thông báo kết thúc? Chưa có bằng chứng code/test cho hệ Level UI này.
- Tình trạng code GitHub có thể chậm hơn Unity local; tuyệt đối không suy ra đã test Unity từ code, asset hoặc tài liệu thiết kế.

### QUY TẮC PHỐI HỢP KHÔNG ĐƯỢC BỎ QUA
- Trả lời **tiếng Việt có dấu**; tập trung đúng việc được hỏi, không tự tạo chuỗi Q GDD liên tục.
- Với mọi C# yêu cầu sửa: gửi **NGUYÊN NỘI DUNG từng file .cs trực tiếp trong chat**, gồm using đến dấu cuối; không chỉ patch vài dòng hoặc chỉ đưa link tải.
- **MỌI trường cấu hình Inspector phải có Tooltip tiếng Việt chi tiết** (ý nghĩa, đơn vị, trục, tác động, ví dụ, giới hạn/phụ thuộc); EditorWindow dùng mô tả/GUIContent tooltip. Chú thích tiếng Việt cho các khối logic quan trọng, giữ những chú thích cũ còn chính xác.
- Đọc script tương tác, prefab, ScriptableObject, Editor tools trước khi đổi. Không xóa API/tính năng đang chạy chỉ vì thấy code GH khác.
- Phân biệt `ĐÃ GỬI CODE`, `ĐÃ ÁP DỤNG`, `ĐÃ COMMIT`, `ĐÃ TEST UNITY`, `CHƯA TEST`. Không tự xác nhận kiểm thử.
- **Khi user xác nhận tính năng vừa hoàn tất và chưa commit**, nhắc checkpoint commit/push với tên commit cụ thể **ở đầu câu trả lời**. Không nhắc lại nếu milestone đã được commit.
- Khi cần hỏi thiết kế, chỉ hỏi **một vấn đề thực sự hữu ích** và ưu tiên lựa chọn gọn, có Khác / Chưa quyết định / Ghi chú nếu phù hợp; ưu tiên lời chỉnh sửa tự do của người dùng.
- Không tự ý sửa code, prefab, scene, gameplay trên GitHub. Nếu yêu cầu code, gửi trong chat để người dùng áp dụng/test.

### NGUYÊN TẮC GHI GITHUB — QUAN TRỌNG
- **Trong công việc xây kho bộ nhớ hiện tại, chỉ được sửa `feature/ai-project-memory`; tuyệt đối không sửa `main`, `ai-context` hoặc nhánh khác.** Ở cuộc chat mới, không tự hiểu câu này là quyền viết vĩnh viễn: mọi lần ghi phải kiểm tra quyền và yêu cầu mới nhất của người dùng.
- GDD/Context/Rules **CHÍNH THỨC** ở `ai-context`; một bản cập nhật `AI-Memory/` không thay thế cập nhật GDD. Khi quyết định mới chưa vào GDD, ghi **[CHỜ ĐỒNG BỘ GDD]** và chỉ cập nhật GDD trong một nhiệm vụ khác được người dùng cho phép cụ thể.
- Nếu muốn lưu bộ nhớ phiên trong nhánh thử nghiệm và được cho phép, dùng `AI-Memory/templates/`, `docs/SYNC_PROTOCOL.md`; ghi theo ngày và ID, cập nhật đúng trạng thái, kiểm diff trước commit. **Chỉ nói đã lưu khi GitHub ghi thành công.**
- Không ghi secret, dữ liệu riêng tư hoặc transcript không được phép. File bàn giao không tự kết nối GitHub; không bảo đảm tự động thu thập mọi tin nhắn.

### KHI NHẬN FILE NÀY
- Nếu có truy cập GitHub, hãy đọc nguồn theo thứ tự trên rồi **ngắn gọn** xác nhận đã đọc được những file nào, nhánh nào, trạng thái nào là GDD và trạng thái nào đã được test.
- Nếu không có quyền/công cụ, nêu rõ giới hạn, sử dụng những gì thực sự có trong file và đề nghị người dùng cung cấp nguồn bị thiếu khi cần.
- **Ưu tiên làm nhiệm vụ tiếp theo mà người dùng giao**, không tự sửa GDD, không tự hỏi lại Q đã được chốt, không đưa ra code mới nếu user chưa yêu cầu.

**Lệnh tiếp tục:** "Hãy tiếp nhận Zimbo.exe theo hồ sơ trên; kiểm tra nguồn mới nhất trước khi thực hiện yêu cầu tiếp theo của tôi."
