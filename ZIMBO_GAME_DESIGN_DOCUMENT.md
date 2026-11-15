# ZIMBO.EXE — GAME DESIGN DOCUMENT (GDD) v1.0 — KHUNG THIẾT KẾ ĐÃ CHỐT

> **Phiên bản:** 1.0 — Q188 A: Khung thiết kế đã duyệt; backlog cho chi tiết chưa chốt
> **Cập nhật:** 2026-11-01
> **Vị trí bắt buộc:** Nhánh `ai-context` của repository `Dev-GiaPhu/Zimbo.exe`.
> **Vai trò:** Nguồn định hướng *game muốn trở thành gì* cho mọi cuộc trò chuyện, quyết định tính năng và cập nhật roadmap.
> **Mức chốt:** **GDD v1.0 — KHUNG ĐỊNH HƯỚNG ĐÃ CHỐT theo Q188 A**. Backlog chưa được duyệt chi tiết; Game V1 chưa có bằng chứng hoàn thành.
> **Lưu ý:** Đây là tài liệu thiết kế nội bộ phục vụ AI và người phát triển; không phải bằng chứng mọi tính năng đã hoạt động trong Unity.

## 0. Cách đọc và quy tắc xác thực

- **[ĐÃ XÁC NHẬN]**: Người dùng đã phát biểu rõ yêu cầu hoặc xác nhận thiết kế/hành vi.
- **[HIỆN CÓ]**: Có bằng chứng trong code/asset/GitHub hoặc do người dùng xác nhận đã chạy; KHÔNG tự suy ra đó là thiết kế game cuối cùng.
- **[ĐỀ XUẤT]**: Gợi ý của AI để người dùng duyệt, KHÔNG tự biến thành quyết định.
- **[CHƯA CHỐT]**: Chưa được người dùng mô tả đủ để quyết định. Không mặc định theo game zombie/survival thông thường.

**Nguồn ưu tiên:** Mô tả mới nhất của người dùng > file/tài liệu GDD do người dùng cung cấp > những quyết định đã được chốt tại GDD này > mã/asset/nhật ký kỹ thuật hiện tại > suy luận của AI. Nếu có mâu thuẫn, ghi rõ, hỏi đúng điểm quyết định thay vì lặng lẽ thay thiết kế.

Mỗi lần người dùng kể về game, cơ chế mong muốn, trải nghiệm hoặc cảm hứng: trích xuất thông tin có liên quan và cập nhật GDD khi được phép. Không đưa tài liệu AI vào `main` hay nhánh gameplay. Không hỏi dồn nhiều câu; ưu tiên **một câu thiết kế quan trọng nhất mỗi lượt** khi thật sự cần.

## 0A. QUY TRÌNH GDD SỐNG VÀ BÀN GIAO CHAT MỚI (31/10/2026)

**[QUY TRÌNH ĐANG SỬ DỤNG — KHÔNG PHẢI QUYẾT ĐỊNH TRIỂN KHAI TÍNH NĂNG]** Dành cho AI tiếp nhận dự án Zimbo.exe ở cuộc trò chuyện mới. Đọc phần này trước khi tự chọn câu hỏi hoặc khẳng định trạng thái phát triển.

1. **Nguồn dữ liệu:** Đọc phiên bản mới nhất của **`ZIMBO_GAME_DESIGN_DOCUMENT.md` trên nhánh `ai-context`**, tiếp đến **`ZIMBO_PROJECT_CONTEXT.md`**, và **`AI_PROJECT_WORKING_RULES.md`** cùng nhánh. Nếu làm code, mới đọc code/roadmap và ưu tiên file Unity local mới nhất người dùng cung cấp. `main` không phải nơi lấy GDD hiện hành.
2. **Sau Q188 A — đính chính trực tiếp ngày 01/11/2026:** Khung GDD v1.0 đã chốt nhưng **KHÔNG phải điểm dừng làm rõ thiết kế**. Không tự tạo chuỗi Q189 bắt buộc hoặc hỏi dồn cho đủ số; **chủ động phát hiện và hỏi tiếp các khoảng trống thiết kế có giá trị nhằm củng cố GDD đầy đủ, nhất quán nhất có thể, kể cả khi câu hỏi không trực tiếp chặn công việc Unity hiện tại**. Ưu tiên vấn đề ảnh hưởng lớn đến vòng chơi, trải nghiệm, tương tác hệ thống, tính khả thi và phạm vi V1 trước thông số nhỏ. Mỗi lượt hỏi tối đa một vấn đề thiết kế trọng tâm khi phù hợp; không hỏi lặp điều đã chốt, không bịa phần chưa quyết; luôn cho phép Khác/Ghi chú thêm/Chưa quyết định. Khi người dùng đang yêu cầu thực hiện công việc rõ ràng, không dùng câu hỏi phụ làm cản trở việc đó.
3. **Sau khi người dùng chọn:** Đọc lại GDD hiện hành, giải thích ngắn lựa chọn mới; **ưu tiên ghi chú tự do và lời sửa của người dùng hơn tên đáp án** nếu hai phần khác nhau; sửa các phát biểu cũ đã bị thay thế, bổ sung mục thiết kế mới và cập nhật phiên bản/ngày/điểm chưa quyết định. Không trộn **[ĐÃ CHỌN TRONG Ý TƯỞNG ĐANG CÂN NHẮC]** với **[TÍNH NĂNG ĐÃ DUYỆT V1]** hay **[ĐÃ TRIỂN KHAI/TEST]**.
4. **Đồng bộ đúng hai nơi:** Lưu lựa chọn chi tiết vào GDD và thêm ghi chú bàn giao ngắn vào Project Context **CHỈ trên nhánh `ai-context`**, sau khi đọc SHA hiện hành; ghi nhận commit thực tế. Không sửa `main`, nhánh gameplay, code Unity hoặc roadmap khi chỉ đang bàn ý tưởng. Nếu thao tác GitHub thất bại, nói thật rằng chưa lưu được.
5. **Bảo toàn quyết định:** Thông tin trực tiếp mới nhất của người dùng có ưu tiên cao nhất. Không tự tạo cơ chế chưa được hỏi/duyệt, không đặt thông số mặc định như thể đã xác nhận. Phân biệt các nhánh quyết định riêng (mở rộng vs tháo dỡ, trong/ngoài nhà, xử lý vật trong túi v.v.).
6. **Tiếp tục ở đâu:** **GDD v1.0 §188 ĐÃ CHỐT KHUNG theo Q188 A; KHÔNG CÓ Q189 BẮT BUỘC.** Cần đọc **đầy đủ tất cả §§1–188** của GDD thay vì chỉ dựa vào dòng bàn giao rút gọn này; toàn bộ chi tiết và giới hạn đã quyết định vẫn được giữ nguyên trong từng mục. **Ngôn ngữ các tài liệu AI phải là tiếng Việt có dấu**, trừ tên code, log, path, thuật ngữ kỹ thuật; không sửa lệch ý user. **§110:** V1 chơi đơn, multiplayer sau V1. **§§122–126:** khai thác Loot và tài nguyên có chọn lọc; cây trồng từ mầm (mầm đến từ cây hoặc Loot), cây tự lớn và có thể tăng tốc nhờ chăm sóc; đá và kim loại tái tạo vị trí ngẫu nhiên gần khu vực cũ. **§§127–131:** cạn đói hoặc khát thì mất HP ngay theo thời gian + đi chậm + màn tối; ăn/uống chỉ hồi đến khoảng 50% Max HP, băng gạc có thể hồi hơn; băng gạc có từ Loot và Crafting, hồi HP và sử dụng tức thì. **§§132–137:** recipe cơ bản Craft trong Inventory, biết sẵn; recipe nâng cao cần trạm, mở nhờ Craft vật phẩm liên quan, học riêng World, recipe chưa học ẩn hoàn toàn; khi mở recipe thông báo nhỏ không dừng game. **§§138–144:** Craft cơ bản tức thì, nâng cao cần thời gian; được rời trạm; thành phẩm giữ tại trạm, mỗi trạm một việc; phải lấy thành phẩm trước khi Craft tiếp; không có thông báo hoàn tất từ xa; tiến độ vẫn tiếp tục khi Chunk unload trong World đang chơi. **§145 ĐÃ ĐÍNH CHÍNH (KHÁC):** chơi đơn thoát World thì lưu + tạm dừng, trở lại tiếp tục; multiplayer tương lai nếu còn người trong World thì Craft tiếp tục, chưa chốt khi người cuối rời hoặc server tắt. **§146:** hủy Crafting nâng cao và hoàn 100% nguyên liệu. **§147:** trả vào Inventory nếu đủ chỗ, thiếu thì rơi đất, không giữ trạm. **§148 ĐÃ CHỐT (A):** trả lượng tối đa Inventory có thể chứa, **phần dư rơi đất**, kể cả chỉ một phần stack. **§149 ĐÃ CHỐT (B):** phần nguyên liệu không chứa được rơi **gần trạm Crafting liên quan**, không rơi mặc định tại Player hoặc vị trí Player bắt đầu chế tạo; vị trí trống cụ thể vẫn chưa chốt. **§150 ĐÃ CHỐT (A):** muốn hủy Crafting nâng cao đang chạy, Player **phải quay lại gần trạm** để thực hiện; **không hủy từ xa**. Chưa chốt cự ly tương tác và thao tác UI/phím. **§151 ĐÃ CHỐT (B):** lấy tối đa lượng thành phẩm Inventory chứa được, phần dư giữ tại trạm, không rơi đất; phải lấy hết mới bắt đầu chế tạo mới (§142). **§152 ĐÃ CHỐT (KHÁC):** chuyển nguyên liệu từ Inventory vào các ô Crafting. **§153 ĐÃ CHỐT (B):** khi Player chọn công thức và xác nhận chế tạo, hệ thống tự động chuyển đúng nguyên liệu cần thiết vào các ô Crafting; không yêu cầu kéo thả thủ công. **§154 ĐÃ CHỐT (B):** nguyên liệu đã được tự chuyển vào ô Crafting vẫn nằm trong các ô suốt quá trình chế tạo; chỉ tiêu hao khi công việc hoàn tất. Nếu hủy khi còn đang chế tạo thì hoàn 100% theo §§146–150. **§155 ĐÃ CHỐT (A):** trong khi Crafting nâng cao đang chạy, các ô nguyên liệu bị khóa; Player không thể lấy riêng nguyên liệu, muốn lấy lại phải quay về gần trạm và hủy toàn bộ công việc (§§146–150). **§156 ĐÃ CHỐT (A):** khi Inventory thiếu bất kỳ nguyên liệu cần thiết nào, không bắt đầu Crafting nâng cao, không chuyển nguyên liệu vào ô Crafting và hiển thị nguyên liệu còn thiếu. **§157 ĐÃ CHỐT (B):** với trạm thuộc loại có thể tháo dỡ/di chuyển, cho phép thao tác kể cả lúc đang chạy công việc hoặc còn thành phẩm chờ nhận; cách xử lý công việc, nguyên liệu, thành phẩm khi tháo dỡ/di chuyển sẽ được chốt riêng, không tự mặc định giữ tiến trình. **§158 ĐÃ CHỐT (A):** khi tháo dỡ loại trạm được phép tháo dỡ mà vẫn có công việc Crafting nâng cao đang chạy, công việc **tự động bị hủy**, tiến trình **bị mất**, hoàn **100% nguyên liệu** theo §§146–149 (ưu tiên tối đa vào Inventory, phần dư rơi gần trạm). Không tự áp quy tắc này cho việc di chuyển không tháo dỡ hay cho thành phẩm đã hoàn tất. **§159 ĐÃ CHỐT (B):** khi tháo dỡ trạm Crafting còn thành phẩm đã hoàn tất nhưng chưa nhận, **toàn bộ thành phẩm chưa nhận rơi xuống đất gần vị trí trạm**, không tự chuyển vào Inventory và không giữ kèm trạm đã tháo dỡ. **§160 ĐÃ CHỐT (KHÁC + GHI CHÚ):** trạm Crafting **không di chuyển trực tiếp được**; muốn đổi vị trí phải **tháo dỡ trước, sau đó đặt lại**. Cách nói “tháo dỡ/di chuyển” ở §§157–159 phải hiểu theo đính chính này: chỉ có thao tác tháo dỡ, không có chế độ di chuyển riêng. Khi tháo dỡ, áp dụng §§158–159 cho công việc/thành phẩm. **§161 ĐÃ CHỐT (A):** tháo dỡ loại trạm Crafting cho phép tháo dỡ sẽ hoàn lại **nguyên vẹn vật phẩm trạm**, để Player có thể đặt lại ở nơi khác; **không** phân rã trạm thành nguyên liệu chế tạo. Quy tắc Q158–159 về nguyên liệu của công việc và thành phẩm vẫn độc lập. **§162 ĐÃ CHỐT (A):** nếu Inventory không có chỗ nhận vật phẩm trạm Crafting nguyên vẹn khi tháo dỡ, **vẫn cho tháo dỡ**, vật phẩm trạm **rơi xuống đất gần vị trí vừa tháo dỡ** để nhặt sau; không chặn thao tác và không làm mất trạm. **§163 ĐÃ CHỐT (C):** tháo dỡ trạm Crafting ngay khi Player thực hiện thao tác hợp lệ, **không hiện cảnh báo hoặc yêu cầu xác nhận**, kể cả khi công việc chưa xong hoặc thành phẩm chưa nhận. Vẫn áp dụng §§158–162 cho việc hủy tiến trình, hoàn nguyên liệu, thành phẩm rơi và vật phẩm trạm. **§164 ĐÃ CHỐT (C + GHI CHÚ):** trạm Crafting có thể nhận đòn tấn công và bị phá hủy bởi **cả Zimbo lẫn Player**. **Khi trạm đang chế tạo, trên khối Crafting hiển thị icon vật phẩm đang chế tạo và thanh thời gian/tiến độ**. Chưa chốt HP trạm, hình thức hiển thị chi tiết, cách xử lý tài nguyên nếu bị phá hủy do sát thương. **§165 ĐÃ CHỐT (A):** nếu trạm Crafting đang chế tạo bị đòn tấn công của Zimbo hoặc Player phá hủy, **toàn bộ nguyên liệu còn trong các ô Crafting rơi xuống đất gần vị trí trạm bị phá hủy**; không tự chuyển về Inventory, không mất nguyên liệu. Công việc đang chạy không còn trạm để tiếp tục; không khẳng định gì về vật phẩm trạm và thành phẩm đã hoàn tất khi bị phá hủy. **§166 ĐÃ CHỐT (A):** trạm Crafting bị Zimbo hoặc Player tấn công phá hủy **sau khi hoàn tất chế tạo** thì **toàn bộ thành phẩm chưa nhận rơi xuống đất gần vị trí trạm bị phá hủy**; không tự vào Inventory, không mất thành phẩm. Nếu đã nhận một phần, chỉ phần chưa nhận rơi. **§167 ĐÃ CHỐT (B):** trạm Crafting bị Zimbo hoặc Player tấn công phá hủy thì **vật phẩm trạm nguyên vẹn rơi xuống đất gần vị trí bị phá hủy**, để Player có thể nhặt và đặt lại; không mất hẳn trạm, không thay bằng một phần nguyên liệu tạo trạm. Quy tắc nguyên liệu đang Crafting (§165) và thành phẩm chờ nhận (§166) độc lập. **§168 ĐÍNH CHÍNH PHẠM VI (XEM §169):** “không có độ bền” chỉ có nghĩa **không có độ bền sử dụng/hao mòn qua quá trình Crafting**; **độ bền chịu sát thương để bị phá hủy là khái niệm khác**, không bị §168 loại bỏ. Không phải sửa vật phẩm trạm do hao mòn trước khi đặt lại. **§169 ĐÃ CHỐT (B + GHI CHÚ):** trạm không vỡ vì một đòn thông thường mà **cần tích lũy nhiều đòn tấn công hợp lệ** từ Zimbo/Player, ngưỡng cân bằng chỉnh trong Unity Inspector (§77). Ghi chú user phân biệt **độ bền sử dụng** và **độ bền khi bị phá hủy**; không buộc dùng đếm hit thuần túy, cũng chưa chốt công thức tính sát thương/HP. **§170 ĐÃ CHỐT (B):** trạm Crafting có HP riêng, đòn hợp lệ của Zimbo/Player làm giảm HP theo lượng sát thương thực tế; HP về 0 thì trạm bị phá hủy, không dùng bộ đếm số hit cố định. HP tối đa là số cân bằng chỉnh Inspector (§77), chưa chọn giá trị mặc định. **§171 ĐÃ CHỐT (C):** HP trạm Crafting đã bị giảm do tấn công không tự hồi; Player phải chủ động sửa chữa để hồi HP khi trạm chưa bị phá hủy. Không tự suy ra sửa tốn nguyên liệu, dùng công cụ, thời gian hay hồi bao nhiêu HP. **§172 ĐÃ CHỐT (A):** khi Player chủ động sửa HP trạm Crafting bị thương, việc sửa tiêu hao nguyên liệu Crafting thông thường; không yêu cầu mặc định vật phẩm sửa chữa chuyên dụng. Chưa xác định chính xác loại, lượng nguyên liệu hoặc cách tính HP được hồi. **§173 ĐÃ CHỐT (A):** sửa trạm Crafting dùng **cùng các loại nguyên liệu** có trong công thức chế tạo chính loại trạm đó; chưa chốt số lượng và tỉ lệ tiêu hao khi sửa, không đồng nhất lượng sửa với toàn bộ lượng nguyên liệu xây trạm. **§174 ĐÃ CHỐT (A + GHI CHÚ):** Chi phí sửa trạm Crafting theo **tỉ lệ phần trăm HP đã mất** nhân với **số lượng từng nguyên liệu trong công thức chế tạo trạm**, rồi **làm tròn về số nguyên gần nhất theo từng loại nguyên liệu**. Chưa chốt riêng quy tắc xử lý trường hợp đúng n+0,5. Không tự thêm hệ số chi phí sửa, tiêu hao cố định mỗi lần hay công cụ sửa riêng. **§175 ĐÃ CHỐT (B + GHI CHÚ):** hoạt động trung tâm khi chơi World là **chiến đấu với Zimbo, thu XP, lên cấp nhận nâng cấp**, **kèm áp lực sinh tồn và mục tiêu sống sót càng lâu càng tốt**. Các hoạt động khám phá/loot/crafting/xây dựng vẫn tồn tại để hỗ trợ sinh tồn, không biến thành nhiệm vụ bắt buộc. **§176 ĐÃ CHỐT (D):** độ nguy hiểm của Zimbo **tăng dần theo ngày/thời gian sống trong World**; những kỳ **Blood Moon là đỉnh nguy hiểm rõ rệt** trên nền độ khó đã tăng. Không chỉ tăng độ khó vào Blood Moon hoặc chủ yếu scale theo cấp Player; chưa chốt cách tăng bằng số lượng, chỉ số hay biến thể, tỉ lệ và lịch sự kiện. **§177 ĐÃ CHỐT (KHÁC + GHI CHÚ ƯU TIÊN):** Player chết vẫn giữ **những nâng cấp đã nhận từ việc lên level**; **đồ và vũ khí đang mang rơi tại vị trí chết**; Player **hồi sinh tại một vị trí ngẫu nhiên cách xa chỗ chết**. Không tự suy ra giữ nguyên cấp/XP hay số phận các nâng cấp không phải từ level; chưa chốt cự ly, chọn vị trí, cách tìm lại đồ và luật riêng từng preset độ khó. **§178 ĐÃ CHỐT (A):** khi Player chết, **toàn bộ World, HouseCell, trạm Crafting và các công trình/vật thể đã đặt vẫn được giữ nguyên ở vị trí cũ ở mọi mức độ khó**. Không reset hay xóa World/công trình do cái chết. **§179 ĐÃ CHỐT (A):** Player chết **giữ nguyên level hiện tại và toàn bộ XP đã tích lũy hướng tới level tiếp theo**, không reset level hoặc thanh XP. Quy tắc này đi cùng §177 giữ nâng cấp từ level, đồ/vũ khí rơi tại chỗ chết và hồi sinh ngẫu nhiên xa, cùng §178 giữ World/công trình. Chưa quyết định các hậu quả khác theo preset hoặc thẻ hiếm không thuộc nâng cấp từ level. **§180 ĐÃ CHỐT (D):** bản sắc Zimbo.exe kết hợp **cả ba đặc trưng quan trọng**: (1) chiến đấu/ngắm bắn thủ công + XP và nâng cấp; (2) sinh tồn càng lâu càng tốt trước nguy hiểm tăng theo ngày và Blood Moon; (3) khám phá thế giới mở + Loot, Crafting, HouseCell. **Không chọn một đặc trưng làm bản sắc độc tôn**, nhưng §175 vẫn giữ trọng tâm hoạt động phiên chơi là chiến đấu, lên cấp và sinh tồn. **§181 ĐÃ CHỐT (A):** **Game V1 không có NPC**, kể cả NPC trang trí, tương tác, trao đổi hoặc giao nhiệm vụ. Giữ §113 V1 không có hệ thống nhiệm vụ; Zimbo là kẻ địch, không tự tính vào nhóm NPC được hỏi. Không mặc định loại NPC khỏi các phiên bản sau V1. **§182 ĐÃ CHỐT (A):** HUD Game V1 theo hướng **tối giản**, chỉ hiển thị thường trực thông tin cần thiết khi đang chơi; những thông tin chi tiết khác xem trong menu. Không mặc định HUD đầy thông tin hoặc chế độ chuyển HUD gọn/đầy đủ. Chưa chốt bố cục, thành phần thường trực, mini-map, phím hiển thị. **§183 ĐÃ CHỐT (KHÁC + GHI CHÚ):** không ép người dùng chọn A/B/C về bối cảnh đô thị/thiên nhiên/ven đô. **Địa hình, bối cảnh và nội dung môi trường trong World phụ thuộc vào asset và Chunk prefab do chính người dùng tạo/chọn**; chỉ mô tả/ghi nhận dựa trên những asset/prefab đã có bằng chứng, không áp đặt chủ đề chưa dựng. §120 vẫn giữ mục tiêu tập trung phạm vi môi trường cho V1, nhưng không chuyển thành yêu cầu phải trả lời một nhãn bối cảnh trước. **§184 ĐÃ CHỐT (B):** mốc **Game V1 hoàn thành** đòi hỏi **các hệ thống gameplay V1 hoạt động ổn định** đồng thời có **nội dung/độ đa dạng tình huống, cân bằng gameplay và trải nghiệm đáp ứng mong muốn của người dùng**. Chạy được vòng lặp đơn thuần là chưa đủ (khác A); không mặc định bắt buộc hoàn thành phát hành công khai (khác C). **Mốc Game V1 hoàn thành khác với duyệt tài liệu GDD v1.0. §185 ĐÃ CHỐT (A + GHI CHÚ VÀ BỔ SUNG):** ưu tiên âm thanh môi trường, có thể có nhạc nền nhẹ/nhỏ; **khi HP thấp và vừa chịu sát thương, chuyển mượt sang hồi hộp**, nhưng **nếu một khoảng thời gian không nhận thêm sát thương thì chuyển mượt trở lại nhạc bình thường, dù HP vẫn thấp**. Không giữ nhạc căng thẳng vô hạn chỉ theo trạng thái HP thấp. Chưa chốt thời gian chờ, ngưỡng HP, tốc độ chuyển, nguồn nhạc; không tự thêm nhạc kích hoạt bởi combat/Blood Moon. **§186 ĐÃ CHỐT (A):** khi Player lên level, game **hiển thị một số thẻ nâng cấp được đề xuất ngẫu nhiên để Player chủ động chọn một thẻ**. Không cho chọn tự do toàn bộ danh sách, cũng không tự trao ngẫu nhiên không cho chọn. Số thẻ đề xuất, cách random, hiếm, điều kiện và pause chưa chốt; thẻ hiếm nhặt trong World vẫn là nguồn độc lập (§107). **§187 ĐÃ CHỐT (A):** người dùng **duyệt nguyên văn** elevator pitch: “Zimbo.exe là game sinh tồn Sandbox thế giới mở, nơi người chơi ngắm bắn thủ công chống lại Zimbo, nhận XP và chọn thẻ nâng cấp, khám phá, Loot, Crafting và xây dựng để sống sót càng lâu càng tốt trước nguy hiểm tăng theo ngày và các kỳ Blood Moon.” Đây là câu giới thiệu chính thức trong GDD; không tự thêm tính năng. **RÀ SOÁT §15:** các trụ cột, vòng lặp, thắng/thua, V1 gameplay, thế giới, độ khó định hướng, UI/âm thanh, Save/Load và tiêu chí hoàn thành Game V1 đã có quyết định ở mức khung. Các thông số cân bằng, chi tiết nội dung/asset, đối tượng người chơi và phát hành cụ thể còn mở; không tự xem đã phê duyệt GDD v1.0. **§188 ĐÃ CHỐT (A):** Chốt **GDD v1.0 ở mức khung định hướng**, giữ các chi tiết chưa chốt trong backlog §188.4; không tự gán cơ chế, thông số hay asset. **GDD v1.0 KHUNG ĐÃ CHỐT, Game V1 chưa hoàn thành theo bằng chứng**. Chỉ ghi GDD và Context trên `ai-context`; không sửa `main`, code, asset hoặc roadmap.
7. **§14/§188.4 là backlog, không phải bảng câu hỏi bắt buộc**. Q1–Q8 cũ chỉ lưu lịch sử. Không đặt Q189 tự động; ưu tiên yêu cầu code, kiểm thử hoặc cập nhật thiết kế cụ thể.
8. **[ĐÃ XÁC NHẬN — §77] Nguyên tắc chung cho thông số cân bằng:** Các giá trị số phục vụ **cân bằng gameplay của Zimbo.exe** mà người dùng đưa ra là **giá trị MẶC ĐỊNH BAN ĐẦU để test**, **phải chỉnh được trong Unity Inspector khi triển khai**, không hard-code thành hằng số bất biến. Ví dụ HouseCell: 8/4/2 nguyên liệu, tăng 10%, mốc 5 HouseCell/bậc, hoàn 50%; những con số cân bằng gameplay khác cũng tuân theo nguyên tắc này. **KHÔNG tiếp tục hỏi từng thông số có chỉnh được trong Inspector không**. Hỏi cơ chế gameplay/UX thực sự chưa quyết định; nếu cần kiểm tra phạm vi min/max an toàn thì đó là vấn đề kỹ thuật khác, không tự ấn định. Quy tắc này không có nghĩa đã phê duyệt hoặc triển khai HouseCell hay tự đổi các logic gameplay phi tham số.

**Ghi chú chuyển ngữ cảnh:** Một cuộc trò chuyện mới không tự bảo đảm đã đọc GitHub. Hãy yêu cầu AI mở các tài liệu bằng đường dẫn `.../blob/ai-context/...`; `ai-context` là nhánh lưu tài liệu AI, không phải nhánh để merge GDD vào `main`.


## 1. Thông tin tổng quan

| Trường | Giá trị | Trạng thái |
|---|---|---|
| Tên dự án | **Zimbo.exe** | [ĐÃ XÁC NHẬN] |
| Engine | Unity 6000.0.70f1, URP 17 | [HIỆN CÓ] |
| Phối cảnh | **2.5D**, nhân vật là sprite trong môi trường 3D, gameplay trên XZ, Y là độ cao | [ĐÃ XÁC NHẬN/HIỆN CÓ] |
| Địa hình gameplay | **Một bề mặt mặt đất bằng phẳng, cùng cao độ; không có dốc hay chênh cao địa hình** theo lời người dùng (§89). Không thiết kế thêm giải pháp kê/nâng nền HouseCell trên dốc khi game không có dốc. | [NGƯỜI DÙNG XÁC NHẬN — §89] |
| Mỹ thuật | **Pixel art**, ưu tiên đúng kích thước pixel, nhiều sprite và môi trường hậu tận thế | [ĐÃ XÁC NHẬN/HIỆN CÓ] |
| Nền tảng | **PC trước**, di động có thể xem xét sau | [ĐÃ GHI NHẬN] |
| Thể loại chính | **Sinh tồn Sandbox thế giới mở**, kết hợp **ngắm bắn thủ công chống Zimbo, XP/thẻ nâng cấp**, sinh tồn dài hạn và **Loot/Crafting/xây dựng**; ba nhóm trụ cột có tầm quan trọng như nhau trong nhận diện (§§175,180,187). Cơ chế thẻ có cảm hứng từ *Vampire Survivors* nhưng không sao chép các quy tắc chưa được chọn. | [ĐÃ CHỐT KHUNG VÀ CÂU GIỚI THIỆU — §187] |
| Chơi đơn/đa người | **Game V1 chơi đơn; multiplayer dự kiến sau V1**, kiến trúc chơi đơn chuẩn bị khả năng mở rộng mạng (§110) | [ĐÃ CHỐT SCOPE V1] |
| Mục tiêu của người chơi | **Sinh tồn Sandbox thế giới mở, không có kết thúc bắt buộc; chiến đấu lấy XP/lên cấp nhận thẻ và khám phá** (§107) | [ĐÃ CHỐT KHUNG] |
| Độ dài một lượt chơi/chiến dịch | Chưa được chốt | [CHƯA CHỐT] |
| Đối tượng người chơi và cảm xúc trọng tâm | **Cảm xúc trọng tâm:** kết hợp sinh tồn căng thẳng và chiến đấu hành động; Blood Moon làm nguy hiểm tăng cao (§116). **Đối tượng người chơi:** chưa chốt | [ĐÃ CHỐT TONE, CHƯA CHỐT ĐỐI TƯỢNG] |

## 2. Tầm nhìn và đặc trưng của game

**Elevator pitch một câu:** **[ĐÃ CHỐT NGUYÊN VĂN — Q187 A]** “Zimbo.exe là game sinh tồn Sandbox thế giới mở, nơi người chơi ngắm bắn thủ công chống lại Zimbo, nhận XP và chọn thẻ nâng cấp, khám phá, Loot, Crafting và xây dựng để sống sót càng lâu càng tốt trước nguy hiểm tăng theo ngày và các kỳ Blood Moon.” **[ĐÃ XÁC NHẬN — §107]** Zimbo.exe là trải nghiệm **sinh tồn Sandbox trong thế giới mở, không có mục tiêu kết thúc bắt buộc**; Player chiến đấu với Zimbo để nhận XP, lên cấp nhận thẻ nâng cấp; có thể nhặt thẻ nâng cấp hiếm trong thế giới. Cơ chế thẻ lấy cảm hứng từ *Vampire Survivors* nhưng **không suy ra** auto-attack, vòng chơi roguelite hay các quy tắc khác của trò đó. Các nét riêng đã xác nhận gồm ngắm/bắn thủ công bằng chuột và khám phá thế giới mở (§18).

**Trải nghiệm cốt lõi:** **[ĐÃ XÁC NHẬN Ở MỨC ĐỊNH HƯỚNG — §§107,111,175]** Trọng tâm khi chơi trong World là **chiến đấu với Zimbo, thu XP, lên cấp và nhận nâng cấp, kết hợp quản lý sinh tồn để sống sót càng lâu càng tốt** (§175). Khám phá, Loot, thu thập tài nguyên, Crafting và HouseCell vẫn phục vụ sinh tồn/phát triển nhân vật; không đồng nhất trọng tâm với thứ tự hoạt động bắt buộc. Thẻ hiếm vẫn có thể nhặt trong thế giới. **Xây dựng/cải tạo nhà bằng HouseCell và Crafting rộng đã được duyệt thuộc phạm vi thiết kế GAME V1 (§§111,123)**, nhưng không coi đã code/test. Không áp nhiệm vụ hoặc kết thúc bắt buộc vào Sandbox (§§107,113).

**Ba nhóm trụ cột nhận diện [ĐÃ CHỐT — §180, PHƯƠNG ÁN D]:** (1) **Chiến đấu/ngắm bắn thủ công, diệt Zimbo nhận XP và nâng cấp**; (2) **Sinh tồn lâu dài** trước Zimbo ngày càng nguy hiểm, với **Blood Moon** là điểm áp lực cao; (3) **Khám phá thế giới mở, Loot, Crafting và xây dựng HouseCell**. Cả ba đều là nét quan trọng trong nhận diện Zimbo.exe, **không chọn một nét làm độc tôn**. Đây là ba nhóm trụ cột **được tổng hợp từ các cơ chế người dùng đã duyệt**, không phải ba khẩu hiệu nguyên văn của người dùng. **§175 không mâu thuẫn:** hoạt động trung tâm trong phiên chơi là chiến đấu/XP/nâng cấp kèm sinh tồn; còn §180 nói về bản sắc toàn game có đủ ba nhóm. **Tone §116** kết hợp căng thẳng sinh tồn và hành động. Chi tiết giới thiệu/khẩu hiệu cuối vẫn có thể biên tập khi chốt GDD v1.0.

**Điểm nhận diện/USP [ĐÃ CHỐT HƯỚNG — §180]:** Sự **kết hợp đồng thời** giữa (1) chiến đấu và phát triển sức mạnh bằng XP/thẻ, trong đó Player ngắm bắn thủ công; (2) sinh tồn dài hạn dưới áp lực ngày/Blood Moon; (3) một World mở để khám phá, Loot, Crafting và xây nhà HouseCell. **Chưa chốt câu mô tả marketing hoặc khẳng định độc nhất so với các game ngoài thị trường.**

**Các điều không muốn game trở thành (anti-goals):** **[CÁC GIỚI HẠN V1 ĐÃ CHỐT]** Không ép có kết thúc bắt buộc (§107), không có hệ nhiệm vụ (§113), không có NPC (§181), không bắt buộc multiplayer trong V1 (§110), không tự biến ngắm bắn thủ công thành tự động tấn công (§§18,107), không tự rải từng asset thế giới bằng thuật toán thay Chunk prefab thủ công (§118). **[CHƯA CHỐT]** Danh sách anti-goals độc lập ngoài các quyết định này; không tự suy diễn cấm tuyệt đối những tính năng của các phiên bản sau.

## 3. Vòng lặp gameplay

### 3.1 Core loop (từng phút)
**[KHUNG ĐÃ XÁC NHẬN — §§107,175,186]:** **chiến đấu với Zimbo → Zimbo bị tiêu diệt rơi XP → Player tích lũy XP và lên cấp → game đưa ra một số thẻ ngẫu nhiên để Player chọn một nâng cấp → tiếp tục đối phó nguy hiểm, duy trì sinh tồn và hướng tới sống càng lâu càng tốt**. Việc tìm thức ăn/nước, khám phá, Loot, thu thập, Crafting hoặc xây dựng hỗ trợ vòng lặp này, không phải hoạt động duy nhất. Thẻ nâng cấp cũng có thể **nhặt hiếm** ngoài thế giới, độc lập với lên cấp. Cách thu XP đã chốt sau đó: vật XP rơi, hút dần vào Player trong phạm vi và cộng khi chạm; phạm vi chỉnh Inspector, có nâng cấp tăng phạm vi (xem quyết định mới nhất ở cuối GDD). Loại thẻ, UI, hiệu lực và xác suất nhặt còn mục chưa chốt; không sao chép nguyên xi *Vampire Survivors*.

### 3.2 Session loop (mỗi lượt/đợt chơi)
**[ĐÃ CHỌN — §§107,113–116,175]:** Sinh tồn **Sandbox trong thế giới mở**, **không có kết thúc/cốt truyện bắt buộc** và **Game V1 không có hệ thống nhiệm vụ**. **Ưu tiên hoạt động của mỗi phiên chơi:** chiến đấu với Zimbo, kiếm XP, lên cấp nhận nâng cấp, **đồng thời tìm cách sống sót càng lâu càng tốt** (Q175 B + ghi chú). Player vẫn có thể khám phá, Loot, thu thập tài nguyên, Crafting và xây dựng để hỗ trợ sinh tồn; không ép phải chiến đấu mọi thời điểm hay làm theo trình tự cố định. **Blood Moon** là lúc mức nguy hiểm tăng vọt trên nền độ khó Zimbo đang tăng dần theo ngày (§§116,176). Tạo nhiều World riêng, Autosave+Manual Save (§§114–115); **Q177–179 đã chốt hành vi khi chết:** giữ nâng cấp nhận từ level, **giữ nguyên level hiện tại và XP đã tích lũy**, thả đồ/vũ khí tại chỗ chết, hồi sinh ngẫu nhiên cách xa; **giữ nguyên World và công trình ở mọi preset độ khó**. Các chi tiết khác theo preset còn mở (§§108–109,177–179). Mục tiêu sống lâu **không đồng nghĩa đã chốt kỷ lục/thống kê thời gian, permadeath hay Game Over xóa World**.

### 3.3 Meta loop (tiến độ dài hạn)
**[ĐÃ CHỌN NHÁNH PROGRESSION — §107]:** XP từ Zimbo → lên cấp → nhận nâng cấp/thẻ; tìm thẻ nâng cấp hiếm qua khám phá. **[ĐÃ CHỌN TÁCH BIỆT CÁC THẾ GIỚI — §114]:** trong mỗi thế giới được tạo, tiến trình Player được lưu và khôi phục khi tiếp tục thế giới đó; tạo thế giới mới bắt đầu tiến trình riêng từ đầu. **[ĐÃ CHỐT — §§177–179]** Khi Player chết, **nâng cấp đã nhận do lên level, level hiện tại và toàn bộ XP đang tích lũy hướng tới level tiếp theo đều được giữ**; đồ/vũ khí rơi tại chỗ chết, hồi sinh ngẫu nhiên ở xa, World/công trình không bị reset. **[ĐÃ CHỐT — §186]** Khi lên level, Player **chọn một trong các thẻ nâng cấp được đưa ra ngẫu nhiên**. **[CHƯA CHỐT]** Số thẻ trình ra, xác suất/độ hiếm, cách tạm dừng lúc chọn, thẻ hiếm nhặt không thuộc nâng cấp level, quy tắc còn lại theo preset và các chi tiết kỹ thuật Save/Load; không nhầm load World cũ với tạo World mới. Không suy diễn là game có skill tree hay tự trao thẻ.

### 3.4 Trạng thái thắng/thua/tái chơi
**[ĐÃ CHỌN — §§107,175]:** không có mục tiêu kết thúc **bắt buộc** để hoàn thành Sandbox; người chơi muốn **sống sót càng lâu càng tốt**, nhưng chưa chốt cách hiển thị/thống kê thời gian sống sót hay hệ quả chết. **[ĐÃ CHỌN NGUYÊN TẮC — §108]:** hậu quả khi Player chết **PHỤ THUỘC ĐỘ KHÓ**, có thiết lập phù hợp với từng chế độ/mức độ khó; không chốt một quy tắc A/B/C chung. **[ĐÃ CHỌN — §109]:** Player lựa chọn **mức khó định sẵn**, không có tùy chỉnh quy tắc độ khó tự do. **[Q177 ĐÃ CHỐT — KHÁC + GHI CHÚ]:** Player chết **giữ các nâng cấp đã nhận nhờ lên level**, **đồ và vũ khí rơi ở vị trí chết**, rồi **hồi sinh tại nơi ngẫu nhiên cách xa vị trí chết**. **[Q178 ĐÃ CHỐT — A]:** **giữ nguyên World và mọi công trình đã xây, vật thể đặt trong World sau khi Player chết ở mọi preset độ khó**, không xóa World/nhà/trạm do chết. **[Q179 ĐÃ CHỐT — A]:** **giữ nguyên level hiện tại và phần XP đang tích lũy** khi chết, cùng các nâng cấp nhận do lên level (§177). **[CHƯA CHỐT]:** số lượng/tên mức khó; thẻ không phải nâng cấp từ level; những luật còn lại theo preset; cự ly và giới hạn hồi sinh, cơ chế nhặt lại đồ, save/load. Các số gameplay vẫn do developer chỉnh ở Unity Inspector (§77). Roadmap Game Over/Respawn không đồng nghĩa đã chọn cách xử lý cụ thể.

## 4. Nhân vật và điều khiển

- **[HIỆN CÓ]** Player đi WASD/phím mũi tên, ngắm theo con trỏ chuột qua ray lên XZ; các sprite nhân vật theo 4 hướng. Camera Face điều khiển góc nhìn và giới hạn pitch X; yaw theo hệ thống ngắm hiện hành.
- **[HIỆN CÓ]** Trang bị/đổi vũ khí bằng các slot; animation được điều khiển theo WeaponVisualData.
- **[ĐÃ CHỐT PHẠM VI GAME V1 — §112]** Player có **cả đói và khát bắt buộc**, cần quản lý thức ăn và nước uống. Chưa quyết định cách giảm/chế tài khi thiếu và chi tiết cân bằng/UI.
- **[CHƯA CHỐT]** Tốc độ/độ thử thách mục tiêu cuối cùng, stamina, né, chạy nước rút, tương tác E, đeo đồ, khả năng mang vật phẩm, HP tối đa, hồi máu, chi tiết skill/progression.
- **[ĐỀ XUẤT TECHNICAL MILESTONE, CHƯA PHẢI GDD CHỐT]** Player HP, nhận sát thương, hit feedback và Player Death trước khi mở rộng enemy spawn.

## 5. Chiến đấu và vũ khí

- **[HIỆN CÓ, ĐÃ ĐƯỢC KIỂM THỬ THEO CÁC MỐC]** AK, Pistol, Shotgun và Bat; điều khiển bắn theo input, fire rate theo dữ liệu vũ khí, ammo/reload; animation vũ khí và projectile.
- **[HIỆN CÓ]** Đạn có impact riêng theo bề mặt; phản hồi trúng Zimbo gồm damage, knockback, animation death.
- **[HIỆN CÓ, NGƯỜI DÙNG ĐÃ XÁC NHẬN]** Bat phát sóng dạng cung Pixel Cells, cho phép điều chỉnh góc tới 360°, Gradient/lifetime và tham số khi Play, gây sát thương theo vệt lan.
- **[HIỆN CÓ, NGƯỜI DÙNG ĐÃ XÁC NHẬN]** Đạn xuyên qua bụi cây trang trí và Bat quét tới bụi cây đều kích hoạt lá bay; bụi cây không chặn đạn chỉ vì có Trigger hiệu ứng.
- **[CHƯA CHỐT]** Danh sách vũ khí cuối cùng, hiếm/độ bền/upgrade, ammo economy, balancing mức khó, PvP/multiplayer, vai trò của từng súng trong vòng lặp.

## 6. Zimbo và AI kẻ địch

- **[HIỆN CÓ]** ZimboSmall có NavMeshAgent tìm đường và CharacterController đảm nhiệm di chuyển vật lý; phát hiện/đuổi Player, dừng ở khoảng cách cấu hình. Có HP, Knockback, Death animation và phản hồi trúng đòn.
- **[HIỆN CÓ TRONG ASSET PACK, KHÔNG CÓ NGHĨA ĐÃ TRIỂN KHAI]** Các sprite enemy khác gồm Zombie_Big, Zombie_Axe và các nhóm asset khác.
- **[ROADMAP ĐỀ XUẤT]** Zimbo Attack thực tế, canh damage theo frame, gây sát thương cho Player; rồi hệ thống sinh quái.
- **[GHI NHẬN TỪ CHAT CŨ]** Người dùng đã yêu cầu Zimbo có va chạm vật lý, tìm đường vòng vật cản, hạn chế chồng lên nhau khi thành đàn và tối ưu cho số lượng quái lớn. Đây là ràng buộc gameplay/performance có bằng chứng trong hồ sơ kiểm kê cũ; CHƯA có số lượng mục tiêu/FPS chính thức.
- **[ĐÃ CHỐT SCOPE V1 — §117]** Có **nhiều biến thể Zimbo với hành vi chiến đấu khác nhau**; **V1 chưa cần Boss/Miniboss**. Đây là phạm vi thiết kế cần phát triển, không phải bằng chứng tất cả các biến thể đã code/test.
- **[ĐÃ CHỐT ĐỊNH HƯỚNG — §176]** Độ nguy hiểm Zimbo tăng dần theo ngày/thời gian sinh tồn; Blood Moon tạo các đỉnh nguy hiểm cao hơn. **[CHƯA CHỐT]** Số lượng/danh sách cụ thể của các biến thể, vai trò/tốc độ/độ khó/kiểu tấn công, Spawn Rules, AI ngoài combat, cách cụ thể hóa độ nguy hiểm và mật độ theo thời gian. Boss/Miniboss nếu có để cân nhắc cho bản sau; không ép vào V1. Sprite Zombie_Big/Axe trong asset pack không mặc nhiên là loại được chọn.

## 7. Thế giới, màn chơi và môi trường

- **[HIỆN CÓ]** SampleScene, tilemap/mesh collider, môi trường cây cỏ/đồ vật, prefab Chunk; ánh sáng URP; nhiều asset thiên nhiên, xe cộ, công trình từ PostApocalypse Asset Pack.
- **[HIỆN CÓ]** Tương tác hình ảnh với vật liệu: kim loại, gỗ, đá, mặt đất, Zimbo; bụi cây có lá văng.
- **[ĐÃ CHỐT — §118]** **Thế giới mở VÔ HẠN từ Chunk prefab NGUYÊN KHỐI được thiết kế THỦ CÔNG**, sắp xếp/bố trí các chunk bằng **seed** và **tải/dỡ Chunk theo vị trí Player**. Thiết kế decor/vật cản/địa hình bên trong từng prefab chunk bằng tay; **không dùng thuật toán tự rải từng món decor/địa hình** thay cho prefab được dựng sẵn. Seed chi phối cấu trúc/bố cục chunk, không đồng nghĩa sinh thủ tục riêng lẻ từng asset. Chunk mẫu hiện hữu không phải bằng chứng hệ sinh chunk vô hạn đã code/test.
- **[ĐÃ CHỐT CẤU TRÚC — §118]** Cấu trúc bản đồ vô hạn qua Chunk prefab làm sẵn, sắp xếp bằng seed, stream theo Player. Mỗi thế giới có save riêng cho Player + các thay đổi bản đồ/HouseCell (§§114–115).
- **[ĐÃ CHỐT HỆ THỐNG MÔI TRƯỜNG GAME V1 — §119]** Có **chu kỳ ngày/đêm** và **thời tiết thay đổi**. **[CHƯA CHỐT]** độ dài ngày, loại và nhịp thời tiết, tương tác với Player/Zimbo/HouseCell/tài nguyên hay hoạt động Blood Moon, cách hiển thị/âm thanh và thời gian/thời tiết khi save/load.
- **[ĐÃ CHỐT PHẠM VI BIOME — §120]** **V1 tập trung một môi trường/chủ đề chính**, các Biome khác sẽ phát triển trong phiên bản sau. **Một môi trường chính KHÔNG có nghĩa chỉ một prefab Chunk**; vẫn có thể làm nhiều Chunk/địa điểm biến thể. **[ĐÍNH CHÍNH §183]:** Không buộc người dùng tự chọn nhãn **đô thị / thiên nhiên / ven đô**; bối cảnh và nội dung địa hình của V1 **theo asset và Chunk prefab thực tế do người dùng làm/chọn**. Khi có dữ liệu asset/prefab mới xác nhận/chỉ ra cụ thể; không tự suy diễn một chủ đề chưa có chứng cứ. Những Biome sau V1 chưa chốt.
- **[ĐÃ CHỐT — §122]** Loot và khai thác có chọn lọc trong Game V1; các vật thể Chunk chỉ trang trí, không được đánh dấu cho khai thác, **không thể bị phá hủy bằng cơ chế này**. Không tự thêm khả năng phá toàn bộ decor. HouseCell tháo dỡ là hệ riêng (§111).
- **[CHƯA CHỐT]** Chunk size, quy tắc adjacency, phương pháp chọn seed, cỡ vùng tải, kỹ thuật NavMesh per-chunk, địa điểm/nhà có thể vào, loại vật thể có thể khai thác và loot, quy tắc tái sinh tài nguyên, tối ưu và độ ổn định thế giới cực xa.
- **[CHƯA CHỐT]** Các địa điểm và bố cục mức độ hoàn thiện của V1.

## 8. Tài nguyên, Inventory, Crafting, Survival

- **[ĐÃ CHỐT PHẠM VI GAME V1 — §111]** **Hệ HouseCell thuộc V1**, bao gồm việc chế tạo/sử dụng item cấu kiện, dùng tài nguyên và tương tác Inventory/loot như các lựa chọn HouseCell đã xác nhận. Đây là phạm vi **thiết kế phải phát triển**, chưa phải tính năng đã có ở Unity; không mặc định toàn bộ hệ sinh tồn/crafting ngoài HouseCell thuộc V1.
- **[CÓ ASSET]** Asset pack có icon/ảnh Inventory, Crafting, Hunger và các nhóm đồ nhặt/Buildable.
- **[ĐÃ CHỐT PHẠM VI GAME V1 — §§111–112]** **Xây dựng HouseCell** và phần tài nguyên/Inventory/Crafting để vận hành HouseCell thuộc Game V1; **cả HUNGER (ĐÓI) và THIRST (KHÁT) đều là chỉ số sinh tồn BẮT BUỘC ở Game V1**. Player phải quản lý thức ăn và nước uống, không được thay bằng hai loại buff tùy chọn. Chưa xác định tốc độ tụt, phạt khi thiếu, danh mục thức ăn/nước, UI hay nguyên tắc theo preset độ khó (§§108–109). Asset không chứng minh code hoạt động.
- **[ĐÃ CHỐT — §122]** Game V1 có **hai nguồn thu thập tài nguyên: tìm/nhặt Loot và khai thác CÓ CHỌN LỌC**, chỉ vật thể có chức năng khai thác mới cho thu nguyên liệu; **decor còn lại không phá hủy được**. Không mặc định cây/đá/xe hay vật thể cụ thể nào được thu hoạch, không chốt loot table/drop hoặc số lượng. Phải phối hợp Inventory/HouseCell và trạng thái thế giới lưu theo §§111,114–115.
- **[ĐÃ CHỐT — §123]** Game V1 có **Crafting rộng/toàn diện** cho **HouseCell, đồ sinh tồn, công cụ, vũ khí, trang bị và nâng cấp**. Nguồn nguyên liệu có thể liên quan Loot và khai thác có chọn lọc (§122). Không tự coi mọi thẻ nâng cấp (đặc biệt thẻ hiếm §107) là craftable, không tự chốt công thức/trạm, loại nâng cấp hay hệ thống chế tạo chuyên sâu.
- **[CHƯA CHỐT — Q124]** Cách Loot và nguồn vật thể khai thác có tái sinh hay cạn vĩnh viễn trong World; công thức cụ thể, tài nguyên, tool khai thác và các chỉ số cân bằng sẽ chọn hoặc triển khai sau, không tùy tiện áp đặt khi làm GDD.

## 9. Nhiệm vụ, tiến triển và nội dung

- **[ĐÃ CHỐT GAME V1 — §§107,113]** Sandbox **không yêu cầu kết thúc bắt buộc**, XP từ Zimbo giúp lên cấp và nhận thẻ nâng cấp; tìm thẻ hiếm khi khám phá. **GAME V1 KHÔNG CÓ HỆ THỐNG NHIỆM VỤ**, dù quest do NPC giao hay quest khám phá; hoạt động khám phá/sự kiện thế giới như Blood Moon không tự biến thành quest. **[ĐÃ CHỐT — §181]** **Game V1 không có NPC**, kể cả NPC bối cảnh hay NPC tương tác/trao đổi. Giữ quy tắc không có hệ nhiệm vụ V1 (§113). **[ĐÃ CHỐT §186]** Khi lên cấp, game cung cấp một số thẻ nâng cấp ngẫu nhiên để Player chọn một. **[CHƯA CHỐT]** Bối cảnh/cốt truyện tùy chọn, danh sách thẻ nâng cấp, số lượng đề xuất, tần suất/độ hiếm, tiến triển dài hạn và điều kiện reset. **Không tự mở rộng lệnh cấm NPC hoặc nhiệm vụ sang các phiên bản sau V1.**
- **[CHƯA CHỐT]** Cấu trúc level, chapter, wave hoặc sandbox.
- **[ROADMAP DỰ KIẾN]** Cần một vòng gameplay chơi được từ đầu đến cuối cho bản V1 trước khi đạt mốc phát hành.

## 10. Giao diện và trải nghiệm (UI/UX)

- **[HIỆN CÓ TRONG ASSET PACK]** Các hình UI dành cho Inventory, Menu, Crafting, Bullet Indicators, HP và Hunger.
- **[ĐÃ CHỐT — §182]** HUD Game V1 **tối giản**, chỉ hiển thị thường trực thông tin thiết yếu khi chơi; thông tin chi tiết xem trong menu. Không mặc định HUD nhiều thông tin hoặc chức năng đổi hai chế độ. **[CHƯA CHỐT]** Thành phần HUD nào là thiết yếu, layout, cách truy cập/menu Inventory, mini-map, nhịp pause, gamepad và hỗ trợ cảm ứng nếu có.
- **[ROADMAP ĐỀ XUẤT]** HUD máu/đạn, các màn hình cơ bản, feedback lỗi và hướng dẫn tân thủ.

## 11. Âm thanh và bầu không khí

- **[ĐÃ DUYỆT SCOPE — §119]** Game V1 có chu kỳ ngày/đêm và thời tiết thay đổi, định hướng âm thanh/hình ảnh môi trường cần có khả năng biểu đạt các trạng thái này, nhưng **chưa chốt âm thanh, hiệu ứng hay mức tác động cụ thể**.
- **[ĐÃ CHỐT HƯỚNG ÂM THANH — §185, BỔ SUNG 01/11/2026]** **Âm thanh môi trường là chủ đạo**; có thể dùng nhạc nền **nhẹ và nhỏ tiếng**; **khi HP Player thấp trong tình huống bị sát thương, nhạc chuyển mượt sang hồi hộp**, nhưng **sau một khoảng thời gian không nhận thêm sát thương, nhạc trở lại bình thường ngay cả nếu HP vẫn thấp**. Không giữ âm thanh căng thẳng liên tục chỉ dựa vào HP thấp; không mặc định nhạc bắt buộc biến đổi chỉ vì Zimbo/Blood Moon. **[CHƯA CHỐT]** Ngưỡng HP thấp, thời gian không nhận sát thương để trở lại bình thường, thời gian fade, asset âm thanh và các hiệu ứng chi tiết.
- **[ĐÃ CHỐT — §116]** **Tone chủ đạo của Game V1 là KẾT HỢP SINH TỒN CĂNG THẲNG VÀ CHIẾN ĐẤU HÀNH ĐỘNG HẤP DẪN**. Blood Moon là thời điểm nguy hiểm tăng cao/đỉnh điểm áp lực. Không coi game chỉ là kinh dị thuần hoặc hành động arcade không có sinh tồn. Các phần cụ thể về mức rùng rợn, hài hước, nhịp/cường độ âm nhạc, loại âm thanh và cách phối cảnh vẫn chưa chốt.

## 12. Save/Load, cấu trúc phiên chơi và phát hành

- **[ĐÃ XÁC NHẬN — §110]** Bản V1 **chơi đơn**; **multiplayer/co-op online phát triển sau V1**. Từ giai đoạn code V1, gameplay/data architecture phải chuẩn bị khả năng thêm multiplayer mà không phải viết lại **toàn bộ hệ thống**. Đây **không** phải yêu cầu bắt đầu networking/lobby/server/đồng bộ thật trong V1 hay chọn network framework.
- **[ROADMAP ĐỀ XUẤT]** Lưu/tiếp tục tiến độ gameplay, QA, tối ưu và phát hành bản PC V1.
- **[ĐÃ CHỐT — §114]** **Nhiều thế giới lưu độc lập**. Mỗi thế giới lưu trạng thái và các thay đổi của thế giới/HouseCell/công trình/vật thể cùng tiến trình Player để khi quay lại tiếp tục đúng thế giới đó. Tạo thế giới mới bắt đầu thế giới và Player từ đầu, không ảnh hưởng thế giới cũ. Không tự chia sẻ đồ/XP giữa các thế giới.
- **[ĐÃ CHỐT — §115]** Mỗi thế giới có **CẢ TỰ ĐỘNG LƯU (AUTO-SAVE) VÀ LƯU THỦ CÔNG (MANUAL SAVE)**. Cả hai cơ chế phải bảo toàn dữ liệu **riêng của thế giới đang chơi** theo §114; không tự suy ra có thể dùng thao tác save/load để bỏ qua phạt chết.
- **[CHƯA CHỐT]** Trigger/tần suất autosave, khi nào cho thao tác save thủ công, số snapshot/backup, giao diện tạo/tên/chọn/xóa thế giới, số lượng giới hạn, checkpoint/respawn, quy tắc sau khi chết theo preset độ khó và độ dài session. Không tự coi seed/map generation đã xác nhận chỉ vì có nhiều thế giới.
- **[ĐÃ CHỐT TIÊU CHÍ HOÀN THÀNH GAME V1 — §184]** V1 phải có gameplay ổn định **và** nội dung/độ đa dạng, cân bằng, trải nghiệm ở mức người dùng hài lòng. Đây là tiêu chí sản phẩm, **khác với duyệt GDD v1.0**, không đồng nghĩa đã hoàn thành/kiểm thử hay bắt buộc phát hành công khai ngay. **[CHƯA CHỐT]** Cấu hình máy mục tiêu, FPS, độ phân giải và cách phân phối/phát hành; Mobile sau PC mới là định hướng.

## 13. Những quyết định đã chốt có ảnh hưởng thiết kế/triển khai

| Quyết định / sở thích đã ghi nhận | Tác động |
|---|---|
| Game 2.5D, chiến đấu theo XZ | Giữ collider/hit testing phù hợp trục gameplay |
| Ưu tiên pixel art và pixel-scale rõ ràng | Bat Wave dùng Real Pixel Cells phù hợp phong cách |
| Hiệu ứng phải đúng vật liệu, lá màu hợp bụi | Định hướng phản hồi môi trường nhất quán |
| Tận dụng asset/script sẵn có, không dựng hệ trùng | Cơ chế mới tích hợp vào hệ thống hiện hành |
| Mỗi tính năng cần kiểm thử trước khi chốt | Không đồng nhất “đã có code” với “đã hoàn thành” |
| Mọi tài liệu AI ở nhánh `ai-context` | GDD không bị trộn vào commit gameplay |

## 14. Backlog chưa chốt và lưu trữ câu hỏi lịch sử

**[Q188 A]** Backlog hiện hành được nhóm trong §188.4. Q1–Q8 dưới đây là **câu hỏi cũ** khi chưa đủ định hướng; nhiều nội dung đã chốt tại §§107–188. Không mặc định hỏi lại.

**Q1 [BACKLOG TỔNG QUAN — KHÔNG PHẢI ĐIỂM DỪNG HIỆN TẠI]:** Người dùng đã chọn **“Tương tự nhưng có nhiều điểm khác biệt”** khi được hỏi về game sinh tồn trước đàn Zimbo / tham chiếu *Vampire Survivors*. **Những khác biệt nào quyết định bản sắc Zimbo.exe?** Cần phân biệt nội dung người dùng chọn với các cơ chế do AI gợi ý; cho phép chọn nhiều mục và “Khác / Ghi chú”.

Q2. Người chơi có khám phá một thế giới liên tục, vượt màn, sống theo ngày hay chiến đấu từng đợt? Cấu trúc một phiên chơi?

Q3 [BACKLOG ĐÃ GIẢI QUYẾT PHẦN V1 — §§107,113,181]. Game V1 là Sandbox không có kết thúc bắt buộc, **không có hệ nhiệm vụ và không có NPC**. Bối cảnh/cốt truyện không bắt buộc cụ thể vẫn có thể làm rõ về sau nếu cần; không coi Q3 là câu hỏi tiếp theo.

Q4. Inventory, Loot, Crafting, Hunger, Building là cơ chế bắt buộc, tùy chọn hay hoàn toàn không muốn?

Q5. Mức độ khó, hồi sinh/chết mất đồ, lưu tiến độ và các hình thức tăng tiến sức mạnh?

Q6. Các loại Zimbo, cách sinh quái và nhịp độ tấn công nào là trọng tâm?

Q7. Mỹ thuật/bầu không khí và điểm khác biệt đặc trưng mà người chơi sẽ nhớ?

Q8. Tính năng bắt buộc của bản V1 so với game cuối cùng, chơi đơn/đa người, độ dài chơi và nền tảng phát hành?

**Quy tắc sau GDD v1.0 (đính chính 01/11/2026):** Không có câu hỏi theo số thứ tự bắt buộc, nhưng **AI được yêu cầu chủ động hỏi khi phát hiện khoảng trống thiết kế quan trọng giúp GDD hoàn thiện hơn**, không chỉ khi quyết định đó đang chặn một yêu cầu code. Hỏi có chọn lọc, mỗi lượt một vấn đề đáng giá, không lặp câu đã giải đáp; cho phép Khác/Ghi chú/Chưa quyết định. Thông số cân bằng và asset cần đối chiếu Unity/kiểm thử, không tự bịa.

## 15. Trạng thái hoàn chỉnh GDD

**Trạng thái: GDD v1.0 — KHUNG THIẾT KẾ ĐÃ CHỐT theo Q188 A.** Chỉ các quyết định có nguồn đã được duyệt; backlog chưa duyệt. Không khẳng định Game V1 đã code/test/hoàn thành.

**[RÀ SOÁT ĐỦ KHUNG GDD v1.0]** (1) thể loại và elevator pitch §187; (2) ba trụ cột §180; (3) core/session/meta loop §§3,107,175; (4) tiến trình/không có kết thúc bắt buộc/chết §§107,177–179,186; (5) scope V1 §§110–113,117,123,181; (6) Zimbo và độ khó §§108–109,117,176; (7) World/Chunk/asset §§118–120,183; (8) HUD/audio/tone §§116,182,185; (9) Save/Load §§114–115,145; (10) tiêu chí Game V1 §184. **Đối tượng người chơi, chi tiết phát hành, hiệu năng, cân bằng và asset còn mở ở §188.4**, không tự gán. Q188 A cho phép chốt **khung**, không phải đặc tả triển khai/kiểm thử hoàn chỉnh.

**[GHI CHÚ LỊCH SỬ Q106]** Ước tính cũ còn 10–15 câu hỏi không còn là điều kiện sau khi Q188 A đã chốt GDD khung v1.0. Đưa những chi tiết chưa cần thiết về balance/HouseCell/asset vào backlog và chỉ hỏi khi có vấn đề triển khai cụ thể.

**Roadmap và dashboard cần đối chiếu GDD v1.0 khi người dùng yêu cầu và cho phép cập nhật.** Số 47,8% là ước tính cũ theo phạm vi tạm, không tự trở thành tiến độ mới. Chốt GDD không sửa code/roadmap/dashboard.

## 16. Nhật ký thay đổi / quyết định

- **2026-10-31 — v0.1:** Khởi tạo bản GDD dựa trên nguồn kỹ thuật và các yêu cầu đã ghi nhận. Chưa có bản mô tả thể loại, game loop và điều kiện thắng/thua trực tiếp từ người dùng; các mục này để mở có chủ đích.
- **2026-10-31 — Bổ sung xác nhận về định hướng:** Khi được hỏi game có còn là sinh tồn trước nhiều Zimbo, lấy cảm hứng từ Vampire Survivors không, người dùng chọn **“Tương tự nhưng có nhiều điểm khác biệt”**. Chỉ chốt mức *có tương đồng nhưng khác đáng kể*; chưa chốt chính xác những khác biệt, cơ chế tự động tấn công, progression, thể loại con hoặc mục tiêu thắng/thua.

## 17. Bổ sung chứng cứ từ lịch sử chat và tài liệu Project (2026-10-31)

### Nguồn lịch sử đã truy cập

- **Zimbo_Project_Audit_2026-10-29.md** — báo cáo hiện trạng được tạo ở một cuộc trò chuyện trước; người biên soạn ghi rằng người dùng đã mô tả hướng chơi "pixel art top-down 2.5D, ... sinh tồn trước nhiều Zimbo kiểu Vampire Survivors". Đây là **tường thuật thứ cấp về phát biểu của người dùng**, không phải toàn bộ lời chat gốc và không chứng minh các cơ chế đặc thù của Vampire Survivors đã được đồng ý.
- Cùng báo cáo ghi yêu cầu đã nêu: quái có va chạm thật, biết tìm đường vòng vật cản, không đè nhau quá nhiều khi thành đàn, và tối ưu khi số quái tăng.
- **Các bản handoff của Project** và mã GitHub chỉ cho biết kiến trúc/công việc thực tế, không chứng minh các mục thắng/thua, build nhân vật, item progression, hay world generation đã được quyết định.
- **Bản tổng hợp báo cáo công việc cũ** trong Project có nhắc các thành viên từng chuẩn bị GDD, quy tắc chơi, core loop, input, thắng/thua, scoring, và lưu trên Drive. Tuy nhiên chưa có nội dung tài liệu GDD gốc hoặc đủ bằng chứng xác định từng báo cáo gắn đúng dự án Zimbo.exe. **Không sao chép các mục GDD đó làm thiết kế chính thức**.
- **Giới hạn nguồn:** Không có công cụ đọc toàn văn mọi cuộc chat cùng Project. Chỉ có phần lịch sử được cung cấp trong phiên này, các file Project/Library cho phép đọc và các handoff đã lưu. Nếu có mô tả mới trong những cuộc chat chưa truy cập được, cần người dùng chia sẻ hoặc tải lên file GDD thực tế.

### Hành động thiết kế

- Từ câu trả lời trực tiếp sau này (2026-10-31), hướng so sánh với *Vampire Survivors* **đã được người dùng xác nhận ở mức tương đồng khái quát nhưng có nhiều điểm khác biệt**. Những khác biệt, thể loại cụ thể, auto-attack, level-up và loot vẫn CHƯA được xác nhận.
- Kiến trúc đường đi, crowd và năng lực hàng đàn được ghi như ràng buộc gameplay kỹ thuật có chứng cứ.
- Sau khi người dùng xác nhận hướng game, hỏi tiếp core loop, mục tiêu thắng/thua, tiến trình và scope V1; cập nhật roadmap vốn mới là giả định.


## 18. Xác nhận thiết kế mới (31/10/2026)

Người dùng chọn bốn nét riêng: ngắm thủ công bằng chuột; khám phá nhiều khu vực/Chunk; Zimbo có AI, vật lý và tầm nhìn; progression cho nhân vật/trang bị/kỹ năng (chi tiết chưa chọn). Zimbo thường phân bố rải rác thay vì các đợt liên tục. Thời gian, chu kỳ ngày/đêm và thời tiết định hình thế giới; Blood Moon là sự kiện đông Zimbo đặc biệt. Các thùng/vật thể tương tác có thể rơi tiếp tế, hồi phục, trang bị hoặc vật phẩm nâng cấp.

Đang cân nhắc: multiplayer qua mã phòng, phòng riêng mật khẩu hoặc public; cơ chế ăn/uống. Không tự coi các mục này là đã chốt. Ba phương án AI gợi ý cần người dùng chọn: A sandbox tự do, B thám hiểm từ nơi trú ẩn, C hybrid thế giới mở + nơi trú ẩn + sự kiện Blood Moon. GDD v0.2 vẫn đang xây dựng; roadmap cũ cần định lại phạm vi.

**Cập nhật trực tiếp 31/10/2026:** Người dùng CHƯA CHỌN A/B/C, đã xác nhận mong muốn thế giới mở; cơ chế trú ẩn, nhà cửa và xây dựng vẫn để mở do vướng năng lực làm model và thời gian lập trình. Xem mục 19.


## 19. Thế giới mở và ràng buộc trú ẩn — phản hồi trực tiếp ngày 31/10/2026

### 19.1 Quyết định và vấn đề thực tế

- **[ĐÃ XÁC NHẬN]** Người dùng muốn Zimbo.exe đặt trong **thế giới mở** để khám phá; chưa chọn thiết kế gameplay A/B/C được đề xuất trước đó.
- **[CHƯA CHỐT]** Nơi trú ẩn có bắt buộc không; có cần nhà hoàn chỉnh không; có xây căn cứ không; vai trò của việc trú mưa, nghỉ qua đêm và phòng thủ Trăng Máu.
- **[RÀNG BUỘC SẢN XUẤT DO NGƯỜI DÙNG NÊU]** Không đủ khả năng/nguồn lực làm nhà với nhiều model. Có thể tạo **một vài model vật dụng, công cụ, thiết bị và hàng rào gai để đặt ngoài trời**.
- **[VƯỚNG MẮC THIẾT KẾ/KỸ THUẬT]** Đặt đồ ngoài trời thì không có mái trú khi mưa; mái che có thể chắn Player trong phối cảnh 2.5D; crafting đòi công thức, thu thập tài nguyên và hệ thống đặt đồ đúng vị trí trong môi trường 3D.
- **Không diễn giải câu “tôi không thể làm một ngôi nhà” thành người dùng bác bỏ mọi căn nhà hoặc mọi cơ chế shelter**: đây là ràng buộc thực thi, còn lựa chọn thiết kế chưa chốt.

### 19.2 Các giải pháp AI đề xuất — KHÔNG PHẢI GDD ĐÃ CHỐT

A. **Trú ẩn không cần xây nhà:** dùng điểm trú mưa có sẵn (mái hiên, trạm dừng, thùng container, chòi) hoặc cơ chế chống chịu thời tiết bằng vật dụng; bỏ crafting xây dựng trong V1.

B. **Trại ngoài trời có mái nhỏ:** vài prefab có thể đặt (lều, bạt căng, mái nhỏ, bàn công cụ, rương, hàng rào), thay vì tường và nhà hoàn chỉnh. Mái (visual) tách khỏi ShelterZone (trigger gameplay); mái có thể ẩn/alpha/dither khi che Player, trong khi ShelterZone vẫn bảo vệ khi mưa.

C. **Kết hợp:** thế giới mở, các điểm trú cố định có sẵn và một số dụng cụ đặt ngoài trời. Crafting căn bản và xây dựng phức tạp là mở rộng sau, nếu người dùng muốn.

D. **Không có hệ thống trú mưa bắt buộc:** thời tiết ảnh hưởng tầm nhìn, chuyển động, phát hiện hoặc tài nguyên nhưng không phạt người chơi chỉ vì không có mái; tránh buộc game trở thành simulator xây nhà.

### 19.3 Hướng kỹ thuật tối giản được đề xuất để bảo toàn kiến trúc

- Unity 2.5D XZ/Y-up: prefab có Renderers mái riêng, trigger vùng trú và collider cho phần vật thể thật. Chỉ ẩn hoặc thay hiển thị mái chứ không vô hiệu hóa toàn bộ GameObject; vẫn xác định Player trong vùng trú mưa.
- V1 đặt vật thể: chọn prefab vật dụng -> raycast tới ground XZ -> hiển thị bóng xem trước -> kiểm tra va chạm/layer -> đặt; có thể xoay 90 độ và snap grid, không cần thuật toán xây tường/mái. Khi phát sinh vật cản cố định phải xem lại NavMeshAgent/CharacterController của Zimbo và cập nhật đường đi thích hợp, tránh NavMesh obstacle không được xử lý.
- Cơ chế loot/vật phẩm có thể đi trước crafting; chỉ thêm recipe khi đã chốt nhu cầu. Multiplayer đang cân nhắc: tránh gắn kiến trúc không thể đồng bộ, nhưng KHÔNG bắt triển khai online ngay.

### 19.4 Câu hỏi kế tiếp

**Trong bản game đầu tiên, vai trò của việc trú ẩn bạn muốn là gì?** Chọn một: (1) không cần trú ẩn, (2) tìm nơi che mưa có sẵn trên bản đồ, (3) đặt các công trình nhỏ ngoài trời, (4) kết hợp 2+3, (5) chưa quyết định, (6) khác. Luôn có ô Ghi chú thêm tùy chọn.

**Trạng thái GDD:** v0.3 đang xây dựng. **Roadmap trước đó là phạm vi giả định**, không tự thêm xây nhà/crafting đầy đủ vào V1 trước khi người dùng đồng ý.


## 20. Ý tưởng nhà nguyên khối và mở rộng tự động (31/10/2026) — ĐANG CÂN NHẮC, CHƯA CHỐT

### 20.1 Nguyên văn ý tưởng được diễn giải trung thành

- Người dùng không chọn phương án trú ẩn có sẵn, thay vào đó đưa **ý tưởng riêng** về căn nhà được chế tạo/đặt như **một công trình hoàn chỉnh**: sàn, vách, mái, cửa có sẵn trong một mẫu. **Không bắt người chơi đặt từng mảnh tường/sàn/mái**.
- Khi muốn căn nhà rộng hơn, người chơi ra lệnh **mở rộng nhà**; hệ thống chỉ cho phép mở rộng vào **vùng không bị cản**, không bắt xây thủ công từng phần. Quy tắc kích thước, hình dáng, mức nâng cấp, cách nối và chi phí chưa chốt.
- Vật thể đặt được chia theo **ba nhóm vị trí hợp lệ**: **(1) chỉ ngoài trời, (2) chỉ trong nhà, (3) cả hai**. Danh sách vật thể/ngoại lệ chưa chốt.
- Trên bản đồ có **một số ít nhà với kích thước và hình dạng khác nhau**. **[ĐÃ TRẢ LỜI — MỤC 61]** Player **được cải tạo/mở rộng nhà có sẵn bằng HouseCell như nhà tự xây**; không yêu cầu tiếp quản/sở hữu trước như điều kiện mở quyền cải tạo. **[CHƯA CHỐT]** Nguồn gốc từng loại nhà, chi tiết quyền sở hữu và cách chuyển cấu trúc nhà dựng sẵn sang dữ liệu HouseCell.
- Toàn bộ mục 20 là **ý tưởng đang cân nhắc**, chưa phải hệ thống đã phê duyệt, chưa yêu cầu bắt đầu code và không tự cộng vào tiến độ hoàn thiện.

### 20.2 Đề xuất AI để biến ý tưởng thành hệ thống khả thi — CHƯA ĐƯỢC CHỌN

- **HousePrefab**: mỗi kiểu nhà là một prefab gốc chứa floor, wall, door, roof (roof có renderer riêng), collider/entry và dữ liệu vùng nội thất. Người dùng chế tạo hoặc thu được một “bản thiết kế/công trình”, xem trước nguyên căn rồi đặt một lần.
- **ExpansionFootprint**: nhà giữ lưới ô trên mặt đất XZ làm vùng chiếm chỗ. Nút mở rộng kiểm tra biên theo 4 hướng/ô kề và đất có vật cản; nếu hợp lệ, có thể nâng cấp nguyên prefab theo cấp nhà hoặc nối một module mở rộng định hình sẵn. Đây là **hai phương án kỹ thuật**, chưa chọn. Chỉ dùng các hình/mẫu đã thiết kế để tránh phải dựng mái/tường tự động với hàng chục tổ hợp phức tạp.
- **PlacementRule**: OutsideOnly / InsideOnly / Anywhere, được lưu ở dữ liệu item/placeable. Kiểm tra cả **vùng đặt** và **vùng nhà**, tránh chỉ dựa vào collider mái có thể đã bị tắt render.
- **Roof visibility**: tách mái làm renderer/nhóm visual riêng, ẩn/hiển thị khi camera che người chơi hoặc người chơi vào nhà; collider/logic che mưa vẫn hoạt động dù mái ẩn. Cần thử pixel-art URP và độ nhìn rõ Player.
- **Ít kiểu nhà**: ưu tiên 2–3 mẫu prefab dễ tái sử dụng/kích thước khác nhau trước, dùng decor/texture để tạo đa dạng, tránh model lượng lớn.
- **Nhà và vật cản runtime**: kiểm tra vị trí dự kiến, không đè lên Player, vật cản, vật thể đã đặt, nhà khác; đồng bộ NavMesh/đường đi Zimbo khi công trình mới xuất hiện. Multiplayer chỉ đang cân nhắc: không triển khai mạng lúc này, nhưng cần lưu dữ liệu vị trí/cấp nhà độc lập với renderer.
- **Crafting tối giản**: có thể chế tạo “gói xây nhà” từ nhóm nguyên liệu; chưa cần recipe từng mảnh tường/sàn/mái. Nâng cấp/mở rộng có thể trừ tài nguyên một lần. Các yêu cầu này đều chỉ là hướng AI gợi ý.

### 20.3 Rủi ro và các quyết định còn mở

1. **ĐÃ CÓ CÂU TRẢ LỜI MỚI — ĐỌC MỤC 21:** mở rộng nhà bằng thêm từng **ô lưới của nhà (house-cell)**, không phải thay toàn nhà hoặc nối phòng prefab cố định. Cần làm rõ cách cập nhật tường/mái/cửa theo biên các ô; không hỏi lại câu hỏi A/B/C cũ.
2. **[ĐÃ TRẢ LỜI — MỤC 61]** Cho phép Player cải tạo/mở rộng các căn nhà có sẵn trên map bằng HouseCell như nhà tự xây, không yêu cầu bước tiếp quản/sở hữu trước. Chi tiết cách dữ liệu nhà có sẵn tương thích HouseCell và phần hoàn vật liệu chưa chốt.
3. Khi không có vùng trống: chặn thao tác, báo lý do, hoàn trả tài nguyên; xử lý vật thể nằm trong vùng bị mở rộng?
4. Quy tắc mái/độ cao/entrance, vùng “trong nhà”, mái che thời tiết và tác động của Trăng Máu.
5. Bản đầu tiên có xây nhà không, hay chỉ prototype đặt prefab? Không mặc định scope để ảnh hưởng % roadmap.

### 20.4 Nhật ký

**31/10/2026:** Người dùng chọn **“Chỉ có ghi chú”**, mô tả nhà hoàn chỉnh tạo trong một bước, mở rộng khi có chỗ, ba loại vật dụng đặt theo trong/ngoài nhà, và một số ít nhà nhiều kiểu/kích thước trên bản đồ. **Chưa chốt** làm tính năng này, phương án mở rộng hay phạm vi V1.


## 21. Nhà mở rộng theo ô lưới riêng (house-cell), không phải Chunk bản đồ — ngày 31/10/2026

### 21.1 Ý tưởng của người dùng — ĐANG CÂN NHẮC, CHƯA PHÊ DUYỆT

- **[ĐÃ LÀM RÕ Ý TƯỞNG]** Người dùng **không** muốn mở rộng bằng cách đổi toàn bộ prefab nhà lớn hơn hay ghép cả phòng xây sẵn. Họ muốn cơ chế **mở rộng theo từng ô, tương tự cách hệ thống chunk hoạt động**, nhưng với đơn vị **ô của riêng ngôi nhà**, nhỏ hơn và **tách biệt hoàn toàn** khỏi Chunk bản đồ/mặt đất.
- **[ĐANG CÂN NHẮC]** Khi người chơi xây nhà lần đầu, toàn bộ căn nhà (cửa, sàn, vách, mái) có thể xuất hiện trong **một thao tác xây dựng** trên một vùng ô khởi đầu. Số ô ban đầu **do hệ thống Manager/Setup cấu hình**, ví dụ **1, 4, 5–10 ô nhà hoặc con số khác**, không mặc định 4 và không đồng nhất 1 ô nhà = 1 Chunk địa hình.
- **[ĐANG CÂN NHẮC]** Người chơi mở rộng nhà bằng **thêm từng ô nhà mới** ở phần rìa/vùng liền kề hợp lệ; mỗi ô mở rộng phải được kiểm tra vật cản/vùng chiếm chỗ. Không buộc người chơi đặt từng mảnh tường, mái hay sàn thủ công. Chi phí, tốc độ, giới hạn, hình dạng và việc chỉ được thêm ô kề cạnh hay cho ô chéo **chưa chốt**.
- **[PHỤ THUỘC THIẾT KẾ BẮT BUỘC NẾU TRIỂN KHAI]** Cần có cơ chế **đập/phá/dọn vật thể cản trở**, ví dụ cây cối, thùng, đồ vật có thể phá, để người chơi giải phóng vùng muốn mở rộng; không mặc định tất cả các loại vật cản đều phá được. Vật thể không thể phá, đất không hợp lệ hay công trình khác vẫn có thể chặn mở rộng.
- **[GIỮ NGUYÊN Ý TƯỞNG TRƯỚC]** Ba loại vật dụng: chỉ đặt ngoài trời, chỉ trong nhà, đặt được cả hai. Ngoài ra có ít kiểu nhà trên bản đồ với hình dạng/kích thước khác nhau.
- **TẤT CẢ vẫn là ý tưởng GDD đang cân nhắc.** Không mặc định tính năng đã được quyết định đưa vào V1, không xem như đã có script/prefab, không điều chỉnh % hoàn thành đến khi scope được chốt.

### 21.2 Phân biệt ba lớp không gian, tuyệt đối không nhầm lẫn

| Khái niệm | Vai trò | Quan hệ |
|---|---|---|
| **MapChunk / Chunk bản đồ** | Chia vùng đất thế giới mở, terrain, streaming, navigation | Độc lập với nhà |
| **HouseCell / Ô nhà** | Đơn vị nhỏ tạo footprint/hình dạng của một nhà và cho phép mở rộng | Nhiều ô nhà có thể nằm trong một Chunk bản đồ; không lấy kích thước map chunk làm kích thước nhà |
| **Placement zone** | Kiểm tra nơi đặt đồ là indoor/outdoor dựa trên footprint/volume nhà | Theo hình dạng nhà sau mỗi lần thêm ô; không dựa vào việc roof đang render hay bị ẩn |

### 21.3 Phương án kỹ thuật AI ĐỀ XUẤT, KHÔNG PHẢI QUYẾT ĐỊNH ĐÃ CHỐT

- **HouseManager/HouseGrid** lưu **houseCellSize (theo world units)**, **initialCellCount hoặc initial layout**, tập tọa độ lưới ô chiếm dụng và dữ liệu thuộc về ngôi nhà. Bắt đầu 1/4/5–10 ô là ví dụ có thể chỉnh qua Manager/Setup; **cần layout có liên kết hợp lệ**, không tự chọn ngẫu nhiên ô tách rời.
- **Xây nhà trong một lượt:** tạo vùng gồm N ô nhà, tự lắp nền và **tạo tường ở biên ngoài**; khi thêm ô vào cạnh, bỏ tường nội bộ ở cạnh chung, tạo tường mới ở mép ngoài, và cập nhật mái/định nghĩa trong nhà mà không cần người chơi đặt tường thủ công.
- **Visual mái:** riêng nhóm Renderers để có thể ẩn/mờ khi camera che người chơi; vùng che mưa/indoor logic vẫn tồn tại không phụ thuộc độ hiển thị mái.
- **Kiểm tra cell trước khi xây:** kiểm tra ground phù hợp, vật cản overlap, kết nối footprint, chiếm chỗ của nhà/vật thể, quyền sở hữu và (nếu có) chi phí. Cây/thùng phá được **phải dọn bằng gameplay** theo luật, không tự âm thầm xóa khi bấm mở rộng. Khi không hợp lệ, hiển thị lý do.
- **Hệ thống phá vật thể riêng:** component damage/health hoặc độ bền cho các vật cản **được phép phá**, kết hợp Drop/Loot đã định hướng từ trước. Cần phân loại destructible vs indestructible và dữ liệu vật thể bền vững để không hồi sinh lại vô lý khi tải Chunk/save. Chưa chọn công cụ, thời gian phá, loot, respawn.
- **Dynamic navigation:** khi nhà hoặc vật cản bị phá/xây ở runtime, xem cách cập nhật các vùng tránh đường NavMesh phù hợp kiến trúc Zimbo (Agent tìm đường, CharacterController di chuyển) và tình huống nhiều Zimbo; tránh giả định mọi Collider cần NavMesh rebuild toàn bộ.
- **Tiến độ prototype đề xuất:** thử lưới house-cell 1/4 ô ban đầu, add 1 ô vào biên, kiểm tra vật cản, dựng visual biên và mái, rule Indoor/Outdoor. Chỉ xây crafting đầy đủ sau khi hệ thống đặt, dọn vật cản, và phép mở rộng được kiểm chứng.

### 21.4 Những phần vẫn cần chốt

- **Lưới ô nhà:** quy tắc chung cạnh (4 hướng) đã được người dùng lựa chọn trong ý tưởng ở mục 22; kích thước ô theo world-unit, bố cục ban đầu do Manager chọn, và số tầng vẫn chưa chốt.
- **Dựng tường/mái:** tự cập nhật bằng prefab sàn/tường/mái theo biên ô, hay tạo mesh/pixel art procedural; xử lý mái nghiêng, cửa ra vào và hành lang.
- **Phá vật cản:** cái gì phá được, công cụ/sát thương gì, vật phẩm rơi, lưu thay đổi sau reload, có thể hoàn nguyên hay không.
- **Phạm vi V1:** có/không đưa xây nhà theo ô vào bản đầu; online cũng đang cân nhắc. Chưa có quyết định về tài nguyên/crafting.
- **Đã làm rõ ở mục 23:** một HouseCell prefab chứa sàn, mái, các nhóm vách; ẩn vách chung với ô kề. Danh sách các hướng vách người dùng nêu chỉ là ví dụ chưa đầy đủ, không hàm ý bỏ Up. Kiểu mái và vị trí cửa vẫn chưa chốt.

### 21.5 Changelog

- **31/10/2026:** Người dùng đã làm rõ cụm từ “Chunk nhà”: đó là đơn vị lưới riêng của căn nhà, mở rộng **từng ô**, initial footprint tùy **House Manager Setup**; không phải Chunk thế giới. Việc phá/dọn cây, thùng, vật cản là điều kiện tiên quyết nếu triển khai cơ chế mở rộng. GDD v0.5 **chưa chốt**.


## 22. Hình dạng HouseCell mở rộng — phản hồi ngày 31/10/2026

**[BỔ SUNG §88 — QUY TẮC MỚI ƯU TIÊN]:** Dòng lịch sử bên dưới nói **mọi HouseCell thêm mới phải kề cạnh HouseCell đã có** chỉ còn áp dụng khi người chơi **mở rộng/nối một cụm**. Người dùng §88 đã **cho phép bắt đầu cụm HouseCell mới TÁCH RỜI** ở vị trí trống hợp lệ, miễn **snap vào cùng lưới HouseCell thống nhất trên XZ**, để khi nối các cụm về sau các ô vẫn thẳng hàng. **Liên thông trong từng cụm vẫn theo cạnh bốn hướng**; chạm góc không tính kết nối. Không yêu cầu mọi HouseCell trên bản đồ liên thông vào một cụm duy nhất; không tự đổi luật tháo dỡ, mái, cửa, vách hoặc MapChunk.

**[SỞ THÍCH ĐÃ XÁC NHẬN TRONG Ý TƯỞNG CHƯA CHỐT]** Người dùng chọn mở rộng HouseCell **tự do, bất kỳ hình dạng liên thông nào**. Không bắt nhà giữ hình chữ nhật hoặc đi theo bố cục cố định. Đây là lưới ô nhà riêng, không phải Chunk bản đồ. Số ô khởi đầu vẫn do House Manager/Setup định nghĩa và có thể khác nhau; nhà được tạo đầy đủ mái, cửa, sàn, vách trong một lần xây; các ô mở rộng cần chỗ trống hợp lệ. Nếu có cây, thùng hay vật thể có thể phá cản chỗ thì người chơi cần dọn bằng gameplay trước. Quy tắc vật dụng đặt chỉ trong nhà, chỉ ngoài trời hoặc cả hai vẫn giữ.

**[SỞ THÍCH ĐÃ XÁC NHẬN, THIẾT KẾ TỔNG THỂ CHƯA CHỐT]** HouseCell chỉ được xem là liên thông khi **chung một cạnh theo 4 hướng (trái/phải/trước/sau trên lưới XZ)**. Hai ô chỉ chạm góc không tạo kết nối hợp lệ. Mỗi ô mở rộng cần chung cạnh với ít nhất một ô thuộc nhà hiện có, để tổng thể nhà luôn là một vùng liên thông; bố cục ô ban đầu do Manager cấu hình cũng cần liên thông. **[CHƯA CHỐT]** Cách tạo tường/mái, kích thước ô, chi phí, giới hạn mở rộng và việc đưa hệ thống xây nhà vào V1. Không tự bắt đầu code hoặc tính là tính năng đã hoàn thành.


## 23. Prefab HouseCell ẩn vách tiếp giáp — 31/10/2026

**[LÀM RÕ MỚI — §101, NGƯỜI DÙNG TRỰC TIẾP ĐÍNH CHÍNH]:** MỖI HouseCell có đúng **4 vị trí cạnh (trước/sau/trái/phải theo XZ)**, mỗi vị trí vách chứa **một prefab/mô-đun VÁCH ĐẦY ĐỦ** chứ không phải một lỗ mở độc lập. **Prefab vách có cửa bao gồm cả vách và cửa trong cùng prefab**; gỡ prefab này thì **slot cạnh trống hoàn toàn**, không còn vách/khung mặc định. **Chỉ gắn prefab vách ở cạnh ngoài cùng của cụm nhà (biên ngoài HouseCell)**; cạnh chung của hai ô liên thông phải ẩn/không có vách, và **không cho xây vách chia ngăn/phòng BÊN TRONG cụm**. Item vách kín chỉ đặt vào slot biên ngoài đang trống, không tạo tường độc lập ngoài nhà. Đây là sửa lỗi hiểu mô hình của AI ở câu 101, không phải cơ chế A/B về các “lỗ trống khác”.

**[SỞ THÍCH ĐƯỢC CHỌN, Ý TƯỞNG TỔNG THỂ CHƯA CHỐT]** Người dùng chọn cách dựng nhà bằng các **Prefab ô nhỏ**. Ví dụ một Prefab HouseCell chứa sàn, mái và các vách Down/Right/Left. Khi các ô nhà ghép chung cạnh, hệ thống tùy điều kiện tiếp giáp mà **ẩn vách ở cạnh chung**, giữ vách ở biên ngoài. Người chơi không phải tự đặt từng sàn, vách, mái. **Người dùng đã làm rõ:** danh sách `Down/Right/Left` chỉ là **ví dụ chưa đầy đủ**, không phải chủ ý bỏ vách `Up`. Không xem mặt `Up` là ngoại lệ hay tiếp tục hỏi vì thiếu tên trong ví dụ.

Giữ nguyên quy tắc HouseCell khác Map Chunk, mở rộng tự do nhưng liên thông bằng cạnh bốn hướng; số ô ban đầu do Manager cấu hình; phá vật cản trước khi mở rộng. **Đề xuất kỹ thuật của AI (chưa được duyệt):** mỗi nhóm vách có Renderer và Collider riêng để ẩn/hiện đúng cả hình lẫn va chạm; mái quản lý riêng để không chắn Player; hình dạng mái và vị trí cửa ra vào còn mở; ví dụ thiếu tên mặt Up đã được làm rõ, không phải quyết định bỏ mặt Up. Không code tính năng hoặc cộng vào V1 khi chưa chốt.


### 23.1 Làm rõ ví dụ các hướng vách (31/10/2026)

**[GIẢI THÍCH TRỰC TIẾP CỦA NGƯỜI DÙNG — Ý TƯỞNG CHƯA CHỐT]** Khi mô tả một Prefab có sàn, mái và vách `Down/Right/Left`, người dùng xác nhận đó **chỉ là ví dụ chưa đầy đủ**. Không suy ra hướng `Up` bị loại bỏ hoặc được xử lý theo cơ chế đặc biệt. Quy tắc đúng là **kiểm tra các cạnh tiếp giáp của HouseCell trên lưới bốn hướng**, ẩn các vách tương ứng ở cạnh chung và giữ vách ở cạnh ngoài theo thiết kế. Bộ phận/vật liệu cụ thể của Prefab, cách xử lý mái và cửa còn phải thiết kế tiếp. **Chưa chốt triển khai xây dựng, không đánh dấu đã làm hoặc cộng vào V1.**


## 24. Cửa chính và thay vách bằng cửa hoặc cửa sổ — 31/10/2026

**[ĐÍNH CHÍNH §101 VỀ PREFAB CỬA-VÁCH]:** **Một prefab vách có cửa = cả VÁCH và CỬA trong cùng một mô-đun** đặt tại slot biên ngoài HouseCell. Cụm từ cũ “tháo cánh cửa” trong §§94–100 phải hiểu là **tháo/thu hồi mô-đun prefab vách có cửa ở slot đó**, **KHÔNG giữ vách cố định rồi chỉ tháo một lá cửa**. Slot tháo ra **TRỐNG TOÀN BỘ** (§97); nếu sau này muốn kín lại, Player dùng item prefab vách kín đã chế tạo để lắp vào slot biên ngoài trống (§§98–100). Không có vách chia ngăn bên trong nhà, không lắp vách tại cạnh chung giữa các HouseCell liên thông (§23).

**[BỔ SUNG §§97–99 — THÁO CỬA VÀ CHỦ ĐỘNG BỊT LỐI]:** Player tháo riêng cửa chính hợp lệ theo §96, **cánh cửa thành item trong Inventory**, còn **ô cửa/lối đi trên vách ngoài vẫn mở, KHÔNG tự biến thành vách kín** (§97). **CHỈ KHI Player chủ động chọn thao tác chỉnh sửa vách riêng** mới được **thay lối đi trống bằng vách kín** (§98); và thao tác này **PHẢI TỐN NGUYÊN LIỆU XÂY VÁCH** (§99), recipe cụ thể chưa chốt. Không tự tiêu thụ item cửa đã thu hồi hay tự gắn lại cửa. Khoảng mở không được tính là cửa chính hợp lệ: phải còn ít nhất một cửa chính khác hợp lệ trong cùng cụm HouseCell. Vách chung giữa các ô vẫn tự ẩn theo §23.

**[BỔ SUNG §§95–96 — ITEM CỬA TÁI SỬ DỤNG VÀ THÁO THỦ CÔNG]:** Lắp lại cửa chính đã thu hồi thành item Inventory (§94) vào vách ngoài hợp lệ **chỉ tiêu thụ item cửa**, không thêm vật liệu lắp (§95). Người dùng §96 đã chọn **CHO PHÉP CHỦ ĐỘNG THÁO RIÊNG cửa chính thành item cửa về Inventory** miễn **cụm HouseCell liên thông ấy vẫn còn ít nhất một cửa chính khác ngoài hợp lệ**; nếu túi đầy thì item rơi đất. **Cửa chính cuối cùng không được tháo riêng**. Chế tạo/mua item prefab vách có cửa MỚI chưa chốt; **đã xác nhận (§§97,101) rằng tháo prefab vách có cửa làm trống toàn bộ slot cạnh ngoài**, không chỉ bỏ lá cửa. Không tự suy ra dựng cửa miễn phí nếu không có item.

**[SỞ THÍCH ĐƯỢC NGƯỜI DÙNG CHỌN TRONG Ý TƯỞNG ĐANG CÂN NHẮC]**

- Nhà ban đầu có **sẵn cửa chính trong prefab** khi xây lần đầu; không phải đặt từng cánh cửa.
- Sau này người chơi **tự chọn vị trí** và có thể **thay một vách tường bằng prefab vách có cửa hoặc prefab vách có cửa sổ** khi mở rộng hay tùy chỉnh nhà.
- Mỗi ngôi nhà **bắt buộc duy trì tối thiểu một cửa chính**. Không được thao tác làm mất cửa chính cuối cùng.
- Định hướng HouseCell trước đó vẫn giữ: ô nhà riêng biệt với MapChunk, liên thông bằng cạnh 4 hướng, vách chung tự ẩn và hình dạng nhà tự do.
- Đây **chưa phải tính năng xây dựng đã chốt**, không mặc định làm trong V1 hoặc đánh dấu đã có code.

**[ĐỀ XUẤT KỸ THUẬT — CHƯA DUYỆT]** Mỗi cạnh HouseCell có thể có nhiều biến thể vách: nguyên, có cửa, có cửa sổ; Manager thay module vách và cập nhật collider/đường đi. Cần đảm bảo số cửa chính không giảm xuống 0. Cửa sổ không mặc định là lối đi.

**[ĐÃ ĐƯỢC TRẢ LỜI — xem mục 25]** Khi mở rộng HouseCell, cửa chính tự chuyển tới vách ngoài cùng theo cùng đường thẳng/hướng với vách cửa gốc, kể cả nhà dạng donut.

**Nhật ký 31/10/2026:** ghi nhận câu trả lời trực tiếp của người dùng về cửa trong prefab ban đầu, quyền thay vách bằng cửa/cửa sổ và điều kiện ít nhất một cửa chính; mức quyết định là ý tưởng đang cân nhắc.


## 25. Cửa chính và sân trong donut — ghi nhận 31/10/2026

**[HIỆU CHỈNH 31/10 — ĐỌC MỤC 29]** Từ “sân trong” trong các thảo luận cũ chỉ mô tả một khoảng trống về hình học; không phải loại khu vực/gameplay thứ ba. Khoảng trống không có ô HouseCell là **ngoài nhà**. Các lựa chọn về cửa phụ và việc khép vòng vẫn được giữ ở mức ý tưởng.

**[LỰA CHỌN CỦA NGƯỜI DÙNG TRONG Ý TƯỞNG CHƯA CHỐT]** Khi mở rộng nhà qua vị trí cửa chính, hệ thống tự chuyển cửa chính ra vách ngoài cùng theo đúng hướng và đường thẳng của vách cửa cũ. Với nhà hình donut có khoảng trống ở giữa, cửa không dừng tại biên trong mà cần tới biên ngoài cùng; luôn giữ ít nhất một cửa chính.

**[LỰA CHỌN MỚI: SÂN TRONG NGOÀI TRỜI KHÔNG MÁI]** Khi các HouseCell bao quanh một vùng trống tạo hình donut, vùng trống đó là sân trong ngoài trời, **không có mái che**, chịu mưa và thời tiết và **không tính là phòng trong nhà**. Đây vẫn là phương án thiết kế chưa phê duyệt triển khai.

**[ĐỀ XUẤT KỸ THUẬT — CHƯA CHỐT]** House Manager phân biệt ô nhà có mái, vùng rỗng sân trong và vùng thế giới ngoài nhà; không dùng chỉ một phép kiểm tra hình chữ nhật bao ngoài. Việc xác định biên ngoài cho cửa phải bỏ qua biên của sân trong. Sân trong có thể là vùng Outside để áp dụng ba quy tắc đặt đồ, nhưng cách phân vùng/đặt nền còn cần xác nhận.

**[ĐÃ CÓ CÂU TRẢ LỜI — mục 26]** Người chơi **tự đặt cửa phụ** trên vách hướng vào sân trong; Manager không tự động tạo cửa sân. Vẫn chưa chốt việc có cho khép kín sân khi chưa đặt cửa hay không, chi phí, vật phẩm và phạm vi V1.


## 26. Cửa phụ sân trong do người chơi tự bố trí (31/10/2026)

**[LỰA CHỌN ĐƯỢC XÁC NHẬN TRONG Ý TƯỞNG ĐANG CÂN NHẮC]** Người dùng chọn **“Người chơi tự đặt cửa phụ”** cho sân trong không mái của nhà có hình dạng donut.

- Khi muốn đi từ phần nhà có mái ra sân trong, người chơi tự chọn một đoạn vách hướng vào sân rồi **đổi vách thường thành prefab vách có cửa phụ**, theo nguyên lý thay vách bằng cửa/cửa sổ đã ghi nhận tại mục 24.
- **Không tự tạo cửa sân** khi các HouseCell khép thành vòng. Chỉ ghi nhận quyền đặt cửa phụ, chưa suy ra sân trong bắt buộc phải luôn có lối vào hoặc việc đặt cửa có tự động miễn phí.
- Cửa phụ sân trong **không thay thế yêu cầu tối thiểu một cửa chính** ở phía ngoài nhà. Cửa chính vẫn theo luật dịch ra biên ngoài cùng, thẳng hướng vách cửa khi mở rộng (mục 25).
- Sân trong vẫn là vùng **ngoài trời, không mái, chịu thời tiết**, không biến thành phòng trong nhà chỉ vì đặt cửa phụ.
- **[ĐỀ XUẤT KỸ THUẬT, CHƯA CHỐT]** Quy tắc thay vách cần kiểm tra vách tiếp giáp sân ngoài trời, cập nhật collider/lối đi, không xóa cửa chính. Cần phân biệt biên ngoài nhà và biên sân trong.

**[ĐÃ CÓ CÂU TRẢ LỜI — MỤC 27]** Người dùng cho phép khép kín sân trong ngay cả khi chưa có cửa phụ; cửa phụ được người chơi đặt sau. Không bắt buộc tạo lối đi trước khi hoàn thành vòng HouseCell.

**Trạng thái:** Chỉ là lựa chọn trong thiết kế xây dựng đang cân nhắc; không xác nhận có code, không tự đưa vào V1 hay điều chỉnh tiến độ.


## 27. Cho phép khép kín sân trong trước khi đặt cửa phụ (31/10/2026)

**[LỰA CHỌN ĐÃ XÁC NHẬN TRONG Ý TƯỞNG XÂY NHÀ ĐANG CÂN NHẮC]** Người dùng chọn **“Cho phép xây, đặt cửa sau”** khi được hỏi có được tạo nhà dạng vòng donut với sân trong chưa có cửa phụ không.

- Cho phép đặt HouseCell hoàn tất một vòng bao quanh khoảng trống **dù chưa có cửa vào sân**.
- Không tự tạo cửa phụ, không chặn thao tác mở rộng chỉ vì sân trong tạm thời không có lối tiếp cận. Người chơi có thể **tự thay vách trong bằng vách có cửa phụ sau đó**.
- Vẫn áp dụng các quy tắc khác: HouseCell liên thông 4 hướng qua cạnh, không xây đè vật cản không hợp lệ, nhà phải duy trì ít nhất một cửa chính ở biên ngoài, sân trong không mái và chịu ảnh hưởng thời tiết.
- **[CHƯA CHỐT]** Có cảnh báo/nhắc người chơi khi sân chưa có lối vào hay không; không coi lựa chọn này là đồng ý tự động cảnh báo. Chưa chốt cơ chế tương tác với vật phẩm bị kẹt trong sân.
- **[GỢI Ý THIẾT KẾ, CHƯA DUYỆT]** Thuật toán kiểm tra hợp lệ khi mở rộng nên tách điều kiện **nhà có ít nhất một lối ra ngoài** khỏi điều kiện **mỗi sân trong phải có cửa**, vì điều kiện thứ hai không bắt buộc. Đánh dấu vùng sân trong để xử lý thời tiết/roof độc lập với các HouseCell có mái.

**Trạng thái:** Đây là lựa chọn trong hệ thống xây nhà còn đang cân nhắc, không phải xác nhận đã triển khai vào Unity hay thuộc phạm vi V1. **Câu hỏi về mái đã được trả lời tại mục 28.**


## 28. Ẩn toàn bộ mái nhà khi Player ở trong nhà (31/10/2026)

**[ĐÃ LÀM RÕ — §91 THAY THẾ MỤC CÒN MỞ]:** Nhiều cụm HouseCell tách rời có thể xây rồi nối thành một cụm liên thông trên cùng lưới XZ (§88). Người dùng §91 chọn **KHI PLAYER Ở TRONG MỘT Ô CỦA CỤM ĐÃ NỐI, ẨN TOÀN BỘ MÁI THUỘC TOÀN BỘ CỤM LIÊN THÔNG HIỆN TẠI**, không giới hạn ở những ô thuộc một cụm cũ trước lúc nối. Khi Player ra ngoài thì hiện mái theo luật trong/ngoài tại §§28–29; cụm còn tách rời không bị ẩn chỉ do Player ở cụm khác. Tường/vách bán trong suốt vẫn là hiệu ứng độc lập (§§29–30). Không thêm UI chọn 'nhà A/B' (§86).

**[SỞ THÍCH ĐÃ ĐƯỢC NGƯỜI DÙNG XÁC NHẬN TRONG Ý TƯỞNG XÂY NHÀ ĐANG CÂN NHẮC]** Người dùng chọn: **“Ẩn toàn bộ mái nhà khi Player ở bên trong”**.

- Khi Player đi vào **không gian trong nhà**, **toàn bộ phần mái của ngôi nhà đó** được ẩn đồng loạt; không chỉ ẩn một HouseCell đang che Player.
- Khi Player **ra ngoài nhà**, mái được hiện lại. Đây là quy tắc hiển thị, không phải quyết định xóa mái hoặc tháo dỡ công trình.
- **[ĐÃ LÀM RÕ TẠI MỤC 29]** Không có trạng thái riêng tên “sân trong”: khoảng trống không có HouseCell là **ngoài nhà** dù có bị nhà bao quanh. Khi Player ở ngoài nhà, không ẩn toàn bộ mái; dùng vùng vách bán trong suốt quanh Player nếu tường che.
- **[ĐỀ XUẤT KỸ THUẬT, CHƯA DUYỆT]** Quản lý Renderer mái của từng nhà như một nhóm riêng; theo dõi trạng thái Player đang ở nhà nào. Khi ẩn phần nhìn thấy của mái, nên giữ tách biệt logic che mưa, vùng trong nhà và va chạm để không làm mất chức năng trú mưa. Cách xét Player ở vùng cửa/ranh giới và xử lý nhiều Player chưa chốt.

**[ĐÃ TRẢ LỜI — MỤC 29]** Khi Player không ở trên ô HouseCell thì là ngoài nhà, mái hiện lại; vùng vách bán trong suốt quanh Player vẫn hoạt động.

**Trạng thái:** Chỉ ghi nhận lựa chọn trong ý tưởng đang cân nhắc; không tự phê duyệt hệ thống xây nhà, không tính vào V1, không triển khai Unity hoặc thay đổi roadmap.


## 29. Phân loại Trong/Ngoài và hiển thị mái/vách (31/10/2026)

**[NGƯỜI DÙNG ĐÍNH CHÍNH TRỰC TIẾP — LỰA CHỌN TRONG Ý TƯỞNG XÂY NHÀ CHƯA CHỐT]** Không có loại khu vực riêng mang tên "sân trong". Chỉ có **TRONG NHÀ** và **NGOÀI NHÀ**. Xác định bằng cách kiểm tra tại vị trí Player **có ô HouseCell hay không** (mặt bằng XZ). Có ô nhà ở vị trí đó thì TRONG; không có ô thì NGOÀI, kể cả khoảng trống nằm giữa một vòng ô nhà kiểu donut. Không dùng vùng bao hình chữ nhật hoặc hình vòng để tự gán nhãn indoor.

**Hai cơ chế hiển thị cùng hoạt động, theo trạng thái:**

1. **Player TRONG NHÀ:** Ẩn **toàn bộ mái của ngôi nhà** đang đứng. Nếu vách tường che Player, chỉ **vách thực sự che Player và thuộc vùng hình tròn quanh Player** được làm **bán trong suốt**; vách ở gần mà không che Player thì giữ nguyên. Chi tiết ở mục 30. Phải có thông số chỉnh **kích thước/bán kính vùng tròn** và **độ trong suốt của vách** để thử tìm cấu hình phù hợp.
2. **Player NGOÀI NHÀ:** **Không ẩn toàn bộ mái** ngôi nhà. Nếu vách thực sự che Player và nằm trong vùng tròn thì **vẫn làm trong suốt vách đó**, còn vách gần nhưng không che Player thì giữ nguyên, với các thông số chỉnh bán kính/độ trong suốt như trên.
3. Hai cơ chế độc lập: trạng thái trong/ngoài quyết định bật/tắt hiển thị **mái toàn nhà**; hiệu ứng **vách bán trong suốt quanh Player** không bị giới hạn chỉ trong nhà. Khi đổi trạng thái phải cập nhật mái tương ứng, không làm mất chức năng vật lý hoặc che mưa.
4. **Giữ nguyên** các sở thích trước về hình dạng HouseCell tự do liên thông 4 hướng, tự ẩn vách tiếp giáp giữa các ô, prefab vách có cửa/cửa sổ, ít nhất một cửa chính, và quyền tự tạo cửa phụ/khép vòng trước khi đặt cửa. Riêng từ "sân trong" trong mục 25–27 là lối gọi cũ cho khoảng trống **NGOÀI NHÀ**, không còn là hệ thống hay phân loại riêng.

**[AI GỢI Ý KỸ THUẬT — CHƯA ĐƯỢC CHỐT]** RoofRenderer của ngôi nhà được điều khiển theo kết quả xác định ô HouseCell dưới Player; WallRenderer/ObjectRenderer có thể dùng kiểm tra vật chắn đường nhìn Camera–Player kết hợp bán kính mặt bằng XZ để điều chỉnh alpha/dither; **không được chỉ dựa trên khoảng cách**. Collider vẫn giữ nguyên. Các ngưỡng chuyển đổi, cách làm mờ, độ mượt vùng tròn, xử lý góc camera/ngưỡng tường và nhiều Player chưa có quyết định. Chưa viết code hay xác nhận cấu trúc prefab thực tế.

**[ĐÃ ĐƯỢC TRẢ LỜI — MỤC 30]** Inspector phải hỗ trợ cả hai chế độ: độ trong suốt cố định và thay đổi theo khoảng cách; chỉ có vật thực sự che Player mới được áp dụng.

**Trạng thái:** Toàn bộ thiết kế nhà/HouseCell đang cân nhắc, không mặc định thuộc V1 hoặc đã triển khai trong Unity.


## 30. Vật che Player và hai chế độ trong suốt (31/10/2026)

**[NGƯỜI DÙNG XÁC NHẬN SỞ THÍCH TRONG Ý TƯỞNG CHƯA CHỐT]**

- **Có hai chế độ chọn qua Unity Inspector:** (A) độ trong suốt đồng đều cho các vật đủ điều kiện, và (B) độ trong suốt thay đổi theo khoảng cách tới Player. Người phát triển được chuyển đổi giữa hai chế độ để thử nghiệm, không phải chỉ triển khai một cách.
- **Hai điều kiện đồng thời để áp dụng:** vật thể/vách nằm trong vùng ảnh hưởng hình tròn quanh Player **VÀ** vật **thực sự chắn/che khuất Player theo góc nhìn camera**. Ở gần Player nhưng **không che Player** thì không được làm trong suốt.
- **Mặc định tất cả object đủ điều kiện** được phép tham gia hiệu ứng làm trong suốt khi che Player; tuy nhiên phải có cách đánh dấu **một số object không bao giờ trong suốt (opt-out)**. Không mặc định loại trừ bất kỳ loại vật thể cụ thể nào khi chưa được người dùng chỉ định.
- Các thông số chỉnh được đã xác nhận: **bán kính/kích thước vùng tròn**, **độ trong suốt**, **chế độ cố định hay theo khoảng cách**. Chưa khẳng định cấu trúc code, shader hoặc danh sách đối tượng loại trừ.
- **Tương thích mục 29:** Nếu Player đứng trên ô HouseCell thì ẩn toàn bộ mái ngôi nhà hiện tại; nếu không có HouseCell ở vị trí Player thì mái nhà hiện bình thường. Ở cả hai trường hợp, **chỉ những vách/vật thực sự che Player** mới có thể bị làm trong suốt trong vùng ảnh hưởng. Không thay đổi Collider hay công năng che mưa chỉ vì Renderers đổi độ trong suốt.

**[GỢI Ý KỸ THUẬT — ĐÃ ĐIỀU CHỈNH THEO LỰA CHỌN MỤC 31]** Phát hiện vật che bằng kiểm tra đường nhìn Camera–Player (raycast/shape cast); **không thêm kiểm tra chồng lấp hình ảnh trên màn hình** như điều kiện bắt buộc. Dùng bán kính như vùng giới hạn, không dùng khoảng cách làm điều kiện đủ. Có thể cấu hình từng object bằng cờ allowTransparency mặc định bật; tách tính chất collider khỏi Renderer/Material để chuyển alpha không làm mất va chạm. Lựa chọn thuật toán thực tế, xử lý tường dài/renderer gộp, độ mượt và hiệu năng vẫn chưa chốt.

**[ĐÃ ĐƯỢC NGƯỜI DÙNG LỰA CHỌN — MỤC 31]** Sử dụng kiểm tra đường nhìn Camera–Player để phát hiện vật che, không chọn screen-overlap hay kết hợp hai phương pháp.

**Trạng thái:** Quy tắc trong ý tưởng đang cân nhắc; chưa phê duyệt code, chưa chốt triển khai V1. Những diễn đạt trước đây kiểu “mọi vách nằm trong bán kính đều trong suốt” được thay bằng **“trong bán kính VÀ thực sự che Player”**.


## 31. Kiểm tra đường nhìn Camera–Player để phát hiện vật che (31/10/2026)

**[LỰA CHỌN ĐÃ XÁC NHẬN TRONG Ý TƯỞNG ĐANG CÂN NHẮC]** Người dùng chọn **kiểm tra đường nhìn Camera–Player** để xác định object có thực sự che Player. Không chọn kiểm tra vật chồng hình Player trên màn hình hoặc kết hợp hai phương pháp. Chưa chốt chi tiết raycast hay shape cast, số điểm kiểm tra trên nhân vật hay thuật toán cụ thể.

- Vật chỉ được xét làm trong suốt khi **cùng lúc ở trong bán kính điều chỉnh quanh Player** và **chắn đường nhìn từ Camera tới Player**. Gần nhưng không chắn thì giữ nguyên độ đục.
- Hỗ trợ hai chế độ alpha qua Inspector: **mức cố định** và **chuyển dần theo khoảng cách**, cùng tham số bán kính và độ trong suốt có thể chỉnh.
- Mặc định các object tham gia hiệu ứng, nhưng mỗi object có thể **tắt quyền làm trong suốt**. Collider và quy tắc mái/trong-ngoài nhà không bị thay đổi vì hiệu ứng vách/vật che.
- **[GỢI Ý KỸ THUẬT — CHƯA DUYỆT]** Có thể dùng một hoặc nhiều phép cast từ Camera đến các điểm trên Player để xác định vật chắn; cần tránh chọn nhầm Player collider hay bỏ sót tường che một phần. Đây là vấn đề triển khai chưa được người dùng chọn.

**[ĐÃ TRẢ LỜI — MỤC 32]** Hỗ trợ cả hai chế độ kiểm tra đường nhìn Camera–Player (một đường hoặc nhiều đường), có thể chuyển bằng Unity Inspector. Số điểm và vị trí lấy mẫu chưa chốt.

**Trạng thái:** Lựa chọn trong hệ thống xây dựng/hiển thị đang cân nhắc; chưa triển khai Unity, chưa phê duyệt cho V1 và chưa đánh dấu hoàn thành.


## 32. Chọn một hoặc nhiều đường kiểm tra Camera–Player trong Inspector (31/10/2026)

**[SỞ THÍCH ĐÃ XÁC NHẬN TRONG Ý TƯỞNG ĐANG CÂN NHẮC]** Người dùng chọn **“Hỗ trợ cả hai chế độ qua Inspector”** cho số đường kiểm tra Camera–Player.

- **Chế độ một đường:** kiểm tra từ Camera đến một điểm tham chiếu trên Player (ví dụ điểm giữa); phù hợp để thử phương án đơn giản, ít phép kiểm tra.
- **Chế độ nhiều đường:** kiểm tra từ Camera đến một số điểm tham chiếu trên Player để có cơ hội phát hiện vật chỉ che một phần nhân vật. **Số tia, các điểm lấy mẫu và điều kiện gộp kết quả chưa chốt.** Không tự giả định luôn là ba tia hoặc mặc định phải dùng chế độ nào.
- **Công tắc chọn chế độ trong Unity Inspector**, để dễ thử nghiệm và so sánh độ chính xác/hiệu năng; vẫn dùng phương pháp phát hiện vật chắn qua đường nhìn Camera–Player, không tự thêm screen-overlap.
- Quy tắc trước vẫn giữ: vật phải nằm trong **bán kính điều chỉnh** và **chắn đường nhìn** mới có thể trong suốt; vật gần nhưng không che vẫn giữ nguyên. Các object mặc định được phép trong suốt, có ngoại lệ opt-out. Hai chế độ độ trong suốt **cố định/theo khoảng cách** trong Inspector vẫn độc lập với lựa chọn số đường kiểm tra.
- **[CHƯA CHỐT]** Kỹ thuật raycast/shape cast, số điểm kiểm tra của chế độ nhiều đường, cách xét đối tượng che một phần, phạm vi renderer bị làm trong suốt (cả object hay chỉ khu vực gần Player), hiệu năng và danh sách ngoại lệ.

**[ĐÃ TRẢ LỜI — MỤC 33]** Người dùng chọn hỗ trợ **cả hai phạm vi làm trong suốt** (cả object hoặc chỉ phần trong vòng tròn) và chuyển đổi được trong Unity Inspector.

**Trạng thái:** Chỉ ghi nhận lựa chọn trong ý tưởng, chưa chốt xây nhà/hiệu ứng cho V1 và chưa triển khai gameplay.


## 33. Hai phạm vi hiệu ứng trong suốt qua Inspector (31/10/2026)

**[SỞ THÍCH NGƯỜI DÙNG ĐÃ CHỌN TRONG Ý TƯỞNG ĐANG CÂN NHẮC]** Người dùng chọn **“Hỗ trợ cả hai qua Inspector”** về phạm vi làm trong suốt object/vách đang che Player.

- **Chế độ toàn bộ object:** Khi object thỏa điều kiện trong bán kính và thực sự chắn đường nhìn Camera–Player, làm trong suốt **toàn bộ object hoặc Renderer** của object ấy, kể cả phần kéo dài ngoài vùng tròn.
- **Chế độ chỉ vùng tròn:** Khi object thỏa điều kiện trên, chỉ **phần hình ảnh của object nằm trong vùng tròn quanh Player** được làm trong suốt; phần ngoài vùng tròn giữ độ đục bình thường. Đây là hiệu ứng cục bộ trên hình ảnh, **không** đồng nghĩa ẩn nguyên Renderer.
- Phải cho phép **chuyển giữa hai chế độ bằng Unity Inspector** để so sánh trực tiếp. **Chưa chọn chế độ mặc định** hoặc kỹ thuật shader/material cụ thể.
- Giữ tất cả các luật đã được chọn: object phải **vừa nằm trong vùng ảnh hưởng vừa thực sự chắn đường nhìn Camera–Player**; gần mà không che thì không trong suốt. Kiểm tra một/nhiều tia Camera–Player có thể chọn qua Inspector. Độ trong suốt **cố định hoặc theo khoảng cách** cũng chọn độc lập qua Inspector; bán kính và độ trong suốt có thông số điều chỉnh. Object tham gia mặc định nhưng có quyền opt-out; không thay đổi Collider.
- **[AI ĐỀ XUẤT — CHƯA DUYỆT]** Chế độ chỉ vùng tròn có thể cần shader mask theo vị trí hoặc giải pháp render cục bộ; chỉnh alpha toàn Renderer sẽ không đáp ứng chế độ này nếu tường dài. Đã chọn Screen Space cho vòng tròn hiệu ứng (mục 36); vẫn cần làm rõ đơn vị/khả năng đổi kích thước theo zoom, cách nhận biết Renderer đủ điều kiện và tối ưu hiệu năng.

**[ĐÃ TRẢ LỜI — MỤC 34]** Người dùng chọn hỗ trợ cả hai chế độ trở về độ đục khi vật không còn che Player: ngay lập tức hoặc chuyển mượt, lựa chọn được trong Unity Inspector.

**Trạng thái:** Lựa chọn nằm trong bản thiết kế HouseCell/hiển thị **đang cân nhắc**, không tự triển khai vào Unity hoặc tính vào phạm vi/tiến độ V1.


## 34. Trả độ đục object ngay hoặc chuyển mượt (31/10/2026)

**[SỞ THÍCH ĐÃ XÁC NHẬN TRONG Ý TƯỞNG ĐANG CÂN NHẮC]** Người dùng chọn **“Hỗ trợ cả hai qua Inspector”** cho cách vật thể trở lại trạng thái hiển thị bình thường khi **không còn chắn đường nhìn Camera–Player**.

- **Instant:** vật trở lại độ đục bình thường **ngay lập tức** sau khi không còn thuộc diện cần trong suốt.
- **Smooth:** vật **chuyển dần** từ độ trong suốt hiện tại về độ đục bình thường, với **thông số tốc độ/thời gian điều chỉnh được trong Inspector** để thử nghiệm.
- Có **công tắc chọn hai chế độ trong Unity Inspector**; chưa xác nhận chế độ mặc định hoặc giá trị tốc độ cụ thể. Lựa chọn này chỉ áp dụng cho chiều **khôi phục độ đục khi hết che**; chưa được suy diễn áp dụng tương tự khi vật **bắt đầu che** Player.
- Giữ toàn bộ điều kiện đã chọn: vật chỉ trong suốt nếu **nằm trong bán kính cấu hình VÀ chắn đường nhìn Camera–Player**; object mặc định tham gia nhưng có thể opt-out; chế độ một/nhiều đường kiểm tra, độ trong suốt cố định/theo khoảng cách và toàn object/chỉ vùng tròn đều có các lựa chọn Inspector độc lập.
- **[ĐỀ XUẤT KỸ THUẬT — CHƯA DUYỆT]** Theo dõi mức alpha hiện tại rồi đưa về alpha gốc khi hết che; không đổi Collider hay trạng thái mái nhà. Tình huống Player di chuyển khiến trạng thái che đổi liên tục cần thử độ ổn định và cách hủy/chuyển tiếp hiệu ứng.

**[ĐÃ TRẢ LỜI — MỤC 35]** Hỗ trợ cả hai chế độ khi vật bắt đầu che Player (tức thì hoặc chuyển mượt) trong Inspector; tốc độ chuyển vào trong suốt và tốc độ trở lại độ đục được điều chỉnh độc lập.

**Trạng thái:** Chỉ là lựa chọn thiết kế trong hệ thống xây dựng/hiển thị đang cân nhắc; chưa triển khai Unity, không tự đưa vào phạm vi V1 hay thay đổi tiến độ.


## 35. Chế độ bắt đầu trong suốt và tốc độ hai chiều độc lập (31/10/2026)

**[SỞ THÍCH ĐÃ XÁC NHẬN TRONG Ý TƯỞNG ĐANG CÂN NHẮC]** Người dùng chọn **“Hỗ trợ cả hai qua Inspector, tốc độ xuất hiện và khôi phục độc lập”**.

- **Khi object BẮT ĐẦU che Player:** cho phép chọn **Instant** (chuyển tới mức trong suốt đã cấu hình ngay) hoặc **Smooth** (chuyển dần tới mức đó), bằng Unity Inspector.
- **Khi object KHÔNG CÒN che Player:** giữ lựa chọn mục 34, **Instant** (trả độ đục ngay) hoặc **Smooth** (trả độ đục dần).
- **Thời gian hoặc tốc độ chuyển vào trong suốt và khôi phục độ đục phải có hai thông số điều chỉnh riêng**, để hai chiều có thể nhanh/chậm khác nhau; các giá trị mặc định chưa chốt.
- Chế độ cho mỗi chiều được cấu hình độc lập. Không tự giả định chiều vào và chiều ra luôn giống nhau.
- Giữ các lựa chọn đã ghi ở mục 29–33: kiểm tra vật thực sự chắn đường nhìn Camera–Player và nằm trong bán kính; chọn một/nhiều tia; mức alpha cố định/theo khoảng cách; toàn object/chỉ phần trong vòng tròn; có quyền tắt hiệu ứng trên từng object; mái nhà ẩn toàn bộ khi Player đứng trên HouseCell.

**[GỢI Ý KỸ THUẬT — CHƯA DUYỆT]** Đổi đích alpha và nội suy từ giá trị hiện tại khi trạng thái che thay đổi, tránh bật ngược giật hình; bảo toàn trạng thái gốc Renderer và Collider. Phương pháp shader, hiệu năng, xử lý gián đoạn chưa được chốt.

**[ĐÃ TRẢ LỜI — MỤC 36]** Vòng tròn làm trong suốt được tính theo **Screen Space**, tâm ở vị trí hiển thị Player trên màn hình; không chọn vòng tròn theo tọa độ XZ.

**Trạng thái:** Lựa chọn nằm trong hệ thống HouseCell/hiển thị đang cân nhắc; chưa triển khai Unity, chưa phê duyệt hoặc tính vào tiến độ V1.


## 36. Vùng tròn trong suốt theo Screen Space (31/10/2026)

**[LỰA CHỌN ĐƯỢC XÁC NHẬN TRONG Ý TƯỞNG ĐANG CÂN NHẮC]** Người dùng chọn **“Screen Space — vòng tròn trên màn hình quanh Player”**, thay vì World Space theo tọa độ XZ. Khi hiển thị, tâm vùng tròn theo **vị trí hình ảnh của Player trên màn hình**; vùng làm trong suốt cục bộ có dạng tròn trong không gian màn hình, kể cả camera 2.5D đang nghiêng.

- **Bán kính vùng tròn vẫn chỉnh được qua Inspector**. Cách quy đổi đơn vị theo pixel hoặc độ phân giải chưa được quyết định, nhưng **không có cơ chế zoom camera trong thiết kế hiện tại** (xem mục 37); không thêm hành vi bám theo zoom khi chưa được yêu cầu.
- Vùng tròn Screen Space áp dụng khi chọn chế độ **chỉ trong suốt phần object trong vùng tròn** (mục 33). Chế độ còn lại là làm trong suốt **toàn bộ object/Renderer** khi đủ điều kiện (vẫn được chọn qua Inspector).
- **Độc lập với phát hiện che khuất:** vẫn dùng **đường nhìn Camera–Player** với chế độ một/nhiều tia (mục 31–32), không thay bằng phương pháp screen-overlap. Gần Player về mặt màn hình **không đủ điều kiện nếu không thực sự chặn đường nhìn**.
- Hai chế độ độ trong suốt (cố định/theo khoảng cách), thời gian bật/tắt (Instant/Smooth với tốc độ riêng), object được quyền opt-out và chức năng mái khi Player đứng trên HouseCell vẫn giữ.
- **[ĐỀ XUẤT KỸ THUẬT CHƯA DUYỆT]** Có thể chiếu vị trí Player lên màn hình để định tâm mask theo pixel/screen UV, và giới hạn mask trên vật thực sự được raycast xác nhận che khuất. Không tự chốt shader, phương pháp chiếu điểm Player, lọc đối tượng hoặc giá trị mặc định. Đặc biệt tránh hiểu rằng chỉ cần vật xuất hiện trong vòng tròn thì sẽ tự mờ.

**[ĐÃ ĐƯỢC NGƯỜI DÙNG ĐÍNH CHÍNH — MỤC 37]** Camera hiện không có zoom. Câu hỏi bán kính khi camera zoom bị loại bỏ vì dựa trên giả định sai; giữ giá trị bán kính được chỉnh trong Inspector và chưa áp đặt kiểu tự thay đổi theo zoom.

**Trạng thái:** Sở thích đã xác nhận bên trong thiết kế HouseCell/hiệu ứng hiển thị còn cân nhắc; chưa triển khai Unity, chưa phê duyệt phạm vi V1 hay cập nhật tiến độ.


## 37. Không có zoom camera — đính chính câu hỏi bán kính Screen Space (31/10/2026)

**[NGƯỜI DÙNG ĐÍNH CHÍNH, Ý TƯỞNG HỆ THỐNG VẪN CHƯA CHỐT]** Khi AI hỏi vòng tròn trong suốt phải đổi kích thước thế nào nếu camera zoom, người dùng phản hồi: **“có zoom đâu?”**. Do đó **không có chức năng zoom camera trong cơ chế gameplay/camera hiện tại được người dùng mô tả**. Không giả định Zimbo.exe có zoom hoặc tự đề xuất thêm xử lý bám theo zoom như một yêu cầu đã chốt.

- Giữ lựa chọn Screen Space: tâm vòng tròn theo hình Player trên màn hình, có **bán kính điều chỉnh được trong Inspector**; chỉ các object thực sự chắn đường nhìn Camera–Player mới bị ảnh hưởng.
- Không ép người dùng chọn bán kính cố định theo pixel hay bám tỷ lệ theo Player **trên cơ sở zoom không tồn tại**. Chi tiết thích ứng độ phân giải nếu cần vẫn để mở, nhưng không phải nhiệm vụ phải giải quyết ngay.
- Các tùy chọn trước đó về số tia kiểm tra, alpha, vùng ảnh hưởng, bật/tắt tức thì hoặc chuyển mượt, opt-out object, và ẩn mái nhà theo ô HouseCell đều giữ nguyên.
- **[ĐÃ TRẢ LỜI — MỤC 38]** Người dùng chọn cấu hình ngoại lệ trong suốt bằng checkbox trên từng object hoặc prefab, không chọn lọc Layer làm cơ chế bắt buộc.

**Trạng thái:** Chỉ chỉnh lại tài liệu thiết kế đang cân nhắc; không thay đổi camera, gameplay, code hoặc phạm vi V1.


## 38. Checkbox Allow Transparency cho từng object hoặc prefab (31/10/2026)

**[LỰA CHỌN NGƯỜI DÙNG XÁC NHẬN TRONG Ý TƯỞNG ĐANG CÂN NHẮC]** Người dùng chọn phương án **“Checkbox trên từng object hoặc prefab”** để loại trừ các vật không được làm trong suốt.

- Mỗi object/prefab có một checkbox dạng **Allow Transparency**, **mặc định bật (true)**. Khi tắt, object đó **không tham gia hiệu ứng làm trong suốt**, kể cả khi nằm trong vòng tròn Screen Space và chắn đường nhìn Camera–Player.
- Có thể cấu hình trên **Prefab** và trên **object cụ thể trong Scene**, để chỉ loại trừ những đối tượng cần thiết; không yêu cầu quản lý ngoại lệ bằng Layer/nhóm như lựa chọn người dùng.
- Khi checkbox bật, object vẫn chỉ trong suốt nếu đáp ứng các điều kiện đã chốt trong ý tưởng: **thực sự chắn đường nhìn Camera–Player** và thỏa điều kiện vùng ảnh hưởng. Chỉ ở gần Player không đủ.
- Các chế độ Inspector độc lập trước đó vẫn giữ: một/nhiều đường kiểm tra; alpha cố định/theo khoảng cách; trong suốt toàn object/chỉ vùng tròn Screen Space; Instant/Smooth lúc bắt đầu và khôi phục, với tốc độ từng chiều chỉnh riêng.
- **[GỢI Ý KỸ THUẬT — CHƯA DUYỆT]** Một component/thuộc tính trên Prefab có thể chứa cờ và cho phép object instance ghi đè trong Scene. Chưa chọn cách gắn component lên object lồng nhau, nhiều Renderer hay cách xử lý vật không có component; không tự bắt đầu code.

**[ĐÃ TRẢ LỜI — MỤC 39]** Người dùng chọn **cho phép tháo dỡ HouseCell có điều kiện**: phần nhà sau khi tháo vẫn phải liên thông qua cạnh và còn ít nhất một cửa chính.

**Trạng thái:** Ý tưởng về HouseCell và hiệu ứng hiển thị vẫn **đang cân nhắc**, chưa quyết định đưa vào V1 và chưa triển khai trong Unity.


## 39. Tháo dỡ HouseCell có điều kiện (31/10/2026)

**[LƯU Ý PHẠM VI §88]:** Trên bản đồ được phép tồn tại **nhiều cụm HouseCell tách rời ngay từ lúc xây**; các câu lịch sử dưới đây về **giữ liên thông khi THÁO DỠ** không có nghĩa mọi HouseCell trên bản đồ phải kết thành một cụm. Vẫn bảo toàn quy tắc tháo không làm **cụm/cấu trúc chịu tác động** bị tách sai điều kiện và phải giữ cửa chính hợp lệ theo thiết kế trước; các chi tiết tương tác giữa nhiều cụm và yêu cầu cửa mỗi cụm chưa tự chốt bổ sung. Không xóa yêu cầu kiểm tra tháo dỡ hợp lệ.

**[SỞ THÍCH ĐƯỢC NGƯỜI DÙNG XÁC NHẬN TRONG Ý TƯỞNG XÂY NHÀ ĐANG CÂN NHẮC]** Người dùng chọn: **“Cho phép tháo dỡ nếu nhà vẫn liên thông và còn cửa chính.”**

- Người chơi **được phép tháo dỡ một HouseCell đã xây** để thu nhỏ hoặc điều chỉnh hình dạng căn nhà.
- **Nếu còn HouseCell sau khi tháo**, thao tác chỉ hợp lệ nếu **tất cả HouseCell còn lại của căn nhà vẫn liên thông theo 4 hướng qua cạnh**. Không chấp nhận các mảng nhà chỉ tiếp xúc chéo; không được tháo ô làm căn nhà tách thành hai hoặc nhiều nhóm HouseCell rời nhau.
- **Nếu sau khi tháo vẫn còn HouseCell**, căn nhà phải **vẫn có ít nhất một cửa chính hợp lệ**. **Ngoại lệ tại mục 45:** nếu xóa HouseCell cuối cùng, **cả căn nhà chấm dứt tồn tại** nên không yêu cầu giữ cửa chính. Nếu ô bị tháo chứa hoặc ảnh hưởng cửa chính, cách giữ/chuyển cửa hoặc từ chối thao tác phải bảo đảm quy tắc trên; **quy tắc tự chuyển cửa sang ô HouseCell kế bên đã được làm rõ tại mục 42; hướng cửa và ưu tiên khi có nhiều ô kế bên vẫn chưa chốt**, không mặc định đồng nhất với quy tắc dời cửa khi MỞ RỘNG.
- Các quy tắc hiện có về hiển thị vách tiếp giáp, biên mái và hình dạng HouseCell cần được cập nhật tương ứng sau khi thao tác tháo hợp lệ. **[GỢI Ý KỸ THUẬT — CHƯA DUYỆT]** House Manager có thể mô phỏng đồ thị các ô còn lại trước khi cho phép xóa và làm mới vách/mái; chưa xác nhận code hoặc UI.
- **[CHƯA CHỐT]** Số lượng HouseCell tối thiểu, tài nguyên hoàn lại, thời gian tháo dỡ, trường hợp vị trí và cách rơi vật ngoài túi khi quá sức chứa (mục 41), người chơi/vật đặc biệt đứng trong ô, cửa phụ, phần mái/vách đặc biệt và thông báo khi tháo thất bại. Quy tắc vật đặt trong ô được làm rõ tại mục 40.

**[ĐÃ ĐƯỢC LÀM RÕ — MỤC 40]** Người dùng chọn nhãn “Bắt buộc dọn đồ trước” nhưng ghi chú quy định cụ thể rằng vật **chỉ đặt được trong nhà** tự về túi Player, còn vật **đặt được cả trong và ngoài nhà** giữ nguyên tại chỗ. Ghi chú chi tiết được ưu tiên; không diễn giải thành bắt buộc dọn thủ công tất cả đồ.

**Trạng thái:** Chỉ là lựa chọn trong hệ thống HouseCell **đang cân nhắc**; không phê duyệt hệ thống xây nhà cho V1, không đổi gameplay, roadmap hay nhánh `main`.


## 40. Xử lý vật dụng theo phạm vi được phép đặt khi tháo HouseCell (31/10/2026)

**[SỞ THÍCH ĐÃ ĐƯỢC NGƯỜI DÙNG LÀM RÕ TRONG Ý TƯỞNG XÂY NHÀ ĐANG CÂN NHẮC]** Trả lời qua lựa chọn **“Bắt buộc dọn đồ trước”**, nhưng người dùng nêu quy tắc cụ thể bằng ghi chú; **ghi chú được ưu tiên** để tránh hiểu nhầm rằng mọi vật phải được dọn thủ công trước khi tháo.

- Khi HouseCell bị tháo và bên trong có vật **chỉ được phép đặt TRONG NHÀ**, vật đó **tự động được thu hồi về túi đồ của Player**, vì sau khi tháo ô thì vị trí đó trở thành ngoài nhà, không hợp lệ cho loại vật này.
- Vật **được phép đặt CẢ TRONG NHÀ LẪN NGOÀI NHÀ** thì **giữ nguyên tại vị trí trong thế giới**, không tự chuyển vào túi đồ; nó tiếp tục tồn tại sau khi ô nhà bị tháo.
- **Không áp quy tắc “phải dọn hết tất cả đồ bằng tay trước khi tháo”** cho hai loại vừa nêu. Với các loại khác hoặc trường hợp không xử lý được việc thu hồi, người dùng **chưa chốt** cách ứng xử.
- Vẫn phải đáp ứng hai điều kiện tháo dỡ HouseCell đã xác nhận ở mục 39: **các HouseCell còn lại liên thông qua cạnh theo 4 hướng** và **ngôi nhà vẫn còn ít nhất một cửa chính hợp lệ**. Không tháo dỡ nếu vi phạm hai điều kiện đó.
- **[CHƯA CHỐT]** Hệ thống túi đồ có giới hạn cụ thể ra sao; **đã chọn ở mục 41: nếu túi không đủ chỗ, phần vật IndoorOnly không chứa được sẽ rơi ra đất**. Vẫn chưa chốt tọa độ xuất hiện, xử lý chỗ rơi bị chắn; xử lý vật gắn vào tường/mái bị tháo; vật được phép chỉ đặt ngoài nhà; quyền sở hữu/vị trí túi Player trong trường hợp nhiều Player.
- **[GỢI Ý KỸ THUẬT — CHƯA DUYỆT]** Mỗi vật đặt có thể có thông tin vùng đặt hợp lệ (IndoorOnly / OutdoorOnly / Both). Trước khi xóa ô, kiểm tra kết nối nhà, cửa chính, phân loại vật; thu hồi IndoorOnly bằng giao dịch an toàn và giữ nguyên Both. Chưa phê duyệt code hay kiến trúc Inventory.

**[ĐÃ TRẢ LỜI — MỤC 41]** Nếu túi Player không đủ chỗ, **phần vật IndoorOnly vượt sức chứa sẽ rơi ra đất**; không chặn tháo HouseCell chỉ vì túi đầy.

**Trạng thái:** Quy tắc được ghi nhận trong hệ thống HouseCell **đang cân nhắc**, chưa phê duyệt triển khai Unity, chưa xác nhận vào V1 hoặc thay đổi nhánh `main`.


## 41. Xử lý vật IndoorOnly vượt sức chứa khi tháo HouseCell (31/10/2026)

**[LỰA CHỌN ĐÃ XÁC NHẬN TRONG Ý TƯỞNG XÂY NHÀ ĐANG CÂN NHẮC]** Người dùng chọn **“Vật vượt sức chứa rơi ra đất”** trong trường hợp túi Player không đủ chỗ nhận vật **chỉ được đặt trong nhà (IndoorOnly)** khi tháo một HouseCell.

- Khi HouseCell được tháo hợp lệ, vật IndoorOnly được **tự động thu hồi vào túi của Player trong phạm vi sức chứa còn lại**.
- **Phần vật IndoorOnly không thể chứa trong túi sẽ rơi ra đất trong thế giới**, không mất đi và **không tự ngăn thao tác tháo HouseCell chỉ vì túi đầy**. Vật rơi là vật có thể thu nhặt về sau, **không có nghĩa vật IndoorOnly được đặt hợp lệ ngoài nhà**. Cơ chế tạo vật phẩm rơi chính xác chưa được duyệt.
- Vật **được phép đặt cả trong nhà và ngoài nhà (Both)** vẫn **giữ nguyên vị trí** khi tháo HouseCell, theo mục 40; không chuyển vào túi và không biến thành vật rơi chỉ vì ô nhà biến mất.
- Hai điều kiện tháo dỡ đã xác nhận vẫn ưu tiên: **các HouseCell còn lại liên thông qua cạnh ở 4 hướng** và **nhà vẫn còn ít nhất một cửa chính hợp lệ** (mục 39). Không lách các điều kiện này bằng quy tắc rơi đồ.
- **[ĐÃ TRẢ LỜI — MỤC 54]** Vật rơi do tràn túi trong thao tác HouseCell phải xuất hiện ở **điểm trống hợp lệ gần HouseCell vừa tác động**. **[CHƯA CHỐT]** Bán kính tìm, xử lý khi không có điểm hợp lệ gần đó, vật rơi chồng lấp, địa hình/vật cản cụ thể, quy tắc xếp chồng, thời gian tồn tại và chi tiết hệ thống túi đồ; không giả định đã triển khai inventory/drop.
- **[GỢI Ý KỸ THUẬT — CHƯA DUYỆT]** Tính trước lượng vật IndoorOnly và chỗ còn lại trong inventory, trả vật có chỗ vào túi và đưa phần còn lại vào hệ thống vật phẩm rơi; cần tránh thất lạc/nhân đôi trong quá trình tháo. Không tự thêm mã nguồn.

**[ĐÃ TRẢ LỜI — MỤC 42–43]** Khi tháo HouseCell mang cửa chính, hệ thống tự chuyển cửa sang **HouseCell kế bên**, ưu tiên vách ngoài giữ nguyên hướng cũ; nếu không có thì được đổi hướng sang vách ngoài hợp lệ. Nếu không có vị trí hợp lệ ở các ô kế bên thì chặn tháo.

**Trạng thái:** Chỉ ghi nhận sở thích bên trong thiết kế HouseCell đang cân nhắc, **chưa duyệt cho V1, chưa triển khai Unity và chưa sửa nhánh `main`**.


## 42. Dời cửa chính sang HouseCell kế bên khi tháo (31/10/2026)

**[LỰA CHỌN NGƯỜI DÙNG XÁC NHẬN TRONG Ý TƯỞNG XÂY NHÀ ĐANG CÂN NHẮC]** Khi tháo HouseCell chứa cửa chính, người dùng chọn **tự động chuyển cửa chính sang vách ngoài hợp lệ**, **nếu không thể thì chặn tháo**. Ghi chú làm rõ cụ thể: **“cửa sẽ di chuyển về ô kế đó”**.

- **Đích di chuyển:** một **HouseCell kế bên** ô bị tháo, hiểu là ô còn lại tiếp giáp **qua cạnh theo 4 hướng**, không phải ô chéo hoặc một ô bất kỳ ở xa.
- Cửa được gắn vào **vách ngoài hợp lệ của ô HouseCell kế bên**; bảo đảm sau khi tháo nhà vẫn có **ít nhất một cửa chính hợp lệ**.
- Nếu **không có ô HouseCell kề cạnh còn lại với vị trí vách ngoài hợp lệ để chuyển cửa**, **không cho tháo** ô mang cửa chính; không tự chuyển cửa sang một ô xa để lách điều kiện.
- Quy tắc tháo dỡ chung vẫn giữ: **toàn bộ ô nhà còn lại liên thông qua cạnh** (mục 39); kiểm tra cả tính hợp lệ của cửa trước khi xác nhận tháo. Các vật dụng trong ô được xử lý theo mục 40–41.
- Quy tắc **giữ nguyên hàng/hướng cửa khi MỞ RỘNG nhà** đã được ghi trong các mục trước. **Chưa tự suy ra cùng giới hạn đó cho THÁO DỠ** nếu nó mâu thuẫn với việc dời cửa sang ô kế bên.
- **[ĐÃ CHỐT TRONG Ý TƯỞNG — MỤC 43]** Ưu tiên cửa giữ hướng cũ; nếu không có vị trí hợp lệ giữ hướng thì cho phép đổi hướng. **[CHƯA CHỐT]** Khi nhiều ô kề cạnh hoặc nhiều vách ngoài đều hợp lệ ở cùng mức ưu tiên: chọn ô/vách nào; cách xử lý vật cản tại cửa.
- **[ĐỀ XUẤT KỸ THUẬT, CHƯA DUYỆT]** Trước khi tháo, kiểm tra các HouseCell còn lại và tìm vách ngoài hợp lệ trong các ô kề cạnh; chỉ thực hiện thao tác tháo và chuyển cửa cùng nhau sau khi cả hai đều hợp lệ, tránh tình trạng mất cửa. Không triển khai code tại thời điểm này.

**[ĐÃ TRẢ LỜI — MỤC 43]** Ưu tiên giữ nguyên hướng cửa khi chuyển sang HouseCell kế bên; nếu không có vách ngoài phù hợp với hướng cũ, cho phép đổi hướng. Nếu không có vị trí hợp lệ thì chặn tháo.

**Trạng thái:** Lựa chọn thiết kế trong hệ thống HouseCell đang cân nhắc; **không phê duyệt cho V1, không thay đổi Unity/gameplay hoặc nhánh `main`**.


## 43. Ưu tiên giữ hướng cửa khi tự dời sau tháo HouseCell (31/10/2026)

**[LỰA CHỌN ĐÃ ĐƯỢC NGƯỜI DÙNG XÁC NHẬN TRONG Ý TƯỞNG XÂY NHÀ ĐANG CÂN NHẮC]** Người dùng chọn **“Ưu tiên giữ hướng, nếu không có thì cho đổi hướng”** khi cửa chính tự chuyển từ HouseCell bị tháo sang ô kế bên.

- **Bước ưu tiên 1 — giữ hướng cửa cũ:** Xét các HouseCell **kề cạnh 4 hướng** với ô sắp tháo mà vẫn tồn tại; ưu tiên đặt cửa trên **vách ngoài hợp lệ có cùng hướng** như cửa trước khi tháo.
- **Bước ưu tiên 2 — cho phép đổi hướng:** Chỉ khi **không tìm được vị trí hợp lệ giữ hướng cũ** trong các HouseCell kế bên, hệ thống mới được chọn một **vách ngoài hợp lệ ở hướng khác** thuộc các ô kế bên.
- **Không có vị trí hợp lệ:** **Chặn thao tác tháo**, không dịch cửa tới HouseCell ở xa và không để căn nhà mất cửa chính cuối cùng.
- Giữ nguyên quy tắc tháo dỡ ở mục 39 và 42: các HouseCell còn lại **liên thông qua cạnh** và **còn ít nhất một cửa chính hợp lệ**. Đây là quy tắc cho **THÁO DỠ**; không thay đổi quy tắc dời cửa theo hàng/hướng khi **MỞ RỘNG** đã nêu trước đó.
- **[ĐÃ ĐƯỢC TRẢ LỜI — MỤC 44]** Nếu nhiều ô/vách ngoài hợp lệ cùng mức ưu tiên, **hệ thống tự chọn bằng một thứ tự cố định**; không yêu cầu Player quyết định từng lần. **[CHƯA CHỐT]** Thứ tự chi tiết dùng để phá hòa, ưu tiên xoay trái/phải, vật cản trước cửa, animation, xử lý nhiều cửa.
- **[GỢI Ý KỸ THUẬT — CHƯA DUYỆT]** Có thể kiểm tra tất cả vị trí kề cạnh hợp lệ theo hai lượt, lượt đầu giữ hướng cũ và lượt sau cho các hướng khác; xác nhận kết quả cùng với kiểm tra liên thông trước khi thực sự xóa ô hoặc thay prefab cửa. Không triển khai code.

**[ĐÃ TRẢ LỜI — MỤC 44]** Khi nhiều vị trí đặt cửa chính đều hợp lệ cùng mức ưu tiên, hệ thống tự chọn theo thứ tự ưu tiên cố định. Chưa chọn chính xác thứ tự các ô/hướng.

**Trạng thái:** Ghi nhận sở thích bên trong thiết kế xây nhà còn **đang cân nhắc**, không xác nhận hệ thống này thuộc V1, đã được triển khai trong Unity, hay thay đổi roadmap/nhánh `main`.


## 44. Tự chọn vị trí dời cửa theo thứ tự ưu tiên cố định (31/10/2026)

**[SỞ THÍCH NGƯỜI DÙNG ĐÃ XÁC NHẬN TRONG Ý TƯỞNG HOUSECELL ĐANG CÂN NHẮC]** Người dùng chọn **“Hệ thống tự chọn theo thứ tự ưu tiên cố định”** khi có nhiều vị trí cửa chính hợp lệ ngang nhau sau thao tác tháo HouseCell.

- **Tự động hoàn toàn trong trường hợp trùng mức ưu tiên:** Khi nhiều ô HouseCell tiếp giáp qua cạnh và vách ngoài hợp lệ ở cùng mức ưu tiên, hệ thống chọn một vị trí theo **quy tắc nhất quán/cố định**; không buộc Player phải chọn thủ công.
- **Thứ bậc đã xác nhận vẫn áp dụng trước:** (1) tìm vách ngoài hợp lệ trên HouseCell kế bên **giữ hướng cửa cũ**; (2) chỉ khi không có vị trí giữ hướng thì **cho phép đổi hướng**; (3) nếu không có vị trí hợp lệ tại ô kế bên thì **chặn tháo**, không chuyển cửa sang ô xa.
- **[CHƯA CHỐT] Thứ tự cố định CỤ THỂ** để chọn giữa các ô/vách **cùng mức ưu tiên** (ví dụ thứ tự hướng trên/phải/dưới/trái, vị trí gần cửa cũ, tọa độ ô); người dùng chỉ xác nhận **phải có quy tắc cố định**, không chọn một thứ tự hay thuật toán nhất định. Không tự coi thứ tự ví dụ là quy tắc đã phê duyệt.
- Sau khi tháo, các HouseCell còn lại phải **liên thông qua cạnh** và nhà phải **còn cửa chính hợp lệ**. Trạng thái mở rộng nhà, vách/mái và vật dụng theo các mục trước không đổi.
- **[GỢI Ý KỸ THUẬT — CHƯA DUYỆT]** Thu thập các ứng viên hợp lệ, phân nhóm theo ưu tiên giữ/đổi hướng rồi dùng khóa sắp xếp ổn định để chọn một ứng viên duy nhất; chưa ấn định khóa sắp xếp hoặc code cụ thể.

**[ĐÃ TRẢ LỜI — MỤC 45]** Người chơi được phép tháo **HouseCell cuối cùng bằng thao tác tháo ô thông thường**; thao tác này xóa toàn bộ căn nhà, không cần lệnh phá nhà riêng. Điều kiện duy trì cửa chính và liên thông chỉ áp dụng khi sau tháo **vẫn còn ô nhà**.

**Trạng thái:** Chỉ là lựa chọn trong thiết kế HouseCell **đang cân nhắc**; chưa duyệt tính năng xây nhà cho V1, chưa triển khai Unity và chưa sửa nhánh `main`.


## 45. Cho phép tháo HouseCell cuối cùng để xóa toàn bộ nhà (31/10/2026)

**[LỰA CHỌN NGƯỜI DÙNG XÁC NHẬN TRONG Ý TƯỞNG HOUSECELL ĐANG CÂN NHẮC]** Người dùng chọn **“Cho phép tháo HouseCell cuối cùng để phá cả nhà”**.

- Người chơi có thể sử dụng **thao tác tháo HouseCell thông thường** để tháo **ô cuối cùng** của một căn nhà. Khi ô cuối cùng bị tháo, **toàn bộ căn nhà bị xóa**, không cần một lệnh hay chế độ **phá toàn bộ nhà** riêng.
- **Ngoại lệ rõ ràng cho quy tắc duy trì cửa chính:** Các điều kiện ở mục 39, 42–44 (nhà vẫn liên thông, còn cửa chính, chuyển cửa sang ô kế bên) áp dụng **khi sau khi tháo vẫn còn ít nhất một HouseCell**. Nếu không còn HouseCell nào thì **không còn nhà để giữ cửa**, và **không yêu cầu dời cửa chính**; cửa chính của căn nhà đó bị xóa cùng ngôi nhà.
- Tháo một ô khi **vẫn còn các HouseCell khác** tiếp tục phải thỏa điều kiện: ô còn lại liên thông **qua cạnh theo bốn hướng**, có **ít nhất một cửa chính hợp lệ**, và nếu ô bị tháo đang mang cửa chính thì dời cửa sang ô kề bên theo ưu tiên đã chọn (mục 42–44).
- **Đồ vật được xử lý theo quy tắc đã ghi ở mục 40–41:** IndoorOnly tự chuyển vào túi Player trong sức chứa, phần vượt sức chứa thành vật phẩm rơi; vật được phép đặt cả trong nhà và ngoài nhà tiếp tục giữ vị trí trong thế giới. Không tự cho rằng tất cả vật dụng biến mất cùng căn nhà.
- **[ĐÃ TRẢ LỜI — MỤC 46]** Tháo HouseCell cuối cùng **không cần hộp thoại xác nhận**, thực hiện trực tiếp khi lệnh tháo hợp lệ. **[CHƯA CHỐT]** Tài nguyên được hoàn trả; cách xóa thông tin House Manager/save data và xử lý object gắn trên tường/mái. Không tự triển khai cơ chế phá cả nhà riêng.
- **[GỢI Ý KỸ THUẬT — CHƯA DUYỆT]** Kiểm tra số ô còn lại sau hành động: nếu bằng 0 thì xử lý xóa căn nhà hoàn toàn; nếu lớn hơn 0 thì áp dụng kiểm tra liên thông/cửa và các quy tắc dời cửa đã xác nhận. Việc thực thi Unity vẫn chưa được duyệt.

**[ĐÃ TRẢ LỜI — MỤC 46]** Không cần hiện hộp thoại xác nhận khi tháo HouseCell cuối cùng: thao tác hợp lệ sẽ phá cả căn nhà ngay, theo cùng lệnh tháo ô.

**Trạng thái:** Ghi nhận lựa chọn trong ý tưởng HouseCell **đang cân nhắc**; chưa phê duyệt hệ thống xây dựng cho V1, không sửa gameplay, roadmap hay `main`.


## 46. Không yêu cầu xác nhận khi tháo HouseCell cuối cùng (31/10/2026)

**[LỰA CHỌN ĐÃ ĐƯỢC NGƯỜI DÙNG XÁC NHẬN TRONG Ý TƯỞNG HOUSECELL ĐANG CÂN NHẮC]** Người dùng chọn **“Không cần xác nhận”** trước khi tháo HouseCell cuối cùng.

- Khi căn nhà chỉ còn **một HouseCell**, người chơi dùng **thao tác tháo HouseCell thông thường**. Nếu thao tác hợp lệ, ô cuối cùng và **toàn bộ căn nhà** bị xóa ngay **không cần hộp thoại xác nhận hoặc bước xác nhận riêng**.
- Đây **không phải lệnh phá cả nhà độc lập**. Khi nhà không còn HouseCell, không cần giữ cửa chính hay dời cửa sang ô kề bên. Nếu sau thao tác vẫn còn ít nhất một HouseCell, áp dụng đầy đủ quy tắc liên thông, giữ cửa chính và di chuyển cửa tại các mục 39, 42–44.
- **Đồ vật không tự biến mất:** vật IndoorOnly thu hồi về túi trong sức chứa, phần vượt sức chứa trở thành vật phẩm rơi; vật đặt được cả trong nhà và ngoài nhà giữ nguyên vị trí (mục 40–41). Không tự suy diễn có xác nhận bổ sung cho các vật dụng.
- **[ĐÃ TRẢ LỜI — MỤC 47]** Khi vật đang gắn trên vách/mái bị xóa do tháo HouseCell, vật tự về túi Player, phần vượt sức chứa trở thành vật phẩm rơi. **[CHƯA CHỐT]** Tỷ lệ hoàn trả vật liệu (mục 49), vị trí vật phẩm rơi, kỹ thuật lưu/xóa dữ liệu căn nhà. Không tự đưa cảnh báo trước khi tháo ô cuối cùng dưới một tên gọi khác.

**[ĐÃ TRẢ LỜI — MỤC 47]** Vật gắn trên vách hoặc mái bị mất do tháo HouseCell được tự thu hồi vào túi Player; nếu không đủ sức chứa thì phần vượt sức chứa rơi ra đất. Câu hỏi khi mở rộng làm ẩn vách chung vẫn chưa chốt.

**Trạng thái:** Chỉ ghi nhận lựa chọn trong hệ thống HouseCell **đang cân nhắc**; chưa phê duyệt cho V1, chưa triển khai Unity, không sửa gameplay, roadmap hoặc nhánh `main`.


## 47. Thu hồi vật gắn trên vách/mái khi tháo HouseCell (31/10/2026)

**[LỰA CHỌN ĐÃ ĐƯỢC NGƯỜI DÙNG XÁC NHẬN TRONG Ý TƯỞNG HOUSECELL ĐANG CÂN NHẮC]** Người dùng chọn **“Tự thu hồi vào túi, phần vượt sức chứa rơi ra đất”** cho vật dụng đang **gắn trên vách hoặc mái** bị mất khi tháo một HouseCell.

- Khi thao tác **tháo HouseCell hợp lệ** khiến vách/mái đang giữ vật dụng bị xóa, **tự động thu hồi vật gắn đó vào túi đồ Player** trong phạm vi sức chứa còn lại; **phần không chứa được rơi ra đất thành vật phẩm có thể nhặt lại**, không tự xóa vật và không chặn tháo chỉ vì túi đầy.
- Quy tắc thu hồi này áp dụng do **điểm gắn của vật bị xóa**; vì vậy **không để một vật tiếp tục treo tại vị trí không còn vách/mái**. Đây là trường hợp riêng, **kể cả vật loại Both** (được đặt cả trong và ngoài nhà) cũng cần thu hồi nếu nó mất điểm gắn. Điều này **không thay đổi** quy tắc mục 40: vật Both **đứng độc lập, không mất điểm gắn**, vẫn giữ nguyên vị trí trong thế giới khi tháo ô.
- Việc thu hồi vật gắn **không yêu cầu người chơi tháo vật thủ công trước** khi tháo HouseCell. Điều kiện tháo chung (liên thông, cửa chính nếu còn HouseCell, ngoại lệ phá nhà khi xóa ô cuối) vẫn áp dụng như mục 39 và 45–46.
- **[ĐÃ TRẢ LỜI — MỤC 48]** Khi **MỞ RỘNG** tạo vách chung bị ẩn, vật gắn trên vách đó cũng **tự về túi Player, phần vượt sức chứa rơi ra đất** (đây là quyết định riêng, không chỉ suy ra từ trường hợp THÁO). **[CHƯA CHỐT]** Vị trí vật phẩm rơi, trình tự xử lý khi nhiều vật gắn, chủ sở hữu multiplayer và cách biểu diễn inventory/drop.
- **[GỢI Ý KỸ THUẬT — CHƯA DUYỆT]** Trước khi tháo, thu thập danh sách vật gắn vào các module vách/mái sẽ biến mất; đưa vật vào inventory nếu đủ chỗ, phần còn lại vào hệ thống vật phẩm rơi; chỉ sau đó mới hủy module để tránh mất tham chiếu. Không coi đây là phê duyệt code Unity.

**[ĐÃ TRẢ LỜI — MỤC 48]** Khi mở rộng làm vách chung bị ẩn, vật gắn tự thu hồi vào túi Player, phần vượt sức chứa rơi ra đất; không cần tháo thủ công trước.

**Trạng thái:** Ghi nhận sở thích trong **ý tưởng xây nhà đang cân nhắc**, không xác nhận thuộc V1, đã được triển khai Unity, hoặc thay đổi gameplay/`main`.


## 48. Thu hồi vật gắn trên vách chung bị ẩn khi mở rộng HouseCell (31/10/2026)

**[BỔ SUNG §103 — KHÔNG HỎI LẶP QUY TẮC NÀY]:** User nhắc **“cái này m từng hỏi r mà”** và xác nhận **TỰ THU HỒI ĐỒ GẮN VÁCH** cả khi Player **CHỦ ĐỘNG THAY prefab vách ngoài**, không chỉ vách chung bị ẩn lúc mở rộng (§48) hoặc vách/mái mất khi tháo HouseCell (§47). **Đồ vật gắn vách cũ mất điểm gắn tự về Inventory, tràn rơi đất**, không buộc tháo trước; prefab vách kín cũ được thu hồi riêng theo §102. Chi tiết tại §103. Không cần đặt lại câu hỏi thu hồi đồ gắn vách cho từng kiểu thay vách tương tự.
**[LỰA CHỌN NGƯỜI DÙNG ĐÃ XÁC NHẬN TRONG Ý TƯỞNG HOUSECELL ĐANG CÂN NHẮC]** Người dùng chọn **“Tự thu hồi vào túi, phần vượt sức chứa rơi ra đất”** cho các vật gắn trên **vách chung bị ẩn khi MỞ RỘNG nhà**.

- Khi Player mở rộng nhà bằng HouseCell mới và vách giữa ô mới với ô hiện có trở thành **vách chung cần ẩn** (bao gồm phần hiển thị và va chạm của vách theo quy tắc đã ghi), vật đang **gắn vào vách chung sắp bị ẩn** được **tự thu hồi vào túi của Player** trong phạm vi sức chứa còn lại.
- **Phần vật không đủ chỗ trong túi tự trở thành vật phẩm rơi ra đất** để người chơi nhặt sau. Không bắt buộc gỡ vật thủ công trước khi mở rộng, cũng không chặn thao tác chỉ vì túi đầy. Không để vật gắn treo lơ lửng ở vị trí vách đã bị ẩn.
- Quy tắc này áp dụng **theo việc vật mất điểm gắn do vách chung bị ẩn**, không phân biệt đó là vật IndoorOnly hay vật đặt được cả trong nhà và ngoài nhà (Both). Vật **đứng độc lập, không gắn vào vách bị ẩn** không bị thu hồi chỉ vì có HouseCell mới được thêm.
- **Phân biệt với §47:** Người dùng đã chọn cùng cách thu hồi cho **hai tình huống độc lập**: (1) **THÁO HouseCell** làm biến mất vách/mái đang có vật gắn (§47), và (2) **MỞ RỘNG HouseCell** làm vách chung đang có vật gắn bị ẩn (§48). Không coi “vách ẩn” tương đương “vách bị phá” về mặt mô hình, chỉ chung quy tắc đối với vật mất điểm gắn.
- **Điều kiện tiên quyết:** Việc mở rộng HouseCell vẫn phải hợp lệ theo các quy tắc đã xác nhận (kề cạnh, tránh vật cản, cập nhật vách và cửa chính). **Không tự thu hồi vật và không thay đổi vách nếu thao tác mở rộng bị từ chối**.
- **[CHƯA CHỐT]** Vị trí chính xác của vật rơi, giới hạn số lượng vật phẩm rơi, trình tự xử lý khi nhiều vách chung cùng bị ẩn, xử lý các vật chỉ che một phần vách hoặc các phần gắn phức tạp. Không tự giả định có inventory/drop đã triển khai.
- **[GỢI Ý KỸ THUẬT — CHƯA DUYỆT]** Chỉ sau khi kiểm tra mở rộng hợp lệ, xác định mọi vách sắp ẩn và vật gắn; xử lý thu hồi/rơi đồ trước khi vô hiệu vách để tránh mất tham chiếu hoặc mất vật. Không thêm code tại giai đoạn thiết kế này.

**[ĐÃ TRẢ LỜI — MỤC 49]** Tháo HouseCell hoàn lại **một phần vật liệu xây dựng**, chưa xác định tỷ lệ. Quy tắc cũng áp dụng khi xóa ô cuối cùng để phá toàn bộ nhà; chưa chốt vật liệu được chuyển vào túi hay rơi khi đầy.

**Trạng thái:** Quy tắc nằm trong **ý tưởng HouseCell đang cân nhắc**, không phê duyệt xây nhà cho V1, không triển khai Unity và không chỉnh nhánh `main` hoặc roadmap.


## 49. Hoàn lại một phần vật liệu khi tháo HouseCell (31/10/2026)

**[LỰA CHỌN NGƯỜI DÙNG ĐÃ XÁC NHẬN TRONG Ý TƯỞNG HOUSECELL ĐANG CÂN NHẮC]** Người dùng chọn **“Hoàn trả một phần vật liệu, tỷ lệ chưa chốt”** khi tháo HouseCell.

- Khi một HouseCell xây dựng trước đó được **tháo hợp lệ**, người chơi nhận lại **một phần những vật liệu xây dựng đã sử dụng** cho HouseCell bị tháo; không mặc định hoàn 100% và cũng không mất toàn bộ. **Tỷ lệ hoàn trả cụ thể chưa được quyết định**, không tự điền số phần trăm hay làm tròn.
- **Trường hợp HouseCell cuối cùng:** Vì câu hỏi trước đó đã nói cùng quy tắc áp dụng khi xóa ô cuối, trừ khi người dùng ghi chú ngoại lệ (lượt này không có ngoại lệ), **tháo ô cuối cùng để phá cả nhà cũng hoàn một phần vật liệu của ô cuối**. Giữ nguyên việc **không cần xác nhận** khi tháo ô cuối (mục 45–46).
- Việc hoàn vật liệu xây dựng là **một luồng khác** với tự thu hồi đồ nội thất/đồ gắn trên vách hoặc mái (mục 40–41, 47–48): không coi vật liệu hoàn trả là vật dụng trang trí đã đặt và không tự suy ra cách xử lý tràn túi của đồ đạc áp dụng luôn cho vật liệu hoàn trả.
- Điều kiện tháo dỡ vẫn giữ: nếu còn ô nhà phải liên thông qua cạnh và có cửa chính hợp lệ; nếu ô cuối cùng bị xóa thì căn nhà biến mất. **Không hoàn vật liệu khi thao tác tháo bị từ chối**.
- **[ĐÃ TRẢ LỜI — MỤC 50]** Dùng **một tỷ lệ hoàn trả có thể điều chỉnh chung cho mọi HouseCell**, không tách tỷ lệ theo vật liệu hoặc từng prefab/loại ô trong quy tắc hiện tại. **[CHƯA CHỐT]** Giá trị phần trăm chung, nguyên tắc làm tròn cho vật liệu dạng số lượng, vật liệu nào được tính, cách trả vào túi nếu đầy và nhà xây sẵn không do Player chế tạo.
- **[GỢI Ý KỸ THUẬT — CHƯA DUYỆT]** Lưu chi phí xây dựng của ô để tính phần hoàn lại sau khi kiểm tra tháo hợp lệ. Chưa chọn công thức, inventory API, UI hay triển khai Unity.

**[ĐÃ TRẢ LỜI — MỤC 50]** Một tỷ lệ hoàn trả chung có thể điều chỉnh cho mọi HouseCell; giá trị phần trăm cụ thể chưa được chọn.

**Trạng thái:** Quy tắc là lựa chọn trong **ý tưởng HouseCell đang cân nhắc**, chưa phê duyệt tính năng cho V1, chưa triển khai Unity và không sửa `main`, code hoặc roadmap.


## 50. Một tỷ lệ hoàn vật liệu chung cho mọi HouseCell (31/10/2026)

**[LỰA CHỌN NGƯỜI DÙNG ĐÃ XÁC NHẬN TRONG Ý TƯỞNG HOUSECELL ĐANG CÂN NHẮC]** Người dùng chọn **“Một tỷ lệ chung cho mọi HouseCell”** để tính phần vật liệu xây dựng hoàn lại khi tháo HouseCell.

- Dùng **một tỷ lệ phần trăm hoàn trả chung cho mọi HouseCell**, không áp dụng tỷ lệ khác nhau theo từng loại vật liệu hoặc từng HouseCell/Prefab trong thiết kế hiện tại. Tỷ lệ này **có thể điều chỉnh** phục vụ cân bằng game theo mô tả phương án đã chọn.
- Quy tắc hoàn **một phần** đã xác nhận ở mục 49 vẫn giữ: tháo HouseCell hợp lệ sẽ nhận lại một phần vật liệu từng dùng để xây ô đó, kể cả **HouseCell cuối cùng** khi phá toàn bộ nhà.
- **[ĐÃ TRẢ LỜI — MỤC 51–52]** Giá trị **mặc định 50%** cho tỷ lệ chung có thể điều chỉnh; lượng vật liệu đếm theo đơn vị được **làm tròn xuống** khi hoàn trả. **[CHƯA CHỐT]** Nơi lưu/cấu hình tỷ lệ chung (Inspector hay data cấu hình), xử lý khi túi không đủ chỗ nhận vật liệu hoàn trả, và xử lý nhà xây sẵn không có chi phí Player đã thanh toán.
- Không tự sinh tỷ lệ riêng hay Inspector override từng prefab. **Người dùng đã xác nhận mức mặc định 50% tại mục 51**, nhưng vẫn có thể thay đổi mức chung về sau. Vật liệu hoàn trả cần được phân biệt với vật dụng IndoorOnly hoặc vật gắn trên vách/mái tự thu hồi (mục 40–41, 47–48).
- **[GỢI Ý KỸ THUẬT — CHƯA DUYỆT]** Một tham số phần trăm chung cho hệ thống HouseCell, dùng khi xác định vật liệu hoàn trả sau khi thao tác tháo hợp lệ; nơi lưu và thuật toán tính/làm tròn sẽ cần chốt sau. Không thay đổi Unity/code/roadmap.

**[ĐÃ TRẢ LỜI — MỤC 51]** Người dùng chọn tỷ lệ hoàn trả vật liệu mặc định **50%**, dùng chung cho mọi HouseCell; cách làm tròn lượng vật liệu chưa được chọn.

**Trạng thái:** Đây chỉ là lựa chọn thiết kế trong **hệ thống HouseCell đang cân nhắc**; không phê duyệt xây nhà vào V1, không triển khai Unity và không sửa `main`.


## 51. Tỷ lệ hoàn trả vật liệu mặc định 50% cho mọi HouseCell (31/10/2026)

**[LỰA CHỌN NGƯỜI DÙNG ĐÃ XÁC NHẬN TRONG Ý TƯỞNG HOUSECELL ĐANG CÂN NHẮC]** Người dùng chọn **50%** làm **tỷ lệ hoàn trả vật liệu xây dựng mặc định** khi tháo HouseCell.

- Có **một tỷ lệ chung cho mọi HouseCell** (mục 50), và **giá trị mặc định của tỷ lệ này là 50%**. Không chia phần trăm theo từng loại vật liệu hay từng HouseCell/Prefab. Mức chung **vẫn có thể điều chỉnh khi cân bằng gameplay**, theo ý tưởng đã chọn.
- Khi tháo hợp lệ một HouseCell, dự kiến hoàn trả **50% lượng vật liệu xây dựng từng dùng cho ô đó** theo quy tắc chung; **cùng mức mặc định này áp dụng cho HouseCell cuối cùng** nếu tháo ô cuối làm căn nhà biến mất (mục 45–46, 49).
- **[ĐÃ TRẢ LỜI — MỤC 52]** Ví dụ khi dùng tỷ lệ mặc định 50%: tốn 10 gỗ thì hoàn 5 gỗ, tốn 5 gỗ thì kết quả danh nghĩa 2,5 được **làm tròn xuống còn 2 gỗ**. Không có quy tắc mặc định nâng lên 1 đơn vị khi phần tính nhỏ hơn 1.
- Chỉ hoàn vật liệu khi tháo HouseCell hợp lệ. Điều kiện nhà liên thông và còn cửa chính (nếu vẫn còn ô), xử lý đồ nội thất/vật gắn, và ngoại lệ tháo ô cuối không cần xác nhận vẫn giữ nguyên.
- **[ĐÃ TRẢ LỜI — MỤC 52–53]** Vật liệu hoàn trả dạng số lượng **làm tròn xuống**; **phần vật liệu vượt sức chứa túi rơi ra đất**, không chặn tháo chỉ vì túi đầy. **[CHƯA CHỐT]** Nơi cấu hình phần trăm chung (Inspector hay data), vị trí vật phẩm rơi; các chi phí đặc biệt, nhà xây sẵn và cách lưu chi phí. Quy tắc vật liệu hoàn trả được xác nhận riêng ở mục 53.
- **[GỢI Ý KỸ THUẬT — CHƯA DUYỆT]** Một biến tỷ lệ refund chung mặc định 0.5 có thể dùng khi tính lượng vật liệu hoàn lại sau kiểm tra tháo; chưa chọn chi tiết Inspector, cách làm tròn hay triển khai Unity.

**[ĐÃ TRẢ LỜI — MỤC 52]** Khi phần vật liệu hoàn trả không nguyên, **làm tròn xuống** (ví dụ 5 gỗ × 50% = 2,5 → 2 gỗ).

**Trạng thái:** Đây là lựa chọn trong **thiết kế HouseCell đang cân nhắc**, không có nghĩa hệ thống xây nhà đã được phê duyệt cho V1 hoặc triển khai Unity; không thay đổi gameplay, roadmap hay `main`.


## 52. Làm tròn xuống vật liệu hoàn trả khi tháo HouseCell (31/10/2026)

**[LỰA CHỌN NGƯỜI DÙNG ĐÃ XÁC NHẬN TRONG Ý TƯỞNG HOUSECELL ĐANG CÂN NHẮC]** Người dùng chọn **“Làm tròn xuống”** khi tỷ lệ hoàn trả vật liệu xây dựng tạo ra kết quả không nguyên.

- Với mỗi số lượng vật liệu đếm theo đơn vị cần hoàn trả khi **tháo HouseCell hợp lệ**, lấy phần nguyên **bằng cách làm tròn xuống** kết quả từ lượng vật liệu được tính hoàn theo **tỷ lệ chung của hệ thống**, mặc định **50%** (mục 49–51). Không làm tròn lên hoặc dùng quy tắc 0,5 thành 1.
- **Ví dụ ở mức mặc định 50%:** tốn **10 gỗ → hoàn 5 gỗ**; tốn **5 gỗ → hoàn 2 gỗ** (2,5 làm tròn xuống); tốn **1 gỗ → hoàn 0 gỗ** (0,5 làm tròn xuống). Không tự thêm điều kiện **tối thiểu được hoàn 1 vật liệu** khi kết quả làm tròn là 0.
- Áp dụng nhất quán khi tháo từng ô và khi **tháo HouseCell cuối cùng** để phá cả nhà. Các điều kiện nhà phải liên thông, còn cửa chính khi vẫn có ô, ngoại lệ xóa ô cuối không cần xác nhận, và xử lý đồ nội thất/vật gắn vẫn giữ nguyên.
- **[ĐÃ TRẢ LỜI — MỤC 53]** Nếu túi Player không đủ chỗ, vật liệu xây dựng hoàn trả **vừa sức chứa sẽ vào túi, phần vượt sức chứa rơi ra đất**; không chặn tháo chỉ vì túi đầy. **[CHƯA CHỐT]** Vị trí vật rơi, cách lưu tỷ lệ refund và nguồn chi phí xây dựng.
- **[GỢI Ý KỸ THUẬT — CHƯA DUYỆT]** Với một loại vật liệu có số lượng n và tỷ lệ r, tính `floor(n * r)` để ra số lượng hoàn; chỉ thực hiện sau khi xác nhận tháo HouseCell hợp lệ. Không tự viết/sửa mã Unity.

**[ĐÃ TRẢ LỜI — MỤC 53]** Nếu túi Player không đủ chỗ nhận vật liệu hoàn trả, phần vượt sức chứa **rơi ra đất**, không chặn thao tác tháo HouseCell chỉ vì túi đầy.

**Trạng thái:** Đây là lựa chọn bên trong **ý tưởng HouseCell đang cân nhắc**; không phê duyệt tính năng này cho V1, chưa triển khai Unity và không thay đổi `main`, gameplay hay roadmap.


## 53. Vật liệu hoàn trả vượt sức chứa túi rơi ra đất (31/10/2026)

**[LỰA CHỌN NGƯỜI DÙNG ĐÃ XÁC NHẬN TRONG Ý TƯỞNG HOUSECELL ĐANG CÂN NHẮC]** Người dùng chọn **“Phần vượt sức chứa rơi ra đất”** khi tháo HouseCell và túi Player không đủ chỗ cho **vật liệu xây dựng được hoàn trả**.

- Khi **tháo HouseCell hợp lệ**, tính số vật liệu xây dựng được hoàn theo **một tỷ lệ chung mặc định 50%**, **làm tròn xuống** theo từng số lượng vật liệu đã dùng (mục 49–52).
- **Phần vật liệu hoàn trả mà túi Player còn chứa được** sẽ được tự động thêm vào túi. **Phần vượt sức chứa** sẽ **rơi ra đất dưới dạng vật phẩm trong thế giới để nhặt lại**; không mất đi và **không từ chối tháo HouseCell chỉ vì túi đồ đầy**.
- Quy tắc này **được người dùng xác nhận riêng cho vật liệu hoàn trả**, thay vì suy ra từ quy tắc đã chọn cho đồ nội thất IndoorOnly và vật gắn trên vách/mái. Áp dụng cả khi tháo **HouseCell cuối cùng** làm toàn bộ nhà biến mất (mục 45–46).
- Chỉ thực hiện trả vào túi hoặc rơi vật liệu **sau khi thao tác tháo dỡ được xác nhận hợp lệ**. Nếu còn HouseCell khác, vẫn phải giữ liên thông và ít nhất một cửa chính hợp lệ; thao tác bị từ chối thì không hoàn vật liệu.
- **[ĐÃ TRẢ LỜI — MỤC 54–56]** Vật liệu hoàn trả tràn túi rơi ở **điểm trống hợp lệ gần HouseCell vừa tác động**, tránh vật cản; **cùng loại gộp vào một vật phẩm rơi có text `x` số lượng**. **[CHƯA CHỐT]** Bán kính tìm, fallback khi cả vùng HouseCell và Player bị chặn, cách Player nhặt chồng khi túi không đủ chỗ, thiết kế Inventory/Drop và nơi lưu tỷ lệ chung.
- **[GỢI Ý KỸ THUẬT — CHƯA DUYỆT]** Tính lượng hoàn, phân bổ phần vừa sức chứa và tạo vật phẩm rơi cho phần còn lại như một giao dịch nhất quán để tránh thất thoát hoặc nhân đôi. Đây không phải phê duyệt thực hiện code Unity.

**[ĐÃ TRẢ LỜI — MỤC 54]** Vật phẩm tự rơi do túi đầy trong thao tác HouseCell xuất hiện tại **vị trí trống hợp lệ gần HouseCell vừa tác động**; chưa chọn cách xử lý nếu gần ô không có điểm trống hợp lệ.

**Trạng thái:** Chỉ ghi nhận lựa chọn trong **hệ thống HouseCell đang cân nhắc**; chưa phê duyệt xây nhà cho V1, chưa triển khai Unity và không đổi `main`, gameplay hay roadmap.


## 54. Vật phẩm tràn túi rơi ở vị trí trống hợp lệ gần HouseCell (31/10/2026)

**[LỰA CHỌN NGƯỜI DÙNG ĐÃ XÁC NHẬN TRONG Ý TƯỞNG HOUSECELL ĐANG CÂN NHẮC]** Người dùng chọn **“Tại vị trí trống hợp lệ gần HouseCell vừa tác động”** cho vật phẩm tự rơi khi túi Player không đủ chỗ trong thao tác HouseCell.

- Khi **tháo hoặc mở rộng HouseCell hợp lệ** khiến đồ vật/vật liệu cần thu hồi về túi mà **vượt sức chứa**, phần vật phẩm dư được tạo thành **vật phẩm có thể nhặt lại** tại **vị trí trống hợp lệ ở gần HouseCell vừa tác động**. Vị trí rơi được chọn theo **HouseCell liên quan đến thao tác**, không mặc định gần Player và không cố định tại tâm ô.
- **“Trống hợp lệ”** ở mức thiết kế nghĩa là vị trí cho phép đặt vật phẩm rơi **không bị vật cản chiếm chỗ**; không đưa vật vào bên trong collider, vách, đối tượng chặn hoặc vị trí làm vật phẩm không thể nhặt lại. **[CHƯA CHỐT]** Các loại vật cản/layer, giới hạn địa hình, kích thước vùng kiểm tra, độ cao mặt đất, cách chọn điểm khi có nhiều vị trí phù hợp.
- Áp dụng nhất quán cho phần tràn túi của: **vật IndoorOnly** ở HouseCell bị tháo (§40–41); **đồ gắn trên vách/mái bị tháo** (§47); **đồ gắn trên vách chung bị ẩn khi mở rộng** (§48); và **vật liệu xây dựng hoàn trả khi tháo** (§49–53). Vật Both độc lập không mất điểm gắn tiếp tục ở nguyên vị trí theo quy tắc trước đó.
- Chỉ tạo vật phẩm rơi **sau khi thao tác HouseCell hợp lệ** và đã xác định phần túi không chứa được; không làm mất đồ và không chặn tháo/mở rộng **chỉ vì túi đầy** theo các lựa chọn đã ghi. **[ĐÃ TRẢ LỜI — MỤC 55]** Nếu không tìm thấy điểm hợp lệ gần HouseCell, chuyển sang tìm **điểm trống hợp lệ gần Player**. Nếu cả hai vùng đều không có điểm hợp lệ thì **chưa chốt** cách xử lý tiếp; không tự làm mất đồ.
- **[GỢI Ý KỸ THUẬT — CHƯA DUYỆT]** Xem xét các điểm đặt rơi hợp lệ quanh vùng ô được thao tác, loại điểm có cản trở, chọn một điểm trống có thể nhặt. Đây không phải lựa chọn thuật toán, bán kính cố định, cơ chế pooling hay code đã triển khai.

**[ĐÃ TRẢ LỜI — MỤC 55]** Nếu không tìm được điểm rơi hợp lệ gần HouseCell, thử tìm **điểm trống hợp lệ gần Player**. Đối với thao tác tháo, ưu tiên xem xét chính vùng ô vừa tháo vì thường tạo khoảng trống, nhưng vẫn kiểm tra hợp lệ; không coi là đảm bảo tuyệt đối.

**Trạng thái:** Chỉ là lựa chọn trong **hệ thống HouseCell đang cân nhắc**, chưa duyệt tính năng xây dựng cho V1, chưa triển khai Unity và không sửa gameplay, roadmap hoặc nhánh `main`.


## 55. Dự phòng tìm chỗ rơi gần Player sau HouseCell (31/10/2026)

**[LỰA CHỌN NGƯỜI DÙNG ĐÃ XÁC NHẬN TRONG Ý TƯỞNG HOUSECELL ĐANG CÂN NHẮC]** Người dùng chọn **“Chuyển sang tìm vị trí trống hợp lệ gần Player”** khi không có vị trí rơi hợp lệ gần HouseCell vừa tác động.

- **Ưu tiên chính, giữ nguyên mục 54:** Vật phẩm tràn túi khi THÁO/MỞ RỘNG HouseCell trước tiên được tìm chỗ rơi ở **vị trí trống hợp lệ gần HouseCell vừa tác động**. Không ưu tiên quanh Player ngay từ đầu.
- **Dự phòng được xác nhận:** Nếu quanh HouseCell không có chỗ rơi hợp lệ, hệ thống **thử tìm vị trí trống hợp lệ gần Player**. Điểm gần Player vẫn phải tránh vật cản và bảo đảm vật phẩm có thể nhặt lại; không tự cho phép rơi xuyên vật thể hay trong collider.
- **[GHI CHÚ CỦA NGƯỜI DÙNG — Ý ĐỒ CẦN GIỮ]** Người dùng nhận xét: **“nhà phá dở thì chắc chắn có chỗ trống chỗ vừa tháo dở chứ”**. Khi **THÁO** một HouseCell, vùng ô vừa được gỡ là **ứng viên nên kiểm tra sớm trong khu vực HouseCell**, do việc tháo ô thường giải phóng mặt bằng. Tuy vậy, **không tự khẳng định mọi vị trí ở vùng đó luôn hợp lệ**, vì có thể còn đồ vật đứng độc lập (loại Both theo mục 40), vật cản môi trường hoặc hình học/va chạm khác; cần xác thực điểm rơi thực tế. Quy tắc này không đồng nghĩa giả định mở rộng HouseCell cũng giải phóng ô nhà.
- Không tự chọn bán kính vùng gần HouseCell hay Player, thứ tự cụ thể giữa các điểm trống, cách xử lý cạnh ô/địa hình. **[ĐÃ TRẢ LỜI — MỤC 56]** Các vật phẩm cùng loại trong một lần rơi được gộp thành **một chồng hiển thị `x` số lượng**, không tạo một pickup cho mỗi đơn vị. Nếu **cả hai vùng** đều không có điểm hợp lệ, **chưa chốt cách dự phòng tiếp**; không xóa/đánh mất vật phẩm.
- Các quy tắc trước vẫn giữ: chỉ phát sinh vật phẩm rơi khi thao tác hợp lệ; phần vật liệu hoàn trả vượt sức chứa rơi thành vật nhặt được; IndoorOnly và đồ mất điểm gắn được xử lý theo mục 40–41, 47–48, 53–54. Không chặn tháo dỡ **chỉ vì túi đầy**.
- **[GỢI Ý KỸ THUẬT — CHƯA DUYỆT]** Xét ứng viên trong footprint HouseCell vừa tháo và quanh ô, chọn điểm rơi hợp lệ; nếu không có mới kiểm tra quanh Player. Đây chỉ là ý tưởng kiểm tra vị trí, chưa chốt thuật toán hoặc triển khai code.

**[ĐÃ TRẢ LỜI — MỤC 56–57]** Các vật phẩm cùng loại được **gộp thành một chồng rơi** hiển thị text `x` số lượng (ví dụ `x10`). Khi nhặt mà túi chỉ đủ chỗ cho một phần, tự lấy phần vừa chỗ, giữ phần dư tại chỗ và cập nhật text `xN`.

**Trạng thái:** Chỉ là lựa chọn trong **thiết kế HouseCell đang cân nhắc**; không phê duyệt hệ thống xây dựng cho V1, chưa triển khai Unity và không sửa `main`, code gameplay hoặc roadmap.


## 56. Một vật phẩm rơi cho mỗi loại với nhãn x số lượng (31/10/2026)

**[LỰA CHỌN ĐÃ ĐƯỢC NGƯỜI DÙNG XÁC NHẬN TRONG Ý TƯỞNG HOUSECELL ĐANG CÂN NHẮC]** Người dùng chọn **“Gộp tất cả vật phẩm cùng loại thành một chồng”**, với ghi chú cụ thể: **“hiện 1 item với text x số lượng ví dụ x10”**.

- Khi cùng một thao tác THÁO/MỞ RỘNG HouseCell làm phát sinh nhiều vật phẩm tràn túi **cùng loại**, hệ thống tạo **một vật phẩm/chồng rơi duy nhất** đại diện cho toàn bộ số lượng cùng loại, thay vì sinh mỗi đơn vị thành một vật thể riêng. **Mỗi loại vật phẩm khác nhau** được thể hiện bằng chồng tương ứng riêng.
- **Cách thể hiện được người dùng chọn:** Vật phẩm rơi có **một hình ảnh/vật thể item** kèm **text biểu thị số lượng theo dạng `xN`**, ví dụ **`x10`** cho 10 gỗ. Không tự suy ra font, màu sắc, kích thước, vị trí text, hay hiệu ứng nhặt đồ.
- Phân biệt **chồng vật phẩm rơi trong thế giới** với **giới hạn stack trong inventory**: một pickup chứa toàn bộ vật phẩm cùng loại trong đợt rơi. **[ĐÃ TRẢ LỜI — MỤC 58–59]** Trong túi, vật phẩm thông thường có **một mức Max Stack chung = 25**, còn công cụ/vũ khí (ví dụ súng, bat) có **Max Stack = 1**. Không tự áp dụng giới hạn stack inventory cho vật phẩm rơi.
- Giữ các quy tắc **vị trí rơi** tại mục 54–55: ưu tiên vị trí trống hợp lệ gần HouseCell vừa tác động (bao gồm xem xét vùng ô vừa tháo), không có mới tìm gần Player; không đẩy vật phẩm vào vật cản. Nếu không tìm được cả hai nơi, cách xử lý vẫn chưa chốt.
- Áp dụng cho vật dụng/vật liệu tràn túi khi HouseCell được tháo hoặc mở rộng: IndoorOnly được thu hồi, vật mất vách/mái gắn, vật gắn trên vách chung bị ẩn, và vật liệu xây dựng hoàn trả. Chỉ gom **cùng loại**, không gộp vật phẩm khác loại hoặc tự hủy phần dư.
- **[ĐÃ TRẢ LỜI — MỤC 57]** Khi Player nhặt một chồng mà túi chỉ còn chỗ cho một phần, **tự nhặt phần chứa được, giữ phần dư trên chồng dưới đất**, cập nhật số `xN`. **[CHƯA CHỐT]** Quy tắc gộp giữa các chồng đã tồn tại trên mặt đất, giới hạn stack trong túi, giới hạn hiển thị text và thời gian tồn tại. Chưa duyệt hệ thống vật phẩm, Inventory hoặc Unity code.
- **[GỢI Ý KỸ THUẬT — CHƯA DUYỆT]** Có thể gom các phần dư theo ID vật phẩm trước khi tạo world pickup và truyền số lượng tới nhãn text; chi tiết prefab/cấu hình không được phê duyệt.

**[ĐÃ TRẢ LỜI — MỤC 57]** Khi Player nhặt chồng `x10` mà túi chỉ đủ 3, **tự nhận 3**, chồng dưới đất giữ `x7`. Không cần đủ chỗ cho cả chồng.

**Trạng thái:** Đây là lựa chọn trong **ý tưởng HouseCell đang cân nhắc**, không phải xác nhận tính năng thuộc V1/đã triển khai Unity. Chỉ cập nhật GDD trên nhánh `ai-context`, không sửa code, gameplay hoặc nhánh `main`.


## 57. Nhặt một phần chồng vật phẩm khi túi còn thiếu chỗ (31/10/2026)

**[LỰA CHỌN NGƯỜI DÙNG ĐÃ XÁC NHẬN TRONG Ý TƯỞNG HOUSECELL ĐANG CÂN NHẮC]** Người dùng chọn **“Tự nhặt phần chứa được và cập nhật số lượng còn lại trên chồng”** khi nhặt world pickup dạng `xN` mà túi Player không đủ chỗ chứa toàn bộ số lượng.

- Khi Player **thực hiện thao tác nhặt** một vật phẩm rơi theo chồng (§56), hệ thống **tự lấy lượng mà túi hiện còn chứa được** và chuyển phần đó vào inventory, **không bắt buộc túi chứa được cả chồng** và **không yêu cầu giao diện chọn thủ công số lượng** cho tình huống này.
- **Ví dụ rõ ràng:** Chồng gỗ hiển thị `x10`, túi chỉ có sức chứa cho 3 gỗ → Player nhận 3 gỗ; **cùng chồng rơi vẫn ở đúng vị trí** với số lượng còn lại **7 gỗ**, nhãn số lượng cập nhật thành **`x7`**. Không tự sinh thêm 7 vật thể gỗ riêng.
- Khi Player còn đủ chỗ nhận hết, chồng có thể được nhặt hết và biến mất khỏi thế giới. Nếu không còn chỗ nhận bất kỳ đơn vị nào, **không được tự xóa chồng hoặc làm mất vật phẩm**; quy tắc UI thông báo cụ thể chưa chốt.
- Đây là **cách xử lý số lượng khi Player nhặt một world pickup**; không có nghĩa vật phẩm tự động bay vào túi khi Player chỉ đứng gần. **Cách kích hoạt nhặt** (phím tương tác, tự nhặt khi đi qua, v.v.) chưa được quyết định.
- Cách nhóm pickup cùng loại theo một chồng và nhãn `xN` ở mục 56 vẫn giữ nguyên. **[ĐÃ TRẢ LỜI — MỤC 58–59]** Inventory có giới hạn số lượng theo chồng: vật phẩm thông thường dùng mức **Max Stack chung = 25**, còn công cụ/vũ khí (súng, bat,...) có **Max Stack = 1**. Khi nhặt, phải tôn trọng sức chứa thực tế và vẫn giữ số dư ở chồng rơi.
- **[ĐÃ TRẢ LỜI — MỤC 58–59]** Trong inventory, vật phẩm thông thường có **Max Stack = 25**, còn công cụ/vũ khí **Max Stack = 1**. **[CHƯA CHỐT]** Gộp các chồng có sẵn ngoài thế giới, cách biểu thị khi nhặt được 0 và hiệu ứng UI/âm thanh. Việc thiếu vị trí rơi hợp lệ quanh cả HouseCell lẫn Player vẫn chưa được xử lý.
- **[GỢI Ý KỸ THUẬT — CHƯA DUYỆT]** Lấy `min(số lượng trong world pickup, sức chứa hợp lệ còn lại của inventory)`; chỉ sau khi inventory xác nhận đã thêm số lượng đó mới trừ khỏi pickup và cập nhật nhãn `xN`/xóa pickup khi về 0. Chưa triển khai code.

**[ĐÃ TRẢ LỜI — MỤC 58]** Vật phẩm thông thường có **cùng một Max Stack**, công cụ/vũ khí như súng, bat có **Max Stack = 1**; thông số chung vẫn chưa chọn số.

**Trạng thái:** Đây là quy tắc bên trong **ý tưởng HouseCell và inventory đang cân nhắc**; không phê duyệt tính năng xây nhà hay inventory cho V1, chưa triển khai Unity, không thay đổi gameplay, roadmap hoặc nhánh `main`.


## 58. Max Stack chung cho vật phẩm thường và bằng 1 cho công cụ (31/10/2026)

**[LỰA CHỌN CỦA NGƯỜI DÙNG TRONG Ý TƯỞNG HOUSECELL/INVENTORY ĐANG CÂN NHẮC]** Người dùng chọn **“Giới hạn riêng theo từng loại vật phẩm/ItemData”**, nhưng kèm ghi chú cụ thể cần được ưu tiên: **“các vật phẩm đều có max stack giống nhau nhưng công cụ thì chỉ 1 như súng ,bat,...”**. Vì vậy **không diễn giải lựa chọn chung thành việc mỗi vật phẩm thông thường có một mức khác nhau**.

- **Vật phẩm thông thường có thể xếp chồng** (ví dụ vật liệu gỗ/đá) đều dùng **cùng một mức Max Stack cho mỗi chồng trong inventory**. **[ĐÃ TRẢ LỜI — MỤC 59]** Người dùng đã xác nhận **Max Stack chung = 25**; không thay đổi sang số khác khi chưa được yêu cầu.
- **Công cụ/vũ khí** không xếp nhiều cái trong cùng một chồng: **Max Stack = 1**, ví dụ **súng**, **bat**; mỗi công cụ là một món riêng trong inventory. Đây là ngoại lệ đã được người dùng xác nhận.
- **Ý nghĩa ItemData:** Mỗi loại item có thể thể hiện quy tắc stack tương ứng (vật phẩm thông thường dùng mức chung, công cụ/vũ khí chỉ 1). **Không mặc định mỗi ItemData thông thường có mức riêng khác nhau**, hoặc code hiện có đã hỗ trợ sẵn cấu hình này.
- **Phân biệt các chồng:** Max Stack **trong inventory** không giới hạn lượng của **một world pickup** khi đồ rơi do HouseCell; pickup cùng loại vẫn gộp thành một vật thể hiển thị `xN` (§56). Khi Player nhặt, chỉ đưa vào túi lượng thực tế còn chứa được và để số dư dưới đất, cập nhật `xN` (§57).
- **[ĐÃ TRẢ LỜI — MỤC 59]** Giá trị Max Stack chung cho vật phẩm thông thường là **25**. **[CHƯA CHỐT]** Số ô/slot và tổng sức chứa inventory; các ngoại lệ cho item đặc biệt khác; cơ chế nhặt; fallback khi cả vùng HouseCell và Player đều không có điểm rơi hợp lệ.
- **[GỢI Ý KỸ THUẬT — CHƯA DUYỆT]** Có thể cho ItemData tham chiếu tới một Max Stack chung đối với item stackable, còn loại công cụ/vũ khí sử dụng giới hạn 1. Đây không phải quyết định kiến trúc hay chỉnh sửa inventory hiện tại.

**[ĐÃ TRẢ LỜI — MỤC 59]** Max Stack chung cho vật phẩm thông thường được chọn là **25**, công cụ/vũ khí vẫn **Max Stack = 1**.

**Trạng thái:** Chỉ là lựa chọn trong **ý tưởng HouseCell và Inventory đang cân nhắc**, chưa duyệt cho V1, chưa triển khai Unity; không sửa `main`, code gameplay hoặc roadmap.


## 59. Max Stack chung 25 cho vật phẩm thông thường (31/10/2026)

**[LỰA CHỌN NGƯỜI DÙNG ĐÃ XÁC NHẬN TRONG Ý TƯỞNG HOUSECELL/INVENTORY ĐANG CÂN NHẮC]** Người dùng chọn **“Giá trị riêng theo ghi chú”** với ghi chú rõ ràng **“25”** cho **Max Stack chung của vật phẩm thông thường trong Inventory**.

- **Vật phẩm thông thường có thể xếp chồng** (ví dụ gỗ, đá, vật liệu chế tạo) có mức **Max Stack = 25 món/chồng trong Inventory**. Đây là một mức chung cho các item stackable, không phải các mức khác nhau theo từng ItemData thông thường.
- **Công cụ/vũ khí**, bao gồm súng và bat, **vẫn có Max Stack = 1**, theo lựa chọn trước tại §58. Những món này không được gộp thành một chồng nhiều công cụ trong Inventory.
- **Phân biệt với vật phẩm ngoài thế giới:** một world pickup do tràn túi sau thao tác HouseCell vẫn có thể chứa **nhiều hơn 25 món** của cùng loại và hiển thị một nhãn dạng `xN` (ví dụ `x40`) theo §56; **không tự tách pickup thành các vật thể riêng chỉ do Max Stack của Inventory = 25**.
- **Khi Player nhặt pickup**, sức chứa thực tế phải tính theo số slot/stack còn chứa được, không cho chồng trong túi vượt **25**. Nếu chỉ nhận được một phần, chồng trên đất giữ số dư và cập nhật nhãn `xN` theo §57. Chưa quyết định số slot Inventory, cách phân phối giữa các slot/stack hoặc UX của thao tác nhặt.
- **[ĐÃ TRẢ LỜI — MỤC 60]** Nếu chưa thấy chỗ rơi gần HouseCell lẫn gần Player thì **tiếp tục mở rộng phạm vi tìm kiếm ra xa** để tìm điểm hợp lệ, không bỏ mất vật phẩm; đây chỉ là dự phòng vì vùng ô vừa tháo hoặc xung quanh Player thông thường có mặt đất phù hợp. Việc các pickup gần nhau có tự gộp vào một pickup sẵn có hay không, thời gian tồn tại và cách kích hoạt nhặt đồ vẫn chưa chốt.
- **[GỢI Ý KỸ THUẬT — CHƯA DUYỆT]** Có thể dùng mức giới hạn chung 25 cho mỗi stack item thường và 1 cho công cụ/vũ khí; nơi lưu/đường dữ liệu cấu hình phải dựa trên hiện trạng project nếu sau này được duyệt, không suy đoán mã đã có.

**[ĐÃ TRẢ LỜI — MỤC 60]** Trường hợp hiếm không có chỗ rơi ngay gần HouseCell hoặc Player: **mở rộng phạm vi tìm ra xa** để đặt pickup hợp lệ. Người dùng yêu cầu không tiếp tục tập trung vào giả định thiếu chỗ rơi, vì ô vừa tháo và vùng Player đứng thông thường có khoảng trống.

**Trạng thái:** Đây là một lựa chọn trong **ý tưởng HouseCell và Inventory đang cân nhắc**, chưa phê duyệt xây nhà cho V1, chưa triển khai Unity và không chỉnh code gameplay, roadmap hay nhánh `main`.


## 60. Tìm mở rộng phạm vi đặt vật phẩm rơi khi cần (31/10/2026)

**[LỰA CHỌN ĐÃ XÁC NHẬN TRONG Ý TƯỞNG HOUSECELL ĐANG CÂN NHẮC]** Người dùng chọn **“Tiếp tục mở rộng phạm vi tìm kiếm ra xa”** nếu cả vùng gần HouseCell vừa tác động và gần Player không có vị trí đặt vật phẩm rơi hợp lệ.

- **Thứ tự ưu tiên:** (1) Tìm chỗ rơi hợp lệ gần HouseCell vừa tác động (§54); **nếu tháo HouseCell thì ưu tiên xem xét diện tích ô vừa tháo**, nơi thường được giải phóng; (2) nếu cần mới tìm vị trí trống gần Player (§55); (3) nếu vẫn chưa được, **tiếp tục mở rộng phạm vi tìm kiếm ra xa** để tìm mặt đất hợp lệ cho world pickup, thay vì đánh mất vật phẩm. Chỉ rơi tại vị trí không bị vật cản chiếm chỗ, có thể nhặt lại.
- **[GHI CHÚ QUAN TRỌNG CỦA NGƯỜI DÙNG — ƯU TIÊN Ý ĐỒ]** Người dùng nhấn mạnh: **“nhưng sao lại không có chỗ? m phá nhà thì chỗ đó trống rồi, player đứng được thì chỗ đó trống chứ”**. Không tiếp tục coi tình huống **cả hai vùng đều không có điểm trống** là vấn đề gameplay cần hỏi đi hỏi lại. Thực tế mục đích thiết kế là **đồ rơi dễ tìm, gần nơi thao tác, không mất**, và thao tác tháo thường đã để lại diện tích có thể đặt pickup. Vùng quanh Player cũng là vị trí đặt dự phòng hợp lý. **Không cần ép vật phẩm trùng đúng tọa độ/collider của Player**; chỉ cần một chỗ rơi hợp lệ gần đó.
- Đây là **quy tắc dự phòng mang tính phòng lỗi**, không có nghĩa thiết kế mặc định sẽ thất bại khi tìm chỗ gần HouseCell hoặc Player. Không tự ấn định bán kính cụ thể, thuật toán tìm, giới hạn thời gian tìm, hoặc cơ chế xử lý giả thuyết khi mọi vị trí trên bản đồ đều không hợp lệ. **Không đưa câu hỏi về cùng giả thuyết này trở lại ngay lượt tiếp theo** nếu không có yêu cầu mới.
- Quy tắc gộp vật phẩm cùng loại thành một world pickup với text `xN`, nhặt một phần chồng, Max Stack inventory 25 với item thường / 1 với công cụ vẫn giữ theo §§56–59. Chỉ thu hồi/trả vật liệu khi thao tác HouseCell hợp lệ.
- **[GỢI Ý KỸ THUẬT — CHƯA DUYỆT]** Nếu sau này triển khai, có thể bắt đầu thử đặt pickup trên nền ô vừa tháo hoặc sát ô; kiểm tra vị trí đó có hợp lệ, rồi mới mở rộng vị trí tìm trong thế giới. Không coi đây là yêu cầu viết Unity code ở giai đoạn này.

**[ĐÃ TRẢ LỜI — MỤC 61]** Các căn nhà có sẵn trên bản đồ được Player **cải tạo/mở rộng bằng HouseCell như nhà tự xây**, không cần tiếp quản trước. Câu hỏi HouseCell tiếp theo chuyển sang nguyên tắc **chi phí mở rộng mỗi ô**.

**Trạng thái:** Chỉ ghi nhận lựa chọn trong **ý tưởng xây nhà HouseCell đang cân nhắc**, chưa xác nhận đưa vào V1, chưa triển khai Unity, không sửa `main`, gameplay hay roadmap.


## 61. Cải tạo và mở rộng nhà có sẵn trên bản đồ như nhà tự xây (31/10/2026)

**[LỰA CHỌN NGƯỜI DÙNG ĐÃ XÁC NHẬN TRONG Ý TƯỞNG HOUSECELL ĐANG CÂN NHẮC]** Người dùng chọn **“Cho phép cải tạo và mở rộng như nhà tự xây”** cho những căn nhà **có sẵn trên bản đồ**.

- **Player có thể cải tạo và mở rộng bằng HouseCell đối với nhà có sẵn** theo **cùng các quy tắc gameplay cơ bản như nhà Player tự xây**, không coi nhà dựng sẵn là cấu trúc chỉ để ngắm hoặc trú ẩn không thể sửa.
- Không yêu cầu **tiếp quản/nhận quyền sở hữu** như một bước khóa quyền cải tạo bắt buộc: đây là phương án khác mà người dùng **không** chọn. Quy tắc sở hữu, NPC, nhiệm vụ hoặc ngoại lệ cho một công trình đặc biệt **chưa được thiết kế**, không được tự bổ sung thành điều kiện mới.
- **Giữ các quy tắc HouseCell đã chọn:** chỉ mở rộng ở vị trí trống hợp lệ và liền cạnh, cập nhật vách chung/mái/cửa; khi tháo phải giữ các ô còn lại liên thông cạnh và có cửa chính hợp lệ (trừ thao tác tháo ô cuối xóa toàn bộ nhà), xử lý thu hồi đồ/vật liệu theo các mục tương ứng. Không cho phép sửa nhà vượt qua các điều kiện chỉ vì đó là nhà có sẵn.
- **[CHƯA CHỐT — KHÔNG TỰ SUY DIỄN]** Cách thể hiện nhà có sẵn bằng dữ liệu HouseCell để có thể thao tác đồng nhất; liệu mọi prefab nhà có sẵn đều được cấu thành từ HouseCell từ đầu hay phải chuyển đổi; cách tính/hoàn vật liệu của những HouseCell đặt sẵn mà Player **chưa từng trả nguyên liệu xây** (trước đó chỉ chốt 50% hoàn phần nguyên liệu đã dùng để xây). Không giả định mỗi căn nhà có sẵn đã có lịch sử chi phí xây dựng hợp lệ.
- **[ĐÃ TRẢ LỜI — MỤC 62]** Chi phí **mở rộng thêm HouseCell tăng theo tổng số ô nhà hiện có**, áp dụng cả nhà có sẵn và tự xây. **[CHƯA CHỐT]** Mức/công thức tăng, nguyên liệu cụ thể, ngoại lệ công trình đặc biệt, UI và cách lưu dữ liệu; không tự tạo hệ thống claim/ownership hoặc code Unity.
- **[GỢI Ý KỸ THUẬT — CHƯA DUYỆT]** Nếu triển khai, có thể lưu chung mô hình dữ liệu HouseCell cho nhà khởi tạo sẵn và nhà Player xây để dùng cùng công cụ chỉnh sửa; quyết định cấu trúc prefab, lưu game và tương thích nhà hiện có phải dựa trên assets thực tế khi được duyệt.

**[ĐÃ TRẢ LỜI — MỤC 62]** Chi phí thêm mỗi HouseCell **tăng theo tổng số ô của căn nhà**; chưa chọn tăng từng ô hay theo từng ngưỡng, công thức và nguyên liệu cụ thể.

**Trạng thái:** Đây là **quyết định trong ý tưởng HouseCell đang cân nhắc**, chưa đưa xây nhà vào V1, không triển khai Unity và không chỉnh `main`, code gameplay hay roadmap.


## 62. Chi phí thêm HouseCell tăng theo số ô nhà hiện có (31/10/2026)

**[LƯU Ý CẬP NHẬT — §87 CÓ HIỆU LỰC THAY THẾ]:** Các câu bên dưới là **lịch sử lựa chọn** về cách đếm **riêng từng căn nhà** và **KHÔNG CÒN LÀ QUY TẮC HIỆN HÀNH**. §87 xác nhận bậc giá theo **tổng số HouseCell hiện tồn tại trên TOÀN BẢN ĐỒ**, khi tính năng tăng giá được BẬT trong Inspector; TẮT thì mọi ô trả recipe cơ sở bậc 1 (không có tăng bậc). Không có thao tác chọn 'nhà A/B'. Các quy tắc khác không bị thay thế.

**[LỰA CHỌN NGƯỜI DÙNG ĐÃ XÁC NHẬN TRONG Ý TƯỞNG HOUSECELL ĐANG CÂN NHẮC]** Người dùng chọn **“Chi phí mỗi HouseCell mới tăng theo tổng số ô nhà”** khi mở rộng nhà.

- Khi Player **thêm một HouseCell mới vào căn nhà**, chi phí nguyên liệu **phụ thuộc và tăng theo số lượng HouseCell đã có trong chính căn nhà đó**. Nhà càng lớn thì việc mở rộng thêm ô mới có xu hướng **tốn nguyên liệu hơn**; **không áp dụng chi phí bằng nhau bất kể kích thước nhà**.
- Cùng nguyên tắc áp dụng cho **nhà Player tự xây và nhà đã có sẵn trên bản đồ** mà Player có quyền cải tạo (§61). Việc tính tăng dựa vào **tổng số ô của căn nhà được mở rộng**, không mặc định cộng dồn tổng số HouseCell trên toàn bản đồ hay mọi nhà của Player.
- Chỉ **chi phí mở rộng của ô mới** được xét theo quy mô nhà tại lúc xây; **không tự định nghĩa việc tính lại chi phí của các ô đã xây**. Quy tắc hoàn vật liệu khi tháo hợp lệ vẫn là **một tỷ lệ chung mặc định 50%, làm tròn xuống** (§49–53), nhưng cách lưu **chi phí thực đã trả** cho ô để tính hoàn trả cần thiết kế riêng; **không lấy giá xây mới của nhà lớn để hoàn trả cho một ô cũ** nếu chưa xác minh chi phí thực của ô đó.
- **[ĐÃ TRẢ LỜI — MỤC 63–72]** Chi phí thêm HouseCell phụ thuộc từng căn nhà, **mỗi 5 HouseCell hiện có chuyển một bậc**, **mỗi bậc tăng 10% lũy tiến** theo giá bậc trước, chỉ làm tròn gần nhất lúc trả nguyên liệu và giá đúng x,5 làm tròn về số chẵn. **Recipe nguyên liệu bậc 1 đã chọn gồm gỗ, đá, kim loại (§72)**; HouseCell đầu tiên khởi tạo nhà mới cũng dùng recipe bậc 1 (§71). **[CHƯA CHỐT]** Số lượng gỗ/đá/kim loại cụ thể mỗi HouseCell bậc 1, giới hạn chi phí, cách hoàn vật liệu HouseCell dựng sẵn chưa do Player thanh toán. Không mặc định ví dụ thành recipe.
- Quy tắc liên thông 4 cạnh, kiểm tra vật cản, cửa chính và các điều kiện mở rộng khác vẫn giữ nguyên; **chưa phê duyệt hệ thống cho V1** hay yêu cầu chỉnh sửa gameplay.
- **[GỢI Ý KỸ THUẬT — CHƯA DUYỆT]** Nếu sau này triển khai, có thể lưu cơ sở chi phí và cấu hình điều chỉnh theo số ô hiện có; chỉ trừ nguyên liệu khi kiểm tra mở rộng hợp lệ và ghi chi phí của ô mới để hỗ trợ hoàn trả sau này. Đây không phải công thức hoặc mã được phê duyệt.

**[ĐÃ TRẢ LỜI — MỤC 63]** Chi phí mở rộng HouseCell **tăng theo các mốc số ô nhà**, không tăng sau mỗi ô. Chưa chọn mốc bao nhiêu ô và mức tăng giữa các bậc.

**Trạng thái:** Quyết định chỉ thuộc **ý tưởng HouseCell đang cân nhắc**, chưa phê duyệt đưa vào V1, chưa viết/sửa Unity code, gameplay, roadmap hoặc nhánh `main`.


## 63. Chi phí mở rộng HouseCell tăng theo từng mốc số ô (31/10/2026)

**[LƯU Ý CẬP NHẬT — §87]:** Giữ nguyên lựa chọn **tăng giá theo mốc** và công thức; cụm từ cũ **'đếm ô trong chính căn nhà, không cộng ô nhà khác'** đã được **THAY THẾ** bằng **tổng HouseCell hiện có trên toàn bản đồ trước thao tác**, chỉ khi bật công tắc tăng giá trong Inspector. Tắt công tắc thì luôn dùng recipe bậc 1. Các mô tả dưới đây lưu lại lịch sử, không vượt quyền §87.

**[LỰA CHỌN NGƯỜI DÙNG ĐÃ XÁC NHẬN TRONG Ý TƯỞNG HOUSECELL ĐANG CÂN NHẮC]** Người dùng chọn **“Tăng theo các mốc tổng số HouseCell”** cho cách tăng chi phí nguyên liệu khi thêm ô nhà mới.

- **Quy tắc được chọn:** Tổng số HouseCell **đang có trong chính căn nhà trước khi mở rộng** quyết định **bậc chi phí xây thêm ô mới**. Những lần thêm ô khi quy mô nhà vẫn nằm **trong cùng một bậc** dùng **cùng mức chi phí của bậc ấy**; **chỉ khi số HouseCell đạt mốc chuyển bậc thì mức chi phí mở rộng mới tăng**. Không tăng chi phí đơn vị sau **mỗi** HouseCell nếu chưa qua mốc.
- Áp dụng **cùng nguyên tắc** với nhà do Player tự xây và nhà có sẵn trên bản đồ mà Player được phép cải tạo (§61–62). Đếm số ô của **căn nhà đang mở rộng**, không cộng tổng HouseCell từ các căn nhà khác hay từ toàn bản đồ.
- **[ĐÃ CHỐT TRONG Ý TƯỞNG — MỤC 64]** Các mốc **mỗi 5 HouseCell** đã được người dùng xác nhận: **1–5 ô thuộc bậc 1, 6–10 ô bậc 2, 11–15 ô bậc 3**, cứ thế tiếp tục. Xét **số ô hiện có trước khi thêm ô mới**; lượng chi phí theo từng bậc chưa được quyết định.
- **Chưa thay đổi chi phí của các HouseCell đã xây** do việc tăng bậc về sau. Hoàn vật liệu khi tháo HouseCell hợp lệ vẫn dùng tỷ lệ chung mặc định **50%**, làm tròn xuống (§49–53); cách xác định và lưu **lượng vật liệu thực sự từng trả cho mỗi ô** cần thiết kế riêng, nhất là với nhà có sẵn trên map.
- **[ĐÃ TRẢ LỜI — MỤC 64–72]** Khoảng cách mốc là **5 HouseCell/bậc**; mỗi bậc tăng **10% lũy tiến**, chi phí xây chỉ làm tròn gần nhất khi thanh toán (đúng x,5 về số chẵn). **Recipe bậc 1 gồm gỗ, đá và kim loại (§72)**; ô đầu tiên của nhà mới cũng dùng giá bậc 1 (§71). **[CHƯA CHỐT]** Số lượng mỗi nguyên liệu bậc 1, mức trần và các trường hợp nhà dựng sẵn. Không tự đặt số nguyên liệu cụ thể.
- Điều kiện mở rộng hợp lệ (kề cạnh theo 4 hướng, không bị vật cản, hệ thống cửa/mái/vách) và trạng thái **ý tưởng chưa duyệt V1** vẫn giữ nguyên.
- **[GỢI Ý KỸ THUẬT — CHƯA DUYỆT]** Có thể dựa trên số ô đang có trước lần thêm để lấy bậc chi phí từ cấu hình; kiểm tra đủ nguyên liệu và vùng mở rộng hợp lệ rồi mới xây. Đây không phải quyết định công thức hoặc yêu cầu viết Unity code.

**[ĐÃ TRẢ LỜI — MỤC 64]** Chi phí mở rộng lên bậc mới **mỗi 5 HouseCell**; mốc là **1–5, 6–10, 11–15, ...** xét trên số ô nhà hiện có trước khi mở rộng. **Mức tăng nguyên liệu** giữa các bậc vẫn chưa chọn.

**Trạng thái:** Lựa chọn này chỉ nằm trong **ý tưởng HouseCell đang cân nhắc**; chưa phê duyệt cho V1, chưa triển khai Unity và không chỉnh sửa `main`, code gameplay hay roadmap.


## 64. Cứ mỗi 5 HouseCell chuyển một bậc chi phí mở rộng (31/10/2026)

**[LƯU Ý CẬP NHẬT — §87]:** **Mốc mặc định 5 và ranh giới 0–5, 6–10, 11–15... vẫn giữ**, nhưng số ô để chọn bậc là **tổng HouseCell hiện tồn tại trên toàn bản đồ** (khi Inspector bật tăng giá), **KHÔNG PHẢI số ô của một căn nhà/cụm** như các dòng lịch sử bên dưới. Khi Inspector tắt tăng giá, xây ô nào cũng theo recipe bậc 1; mốc 5 vẫn chỉnh được và không ảnh hưởng giá khi tắt. Không suy diễn xây miễn phí.

**[LỰA CHỌN NGƯỜI DÙNG ĐÃ XÁC NHẬN TRONG Ý TƯỞNG HOUSECELL ĐANG CÂN NHẮC]** Người dùng chọn **“Mỗi 5 HouseCell tăng một bậc”** cho khoảng cách giữa các bậc chi phí nguyên liệu khi mở rộng nhà.

- **Khoảng cách bậc đã chọn:** **5 HouseCell cho mỗi bậc** theo **tổng số ô hiện có của chính căn nhà trước khi mở rộng**. Khi nhà có **1–5 HouseCell → bậc 1**, **6–10 → bậc 2**, **11–15 → bậc 3**, tiếp tục tương tự. Đây là các mốc **đã được người dùng chọn**, không còn là ví dụ chưa chốt (§63).
- **Ví dụ chuyển bậc:** Nhà đang có **5 ô** thì chi phí xây thêm ô thứ **6** được xác định theo **bậc 1** (vì trước khi thêm đang có 5 ô); sau khi xây xong có **6 ô**, lần xây tiếp theo sử dụng **bậc 2**. Đây là hệ quả của quy tắc tính theo số ô **trước thao tác**, đã ghi tại §§62–63; không tự tính phí bổ sung hồi tố cho ô đã xây.
- Mốc được tính **riêng cho từng căn nhà**, áp dụng cho **nhà do Player tự xây** và **nhà có sẵn trên bản đồ** được phép cải tạo (§61). Các HouseCell của nhà khác không cộng vào tổng số ô của căn nhà đang mở rộng.
- **Không thay đổi quy tắc hoàn vật liệu tháo dỡ:** Một tỷ lệ hoàn trả chung mặc định **50%** và làm tròn xuống (§49–53); giá xây các ô cũ không tự tăng khi nhà lên bậc mới. Chi phí thực đã trả của từng ô và chính sách hoàn với ô nhà có sẵn chưa do Player trả nguyên liệu vẫn cần thiết kế riêng.
- **[ĐÃ TRẢ LỜI — MỤC 65]** Kiểu tăng là **theo tỷ lệ % khi chuyển bậc**. **[CHƯA CHỐT]** **tỷ lệ đã chọn 10% lũy tiến theo giá bậc trước** (§§66–67); lượng vật liệu cơ sở để thêm ô, cách làm tròn lượng nguyên liệu phải trả, giới hạn chi phí tối đa, số ô/layout nhà khởi đầu, có cho chỉnh khoảng cách mốc từ Inspector hay không. Không tự đặt mức tăng % hoặc số nguyên liệu.
- **[GỢI Ý KỸ THUẬT — CHƯA DUYỆT]** Sau khi kiểm tra hợp lệ, hệ thống có thể đọc số ô hiện tại và chọn bậc để lấy chi phí; mọi công thức, dữ liệu cấu hình và thao tác trừ vật liệu vẫn chưa được phê duyệt code Unity.

**[ĐÃ TRẢ LỜI — MỤC 65]** Người dùng chọn **tăng theo tỷ lệ % giữa các bậc**, không chọn số nguyên liệu cộng cố định hoặc bảng recipe riêng cho từng bậc. Đã chọn **10% lũy tiến trên giá bậc trước** tại §§66–67.

**Trạng thái:** Chỉ là lựa chọn trong **ý tưởng HouseCell đang cân nhắc**, chưa phê duyệt hệ thống xây nhà cho V1, chưa triển khai Unity và không sửa nhánh `main`, code gameplay hoặc roadmap.


## 65. Chi phí mở rộng HouseCell tăng theo tỷ lệ phần trăm ở mỗi bậc (31/10/2026)

**[LỰA CHỌN NGƯỜI DÙNG ĐÃ XÁC NHẬN TRONG Ý TƯỞNG HOUSECELL ĐANG CÂN NHẮC]** Người dùng chọn **“Tăng theo phần trăm mỗi bậc”**, không có ghi chú bổ sung, cho cơ chế chi phí vật liệu khi mở rộng nhà.

- **Quy tắc đã chọn:** Khi số HouseCell hiện có đưa căn nhà sang bậc chi phí cao hơn, chi phí xây thêm HouseCell ở bậc cao **tăng theo tỷ lệ phần trăm (%)**. Không dùng kiểu cộng thêm một số vật liệu cố định theo bậc và không chọn cấu hình một bảng recipe độc lập cho mỗi bậc làm nguyên tắc tăng giá.
- **Giữ nguyên khoảng bậc của §64:** 1–5 HouseCell hiện có = bậc 1; 6–10 = bậc 2; 11–15 = bậc 3; v.v. Bậc được xét theo **số ô trong chính căn nhà TRƯỚC khi thêm ô**: từ 5 lên 6 ô vẫn dùng giá bậc 1; từ 6 lên 7 mới dùng giá bậc 2. Trong cùng bậc, chi phí mở rộng không tăng chỉ vì thêm một ô. Quy tắc áp dụng cả nhà tự xây và nhà có sẵn được cải tạo (§61).
- **[ĐÃ TRẢ LỜI — §§65–76]** Giá HouseCell tăng theo **% lũy tiến của giá bậc trước**, mặc định **10%/bậc** và **chỉnh được trong Unity Inspector** (§76), không phải hằng số hard-code. Recipe bậc 1 mặc định **8 gỗ + 4 đá + 2 kim loại**, chỉnh được từng lượng trong Inspector (§73), chỉ làm tròn gần nhất khi thanh toán (đúng x,5 về số chẵn). **[CHƯA CHỐT]** Mốc 5 HouseCell/bậc có chỉnh Inspector được hay không, giá trần và cấu trúc cấu hình. Ví dụ 20% cũ không phải mặc định.
- **Không tính lại chi phí cũ:** Những HouseCell đã có không bị truy thu khi căn nhà tăng bậc. Hoàn nguyên liệu khi tháo hợp lệ vẫn sử dụng **một tỷ lệ chung mặc định 50%, làm tròn xuống** theo §§49–53; giá dùng để hoàn của ô nhà có sẵn chưa do Player trả nguyên liệu vẫn là vấn đề riêng chưa chốt.
- **Trạng thái:** Đây là lựa chọn **trong ý tưởng HouseCell đang cân nhắc**, KHÔNG phải xác nhận hệ thống xây nhà thuộc V1 hoặc đã triển khai/kiểm thử Unity. Không chỉnh `main`, bất kỳ nhánh gameplay, code, prefab, roadmap hay asset.

**[ĐÃ TRẢ LỜI — MỤC 66]** Người dùng đã chọn tính % **theo giá của bậc ngay trước**, tăng lũy tiến. Câu hỏi kế tiếp chuyển sang mức % cụ thể cho mỗi lần lên bậc.


## 66. Tính tăng giá HouseCell theo phần trăm lũy tiến từ bậc trước (31/10/2026)

**[LỰA CHỌN NGƯỜI DÙNG ĐÃ XÁC NHẬN TRONG Ý TƯỞNG HOUSECELL ĐANG CÂN NHẮC]** Người dùng chọn **“Tính phần trăm theo giá bậc trước (lũy tiến)”**, không có ghi chú bổ sung.

- **Quy tắc đã chọn:** Khi một căn nhà chuyển sang bậc chi phí mở rộng cao hơn, giá vật liệu cho HouseCell mới ở bậc đó được tăng theo **một tỷ lệ phần trăm của giá ở bậc ngay trước**. Đây là cách tính lũy tiến giữa các bậc, **không** cộng một tỷ lệ cố định dựa trên giá gốc bậc 1 ở mọi bậc. **[ĐÃ TRẢ LỜI — §67]** Phần trăm tăng cụ thể đã chọn là **10% mỗi bậc**.
- **Diễn giải toán học (đã xác định tại §§67–72):** Với `C1` là lượng giá nguyên liệu gốc bậc 1 của **từng loại gỗ, đá, kim loại** và mức tăng **r = 10%**, `C_bậc_n = C_bậc_(n-1) × 1,10` cho bậc n >= 2; giữ chi phí chưa làm tròn qua các bậc (§69), khi thanh toán thì làm tròn gần nhất và đúng x,5 làm tròn về số chẵn (§§68,70). **Chưa chốt số lượng C1 của mỗi loại**, nên không tự suy ra recipe thực tế.
- **Ví dụ CHỈ MINH HỌA, KHÔNG PHẢI GIÁ ĐÃ DUYỆT:** Nếu bậc 1 cần 10 gỗ và giả sử `r = 20%`, trước khi làm tròn thì bậc 2 = 12, bậc 3 = 14,4 và bậc 4 = 17,28 gỗ. Người dùng về sau đã chọn **10%** tại §67, nên ví dụ **20% này chỉ là minh họa lịch sử**, không phải tỷ lệ thực áp dụng; kết quả nguyên liệu lẻ chưa có quy tắc làm tròn/thu phí. Không ghi các con số ví dụ này thành recipe mặc định.
- **Giữ mốc bậc từ §64:** Dựa trên số HouseCell **hiện có trước lúc xây thêm** trong chính căn nhà: 1–5 ô = bậc 1, 6–10 ô = bậc 2, 11–15 ô = bậc 3, tiếp tục mỗi 5 ô. Nhà tự xây và nhà dựng sẵn trên bản đồ được cải tạo đều áp dụng. Trong cùng một bậc, giá của lần thêm HouseCell không tự tăng chỉ vì tăng một ô.
- **Không định giá lại HouseCell cũ:** Nguyên tắc hoàn vật liệu khi tháo dỡ HouseCell hợp lệ vẫn là một tỷ lệ chung **mặc định 50%, làm tròn xuống** (§§49–53); điều này **không** quyết định quy tắc làm tròn khi **trả chi phí xây**. Cách hoàn vốn cho ô nhà có sẵn trên map mà người chơi chưa từng trả vật liệu vẫn là vấn đề riêng chưa chốt.
- **[ĐÃ TRẢ LỜI — §67]** Mức tăng là **10% mỗi bậc**. **[ĐÃ TRẢ LỜI — §§68–69]** Chỉ làm tròn gần nhất khi Player thanh toán để xây, giữ chi phí thập phân xuyên suốt các bậc. **[CHƯA CHỐT]** Giá/nguyên liệu cơ sở; cách cấu hình thông số; **[ĐÃ TRẢ LỜI — §71]** Ô đầu tiên khởi tạo nhà dùng giá bậc 1; giá tối đa (nếu có) vẫn chưa chốt. **[ĐÃ TRẢ LỜI — §70]** Số đúng .5 được làm tròn về số chẵn gần nhất. Không tự quyết định những nội dung này.

**[ĐÃ TRẢ LỜI — §67]** Người dùng đã chọn **10% mỗi bậc**, tính lũy tiến theo giá bậc trước. Câu hỏi kế tiếp chuyển sang quy tắc làm tròn nguyên liệu phải trả khi giá xây là số lẻ.

**Trạng thái:** Đây chỉ là lựa chọn bên trong **ý tưởng HouseCell đang cân nhắc**, chưa phê duyệt tính năng xây nhà cho V1, chưa viết/test code Unity, không sửa `main`, gameplay, asset hoặc roadmap.


## 67. HouseCell tăng chi phí 10% lũy tiến mỗi bậc (31/10/2026)

**[LỰA CHỌN NGƯỜI DÙNG ĐÃ XÁC NHẬN TRONG Ý TƯỞNG HOUSECELL ĐANG CÂN NHẮC]** Người dùng chọn **10%**, không có ghi chú bổ sung, cho mức tăng chi phí xây thêm HouseCell ở **mỗi bậc**.

- **Mức tăng đã chọn:** Khi chuyển từ bậc k sang bậc k+1, lượng chi phí vật liệu của bậc cao được tăng **10% so với chi phí của bậc ngay trước**. Đây là mức **lũy tiến** theo §66, không phải lấy 10% của giá bậc 1 cộng cố định ở mọi bậc. Biểu thức giá **lý thuyết trước khi làm tròn**: `chiPhiBacN = chiPhiBac1 × (1.10)^(N-1)` với `N >= 1`; số vật liệu cơ sở ở bậc 1 chưa chọn; **§69 đã chọn chỉ làm tròn gần nhất khi Player thanh toán**, không làm tròn giữa các bậc. Không tự làm tròn trong mỗi bước nhân hoặc khi thanh toán cho đến khi người dùng chọn.
- **Giữ khoảng bậc §64:** Đếm số HouseCell **hiện có của chính căn nhà trước khi thêm ô mới**: 1–5 ô = bậc 1; 6–10 = bậc 2; 11–15 = bậc 3; ... Lần thêm từ 5 lên 6 ô vẫn trả theo bậc 1; từ 6 lên 7 mới theo bậc 2. Áp dụng cho nhà Player tự xây và nhà có sẵn trên bản đồ mà Player có thể cải tạo (§61). Không tính gộp các nhà khác, không tăng giá từng ô trong cùng bậc và không điều chỉnh giá hồi tố của HouseCell đã xây.
- **Ví dụ minh họa phép tính, KHÔNG phải recipe đã chốt:** Nếu bậc 1 dùng 10 gỗ thì với 10% lũy tiến: bậc 1 = 10; bậc 2 = 11; bậc 3 = 12,1; bậc 4 = 13,31 gỗ **trước khi làm tròn**. Những số 10 gỗ và vật liệu gỗ chỉ dùng để minh họa, không phải giá cơ sở đã duyệt. Không được thu số lượng item lẻ khi inventory dùng số nguyên mà chưa chọn cách làm tròn.
- **Phân biệt hoàn vật liệu tháo dỡ:** Giữ tỷ lệ hoàn vật liệu chung **mặc định 50%, làm tròn xuống** (§§49–53). **[ĐÃ TRẢ LỜI — §68]** Nguyên liệu phải trả để **XÂY** được **làm tròn gần nhất** (không dùng quy tắc làm tròn xuống của hoàn vật liệu); **[ĐÃ TRẢ LỜI — §69]** chỉ làm tròn lúc thanh toán và giữ nguyên phần thập phân qua các bậc; chưa chọn cách xử lý trường hợp đúng .5. Với ô dựng sẵn trên map mà Player chưa trả tiền nguyên liệu xây, cách xác định vật liệu hoàn trả vẫn chưa chốt.
- **[ĐÃ TRẢ LỜI — §§72–76]** Recipe bậc 1 mặc định **8 gỗ + 4 đá + 2 kim loại**, từng lượng chỉnh được trong Inspector (§73). Hệ số tăng giá lũy tiến **mặc định 10%/bậc cũng chỉnh được trong Inspector (§76)**. **[CHƯA CHỐT]** Giới hạn giá (nếu có), quyền chỉnh Inspector đối với **mốc 5 ô/bậc**, cách cấu hình chính xác. HouseCell đầu tiên dùng giá bậc 1 (§71); làm tròn gần nhất khi thanh toán, x,5 về số chẵn (§§68–70).

**[ĐÃ TRẢ LỜI — §68]** Người dùng chọn **làm tròn gần nhất** cho chi phí vật liệu xây. Câu hỏi tiếp theo: **làm tròn mỗi bậc** hay **giữ số tính lũy tiến đầy đủ và chỉ làm tròn khi thanh toán**?

**Trạng thái:** Chỉ ghi nhận quy tắc trong **ý tưởng HouseCell đang cân nhắc**, chưa duyệt hệ thống xây nhà cho V1, chưa triển khai/kiểm thử Unity, không chỉnh gameplay, tài sản game, `main`, nhánh feature hoặc roadmap.


## 68. Làm tròn gần nhất đối với chi phí nguyên liệu khi xây HouseCell (31/10/2026)

**[LỰA CHỌN NGƯỜI DÙNG ĐÃ XÁC NHẬN TRONG Ý TƯỞNG HOUSECELL ĐANG CÂN NHẮC]** Người dùng chọn **“Làm tròn gần nhất”**, không có ghi chú bổ sung, đối với chi phí nguyên liệu **phải trả khi xây** HouseCell mà công thức 10% lũy tiến (§§65–67) cho ra số lẻ.

- **Quy tắc đã chọn:** Với số nguyên liệu thuộc từng loại trong chi phí xây HouseCell, lượng phải trả bằng **số nguyên gần nhất** từ số lượng tính được. Ví dụ: **12,1 → 12**; **12,7 → 13**. Không tự làm tròn luôn lên hay luôn xuống cho các chi phí xây. Vật liệu và công thức gốc của HouseCell bậc 1 vẫn CHƯA CHỐT.
- **Đừng nhầm với tháo dỡ:** Khi **THÁO DỠ**, quy tắc khác đã xác nhận từ §§49–53 vẫn giữ nguyên: hoàn trả một tỷ lệ chung mặc định **50% và luôn làm tròn xuống**. Việc lựa chọn làm tròn gần nhất chỉ áp dụng **xây/thu phí**, không sửa cách hoàn vật liệu hay tính lại nguyên liệu các HouseCell đã xây trước đó.
- **Giữ tăng giá:** Mỗi bậc chi phí HouseCell tăng **10% so với bậc ngay trước (lũy tiến)**; các bậc cách nhau **5 HouseCell đã có trong chính căn nhà**, tính trước khi đặt thêm ô (§§64–67). Áp dụng cả nhà tự xây và nhà có sẵn có thể mở rộng. Giữ nhất quán số bậc và không tự đổi giá HouseCell cũ.
- **[ĐÃ TRẢ LỜI — §69]** **Giữ giá trị lý thuyết đầy đủ phần thập phân xuyên suốt các bậc**, chỉ **làm tròn gần nhất tại lần xây/thu nguyên liệu**; không làm tròn sau từng bậc rồi lấy số đã làm tròn làm giá bậc tiếp theo. **[ĐÃ TRẢ LỜI — §70]** Khi chi phí thanh toán đúng .5, làm tròn về **số nguyên chẵn gần nhất** (12,5 → 12; 13,5 → 14). Danh sách vật liệu/chi phí cơ sở, giá khởi đầu, giới hạn giá và cách hoàn vật liệu cho ô nhà có sẵn trên map chưa được duyệt.

**[ĐÃ TRẢ LỜI — §69]** Giữ giá tính chính xác qua các bậc và **chỉ làm tròn gần nhất khi Player thực sự thanh toán để xây HouseCell**. Câu hỏi tiếp theo: xử lý trường hợp nguyên liệu có phần lẻ đúng **0,5**.

**Trạng thái:** Lựa chọn trong **ý tưởng HouseCell còn đang cân nhắc**, không phải tính năng được duyệt V1, chưa triển khai Unity; không thay đổi gameplay, prefab, asset, roadmap hoặc bất kỳ nhánh nào ngoài tài liệu được cho phép ở `ai-context`.


## 69. Chỉ làm tròn chi phí xây HouseCell khi Player thanh toán (31/10/2026)

**[LỰA CHỌN NGƯỜI DÙNG ĐÃ XÁC NHẬN TRONG Ý TƯỞNG HOUSECELL ĐANG CÂN NHẮC]** Người dùng chọn **“Chỉ làm tròn khi thanh toán”**, không có ghi chú bổ sung, cho phép tính nguyên liệu xây HouseCell theo tỷ lệ **10% lũy tiến**.

- **Giữ số liệu chưa làm tròn qua mọi bậc:** Công thức giá lý thuyết của loại nguyên liệu ở bậc n là **`C_n = C_1 × 1,10^(n−1)`**, với n là bậc tính từ số HouseCell đang có **trước khi xây thêm**. **Không** làm tròn giá ở bậc n−1 trước khi nhân 1,10 để tính bậc n. Chỉ khi Player **thực sự thanh toán xây một HouseCell mới**, số nguyên liệu phải trả của **từng loại** mới được làm tròn **đến số nguyên gần nhất** theo §68. Việc dùng số thập phân đủ độ chính xác là **quy tắc thiết kế**, không quyết định kiểu dữ liệu số/độ chính xác kỹ thuật cụ thể của code Unity.
- **Ví dụ để hiểu quy tắc, KHÔNG phải recipe đã chốt:** Nếu chi phí bậc 1 là 12 gỗ thì giá lý thuyết bậc 2 là 13,2 gỗ (thanh toán 13); bậc 3 tính từ **13,2 × 1,10 = 14,52**, nên thanh toán **15** gỗ, không lấy 13 đã làm tròn nhân 1,10 để ra 14,3 rồi thanh toán 14. Giá gốc 12 gỗ chỉ là ví dụ, chưa phải chi phí khởi đầu được phê duyệt.
- **Giữ mốc và phạm vi:** Chi phí mở rộng chuyển bậc **mỗi 5 HouseCell đã có trong chính căn nhà** (§64), tính theo số ô trước khi thêm mới. Nhà tự xây và nhà có sẵn trên bản đồ được phép cải tạo theo cùng nguyên tắc. Không tính gộp số HouseCell từ nhà khác, không tự áp tăng giá cho HouseCell cũ.
- **Phân biệt với hoàn vật liệu khi tháo dỡ:** Quy tắc hoàn vật liệu chung **mặc định 50% và luôn làm tròn xuống** (§§49–53) **không thay đổi**. Quy tắc làm tròn gần nhất chỉ khi thanh toán xây không được áp ngược vào vật liệu được hoàn khi tháo.
- **[ĐÃ TRẢ LỜI — §70]** Khi số nguyên liệu phải trả có phần thập phân **đúng 0,5**, làm tròn về số chẵn gần nhất (12,5 → 12; 13,5 → 14). **[CHƯA CHỐT]** Chi phí nguyên liệu cơ sở, danh sách vật liệu, **[ĐÃ TRẢ LỜI — §71]** HouseCell đầu tiên dùng giá bậc 1; giá trần/Inspector và hoàn vật liệu nhà đặt sẵn chưa do Player thanh toán.

**[ĐÃ TRẢ LỜI — §70]** Chọn **làm tròn về số nguyên chẵn gần nhất** khi giá thanh toán có phần thập phân đúng 0,5. Câu hỏi kế tiếp chuyển sang chi phí HouseCell đầu tiên để tạo nhà mới.

**Trạng thái:** Chỉ là quyết định trong ý tưởng HouseCell đang cân nhắc, **chưa duyệt V1 hoặc triển khai Unity**. Không sửa gameplay, prefab, `main`, các nhánh feature hay roadmap.


## 70. Làm tròn về số chẵn gần nhất khi giá xây HouseCell có đuôi đúng 0,5 (31/10/2026)

**[LỰA CHỌN NGƯỜI DÙNG ĐÃ XÁC NHẬN TRONG Ý TƯỞNG HOUSECELL ĐANG CÂN NHẮC]** Người dùng chọn **“Làm tròn về số chẵn gần nhất khi đúng 0,5”**, không có ghi chú bổ sung.

- **Quy tắc đã chọn (half-to-even):** Khi số lượng nguyên liệu cần **THANH TOÁN ĐỂ XÂY** HouseCell được tính ra đúng ở giữa hai số nguyên (phần thập phân chính xác bằng **0,5**), lấy **số nguyên chẵn gần nhất**: **12,5 → 12**, **13,5 → 14**, **14,5 → 14**, **15,5 → 16**. Không hiểu đây là luôn làm tròn xuống hoặc luôn làm tròn lên. Với các phần lẻ khác, tiếp tục làm tròn số nguyên gần nhất theo §68.
- **Chỉ làm tròn ở bước thanh toán (§69):** Giữ **chi phí tính toán chưa làm tròn** qua các bậc tăng 10% lũy tiến; quy tắc half-to-even chỉ được áp dụng cho **lượng nguyên liệu thực tế cần trừ của từng loại khi Player xây ô mới**. Không dùng số đã làm tròn tại bậc trước để tính bậc sau. Mức tăng vẫn là **10% theo giá bậc trước**, đổi bậc sau mỗi 5 HouseCell đang có trong chính căn nhà trước lúc xây ô mới (§§64–67).
- **Phân biệt tháo dỡ:** Hoàn trả vật liệu tháo HouseCell hợp lệ vẫn theo tỷ lệ chung **mặc định 50%, luôn làm tròn xuống** (§§49–53). Quy tắc half-to-even của chi phí xây **không thay thế** quy tắc này. Không tính lại giá nguyên liệu HouseCell cũ khi nhà đổi bậc.
- **Áp dụng:** Cùng quy tắc cho việc thêm HouseCell ở nhà Player tự xây và nhà có sẵn trên map được phép cải tạo (§61). Đây chỉ là một quyết định trong **ý tưởng HouseCell**, chưa phê duyệt cho V1 hoặc triển khai/kiểm thử Unity.
- **[ĐÃ TRẢ LỜI — §§71–73]** HouseCell đầu tiên khởi tạo nhà khi có 0 ô dùng **recipe bậc 1 mặc định 8 gỗ + 4 đá + 2 kim loại**; ba lượng này phải **chỉnh được riêng trong Unity Inspector**. **[ĐÃ TRẢ LỜI — §74]** HouseCell dựng sẵn chưa do Player trả nguyên liệu được hoàn 50% giá bậc 1, làm tròn xuống. **[CHƯA CHỐT]** Giá trần và cấu trúc Inspector cụ thể. **[ĐÃ TRẢ LỜI — §75]** Nếu sửa số lượng trong Inspector thì hoàn ô dựng sẵn theo **recipe bậc 1 hiện tại lúc tháo**.

**[ĐÃ TRẢ LỜI — §71]** HouseCell đầu tiên khởi tạo nhà mới dùng **giá nguyên liệu bậc 1**, giống các ô được thêm vào nhà ở bậc 1. Câu hỏi tiếp theo chuyển sang **loại nguyên liệu** dùng trong recipe cơ sở.

**Trạng thái:** Ghi nhận trong ý tưởng HouseCell vẫn đang cân nhắc, chưa duyệt V1; không chỉnh gameplay, code Unity, prefab, asset, roadmap, `main` hoặc nhánh gameplay khác.


## 71. HouseCell đầu tiên khởi tạo nhà mới dùng giá nguyên liệu bậc 1 (31/10/2026)

**[LỰA CHỌN NGƯỜI DÙNG ĐÃ XÁC NHẬN TRONG Ý TƯỞNG HOUSECELL ĐANG CÂN NHẮC]** Người dùng chọn **“Giá bậc 1”**, không có ghi chú bổ sung, đối với HouseCell đầu tiên dùng để tạo một căn nhà mới đang có **0 HouseCell**.

- **Quy tắc được chọn:** Khi Player xây **HouseCell đầu tiên để tạo nhà mới**, phải thanh toán **recipe bậc 1**, không miễn phí, không có giá riêng cho ô đầu tiên. **[ĐÃ TRẢ LỜI — §73]** Recipe bậc 1 mặc định là **8 gỗ + 4 đá + 2 kim loại** và các số lượng chỉnh được qua Unity Inspector khi triển khai. Chưa xác minh item tương ứng trong code.
- **Không thay đổi cách chia bậc đã chốt (§64):** Đối với các lần **mở rộng nhà đã tồn tại**, chi phí vẫn được xét theo **số HouseCell hiện có của chính căn nhà trước thao tác**: 1–5 ô là bậc 1, 6–10 ô là bậc 2, 11–15 ô là bậc 3, v.v. Quy định giá bậc 1 cho lần tạo ô đầu tiên khi căn nhà chưa tồn tại (0 ô) là **trường hợp khởi tạo riêng**, không phải thay mốc 1–5 thành 0–5 cho mọi phép tính. Sau khi đặt ô đầu tiên, nhà có 1 HouseCell; thêm ô tiếp theo dùng giá bậc 1 theo quy tắc thường. Quy tắc về vị trí hợp lệ, tường/mái/cửa, liên thông và tháo dỡ vẫn theo các mục HouseCell trước đây.
- **Giữ nguyên công thức giá và làm tròn (§§65–70):** Giá mở rộng tăng **10% lũy tiến qua mỗi bậc**, giữ giá tính toán chưa làm tròn xuyên các bậc; chỉ làm tròn gần nhất đối với **số nguyên liệu phải thanh toán của từng loại** khi xây; trường hợp đúng x,5 chọn **số nguyên chẵn gần nhất (half-to-even)**. Chi phí của ô đã xây không được tăng hồi tố khi nhà lớn lên.
- **Giữ phân biệt tháo dỡ:** Hoàn vật liệu HouseCell hợp lệ vẫn theo một tỷ lệ chung **mặc định 50%**, **luôn làm tròn xuống** (§§49–53). Quy tắc áp dụng giá bậc 1 cho ô mới không tự quyết định giá hoàn của các ô trong căn nhà dựng sẵn trên bản đồ chưa từng do Player trả nguyên liệu.
- **[ĐÃ TRẢ LỜI — §§72–73]** Recipe bậc 1 cần **8 gỗ + 4 đá + 2 kim loại**, ba lượng này **chỉnh được từ Unity Inspector** khi triển khai. **[ĐÃ TRẢ LỜI — §74]** HouseCell có sẵn chưa do Player trả được hoàn 50% giá bậc 1. **[CHƯA CHỐT]** Giá trần, cách cấu hình cụ thể và xử lý khi recipe Inspector đã thay đổi.

**[ĐÃ TRẢ LỜI — §72]** Người dùng chọn **gỗ, đá và kim loại** cho recipe bậc 1. Câu hỏi tiếp theo sẽ chọn **số lượng từng loại** cho một HouseCell bậc 1.

**Trạng thái:** Chỉ ghi nhận lựa chọn trong ý tưởng đang thiết kế, **chưa duyệt V1 và chưa triển khai/kiểm thử Unity**, không sửa `main`, code gameplay, prefab, assets, roadmap hoặc các nhánh gameplay.


## 72. Recipe chi phí HouseCell bậc 1 dùng gỗ, đá và kim loại (31/10/2026)

**[LỰA CHỌN NGƯỜI DÙNG ĐÃ XÁC NHẬN TRONG Ý TƯỞNG HOUSECELL ĐANG CÂN NHẮC]** Người dùng chọn **“Gỗ, đá và kim loại”**, không có ghi chú bổ sung, cho **các loại nguyên liệu của recipe xây HouseCell bậc 1**.

- **Ba loại nguyên liệu đã chọn:** (1) **Gỗ**, (2) **Đá**, (3) **Kim loại**. Một HouseCell xây mới ở **bậc 1** cần cả ba loại nguyên liệu này. Đây là **loại nguyên liệu**, **chưa phải số lượng** hoặc xác nhận ba loại item cụ thể đã tồn tại/hoạt động trong code Inventory Unity; cách đặt tên, phân loại resource và ID item khi triển khai phải kiểm tra theo dự án thực tế.
- **Áp dụng chung (§71):** HouseCell đầu tiên khởi tạo một căn nhà mới khi nhà có 0 ô và mọi HouseCell được thêm khi nhà đang có 1–5 ô cùng dùng **recipe bậc 1 có ba nguyên liệu gỗ, đá, kim loại**. Không thiết lập chi phí riêng cho ô đầu tiên, không miễn phí.
- **Tăng giá ở các bậc cao hơn (§§64–70):** Bậc chi phí được tính theo số HouseCell hiện có **trong chính căn nhà trước khi thêm ô mới** (1–5 = bậc 1, 6–10 = bậc 2, 11–15 = bậc 3, ...); tăng **10% lũy tiến dựa trên chi phí lý thuyết của bậc trước** cho từng loại nguyên liệu. Chỉ làm tròn số lượng mỗi loại **tại lúc thanh toán**, đến **số nguyên gần nhất**, đúng phần lẻ **0,5** làm tròn về **số nguyên chẵn gần nhất (half-to-even)**. Không tăng hồi tố cho các ô cũ; nhà tự xây và nhà có sẵn trên bản đồ đều có thể mở rộng theo các quy tắc HouseCell đã chọn.
- **Hoàn vật liệu khi tháo dỡ (§§49–53,74):** Một tỷ lệ chung mặc định **50%**, làm tròn **xuống** theo từng loại nguyên liệu. **[ĐÃ TRẢ LỜI — §74]** Ô có sẵn trên map mà Player chưa trả nguyên liệu được hoàn theo **50% recipe bậc 1**, mặc định 4 gỗ + 2 đá + 1 kim loại. **[ĐÃ TRẢ LỜI — §75]** Dùng **recipe bậc 1 hiện tại trong Inspector ở thời điểm tháo**.
- **[ĐÃ TRẢ LỜI — §73]** Chi phí recipe bậc 1 mặc định: **8 gỗ + 4 đá + 2 kim loại** cho một HouseCell; số lượng **cả ba nguyên liệu phải chỉnh được trong Unity Inspector**, không hard-code. Chưa chốt giá trần và cấu trúc dữ liệu cấu hình kỹ thuật.

**[ĐÃ TRẢ LỜI — §73]** Chi phí một HouseCell bậc 1 là **8 gỗ, 4 đá, 2 kim loại**, có thể **chỉnh riêng từng số lượng trong Unity Inspector** theo ghi chú người dùng. Câu hỏi tiếp theo chuyển sang quy tắc hoàn vật liệu ô HouseCell dựng sẵn trên map chưa do Player thanh toán.

**Trạng thái:** Chỉ là lựa chọn trong **ý tưởng HouseCell đang cân nhắc**, không có nghĩa HouseCell đã duyệt V1 hay đã được triển khai/kiểm thử Unity. Không sửa `main`, gameplay, prefab, asset hoặc roadmap.


## 73. Recipe HouseCell bậc 1 mặc định 8 gỗ, 4 đá, 2 kim loại và chỉnh được trong Inspector (31/10/2026)

**[LỰA CHỌN NGƯỜI DÙNG ĐÃ XÁC NHẬN TRONG Ý TƯỞNG HOUSECELL ĐANG CÂN NHẮC]** Người dùng chọn **“8 gỗ, 4 đá, 2 kim loại”**, và ở lời nhắn bổ sung mới nhất nói rõ **“tôi muốn có thể chỉnh ở inspector”**. Phải ghi nhận **cả số lượng và quyền chỉnh Inspector**; ghi chú mới nhất có ưu tiên hơn ghi chú “Không có” của lựa chọn trước.

- **Giá cơ sở MẶC ĐỊNH của một HouseCell bậc 1:** **8 đơn vị gỗ + 4 đơn vị đá + 2 đơn vị kim loại**. Đây là recipe bậc 1 đã được chọn, không còn là một ví dụ. Cần cả ba loại nguyên liệu được chọn ở §72. Chưa khẳng định các item này đã tồn tại trong hệ thống Inventory hoặc Unity.
- **YÊU CẦU INSPECTOR (§§73,76–77):** Khi triển khai, **cả ba số lượng gỗ/đá/kim loại bậc 1 (mặc định 8/4/2), tỷ lệ tăng lũy tiến mỗi bậc (mặc định 10%) và mốc chuyển bậc (mặc định 5 ô)** đều phải có thể chỉnh trong Unity Inspector, không hard-code. Theo §77, **mọi số liệu cân bằng gameplay** người dùng đưa ra có cùng tính chất mặc định có thể chỉnh; không hỏi lại từng số. Cách tổ chức cấu hình kỹ thuật và kiểm tra input chưa được chốt.
- **Ô đầu tiên và ô mở rộng (§§61,64,71):** HouseCell **đầu tiên để khởi tạo nhà mới** từ 0 ô cũng dùng giá bậc 1; nhà đang có **1–5 HouseCell** trước thao tác thêm ô cũng dùng giá bậc 1, **6–10** dùng bậc 2, **11–15** dùng bậc 3, v.v. Tính riêng trên căn nhà đang xây; nhà có sẵn trên bản đồ cũng được cải tạo theo quy tắc này.
- **Tăng giá từng loại nguyên liệu (§§65–70):** Chi phí lý thuyết của một loại ở bậc n = `soLuongCoSoInspector × 1.10^(n-1)`. Tăng **10% lũy tiến** từ giá bậc trước. **Không làm tròn trong quá trình chuyển bậc**; chỉ lúc Player thanh toán để xây mới làm tròn đến số nguyên gần nhất, x,5 về số chẵn gần nhất (half-to-even). Không tăng hồi tố chi phí HouseCell đã xây.
- **Hoàn vật liệu tháo dỡ (§§49–53):** Một tỷ lệ hoàn trả chung mặc định **50%**, làm tròn **xuống từng loại** dựa trên cơ sở chi phí đã trả hợp lệ, giữ nguyên. **[ĐÃ TRẢ LỜI — §74]** HouseCell dựng sẵn trên map mà Player chưa từng trả chi phí xây **hoàn 50% giá bậc 1**, mặc định **4 gỗ + 2 đá + 1 kim loại**, làm tròn xuống từng loại. Không coi là có lịch sử thanh toán thực; đây là **cơ sở hoàn quy ước**. **[ĐÃ TRẢ LỜI — §75]** Khi Inspector được chỉnh, dùng **recipe bậc 1 HIỆN TẠI tại lúc tháo**, không dùng mặc định cũ.
- **[ĐÃ TRẢ LỜI — §§76–77]** Tỷ lệ tăng mặc định **10%/bậc** và mốc mặc định **5 HouseCell/bậc** đều **chỉnh được trong Unity Inspector**. Áp dụng nguyên tắc chung: tất cả các số liệu phục vụ cân bằng gameplay là mặc định chỉnh được; không hỏi từng số. **[CHƯA CHỐT]** Cấu trúc lưu và xác thực giá trị cấu hình, giá trần, hành vi đổi cấu hình trong khi chơi.

**[ĐÃ TRẢ LỜI — §74]** Người dùng chọn **hoàn 50% giá vật liệu bậc 1** khi tháo hợp lệ HouseCell đặt sẵn trên map chưa do Player xây/trả nguyên liệu. Câu hỏi tiếp theo: khi Inspector đổi giá bậc 1, hoàn theo **recipe hiện tại** hay **recipe mặc định ban đầu**?

**Trạng thái:** HouseCell vẫn chỉ là ý tưởng đang cân nhắc, chưa duyệt cho V1, chưa triển khai/test Unity; không thay đổi `main`, gameplay, prefab, assets hoặc roadmap.


## 74. Tháo HouseCell dựng sẵn trên bản đồ được hoàn 50% giá nguyên liệu bậc 1 (31/10/2026)

**[LỰA CHỌN NGƯỜI DÙNG ĐÃ XÁC NHẬN TRONG Ý TƯỞNG HOUSECELL ĐANG CÂN NHẮC]** Người dùng chọn **“Hoàn 50% giá bậc 1”**, không có ghi chú bổ sung, cho trường hợp tháo hợp lệ **HouseCell thuộc nhà có sẵn trên bản đồ** mà **Player chưa từng trả nguyên liệu để xây HouseCell đó**.

- **Quy tắc đã chọn:** Khi thao tác **tháo dỡ hợp lệ** đối với ô HouseCell vốn dựng sẵn trên map, không có lịch sử Player từng thanh toán chi phí xây ô này, Player **vẫn nhận lại vật liệu bằng 50% chi phí recipe bậc 1**. Đây là cách xác định **cơ sở hoàn quy ước** cho ô đặt sẵn; **không** mặc định Player đã mua/xây ô đó hoặc ghi giả lịch sử chi phí. Không dùng giá mở rộng thuộc bậc lớn hơn theo tổng kích thước hiện tại của nhà để định giá hoàn cho ô vốn dựng sẵn.
- **Số lượng mặc định theo §73:** Recipe bậc 1 mặc định **8 gỗ + 4 đá + 2 kim loại**. Nếu dùng giá mặc định này và tỷ lệ hoàn được chọn **50%**, một HouseCell dựng sẵn được tháo hợp lệ sẽ hoàn **4 gỗ + 2 đá + 1 kim loại**. Các số là **kết quả đã chọn theo giá mặc định**, không phải mức hoàn riêng độc lập với recipe bậc 1. Phần trăm hoàn và thao tác làm tròn tuân theo quy tắc chung tháo HouseCell (§§49–53): tỷ lệ chung mặc định 50%, **làm tròn xuống** từng loại; không dùng quy tắc làm tròn gần nhất/half-to-even của chi phí xây.
- **Phạm vi:** Chỉ quy định **hoàn vật liệu của HouseCell đặt sẵn chưa do Player thanh toán**. Với ô Player xây, tiếp tục nguyên tắc hoàn theo cơ sở chi phí xây hợp lệ và tỷ lệ chung từ §§49–53; không hồi tố tăng giá các HouseCell đã xây. Không ảnh hưởng quy định tháo hợp lệ, vật dụng được thu hồi, cách đưa đồ vào Inventory trước và làm rơi phần dư gần vị trí tháo khi tràn, đã ghi trong các mục HouseCell trước.
- **[ĐÃ TRẢ LỜI — §75]** Khi sửa số lượng gỗ/đá/kim loại của recipe bậc 1 trong Unity Inspector (§73), việc hoàn vật liệu ô dựng sẵn được tính từ **recipe bậc 1 đang cấu hình ngay thời điểm tháo**, **không** khóa ở mặc định 8/4/2 hoặc lấy snapshot lúc đặt map. Với giá hiện tại 10/6/4 và mức hoàn 50%, hoàn 5/3/2. Vẫn làm tròn xuống từng loại (§§49–53). **[CHƯA CHỐT]** Nếu tỷ lệ hoàn chung được cân bằng khác 50% về sau thì cách diễn giải riêng yêu cầu “hoàn 50%” cho ô dựng sẵn chưa được chốt bổ sung; không tự lập tỷ lệ độc lập mới.
- **Trạng thái:** Đây vẫn chỉ là một quyết định trong **ý tưởng HouseCell đang cân nhắc**, **chưa được duyệt cho V1** và chưa triển khai/kiểm thử Unity. Không chỉnh `main`, nhánh gameplay, prefab, asset hoặc roadmap.

**[ĐÃ TRẢ LỜI — §75]** Khi tháo hợp lệ HouseCell dựng sẵn chưa từng do Player trả nguyên liệu, dùng **giá recipe bậc 1 hiện tại trong Unity Inspector** làm cơ sở hoàn 50%. Câu hỏi kế tiếp chuyển sang khả năng chỉnh **tỷ lệ tăng giá 10% mỗi bậc trong Inspector**.


## 75. Hoàn vật liệu HouseCell dựng sẵn theo recipe bậc 1 hiện tại trong Unity Inspector (31/10/2026)

**[LỰA CHỌN NGƯỜI DÙNG ĐÃ XÁC NHẬN TRONG Ý TƯỞNG HOUSECELL ĐANG CÂN NHẮC]** Người dùng chọn **“Theo giá Inspector hiện tại”**, không có ghi chú bổ sung. Áp dụng cho việc tháo hợp lệ một **HouseCell được dựng sẵn trên bản đồ mà Player chưa từng trả nguyên liệu xây**, tiếp nối §74.

- **Cơ sở hoàn đã chọn:** Khi tháo hợp lệ loại HouseCell dựng sẵn chưa được Player thanh toán, đọc **recipe nguyên liệu bậc 1 đang được cấu hình trong Unity Inspector tại thời điểm tháo**, sau đó hoàn **50% của số lượng mỗi loại và làm tròn xuống từng loại** theo quy tắc tháo dỡ §§49–53,74. Không cố định ở những giá trị mặc định ban đầu và không dùng snapshot giá tại lúc khởi tạo/đặt ô bản đồ cho trường hợp này.
- **Ví dụ dựa trên các giá trị đã chọn và tình huống điều chỉnh Inspector:** Giá mặc định bậc 1 **8 gỗ + 4 đá + 2 kim loại** (§73) → hoàn **4 gỗ + 2 đá + 1 kim loại**. Nếu người phát triển chỉnh recipe trong Inspector thành **10 gỗ + 6 đá + 4 kim loại** (giá giả định để minh họa, KHÔNG phải recipe mặc định mới) → hoàn **5 gỗ + 3 đá + 2 kim loại**. Nếu số lượng chia đôi có phần lẻ, dùng **làm tròn xuống** khi hoàn; không áp dụng làm tròn gần nhất/half-to-even của chi phí XÂY.
- **Phạm vi giới hạn:** Quy tắc lấy recipe Inspector hiện tại chỉ được xác nhận cho **HouseCell dựng sẵn trên map chưa từng được Player xây/trả nguyên liệu**. Các HouseCell **do Player đã xây** vẫn giữ quy tắc hoàn theo cơ sở chi phí xây/thu phí của từng ô (§§49–53), **không tự định giá lại ô cũ** khi kích thước nhà tăng hoặc khi đổi số liệu mặc định trong Inspector. Các quy tắc tháo hợp lệ, thu đồ vào Inventory trước và làm rơi phần dư nếu tràn không đổi.
- **Giữ cấu hình giá xây (§§64–73):** Nhà mới từ 0 ô xây HouseCell đầu tiên dùng recipe bậc 1; các lần mở rộng xét số ô HouseCell đang có trong chính nhà **trước khi thêm**: 1–5 → bậc 1, 6–10 → bậc 2, 11–15 → bậc 3, v.v. Chi phí gỗ/đá/kim loại tăng **10% lũy tiến giữa các bậc**, giữ số thập phân xuyên bậc, **chỉ làm tròn gần nhất khi Player thanh toán**, đúng x,5 → số chẵn gần nhất. Recipe bậc 1 mặc định **8/4/2**, số lượng từng loại **phải chỉnh được riêng trong Unity Inspector**.
- **[ĐÃ TRẢ LỜI — §§76–77]** Tỷ lệ tăng **10% mỗi bậc** và mốc **5 HouseCell/bậc** đều là **giá trị mặc định chỉnh được trong Unity Inspector**, như mọi thông số cân bằng gameplay khác. **[CHƯA CHỐT]** Giá trần, giới hạn nhập liệu và chính sách nếu sửa thông số khi ván chơi đang diễn ra; không đặt câu hỏi lặp Inspector.

**[ĐÃ TRẢ LỜI — §76]** Người dùng chọn **cho chỉnh tỷ lệ tăng lũy tiến trong Inspector**, mặc định **10%/bậc**. Câu hỏi tiếp theo chuyển sang khả năng chỉnh **mốc 5 HouseCell mỗi bậc**.

**Trạng thái:** HouseCell vẫn chỉ là **ý tưởng đang cân nhắc**, chưa duyệt triển khai cho V1 và chưa được viết/test trong Unity; không chỉnh `main`, nhánh gameplay, scripts, prefabs, assets hoặc roadmap.


## 76. Cho phép chỉnh tỷ lệ tăng giá HouseCell mỗi bậc trong Unity Inspector, mặc định 10% (31/10/2026)

**[LỰA CHỌN NGƯỜI DÙNG ĐÃ XÁC NHẬN TRONG Ý TƯỞNG HOUSECELL ĐANG CÂN NHẮC]** Người dùng chọn **“Cho chỉnh trong Inspector”**, không có ghi chú bổ sung, cho **tỷ lệ tăng giá lũy tiến theo bậc HouseCell**.

- **Quy tắc mới đã chốt:** Tỷ lệ tăng giá nguyên liệu **mặc định 10% mỗi lần căn nhà chuyển bậc chi phí** (§67), nhưng **bắt buộc điều chỉnh được trong Unity Inspector khi triển khai**, để cân bằng (ví dụ đổi sang 5%, 15%, 20% theo cấu hình của người phát triển). Không hard-code tỷ lệ 10% như một hằng số không thể sửa. Chưa lựa chọn component, ScriptableObject, vị trí Inspector hay giới hạn min/max hợp lệ cho trường này; không tự ấn định.
- **Tăng giá theo giá bậc trước (§§65–69):** Nếu `rInspector` là tỷ lệ đang cấu hình (ví dụ mặc định `0.10` tương ứng 10%), với từng loại nguyên liệu, giá lý thuyết bậc n = `SoLuongVatLieuBac1Inspector × (1 + rInspector)^(n−1)`; giữ giá chưa làm tròn xuyên suốt các bậc. **Chỉ khi Player thực sự thanh toán xây HouseCell**, mới làm tròn lượng nguyên liệu của từng loại tới số nguyên gần nhất, các trường hợp đúng x,5 làm tròn về số nguyên chẵn gần nhất (§§68–70).
- **Giữ nguyên các quyết định khác:** Recipe cơ sở bậc 1 mặc định **8 gỗ + 4 đá + 2 kim loại** và **chỉnh riêng từng lượng trong Inspector** (§§72–73). HouseCell đầu tiên tạo nhà từ 0 ô phải trả recipe bậc 1 (§71). Mốc chuyển bậc hiện tại **mỗi 5 HouseCell đã có trong chính căn nhà trước khi xây thêm**: 1–5 = bậc 1, 6–10 = bậc 2, 11–15 = bậc 3,... (§64). Hiện **CHƯA CHỐT** mốc 5 ô/bậc có chỉnh Inspector được hay không. Không định giá lại chi phí lịch sử của ô Player đã xây khi giá thay đổi.
- **Phân biệt hoàn nguyên liệu:** Hoàn vật liệu khi tháo hợp lệ giữ **một tỷ lệ chung mặc định 50%, làm tròn xuống từng loại** (§§49–53). Nhà dựng sẵn trên map, ô mà Player chưa trả chi phí, được hoàn dựa trên **recipe bậc 1 HIỆN TẠI trong Inspector vào thời điểm tháo** (§§74–75); không dựa theo bậc giá cao hơn hoặc lịch sử giá tưởng tượng. Việc đổi tỷ lệ tăng giá Inspector không tự khiến các ô dựng sẵn được hoàn theo bậc mở rộng cao hơn.
- **[ĐÃ TRẢ LỜI — §77]** Mốc số HouseCell chuyển bậc **mặc định 5**, nhưng **chỉnh được trong Inspector**. Tất cả giá trị cân bằng gameplay do người dùng xác nhận đều là mặc định và chỉnh được trong Inspector; **không hỏi lại từng tham số**. Chưa chốt biên độ nhập hợp lệ, giá trần, kiến trúc cấu hình và tác động khi điều chỉnh trong ván chơi.

**[ĐÃ TRẢ LỜI — §77]** Mốc **5 HouseCell/bậc là giá trị mặc định chỉnh được trong Unity Inspector**. Ghi chú của người dùng khẳng định **mọi con số cân bằng đều chỉnh được**; AI không được hỏi đi hỏi lại vấn đề này. Câu tiếp theo về UX hiển thị chi phí/thiếu nguyên liệu trước xây HouseCell.

**Trạng thái:** Ghi nhận trong **ý tưởng HouseCell đang cân nhắc**, chưa duyệt V1 và chưa triển khai/kiểm thử Unity. Chỉ cập nhật GDD + Project Context trên `ai-context`; không sửa `main`, gameplay, prefab, asset hay roadmap.


## 77. Mốc 5 HouseCell/bậc chỉnh được; tất cả con số cân bằng gameplay là mặc định có thể chỉnh trong Inspector (31/10/2026)

**[LỰA CHỌN VÀ GHI CHÚ NGƯỜI DÙNG ĐÃ XÁC NHẬN TRONG Ý TƯỞNG HOUSECELL ĐANG CÂN NHẮC]** Người dùng chọn **“Cho chỉnh trong Inspector”** đối với mốc **5 HouseCell/bậc**, kèm ghi chú quan trọng: **“sao cứ hỏi việc này vậy? các thông số phải được chỉnh sửa ở inspector chứ các số tôi đưa ra chỉ là mặc định ban đầu và tôi có thể điều chỉnh nó cho phù hợp khi test game.”** Ghi chú này thể hiện **nguyên tắc áp dụng chung**, không chỉ một quyết định về mốc 5 ô; được bổ sung vào quy trình bàn giao §0A mục 8.

- **Bậc chi phí HouseCell:** Mặc định **mỗi 5 HouseCell đang có trong chính căn nhà trước khi xây thêm thì chuyển bậc chi phí** (§64), nhưng **mốc 5 phải chỉnh được trong Unity Inspector** khi triển khai. Với giá mặc định 5: 1–5 ô hiện có = bậc 1; 6–10 = bậc 2; 11–15 = bậc 3...; HouseCell đầu tiên của nhà mới từ 0 ô vẫn giá bậc 1 (§71). Nếu người phát triển thay 5 bằng số khác trong Inspector thì bậc chi phí tương ứng phải tuân theo **giá trị đang được cấu hình**, không mặc định cứng 5. Giới hạn dữ liệu hợp lệ và xử lý cấu hình bằng 0/âm không được tự quyết từ lựa chọn này.
- **QUY TẮC CHUNG TOÀN DỰ ÁN:** Các **giá trị số nhằm cân bằng gameplay** mà người dùng xác nhận **chỉ là giá trị mặc định ban đầu để test** và **phải sửa được trong Unity Inspector** khi hệ thống tương ứng được triển khai. Trong HouseCell gồm giá bậc 1 mặc định **8 gỗ + 4 đá + 2 kim loại** (§73), tỷ lệ tăng giá lũy tiến mặc định **10%** (§76), mốc mặc định **5 HouseCell/bậc** (§77), tỷ lệ hoàn tháo dỡ mặc định **50%** (§§49–53); thông số cân bằng gameplay khác của Zimbo.exe cũng tuân theo nguyên tắc này. **Không hard-code các con số trên như giá trị không thể đổi**, cũng **không tiếp tục hỏi đi hỏi lại việc có cho sửa từng thông số trong Inspector không**. Không suy diễn nguyên tắc này thành quyền thay đổi các hành vi gameplay phi tham số hay chứng nhận tính năng đã chạy trong Unity.
- **Giữ nguyên cơ chế đã chọn:** Chi phí HouseCell tính theo số ô trong từng căn nhà trước khi xây, tăng **lũy tiến từ giá bậc trước** theo tỷ lệ cấu hình (mặc định 10%); không làm tròn giá trung gian và chỉ làm tròn gần nhất ở lúc thanh toán xây (đúng x,5 về số nguyên chẵn). Khi tháo dỡ hợp lệ, hoàn theo tỷ lệ chung (mặc định 50%) và làm tròn **xuống** từng loại vật liệu; ô dựng sẵn chưa do Player trả tiền xây hoàn dựa trên **recipe bậc 1 hiện tại trong Inspector** ở thời điểm tháo. Không định giá lại chi phí cũ của HouseCell đã do Player xây.
- **Thay đổi cách hỏi GDD:** Ghi nhận rằng các câu hỏi Inspector từ §73–76 trở nên lặp và không hữu ích. **Kể từ §77 không hỏi lặp “thông số này có chỉnh được trong Inspector không?”**. Chỉ đặt một câu hỏi mỗi lượt về gameplay, UX hoặc lựa chọn thiết kế thực chất chưa chốt. Lựa chọn mới về UI phải được người dùng xác nhận riêng, không tự gán trạng thái đã duyệt.

**[ĐÃ TRẢ LỜI — §78]** Chi phí và nguyên liệu thiếu **hiện CẢ HAI NƠI**: bảng xây dựng và gần vị trí/hình xem trước HouseCell. Chọn xây một lần để **đặt liên tiếp nhiều ô** mà không chọn lại từ bảng; mỗi lần đặt ô mới **thành công** có text chi phí **bay nhẹ lên**. Chưa chọn nội dung cụ thể của text chi phí hay thao tác thoát chế độ xây liên tiếp. Câu hỏi kế tiếp tập trung vào nội dung text chi phí, không phải Inspector.

**Trạng thái:** HouseCell vẫn là **ý tưởng đang cân nhắc, chưa được duyệt cho V1 và chưa triển khai/test Unity**; chỉ sửa GDD và Project Context trên `ai-context`, tuyệt đối không sửa `main`, scripts gameplay, prefab, asset hoặc roadmap.


## 78. Chi phí xây HouseCell hiện ở hai nơi; cho phép đặt liên tiếp; text chi phí bay nhẹ khi xây thành công (31/10/2026)

**[LỰA CHỌN VÀ GHI CHÚ NGƯỜI DÙNG ĐÃ XÁC NHẬN TRONG Ý TƯỞNG HOUSECELL ĐANG CÂN NHẮC]** Người dùng chọn **“Hiển thị cả hai”** và ghi chú nguyên văn: **“hiện trong bảng xây dựng và khi chọn ngời chơi có thể mở rộng liên tục mà không cần mỗi lần đặt lại phải chọn trong bảng, khi đặt 1 ô mới hiện text bay nhẹ lên với số tiền.”** Ghi nhận đầy đủ các ý, không rút gọn thành chỉ có hai nơi hiển thị.

- **UI chi phí trước khi xác nhận đặt:** Khi Player đang chuẩn bị xây/mở rộng một HouseCell, **chi phí xây hiện tại** của từng nguyên liệu và **lượng còn thiếu (nếu có)** phải được hiển thị **đồng thời ở hai nơi**: **(a) trong bảng xây dựng** và **(b) ngay gần vị trí hoặc hình xem trước HouseCell đang định đặt trong thế giới game**. Không chỉ hiển thị một trong hai. Việc hiển thị gần vị trí đang định đặt là yêu cầu UX cho hệ thống chưa triển khai, không khẳng định preview HouseCell đã có trong code Unity.
- **Chế độ xây liên tiếp sau một lần chọn [ĐƯỢC NGƯỜI DÙNG XÁC NHẬN LẠI TRƯỚC §84]:** Player **chọn HouseCell trong bảng xây dựng một lần**, sau đó có thể **đặt nhiều HouseCell mới nối tiếp nhau** mà **không phải quay lại bảng để chọn lại HouseCell sau mỗi ô đã đặt**. **MỖI CLICK CHỦ ĐỘNG chỉ đặt tối đa MỘT HouseCell**, nếu đủ điều kiện; **GIỮ CHUỘT KHÔNG tự động xây hàng loạt** hoặc kéo chuột vẽ ô. Một lần đặt thành công **không tự hủy lựa chọn xây HouseCell**. Bảng xây dựng và hiển thị gần vị trí định đặt cần phản ánh **giá và vật liệu thiếu của ô tiếp theo**, theo số HouseCell đang có trước từng thao tác, mốc bậc và chi phí Inspector hiện hành. Không mặc định vô hạn tài nguyên, không tự bỏ điều kiện vị trí hợp lệ hoặc đủ vật liệu. **Esc hủy mode và đóng bảng xây (§84)**.
- **Phản hồi sau khi xây một ô mới thành công:** Khi một HouseCell **được đặt/xây thành công**, tại khu vực tương ứng xuất hiện **text thông báo chi phí vừa trả, bay nhẹ lên** (floating cost text). Người dùng mô tả là **“text bay nhẹ lên với số tiền”**; ghi nhận ý định có **con số chi phí nhìn thấy rõ**, nhưng hệ thống HouseCell hiện đã chọn thanh toán bằng **gỗ, đá và kim loại**, chưa xác nhận một loại tiền tệ riêng. **[ĐÃ TRẢ LỜI — §79]** Dòng text hiển thị **riêng lượng THỰC TẾ đã trừ của từng nguyên liệu** (gỗ, đá, kim loại), ví dụ **-8 Gỗ, -4 Đá, -2 Kim loại** nếu đúng chi phí bậc 1 mặc định; **không** thay bằng một số tổng hay tiền tệ riêng. Không tự thêm tiền/ví hoặc quy đổi item thành tiền. Thời lượng, tốc độ bay, hiệu ứng mờ dần, font/màu là chi tiết UX/điều chỉnh khi triển khai, không tự ấn định.
- **Giữ các quy tắc đã xác nhận:** HouseCell mở rộng theo các ô kề cạnh hợp lệ, kiểm tra vật cản, cửa và liên thông theo các mục trước; chi phí được xác định riêng cho căn nhà đang sửa, dựa trên số HouseCell **trước khi thêm ô mới** (§64). Recipe cơ sở mặc định **8 gỗ + 4 đá + 2 kim loại**, tăng giá mặc định **10% lũy tiến**, mốc mặc định **5 HouseCell/bậc**; tất cả số liệu cân bằng được chỉnh từ **Unity Inspector** (§§73,76–77). Giá lý thuyết tăng qua các bậc mà không làm tròn trung gian; khi Player trả chi phí xây mới làm tròn gần nhất, trường hợp đúng x,5 về số chẵn (§§68–70). Hoàn tháo dỡ mặc định 50%, làm tròn xuống; ô map dựng sẵn chưa trả chi phí hoàn theo recipe bậc 1 Inspector tại lúc tháo (§§49–53,74–75). Ghi nhận lựa chọn UX không phải yêu cầu code Unity ngay.
- **[ĐÃ TRẢ LỜI — §79]** Nội dung floating cost text là **các số lượng từng nguyên liệu thực tế bị trừ**, không gộp thành tổng. **[CHƯA CHỐT]** Cách người chơi thoát/hủy chế độ xây liên tiếp; hành vi hiển thị và trạng thái lựa chọn khi không đủ nguyên liệu hoặc không có vị trí hợp lệ; bố cục/icon/màu của text. Không mặc định cách xử lý.

**[ĐÃ TRẢ LỜI — §79]** Text chi phí bay lên sau mỗi HouseCell đặt thành công phải hiển thị **số lượng thực tế đã trừ riêng cho gỗ, đá và kim loại**, không chỉ một số tổng. Câu hỏi tiếp theo chuyển sang xử lý **thiếu nguyên liệu trong chế độ xây liên tục**, không hỏi lại về tiền tệ hay khả năng chỉnh Inspector.

**Trạng thái:** HouseCell vẫn là **ý tưởng đang cân nhắc, CHƯA DUYỆT V1, CHƯA triển khai/test Unity**; chỉ cập nhật hai tài liệu GDD và Project Context trên `ai-context`. Không sửa `main`, gameplay scripts, prefab, asset hay roadmap.


## 79. Text chi phí bay lên hiển thị số lượng thực tế đã trừ của từng nguyên liệu (31/10/2026)

**[LỰA CHỌN NGƯỜI DÙNG ĐÃ XÁC NHẬN TRONG Ý TƯỞNG HOUSECELL ĐANG CÂN NHẮC]** Người dùng chọn **“Hiển thị số lượng từng nguyên liệu đã trừ”**, không có ghi chú bổ sung, cho **floating cost text xuất hiện sau khi đặt/xây thành công HouseCell** (§78).

- **Nội dung text đã chọn:** Hiển thị **riêng số lượng nguyên liệu THỰC TẾ được trừ trong lần xây vừa thành công**, phân biệt **gỗ, đá và kim loại**. Với chi phí bậc 1 mặc định **8 gỗ + 4 đá + 2 kim loại** và không điều chỉnh Inspector, ví dụ text sẽ là **`-8 Gỗ`, `-4 Đá`, `-2 Kim loại`** (có thể dùng dòng riêng/biểu tượng tương ứng trong UI khi triển khai, nhưng chưa chốt bố cục hay kiểu chữ). **Không** chỉ hiển thị một con số tổng không rõ đơn vị, không tự tạo tiền tệ/ví hay quy đổi vật liệu sang tiền.
- **Đúng số đã thanh toán, không phải giá trung gian:** Lấy lượng từng vật liệu **đã bị trừ thực tế** sau bước kiểm tra đủ nguyên liệu và thanh toán xây thành công. Các con số này là kết quả tính bậc theo **số HouseCell hiện có trong chính căn nhà trước khi thêm ô** (§64), dùng thông số Inspector hiện hành (§§73,76–77), **chỉ làm tròn gần nhất lúc thanh toán, đúng x,5 về số chẵn** (§§68–70). Không hiển thị phần thập phân chưa làm tròn hoặc giá của một bậc khác. Ví dụ `-8/-4/-2` chỉ đúng với recipe mặc định bậc 1, không áp mặc định ấy cho các bậc cao hơn.
- **Hiệu ứng và thời điểm:** Khi **một HouseCell mới được xây thành công**, text từng nguyên liệu **xuất hiện gần ô vừa xây và bay nhẹ lên** như §78. Không phát text thể hiện vật liệu đã trừ nếu việc xây bị từ chối hoặc chưa trừ nguyên liệu. Thời lượng, độ bay lên, màu/font, hiệu ứng gộp nhiều dòng hoặc icon vẫn là chi tiết hiển thị cần cân nhắc khi làm UI, không tự quy định giá trị mặc định không được người dùng chọn.
- **Giữ chế độ xây liên tiếp và thông tin trước khi đặt (§78):** Chọn HouseCell từ bảng xây dựng **một lần** rồi được đặt liên tiếp không phải chọn lại sau khi đặt thành công. Trước mỗi lần đặt, **chi phí cần trả và lượng nguyên liệu còn thiếu** vẫn hiện **trong bảng xây dựng và gần vị trí/hình xem trước HouseCell**, đồng thời được cập nhật cho ô tiếp theo. Không bỏ kiểm tra tính hợp lệ vị trí, liên thông/cửa hay số vật liệu trong túi.
- **Nguyên tắc Inspector (§77):** Mọi giá trị số phục vụ cân bằng gameplay do người dùng đưa ra là **mặc định chỉnh được trong Unity Inspector**, không hard-code; không hỏi lại từng con số có sửa Inspector được không. Hệ thống HouseCell vẫn chưa được phê duyệt cho V1 hoặc triển khai/test Unity.
- **[ĐÃ TRẢ LỜI — §§80–82]** Khi không đủ nguyên liệu, **giữ chế độ xây và báo thiếu ở cả hai nơi**, không đặt/trừ vật liệu; **Esc** chủ động thoát; khi vị trí không hợp lệ thì **đổi màu preview đồng thời nêu nguyên nhân bằng chữ**. **[CHƯA CHỐT]** Trạng thái bảng xây sau Esc và việc tự xây hay cần Player xác nhận lại khi có đủ nguyên liệu.

**[ĐÃ TRẢ LỜI — §80]** Khi không đủ vật liệu, **giữ nguyên chế độ xây HouseCell liên tục và hiển thị phần còn thiếu**, không xây, không trừ vật liệu. Câu hỏi kế tiếp chuyển sang **thao tác chủ động thoát/hủy chế độ xây liên tục**, không hỏi lại về Inspector.

**Trạng thái:** HouseCell là **ý tưởng đang cân nhắc, CHƯA DUYỆT V1, CHƯA triển khai/test Unity**. Chỉ được cập nhật GDD và Project Context trên nhánh `ai-context`; không chỉnh `main`, gameplay scripts, prefabs, assets hoặc roadmap.


## 80. Thiếu nguyên liệu vẫn giữ chế độ xây HouseCell liên tục và báo rõ phần còn thiếu (31/10/2026)

**[LỰA CHỌN NGƯỜI DÙNG ĐÃ XÁC NHẬN TRONG Ý TƯỞNG HOUSECELL ĐANG CÂN NHẮC]** Người dùng chọn **“Giữ chế độ xây và báo thiếu nguyên liệu”**, **không có ghi chú bổ sung**. Đây là lựa chọn cho tình huống Player đang ở **chế độ đặt HouseCell liên tục** nhưng **không đủ nguyên liệu để xây ô kế tiếp**.

- **Không tự thoát chế độ xây:** Khi Player thử đặt một ô mới nhưng chưa đủ chi phí vật liệu cần trả, **không tạo HouseCell đó, không trừ nguyên liệu** và **vẫn giữ HouseCell đang được chọn để xây liên tục** (§78). Không tự chuyển về gameplay bình thường; Player **không phải mở bảng xây dựng để chọn lại HouseCell** sau lần thử thất bại vì thiếu nguyên liệu.
- **Báo thiếu cụ thể, ở hai vị trí:** Tiếp tục hiển thị **chi phí hiện tại và lượng nguyên liệu thiếu theo từng loại gỗ/đá/kim loại** **trong bảng xây dựng VÀ gần vị trí/hình xem trước HouseCell** (§78); trong tình huống không đủ nguyên liệu, làm rõ loại nào thiếu và lượng còn thiếu để người chơi hiểu vì sao chưa thể xây. Bảng giá hiển thị lấy **bậc hiện tại của căn nhà và cấu hình Inspector**, không dùng giá ô trước hay số tiền tổng hợp giả định. Không tự chốt màu/icon/cảnh báo âm thanh cụ thể.
- **Xây thành công mới phản hồi đã trả:** Text chi phí **bay nhẹ lên theo lượng THỰC TẾ đã bị trừ của từng loại** chỉ xuất hiện khi ô HouseCell được **xây thành công** (§79); nếu chưa đủ vật liệu thì không có text chi phí vừa trừ. Chế độ xây liên tiếp vẫn được giữ sau những lần xây thành công.
- **Bảo toàn hệ thống giá và điều kiện đặt:** HouseCell mới khởi tạo nhà từ 0 ô dùng bậc 1 (§71); bậc mở rộng xác định theo **số HouseCell hiện có trong CHÍNH căn nhà trước từng thao tác**, với **mốc mặc định 5 HouseCell/bậc** (§64). Recipe cơ sở mặc định **8 gỗ + 4 đá + 2 kim loại**, tăng giá **10% lũy tiến mỗi bậc** (§§65–67,73,76–77). Chỉ làm tròn gần nhất khi thanh toán, số x,5 về số nguyên chẵn (§§68–70). Không bỏ kiểm tra vị trí hợp lệ/kết nối/cửa chính vì đang ở chế độ xây liên tục.
- **Thông số cân bằng trong Inspector:** Theo quy tắc chung §77, **các con số cân bằng do người dùng đưa ra là mặc định ban đầu có thể điều chỉnh trong Unity Inspector**. Không hỏi thêm riêng từng thông số có chỉnh được không, không hard-code.
- **[ĐÃ TRẢ LỜI — §81]** Chủ động thoát/hủy chế độ đặt HouseCell liên tục bằng **Esc**. **[CHƯA CHỐT]** Phản hồi khi vị trí xây không hợp lệ, có tự thực hiện lại lệnh xây khi Inventory đủ hay cần bấm đặt lại, và chi tiết bảng xây dựng sau khi Esc. §80 không tự cho phép auto-build.

**[ĐÃ TRẢ LỜI — §81]** Chủ động thoát/hủy chế độ đặt HouseCell liên tục bằng **nhấn Esc**, không có ghi chú bổ sung. Câu hỏi tiếp theo chuyển sang phản hồi UI khi vị trí định đặt ô không hợp lệ.

**Trạng thái:** HouseCell vẫn là **ý tưởng đang cân nhắc, CHƯA DUYỆT cho V1 hoặc triển khai/test trong Unity**. Chỉ sửa hai tài liệu trên **nhánh `ai-context`**; không chỉnh `main`, gameplay scripts, prefab, asset hoặc roadmap.


## 81. Nhấn Esc để chủ động thoát chế độ đặt HouseCell liên tục (31/10/2026)

**[LỰA CHỌN NGƯỜI DÙNG ĐÃ XÁC NHẬN TRONG Ý TƯỞNG HOUSECELL ĐANG CÂN NHẮC]** Người dùng chọn **“Nhấn Esc”**, ghi chú **“Không có”**, cho thao tác **chủ động thoát/hủy chế độ xây HouseCell liên tục**.

- **Thao tác được xác nhận:** Khi Player đã chọn HouseCell từ bảng xây dựng và đang trong **chế độ đặt nhiều ô liên tiếp**, nhấn **Esc** để **ngừng chế độ đặt HouseCell đang hoạt động**, hủy việc đang chuẩn bị xác nhận đặt ô và quay lại điều khiển bình thường. Nhấn Esc để thoát **không tự xây thêm ô, không trừ nguyên liệu và không tạo floating cost text**. Không yêu cầu người chơi phải đặt một ô thành công hoặc hết vật liệu mới thoát.
- **Không tự gán nút khác:** Lựa chọn chỉ xác nhận **Esc**, **không** xác nhận chuột phải cũng được dùng để thoát. Chưa quyết định chi tiết input khi Esc đang được dùng cho pause/menu trong các chế độ game khác; triển khai sau cần tránh xung đột và ưu tiên xử lý đúng ngữ cảnh **HouseCell placement đang bật**, không tự thay đổi hệ thống pause/menu hiện tại. **[ĐÃ TRẢ LỜI — §84]** Sau Esc, **bảng xây dựng cũng đóng luôn**, chế độ đặt ô bị hủy.
- **Tương thích quy tắc §78–80:** Chọn HouseCell một lần cho phép xây nhiều ô liên tiếp; **xây thành công không tự thoát mode**, hiển thị text nguyên liệu thực tế đã trả bay nhẹ lên (§79). Khi thiếu nguyên liệu, **không xây, không trừ tài nguyên, vẫn giữ mode và báo thiếu**, cho đến khi Player chủ động thoát bằng Esc hoặc có thay đổi ngữ cảnh được thiết kế sau (§80). Giá/vật liệu còn thiếu vẫn hiện trong **bảng xây dựng và gần vị trí/hình xem trước** khi đang chuẩn bị xây (§78). Không mặc định auto-build khi Inventory vừa đủ.
- **Giữ các quy tắc HouseCell và Inspector:** Kết nối/địa hình/vật cản hợp lệ vẫn bắt buộc; giá bậc 1 mặc định **8 gỗ + 4 đá + 2 kim loại**, tỷ lệ tăng giá mặc định **10% lũy tiến**, mốc **5 HouseCell trong chính căn nhà mỗi bậc**; các số cân bằng đều chỉnh được từ Inspector (§77). Giá xây được làm tròn gần nhất **chỉ khi thanh toán**, đúng x,5 làm tròn về số nguyên chẵn (§§68–70). Hoàn vật liệu khi tháo dỡ hợp lệ theo tỷ lệ chung mặc định 50% **làm tròn xuống**; HouseCell dựng sẵn chưa Player trả nguyên liệu hoàn theo recipe bậc 1 hiện tại lúc tháo (§§49–53,74–75). HouseCell vẫn là ý tưởng, không yêu cầu chỉnh code Unity.
- **[ĐÃ TRẢ LỜI — §§82–83]** Vị trí không hợp lệ **đổi màu preview và hiện lý do**, không xây/trừ nguyên liệu. Sau khi Player có đủ nguyên liệu lại, **vẫn cần thao tác bấm đặt mới**, không tự xây. **[CHƯA CHỐT]** Màu cảnh báo chính xác, cách hiển thị nhiều lỗi cùng lúc, trạng thái bảng xây dựng khi Esc và phối hợp Esc với menu.

**[ĐÃ TRẢ LỜI — §82]** Vị trí HouseCell không hợp lệ **đổi màu hình xem trước VÀ hiện dòng chữ nêu đúng lý do không thể xây**. Câu hỏi tiếp theo chuyển sang hành vi khi Player bổ sung đủ nguyên liệu sau lần thử đặt HouseCell thất bại vì thiếu vật liệu.

**Trạng thái:** HouseCell **CHƯA DUYỆT V1, CHƯA triển khai/kiểm thử Unity**. Chỉ cập nhật GDD và Project Context trên `ai-context`; không sửa `main`, gameplay scripts, prefab, asset, roadmap hoặc nhánh khác.


## 82. HouseCell preview ở vị trí không hợp lệ đổi màu và hiện lý do cụ thể (31/10/2026)

**[LỰA CHỌN NGƯỜI DÙNG ĐÃ XÁC NHẬN TRONG Ý TƯỞNG HOUSECELL ĐANG CÂN NHẮC]** Người dùng chọn **“Cả đổi màu và hiện lý do”**, **không có ghi chú bổ sung**, cho phản hồi UX khi **vị trí/hình xem trước HouseCell đang định đặt không hợp lệ**.

- **CẢ HAI PHẢN HỒI phải cùng xuất hiện:** (1) **Đổi màu hiển thị của HouseCell đang xem trước** để người chơi nhận ra không thể xây tại vị trí này; (2) **hiện thông báo chữ ngắn giải thích nguyên nhân không hợp lệ** dựa theo điều kiện thực sự không đạt (ví dụ **“Bị vật cản”**, **“Phải đặt cạnh nhà”**). Không chỉ sử dụng màu sắc mà bỏ lý do, cũng không chỉ hiện chữ mà không đổi màu. Đây là yêu cầu UX cho hệ thống xem trước HouseCell đang thiết kế, **không** phải khẳng định preview đã tồn tại trong Unity.
- **Không thay đổi luật đặt ô:** Vị trí phải thỏa kiểm tra ground, vật cản, chiếm chỗ, liên thông **qua cạnh bốn hướng**, và các điều kiện cấu trúc HouseCell đã ghi (§§21–39 và các mục sau). Vị trí không hợp lệ thì **không tạo HouseCell, không thu/trừ nguyên liệu và không hiện text số nguyên liệu đã bị trừ**, bất kể hình xem trước hay dòng thông báo được hiển thị. Không tự xóa cây/vật cản để hợp thức hóa xây.
- **Phân biệt phản hồi lỗi hình học với nguyên liệu thiếu:** Khi **thiếu vật liệu**, đã chọn **giữ chế độ xây liên tục và báo rõ từng vật liệu còn thiếu trong bảng xây dựng VÀ gần vị trí preview** (§§78,80). Khi **vị trí không hợp lệ**, yêu cầu mới xác nhận **màu preview và câu lý do**; nếu cùng lúc vừa thiếu vật liệu vừa lỗi vị trí, chưa chốt thứ tự ưu tiên/hiện nhiều lý do. Khi xây **thành công**, tiếp tục phản hồi bằng text nhẹ nhàng bay lên gồm **từng lượng nguyên liệu thực tế đã trừ** (§79).
- **Không đổi điều khiển và các quy tắc cân bằng:** Chọn HouseCell một lần rồi đặt liên tiếp (§78); người chơi **nhấn Esc để chủ động thoát** chế độ đặt (§81). Giá bậc 1 mặc định 8 gỗ, 4 đá, 2 kim loại; tăng 10% lũy tiến mỗi bậc, mốc mặc định 5 HouseCell trong từng nhà; **mọi số cân bằng gameplay đều là giá trị mặc định chỉnh được trong Unity Inspector (§77)**. Làm tròn chi phí xây khi trả đến số nguyên gần nhất, x,5 về chẵn; hoàn tháo dỡ làm tròn xuống (§§49–53,68–70). Không tự quyết định màu xanh/đỏ cụ thể, mức độ sáng, thời lượng text hay phím điều khiển mới.
- **[ĐÃ TRẢ LỜI — §83]** Sau khi đủ nguyên liệu trở lại, UI cập nhật thông tin nhưng **vẫn cần Player bấm đặt lại**; không tự động tạo ô. **[CHƯA CHỐT]** Màu preview cụ thể, bố cục/thời điểm text, cách xử lý nhiều lý do không hợp lệ, trạng thái bảng xây sau Esc và chi tiết UX khác. Không biến các mục chưa chọn thành code/thiết kế đã duyệt.

**[ĐÃ TRẢ LỜI — §83]** Sau khi Player nhận đủ vật liệu, **chỉ cập nhật trạng thái đủ và phải chủ động bấm đặt lại**, không tự động xây. Câu hỏi tiếp theo chuyển sang trạng thái bảng xây dựng khi **Esc** thoát chế độ đặt HouseCell.

**Trạng thái:** HouseCell vẫn là **ý tưởng CHƯA DUYỆT V1, chưa triển khai/kiểm thử Unity**. Chỉ cập nhật GDD + Project Context trên nhánh `ai-context`, không sửa `main`, gameplay scripts, prefabs, assets hoặc roadmap.


## 83. Có đủ nguyên liệu trở lại vẫn phải chủ động bấm đặt HouseCell, không tự động xây (31/10/2026)

**[LỰA CHỌN NGƯỜI DÙNG ĐÃ XÁC NHẬN TRONG Ý TƯỞNG HOUSECELL ĐANG CÂN NHẮC]** Người dùng chọn **“Phải bấm đặt lại”**, ghi chú **“Không có”**, cho tình huống Player đã thử xây một HouseCell nhưng **không đủ vật liệu**, sau đó **nhận thêm và đã đủ vật liệu** trong lúc **chế độ xây liên tục vẫn còn hoạt động** (§§78,80).

- **Quy tắc thao tác đã chọn:** Khi Inventory có đủ nguyên liệu sau một lần xây thất bại vì thiếu, hệ thống **chỉ cập nhật trạng thái có thể xây** theo chi phí hiện tại; **KHÔNG tự động tạo HouseCell, KHÔNG tự động thanh toán hoặc trừ vật liệu**. Player phải **chủ động nhấn/bấm xác nhận đặt HouseCell một lần nữa** để thực hiện xây. Không tự giữ yêu cầu đặt lỗi trước đó dưới dạng lệnh chờ xây ngay khi tài nguyên đủ.
- **Giữ chế độ xây liên tục:** Việc không đủ nguyên liệu và sau đó đủ trở lại **không thoát chế độ xây** (§80). Player không phải quay lại bảng xây dựng để chọn HouseCell từ đầu (§78), chỉ cần thực hiện **thao tác đặt mới** tại vị trí mong muốn. Mỗi lần đặt mới kiểm tra lại vị trí hợp lệ và chi phí/Inventory theo trạng thái **ở thời điểm Player bấm đặt**, chứ không dùng ngầm kết quả kiểm tra cũ. Nếu vị trí không hợp lệ, vẫn không xây và **đổi màu ô xem trước đồng thời hiện lý do** (§82).
- **Thông tin UI:** Khi nhận thêm gỗ/đá/kim loại, **cập nhật lượng thiếu hoặc trạng thái đủ nguyên liệu** (và giá phải trả của lần xây kế tiếp) **trong bảng xây dựng VÀ gần vị trí/hình xem trước** (§78), không cần tạo HouseCell để cập nhật. Chỉ khi xây thành công và đã trừ đúng số lượng nguyên liệu thực tế thì text **từng lượng gỗ/đá/kim loại vừa bị trừ bay nhẹ lên** (§79). Nếu bấm đặt thất bại hoặc chỉ nhặt vật liệu, **không phát text chi phí đã trừ**.
- **Giữ nguyên quy tắc khác:** HouseCell đầu tiên của nhà mới dùng recipe bậc 1 (§71); mỗi lần xây xét số ô đang có **của chính căn nhà trước thao tác** (§64); recipe bậc 1 mặc định **8 gỗ + 4 đá + 2 kim loại**, tăng **10% lũy tiến/bậc**, mốc mặc định **5 HouseCell/bậc** (§§65–67,73,76–77). Chi phí xây chỉ làm tròn lúc thanh toán, giá đúng x,5 về số chẵn (§§68–70). **Mọi con số cân bằng gameplay do người dùng đưa ra là mặc định chỉnh được trong Unity Inspector** (§77), không hỏi lại khả năng chỉnh Inspector. Hoàn tháo dỡ mặc định 50% làm tròn xuống và ô map dựng sẵn chưa Player xây/trả hoàn theo recipe bậc 1 hiện tại lúc tháo (§§49–53,74–75).
- **[ĐÃ TRẢ LỜI — §84]** Khi Player **nhấn Esc để thoát chế độ đặt**, **bảng xây dựng đóng luôn**. **[CHƯA CHỐT]** Bố cục/ưu tiên khi đồng thời có nhiều lỗi vị trí và lỗi vật liệu; không suy diễn thêm từ quyết định phải bấm đặt lại.

**[ĐÃ TRẢ LỜI — §84]** Esc hủy chế độ đặt HouseCell **và đóng luôn bảng xây dựng**; không giữ bảng mở. Câu hỏi kế tiếp về cách báo khi một vị trí vừa không hợp lệ vừa thiếu nguyên liệu.

**Trạng thái:** HouseCell **vẫn CHƯA DUYỆT cho V1 và chưa triển khai/test Unity**. Chỉ cập nhật GDD và Project Context trên nhánh `ai-context`; không chỉnh `main`, gameplay, code Unity, prefabs, assets hay roadmap.


## 84. Esc thoát chế độ đặt HouseCell và đóng luôn bảng xây dựng; xác nhận lại mỗi click đặt một ô (31/10/2026)

**[LỰA CHỌN VÀ XÁC NHẬN NGƯỜI DÙNG TRONG Ý TƯỞNG HOUSECELL ĐANG CÂN NHẮC]** Người dùng chọn **“Đóng bảng xây dựng luôn”**, ghi chú **“Không có”**. Trước lựa chọn này, người dùng cũng **xác nhận cách hiểu cụ thể của “xây liên tục” là đúng**, và yêu cầu giữ nguyên: **mỗi click đặt một HouseCell; không phải chọn lại trong bảng; giữ chuột không tự xây liên tục**.

- **Esc đóng bảng xây dựng:** Khi Player đang đặt HouseCell liên tục và **nhấn Esc**, hệ thống phải **hủy chế độ xem trước/đặt HouseCell đang hoạt động, bỏ trạng thái chọn HouseCell trong bảng và ĐÓNG LUÔN BẢNG XÂY DỰNG** để trở lại màn hình chơi/điều khiển bình thường (§81). Không chỉ hủy ô nhưng vẫn để bảng xây mở. Nhấn Esc **không xây ô mới, không tiêu hao nguyên liệu, không xóa/hoàn tác các ô đã xây trước đó**. Không tự bổ sung thao tác chuột phải để thoát; chưa quyết định cụ thể cách phối hợp Esc với pause/menu đang có trong Unity, không sửa chức năng gameplay hiện hành.
- **Xây liên tục được xác nhận rõ ràng:** Player mở bảng xây dựng, **chọn HouseCell chỉ một lần** để vào chế độ đặt ô. Player di chuyển con trỏ đến vị trí muốn xây và **CLICK MỘT LẦN để xác nhận MỘT HouseCell** nếu vị trí hợp lệ và đủ nguyên liệu; sau lần xây thành công, vẫn giữ lựa chọn HouseCell để Player có thể di chuyển và **click lần tiếp theo xây ô kế tiếp**. **Không tự tạo nhiều HouseCell từ một click, không tự xây khi giữ chuột và không suy diễn cơ chế kéo/drag để xây thành chuỗi ô**. Khi nhấn Esc, chế độ này chấm dứt và bảng đóng; muốn xây lại phải chủ động mở bảng/chọn HouseCell ở lần tiếp theo.
- **Khi xây thất bại hoặc thiếu tài nguyên:** Không tạo ô, không trừ vật liệu. **Thiếu vật liệu không làm tự thoát**; báo lượng thiếu trong bảng xây dựng và cạnh ô xem trước (§80). Sau khi đủ nguyên liệu, **vẫn phải click xác nhận một lần mới xây** (§83), không auto-build. Với vị trí không hợp lệ, **đổi màu preview VÀ giải thích bằng chữ** (§82). Chỉ sau lần click xây thành công và trừ vật liệu mới hiện text nhẹ nhàng bay lên gồm số **gỗ, đá, kim loại thực tế đã trừ** (§79).
- **Các quy tắc HouseCell đã chọn vẫn giữ:** Bậc giá theo **số ô hiện có của từng căn nhà ngay trước mỗi thao tác**, recipe bậc 1 mặc định **8 gỗ + 4 đá + 2 kim loại**, tăng giá mặc định **10% lũy tiến**, khoảng bậc mặc định **5 HouseCell**, hoàn tháo dỡ theo tỷ lệ chung mặc định **50%**. **Mọi con số cân bằng gameplay do người dùng đưa ra là mặc định và PHẢI chỉnh được trong Unity Inspector (§77)**; không hỏi lại cho từng thông số. Chỉ làm tròn chi phí xây khi thanh toán (gần nhất, đúng x,5 → số chẵn), hoàn tháo dỡ làm tròn xuống; HouseCell dựng sẵn chưa trả nguyên liệu được hoàn theo recipe bậc 1 Inspector hiện tại khi tháo.
- **[ĐÃ TRẢ LỜI — §85]** Nếu **vị trí xây không hợp lệ đồng thời thiếu vật liệu**, UI **hiển thị CẢ HAI**: lý do vị trí không hợp lệ và lượng từng vật liệu còn thiếu, đồng thời đổi màu preview theo §82; không ẩn một lỗi để ưu tiên lỗi còn lại. **[CHƯA CHỐT]** Cách bố cục hai cảnh báo, màu preview chính xác, nhiều lỗi vị trí cùng lúc và phối hợp Esc với hệ thống pause/menu.

**[ĐÃ TRẢ LỜI — §85]** Khi vị trí xây HouseCell vừa không hợp lệ vừa thiếu nguyên liệu, **hiển thị đồng thời cả lý do vị trí sai và lượng vật liệu còn thiếu**; không che giấu một nhóm lỗi. Chuyển sang câu hỏi tiếp theo về việc chuyển đổi giữa các căn nhà trong cùng một phiên xây liên tục.

**Trạng thái:** HouseCell vẫn chỉ là **ý tưởng đang cân nhắc, CHƯA DUYỆT cho V1, CHƯA triển khai/kiểm thử Unity**. Chỉ cập nhật GDD + Project Context trên **`ai-context`**, không sửa `main`, gameplay scripts, prefab, assets hoặc roadmap.


## 85. Khi vừa sai vị trí vừa thiếu nguyên liệu, hiển thị đồng thời cả hai nhóm lỗi HouseCell (31/10/2026)

**[LỰA CHỌN NGƯỜI DÙNG ĐÃ XÁC NHẬN TRONG Ý TƯỞNG HOUSECELL ĐANG CÂN NHẮC]** Người dùng chọn **“Hiển thị cả hai lỗi”**, ghi chú **“Không có”**, khi vị trí HouseCell định xây **đồng thời không hợp lệ** (ví dụ bị vật cản hoặc không kề cạnh căn nhà) và **Player không đủ nguyên liệu**.

- **Cả hai thông báo phải hiện đồng thời:** (1) **Thông báo nêu rõ nguyên nhân vị trí không thể xây**, dựa trên điều kiện kiểm tra thực tế, ví dụ “Bị vật cản” hoặc “Phải đặt cạnh nhà”; (2) **thông báo gỗ/đá/kim loại còn thiếu theo từng loại và lượng còn thiếu** để Player biết cần bổ sung gì. **Không ưu tiên một lỗi đến mức giấu lỗi còn lại.** Khi một nhóm không lỗi thì chỉ phản ánh tình trạng thực tế, không tạo thông báo lỗi giả.
- **Tôn trọng lựa chọn UI trước (§§78,80,82):** **Ô HouseCell đang xem trước đổi màu cảnh báo vị trí không hợp lệ** theo §82, **đồng thời hiện lý do bằng chữ**. **Chi phí và lượng vật liệu thiếu vẫn được hiển thị trong bảng xây dựng VÀ gần vị trí/hình xem trước** theo §§78,80. Kết hợp những phản hồi này khi cả hai loại lỗi cùng tồn tại, không bỏ chức năng đã chốt. Chưa chốt màu cụ thể, layout các dòng, hoặc nếu có nhiều lỗi vị trí cùng lúc thì liệt kê/ưu tiên ra sao.
- **Không tạo hay trừ tài nguyên nếu không hợp lệ:** Không xây HouseCell, không trừ vật liệu và **không hiện floating text vật liệu đã bị trừ** nếu thao tác thất bại vì một hoặc cả hai điều kiện. Khi Player sửa vị trí, bổ sung tài nguyên, UI phải phản ánh tình trạng hiện tại; **xây thành công chỉ khi một lần click mới có đủ nguyên liệu và thỏa quy tắc vị trí** (§83), sau đó mới xuất hiện text nguyên liệu thực tế đã thanh toán bay nhẹ lên (§79).
- **Giữ chế độ xây liên tục và điều khiển:** Chọn HouseCell một lần, **mỗi click chỉ đặt tối đa một ô**, tiếp tục mode sau mỗi lần xây thành công, **giữ chuột không tự xây hàng loạt** (§§78,84); khi không đủ nguyên liệu vẫn ở mode, báo thiếu (§80); **Esc thoát chế độ đặt VÀ đóng bảng xây dựng** (§84). Các kiểm tra đặt ô kề cạnh bốn hướng, vật cản và điều kiện nhà trước đó vẫn nguyên vẹn.
- **Nguyên tắc giá/Inspector không đổi:** Chi phí mở rộng dựa trên số HouseCell **của riêng căn nhà được mở rộng ngay trước thao tác**, mặc định bậc 1 **8 gỗ + 4 đá + 2 kim loại**, tăng **10% lũy tiến mỗi bậc**, ngưỡng **5 HouseCell/bậc**, hoàn tháo dỡ mặc định **50%**. Mọi **con số cân bằng gameplay là giá trị mặc định chỉnh được trong Unity Inspector** (§77). Giá xây chỉ làm tròn gần nhất khi thanh toán, đúng x,5 về chẵn; hoàn tháo dỡ làm tròn xuống, ô map dựng sẵn chưa Player trả dùng recipe Inspector bậc 1 hiện tại lúc tháo. Không tự tạo tiền tệ khác.
- **[ĐÃ TRẢ LỜI — §86]** Chế độ đặt HouseCell **không có chọn/khóa/chuyển giữa các nhãn 'nhà A/nhà B'**; Player đặt từng ô trực tiếp ở vị trí hợp lệ trong cùng chế độ. **[CHƯA CHỐT]** Khi có nhiều cụm HouseCell tách rời, đếm ô theo từng cụm hay toàn bản đồ để tính bậc giá; điều này cần làm rõ vì cách viết 'giá riêng từng nhà' ở §§62–77 có thể xung đột với ghi chú §86. Bố cục/màu thông báo lỗi đồng thời, nhiều lỗi vị trí và Esc/pause cũng chưa chốt.

**[ĐÃ TRẢ LỜI — §86; GHI CHÚ ƯU TIÊN]** Player đặt HouseCell **tự do theo vị trí hợp lệ, không chia/chọn/khóa 'nhà A' hay 'nhà B'**; câu hỏi trước dùng ví dụ phân nhà gây hiểu sai. Quy tắc bậc giá theo 'chính căn nhà' ở các mục cũ **chưa được tự diễn giải lại** thành toàn bản đồ hay từng cụm tách rời. Câu tiếp theo làm rõ **cách đếm ô khi có nhiều cụm HouseCell tách rời**, không yêu cầu chọn 'nhà' trong UI.

**Trạng thái:** HouseCell vẫn là **ý tưởng đang cân nhắc, CHƯA DUYỆT V1 và CHƯA code/test Unity**. Chỉ sửa GDD và Project Context trên `ai-context`, không sửa `main`, gameplay, scripts, prefabs, assets hoặc roadmap.


## 86. HouseCell là các ô được đặt tự do; không phân/chọn 'nhà A' hay 'nhà B' (31/10/2026)

**[LỰA CHỌN VÀ ĐÍNH CHÍNH NGƯỜI DÙNG — GHI CHÚ CÓ ƯU TIÊN CAO NHẤT]** Người dùng chọn **“Cho phép chuyển nhà tự do”**, nhưng nhấn mạnh: **“thật ra không chia nhà A hay nhà B đâu chỉ là các ô được xây dựng lên thoi.”** Đây là **sửa cách hiểu thiết kế**, không chỉ đồng ý với ví dụ 'nhà A/B' trong câu hỏi. **Không ghi nhận việc tồn tại một thao tác chọn nhà/đổi nhà hoặc hệ thống chia nhà A/B dành cho Player**.

- **Cốt lõi gameplay:** Player **chỉ chọn công cụ/hạng mục HouseCell trong bảng xây một lần** và đặt **các ô HouseCell** ở bất kỳ vị trí nào thỏa các điều kiện xây đã chốt. Không có cơ chế yêu cầu chọn **'căn nhà đang hoạt động'**, không khóa vào 'nhà đầu tiên', không yêu cầu chuyển sang 'nhà B' trước khi click tại khu vực khác. Việc một tập ô nằm ở đâu hay đang nối với ô nào là vấn đề **quy tắc vị trí/liên thông**, không phải màn hình quản lý nhà A/B. **Mỗi click chủ động chỉ đặt tối đa một ô**, sau khi xây thành công vẫn ở mode để click tiếp; giữ chuột không tự xây hàng loạt (§§78,84).
- **Ưu tiên ghi chú so với cách diễn đạt câu hỏi:** Cụm 'cho phép chuyển nhà tự do' được hiểu trong ngữ cảnh **không có việc chọn hay chuyển nhà**. **Không tự bổ sung house selector, house IDs hiển thị, khóa căn nhà hoặc chuyển đối tượng xây bằng UI**. Những thuật ngữ 'nhà', 'căn nhà' trong các mục thiết kế trước có thể dùng làm mô tả nhà được tạo ra từ các ô, nhưng **không chứng minh rằng Player quản lý các 'nhà A/B' tách biệt**. Không tự loại bỏ các quy tắc kết nối, cửa, mái, sàn/vách hay indoor đã ghi trong những mục khác.
- **Vẫn phải thỏa luật đặt ô trước đây:** Các HouseCell mở rộng được nối qua **cạnh của lưới bốn hướng**, không chỉ chạm góc, và kiểm tra nền đất/vật cản/chiếm chỗ hợp lệ (§§21–22,82). Cách đặt HouseCell khởi đầu ở vị trí mới và có thể hình thành nhiều cụm tách rời đến đâu chưa được giải thích dứt điểm bằng lựa chọn này; không tự xác nhận cho phép đặt tùy ý bất chấp quy tắc kề cạnh. Các ô xây sẵn trên map vẫn thuộc phạm vi Player có thể mở rộng/chỉnh sửa theo các luật trước (§61).
- **[ĐÃ ĐƯỢC LÀM RÕ — §87 THAY THẾ CÁCH ĐẾM CŨ]:** Các mục §§62–77 từng đếm ô theo **'chính căn nhà'**; người dùng ở §87 chọn **TỔNG TẤT CẢ HouseCell HIỆN TỒN TẠI TRÊN BẢN ĐỒ**, kể cả các cụm tách rời. Khi bật tăng giá trong Inspector thì đây là số ô đầu vào tính bậc; khi tắt thì dùng recipe bậc 1 cho mọi ô. §87 thay thế phạm vi đếm cũ chứ không thay công thức, mốc hay nguyên tắc Inspector. Không có hệ thống chọn 'nhà A/B'.
- **Các quy tắc đã duyệt trong ý tưởng vẫn giữ:** Cost tier 1 mặc định 8 gỗ/4 đá/2 kim loại, tăng 10% lũy tiến/bậc, khoảng bậc 5 ô, làm tròn giá xây chỉ khi thanh toán (đúng x,5 về số nguyên chẵn), hoàn tháo dỡ mặc định 50% làm tròn xuống; **tất cả con số cân bằng là giá trị mặc định chỉnh được Unity Inspector (§77)**. Thiếu tài nguyên giữ chế độ đặt/báo thiếu, sau khi đủ vẫn phải click lại (§§80,83); vị trí không hợp lệ đổi màu và hiện lý do (§82), nếu đồng thời thiếu nguyên liệu thì báo cả hai lỗi (§85); xây thành công mới có text vật liệu thực trả bay nhẹ lên (§79); Esc thoát đặt và đóng bảng xây dựng (§84).

**[ĐÃ TRẢ LỜI — §87]** Bậc chi phí HouseCell tăng theo **TỔNG SỐ HouseCell trên TOÀN BẢN ĐỒ** trước khi đặt, dù các cụm không nối nhau; người dùng còn yêu cầu **công tắc bật/tắt tăng chi phí xây ở Unity Inspector**. Đã ghi đầy đủ tại §87. Câu hỏi kế tiếp chỉ còn về **có cho đặt ô tách biệt để bắt đầu cụm mới không**.

**Trạng thái:** HouseCell vẫn là **ý tưởng đang cân nhắc, CHƯA DUYỆT cho V1 và CHƯA triển khai/kiểm thử trong Unity**. Chỉ sửa GDD + Project Context trên `ai-context`; không sửa `main`, gameplay scripts, prefab, assets hoặc roadmap.


## 87. Bậc chi phí theo tổng HouseCell toàn bản đồ và công tắc bật/tắt tăng giá trong Inspector (31/10/2026)

**[LỰA CHỌN VÀ GHI CHÚ NGƯỜI DÙNG ĐƯỢC XÁC NHẬN TRONG Ý TƯỞNG HOUSECELL]** Người dùng chọn **“Tính tổng tất cả HouseCell trên bản đồ”**, và bổ sung nguyên văn: **“tôi muốn bổ sung tính năng bật tắt tăng tiền xây dựng ở inspector.”** Ghi chú là một **yêu cầu bổ sung quan trọng**, không chỉ lặp quy tắc các thông số số được chỉnh trong Inspector.

- **Quy tắc đếm chi phí MỚI thay thế §§62–77:** Trước khi mỗi click xây một HouseCell, xét **tổng số lượng HouseCell đang tồn tại trên toàn bản đồ**, **không phụ thuộc vị trí hay nhóm ô liên thông**, bao gồm các HouseCell có sẵn trên map và ô Player đã xây đang tồn tại. Đây là **phạm vi đếm GLOBAL**; không phân căn nhà A/B hay cần chọn nhà. Nếu đã xóa hợp lệ một HouseCell, ô đã bị xóa không còn nằm trong tổng số ô hiện có của lần xây tiếp theo. **Các phát biểu cũ 'đếm trong chính căn nhà, không tính ô nhà khác' đã bị thay thế**, nhưng chỉ về *phạm vi đếm*; không thay các quy tắc vật cản, liên thông, tháo dỡ, inventory và các công thức làm tròn/hoàn trả. Trong §§62–64 đã đánh dấu các câu lịch sử không còn áp dụng.
- **Bậc khi bật tăng giá:** Với **mốc mặc định 5 HouseCell/bậc** chỉnh được Inspector (§77), khi **toàn bản đồ đang có 0–5 ô trước khi click xây** thì áp dụng **bậc 1**; 6–10 ô → **bậc 2**; 11–15 → **bậc 3**; cứ thế theo giá trị mốc thực tế trong Inspector. Ví dụ hai cụm tách biệt có **3 + 8 = 11 ô** hiện có thì một HouseCell mới dù đặt cạnh cụm nào cũng áp dụng **bậc 3** khi đang bật tăng giá. **Không** tự đặt lại bậc 1 khi bắt đầu cụm HouseCell riêng mới trong khi trên bản đồ đã có các ô khác; ý tưởng §71 'HouseCell đầu tiên từ 0 ô bậc 1' còn đúng **nếu toàn bản đồ có 0 ô**.
- **BỔ SUNG CÔNG TẮC BẬT/TẮT TRONG UNITY INSPECTOR:** Khi triển khai, phải có **một tùy chọn Boolean/bật-tắt cơ chế tăng chi phí xây dựng HouseCell theo các bậc**. **BẬT:** chi phí vật liệu tăng theo số HouseCell toàn bản đồ với recipe bậc 1 Inspector, mốc số ô/bậc Inspector (mặc định 5) và tỷ lệ tăng lũy tiến Inspector (mặc định 10%). **TẮT:** **vẫn tiêu hao nguyên liệu**, nhưng **mọi HouseCell được xây với recipe bậc 1 hiện tại trong Inspector** bất kể toàn bản đồ đang có bao nhiêu ô; không tính phụ phí bậc tăng. **Tắt tăng giá KHÔNG có nghĩa là xây miễn phí**, không xóa/định giá lại chi phí thực mà Player đã trả cho các ô cũ. **[CHƯA CHỐT]** Công tắc mặc định bật hay tắt, tên field chính xác, quy tắc khi đang chơi mà chỉnh cấu hình; không tự đặt giá trị mặc định cho công tắc hoặc hành vi runtime chưa chọn.
- **Giữ số và phép tính đã chọn:** Chi phí bậc 1 mặc định **8 gỗ + 4 đá + 2 kim loại**, mức tăng lũy tiến mỗi bậc mặc định **10%**; mỗi vật liệu tính theo **`giá lý thuyết bậc 1 × (1 + r)^(bậc − 1)`** khi tăng giá BẬT, không làm tròn qua các bậc và chỉ làm tròn gần nhất lúc thanh toán, đúng **x,5 về số nguyên chẵn**. Khi tăng giá TẮT, recipe bậc 1 hiện tại được dùng trực tiếp (vật liệu nguyên). **TẤT CẢ con số cân bằng là mặc định chỉnh được Inspector** (§77); không hỏi lại khả năng điều chỉnh các con số. Text trừ vật liệu bay nhẹ sau click xây thành công phải phản ánh **số vật liệu thực tế vừa thanh toán**, theo giá tương ứng với trạng thái công tắc (§79).
- **Không thay đổi tháo dỡ:** Refund khi tháo hợp lệ theo tỷ lệ chung mặc định **50%**, **floor** từng loại (§§49–53). HouseCell Player đã trả giá nào thì hoàn dựa trên số thực trả lịch sử của chính ô đó, không định giá lại theo tổng ô toàn bản đồ/công tắc hiện tại; HouseCell dựng sẵn trên map chưa Player trả nguyên liệu hoàn dựa trên **recipe bậc 1 HIỆN TẠI trong Inspector vào lúc tháo**, như §§74–75. Không biến bật/tắt tăng giá thành bật/tắt trả vật liệu hay thay đổi quy tắc hoàn trả.
- **Vị trí đặt và gameplay giữ nguyên trừ ngoại lệ xây tách rời mới §88:** HouseCell vẫn là các ô người chơi trực tiếp đặt, **không có chọn hay phân 'nhà A/B'** (§86), mỗi click đặt tối đa một ô, giữ chuột không tự xây (§84), thiếu nguyên liệu vẫn giữ mode và báo thiếu, nhặt đủ vẫn phải click mới (§§80,83); preview bất hợp lệ đổi màu và hiện lý do, nếu đồng thời thiếu tài nguyên hiển thị cả hai cảnh báo (§§82,85); sau mỗi click thành công cập nhật chi phí ô tiếp theo theo tổng HouseCell hiện có, và sau Esc thì thoát mode và đóng bảng xây (§84). **[ĐÃ TRẢ LỜI — §88]** Cho phép bắt đầu **cụm HouseCell mới tách rời**, nhưng **mọi ô snap cùng lưới XZ thống nhất**, để sau này nối lại luôn thẳng hàng; không dùng lưới offset riêng theo cụm. Phạm vi tính giá vẫn toàn bản đồ (§87).

**[ĐÃ TRẢ LỜI — §88]** Cho phép xây HouseCell tách rời khỏi các ô đã có, nhưng tất cả HouseCell phải **nằm trên cùng lưới ô XZ thống nhất**, bảo đảm khi nối về sau vẫn thẳng hàng. Câu tiếp theo xem xét **địa hình dốc/chênh cao** mà không thay đổi yêu cầu canh hàng lưới theo XZ.

**Trạng thái:** HouseCell vẫn **CHƯA ĐƯỢC DUYỆT V1, CHƯA TRIỂN KHAI/TEST UNITY**. Chỉ ghi vào GDD và Project Context trên `ai-context`, không sửa `main`, gameplay, scripts, prefabs, assets hay roadmap.


## 88. Cho phép xây cụm HouseCell tách rời, nhưng mọi ô phải ngay hàng trên cùng lưới (31/10/2026)

**[LỰA CHỌN VÀ GHI CHÚ NGƯỜI DÙNG ĐƯỢC XÁC NHẬN TRONG Ý TƯỞNG HOUSECELL]** Người dùng chọn **“Cho phép xây HouseCell tách rời”** và ghi chú quan trọng: **“nhưng vẫn theo lưới ô nhé đề khi nối lại thì các ô đó vẫn ngay hàng.”** Ý định là có thể khởi tạo những **cụm ô riêng**, nhưng chúng không được lệch lưới khiến sau này nối ghép không thẳng hàng.

- **Được đặt HouseCell độc lập để bắt đầu cụm mới:** Dù trên bản đồ đã có các HouseCell/cụm ô khác, Player **được click đặt một HouseCell đơn lẻ ở vị trí trống cách xa ô cũ**, nếu vị trí hợp lệ và Inventory đủ nguyên liệu. Không bắt buộc ô đầu tiên của một cụm mới phải chung cạnh với ô đã tồn tại ở nơi khác. Không cần chọn, đặt tên hay khóa vào 'nhà A/B' (§86). Sau đó Player có thể tiếp tục mở rộng mỗi cụm bằng các ô liền cạnh phù hợp với quy tắc xây cũ.
- **MỘT LƯỚI HOUSECELL THỐNG NHẤT CHO TOÀN BẢN ĐỒ:** Các ô vừa đặt độc lập lẫn ô mở rộng phải **canh đúng các hàng/cột của CÙNG MỘT LƯỚI HouseCell trên mặt phẳng XZ**. Hình xem trước và vị trí đặt thực tế phải **snap vào những ô hợp lệ của cùng hệ lưới**, không cho mỗi cụm tự lấy gốc/độ lệch hoặc hướng lưới riêng gây lệch nhau. Khi khoảng trống giữa hai cụm được lấp bằng những HouseCell mới, cạnh của các ô phải **thẳng hàng để có thể nối chính xác**, không cần di chuyển/sửa vị trí các ô đã xây. Lưới HouseCell **khác với MapChunk/Chunk địa hình** (§§21–23); không tự gán kích thước HouseCell bằng kích thước MapChunk. Kích thước chính xác, gốc lưới cụ thể và kỹ thuật snap vẫn là chi tiết triển khai chưa chốt.
- **Giữ quy tắc liên thông khi NỐI, không ép toàn bản đồ liên thông:** Hai HouseCell được tính là nối nhau chỉ khi **chung đủ một cạnh theo bốn hướng trên XZ**, không phải chỉ chạm góc (§22). **Từng cụm ô liên thông** có thể tồn tại riêng khi chưa nối với các cụm khác. Quy tắc lịch sử 'mọi ô mở rộng phải kề ô hiện có' **không còn cấm ô đầu tiên của một cụm tách rời**; khi nối/mở rộng một cụm, quy tắc tiếp giáp cạnh vẫn có hiệu lực. Không thay đổi các luật đã xác nhận về tạo/ẩn vách ở cạnh chung (§23), điều kiện cửa chính/điều chỉnh cửa, hiển thị mái/trong-ngoài, vật cản và tháo dỡ; cách xử lý các yếu tố ấy khi hai cụm lớn hợp lại cần kiểm tra theo từng thiết kế, không suy diễn một hệ thống chọn nhà A/B.
- **Tính chi phí toàn bản đồ và toggle Inspector §87 giữ nguyên:** Mỗi HouseCell mới xét **TỔNG HouseCell hiện có trên toàn bản đồ trước thao tác**, bao gồm mọi cụm tách rời và ô có sẵn trên map; một cụm mới không đặt lại bậc giá. Inspector có công tắc bật/tắt **tăng chi phí theo bậc**; **BẬT** sử dụng bậc theo tổng ô toàn map (mốc mặc định 5 ô, tỷ lệ tăng mặc định 10%), **TẮT** vẫn tốn recipe nguyên liệu bậc 1 hiện tại, không phải xây miễn phí. Recipe bậc 1 mặc định **8 gỗ + 4 đá + 2 kim loại**; hoàn tháo dỡ mặc định 50% và floor từng loại; chi phí xây chỉ làm tròn gần nhất lúc thanh toán (x,5 về chẵn). Các giá trị cân bằng là **mặc định điều chỉnh được trong Unity Inspector (§77)**, không hỏi lặp về khả năng chỉnh Inspector. Trạng thái mặc định của toggle tăng giá chưa xác định.
- **Điều khiển/UX và phản hồi cũ giữ nguyên:** Chọn HouseCell một lần, **mỗi click tối đa một ô**, giữ chuột không auto-build (§§78,84), xây thành công vẫn giữ chế độ xây liên tiếp; thiếu vật liệu giữ mode và hiển thị thiếu cả trong bảng xây và gần preview (§80), nhặt đủ vẫn phải bấm đặt lại (§83); vị trí không hợp lệ đổi màu preview **và** nêu lý do (§82), sai vị trí đồng thời thiếu vật liệu thì hiện **cả hai nhóm cảnh báo** (§85); xây thành công mới hiện floating text cho **lượng nguyên liệu thực trả** (§79); Esc thoát chế độ và đóng bảng xây (§84).
- **[ĐÃ LÀM RÕ — §89]** Bản đồ chỉ có **một mặt đất phẳng, không dốc/chênh cao**, nên không cần quyết định nâng/đỡ sàn trên dốc. **[CHƯA CHỐT]** Chi tiết điểm gốc, kích thước ô, kỹ thuật snap; quy tắc phối hợp nhiều cửa chính/vùng mái khi hai cụm tách rời nối thành một cụm; phạm vi điều kiện cửa chính khi có nhiều cụm độc lập. Không tự biến chi tiết còn mở thành quyết định đã duyệt.

**[CÂU HỎI ĐƯỢC ĐÍNH CHÍNH — §89]** Người dùng khẳng định **game chỉ có một mặt đất bằng phẳng, không có dốc**, do đó câu hỏi lựa chọn xử lý địa hình dốc **không áp dụng và đã đóng**, không cần chọn phương án dựng nền móng. Câu tiếp theo tập trung vào cách xử lý cửa chính nếu hai cụm HouseCell được nối với nhau.

**Trạng thái:** HouseCell vẫn là **ý tưởng đang cân nhắc, CHƯA DUYỆT cho V1 và chưa triển khai/kiểm thử Unity**. Chỉ chỉnh GDD và Project Context trên `ai-context`, không sửa `main`, gameplay scripts, prefabs, assets hoặc roadmap.


## 89. Địa hình Zimbo.exe là một mặt phẳng duy nhất, không có dốc — đóng câu hỏi xử lý độ dốc HouseCell (31/10/2026)

**[NGƯỜI DÙNG ĐÍNH CHÍNH TRỰC TIẾP THAY CHO VIỆC CHỌN PHƯƠNG ÁN]** Người dùng nói **“game tôi ko có dóc chỉ có 1 bề mặt bằng nhau”**. Đây là thông tin thực tế về **định hướng bản đồ/gameplay**, không phải chọn giữa các giải pháp địa hình dốc trong câu 89.

- **Địa hình đã xác nhận:** Zimbo.exe **chỉ có một bề mặt mặt đất bằng phẳng, cùng cao độ**, không có dốc hay mặt đất cao thấp chênh nhau trong địa hình của game như câu hỏi trước suy diễn. Lưu quy tắc này cả ở **thông tin tổng quan §1** để AI không tiếp tục hỏi các trường hợp dốc hoặc tự đề xuất hệ thống thang nền. Không suy ra rằng không có độ cao Y cho camera, nhân vật, đạn, các object khác; chỉ nói **mặt đất gameplay** phẳng theo mô tả của người dùng.
- **HouseCell trên cùng mặt phẳng:** Giữ **MỘT lưới HouseCell chung trên XZ** cho mọi ô/cụm, gồm cụm tách rời (§88); snap hàng/cột chính xác để khi lấp khoảng trống nối các cụm, các ô gặp nhau **ngay hàng và chung trọn cạnh bốn hướng**, không chỉ chạm góc. Mọi vị trí xây hợp lệ vẫn cần kiểm tra ô đã bị chiếm hay có vật cản, Inventory, cửa/vách/mái và điều kiện xây HouseCell khác; **không cần cơ chế xử lý chênh cao địa hình, sàn nghiêng, chân đỡ nâng sàn, tự làm phẳng terrain hoặc đặt ngưỡng dốc**. Độ cao Y chính xác của prefab/sàn trên mặt phẳng là chi tiết thiết lập kỹ thuật, không tự gán con số.
- **Quy tắc giá và tương tác giữ nguyên:** Cho phép đặt ô HouseCell độc lập để bắt đầu cụm mới nhưng không có 'chọn nhà A/B' (§§86,88); chi phí bậc tính từ **tổng HouseCell đang tồn tại trên toàn bản đồ trước mỗi thao tác**, có **toggle Inspector bật/tắt tăng giá theo bậc** (§87): bật thì mặc định mốc 5 HouseCell/bậc và tăng 10% lũy tiến, tắt vẫn trả recipe cơ sở bậc 1, mặc định 8/4/2. Mọi con số cân bằng gameplay là mặc định điều chỉnh được Inspector (§77); giá xây làm tròn gần nhất khi thanh toán, đúng x,5 về chẵn; hoàn tháo mặc định 50% và floor từng vật liệu, không định giá lại các ô cũ. **Mỗi click chủ động tối đa một ô**, giữ chuột không xây nhiều ô, thiếu vật liệu vẫn giữ mode và báo thiếu, đủ lại cần click lại, xem trước vị trí sai đổi màu + hiện lý do và khi kèm thiếu nguyên liệu thì báo cả hai; xây thành công mới trừ tài nguyên và hiện floating text, Esc thoát mode đóng bảng (§§78–85).
- **[ĐÃ ĐÓNG — KHÔNG PHẢI CÂU HỎI CẦN TRẢ LỜI]** Các phương án cũ Q89 'chỉ xây nơi đủ phẳng' và 'nâng/đỡ sàn khi đất dốc' **không cần chọn** vì không tồn tại địa hình dốc trong phạm vi game được người dùng mô tả. Không tự mở lại câu hỏi nếu người dùng chưa thay đổi định hướng.
- **[ĐÃ TRẢ LỜI — §90]** Khi hai cụm HouseCell nối thành một, **giữ cả hai cửa chính nếu vẫn ở vách ngoài hợp lệ**; không tự xóa/gộp. **[CHƯA CHỐT]** Trường hợp cửa nằm trên vách sắp thành vách chung phải phối hợp với quy tắc dời cửa khi mở rộng (§25) và ẩn vách chung (§23); cách nhóm mái để ẩn khi Player đứng bên trong cấu trúc sau khi nối (câu 91).

**[ĐÃ TRẢ LỜI — §90]** Giữ lại **CẢ HAI cửa chính** khi nối hai cụm HouseCell nếu cả hai vẫn là cửa trên vách ngoài hợp lệ. Vấn đề tiếp theo chuyển sang **phạm vi ẩn mái** khi hai cụm ô đã nối, không làm lại câu hỏi cửa chính.

**Trạng thái:** HouseCell vẫn là **ý tưởng đang cân nhắc, CHƯA DUYỆT V1, CHƯA triển khai/test Unity**. Chỉ cập nhật hai tài liệu GDD và Project Context trên nhánh `ai-context`; không sửa `main`, gameplay, scripts, prefabs, assets hoặc roadmap.


## 90. Giữ cả hai cửa chính hợp lệ khi nối hai cụm HouseCell (31/10/2026)

**[LỰA CHỌN NGƯỜI DÙNG ĐÃ XÁC NHẬN TRONG Ý TƯỞNG HOUSECELL ĐANG CÂN NHẮC]** Người dùng chọn **“Giữ cả hai cửa chính”**, ghi chú **“Không có”**, cho tình huống **hai cụm HouseCell trước đây tách rời** được Player xây ô nối thành **một tập ô liên thông**, trong khi **mỗi cụm có một cửa chính trên vách ngoài**.

- **Quy tắc đã xác nhận:** Sau khi nối, **CẢ HAI CỬA CHÍNH đều được giữ và sử dụng làm lối vào** nếu **mỗi cửa vẫn nằm trên một vách biên ngoài hợp lệ** của cấu trúc đã nối. **Không tự xóa/bỏ một cửa, không tự gộp hai cửa thành một**, không quy định tối đa chỉ một cửa chính trên tập HouseCell liên thông. Quy tắc trước đó về **ít nhất một cửa chính hợp lệ** (§24) vẫn được thỏa mãn; lựa chọn mới khẳng định có thể **nhiều hơn một** cửa chính hợp lệ khi nối các cụm.
- **Không giữ cửa trên vách không còn hợp lệ bằng mọi giá:** Điều kiện người dùng đang chọn là **cả hai cửa vẫn ở vách ngoài hợp lệ**; nếu thao tác đặt ô khiến vị trí một cửa trở thành **vách chung/nội bộ cần ẩn**, **không được giữ nguyên prefab cửa treo ở cạnh đã biến mất**. Phải tương thích quy tắc **ẩn vách chung (§23)** và **cửa chính tự chuyển ra biên ngoài theo đúng hướng/đường thẳng khi MỞ RỘNG (§25)**, cùng luật hoàn trả vật gắn nếu vách biến mất (§48). **[ĐÃ TRẢ LỜI — §92]** Khi không thể dời một cửa chính khỏi vách mới thành vách chung thì **vẫn được xây nối và bỏ cửa đó CHỈ NẾU còn một cửa chính ngoài hợp lệ khác**; nếu không còn cửa ngoài hợp lệ, **chặn thao tác xây**. Không tự loại bỏ các cửa chính ngoài hợp lệ được giữ theo §90; không mặc định chuyển thành cửa phụ.
- **Không chia nhà A/B:** 'Hai cụm HouseCell' chỉ mô tả **hai tập ô chưa nối nhau trên lưới**, không phải Player phải chọn, đặt tên hoặc đổi nhà (§86). Có thể xây các cụm tách rời rồi nối chúng trên **cùng một lưới HouseCell XZ thống nhất**, các ô chung cạnh 4 hướng, không chỉ chạm góc (§88). Bản đồ game có **một mặt đất phẳng, không dốc/chênh cao địa hình** (§89).
- **Các quy tắc gameplay/chi phí khác không đổi:** Giá bậc theo **tổng số HouseCell đang tồn tại trên toàn bản đồ trước lần xây** (§87), có công tắc Inspector bật/tắt mức **tăng giá theo bậc**, tắt vẫn trả recipe bậc 1. Mặc định recipe bậc 1 **8 gỗ + 4 đá + 2 kim loại**, ngưỡng **5 ô/bậc**, tỷ lệ tăng **10% lũy tiến**, refund tháo dỡ **50%** làm tròn xuống, xây làm tròn gần nhất khi thanh toán và đúng x,5 về số chẵn. **Mọi con số cân bằng chỉ là mặc định chỉnh được trong Unity Inspector (§77)**; không hỏi lại. Chọn HouseCell một lần, **mỗi click tối đa một ô**, không auto-build bằng giữ chuột; thiếu vật liệu giữ mode và báo thiếu, nhận đủ vẫn phải click lại, preview sai vị trí đổi màu + lý do, hai lỗi cùng lúc hiện cả hai, text thực trả chỉ sau xây thành công, Esc thoát mode và đóng bảng (§§78–85).
- **[ĐÃ TRẢ LỜI — §§91–92]** Player ở trong bất kỳ HouseCell nào của **cụm đã nối** thì **ẩn toàn bộ mái của cụm liên thông hiện tại**, hiện lại khi ra ngoài (§91). Nếu cửa chính thành vách chung không thể dời, **được nối và bỏ cửa nếu còn ít nhất một cửa chính khác ngoài hợp lệ; nếu không thì chặn xây** (§92). Không tự thiết kế danh tính/selector nhà hay giới hạn số cửa mới.

**[ĐÃ TRẢ LỜI — §91]** Khi hai cụm HouseCell nối thành một, Player đi vào bất kỳ ô nào sẽ **ẩn TOÀN BỘ mái của cụm HouseCell đã liên thông**; không giữ vùng mái riêng dựa trên cụm trước khi nối. **[ĐÃ TRẢ LỜI — §92]** Khi cửa chính không thể dời sau khi nối cụm, vẫn được nối và bỏ cửa nếu có ít nhất một cửa chính ngoài hợp lệ khác; nếu không thì chặn xây. Câu tiếp theo hỏi về UX thông báo/xác nhận khi mất cửa.

**Trạng thái:** HouseCell vẫn chỉ là **ý tưởng đang cân nhắc, CHƯA DUYỆT cho V1, CHƯA triển khai/kiểm thử Unity**. Chỉ cập nhật GDD và Project Context trên `ai-context`, không sửa `main`, gameplay scripts, prefabs, assets hoặc roadmap.


## 91. Khi nối các cụm HouseCell, ẩn toàn bộ mái của cụm liên thông đã nối lúc Player vào trong (31/10/2026)

**[LỰA CHỌN NGƯỜI DÙNG ĐÃ XÁC NHẬN TRONG Ý TƯỞNG HOUSECELL ĐANG CÂN NHẮC]** Người dùng chọn **“Ẩn toàn bộ mái của cụm đã nối”**, ghi chú **“Không có”**.

- **Một cụm liên thông = một phạm vi ẩn mái:** Khi Player xây các HouseCell để nối hai (hoặc nhiều) cụm trước đây tách rời thành một **cụm HouseCell liên thông qua cạnh bốn hướng trên lưới XZ chung** (§88), các ô đó được xem như **cùng một nhóm mái** cho quy tắc ẩn mái đã chọn (§§28–30). Khi Player đứng **trong bất kỳ ô HouseCell nào của cụm đã nối**, **ẨN TOÀN BỘ phần mái của tất cả HouseCell thuộc cụm liên thông hiện tại**; không chỉ ẩn mái thuộc nhóm/cụm cũ mà Player đang đứng. Không dùng lịch sử từng cụm trước khi nối để chia ranh giới mái, không tạo thao tác chọn 'nhà A/B' (§86).
- **Đúng quy tắc trong/ngoài đã chốt:** Nếu Player **ra khỏi các HouseCell** và được xác định là **ngoài nhà** theo mặt bằng XZ (§29), mái đã ẩn phải **hiện lại**. Những **cụm HouseCell khác chưa kết nối** không tự ẩn mái chỉ vì Player đang trong cụm này. Các vùng trống không có HouseCell, kể cả lỗ trống kiểu donut giữa các ô, vẫn là **ngoài nhà**, không tự biến thành phòng có mái (§§25–29).
- **Chỉ là hiển thị, giữ logic gameplay:** Việc ẩn/hiện mái không xóa mái, không làm thay đổi collider, khả năng che mưa, phân loại IndoorOnly/OutdoorOnly/Both hoặc các hệ thống thời tiết. Hiệu ứng **vách thực sự che Player trở nên bán trong suốt** vẫn hoạt động độc lập theo thiết kế §§29–30, kể cả khi Player ngoài các ô HouseCell. Chưa tự chốt thời gian hiệu ứng, giải pháp render hay thứ tự làm mới mái trong từng frame.
- **Giữ các lựa chọn khác:** Có thể xây các cụm HouseCell tách rời nhưng toàn bộ các ô dùng một lưới XZ thống nhất (§88), địa hình là một mặt bằng phẳng (§89). Khi nối, **giữ cả hai cửa chính nếu vẫn ở vách ngoài hợp lệ** (§90); không tùy tiện loại bỏ một cửa. Chi phí xây bậc theo **tổng HouseCell hiện tồn tại trên TOÀN BẢN ĐỒ trước thao tác**, có **công tắc Inspector bật/tắt tăng chi phí theo bậc** (§87), mặc định giá bậc 1 **8 gỗ, 4 đá, 2 kim loại**, mốc **5 ô/bậc**, tăng **10% lũy tiến**, refund tháo mặc định **50%**; tất cả thông số cân bằng là **mặc định chỉnh được trong Unity Inspector** (§77). Tắt tăng giá vẫn phải trả recipe bậc 1, không miễn phí. Xây thanh toán làm tròn gần nhất (đúng x,5 về số chẵn), hoàn tháo làm tròn xuống; không đổi các quy tắc về Inventory, kiểm tra vị trí, đặt liên tiếp một click/một ô, Esc đóng bảng, và phản hồi UX §§78–85.
- **[ĐÃ TRẢ LỜI — §92]** Nếu cửa chính bị mất vị trí hợp lệ khi nối cụm và không thể dời ra vách ngoài (§25), **vẫn cho xây và bỏ cửa nếu còn ít nhất một cửa chính khác hợp lệ sau khi nối**, ngược lại **chặn lần xây**. §91 chỉ chốt cách ẩn mái; §92 chốt ngoại lệ về cửa. **[CHƯA CHỐT]** UX xác nhận/cảnh báo khi thực sự bỏ cửa (§93).

**[ĐÃ TRẢ LỜI — §92]** Nếu không thể chuyển cửa chính khỏi vách sẽ thành vách chung khi nối các cụm HouseCell, **vẫn cho nối và bỏ cửa đó nếu cấu trúc sau nối còn ít nhất một cửa chính ngoài hợp lệ khác**. Nếu không còn cửa hợp lệ thì từ chối lần xây, không thay đổi ô, vách, cửa hoặc vật liệu. Câu tiếp theo quyết định UX **thông báo/xác nhận trước việc mất cửa**, chưa được chốt.

**Trạng thái:** HouseCell vẫn **CHƯA DUYỆT V1, CHƯA TRIỂN KHAI/TEST Unity**. Chỉ cập nhật GDD + Project Context trên nhánh `ai-context`; không sửa `main`, scripts gameplay, prefabs, assets hay roadmap.


## 92. Vẫn cho nối cụm HouseCell và bỏ cửa chính không thể dời nếu còn cửa chính hợp lệ khác (31/10/2026)

**[LỰA CHỌN NGƯỜI DÙNG ĐÃ XÁC NHẬN TRONG Ý TƯỞNG HOUSECELL ĐANG CÂN NHẮC]** Người dùng chọn **“Cho nối và bỏ cửa không thể di chuyển”**, ghi chú **“Không có”**.

- **Ưu tiên bảo toàn cửa hợp lệ:** Khi một HouseCell được Player click đặt để **nối hai cụm HouseCell**, trước hết giữ cửa chính nếu nó vẫn nằm trên **vách ngoài hợp lệ** (§90); nếu cửa nằm trên vách sẽ thành vách chung cần ẩn (§23) thì **thử chuyển cửa ra vị trí vách ngoài hợp lệ** theo quy tắc khi MỞ RỘNG (§25). Không tự ý xóa cửa đang hợp lệ hoặc cửa có thể dời; giữ nhiều cửa chính ngoài hợp lệ nếu có (§90).
- **Ngoại lệ được chọn:** Nếu **không có vị trí vách ngoài hợp lệ để dời** một cửa chính sẽ mất điểm gắn vì vách chung, **cho phép xây HouseCell nối cụm và BỎ cửa chính đó** **CHỈ KHI** sau khi nối **vẫn còn ít nhất MỘT cửa chính KHÁC tại vách ngoài hợp lệ**. Không đặt giới hạn tối đa một cửa chính; nếu cả hai cửa chính vẫn hợp lệ thì **giữ cả hai** theo §90. Cửa mất vách không được giữ như một cửa bên trong trên vách đã bị ẩn.
- **Nếu mất cửa cuối cùng thì không xây:** Khi không còn bất kỳ cửa chính ngoài hợp lệ nào sau khi áp dụng ngoại lệ, **từ chối lần đặt HouseCell nối cụm**; **không tạo ô mới, không trừ nguyên liệu, không ẩn/thay vách và không xóa cửa cũ**. Phản hồi lý do không thể xây tại preview theo §82; nếu đồng thời không đủ nguyên liệu, hiển thị cả lý do và lượng vật liệu thiếu (§85). Chế độ đặt HouseCell liên tục tiếp tục hoạt động như một lần xây không thành công (§80). Không thay đổi quy tắc tối thiểu một cửa chính của §§24,39,45.
- **Xử lý vật dụng trên vách và chi phí:** Nếu thao tác nối thành công làm vách chung biến mất, vật đang gắn trên vách bị mất điểm gắn **thu hồi vào Inventory Player, phần tràn rơi xuống đất** theo §§47–48 và quy tắc drop tương ứng. **Chưa quyết định** việc prefab cửa chính bị bỏ có được hoàn lại như vật phẩm riêng hay không; không tự cấp hoàn phí, không áp dụng refund tháo dỡ một HouseCell cho chính việc bỏ cửa. Trừ đúng vật liệu **chỉ khi đã xây ô mới thành công**.
- **Giữ tất cả quyết định HouseCell khác:** Player không phải chọn 'nhà A/B' (§86). Được xây các cụm tách rời trên **một lưới HouseCell XZ thống nhất** (§88); terrain một mặt đất phẳng duy nhất (§89). Khi nối, Player vào bất kỳ HouseCell nào thì ẩn **toàn bộ mái của cụm liên thông hiện tại** (§91); ra ngoài hiện lại và không ẩn các cụm khác. Chi phí bậc của ô mới xác định từ **tổng HouseCell tồn tại trên toàn bản đồ trước thao tác**, Inspector có công tắc bật/tắt tăng giá (§87); bật dùng recipe bậc 1 mặc định 8 gỗ + 4 đá + 2 kim loại, mốc mặc định 5 HouseCell/bậc, tăng mặc định 10% lũy tiến; tắt vẫn phải trả recipe bậc 1, không miễn phí. Mọi con số cân bằng chỉ là **mặc định chỉnh được trong Inspector** (§77); xây chỉ làm tròn gần nhất lúc thanh toán, đúng x,5 về số chẵn; hoàn tháo mặc định 50% floor theo nguyên liệu thực trả. Chọn HouseCell một lần, **mỗi click tối đa một ô**, không tự xây hàng loạt khi giữ chuột, thiếu vật liệu giữ mode và báo thiếu, đủ lại vẫn phải click xác nhận mới, preview vị trí sai đổi màu và có lý do, đồng thời sai vị trí/thiếu vật liệu báo cả hai, thành công mới hiện floating text nguyên liệu đã trừ, Esc thoát mode và đóng bảng (§§78–85).
- **[ĐÃ TRẢ LỜI — §93]** Khi click nối hợp lệ và cửa chính không thể dời phải bị bỏ theo §92, **tự hoàn thành xây và bỏ cửa NGAY, KHÔNG popup xác nhận và KHÔNG thông báo riêng việc mất cửa**. Các feedback thông thường về trừ vật liệu thành công/lỗi xây vẫn giữ. **[CHƯA CHỐT — Q94]** Bản thân prefab/module cửa chính bị bỏ có được hoàn/thu hồi thành vật phẩm riêng hay không; không tự tạo chính sách thu hồi.

**[ĐÃ TRẢ LỜI — §93]** Khi Player chủ động click nối cụm đủ điều kiện, cửa chính không thể dời bị **tự bỏ trong thao tác xây ngay**, không cần hộp thoại xác nhận và **không có thông báo bổ sung** về cửa. Câu hỏi kế tiếp còn mở về **có thu hồi riêng prefab cửa bị bỏ vào Inventory hay không**, không lặp lại UX thông báo.

**Trạng thái:** HouseCell vẫn là **ý tưởng GDD CHƯA DUYỆT V1, CHƯA triển khai/kiểm thử Unity**. Chỉ sửa GDD và Project Context trên nhánh `ai-context`, không chỉnh `main`, gameplay, scripts, prefabs, assets hoặc roadmap.


## 93. Click là nối cụm và tự bỏ cửa chính không thể dời, không có thông báo riêng (31/10/2026)

**[LỰA CHỌN NGƯỜI DÙNG ĐÃ XÁC NHẬN TRONG Ý TƯỞNG HOUSECELL ĐANG CÂN NHẮC]** Người dùng chọn **“Tự xây không cần thông báo thêm”**, ghi chú **“Không có”**, cho tình huống nối cụm HouseCell hợp lệ theo §92 nhưng một cửa chính không thể dời sẽ bị loại bỏ.

- **Một click hợp lệ thực hiện luôn thao tác:** Khi Player **chủ động click** để đặt một HouseCell nối hai cụm, nếu tất cả điều kiện xây đều hợp lệ, hệ thống **xây ngay một HouseCell, thanh toán đúng nguyên liệu và tự xử lý bỏ cửa chính không thể dời ngay trong cùng thao tác**, với điều kiện **sau khi nối vẫn còn ít nhất một cửa chính khác ở biên ngoài hợp lệ** (§92). **Không yêu cầu Player click lần hai hoặc bật popup xác nhận**, không biến thành một lệnh xây chờ duyệt.
- **Không có thông báo BỔ SUNG về cửa bị bỏ:** Không hiển thị popup xác nhận, toast, dòng cảnh báo riêng hay thông báo trạng thái 'đã bỏ cửa chính' sau thao tác thành công. Đây là **quy tắc UX riêng cho việc tự bỏ cửa**, không có nghĩa giấu trạng thái chi phí/lỗi xây đã được chốt: vẫn phải hiện giá hiện hành và tài nguyên thiếu ở bảng xây + gần preview (§78); sai vị trí đổi màu preview và hiện lý do (§82); đồng thời vị trí sai và thiếu nguyên liệu hiện cả hai nhóm cảnh báo (§85); sau khi xây thành công vẫn hiện **floating text số lượng từng loại vật liệu thực tế đã trừ** (§79). Không dùng lựa chọn 'không thông báo thêm' để xóa các phản hồi khác đó.
- **Không tự động xây ngoài click:** Vẫn là chế độ **chọn HouseCell một lần, mỗi click tối đa một ô, xây xong tiếp tục giữ mode**, không tự xây hàng loạt khi giữ chuột (§84). Đủ nguyên liệu trở lại vẫn cần click mới (§83); thiếu vật liệu hoặc đặt sai điều kiện không xây/trừ và không thoát mode (§80). Esc thoát chế độ đặt và đóng bảng xây (§84).
- **Điều kiện cửa phải được kiểm tra trước khi thay thế vách:** Luôn **giữ các cửa chính còn hợp lệ ở vách ngoài** (§90), thử **dời cửa bị ảnh hưởng ra biên ngoài hợp lệ** theo §25 khi nó sắp nằm trên vách chung (§23); chỉ khi không thể dời mới bỏ cửa theo §92. Nếu sau xử lý **không còn ít nhất một cửa chính hợp lệ**, click bị **từ chối** và không tạo HouseCell, không trừ vật liệu, không xóa vách/cửa; báo lý do không hợp lệ theo §82. Vật đang gắn vào vách bị ẩn xử lý thu hồi/rơi đồ theo §48. **[ĐÃ TRẢ LỜI — §94]** Cửa chính bị bỏ theo ngoại lệ §92 **trở thành item cửa thu hồi vào Inventory Player**; nếu túi không đủ chỗ thì phần dư **rơi ra đất để nhặt lại**. **Không tự hoàn vật liệu xây HouseCell/chi phí dựng cửa**, đây chỉ là thu hồi chính item cửa bị mất vị trí gắn.
- **Bảo toàn các quy tắc trước:** Có thể xây HouseCell tách rời nhưng tất cả nằm trên **một lưới HouseCell XZ thống nhất** (§88) trên bản đồ **một mặt đất phẳng** (§89); không có thao tác chọn 'nhà A/B' (§86). Player vào một ô trong cụm đã nối thì ẩn toàn bộ mái của **cụm liên thông hiện tại**, ra ngoài thì hiện mái; các cụm chưa nối không bị ảnh hưởng (§91). Giá xây bậc theo **tổng số HouseCell hiện tồn tại trên toàn bản đồ ngay trước click**, khi Inspector **bật công tắc tăng giá theo bậc**; khi **tắt** vẫn thanh toán recipe bậc 1, không miễn phí (§87). Thông số mặc định bậc 1 **8 gỗ + 4 đá + 2 kim loại**, mốc **5 ô/bậc**, tăng **10% lũy tiến**, hoàn tháo dỡ **50%** floor; mọi con số cân bằng **chỉnh được trong Inspector** (§77). Chi phí làm tròn gần nhất lúc thanh toán, x,5 về chẵn, không định giá lại ô đã xây; ô dựng sẵn chưa Player thanh toán hoàn theo recipe bậc 1 Inspector hiện hành lúc tháo.
- **[ĐÃ TRẢ LỜI — §94]** Cửa chính bị bỏ **được thu hồi thành vật phẩm cửa về Inventory**, nếu túi đầy thì phần không chứa được **rơi xuống đất** để nhặt lại; áp dụng luật tràn túi/vật phẩm rơi đã xác nhận. Chưa chốt **có cần tốn nguyên liệu bổ sung khi lắp lại item cửa thu hồi** (§95). Không tự tạo hoàn nguyên liệu xây HouseCell.

**[ĐÃ TRẢ LỜI — §94]** Khi nối cụm phải bỏ cửa chính không thể dời (§92), **module/prefab cửa được thu hồi thành một vật phẩm cửa trong Inventory Player; nếu không còn chỗ thì rơi ra đất để nhặt lại**. Không thông báo riêng (§93). Các vật gắn vách khác vẫn thu hồi theo §48. Câu tiếp theo hỏi **việc sử dụng item cửa đã thu hồi để lắp lại có tốn thêm nguyên liệu hay không**, chưa chốt.

**Trạng thái:** HouseCell vẫn là **ý tưởng đang cân nhắc, CHƯA ĐƯỢC DUYỆT cho V1 và CHƯA triển khai/test Unity**. Chỉ cập nhật GDD và Project Context trên `ai-context`; không sửa `main`, gameplay code, prefabs, assets hoặc roadmap.


## 94. Cửa chính bị tự bỏ khi nối cụm được thu hồi thành item về túi Player (31/10/2026)

**[LỰA CHỌN TRỰC TIẾP NGƯỜI DÙNG TRONG Ý TƯỞNG HOUSECELL ĐANG CÂN NHẮC]** Người dùng trả lời **“cửa về túi đề”** trong ngữ cảnh câu 94, xác nhận lựa chọn **THU HỒI CỬA CHÍNH bị bỏ về Inventory Player**. Đó là cánh cửa/module cửa bị loại bỏ khi nối các cụm HouseCell, không phải tháo HouseCell hay hoàn vật liệu cho ô xây.

- **Thu hồi cửa bị loại bỏ:** Khi Player chủ động click xây HouseCell nối các cụm, nếu một cửa chính nằm trên vách sẽ thành **vách chung phải ẩn** và không thể chuyển đến vách ngoài hợp lệ (§§23,25), nhưng **sau thao tác vẫn còn ít nhất một cửa chính ngoài hợp lệ khác** (§92), game **xây ô nối và thu hồi cánh cửa/module cửa chính bị bỏ thành item cửa đưa thẳng vào Inventory Player**. Cửa không tự mất không dấu vết. Khi túi Player không còn đủ chỗ, **phần item cửa không chứa được rơi xuống đất dưới dạng vật phẩm nhặt lại được**, không chặn thao tác nối chỉ vì túi đầy, theo các luật thu hồi và tràn túi/drop §47–§60. Không tự tạo khoản refund riêng bằng gỗ/đá/kim loại hay hoàn chi phí dựng cửa; item cửa và tài nguyên xây HouseCell là hai việc khác nhau.
- **Không thay đổi thứ tự bảo toàn cửa:** **Giữ nguyên tất cả cửa chính vẫn hợp lệ trên vách ngoài** (§90). Nếu một cửa mất vách nhưng có nơi dời hợp lệ, **ưu tiên di chuyển cửa** theo quy tắc mở rộng (§25), không thu hồi cửa còn có thể tiếp tục hoạt động. **Chỉ khi không dời được** mới bỏ và đưa cửa vào túi, **với điều kiện còn ít nhất một cửa chính ngoài hợp lệ khác** (§92). Nếu sau thao tác không còn cửa chính nào hợp lệ, **chặn xây**, không trừ vật liệu, không xóa/thay cửa hoặc vách, và không phát sinh item cửa thu hồi từ một thao tác không thành công.
- **Không thông báo riêng vẫn giữ (§93):** Người chơi **click là xây một ô và tự thu hồi cửa theo các điều kiện**, không cần hộp thoại xác nhận, không thêm toast/cảnh báo riêng thông báo việc cửa bị bỏ/thu hồi. **Vẫn giữ mọi phản hồi đã chọn**: giá và lượng thiếu trong bảng + gần preview (§78), vị trí sai đổi màu preview và có lời giải thích (§82), thiếu vật liệu cùng vị trí sai thì hiện cả hai (§85), xây thành công vẫn hiện floating text từng nguyên liệu thực tế vừa trừ (§79). Vật dụng *khác* bị mất điểm gắn trên vách bị ẩn vẫn thu hồi vào Inventory, dư rơi đất theo §48; không tự xóa đồ.
- **[ĐÃ TRẢ LỜI — §95]** Dùng lại item cửa chính thu hồi để lắp lên một vách ngoài HouseCell hợp lệ **CHỈ tiêu thụ item cửa trong Inventory; KHÔNG tốn thêm nguyên liệu lắp đặt**. Nếu lắp không hợp lệ thì không dùng mất item. Giữ quyền thay vách bằng prefab cửa/cửa sổ (§24), không tự định giá chế tạo cửa mới hay thay đổi stack Inventory. **[CHƯA CHỐT]** Player có thể chủ động tháo một cửa chính đang lắp để lấy item về túi hay không (§96).
- **Các quy tắc HouseCell khác giữ nguyên:** Không chọn/chuyển 'nhà A/B' (§86); được đặt cụm HouseCell tách rời nhưng **MỘT lưới XZ HouseCell chung** để nối lại thẳng hàng (§88), bản đồ chỉ **một mặt đất phẳng** (§89). Sau khi nối, Player đứng trong một ô bất kỳ của cụm liên thông thì ẩn **toàn bộ mái của cụm đó**, ra ngoài hiện lại, cụm khác chưa nối không bị ảnh hưởng (§91). Chi phí bậc HouseCell tính theo **TỔNG ô hiện có trên toàn bản đồ ngay trước khi xây** (§87); Inspector có toggle bật/tắt tăng chi phí theo bậc: bật mặc định mốc 5 ô/bậc và +10% lũy tiến, tắt vẫn phải thanh toán recipe bậc 1 mặc định 8 gỗ + 4 đá + 2 kim loại, không xây miễn phí. **Mọi con số cân bằng là mặc định điều chỉnh được Unity Inspector** (§77), không hỏi lặp. Giá xây làm tròn gần nhất chỉ khi thanh toán, x,5 về số chẵn; hoàn tháo mặc định 50% floor theo từng lượng thực trả; HouseCell đã có trên map chưa Player trả sử dụng recipe bậc 1 Inspector hiện tại vào lúc tháo. Mỗi click tối đa một ô, giữ chuột không auto-build; thiếu vật liệu giữ mode, có đủ vẫn click lại; Esc thoát mode và đóng luôn bảng xây dựng (§§78–85).

**[ĐÃ TRẢ LỜI — §95]** Lắp lại item cửa chính thu hồi trên vách ngoài hợp lệ **chỉ tiêu thụ item cửa đang có trong Inventory, không tốn thêm gỗ/đá/kim loại**. Chi tiết tại §95; câu hỏi tiếp theo chuyển sang **có cho Player chủ động tháo riêng cửa chính đang lắp để thu hồi về túi hay không**.

**Trạng thái:** HouseCell vẫn là **ý tưởng GDD CHƯA DUYỆT V1, CHƯA code/test Unity**. Chỉ sửa hai tài liệu GDD và Project Context trên nhánh `ai-context`, không sửa `main`, gameplay code, prefabs, assets hoặc roadmap.


## 95. Lắp lại cửa chính thu hồi từ Inventory không tốn thêm vật liệu xây dựng (31/10/2026)

**[LỰA CHỌN NGƯỜI DÙNG ĐÃ XÁC NHẬN TRONG Ý TƯỞNG HOUSECELL ĐANG CÂN NHẮC]** Người dùng chọn **“Chỉ dùng cửa trong túi, không tốn nguyên liệu thêm”** cho câu 95. Đây là lựa chọn **về chi phí lắp lại item cửa chính được thu hồi**, không phải tuyên bố toàn bộ hệ thống xây nhà miễn phí.

- **Tiêu thụ item cửa khi lắp lại thành công:** Khi Player có **một item cửa chính đã thu hồi** từ thao tác nối cụm HouseCell (§94) và lắp vào **vách ngoài HouseCell hợp lệ** theo quyền đặt/thay vách cửa (§24), lần lắp thành công **lấy item cửa đó khỏi Inventory và gắn cửa lên vách tương ứng**. **Không trừ thêm gỗ, đá hoặc kim loại và không tạo một loại chi phí lắp đặt thứ hai.** Item cửa trong túi là vật phẩm cần có cho chính thao tác tái lắp; không tự tạo cánh cửa nếu không có item. Các quy tắc trạng thái cửa chính phải hợp lệ, tối thiểu một cửa chính cho cấu trúc còn tồn tại, vẫn giữ nguyên.
- **Không mất item nếu lắp thất bại:** Nếu vách định lắp không hợp lệ, không có chỗ gắn đúng hoặc trong túi không có item cửa cần dùng, **không tự lắp cửa hoặc sửa vách và không tiêu thụ item cửa**. Không tự quyết định thiết kế ghost/preview riêng cho thao tác đặt cửa qua câu hỏi này; những thông báo lỗi đã chọn cho xây HouseCell vẫn giữ, không áp đặt máy móc lên giao diện đặt cửa chưa được thiết kế.
- **Phân biệt chi phí lắp cửa với chi phí HouseCell:** Đây là **dùng lại cánh cửa thu hồi**, không trả thêm nguyên liệu *khi lắp cửa*. Khi Player **xây HouseCell mới**, chi phí ô mới vẫn theo **tổng số HouseCell hiện tồn tại trên toàn bản đồ trước thao tác** với công tắc Inspector bật/tắt tăng giá theo bậc (§87): bật dùng recipe bậc 1 mặc định 8 gỗ/4 đá/2 kim loại, mốc mặc định 5 ô/bậc, mức tăng mặc định 10% lũy tiến; tắt tăng giá vẫn thanh toán recipe bậc 1, **không xây miễn phí**. Mọi số cân bằng là **mặc định chỉnh được trong Inspector** (§77); không hỏi lặp về Inspector. Chi phí xây gần nhất lúc thanh toán (đúng x,5 về số nguyên chẵn), hoàn tháo mặc định 50% làm tròn xuống theo lượng Player đã trả, ô map sẵn chưa Player trả hoàn theo recipe bậc 1 Inspector lúc tháo. **Chưa quyết định** recipe tạo/craft một item cửa **mới** nếu người chơi chưa có item cửa; không tự tính giá ấy từ HouseCell.
- **Các luật khác không đổi:** Khi nối hai cụm, giữ tất cả cửa ngoài hợp lệ (§90); nếu cửa sắp thành vách chung thì ưu tiên dời theo luật cũ (§25), chỉ khi không thể dời mới thu hồi cửa về Inventory với overflow rơi đất (§94), nếu sau đó vẫn còn cửa chính khác hợp lệ (§92). Xử lý tự động này **không có popup hoặc thông báo cửa riêng** (§93), nhưng feedback xây HouseCell về giá/thiếu nguyên liệu, lỗi vị trí, floating text sau xây vẫn như §§78–85. Player được xây các cụm HouseCell riêng biệt trên **một lưới XZ chung** (§88) với **mặt đất phẳng** (§89), không thao tác chọn 'nhà A/B' (§86). Player vào bất kỳ HouseCell thuộc cụm đã nối thì **ẩn TOÀN BỘ mái của cụm hiện đang liên thông**, ra ngoài hiện lại (§91). Quy tắc thu hồi vật gắn trên vách (§48) vẫn giữ, không tạo refund mới cho cửa.
- **[ĐÃ TRẢ LỜI — §96]** Player **được chủ động tháo riêng cửa chính trên vách thành item cửa về Inventory**, khi **sau tháo vẫn còn ít nhất một cửa chính khác ở vách ngoài hợp lệ của cùng cụm liên thông**; túi đầy thì item rơi đất. Không cho tháo riêng cửa chính cuối cùng. **[CHƯA CHỐT — §97]** Kết cấu/vách sau khi tháo là vách kín hay lối mở, và UX thao tác tháo riêng chưa được quyết định.

**[ĐÃ TRẢ LỜI — §96]** Cho phép Player **chủ động tháo cửa chính đang lắp và thu hồi item cửa về túi**, chỉ khi sau tháo còn ít nhất một cửa chính khác ở vách ngoài hợp lệ của cùng cụm HouseCell; túi đầy thì item rơi đất. Câu tiếp theo §97 hỏi **vách còn lại kín hay mở** sau khi lấy cửa đi.

**Trạng thái:** HouseCell vẫn là **ý tưởng CHƯA DUYỆT cho V1, CHƯA triển khai hoặc test Unity**. Chỉ chỉnh GDD và Project Context trên `ai-context`; không sửa `main`, gameplay scripts, prefabs, assets hoặc roadmap.


## 96. Cho phép Player chủ động tháo cửa chính về Inventory khi vẫn còn cửa chính khác hợp lệ (31/10/2026)

**[LỰA CHỌN NGƯỜI DÙNG ĐÃ XÁC NHẬN TRONG Ý TƯỞNG HOUSECELL ĐANG CÂN NHẮC]** User chọn **“Cho phép tháo cửa thủ công”**, ghi chú **“Không có”**, cho câu hỏi về tháo riêng một cửa chính đang lắp trên vách HouseCell.

- **Được chủ động tháo riêng cửa chính:** Player có quyền chọn tháo một **cửa chính hiện đang lắp ở vách ngoài hợp lệ** và **lấy lại chính cửa đó thành item trong Inventory**. Đây là thao tác riêng với tháo HouseCell, chỉ gỡ module cửa, **không xóa ô HouseCell**, không thay đổi liên thông giữa các ô, không mặc nhiên hoàn trả nguyên liệu đã xây HouseCell. Chưa quyết định chính xác thao tác trên UI/bảng xây hoặc có cần click giữ nào khác; không tự đặt cơ chế điều khiển mới.
- **Điều kiện bắt buộc giữ cửa chính khác:** Chỉ thực hiện tháo khi **sau thao tác vẫn còn ít nhất MỘT cửa chính KHÁC hợp lệ trên vách ngoài của cùng cụm HouseCell liên thông**. Quy tắc tối thiểu một cửa chính (§24) được bảo toàn; việc có nhiều cửa chính hợp lệ vẫn được phép (§90). **Nếu đang định tháo cửa chính cuối cùng của cụm thì TỪ CHỐI thao tác**, không đổi module cửa/vách, không trừ/sinh item và hiển thị lý do phù hợp. Không lấy việc cụm tách rời khác có cửa làm ngoại lệ để bỏ cửa chính cuối cùng ở cụm đang xét; không thiết kế selector nhà A/B (§86). Quy tắc tháo một HouseCell hoặc tháo HouseCell cuối cùng (§§39,42–45) là thao tác **khác**, giữ nguyên các điều kiện và ngoại lệ của chúng.
- **Thu hồi theo sức chứa của Inventory:** Nếu đủ sức chứa, item cửa được đưa vào túi Player. Nếu túi **đầy hoặc không đủ chỗ**, phần item cửa không chứa được **rơi xuống mặt đất thành vật phẩm nhặt lại được** theo luật thu hồi/overflow đã xác nhận (§§47–60,94). **Không chặn thao tác tháo riêng chỉ vì túi đầy, không làm mất cửa**. Không tạo refund bằng gỗ/đá/kim loại hoặc tính phí tháo cửa chưa được chọn; áp dụng luật chung về item/Inventory, không phát minh giá bán, crafting recipe hay số lượng stack mới.
- **Lắp lại vẫn chỉ dùng item cửa:** Sau khi thu hồi, có thể sử dụng lại item cửa trên **vách ngoài hợp lệ**, lần lắp thành công **tiêu thụ đúng item cửa** mà **không cần thêm nguyên liệu lắp** (§95); nếu không hợp lệ thì không tiêu item. Trong trường hợp nối hai cụm làm cửa chính không thể dời, hệ thống tự bỏ và thu hồi cửa theo §§92–94, **không popup/thông báo riêng về bỏ cửa** (§93). Quy tắc **không thông báo riêng** này chỉ chốt cho thao tác nối tự động, không mặc định áp dụng cho UI tháo thủ công.
- **Giữ nguyên bối cảnh HouseCell:** Có thể xây các cụm tách rời trên **MỘT lưới HouseCell XZ chung** (§88), mặt đất gameplay **một mặt phẳng, không dốc** (§89). Khi Player vào bất kỳ HouseCell của cụm liên thông hiện tại, ẩn toàn bộ mái cụm, ra ngoài mái hiện lại (§91); không cần chọn/chuyển nhà A/B (§86). Giá xây HouseCell mới vẫn tính bậc theo **TỔNG số ô HouseCell hiện có trên TOÀN bản đồ trước mỗi click**, có Inspector toggle bật/tắt tăng chi phí theo bậc (§87), bật với tham số mặc định 5 ô/bậc, +10% lũy tiến, tắt vẫn thanh toán recipe bậc 1 mặc định 8 gỗ/4 đá/2 kim loại. **Mọi con số cân bằng là giá trị mặc định chỉnh được Unity Inspector** (§77); không hỏi lặp. Giá xây làm tròn gần nhất đúng x,5 về số nguyên chẵn khi trả, hoàn tháo HouseCell mặc định 50% làm tròn xuống theo chi phí thực trả. Vẫn giữ mỗi click chủ động xây tối đa một HouseCell, giữ chuột không auto-build, thiếu vật liệu giữ mode, preview sai vị trí đổi màu + lý do, vừa thiếu vừa sai hiển thị cả hai cảnh báo, xây thành công mới floating text nguyên liệu thực trừ, Esc thoát mode và đóng bảng (§§78–85).
- **[ĐÃ TRẢ LỜI — §97]** Khi tháo thủ công cánh cửa chính, **GIỮ LỐI ĐI TRỐNG**, không tự thay bằng vách kín; cánh cửa đã tháo thành item Inventory (§96). Lối trống không thay thế một cửa chính hợp lệ, nên không được tháo cửa chính cuối cùng. **[CHƯA CHỐT — §98]** Player có thể chủ động bịt lối trống bằng vách kín sau đó hay chỉ được lắp lại cửa; UX thao tác tháo cửa thủ công cũng chưa chốt.

**[ĐÃ TRẢ LỜI — §97]** Khi Player chủ động tháo cửa chính thành item Inventory, **lối đi ở vị trí cửa vừa tháo vẫn TRỐNG và đi qua được, không biến thành vách kín**. Câu hỏi tiếp theo chuyển sang quyền **lấp lối trống bằng vách kín trong một thao tác chỉnh sửa riêng**, không thay đổi việc tháo.

**Trạng thái:** HouseCell vẫn là **ý tưởng đang cân nhắc, CHƯA DUYỆT cho V1 và chưa triển khai/kiểm thử Unity**. Chỉ sửa đúng hai tài liệu GDD + Project Context trên `ai-context`, không sửa main, scripts, prefabs, assets hoặc roadmap.


## 97. Sau khi tháo thủ công cửa chính, giữ nguyên lối đi trống thay vì tự tạo vách kín (31/10/2026)

**[LỰA CHỌN NGƯỜI DÙNG ĐÃ XÁC NHẬN TRONG Ý TƯỞNG HOUSECELL ĐANG CÂN NHẮC]** User chọn **“Giữ lối đi trống”**, ghi chú **“Không có”**.

- **Hành vi sau khi tháo cửa:** Khi Player **chủ động tháo riêng một cửa chính** theo §96, **cánh cửa/module cửa được thu hồi thành item về Inventory** (nếu túi đầy thì item cửa rơi đất để nhặt theo các luật overflow trước). Vị trí cửa trên **vách ngoài của HouseCell vẫn là một ô cửa/lối đi TRỐNG, không có cánh cửa**, **KHÔNG tự đóng thành một đoạn vách kín** và không giữ bộ phận cánh cửa có thể cản đường đi qua. Cụm HouseCell, floor, mái và các vách khác vẫn hiện hữu theo các luật đã xác nhận. Chi tiết hình dạng khung cửa, tác động gió/mưa/AI hay vật thể đi qua còn chưa được định riêng bởi câu 97, không tự thiết kế thêm.
- **Lối trống không phải cửa chính:** Sau tháo, **vị trí không còn cánh cửa chính không được tính là cửa chính hợp lệ**, dù vẫn là lối đi. Theo §§24,96, **chỉ được tháo nếu một CỬA CHÍNH KHÁC hợp lệ còn trên vách ngoài của CÙNG cụm HouseCell liên thông**. Tháo cửa cuối cùng bị từ chối hoàn toàn: giữ nguyên cửa/vách, không cấp item. Các cụm tách rời khác không thay được điều kiện này; không thiết kế chọn nhà A/B (§86).
- **Phân biệt các cơ chế:** §97 chỉ quyết định trạng thái **SAU THÁO CỬA THỦ CÔNG**, không sửa quy tắc **ẩn vách chung khi xây nối hai cụm** (§23) hay tự chuyển/thu hồi cửa khi nối (§§25,90,92–94). Không tự hoàn nguyên liệu HouseCell, không tạo phí tháo mới hoặc quyết định phí/chế tạo vách khác. Cửa đã thu hồi có thể lắp lại ở **vách ngoài hợp lệ** bằng cách **tiêu thụ đúng item cửa trong túi, không thêm nguyên liệu lắp** (§95). Nếu lắp không hợp lệ, item không mất.
- **Trạng thái indoor/outdoor không đổi:** Vẫn phân loại Player ở **trong nhà nếu đứng trên ô HouseCell**, ngoài nhà nếu không đứng trên ô (kể cả sân trống trong vòng ô), theo §29; **một lối đi trống trên vách ngoài không tự thay đổi định nghĩa vùng trong nhà**. Khi Player vào bất kỳ HouseCell nào thuộc cụm liên thông hiện tại, ẩn toàn bộ mái của cụm, ra ngoài hiện lại (§91); ẩn mái chỉ thuộc phần hiển thị, không xóa mái hay đặc tính che mưa/collider. Không mặc định hệ thống cửa trống mới thay đổi thời tiết.
- **Bảo toàn quy tắc gameplay/UX và cân bằng:** Được xây HouseCell khởi đầu cụm riêng nhưng tất cả snap vào **MỘT lưới HouseCell XZ chung** (§88), mặt đất gameplay **một mặt phẳng** (§89). Giá xây theo **TỔNG số HouseCell hiện có toàn bản đồ trước lần xây**, Inspector có toggle BẬT tăng giá theo bậc mặc định mốc 5 ô/bậc, +10% lũy tiến/TẮT vẫn trả recipe bậc 1 mặc định 8 gỗ + 4 đá + 2 kim loại (§87); **mọi con số cân bằng là mặc định chỉnh được Inspector (§77)**, không hỏi lại. Xây gần nhất lúc thanh toán đúng x,5 về số nguyên chẵn, hoàn tháo HouseCell mặc định 50% floor theo vật liệu thực trả. Chọn HouseCell một lần, mỗi click tối đa 1 ô; giữ chuột không auto-build, thiếu vật liệu giữ mode, đủ lại cần click mới; preview sai vị trí đổi màu và hiện lý do, lỗi vị trí và thiếu vật liệu cùng lúc hiện cả hai, xây thành công mới floating text số liệu thực trừ, Esc thoát mode và đóng bảng (§§78–85).
- **[ĐÃ TRẢ LỜI — §98]** Player **được chủ động bịt lối đi trống thành vách kín bằng thao tác sửa vách RIÊNG**, không tự tạo tường ngay lúc tháo cửa (§97) và không tự dùng mất item cửa đã thu hồi. **[CHƯA CHỐT — §99]** Chi phí vật liệu cho thao tác sửa/bịt vách kín; UI thao tác sửa vách/tháo cửa thủ công vẫn chưa chốt. Không suy diễn vách kín được tạo miễn phí hoặc tốn vật liệu khi chưa có lựa chọn.

**[ĐÃ TRẢ LỜI — §98]** Người dùng cho phép **chủ động đổi lối đi trống thành vách kín bằng thao tác sửa vách riêng**. Thao tác tháo cửa trước đó vẫn chỉ để lối trống (§97), không tự dựng tường. Câu tiếp theo §99 là **chi phí riêng của thao tác dựng lại vách kín**, chưa được quyết định.

**Trạng thái:** HouseCell vẫn là **ý tưởng đang cân nhắc, CHƯA DUYỆT cho V1 và CHƯA triển khai/test Unity**. Chỉ sửa hai tài liệu GDD + Project Context trên nhánh `ai-context`; không sửa `main`, gameplay, scripts, prefabs, assets hoặc roadmap.


## 98. Cho phép Player chủ động sửa lối đi trống thành vách kín (31/10/2026)

**[LỰA CHỌN NGƯỜI DÙNG ĐÃ XÁC NHẬN TRONG Ý TƯỞNG HOUSECELL ĐANG CÂN NHẮC]** Người dùng chọn **“Cho phép chủ động xây lại vách kín”**, ghi chú **“Không có”**.

- **Thao tác riêng sau khi tháo cửa:** Khi Player chủ động tháo một cửa chính hợp lệ (§96), **item cửa đi về Inventory** (tràn sức chứa thì rơi xuống đất), còn **lối đi vẫn mở** đúng quy tắc §97. TỪ TRẠNG THÁI LỐI ĐI TRỐNG đó, Player được **chủ động dùng thao tác chỉnh sửa/thay mô-đun vách tại vị trí hợp lệ để XÂY LẠI VÁCH KÍN**, đóng lối đi và khiến vị trí ấy không còn là một khoảng mở đi xuyên qua được. Việc tháo cửa **KHÔNG tự dựng vách kín**; chỉ có tác động khi Player thực hiện thao tác bịt lối riêng sau đó. Không coi việc chọn Q98 là đồng ý cho hệ thống tự động lấp mọi lỗ cửa trên bản đồ.
- **Giữ nguyên item cửa đã thu hồi:** Vách kín mới **không tự lấy cửa đã tháo ra khỏi túi**, không biến item cửa thành nguyên liệu để xây vách hoặc tự gắn lại cửa. Cửa thu hồi vẫn có thể được lắp lên **vách ngoài hợp lệ** trong một thao tác khác chỉ bằng item cửa, không thu thêm gỗ/đá/kim loại (§95). Nếu việc bịt lối không hợp lệ thì không thay mô-đun vách và không trừ vật tư/item cửa, theo nguyên tắc không thực hiện thao tác thất bại.
- **Kiểm tra vị trí và cửa chính:** Chỉ được thay một **vị trí lối đi trống trên vách ngoài còn hợp lệ**, tuân thủ luật vách ngoài/vách chung (vách chung giữa hai HouseCell liên thông phải được ẩn theo §23). Lối đi trống **không** được đếm là cửa chính hợp lệ (§97); ngay khi tháo cửa chính trước đó đã bắt buộc còn ít nhất một cửa chính khác ngoài hợp lệ **trong cùng cụm HouseCell** (§96), nên việc bịt lối trống không tự làm mất cửa chính hợp lệ. Không sửa luật tối thiểu một cửa chính (§24), giữ nhiều cửa ngoài hợp lệ khi có (§90), không tạo chọn nhà A/B (§86).
- **Không nhầm với việc tự xử lý cửa lúc nối các cụm:** Khi hai cụm HouseCell được nối và vách trở thành vách chung cần ẩn, tiếp tục áp dụng §§23,25,90,92–94; cửa không thể dời mà được bỏ theo điều kiện còn cửa khác sẽ thu về Inventory, quá sức chứa rơi đất, không popup/toast riêng (§93). Không áp dụng lựa chọn Q98 để tự bịt vách chung giữa hai HouseCell hay tự dựng tường khi cửa bị dời.
- **Giữ cơ chế mái, địa hình và giá xây:** Player trong HouseCell thuộc cụm liên thông thì ẩn toàn bộ mái của cụm đó, ra ngoài hiện lại (§91); các cụm có thể xây tách rời nhưng nằm trên **MỘT lưới HouseCell XZ chung** (§88), nền đất game **một mặt phẳng, không dốc** (§89). Bậc chi phí xây HouseCell tính theo **TỔNG HouseCell đang tồn tại trên toàn bản đồ trước khi xây** (§87), Inspector toggle BẬT tăng giá bậc dùng tham số mặc định **5 ô/bậc**, mức tăng mặc định **10% lũy tiến**, recipe bậc 1 mặc định **8 gỗ + 4 đá + 2 kim loại**; TẮT tăng giá vẫn phải trả recipe bậc 1 chứ không miễn phí. Các số cân bằng chỉ là giá trị mặc định chỉnh được trong Unity Inspector (§77), không hỏi lại. Thanh toán xây HouseCell làm tròn gần nhất x,5 về chẵn, hoàn tháo HouseCell mặc định 50% floor theo nguyên liệu thực trả; không tự thay các công thức do Q98. Điều khiển mỗi click tối đa 1 HouseCell, giữ chuột không tự xây, thiếu vật liệu vẫn giữ mode, đủ rồi phải click mới, preview vị trí sai đổi màu + lý do, hai nhóm lỗi hiện đồng thời khi cần, xây thành công mới text chi phí thực trừ, Esc thoát mode và đóng bảng (§§78–85).
- **[ĐÃ TRẢ LỜI — §§99–100]** Thao tác **CHỦ ĐỘNG xây lại vách kín ở lối đi trống PHẢI TỐN NGUYÊN LIỆU**, nhưng **Player phải CHẾ TẠO ITEM VÁCH KÍN trước** rồi **dùng item từ Inventory để lắp vào lối trống**; không thu nguyên liệu thô thêm ở lúc lắp. **[CHƯA CHỐT]** Loại/số lượng nguyên liệu và recipe chế tạo; UI chế tạo/chọn/preview sửa vách; phạm vi các vị trí khác item vách có thể dùng (§101). Không tự ấn định con số hay xem sửa vách là xây thêm HouseCell: không tăng số đếm toàn bản đồ.

**[ĐÃ TRẢ LỜI — §99]** Khi Player chủ động sửa lối trống thành vách kín (§98), **CẦN TIÊU HAO NGUYÊN LIỆU XÂY VÁCH**; không miễn phí. Chưa chốt recipe hoặc cách thanh toán. Câu hỏi mới §100 về **trả nguyên liệu trực tiếp hay chế tạo item vách kín trước**.

**Trạng thái:** HouseCell vẫn là **ý tưởng GDD CHƯA DUYỆT V1, CHƯA triển khai/test Unity**. Chỉ cập nhật GDD và Project Context trên nhánh `ai-context`; không sửa main, code gameplay, scripts, prefabs, assets hoặc roadmap.


## 99. Bịt lối đi trống bằng vách kín phải tiêu hao nguyên liệu xây vách (31/10/2026)

**[LỰA CHỌN NGƯỜI DÙNG ĐÃ XÁC NHẬN TRONG Ý TƯỞNG HOUSECELL ĐANG CÂN NHẮC]** User chọn **“Tốn nguyên liệu xây vách”**, ghi chú **“Không có”** cho Q99.

- **Chi phí có thật, không mặc định miễn phí:** Sau khi Player chủ động tháo cửa chính (§96), cửa trở lại Inventory (túi đầy thì rơi đất) và lối đi trống được giữ nguyên (§97). Player được **chủ động sử dụng thao tác sửa vách RIÊNG để bịt lối này thành vách kín** (§98). **Thao tác xây lại vách kín PHẢI TIÊU HAO NGUYÊN LIỆU XÂY VÁCH**, không chỉ hoán đổi mô-đun miễn phí. **Loại và số lượng nguyên liệu chưa được người dùng quyết định**, không tự lấy recipe của HouseCell làm recipe cho vách, không tự mặc định nguyên liệu chỉ là gỗ hoặc các nguyên liệu khác. Mọi con số cân bằng sau khi được chọn vẫn là **mặc định có thể chỉnh trong Inspector (§77)**.
- **Chỉ thanh toán khi thao tác hợp lệ:** Cần kiểm tra vị trí vách ngoài hợp lệ (không dựng vách chung giữa các HouseCell vốn phải ẩn theo §23), điều kiện thao tác và đủ nguyên liệu trước khi hoàn tất; nếu thiếu nguyên liệu hoặc vị trí không hợp lệ thì **không dựng vách kín, không tiêu hao tài nguyên**. UI phản hồi cụ thể của chế độ sửa vách chưa quyết định; không tự áp cơ chế preview của xây HouseCell lên mọi thao tác vách.
- **Không thu hoặc xóa item cửa do bịt vách:** Item cửa Player đã thu hồi vẫn thuộc Inventory sau khi dựng vách kín, trừ khi được dùng trong một **thao tác lắp cửa riêng** trên vách ngoài hợp lệ. §95 quy định lắp lại cửa bằng item cửa **KHÔNG phải tốn thêm vật liệu**, nhưng đây là cơ chế khác với xây lại **VÁCH KÍN PHẢI TỐN VẬT LIỆU**. Thao tác dựng vách không làm tăng số HouseCell, không tạo hoàn nguyên liệu đã xây HouseCell, không cộng chi phí vào lịch sử số ô hay số bậc giá.
- **Bảo toàn hệ thống HouseCell:** Giữ ít nhất một cửa chính hợp lệ trên vách ngoài **cùng cụm HouseCell** sau khi tháo cửa (§§24,96); khoảng mở không có cánh cửa không được tính là cửa chính (§97). Giữ cửa còn hợp lệ khi nối cụm (§90); nếu một cửa không thể dời được lúc nối thì chỉ thu hồi về Inventory khi còn ít nhất một cửa khác hợp lệ (§§92–94), không popup/toast riêng (§93). Mặt đất gameplay một mặt phẳng (§89); các cụm HouseCell có thể tách rời nhưng đều snap **MỘT lưới XZ HouseCell chung** (§88); không UI chọn nhà A/B (§86). Khi Player ở bất kỳ HouseCell nào của cụm liên thông, ẩn TOÀN BỘ mái cụm đó, ra ngoài mái hiện lại (§91).
- **Giữ giá HouseCell và UX xây HouseCell độc lập:** Xây một HouseCell mới vẫn thanh toán dựa trên **tổng HouseCell đang tồn tại trên TOÀN BẢN ĐỒ trước click**, có Inspector toggle BẬT/TẮT tăng phí theo bậc (§87). Khi BẬT: mặc định bậc 1 recipe 8 gỗ/4 đá/2 kim loại, mỗi 5 HouseCell đổi bậc và tăng 10% lũy tiến; khi TẮT: vẫn trả recipe bậc 1, không xây miễn phí. Tất cả số cân bằng chỉ là mặc định chỉnh Inspector (§77); giá HouseCell làm tròn gần nhất chỉ lúc thanh toán, x,5 về số nguyên chẵn; hoàn tháo HouseCell mặc định 50% floor theo từng vật liệu thực trả. Chọn HouseCell một lần, mỗi click chủ động xây tối đa một ô, giữ chuột không auto-build; thiếu vật liệu vẫn ở mode và báo thiếu, khi đủ phải click mới; preview sai vị trí đổi màu + lý do; hai lỗi vị trí/thiếu hiện đồng thời khi có; floating text nguyên liệu thực trừ chỉ khi xây thành công; Esc thoát mode và đóng bảng (§§78–85).
- **[ĐÃ TRẢ LỜI — §100]** Player **CHẾ TẠO ITEM VÁCH KÍN TRƯỚC** bằng nguyên liệu xây vách, rồi dùng item đã chế tạo trong túi để lắp vào lối trống; không thu vật liệu thô trực tiếp lúc lắp và không trừ phí chế tạo lần thứ hai. **[CHƯA CHỐT]** Recipe/số lượng nguyên liệu cho chế tạo và UI chế tạo/chọn/preview sửa vách; phạm vi dùng item vách ở vị trí khác (§101).

**[ĐÃ TRẢ LỜI — §100]** Player phải **chế tạo item vách kín trước** bằng nguyên liệu, rồi **dùng item để lắp vào lối cửa trống**; không trừ nguyên liệu thô trực tiếp tại thao tác lắp. Câu tiếp theo §101 làm rõ **item vách này chỉ dùng cho lối cửa trống hay còn dùng được cho vị trí vách ngoài hợp lệ khác**; chưa chốt phạm vi.

**Trạng thái:** HouseCell vẫn là **ý tưởng đang cân nhắc, CHƯA DUYỆT V1, CHƯA triển khai/kiểm thử Unity**. Chỉ cập nhật GDD + Project Context trên nhánh `ai-context`; không sửa `main`, gameplay code, scripts, prefabs, assets hoặc roadmap.


## 100. Chế tạo item vách kín trước rồi dùng item để bịt lối cửa trống (31/10/2026)

**[LỰA CHỌN NGƯỜI DÙNG ĐÃ XÁC NHẬN TRONG Ý TƯỞNG HOUSECELL ĐANG CÂN NHẮC]** User chọn **“Chế tạo item vách trước”**, ghi chú **“Không có”**.

- **Vật liệu được tiêu hao tại công đoạn chế tạo:** Để bịt **lối đi trống** tại vách ngoài HouseCell, Player phải có **item vách kín đã chế tạo trước**. Vật liệu xây vách được dùng để **CHẾ TẠO item vách kín**, sau đó Player **dùng item đã tạo từ Inventory** lắp vào **lối đi trống hợp lệ**. Đây là cách thanh toán đã chọn cho yêu cầu **TỐN NGUYÊN LIỆU** (§99), không phải trực tiếp trừ gỗ/đá/kim loại ở click lắp vách. Nếu Player không có item vách thì không được tự sinh vách miễn phí. **Chưa chốt recipe, nguyên liệu loại nào/số lượng bao nhiêu, vị trí hoặc UI chế tạo**; không tự lấy chi phí nguyên HouseCell làm giá vách.
- **Lắp thành công chỉ sử dụng item vách:** Nếu vị trí là **lối cửa trống trên cạnh biên ngoài hợp lệ** và Player có item vách kín, thao tác lắp thành công **đặt vách kín để chặn lối và tiêu thụ item vách tương ứng**. **Không thu thêm nguyên liệu thô lần thứ hai khi lắp** vì chi phí nguyên liệu đã nằm ở bước chế tạo. Khi item không có hoặc vị trí không hợp lệ, **không đặt vách, không mất item**, không thay đổi số HouseCell đang tồn tại. Không áp dụng chế tạo item vách cho mọi thao tác thay vách khác khi chưa được chọn.
- **Tách biệt với cửa đã tháo và vách chung:** Khi Player **chủ động tháo một cửa chính** được phép (§96), **cánh cửa trở thành item trong Inventory**, nếu túi đầy thì rơi đất; **lối đi vẫn TRỐNG ngay lúc tháo** (§97). Chỉ khi Player chủ động chọn sửa vách trong thao tác khác (§98) mới được bịt khoảng mở. Việc chế tạo/lắp item vách **không tự lấy hoặc xóa item cửa đã thu hồi**. Lắp lại item cửa đã có trên một vách ngoài hợp lệ **chỉ dùng item cửa, không tốn nguyên liệu bổ sung** (§95). Lối cửa trống không tính là cửa chính hợp lệ; chỉ tháo cửa khi còn cửa chính hợp lệ khác trong **cùng cụm liên thông** (§§24,96). Không xây vách ở vách chung nội bộ vốn phải ẩn khi nối HouseCell (§23); không mặc định thay vách kín cho quy tắc tự dời/thu hồi cửa khi nối (§§25,90,92–94), không popup/toast riêng cho cửa bị bỏ lúc nối (§93).
- **Không đồng nhất item vách với một HouseCell:** Chế tạo hay đặt một item vách kín **KHÔNG tạo/tháo một ô HouseCell**, không thay đổi lưới hoặc bậc đếm HouseCell đang tồn tại. Bậc chi phí **XÂY HOUSECELL MỚI** vẫn theo **tổng số HouseCell đang tồn tại trên toàn bản đồ trước lần xây** (§87), có công tắc Inspector bật/tắt tăng giá: BẬT với tham số mặc định **5 ô/bậc** và **+10% lũy tiến**, TẮT vẫn trả recipe bậc 1 mặc định **8 gỗ + 4 đá + 2 kim loại**, không miễn phí. **Mọi số cân bằng là giá trị MẶC ĐỊNH chỉnh được trong Unity Inspector (§77)**, không hỏi lại. Giá xây HouseCell làm tròn gần nhất tại thanh toán với x,5 về số nguyên chẵn; hoàn tháo HouseCell mặc định 50% floor theo nguyên liệu thực trả. Không tự áp các cách tính giá này thành recipe chưa chốt của item vách.
- **Giữ quy tắc mái, bản đồ và UX:** Cụm HouseCell có thể xây tách rời trên **MỘT lưới XZ chung**, map chỉ có **một mặt đất phẳng** (§§88–89), không chọn nhà A/B (§86). Player đứng trong bất kỳ ô HouseCell thuộc cùng cụm liên thông hiện tại thì **ẩn toàn bộ mái của cụm đó**, ra ngoài thì hiện lại (§91). Khi xây HouseCell, một click chỉ xây tối đa 1 ô, giữ chuột không auto-build; thiếu vật liệu giữ mode và báo thiếu, đủ lại phải click mới; vị trí preview không hợp lệ đổi màu và có lý do, lỗi vị trí cùng thiếu vật liệu hiện cả hai, text nổi vật liệu thực trừ chỉ sau xây thành công, Esc thoát mode và đóng bảng (§§78–85). UX chế tạo item vách và vị trí lưu sản phẩm khi túi đầy chưa được chọn ở §100; không tự phát minh thao tác chế tạo mới.
- **[ĐÃ LÀM RÕ — §101]** Người dùng giải thích mỗi HouseCell có **4 slot cạnh, mỗi vách hoặc vách có cửa là 1 prefab hoàn chỉnh**, và **CHỈ GẮN VÁCH Ở CẠNH NGOÀI CỤM NHÀ, KHÔNG LÀM VÁCH NGĂN BÊN TRONG**. Vách kín chế tạo được lắp vào **slot biên ngoài hợp lệ đang trống**, không tồn tại hai loại lỗ A/B độc lập; câu hỏi A/B của AI đã bị hủy. Số lượng/loại vật liệu recipe, UI/địa điểm chế tạo và xử lý túi đầy vẫn chưa chốt.

**[Q101 — GHI NHẬN LỊCH SỬ VÀ ĐƯỢC NGƯỜI DÙNG ĐÍNH CHÍNH Ở §101]** Người dùng ban đầu chọn “Khác / Ý tưởng riêng” với ghi chú “tôi chưa rõ câu hỏi”. Sau khi AI tiếp tục đưa ví dụ A/B không phù hợp, người dùng đã làm rõ quy tắc thật: **mỗi HouseCell có 4 vị trí prefab vách, prefab cửa bao gồm cả cửa và vách, tháo ra slot trống hoàn toàn; chỉ lắp vách trên các cạnh biên ngoài, tuyệt đối không làm vách ngăn trong nhà**. Các giả định về “lỗ trống A/B bên ngoài tường” bị loại bỏ. Xem §101 mới và §23; không hỏi lại Q101 theo A/B.

**Trạng thái:** HouseCell vẫn **CHƯA DUYỆT cho V1, CHƯA triển khai/kiểm thử Unity**. Chỉ sửa GDD + Project Context trên nhánh `ai-context`, không sửa `main`, gameplay, scripts, prefabs, assets hay roadmap.


## 101. Đính chính mô hình 4 vị trí prefab vách và chỉ lắp vách ở biên ngoài HouseCell (31/10/2026)

**[NGƯỜI DÙNG ĐÃ LÀM RÕ TRỰC TIẾP — THAY THẾ HOÀN TOÀN CÂU HỎI A/B KHÔNG ĐÚNG]** Sau khi AI hỏi sai về “khoảng trống hợp lệ khác ở ngoài tường”, người dùng nói rõ: **“1 ô có 4 vách thì 4 vách đó mỗi vách là 1 prefab tính cả cửa và vách nếu đó là cửa khi tháo ra thì vách đó trống. ... vách chỉ gắn trong nhà thoi và chỉ có thể dùng cho các vách ngoài cùng ngôi nhà không thể chia vách trông nhà”**. Đây là chỉnh sửa quy tắc cấu trúc, không phải lựa chọn A hoặc B; **KHÔNG hỏi lại giả định A/B**.

- **4 vị trí vách trên mỗi HouseCell:** Mỗi ô HouseCell trên **lưới XZ** có **4 vị trí cạnh**. Một vị trí cạnh có thể được quản lý bằng **một prefab vách/mô-đun vách hoàn chỉnh**: vách kín, vách có cửa chính, hoặc biến thể vách có cửa sổ đã được ghi nhận trong §24. **Vách có cửa chính LÀ MỘT PREFAB BAO GỒM CẢ VÁCH VÀ CỬA**, không phải một lá cửa tách khỏi vách cố định. Không suy ra số lượng vách thực tế phải hiện đủ bốn khi ô có hàng xóm; cạnh chung giữa các HouseCell phải ẩn vách (§23).
- **Chỉ đặt prefab ở biên ngoài cụm nhà:** Player **chỉ được đặt/thay mô-đun vách tại các vị trí cạnh HouseCell nằm trên BIÊN NGOÀI hợp lệ của cụm HouseCell liên thông**, kể cả khi cụm được tạo từ các ô ban đầu hoặc mở rộng bằng ô mới. **KHÔNG được xây bất kỳ vách chia ngăn bên trong nhà**, không gắn vách ngăn trên cạnh chung đã ẩn giữa hai HouseCell, cũng không dùng item vách như vật thể tự do trên mặt đất ngoài HouseCell. Điều này không ngăn việc mỗi ô ban đầu có 4 slot cạnh để kiểm tra tiếp giáp.
- **Tháo prefab vách có cửa sẽ làm slot trống:** Khi Player chủ động tháo một prefab vách có **cửa chính** ở biên ngoài và các điều kiện bảo toàn cửa chính §96 đạt, **cả mô-đun prefab cửa-vách bị tháo khỏi slot**, được thu hồi thành item cửa-vách vào Inventory, phần không đủ chỗ thì rơi đất theo luật overflow đã chọn (§§94,96). **Slot cạnh đó trở thành TRỐNG HOÀN TOÀN**, không giữ một khung cửa/vách kín hoặc chỉ tháo lá cửa; đó chính là **lối đi trống** đã chọn ở §97. Slot rỗng không tính là cửa chính, không cho tháo prefab cửa chính cuối cùng trong cùng cụm. Không đổi định nghĩa indoor/outdoor hoặc số ô HouseCell.
- **Lắp prefab vách kín vào slot trống khi Player muốn:** Player có thể **chủ động lắp vách kín** ở một slot biên ngoài hợp lệ đang trống (§98). Vách kín **phải được chế tạo trước bằng nguyên liệu thành ITEM VÁCH KÍN (§§99–100)**; lắp thành công tiêu chính item prefab vách, không trừ nguyên liệu thô lần hai. Lắp không hợp lệ không tiêu item. Không dựng vách tự động khi tháo cửa, cũng không mất item cửa-vách đã thu hồi. Không đặt ra “khoảng trống hợp lệ ngoài tường” như một loại đối tượng độc lập; tất cả vị trí phải tương ứng cạnh/slot của HouseCell ở biên ngoài. Recipe item vách cụ thể, thao tác craft/preview và overflow khi chế tạo vẫn chưa chốt.
- **Các luật HouseCell đã xác nhận không thay:** Giữ nhiều cửa chính ngoài hợp lệ (§90), dời hoặc thu hồi khi nối cụm theo §§25,92–94 (không popup/toast riêng theo §93), không tháo cửa chính cuối cùng (§96), lắp lại item cửa-vách tiêu chính item không phí vật liệu bổ sung (§95), thu hồi vật dụng khác mất điểm gắn theo §48. Khi đứng trên bất kỳ ô HouseCell của cụm liên thông, ẩn **toàn bộ mái của cụm**; ra ngoài mái hiện (§91). Cho phép xây cụm tách rời nhưng mọi ô trên **MỘT lưới HouseCell XZ thống nhất** (§88), nền map **một mặt đất phẳng duy nhất** (§89), không có selector nhà A/B (§86). Giá HouseCell xây mới tính theo **TỔNG số HouseCell trên toàn bản đồ trước lần click**, Inspector toggle BẬT tăng giá (mốc mặc định 5 ô/bậc, +10% lũy tiến), TẮT vẫn trả recipe bậc 1 mặc định 8 gỗ/4 đá/2 kim loại (§87). **Mọi con số cân bằng là mặc định điều chỉnh được Inspector** (§77); không hỏi lặp. Chi phí xây làm tròn gần nhất đúng x,5 về chẵn lúc thanh toán, hoàn tháo HouseCell mặc định 50% floor. Mỗi click tối đa một HouseCell, giữ chuột không autobuild, thiếu vật liệu giữ mode, preview sai vị trí đổi màu + lý do, hai lỗi đồng thời thì hiện cả hai, trừ nguyên liệu thành công mới floating text, Esc thoát mode và đóng bảng (§§78–85).
- **[ĐÃ TRẢ LỜI — §§102–103]** Khi Player thay **prefab VÁCH KÍN trên slot biên ngoài** bằng **prefab VÁCH CÓ CỬA**, **prefab vách kín cũ được thu hồi thành item vách kín về Inventory**, túi đầy thì rơi đất (§102). **Các ĐỒ VẬT GẮN TRÊN VÁCH CŨ cũng TỰ THU HỒI riêng về Inventory**, tràn túi rơi đất, **không buộc tháo thủ công trước (§103)**. User ghi chú câu 103 đã bị hỏi lặp; coi đây là áp dụng nguyên tắc §§47–48 chứ KHÔNG một cơ chế mới, không hỏi lại.

**[ĐÃ TRẢ LỜI — §102]** Người dùng chọn **thu hồi PREFAB VÁCH KÍN CŨ thành item vách kín về Inventory**, nếu túi đầy thì rơi đất, khi đổi slot vách ngoài thành prefab vách có cửa. Điều này khác với thu hồi **vật dụng nhỏ gắn trên vách** (phần còn chưa chốt trong thao tác thay vách, sẽ hỏi §103).

**Trạng thái:** HouseCell vẫn là **ý tưởng CHƯA DUYỆT cho V1, CHƯA triển khai/kiểm thử Unity**. Chỉ cập nhật GDD và Project Context trên nhánh `ai-context`; không sửa `main`, gameplay code, scripts, prefabs, assets hoặc roadmap.


## 102. Thay prefab vách kín bằng prefab vách có cửa: thu hồi prefab vách kín cũ về túi (31/10/2026)

**[LỰA CHỌN NGƯỜI DÙNG ĐÃ XÁC NHẬN TRONG Ý TƯỞNG HOUSECELL ĐANG CÂN NHẮC]** Người dùng chọn **“Vách kín cũ về túi”**, ghi chú **“Không có”**.

- **Thu hồi ĐÚNG prefab vách kín cũ:** Khi Player chủ động đổi một **slot cạnh BIÊN NGOÀI HouseCell đang chứa một prefab VÁCH KÍN** thành **prefab VÁCH CÓ CỬA**, hệ thống **tháo prefab vách kín cũ khỏi slot và thu hồi nó thành item VÁCH KÍN vào Inventory Player**. Nếu Inventory không đủ chỗ, item vách kín cũ **rơi xuống đất để nhặt lại** theo quy tắc overflow đã xác nhận, không tự xóa item, cũng không chặn một thao tác thay vách hợp lệ chỉ do túi đầy. Sau thao tác thành công, slot chứa prefab **VÁCH+CỬA là một prefab hoàn chỉnh**, không còn prefab vách kín cũ cùng gắn tại đó. Không chuyển vật liệu thô từ item vách cũ thành refund hay thêm các vật phẩm khác khi chưa quyết định.
- **Đồng bộ thao tác thay vách có điều kiện:** Chỉ thực hiện thu hồi prefab cũ khi **thao tác đổi prefab hợp lệ và thành công**: đúng slot thuộc biên ngoài cụm HouseCell, prefab vách có cửa mới có sẵn/được cấp hợp lệ theo hệ thống item, và tuân các điều kiện cửa chính (§§24,90,95–96,101). Nếu thao tác thất bại vì vị trí hoặc thiếu prefab vách cửa mới, **giữ nguyên prefab vách kín cũ**, không tạo item cũ trong Inventory, không tiêu item cửa mới và không có thay đổi cạnh. **§95** chỉ cho phép dùng **item cửa-vách đã thu hồi** để lắp mà không tốn thêm nguyên liệu; không tự quyết định công thức tạo prefab vách cửa hoàn toàn mới.
- **[ĐÃ TRẢ LỜI — §103; không hỏi lặp]** Prefab vách kín cũ được thu hồi về túi theo §102. **Mọi đồ vật gắn trên prefab vách cũ** (đèn, tranh, đồ treo) cũng **tự thu hồi riêng vào Inventory, tràn sức chứa thì rơi đất**, không yêu cầu Player gỡ trước khi chủ động thay module vách. Đây là việc mở phạm vi áp dụng **quy tắc mất điểm gắn đã xác nhận §§47–48**, không được tiếp tục hỏi lại cách thu hồi. Không thu hồi gì nếu thay vách thất bại. Chi tiết ở §103.
- **Bảo toàn mô hình 4 slot và lưới:** Mỗi HouseCell có **4 vị trí/slot cạnh** trên MỘT lưới XZ. Một slot biên ngoài có **một prefab vách kín HOẶC một prefab vách có cửa/vách có cửa sổ HOẶC để trống** (§§23–24,101). **Vách cửa gồm cả VÁCH+CỬA trong MỘT prefab**, không có chuyện tháo lá cửa để lại tường/khung tự động. **CHỈ CÓ VÁCH Ở BIÊN NGOÀI CỤM HouseCell**, **KHÔNG xây vách chia phòng bên trong** hoặc trên cạnh chung giữa các HouseCell liên thông (§23). Nếu sau khi tháo cửa chính cuối cùng của cùng cụm sẽ không còn cửa hợp lệ thì thao tác tháo phải bị chặn; lối trống không được tính là cửa chính (§§24,96–97).
- **Không thay giá HouseCell và quy tắc đã duyệt trong ý tưởng:** Nếu Player tự tháo prefab vách có cửa chính hợp lệ, item prefab cửa-vách về túi (túi đầy rơi đất), slot trống, không tự tạo tường (§§96–97). Có thể chủ động bịt slot biên ngoài trống bằng item vách kín đã chế tạo trước với vật liệu; khi lắp tiêu item, không trừ vật liệu thô lần hai (§§98–100). Lắp item vách có cửa thu hồi chỉ dùng item, không thêm nguyên liệu (§95). Khi hai cụm nối nhau, giữ các cửa còn hợp lệ, thử dời cửa bị ảnh hưởng, chỉ khi không dời được và vẫn còn cửa chính khác mới thu hồi cửa-vách, không popup/toast riêng (§§25,90,92–94), vật trên vách chung mất điểm gắn theo §48. Khi Player đứng trong một HouseCell của cụm liên thông thì **ẩn toàn bộ mái của cụm**, ra ngoài hiện lại (§91); các cụm có thể tách rời nhưng nằm trên **MỘT lưới XZ HouseCell chung** (§88) của map **một nền phẳng** (§89), không chọn nhà A/B (§86). **Xây HouseCell** giá theo TỔNG ô toàn bản đồ trước click, toggle Inspector BẬT tăng giá theo bậc mặc định 5 ô/bậc và +10% lũy tiến, TẮT vẫn trả recipe bậc 1 mặc định 8 gỗ/4 đá/2 kim loại (§87). **Mọi số cân bằng là mặc định điều chỉnh được Inspector** (§77). Giá xây làm tròn gần nhất khi thanh toán x,5 về chẵn; hoàn tháo HouseCell mặc định 50% floor theo lượng thực trả; điều khiển xây 1 HouseCell/click, giữ chuột không autobuild, thiếu nguyên liệu giữ mode, lỗi vị trí và thiếu hiện đồng thời nếu có, floating text số nguyên liệu thực trừ chỉ sau thành công, Esc thoát mode và đóng bảng (§§78–85).

**[ĐÃ TRẢ LỜI — §103, QUY TẮC ĐÃ TỪNG ĐƯỢC HỎI]** Khi Player chủ động thay prefab vách kín bằng prefab có cửa, **đồ gắn trên vách cũ tự thu hồi về Inventory**, quá sức chứa rơi đất; **không cần Player tháo đồ thủ công trước**. Đây là mở phạm vi áp dụng quy tắc §§47–48; ghi nhận phản hồi không được hỏi lại. Câu tiếp theo chuyển sang cách thao tác **1 click thay trực tiếp hay 2 bước tháo rồi lắp** (§104).

**Trạng thái:** HouseCell vẫn là **ý tưởng GDD CHƯA DUYỆT cho V1, CHƯA triển khai/kiểm thử Unity**. Chỉ sửa hai file GDD và Project Context trên `ai-context`; không sửa `main`, gameplay, scripts, prefabs, assets, roadmap.


## 103. Tự thu hồi đồ đang gắn trên prefab vách cũ khi Player thay prefab vách ngoài — áp dụng quy tắc đã có (31/10/2026)

**[LỰA CHỌN USER ĐÃ XÁC NHẬN, CÓ NHẮC LÀ CÂU HỎI BỊ LẶP]** Người dùng chọn **“Tự thu hồi đồ gắn vách”** và ghi chú **“cái này m từng hỏi r mà”**. Công nhận đã hỏi lặp nguyên tắc thu hồi vật khi mất điểm gắn ở §§47–48; **Q103 là xác nhận áp dụng cùng nguyên tắc cho TRƯỜNG HỢP PLAYER CHỦ ĐỘNG THAY PREFAB VÁCH ngoài, không phải thiết kế cơ chế thu hồi mới**. Không hỏi lại trường hợp tương đương.

- **Thay prefab thành công:** Nếu Player thay **prefab VÁCH KÍN** đang có đồ gắn như **đèn, tranh, vật trang trí** bằng **prefab VÁCH CÓ CỬA (cả vách+cửa trong một prefab)** ở một **slot biên ngoài HouseCell hợp lệ**, **đồ gắn trên vách cũ tự được tách và thu hồi vào Inventory Player**; nếu không đủ sức chứa thì phần item dư **rơi xuống đất để nhặt lại**. Không bắt buộc Player gỡ đèn/tranh trước. Các vật không gắn với vách bị thay không bị thu hồi chỉ vì một prefab được thay.
- **Tách hai loại item:** **Prefab VÁCH KÍN CŨ cũng được thu hồi thành item vách kín riêng** theo §102 (túi đầy thì rơi đất), **không nuốt đồ trang trí vào item prefab vách** hay xóa mất vật gắn vách. Khi slot đã đổi sang prefab vách cửa mới, không để vật cũ treo lơ lửng không còn điểm gắn. Không phát sinh hoàn nguyên liệu HouseCell hoặc tăng số ô HouseCell.
- **Thao tác thất bại không gây ảnh hưởng:** Nếu thay prefab không hợp lệ hoặc không có item prefab vách có cửa để lắp, **không đổi prefab ở slot, không tự thu hồi đồ gắn, không tiêu item mới, không đưa item vách cũ về Inventory**. Túi đầy không phải lý do chặn một thao tác thay prefab hợp lệ khi những vật cần thu hồi có thể rơi đất nhặt lại theo luật overflow. UI thao tác thay prefab đang được hỏi riêng ở §104, không tự áp quy tắc 1-click hay 2-step chưa chốt.
- **Mọi quy tắc Nhà giữ nguyên:** Mỗi HouseCell có 4 slot cạnh trên MỘT lưới HouseCell XZ chung; **mỗi prefab vách có cửa bao gồm VÁCH+CỬA**, chỉ lắp prefab vách tại **BIÊN NGOÀI CỤM HOUSECELL**, không được tạo **vách ngăn bên trong nhà** hoặc lắp vách tại cạnh chung của 2 ô liên thông (§§23,101). Khi tháo thủ công vách cửa chính, phải còn ít nhất một cửa chính hợp lệ khác **trong cùng cụm**, thu hồi item vách-cửa, slot trống (§§96–97). Vách kín cần chế tạo thành item từ nguyên liệu trước rồi lắp (§§98–100); lắp lại cửa-vách dùng item đã thu hồi, không thêm phí nguyên liệu (§95). Khi nối cụm, ưu tiên giữ cửa ở biên ngoài (§90), dời cửa mất vách nếu hợp lệ (§25), nếu không thể dời chỉ thu hồi khi còn cửa hợp lệ khác (§§92–94), không popup/toast riêng (§93); đồ gắn vách chung ẩn do mở rộng tự thu theo §48. Mái của **TOÀN cụm HouseCell liên thông** ẩn khi Player đứng trên một HouseCell thuộc cụm, ra ngoài hiện lại (§91). Cụm nhà tách rời vẫn chung một lưới XZ (§88), map có một mặt đất phẳng (§89), không chọn nhà A/B (§86).
- **Chi phí và UX xây HouseCell không đổi:** Giá XÂY HOUSECELL theo **TỔNG HouseCell hiện có TOÀN MAP trước click**, có toggle Inspector BẬT tăng giá bậc theo mặc định mỗi 5 ô, +10% lũy tiến; TẮT tăng giá vẫn trả recipe bậc 1 mặc định 8 gỗ/4 đá/2 kim loại (§87), **mọi số cân bằng là giá trị mặc định chỉnh được Inspector** (§77), không hỏi lại. Xây HouseCell round nearest khi thanh toán, x,5 về số nguyên chẵn; hoàn tháo HouseCell mặc định 50% floor theo nguyên liệu thực trả. Mỗi click mới tối đa một HouseCell, giữ chuột không auto-build, thiếu vật liệu giữ mode, preview sai màu và có lý do, vừa thiếu vừa sai thì hiện cả hai lỗi, floating text nguyên liệu thực tế trừ chỉ sau khi xây thành công, Esc thoát mode và đóng bảng (§§78–85).

**[ĐÃ TRẢ LỜI — Q104, XEM §104]** Người dùng chọn **thay trực tiếp chỉ với 1 click**, không yêu cầu tháo vách kín trước; prefab cũ và mọi đồ gắn tiếp tục tự hồi theo §§102–103. Không hỏi lại Q104.

**Trạng thái:** HouseCell vẫn là **ý tưởng GDD CHƯA DUYỆT cho V1, CHƯA triển khai/kiểm thử Unity**. Chỉ cập nhật hai tệp GDD và Project Context trên nhánh `ai-context`, không sửa `main`, gameplay/scripts/prefabs/assets/roadmap.


## 104. Một click thay thẳng prefab vách kín thành prefab vách-cửa tại slot ngoài (31/10/2026)

**[NGƯỜI DÙNG ĐÃ CHỌN TRONG Ý TƯỞNG HOUSECELL CÒN CÂN NHẮC]** Người dùng trả lời Q104: **“Thay vách kín bằng vách có cửa trực tiếp bằng 1 click”** (không có ghi chú bổ sung). Đây là lựa chọn về UX thao tác thay prefab, **không phải phê duyệt xây nhà cho V1 hay xác nhận đã code/test trong Unity**.

- **Một click trực tiếp:** Khi Player đã có **item prefab vách-cửa hoàn chỉnh** trong Inventory, chọn prefab đó để thao tác và **click MỘT LẦN lên prefab VÁCH KÍN** đang chiếm một **slot cạnh biên ngoài hợp lệ của HouseCell**. Nếu các điều kiện được đáp ứng, hệ thống **thay ngay prefab vách kín bằng prefab vách-cửa tại cùng một slot**. **Không** bắt buộc tháo prefab vách kín thủ công rồi click thêm lần nữa. Prefab vách-cửa là **một prefab gồm cả vách và cửa**, không phải một lá cửa tách rời (§101).
- **Trao đổi item khi thành công:** Tiêu đúng **item vách-cửa** dùng để lắp; trả lại **item vách kín cũ** về Inventory (§102) và **tự thu hồi RIÊNG tất cả vật đang gắn trên vách kín** (§103, theo nguyên tắc §§47–48). Nếu Inventory đầy, các item cần trả vượt sức chứa **rơi xuống đất để nhặt**, không ngăn thao tác chỉ vì túi đầy. Sau thao tác, cùng slot chỉ chứa prefab vách-cửa mới; không sinh thêm HouseCell hoặc tính lại chi phí nguyên liệu xây HouseCell cho hành động đổi vách. Không tự thêm công thức chế tạo prefab cửa-vách chưa được xác nhận.
- **Không thành công thì không thay đổi:** Nếu slot không thuộc biên ngoài hợp lệ, thiếu item vách-cửa, hoặc vi phạm một luật hợp lệ khác, **giữ nguyên prefab vách kín và đồ gắn**, **không tiêu item vách-cửa**, **không thu hồi hoặc làm rơi item nào**. Không được dùng thao tác này đặt vách lên cạnh chung hai HouseCell hoặc tạo vách chia phòng (§§23,101).
- **Giữ các lựa chọn trước:** Tháo vách-cửa chính bằng thao tác riêng chỉ hợp lệ nếu cụm còn cửa chính khác (§96), thu hồi toàn bộ prefab và để slot trống (§97); vách kín được chế tạo thành item trước khi lắp vào slot ngoài trống, không trừ nguyên liệu lần hai (§§98–100); lắp lại prefab cửa-vách thu hồi tiêu item cửa-vách, không thêm nguyên liệu (§95). Các quy tắc nối cụm/cửa, mái và toàn lưới XZ, chi phí xây HouseCell, Inspector và phản hồi UX đã chốt ở §§25,77–101 tiếp tục giữ nguyên. **Không suy rộng mặc nhiên** một-click cho mọi cặp prefab khác ngoài trường hợp đã chọn ở đây.

**[ĐÃ TRẢ LỜI — Q105, XEM §105]** Nhà có sẵn trên bản đồ được dựng từ HouseCell ngay từ đầu, không cần chuyển đổi prefab nguyên khối khi Player bắt đầu sửa. Q106 về nguồn item prefab vách-cửa mới vẫn chưa trả lời.

**Trạng thái:** HouseCell vẫn **CHƯA DUYỆT V1; CHƯA triển khai hoặc test Unity**. Chỉ tài liệu GDD và Project Context trên nhánh `ai-context` được cập nhật; không sửa `main`, code, assets, prefab hay roadmap.


## 105. Nhà có sẵn trên bản đồ sử dụng các HouseCell ngay từ đầu (31/10/2026)

**[NGƯỜI DÙNG ĐÃ CHỌN TRONG Ý TƯỞNG HOUSECELL ĐANG CÂN NHẮC]** Với Q105, người dùng trả lời: **“Nhà có sẵn được dựng từ HouseCell ngay từ đầu”**; không có ghi chú bổ sung.

- **Thống nhất cấu trúc nhà sẵn có:** Mỗi căn nhà được người thiết kế đặt trước trên bản đồ được cấu thành từ **nhiều HouseCell như những căn nhà Player có thể tự xây**, thay vì là **một prefab nhà nguyên khối không có HouseCell rồi mới chuyển đổi khi Player sửa**. Người thiết kế có thể bố trí sẵn các ô thành một cụm theo luật HouseCell, nhưng **hình thức authoring (prefab nhóm HouseCell, Scene instance, công cụ Editor) chưa được chọn**; không suy ra hệ thống Unity nào đã được cài đặt.
- **Chỉnh sửa và mở rộng giống nhà Player:** Player được phép sửa/đổi mô-đun vách trên **slot biên ngoài**, thêm HouseCell, tháo HouseCell hoặc thay đổi cửa theo **cùng các quy tắc hợp lệ đã xác nhận** (đặc biệt §§23–25,39–48,61,86–101). **Không yêu cầu một bước chuyển đổi từ nhà nguyên khối sang HouseCell**, cũng không tự đặt điều kiện nhận quyền sở hữu/claim trước khi sửa vì §61 không chọn điều kiện đó. Cạnh chung giữa hai HouseCell không có vách ngăn; vách-cửa là một prefab gồm cả vách+cửa (§101). Thao tác thay prefab vách kín thành vách-cửa có sẵn trong Inventory **chỉ một click** theo §104; thu hồi riêng module và đồ gắn theo §§102–103.
- **Lưới và chi phí vẫn tuân thủ quyết định mới nhất:** Nhà có sẵn nằm trên **MỘT lưới HouseCell XZ chung** cùng những nhà Player tự xây, dù có nhiều cụm tách rời (§§86,88–89). **Chi phí tạo HouseCell MỚI** dựa trên **tổng số HouseCell toàn bản đồ trước khi xây**, không đếm riêng từng nhà (§87), và vẫn tuân theo toggle tăng giá, các giá trị mặc định thay đổi được Inspector (§77). Các HouseCell **tiền đặt chưa do Player chi vật liệu** khi bị tháo hợp lệ dùng **giá bậc 1 đang cấu hình trong Inspector** làm cơ sở tính hoàn vật liệu mặc định 50%, floor từng loại (§§49–53,74–75); không giả định có lịch sử thanh toán. HouseCell Player thực sự xây giữ cơ sở hoàn theo số nguyên liệu đã trả, không tính lại theo giá hiện tại. Tất cả kiểm tra nối cụm, cửa chính, tháo ô cuối, mái và đồ đặt cũng áp dụng bình thường cho nhà tiền đặt.
- **Không tự thêm ngoại lệ:** Chọn cách cấu tạo nhà sẵn có **không** quyết định số lượng/kiểu nhà hay thiết kế công trình đặc biệt, không tạo chế độ claim, không ấn định quy trình Editor tác giả và không tự phê duyệt HouseCell cho V1.

**[Q106 ĐÃ TRẢ LỜI — XEM §106]** Vách-cửa mới có thể vừa chế tạo bằng nguyên liệu vừa được nhặt/loot trong thế giới. Nguồn cụ thể, recipe và tỷ lệ loot chưa chốt. Sau Q106 người dùng hỏi còn bao nhiêu câu để hoàn thành GDD, nên ưu tiên chốt khung GDD cốt lõi trước các câu hỏi vi mô khác.

**Trạng thái:** Thiết kế HouseCell vẫn **TENTATIVE / CHƯA DUYỆT V1 / CHƯA triển khai hay thử trong Unity**. Chỉ sửa tài liệu GDD và Project Context trên nhánh `ai-context`; không sửa `main`, gameplay, prefabs, scripts, assets hoặc roadmap.


## 106. Item prefab vách-cửa mới được cả chế tạo và tìm thấy qua khám phá/loot (31/10/2026)

**[NGƯỜI DÙNG ĐÃ CHỌN TRONG Ý TƯỞNG HOUSECELL CHƯA DUYỆT V1]** Người dùng trả lời Q106: **“Item vách-cửa mới vừa có thể chế tạo vừa có thể tìm thấy trong thế giới.”** Người dùng đồng thời hỏi: **“Tôi muốn hỏi là hỏi bao nhiêu câu nữa mới hoàn thành GDD”**. Đây là một câu hỏi về tiến trình thiết kế, **không phải** lời đề nghị phát sinh thêm Q107 hay quyết định gameplay khác.

- **Hai nguồn item VÁCH+CỬA:** Player có thể **chế tạo** item prefab vách có cửa bằng nguồn nguyên liệu chưa định và cũng có thể **tìm thấy/nhặt được** item đó khi khám phá hoặc loot trong thế giới. Không ép Player chỉ theo một nguồn. Chưa chốt công thức, tỷ lệ, nguồn chứa loot, loại trạm chế tạo, thời gian craft hay giao diện nhận vật phẩm; các chi tiết này **có thể đưa vào backlog trước lúc triển khai**, không tự đặt mặc định.
- **Không thay đổi lắp và thu hồi:** Item prefab vách-cửa vốn đã có trong Inventory (dù được craft, loot hay thu hồi) có thể **lắp lại vào slot biên ngoài hợp lệ chỉ với chính item đó, không tính thêm nguyên liệu thô** (§95); khi thay vách kín đang có bằng vách-cửa chọn item và **click 1 lần** (§104), prefab vách kín cũ và toàn bộ vật dụng đang gắn tự thu hồi riêng vào Inventory, đầy thì dư rơi đất (§§102–103). Item **vách kín** trước khi lắp vẫn cần được chế tạo trước theo §100; Q106 không tự mở thêm nguồn loot cho nó.
- **Mọi HouseCell khác giữ nguyên:** Nhà sẵn có trên map là cụm HouseCell ngay từ đầu (§105), lưới XZ chung, chỉ lắp vách ở cạnh ngoài, không vách ngăn trong nhà, luật cửa chính/mái, giá xây theo tổng HouseCell toàn bản đồ và thông số cân bằng chỉnh Inspector, các ràng buộc hoàn vật liệu và preview trước đây không thay đổi.
- **Quan ngại về số câu hỏi và ưu tiên GDD:** Tài liệu đã có hơn 100 câu hỏi nhỏ về riêng HouseCell, nhưng **các nội dung tổng quan quan trọng cho GDD v1.0 vẫn còn thiếu** (§§1–15). Trả lời minh bạch: **không thể biết trước số câu chính xác**; AI có thể đặt mục tiêu làm rõ bằng **ước tính 10–15 câu hỏi lớn nữa** nếu mỗi câu gộp một quyết định cấp hệ thống và sử dụng các thông tin đã có. Đây là **ước lượng về quy trình, không phải quyết định thiết kế đã được người dùng phê duyệt**. Từ đây **ưu tiên hoàn thiện tầm nhìn/vòng chơi/mục tiêu/scope V1** trước; để công thức, cân bằng và ngoại lệ vụn sang backlog, không tiếp tục chuỗi HouseCell vô hạn. Không cần chốt mọi chi tiết trước khi GDD đạt mức đủ để triển khai.
- **Câu hỏi tiếp theo:** Chưa cần ép người dùng chọn ngay khi họ chỉ hỏi số câu. Khi người dùng muốn tiếp tục GDD, ưu tiên **mục tiêu cốt lõi và vòng lặp gameplay của toàn game**, rà soát quyết định đã có để tránh hỏi lại. Chỉ đặt một câu nhỏ có ý nghĩa cùng các phương án chọn nhanh/Khác/Chưa quyết định/ghi chú.

**Trạng thái:** HouseCell mới là ý tưởng đang cân nhắc, **CHƯA ĐƯỢC DUYỆT V1, CHƯA triển khai hoặc test Unity**. Chỉ cập nhật GDD và Project Context trên `ai-context`, không ghi `main`, gameplay, prefab, asset hoặc roadmap.


## 107. Sandbox tự do không kết thúc bắt buộc; XP từ Zimbo và thẻ nâng cấp (31/10/2026)

**[NGƯỜI DÙNG ĐÃ XÁC NHẬN Ý ĐỊNH GAME]** Người dùng chọn phương án **“Sinh tồn tự do (Sandbox), không có mục tiêu kết thúc bắt buộc”** và ghi chú **“có cơ chế nhận các tẻ nâng cấp như vamper survival nữa, có thể nhặt nhưng hiếm hoặc giết zimbo rơi kinh nghiệm và lên cấp nhận nâng cấp”**. Hiểu “tẻ” theo ngữ cảnh là **thẻ nâng cấp**, tham chiếu *Vampire Survivors* ở riêng cơ chế nâng cấp, **KHÔNG mặc định sao chép auto-attack, random card selection, session reset hoặc các cơ chế không được nói rõ**.

- **Thể loại/vòng chơi:** Zimbo.exe theo mô hình **sinh tồn Sandbox trên thế giới mở**. Người chơi **không bắt buộc đạt mục tiêu kết thúc** để thắng/xong game; tiếp tục sống sót, chiến đấu, khám phá và phát triển sức mạnh theo nhịp riêng. Không kết thúc bắt buộc **không phủ định** khả năng có nhiệm vụ phụ, bí mật, Blood Moon, cốt truyện tùy chọn hoặc sự kiện trong thế giới, những phần này chưa chốt.
- **XP từ tiêu diệt Zimbo:** Zimbo chết **rơi kinh nghiệm (XP)**; Player có thể tích lũy XP, **lên cấp** và **nhận nâng cấp/thẻ nâng cấp**. **[ĐÃ CHỐT SAU — XEM MỤC CUỐI GDD]** XP rơi thành vật, vào phạm vi hút thì bay dần về Player và **chỉ cộng khi chạm**. Phạm vi hút chỉnh trong Inspector và có thể tăng qua nâng cấp. Ngưỡng XP cụ thể chưa được chốt tại mục này.
- **Hai con đường nhận thẻ:** (1) **nhận nâng cấp/thẻ khi lên cấp** nhờ XP khi chiến đấu; (2) **có thể nhặt trực tiếp thẻ nâng cấp trong thế giới, nhưng hiếm**. “Hiếm” là tính chất tương đối, không phải một tỷ lệ số đã được chốt. Không giả định phần thưởng khi lên cấp ngẫu nhiên, số lá lựa chọn, tier thẻ, buff là vĩnh viễn, hay giới hạn số thẻ; chi tiết đó để backlog.
- **Không thay đổi những quyết định khác:** Giữ thế giới mở, Zimbo thường rải rác thay vì wave liên tục, ngoại lệ đông Zimbo vào Blood Moon (§18); Player chủ động ngắm/bắn bằng chuột, không biến combat thành tự động. Hệ thống HouseCell có thiết kế chi tiết §§20–106 nhưng **chưa được phê duyệt để triển khai V1**; câu 107 không tự duyệt Inventory/Crafting/Building cho V1.
- **[Q108 ĐÃ TRẢ LỜI — XEM §108]** Người dùng chọn **tùy độ khó có thiết lập hậu quả chết phù hợp**, không chọn một cách giữ/reset tiến trình chung. Các quy tắc chi tiết về hồi sinh, cấp, thẻ, Inventory, thế giới chưa được chốt. **Q109** hỏi cấu trúc lựa chọn độ khó, không quay lại ba phương án cũ như lựa chọn toàn game.
- **Trạng thái kỹ thuật:** Đây là quyết định **thiết kế GDD**, **chưa có xác nhận đã viết/test hệ thống XP-level-card trong Unity**. Mọi số cân bằng về XP, thẻ đều là Inspector-editable defaults nếu được triển khai (§77).

**Nhắc phạm vi:** Không có kết thúc bắt buộc không đồng nghĩa game không có thử thách/tử vong. Chỉ sửa GDD và Project Context trên `ai-context`; không chỉnh `main`, code, assets, prefabs hoặc roadmap.


## 108. Hậu quả Player chết phụ thuộc độ khó, không dùng một quy tắc cho mọi mức (31/10/2026)

**[NGƯỜI DÙNG XÁC NHẬN NGUYÊN TẮC THIẾT KẾ, CHƯA CHỌN CHI TIẾT TỪNG MỨC]** Q108 người dùng chọn **“Ý tưởng riêng”** và ghi chú **“tuỳ theo độ khó, mà sẽ có thiết lập phù hợp”**. Cần ưu tiên ghi chú này, không tự diễn giải là đã chọn A/B/C của câu hỏi cũ.

- **Quy tắc được chốt:** Hậu quả khi Player chết trong game Sandbox sẽ **được xác định dựa trên độ khó** và các thiết lập tương ứng; không có một quy tắc thống nhất bắt buộc cho mọi độ khó. Cơ chế quản lý khó có thể ảnh hưởng cách hồi sinh, XP/cấp/thẻ nâng cấp, thế giới/công trình và vật phẩm, **nhưng người dùng chưa nêu chính xác điều gì thay đổi ở độ khó nào**. Các mục vừa nêu là **phạm vi cần thiết kế**, không phải quy tắc đã duyệt.
- **Không suy diễn cụ thể:** **KHÔNG** mặc định mức Easy luôn giữ toàn bộ cấp/thẻ và thế giới; **KHÔNG** mặc định Hard xóa save hay bắt đầu toàn bộ lại từ đầu; **KHÔNG** định nghĩa mức Easy/Normal/Hard, Hardcore, permadeath, loot drop hay checkpoint khi chưa có lựa chọn. Chưa quyết định có thể thay độ khó giữa chừng hay không, thiết lập qua preset hay custom và phạm vi hiệu lực của mỗi lựa chọn.
- **Không mâu thuẫn định hướng trước:** §107 vẫn xác nhận **Sandbox không có kết thúc bắt buộc**, Zimbo rơi XP, lên cấp nhận nâng cấp và có thể nhặt thẻ hiếm trong thế giới. Thiết kế độ khó sẽ bổ sung luật cho các hệ thống này nếu người dùng lựa chọn, không tự phủ định chúng. HouseCell §§20–106 vẫn là ý tưởng đang cân nhắc, chưa phê duyệt V1.
- **[Q109 ĐÃ TRẢ LỜI — XEM §109]:** Player chọn một **mức độ khó định sẵn**, không tự tùy chỉnh các luật độ khó. Chưa xác định số lượng/tên preset và từng quy tắc. Câu hỏi tiếp theo chuyển sang phạm vi V1 (Q110), không hỏi tiếp các con số độ khó ngay.

**Trạng thái:** Chỉ ghi nhận GDD; chưa xác nhận Unity có hệ thống chọn độ khó hoặc hậu quả tử vong hoạt động. Chỉ sửa GDD + Context trên nhánh `ai-context`, không sửa `main`, gameplay, prefabs, assets, scripts hay roadmap.


## 109. Chọn độ khó theo các mức định sẵn — không tùy chỉnh luật tự do (31/10/2026)

**[NGƯỜI DÙNG ĐÃ XÁC NHẬN TRỰC TIẾP]** Câu 109 người dùng chọn: **“Chọn các mức độ khó có sẵn”**, không kèm ghi chú.

- **Cấu trúc hệ thống độ khó:** Trong game, Player **chọn từ các mức độ khó được thiết kế sẵn**, mỗi mức chứa các quy tắc/gameplay settings xác định do game cung cấp, **không cần và không có lựa chọn tự chỉnh từng luật độ khó theo ý muốn** dựa trên Q109. Quy tắc §108 vẫn giữ: **hậu quả khi chết phụ thuộc vào preset độ khó đã chọn**; không suy ra tất cả preset giống nhau hoặc tự cố định một hình phạt.
- **Phân biệt Player và developer:** Việc Player không có bảng tùy chỉnh luật độ khó **không** hủy bỏ nguyên tắc §77: các **con số cân bằng gameplay** khi triển khai là mặc định thử nghiệm, cần cấu hình được bởi developer trong Unity Inspector. Không đặt thêm UI player-facing chỉ vì Inspector có trường cấu hình.
- **Những điều còn mở:** **Số lượng và tên các mức độ khó**, từng mức tác động đến Zimbo/hồi sinh/XP/cấp/thẻ/Inventory/thế giới/công trình và khi nào có thể chọn hay thay độ khó **chưa được chốt**. Không mặc định Easy/Normal/Hard hoặc Hardcore/permadeath; không mặc định một preset làm mất toàn bộ thế giới. Có thể tiếp tục hoàn thiện sau khi scope V1 rõ, không kéo dài GDD bằng hàng chục con số.
- **Giữ thiết kế Sandbox:** Vẫn là thế giới mở sinh tồn tự do, **không có kết thúc bắt buộc** (§107), Zimbo rơi XP, lên cấp nhận nâng cấp/thẻ và có thẻ nhặt hiếm. HouseCell vẫn là ý tưởng chưa phê duyệt V1, chưa được triển khai hay thử trong Unity.

**[Q110 ĐÃ TRẢ LỜI — XEM §110]** V1 **chỉ chơi đơn**; multiplayer để phiên bản sau, **nhưng code V1 phải được tổ chức sẵn cho khả năng thêm multiplayer về sau mà không viết lại toàn bộ**. Không tự coi networking đã làm hoặc phải làm trong V1. Câu tiếp theo Q111 chọn scope HouseCell cho V1.

**Trạng thái:** GDD v0.97 vẫn ĐANG XÂY DỰNG, chưa duyệt GDD v1.0. Chỉ cập nhật GDD + Project Context trên `ai-context`; không sửa `main`, gameplay, scripts, prefabs, assets hoặc roadmap.


## 110. V1 chỉ chơi đơn, thiết kế code từ đầu để có thể bổ sung multiplayer sau (31/10/2026)

**[NGƯỜI DÙNG XÁC NHẬN TRỰC TIẾP — PHẠM VI V1 VÀ RÀNG BUỘC KIẾN TRÚC]** Người dùng chọn **“V1 chỉ chơi đơn, multiplayer phát triển ở phiên bản sau”** và ghi chú **“cần có hệ thống từ trước để khi làm chơi đơnthêm multiplayer vào không phải sửa lại toàn bộ”**. **Ghi chú tự do là yêu cầu QUAN TRỌNG, không được bỏ qua chỉ vì radio chọn ‘V1 chơi đơn’.**

- **Phạm vi phát hành:** V1 của Zimbo.exe hỗ trợ **Single-player**. Multiplayer / online co-op **là định hướng cho phiên bản SAU V1**, không phải tính năng cần chạy được/kiểm thử online trong V1. Không hiểu lựa chọn này thành “từ bỏ multiplayer”. Chưa quyết định số người/phòng, room code/public/password, matchmaking, topology, host/client/server, framework hoặc thời điểm cụ thể.
- **Ràng buộc kiến trúc ngay trong V1:** Khi thiết kế và bổ sung những script gameplay trong **Unity**, phải **chuẩn bị khả năng chuyển sang nhiều Player và đồng bộ game state về sau**, tránh phụ thuộc cứng vào một Player duy nhất hoặc trộn input/mô phỏng/trạng thái đến mức phải viết lại toàn bộ. Khuyến khích **phân chia input/intent khỏi xử lý gameplay, dữ liệu thực thể và logic thay đổi state có giao diện rõ**, để sau này có thể áp dụng kiểm soát quyền và đồng bộ. Đặc biệt cần xem xét trước các phần Player/weapon/damage/health, Zimbo/spawn, XP/level/cards, Inventory/item/loot, xây dựng và thay đổi HouseCell/world/save. Đây là **HƯỚNG THIẾT KẾ KIẾN TRÚC** theo yêu cầu tránh sửa lại toàn bộ, **KHÔNG** phải người dùng đã chọn patterns, interfaces, hệ network transport hay cơ chế authority cụ thể.
- **Không làm network thật ngay:** Không tự thêm Photon/Netcode/Mirror, lobby, socket, server, client, RPC, replication hoặc các component mạng vào code V1 chỉ dựa trên câu 110. Việc chuẩn bị kiến trúc **có thể giảm mức độ thay đổi** khi phát triển online, **không bảo đảm zero refactor** hay rằng multiplayer tự hoạt động sau này. Đánh giá tích hợp với code/prefab hiện hành trước khi viết hoặc chỉnh bất cứ file C# nào; **không đụng code chỉ vì người dùng đang đưa quyết định GDD**.
- **Bảo toàn định hướng đã chọn:** §107: Sandbox không có ending bắt buộc, Zimbo rơi XP, lên cấp nhận thẻ nâng cấp, thẻ tìm trong thế giới là hiếm. §§108–109: chết có hậu quả phụ thuộc preset độ khó; Player không tự tùy chỉnh luật độ khó. §§20–106: HouseCell từng chưa được chốt cho Game V1 tại thời điểm Q110; **[ĐÃ ĐƯỢC Q111 CHỐT SAU ĐÓ]** HouseCell thuộc Game V1, nhưng chưa viết/test Unity. §77: các con số cân bằng Inspector-editable khi triển khai. Chưa cần quyết định networking workflow phòng hoặc triển khai test mạng.
- **Phân biệt hai “V1”:** Chọn Single-player cho **bản game V1** không có nghĩa **GDD v1.0 đã hoàn chỉnh** hoặc feature đã được lập trình; GDD v0.98 còn phải giải quyết các scope V1 trọng tâm khác.

**[Q111 ĐÃ TRẢ LỜI — XEM §111]** Người dùng **duyệt đưa hệ thống HouseCell vào phạm vi Game V1**, không chọn trì hoãn hay chỉ duyệt một bản tối thiểu. Không tự đồng nhất scope được duyệt với tính năng đã triển khai/kiểm thử. Tiếp theo Q112 về phạm vi đói/khát trong sinh tồn V1.

**Trạng thái:** Chỉ cập nhật thiết kế và hồ sơ trên nhánh `ai-context` (GDD + Project Context); **không sửa `main`, gameplay, scripts, prefabs, assets hoặc roadmap**, không tuyên bố code có network readiness khi chưa xác minh.


## 111. ĐƯA HOUSECELL VÀO PHẠM VI GAME V1 (31/10/2026)

**[NGƯỜI DÙNG PHÊ DUYỆT PHẠM VI TÍNH NĂNG CHO GAME V1 — KHÁC VỚI TRẠNG THÁI TRIỂN KHAI]** Q111 người dùng trả lời: **“Đưa hệ thống HouseCell vào phạm vi V1”** (không có ghi chú bổ sung). Đây là **quyết định mới nhất, có hiệu lực ưu tiên cao hơn toàn bộ các lưu ý lịch sử “HouseCell chưa duyệt V1” ở §§20–110**. Từ nay không được tiếp tục mô tả HouseCell là một tính năng chưa được chọn có trong Game V1.

- **Phạm vi chính thức của GAME V1:** Có hệ thống **xây nhà HouseCell trên lưới XZ, thêm/mở rộng ô, tháo dỡ ô, xử lý prefab vách/cửa và mái ở biên ngoài, chỉnh sửa/thay vách và cửa, sử dụng item vách/cửa Inventory, chi phí xây/thu hồi, đồ vật liên quan, nhà tiền đặt cấu thành từ HouseCell và các luật hợp lệ liên quan** như thiết kế đã xác nhận ở §§20–106. Đây là yêu cầu scope phát triển tổng thể được chọn, **không chỉ duyệt một nguyên mẫu giới hạn HouseCell cơ bản** (vì user chọn A thay vì C). Đừng tự mở rộng sang các cơ chế chưa chốt/không liên quan, chẳng hạn xây nhiều tầng, phòng ngăn trong nhà, hay nhiều loại item ngoài các hệ đã được nói rõ.
- **Không biến quyết định thiết kế thành bằng chứng kỹ thuật:** HouseCell **CHƯA ĐƯỢC XÁC NHẬN ĐÃ TRIỂN KHAI, CHƯA CODE/COMPILE/TEST TRONG UNITY** trong dữ liệu hiện có. **V1 cần được xây và kiểm thử** theo các milestone kỹ thuật thích hợp; GDD v1.0 vẫn đang làm, Game V1 chưa hoàn thành. Không cộng % tiến độ hoặc sửa roadmap cho đến khi thực sự rà soát và được yêu cầu cập nhật.
- **Bảo toàn mọi quyết định đã có:** HouseCell và MapChunk là hai lưới/chức năng tách biệt (§§21–23). HouseCell dùng lưới XZ chung, cụm liên thông bốn cạnh nhưng có thể bắt đầu nhóm tách rời (§§86–89). Mỗi HouseCell có 4 slot cạnh; **chỉ gắn prefab vách trên BIÊN NGOÀI cụm** và không xây vách ngăn trong nhà; module vách-cửa là prefab chứa cả vách lẫn cửa (§101). Toàn bộ mái cụm ẩn khi Player ở trong (§91). Xây/tháo/đổi vách/cửa phải tuân theo luật cửa chính hợp lệ, nguyên liệu/thu hồi, thao tác 1-click khi được chỉ định, Inventory đầy thì phần tràn rơi đất, giá xây dựa trên tổng HouseCell toàn bản đồ và toggle Inspector (§§24–106). Nhà có sẵn trên map đã tạo bằng HouseCell ngay từ đầu (§105). Cấu kiện vách-cửa mới có thể chế tạo hoặc loot (§106). Các thông số cân bằng chỉnh được qua Unity Inspector (§77). Những chi tiết thật sự chưa được người dùng chọn **vẫn để [CHƯA CHỐT]**, không suy đoán.
- **Kiến trúc hướng tới multiplayer tương lai là bắt buộc đối với HouseCell:** Q110 đã chốt V1 Single-player, multiplayer sau V1, nhưng **thiết kế hệ thống và dữ liệu V1 để khi bổ sung mạng không phải viết lại toàn bộ**. Vì vậy dữ liệu HouseCell/biên vách/thay đổi công trình cần ranh giới logic rõ ràng cho lưu trạng thái và khả năng đồng bộ sau này; không tự bật thư viện network, server hay lobby trong Game V1 chỉ vì điều này.
- **Không kéo dài GDD bằng câu hỏi vi mô:** Đây là một quyết định về **scope** quan trọng, đủ để chuyển sang các mục còn mở như phạm vi sinh tồn, chu kỳ save/load, nội dung thế giới và thiết kế V1 tổng thể. Các recipe, độ hiếm item và trường hợp biên chưa chốt có thể quyết định khi triển khai hoặc làm backlog, không tự phong chúng là điều kiện để GDD đạt v1.0.

**[Q112 ĐÃ TRẢ LỜI — XEM §112]** Cả hai chỉ số **đói và khát BẮT BUỘC trong Game V1**. Không hỏi lại V1 có Hunger/Thirst hay không; chi tiết cân bằng để lúc triển khai. Câu hỏi tiếp theo Q113 chuyển qua lựa chọn NPC/nhiệm vụ tự chọn thuộc phạm vi Game V1.

**Trạng thái:** **HOUSECELL ĐÃ ĐƯỢC DUYỆT THUỘC PHẠM VI GAME V1**, nhưng **CHƯA XÁC NHẬN CÓ CODE/TEST UNITY**; GDD v0.99 chưa phải GDD v1.0 đã chốt. Chỉ sửa GDD + Project Context trên nhánh ai-context, không sửa main/gameplay/scripts/asset/prefab/roadmap.


## 112. Game V1 bắt buộc có cả hai chỉ số đói và khát (31/10/2026)

**[NGƯỜI DÙNG PHÊ DUYỆT PHẠM VI GAME V1]** Q112 người dùng chọn trực tiếp: **“V1 có cả chỉ số đói và khát bắt buộc”**, không kèm ghi chú. Đây là quyết định mới nhất thay thế mọi trạng thái “đang cân nhắc cơ chế ăn/uống” trước đó (§§8,18,19,111).

- **Hai nhu cầu sinh tồn bắt buộc:** Game V1 có **chỉ số ĐÓI (Hunger)** và **chỉ số KHÁT (Thirst)** riêng biệt. Player cần **quản lý nguồn thức ăn và nước uống** để duy trì tình trạng sinh tồn, thay vì coi đồ ăn/nước chỉ là đồ hồi HP hay các buff tự chọn. Không tự suy ra chúng đã hoạt động trong Unity chỉ vì asset UI Hunger sẵn có.
- **Thiết kế tiếp tục còn mở:** Tốc độ tụt Hunger/Thirst, trạng thái thấp/cạn, hậu quả và các điều kiện nguy hiểm, lượng bù từ mỗi item, nguồn thức ăn/nước, nấu/chế biến, HUD cụ thể, ảnh hưởng ngày đêm/thời tiết và tương tác preset độ khó đều **CHƯA CHỐT**. Không tự khẳng định chỉ số bằng không giết Player hoặc làm giảm HP theo cách nhất định trước khi user quyết. Các giá trị số cân bằng nếu triển khai phải có cấu hình Unity Inspector theo §77; không cần hỏi mọi số để hoàn thành khung GDD v1.0.
- **Hài hòa với thiết kế đã chọn:** Giữ **thế giới mở Sandbox không có ending bắt buộc** (§107), XP/thẻ nâng cấp, hậu quả Player chết theo preset độ khó (§§108–109), Game V1 chơi đơn nhưng thiết kế kiến trúc dễ mở rộng multiplayer sau (§110), và **hệ xây dựng HouseCell đã được duyệt thuộc V1** (§111). Logic Hunger/Thirst khi triển khai cũng cần tách state/đầu vào phù hợp định hướng dễ thêm multiplayer về sau; **không có yêu cầu triển khai networking thực trong V1**.
- **Phân biệt kế hoạch và hiện trạng:** Đây là phê duyệt **phạm vi tính năng của GAME V1**, **chưa xác nhận đã code, compile hay kiểm thử hệ thống đói/khát trong Unity**. Vẫn chưa phải **GDD v1.0** hoặc Game V1 đã hoàn tất.

**[Q113 ĐÃ TRẢ LỜI — XEM §113]** Game V1 **không có hệ thống nhiệm vụ**, tập trung Sandbox tự do. Q114 tiếp theo hỏi về việc giữ thế giới/công trình và tiến trình Player qua Save/Load, không hỏi lại quest.

**Trạng thái:** Game V1 có cả HouseCell (§111) và đói/khát (§112) trong phạm vi đã duyệt. **Các hệ thống này chưa được xác nhận triển khai/test Unity**, GDD v0.100 chưa phải v1.0. Chỉ cập nhật GDD + Context trên nhánh `ai-context`, không sửa `main`, code, prefab, assets hoặc roadmap.


## 113. V1 không có hệ thống nhiệm vụ, tập trung vào Sandbox sinh tồn tự do (31/10/2026)

**[NGƯỜI DÙNG ĐÃ PHÊ DUYỆT PHẠM VI GAME V1]** Người dùng chọn nguyên văn Q113: **“V1 không có hệ thống nhiệm vụ, tập trung Sandbox sinh tồn tự do”**, không bổ sung ghi chú. Quyết định này áp dụng trực tiếp cho **PHẠM VI GAME V1**, không bắt người dùng từ bỏ vĩnh viễn ý tưởng nhiệm vụ trong những phiên bản về sau.

- **Không có Quest System trong V1:** Không triển khai **hệ thống NPC giao nhiệm vụ** hoặc **hệ thống nhiệm vụ khám phá/ghi chú giao mục tiêu** như một phần bắt buộc/hiện diện của Game V1. Player chủ động đặt mục tiêu cho mình qua khám phá thế giới mở, sinh tồn, chiến đấu với Zimbo, thu thập XP để lên cấp và lấy thẻ nâng cấp, tìm loot/thẻ hiếm, và xây/dỡ/sửa nhà HouseCell. Không gắn gameplay với danh sách quest, quest log hoặc bước hoàn thành nhiệm vụ bắt buộc khi thiết kế scope V1.
- **Không suy diễn quá mức:** Q113 **không quyết định NPC có tồn tại dưới dạng nào hay không**; chỉ nói **không có hệ nhiệm vụ** trong V1. Không tự cấm các sự kiện Blood Moon, chu kỳ ngày/đêm/thời tiết, loot/khám phá hoặc những sự kiện thế giới tự nhiên không tổ chức dưới dạng quest. Chưa chốt cốt truyện/bí ẩn kể qua bối cảnh, nếu có, nhưng không tự biến chúng thành nhiệm vụ. Việc thêm nhiệm vụ ở bản sau vẫn có thể cân nhắc.
- **Phạm vi đã xác nhận khác giữ nguyên:** §107 **Sandbox không có kết thúc bắt buộc**, XP rơi khi Zimbo bị tiêu diệt, Player lên cấp nhận thẻ và có thể nhặt thẻ hiếm; §§108–109 **hậu quả chết tùy preset độ khó**; §110 **Game V1 chỉ chơi đơn nhưng kiến trúc dễ thêm multiplayer sau**; §111 **HouseCell thuộc V1**; §112 **Đói và khát là hai chỉ số sinh tồn bắt buộc trong V1**. Các hệ chưa có bằng chứng đã viết/test Unity vẫn phải được mô tả là phạm vi dự kiến triển khai.
- **Không tự động chỉnh roadmap và code:** Đây là quyết định **thiết kế và scope**, chưa phải thông báo Quest System đang tồn tại hay đã xóa khỏi code. Chỉ cập nhật GDD và Context đúng quyền trên nhánh `ai-context`.

**[Q114 ĐÃ TRẢ LỜI — XEM §114]** Người dùng đã xác nhận **nhiều thế giới save độc lập**, mỗi thế giới giữ cả trạng thái Player và thế giới/HouseCell khi thoát và tải lại; tạo thế giới mới là bắt đầu riêng từ đầu, không xóa thế giới cũ. **Q115** hỏi cơ chế autosave/manual save, không hỏi lại phạm vi dữ liệu được lưu.

**Trạng thái:** GDD **v0.101, vẫn CHƯA hoàn thành v1.0**. HouseCell và Hunger/Thirst đã được chọn thuộc Game V1 nhưng chưa xác nhận lập trình/kiểm thử Unity. Chỉ GDD + Project Context nhánh ai-context được cập nhật; `main`/gameplay/roadmap giữ nguyên.


## 114. Nhiều thế giới lưu độc lập; lưu cả Player và mọi thay đổi của từng thế giới (31/10/2026)

**[NGƯỜI DÙNG CHỐT HỆ THỐNG PERSISTENT MULTI-WORLD CHO GAME V1]** Q114 người dùng chọn **“Khi thoát và tải lại, giữ tiến trình Player cùng mọi thay đổi của thế giới và HouseCell”**. Ghi chú ưu tiên: **“lưu như 1 thế giới á người chơi có thể tạo nhiều thế giới chơi. các thiế giới tách biệt và chơi lại từ đầu khi chơi mới”**. Đây là thiết kế **mỗi thế giới = một tiến trình/save độc lập**, không phải chỉ lưu một nhân vật xuyên suốt các bản đồ.

- **Tạo nhiều thế giới:** Player có thể **tạo nhiều thế giới chơi khác nhau** (không chốt giới hạn số lượng, seed, trình tạo bản đồ hoặc tên thế giới). Mỗi thế giới là một đơn vị lưu/trạng thái tách biệt. Chọn thế giới đã tạo để **tiếp tục** đúng trạng thái đang có từ lần lưu trước.
- **Tách biệt và không mất thế giới cũ:** **Tạo thế giới MỚI sẽ khởi đầu từ đầu** cho chính thế giới mới đó: Player mới không mang sẵn XP/cấp/thẻ nâng cấp, Inventory/trang bị và các tiến triển/thay đổi của thế giới khác. **Thế giới cũ và tiến trình cũ vẫn có thể tải lại**, không tự reset hay ghi đè chỉ vì có thế giới mới. Không tự suy ra chung nhân vật, chung đồ hay chia sẻ cấp/thẻ xuyên thế giới.
- **Lưu đầy đủ tiến trình trong từng thế giới:** Phải lưu/khôi phục **trạng thái Player** (XP/cấp độ, thẻ nâng cấp, các vật phẩm/Inventory, trang bị và trạng thái sinh tồn phù hợp) cùng **thay đổi của thế giới** (cụm/cell HouseCell xây/tháo/chỉnh, vách/cửa/đồ gắn, các vật thể được đặt/thu hồi và thay đổi môi trường cần tồn tại sau reload). Thiết kế dữ liệu cần cho phép phân biệt **nội dung bản đồ nguyên thủy và các thay đổi do Player tương tác**, nhưng đây là **hệ quả kỹ thuật**, không phải một lựa chọn data-storage format đã được duyệt.
- **Phân biệt ranh giới SAVE với luật chết:** User đang nói đến **thoát game và mở lại/tải đúng thế giới**, KHÔNG chọn chết sẽ giữ mọi thứ; hậu quả khi Player chết vẫn tùy **preset độ khó** đã chốt ở §§108–109. Không mặc định respawn, permadeath hoặc game tự lưu ngay trước/sau chết.
- **Chưa chốt cách lưu:** Autosave, lưu thủ công, kết hợp, thời điểm/chu kỳ/trigger lưu, số phiên bản snapshot/backup, UI chọn thế giới, quyền xóa/đổi tên, lưu an toàn khi lỗi, seed/chunk generation và chính sách tạo/khởi động thế giới là các mục **[CHƯA CHỐT]** trừ khi đã có xác nhận rõ ở mục khác. **Q114 không đồng nghĩa đã chọn tự tạo thế giới ngẫu nhiên** hoặc cố định bản đồ. Các con số cân bằng sau này vẫn điều chỉnh qua Inspector (§77).
- **Kết nối định hướng kỹ thuật Q110:** Bản Game V1 **chỉ chơi đơn**, nhưng data/state persistence của mỗi thế giới phải có cấu trúc hợp lý để có thể tích hợp multiplayer về sau mà **không viết lại toàn bộ hệ thống**. Không yêu cầu hiện thực networking, cloud save hay đồng bộ nhiều máy trong V1 chỉ vì quyết định này.
- **Phạm vi/hiện trạng:** Đây là quyết định **thiết kế Game V1**, chưa chứng minh hệ Save/Load multi-world đã được viết, compile, test Unity. Giữ thế giới mở Sandbox không ending bắt buộc (§107), HouseCell Game V1 (§111), bắt buộc đói/khát (§112), V1 không quest (§113).

**[Q115 ĐÃ TRẢ LỜI — XEM §115]** Mỗi thế giới vừa tự động lưu, vừa cho phép Player lưu thủ công. Các thời điểm lưu và cách tác động tới hậu quả tử vong chưa chốt. Câu hỏi tiếp theo Q116 chuyển sang tone/cảm xúc V1.

**Trạng thái:** GDD v0.102 chưa phải GDD v1.0 hoàn tất. Chỉ sửa **GDD và Project Context nhánh ai-context**; không sửa `main`, Unity gameplay, prefabs, assets, roadmap.


## 115. Mỗi thế giới có cả tự động lưu và lưu thủ công (31/10/2026)

**[NGƯỜI DÙNG ĐÃ XÁC NHẬN — GAME V1 SAVE/LOAD UX]** Người dùng chọn **“Mỗi thế giới có cả tự động lưu và lưu thủ công”**, không thêm ghi chú. Đây là lựa chọn **kết hợp autosave + manual save** trên từng thế giới độc lập đã được xác nhận ở §114; không chọn “chỉ tự động” hoặc “chỉ thủ công”.

- **Auto-save:** Trong thế giới Player đang chơi, game có cơ chế **tự động lưu trạng thái tiến trình** mà không cần Player yêu cầu mỗi lần. **Chưa chốt** thời điểm lưu (theo chu kỳ, khi rời game, khi tải chunk, khi sự kiện quan trọng), mức độ gián đoạn gameplay, thuật toán xử lý lỗi hoặc tần suất. Không ngầm cho rằng sẽ tự lưu khi chết hoặc tức thời sau mọi thao tác.
- **Manual save:** Game đồng thời có chức năng để **Player chủ động lưu trạng thái thế giới mình đang chơi**. **Chưa chốt** nút/menu/hotkey, phạm vi thao tác tại vị trí nào, có phụ thuộc preset độ khó không, hoặc liệu đây có phải snapshot tách riêng với autosave.
- **Tính độc lập giữa các thế giới:** Mỗi thế giới sở hữu data/save của **chính nó**, bao gồm tiến trình Player, XP/level/thẻ, Inventory/trang bị, trạng thái Hunger/Thirst, HouseCell đã xây/sửa/tháo, các thay đổi bền vững trên map; không dùng việc lưu thế giới A để ghi đè thế giới B. Tạo thế giới mới vẫn bắt đầu riêng từ đầu và không xóa các thế giới cũ (§114).
- **Hậu quả khi Player chết không bị quyết định hộ:** §§108–109 cho biết xử lý chết **phụ thuộc các preset độ khó định sẵn**, còn chi tiết từng preset chưa chọn. Do đó **KHÔNG khẳng định** Player có thể load lại thủ công để tránh phạt chết, hoặc game bắt buộc vô hiệu manual save trong Hardcore. Các quy tắc này phải phối hợp với save khi được xác nhận riêng, không tự thiết lập.
- **Kiến trúc về sau:** §110 yêu cầu thiết kế gameplay/data để V1 chơi đơn và sau này có thể bổ sung multiplayer mà không viết lại toàn bộ. Hệ Save/Load của các thế giới độc lập cần tách state/data rõ ràng, nhưng người dùng chưa phê duyệt loại file, framework save, cloud save hay networking.
- **Trạng thái kỹ thuật:** Đây là **quyết định thiết kế**, không xác nhận hệ thống Auto-save/Manual Save đã được lập trình, compile hoặc kiểm thử trong Unity. Không sửa code/roadmap khi đang cập nhật GDD.

**[Q116 ĐÃ TRẢ LỜI — XEM §116]** Chọn **sinh tồn căng thẳng kết hợp chiến đấu hành động**, Blood Moon tăng độ nguy hiểm. Q117 chuyển sang phạm vi loại Zimbo/kẻ địch trong Game V1.

**Trạng thái:** GDD v0.103 tiếp tục xây dựng, CHƯA chốt v1.0. Chỉ sửa GDD + Project Context trên `ai-context`, không đụng main/gameplay/scripts/asset/roadmap.


## 116. Tone kết hợp sinh tồn căng thẳng và hành động; Blood Moon nguy hiểm hơn (31/10/2026)

**[NGƯỜI DÙNG CHỐT CẢM XÚC GAME V1]** User trả lời **“GDD câu 116: Kết hợp sinh tồn căng thẳng với chiến đấu hành động, Blood Moon tăng độ nguy hiểm”**, không có ghi chú bổ sung.

- **Bầu không khí chủ đạo:** Zimbo.exe là trải nghiệm **sinh tồn có áp lực, căng thẳng** nhưng cũng có **cảm giác chiến đấu hành động tích cực, hấp dẫn**, không phải lựa chọn độc quyền kinh dị căng thẳng hay lựa chọn chỉ arcade nhanh với việc sinh tồn đóng vai trò thứ yếu. Cân bằng nhịp khám phá, quản lý tài nguyên, đói/khát và xây nhà HouseCell với việc trực tiếp ngắm/bắn, đánh Zimbo để nhận XP, lên cấp và thẻ nâng cấp.
- **Blood Moon:** Sự kiện **làm tăng mức nguy hiểm rõ ràng**, là đỉnh điểm áp lực trong quá trình sinh tồn. Giữ thiết kế trước đây (§18): Zimbo thường **rải rác trong thế giới**, không biến toàn bộ gameplay thành các đợt wave liên tục; ngoại lệ là Blood Moon nguy hiểm/đông Zimbo hơn. **Chưa chọn** ngày/chu kỳ, thời lượng, công thức tăng khó, spawn density, hiệu ứng hình/nhạc, phần thưởng hoặc điều kiện bắt đầu/kết thúc; không tự chốt những điều này qua câu hỏi tone.
- **Tác động tới định hướng trải nghiệm:** UI/audio/visual/phản hồi gameplay nên hỗ trợ cả hai cảm giác: **sinh tồn có rủi ro** và **chiến đấu có phản hồi hấp dẫn**. Đây là **định hướng thiết kế**, không phải người dùng đã chọn nhạc nền, âm lượng/nhạc cụ, jumpscare, mức kinh dị cụ thể, hệ thống ánh sáng, thời tiết hoặc danh mục hiệu ứng.
- **Các hệ thống đã được quyết định vẫn giữ:** Sandbox thế giới mở không kết thúc bắt buộc, XP/thẻ nâng cấp và loot thẻ hiếm (§107); preset độ khó với hậu quả chết thay đổi theo preset (§§108–109); V1 Single-player, kiến trúc dễ mở multiplayer sau (§110); HouseCell đã duyệt vào V1 (§111); Hunger và Thirst bắt buộc V1 (§112); V1 không có nhiệm vụ (§113); nhiều save thế giới độc lập và có cả autosave/manual save (§§114–115). **Chưa có xác nhận hệ thống Blood Moon/hunger/HouseCell/Save đã được triển khai/test trong Unity**, không tuyên bố thêm.
- **Không tự quyết định phạm vi quái:** Việc các sprite Zimbo Big/Axe xuất hiện trong asset pack không chứng minh loại nào thuộc phạm vi Game V1. Chưa chốt có boss hay không và số lượng/hành vi từng biến thể.

**[Q117 ĐÃ TRẢ LỜI — XEM §117]** Game V1 cần nhiều biến thể Zimbo có hành vi chiến đấu khác nhau và chưa cần boss/miniboss; không tự ấn định các biến thể cụ thể. Q118 chuyển sang cấu trúc bản đồ V1.

**Trạng thái:** GDD v0.104 vẫn đang xây dựng, chưa xác nhận hoàn thành v1.0. Chỉ sửa GDD và Project Context trên nhánh `ai-context`; không đụng `main`, gameplay, assets, prefabs, roadmap.


## 117. Game V1 có nhiều biến thể Zimbo, mỗi loại có hành vi chiến đấu khác nhau; chưa cần Boss (31/10/2026)

**[NGƯỜI DÙNG XÁC NHẬN SCOPE KẺ ĐỊCH GAME V1]** User trả lời nguyên văn: **“GDD câu 117: V1 có nhiều biến thể Zimbo với hành vi chiến đấu khác nhau, chưa cần boss”** (không kèm ghi chú).

- **Nhiều kiểu đe dọa trong V1:** V1 **cần nhiều biến thể Zimbo với những hành vi/phong cách chiến đấu khác nhau**, không chỉ một loại ZimboSmall hoặc chỉ thay sprite/HP mà giữ hoàn toàn kiểu đánh giống nhau. Nhóm kẻ địch đa dạng tạo tình huống chiến đấu khác nhau cho Player giữa lúc sinh tồn, khám phá, dùng vũ khí và nhận XP (§107).
- **Boss/Miniboss:** Người dùng nói **“chưa cần boss”**: **KHÔNG yêu cầu có Boss/Miniboss trong Game V1**, không đưa chúng thành điều kiện phát hành V1 và có thể xem xét phiên bản sau. Không hiểu là cấm vĩnh viễn mọi kẻ địch đặc biệt hoặc đã thiết kế sẵn boss.
- **Các điều chưa quyết định:** **Chưa chốt số lượng, tên các biến thể, skill/AI cụ thể, tốc độ/sức mạnh, vị trí spawn, phân bổ giữa biome/chunk, vai trò trong Blood Moon, độ hiếm và hình thức nâng độ khó**. Có asset `Zombie_Big` và `Zombie_Axe` không đồng nghĩa tự quyết định phải dùng chúng, có đủ animation hoặc đã được triển khai trong Unity. Giữ phân biệt **[ASSET SẴN CÓ]**, **[THIẾT KẾ SCOPE]**, và **[CODE ĐÃ XÁC NHẬN]**.
- **Không thay đổi nhịp thế giới:** Zimbo thường rải rác trên thế giới thay vì xuất hiện liên tục theo làn sóng; **Blood Moon** nguy hiểm/đông hơn và là cao điểm căng thẳng (§§18,116). Không tự tạo luật spawn hay yêu cầu boss xuất hiện ở Blood Moon.
- **Tương thích kiến trúc V1/multiplayer sau:** Khi triển khai các biến thể, tách dữ liệu/AI/kỹ năng để tránh phá ZimboSmall đang hoạt động, có thể mở rộng sau V1 và phù hợp nguyên tắc Single-player V1 + chuẩn bị multiplayer (§110), nhưng **không chốt framework, code pattern hay networking cụ thể**.

**[Q118 ĐÃ TRẢ LỜI — XEM §118]** User chốt thế giới vô hạn bằng chunk prefab thiết kế thủ công xếp theo seed và stream theo vị trí Player. §114 vẫn độc lập per-world save; Q119 kế tiếp xác nhận scope chu kỳ ngày/đêm và thời tiết cho Game V1.

**Trạng thái:** GDD v0.105 tiếp tục xây dựng, **chưa hoàn thành v1.0**. Không có xác nhận các biến thể Zimbo mới đã được viết/test Unity; chỉ cập nhật GDD + Project Context nhánh `ai-context`, không sửa `main`, gameplay, prefabs, assets, roadmap.


## 118. Thế giới vô hạn dùng Chunk prefab thủ công, xếp theo seed, tải/dỡ theo Player (31/10/2026)

**[NGƯỜI DÙNG CHỐT TRỰC TIẾP CẤU TRÚC THẾ GIỚI GAME V1]** Q118 User chọn nguyên văn: **“Thế giới mở rộng vô hạn từ các Chunk prefab được thiết kế thủ công, sắp xếp theo seed và tải/dỡ theo vị trí Player”** (không có ghi chú thêm). Đây là **phê duyệt GDD** cho mô hình đã nhắc ở roadmap cũ, không phải suy luận từ việc có chunk/sample trong Unity.

- **Thế giới mở rộng vô hạn:** Thế giới có thể tiếp tục mở ra khi Player khám phá, tổ chức bằng **các ô/vùng Chunk** với dữ liệu bố cục được xác định từ **seed**. Không thay bằng bản đồ hữu hạn thủ công làm xong một lần.
- **Nội dung Chunk là prefab được thiết kế sẵn:** Mỗi Chunk là một **prefab nguyên khối do developer dựng thủ công**, với môi trường, cây cối/decor, vật cản và công trình/địa điểm đã được bố trí trong prefab thích hợp. **KHÔNG** dùng procedural tự rải từng vật thể trang trí, thay từng công trình hay tạo địa hình chi tiết thay cho nội dung được dựng trước. **Seed dùng cho lựa chọn/bố trí các Chunk prefab** — bản thân việc sắp xếp Chunk bằng thuật toán có thể phát sinh theo seed mà không mâu thuẫn với “Chunk thủ công”.
- **Streaming theo Player:** Game **tải các Chunk cần dùng và dỡ các Chunk không còn cần thiết dựa trên vị trí Player**. **Chưa quyết định** phạm vi/bán kính giữ chunk, quy tắc cache, loại loading bất đồng bộ, giới hạn số chunk, xử lý navmesh/pathfinding và các thuật toán performance chi tiết. Không tự coi hệ này đã chạy hoặc đã được test Unity.
- **Sắp xếp phải phù hợp với hệ nhiều thế giới lưu độc lập:** §114 chốt **có thể tạo nhiều World**, mỗi World có Player/world state riêng; §115 có Autosave+Manual Save. Khi quay lại đúng World, phải tái tạo **bố cục nền phù hợp với seed và quy tắc bố trí của World đó**, đồng thời khôi phục các thay đổi đã lưu (HouseCell xây/tháo/sửa, vật thể, loot/trạng thái map) — tránh coi unload chunk là được xóa vĩnh viễn tiến trình. Đây là hệ quả thiết kế cho Save/Load và Chunk streaming, **không phê duyệt cụ thể serialization/save format**. Không mặc định mọi World dùng cùng seed hay seed do Player nhập.
- **Quy tắc kề Chunk và Editor:** Hồ sơ kỹ thuật trước đây nêu ý tưởng cần **Unity Editor trực quan để chỉnh luật Chunk nào được kề Chunk nào**, và prefab chunk gồm decor nguyên khối. Q118 **xác nhận mô hình nền**, **không tự coi công cụ Editor, kích thước chunk, adjacency table hay NavMesh đã được viết hoặc kiểm thử**. Giữ yêu cầu đọc file Unity hiện tại trước khi viết code, không tạo editor trùng hoặc thay prefab đã hoạt động.
- **HouseCell khác Chunk:** §111 đã duyệt hệ nhà HouseCell cho V1; theo §§20–106, đây là **lưới riêng trên mặt phẳng XZ, không trùng/không phụ thuộc lưới Chunk**. Khi Player xây/đổi nhà, thay đổi là dữ liệu bền vững của World, phải được khôi phục khi chunk tải lại theo §§114–115. Không ép HouseCell được đặt chỉ theo biên Chunk.
- **Những điều còn mở:** Danh sách/biome Chunk, các địa điểm đặc biệt, ưu tiên trọng số prefab, luật kề, UI chọn/generate World và seed, số lượng World tối đa, xử lý biên tọa độ vô hạn, hệ ngày/đêm/thời tiết, tối ưu load/unload, giới hạn tài nguyên và dữ liệu save. Không tự chốt chúng như đã duyệt ở Q118.

**[Q119 ĐÃ TRẢ LỜI — XEM §119]** Game V1 có **cả chu kỳ ngày/đêm và thời tiết thay đổi**, chưa xác định chi tiết các trạng thái hay tác động. Q120 tiếp theo hỏi phạm vi biome/vùng môi trường của Game V1.

**Trạng thái:** GDD v0.106 tiếp tục xây dựng, **chưa hoàn thành v1.0**. Hệ infinite chunks/streaming chưa có xác nhận code/test Unity. Chỉ cập nhật GDD + Project Context trên nhánh `ai-context`, không sửa `main`, gameplay, prefabs, assets, roadmap.


## 119. Game V1 có cả chu kỳ ngày/đêm và thời tiết thay đổi (31/10/2026)

**[NGƯỜI DÙNG PHÊ DUYỆT HAI HỆ THỐNG MÔI TRƯỜNG CHO GAME V1]** Câu 119 người dùng trả lời: **“V1 có cả chu kỳ ngày đêm và thời tiết thay đổi”**, không kèm ghi chú. Đây là sự **xác nhận phạm vi chính thức**, bổ sung cho ý tưởng về thời gian và thời tiết từng được nói trong §18, và loại bỏ các phương án chỉ làm ngày/đêm hoặc để cả hai hệ thống sang sau V1.

- **Ngày/đêm:** Game V1 có **một chu kỳ thời gian ngày và đêm thay đổi trong thế giới**, không chỉ một bối cảnh ánh sáng cố định. **Chưa chốt** độ dài một ngày, các pha (bình minh/chiều/tối), giao diện giờ, ánh sáng, hoạt động của Zimbo hoặc Blood Moon theo chu kỳ.
- **Thời tiết:** Game V1 có **hệ thống thời tiết thay đổi**, tạo những trạng thái môi trường khác nhau theo thời gian. **Chưa chốt** danh sách thời tiết cụ thể (không mặc định phải có mưa, sương, bão...), thời điểm chuyển trạng thái, tần suất, quy luật vùng/biome, hiệu ứng nhìn/nghe và hệ quả gameplay.
- **Liên hệ HouseCell:** HouseCell (§§20–106,111) có quy tắc **trong nhà/ngoài trời, mái che**; mái ẩn là hiệu ứng quan sát, không xóa khả năng che thời tiết, sân trong không mái là ngoài trời. Có thể tích hợp việc phân biệt vùng che chắn với hệ thời tiết khi thiết kế kỹ thuật, nhưng **chưa được xác nhận** rằng mưa/nắng làm mất HP, bắt trú mưa, ảnh hưởng nhiệt độ, đói/khát hoặc gây penalty nào. Không tự tạo các cơ chế như vậy chỉ từ lựa chọn Q119.
- **Liên hệ thế giới vô hạn và lưu game:** §118 có **Chunk prefab thủ công sắp theo seed và load/unload theo Player**; chu kỳ ngày/đêm và trạng thái thời tiết phải hoạt động nhất quán khi đi qua Chunk, tránh mỗi Chunk có thời gian tùy tiện. §§114–115 lưu nhiều thế giới tách biệt có AutoSave + Manual Save; dữ liệu thời gian/thời tiết liên quan mỗi thế giới cần được **xem xét** trong thiết kế Save/Load, nhưng quy tắc chính xác khi load (giữ thời tiết ngay lúc save, tính thời gian offline, reset kiểu nào) vẫn **chưa chốt**. Không tự tuyên bố cloud sync/networking.
- **Liên hệ Blood Moon và hướng game:** §116 đã chọn Blood Moon làm sự kiện tăng nguy hiểm trong tone sinh tồn + hành động. Q119 **không tự quyết định Blood Moon xuất hiện sau bao nhiêu ngày, có đổi ánh sáng hay thời tiết, hay trùng với điều kiện khí tượng nào**. §112 có Hunger/Thirst bắt buộc; Q119 không tự chốt ảnh hưởng của thời tiết đến nhu cầu ăn/uống.
- **Trạng thái kỹ thuật:** Đây là quyết định **thiết kế thuộc phạm vi GAME V1**, không phải xác nhận hệ ngày/đêm hoặc thời tiết đã code, compile hay được kiểm thử trong Unity. Việc xây hệ có thể triển khai dần nhưng phải giữ thiết kế chung V1 và tiêu chí code mở cho multiplayer sau (§110). Không thay đổi code khi chỉ cập nhật GDD.

**[Q120 ĐÃ TRẢ LỜI — XEM §120]** Game V1 **tập trung một môi trường chính**; các Biome khác phát triển sau. Không tự coi người dùng đã chọn môi trường cụ thể hoặc chỉ một prefab. Q121 hỏi bản sắc môi trường chính cho V1.

**Trạng thái:** GDD **v0.107** vẫn đang xây dựng, chưa phải GDD v1.0; hệ ngày/đêm và thời tiết là **V1 SCOPE ĐÃ DUYỆT nhưng chưa xác nhận code/test Unity**. Chỉ cập nhật hai docs GDD + Context trên `ai-context`, không thay `main`, gameplay, prefab, assets hoặc roadmap.


## 120. Game V1 tập trung một môi trường chính; các Biome khác phát triển sau (31/10/2026)

**[NGƯỜI DÙNG CHỐT PHẠM VI NỘI DUNG MÔI TRƯỜNG GAME V1]** Câu 120 người dùng chọn nguyên văn **“Game V1 tập trung một môi trường chính, các Biome khác phát triển ở phiên bản sau”**, không có ghi chú bổ sung.

- **Phạm vi V1:** Chỉ **tập trung xây dựng và hoàn thiện một chủ đề/môi trường thế giới chính** đủ phong phú cho Sandbox sinh tồn, thay vì yêu cầu nhiều Biome đặc trưng khác nhau ngay V1. Đây là lựa chọn **C** của Q120, không phải A (nhiều Biome ngay V1) và không đồng nghĩa người dùng chọn B (không muốn chia Biome trong mọi phiên bản).
- **Dự định phiên bản sau:** **Các Biome khác được phát triển/bổ sung trong các phiên bản sau V1**. Việc sau V1 bổ sung các biome khác phù hợp với cấu trúc Chunk prefab modular và seed, nhưng chưa chốt số/tên/chủ đề vùng mới, lịch phát hành, mức ưu tiên hay thuật toán nối biome.
- **Một môi trường chính vẫn có đa dạng nội dung:** V1 có thể có **nhiều Chunk prefab thủ công, nhiều loại điểm khám phá/công trình/vật cản/decor** phù hợp môi trường chính đã chọn sau này; **không ép V1 dùng chỉ một mẫu Chunk lặp đi lặp lại**. Chưa chốt khu vực cụ thể, tên, số lượng Chunk, kích thước, độ hiếm hoặc mật độ địa điểm; ví dụ rừng/thị trấn/thành phố chỉ là lựa chọn tiềm năng, **KHÔNG phải đã được xác nhận**.
- **Giữ nguyên cấu trúc bản đồ đã chọn:** §118: thế giới vô hạn bằng **Chunk prefab thiết kế thủ công nguyên khối**, game lựa chọn/sắp xếp Chunk theo **seed** và **tải/dỡ theo vị trí Player**; không tự sinh từng món decor/địa hình bằng procedural. Mở rộng biome sau này phải có khả năng thêm nhóm Chunk mà không phủ nhận mô hình cũ; chưa phê duyệt thiết kế chuyển vùng cụ thể.
- **Các hệ Game V1 liên quan giữ nguyên:** §119 có **ngày/đêm và thời tiết động** dù chỉ một môi trường; §111 **HouseCell thuộc V1**; §§114–115 **nhiều thế giới lưu độc lập với autosave và manual save**; tạo nhiều world không đồng nghĩa tạo nhiều biome, và mỗi world có state riêng. §110 yêu cầu kiến trúc chơi đơn V1 dễ bổ sung multiplayer về sau. §107 Sandbox không kết thúc bắt buộc; §§108–109 độ khó preset; §112 Hunger/Thirst bắt buộc; §113 không Quest; §116 survival-action/Blood Moon nguy hiểm; §117 nhiều biến thể Zimbo, boss chưa cần.
- **Tình trạng kỹ thuật:** Đây là **quyết định thiết kế V1**, không xác nhận biome, generation, loading, save, weather hay HouseCell đã được lập trình hoặc kiểm thử trong Unity. Không sửa code hay roadmap do chỉ cập nhật GDD.

**[Q121 ĐÃ BỊ HỦY DO PHẢN HỒI CỦA NGƯỜI DÙNG — XEM §121]** Không yêu cầu người dùng chọn thị trấn/thành phố/nông thôn để chốt nội dung Chunk; môi trường phụ thuộc asset + prefab người dùng thực tế dựng. Chưa có chọn lựa A/B/C và không cần câu trả lời cho câu hỏi đã hủy.

**Trạng thái:** GDD **v0.108** vẫn ĐANG XÂY DỰNG, **chưa chốt v1.0**. Chỉ sửa hai tài liệu GDD + Project Context trên nhánh `ai-context`, không sửa `main`, Unity code, prefabs, assets, roadmap.


## 121. Đính chính: hủy câu hỏi ép chọn môi trường chính; nội dung Chunk do asset/prefab thực tế (31/10/2026)

**[NGƯỜI DÙNG PHẢN HỒI VỀ CÁCH THIẾT KẾ GDD — KHÔNG PHẢI TRẢ LỜI A/B/C]** Sau khi AI hỏi chọn giữa “thị trấn/ngoại ô hậu tận thế”, “thành phố bỏ hoang” và “nông thôn/thiên nhiên hậu tận thế”, người dùng hỏi trực tiếp: **“cái này do asset tôi tạo prefab liên quan gì mà hỏi?”**. Như vậy **CÂU HỎI Q121 ĐÃ HỦY VÌ KHÔNG CẦN THIẾT**. Không ghi nhận người dùng chọn bất kỳ chủ đề môi trường nào và không yêu cầu quay lại trả lời Q121.

- **Đặc điểm môi trường là nội dung thực tế của prefab:** Developer tự tạo, chọn và bố trí **asset vào các Chunk prefab thủ công**. Không cần người dùng chốt một nhãn thị trấn/thành phố/nông thôn trước khi dựng; không buộc mọi Chunk thuộc một phong cảnh dự đoán của AI. Việc phân loại hay mô tả môi trường có thể được bổ sung sau dựa vào asset/prefab thật, chứ không áp đặt trước.
- **Giữ nguyên phạm vi đã chốt:** §120 vẫn đúng: **Game V1 tập trung một môi trường chính**, các Biome mới để giai đoạn sau. Một môi trường chính không khóa loại công trình/địa điểm và không đồng nghĩa chỉ một prefab. §118: thế giới vô hạn cấu thành từ **Chunk prefab nguyên khối thiết kế thủ công**, sắp xếp theo seed và stream theo vị trí Player, **không procedural sinh từng món decor**. Không đổi kiến trúc hoặc roadmap chỉ vì chỉnh cách hỏi.
- **Phân loại quyết định GDD:** Hỏi về **gameplay cốt lõi, sinh tồn, progression, độ khó, mất tiến trình khi chết, hệ thống thế giới và các ràng buộc kiến trúc** khi thực sự còn bỏ ngỏ. **Không hỏi hàng loạt A/B/C** về thứ người dùng sẽ trực tiếp quyết định khi dựng asset/prefab, làm hình ảnh hoặc tinh chỉnh Inspector trong Unity. Không lặp lại các câu hỏi HouseCell chi li đã ghi.
- **Câu hỏi tiếp theo:** **CHƯA ĐƯỢC ĐẶT / CHƯA CẦN TRẢ LỜI NGAY** trong lượt đính chính. Khi người dùng muốn tiếp tục GDD, hỏi **chỉ một câu cấp hệ thống thật sự cần thiết** thay vì ép chọn mỹ thuật/asset. Không tự diễn giải phản hồi này thành quyết định về biome hoặc cốt truyện, spawn, vũ khí.

**Trạng thái:** Q121 = **ĐÍNH CHÍNH/HỦY CÂU HỎI CHỦ ĐỀ MÔI TRƯỜNG, KHÔNG PHẢI MỘT LỰA CHỌN GAMEPLAY MỚI**. GDD v0.109 vẫn đang xây dựng. Chỉ sửa GDD + Project Context trên `ai-context`; không sửa `main`, gameplay code, assets, prefabs hoặc roadmap.


## 122. V1 kết hợp tìm Loot và khai thác có chọn lọc, decor khác không phá hủy (31/10/2026)

**[NGƯỜI DÙNG PHÊ DUYỆT GAMEPLAY/SCOPE GAME V1]** User trả lời nguyên văn **“GDD câu 122: V1 kết hợp tìm loot và khai thác có chọn lọc, các vật thể trang trí khác không phá hủy được”**, không kèm ghi chú. Đây là lựa chọn **C**: không phải chỉ nhặt loot, cũng không phải hệ phá toàn bộ thế giới để thu tài nguyên.

- **Loot:** V1 có hoạt động **tìm kiếm và nhặt vật phẩm/tài nguyên** trong môi trường, phù hợp các nguồn Loot trên thế giới. **Chưa quyết định** những vật thể/địa điểm cụ thể chứa loot, loại loot, xác suất/tần suất, hạn mức hoặc cơ chế refill/respawn; không tự thiết kế bảng loot.
- **Khai thác có chọn lọc:** Player có thể **khai thác những vật thể được chỉ định là có thể khai thác** để lấy tài nguyên. Việc cho phép khai thác là **tính chất gameplay của object**, không tự suy ra tất cả các vật thể cùng loại hình ảnh đều phá được. Các chi tiết về công cụ/phím tương tác, HP vật thể, animation, tài nguyên rơi, số lượng/phần thưởng, hồi phục nguồn khai thác vẫn **[CHƯA CHỐT]**.
- **Decor không phá hủy:** Các vật thể **thuần trang trí** ngoài nhóm được phép khai thác **không thể bị phá hủy bởi hệ thống khai thác trong V1**. Không ép mọi cây, đá, xe, tường hoặc props trang trí trong prefab Chunk phải có cơ chế lấy tài nguyên hay HP để bị phá. Đây là giới hạn gameplay quan trọng cho thế giới Chunk vô hạn (§118) và giúp tránh mở rộng scope không được duyệt.
- **Tách khỏi hệ xây dựng HouseCell:** §111 và các quy tắc §§20–106 đã chọn cho tháo dỡ/đổi vách, cửa, mái và hoàn trả vật tư **giữ nguyên hiệu lực**. Không nhầm “decor không phá hủy” với “Player không thể tháo dỡ công trình HouseCell do mình/nhà trên map được quyền sửa” theo luật đã chọn; đây là hai loại hành động/hệ dữ liệu riêng. Nhà/công trình cố định trong Chunk có thể không tháo dỡ bằng cơ chế khai thác khi chưa có phê duyệt.
- **Tính bền vững của thế giới:** Q114–115 chốt **nhiều World Save độc lập và cả AutoSave/Manual Save**, Q118 chốt **Chunk prefab thủ công nguyên khối xếp theo seed và load/unload theo Player**. Khi khai thác làm thay đổi nguồn tài nguyên/loot, thiết kế Save/Load và Chunk streaming cần có khả năng xử lý các thay đổi bền vững **theo luật tái sinh/chỉnh sửa sẽ chọn sau**, không reset hoặc cho respawn ngoài ý muốn chỉ vì Chunk được unload/reload. **Chưa chọn** tài nguyên sẽ cạn vĩnh viễn hay tự tái sinh theo thời gian.
- **Không phụ thuộc asset cụ thể:** Theo phản hồi Q121 đã hủy, **developer quyết định prefab/asset**; Q122 chỉ chốt **nhóm cơ chế gameplay**, không chốt tên loại cây, loại đá, gỗ, khoáng sản, thùng đồ hay prefab tương tác. Các thông số số cân bằng nếu triển khai vẫn chỉnh được Unity Inspector theo §77.
- **Thiết kế, chưa triển khai:** Đây là **phạm vi thiết kế Game V1**, không phải xác nhận đã có code, prefab tương tác, compiling hay playtest hệ loot/khai thác.

**[Q123 ĐÃ TRẢ LỜI — XEM §123]** User chọn Crafting V1 rộng gồm HouseCell, đồ sinh tồn, công cụ, vũ khí, trang bị và nâng cấp. Đồng thời yêu cầu **Việt hóa hồ sơ AI trên ai-context và ghi quy tắc bắt buộc, không làm sai lệch nội dung**. Q124 hỏi về cơ chế tài nguyên/loot có tái sinh hay không trong thế giới vô hạn, không hỏi từng prefab.

**Trạng thái:** GDD v0.110 tiếp tục xây dựng, **chưa hoàn thành v1.0**. Chỉ cập nhật GDD và Project Context trên `ai-context`, không sửa `main`, code gameplay, asset, prefab hoặc roadmap.


## 123. Crafting V1 toàn diện; yêu cầu mọi hồ sơ AI bằng tiếng Việt, không sai lệch nội dung (31/10/2026)

**[NGƯỜI DÙNG CHỐT GAME V1 CRAFTING SCOPE]** User trả lời nguyên văn: **“GDD câu 123: V1 có hệ thống Crafting rộng gồm HouseCell, đồ sinh tồn, công cụ, vũ khí, trang bị và nâng cấp.”** Đây là phương án **C** về **phạm vi hệ thống gameplay**, không chỉ là crafting nhà hoặc chỉ vật dụng sinh tồn cơ bản.

- **Nhóm chế tạo thuộc phạm vi V1:** **cấu kiện/nội thất liên quan HouseCell theo luật đã duyệt** (§§20–106,111); **đồ sinh tồn** phục vụ quản lý tài nguyên/đói/khát (§112) khi có recipe phù hợp; **công cụ**, **vũ khí**, **trang bị** và **các dạng nâng cấp**. Cần có kiến trúc Crafting đủ mở cho những nhóm này, không tự giới hạn vào hệ xây nhà.
- **Tương tác Loot và khai thác:** §122 chốt **loot + khai thác chọn lọc**, decor khác không phá. Hệ Crafting có thể nhận nguyên liệu thu từ các nguồn hợp lệ; **chưa được xác nhận** loại tài nguyên, tỉ lệ rơi, danh sách vật phẩm, tài nguyên nào dùng cho nhóm nào, hoặc mọi món loot đều trở thành nguyên liệu.
- **Không tự phong cơ chế thẻ nâng cấp:** §107 đã chốt **XP từ Zimbo → lên cấp nhận thẻ nâng cấp**, và có **thẻ hiếm tìm trong thế giới**. Q123 nói “nâng cấp” trong phạm vi crafting chung, **KHÔNG** chứng minh **tất cả** thẻ nâng cấp đều có thể craft, không hủy hai nguồn thẻ đã chốt, không áp đặt hệ kỹ năng hay recipe thẻ hiếm. Những loại nâng cấp nào craft được là việc cần xác nhận sau.
- **Chưa chốt chi tiết chế tạo:** Danh sách recipe, từng item/prefab, cấp trạm chế tạo, thời gian chế tạo, điều kiện mở khóa, số nguyên liệu, công cụ yêu cầu, UI thao tác và cân bằng vẫn **[CHƯA CHỐT]**. Không tự tăng phạm vi sang các hệ chuyên sâu chưa được nhắc. Các thông số số khi code phải Inspector-editable theo §77.
- **Chưa có xác nhận triển khai:** Đây là quyết định thiết kế V1, **không phải** bằng chứng toàn bộ hệ Crafting, nguyên liệu, UI, Inventory đã được viết, compile hoặc test trong Unity.

**[YÊU CẦU BỔ SUNG CÙNG LƯỢT — QUY TẮC NGÔN NGỮ TÀI LIỆU AI]** User viết nguyên văn: **“Ghi chú: sao các file ở ai context của tôi khi nào mà lại chuyển sáng tiếng anh vậy? sửa ngay và cập nhật vào quy tắt mà không làm sai lệch nội dung”**. **BẮT BUỘC:** Tài liệu AI trên nhánh `ai-context` (GDD, Project Context, Working Rules) phải có **nội dung diễn giải bằng tiếng Việt có dấu**. Việc chuyển lại tiếng Việt phải **giữ nguyên nội dung, quyết định, trạng thái xác nhận/chưa chốt, tên file/đường dẫn/class/API/log/asset và con số**; không tóm tắt bỏ dữ kiện. Bổ sung quy tắc vào `AI_PROJECT_WORKING_RULES.md` mục §2A, đồng thời chuyển các đoạn tiếng Anh trong Project Context sang tiếng Việt với xác minh; không sửa `main`, gameplay hay roadmap.

**[Q124 ĐÃ CÓ QUYẾT ĐỊNH — XEM §124]** Người dùng chọn “Khác”: cây phải trồng lại mầm cây; đá và nguồn kim loại tái tạo ở vị trí ngẫu nhiên gần chỗ cũ. Đây không phải chọn A/B/C ban đầu; §124 là nguồn xác nhận. **Q125 đã được trả lời ở §125**: mầm cây có từ khai thác/thu hoạch cây và từ Loot.

**Trạng thái:** GDD v0.113 vẫn đang xây dựng, chưa hoàn tất v1.0. Chỉ cập nhật ba tài liệu AI được cho phép trên nhánh `ai-context`, không sửa code Unity, assets/prefabs, roadmap hoặc `main`.

## 124. Tái tạo tài nguyên: cây phải trồng mầm; đá và kim loại xuất hiện lại gần nơi cũ (31/10/2026)

**[NGƯỜI DÙNG XÁC NHẬN — PHƯƠNG ÁN KHÁC]** Nguyên văn câu trả lời: **“GDD câu 124: Khác. Ghi chú: với cây thì sẽ cần trồng lại mầm cây, đá và kim loại thì xuất hiện ngẫu nhiên trên bản đồ và sẽ phục hồi ở 1 vị trí ngẫu nhiên gần chỗ cũ. tương ứng với các cây, đá, các thùng kim loại, vật kim loại,...”**. Ý kiến tự do này **ưu tiên hơn** ba phương án A/B/C cũ; không ép về một chính sách tái sinh chung cho mọi nguồn.

- **[ĐÃ CHỐT — CÂY]** Cây sau khi khai thác cần **người chơi trồng lại mầm cây** để có cây mới; **không** mặc định cây khai thác xong tự phục hồi tại vị trí cũ theo cùng cơ chế với đá/kim loại. Người dùng chưa chốt nguồn mầm cây, cách trồng, điều kiện đất/vị trí, chu kỳ sinh trưởng hoặc tốc độ trưởng thành; không suy ra mầm tự có trong Inventory.
- **[ĐÃ CHỐT — ĐÁ]** Nguồn đá khai thác được **xuất hiện ngẫu nhiên trên bản đồ** và có cơ chế **tái tạo ở một vị trí ngẫu nhiên gần vị trí nguồn cũ** sau khi khai thác. Không mặc định hồi nguyên ngay trên đúng tọa độ cũ hay dịch chuyển tới một vùng xa không liên quan.
- **[ĐÃ CHỐT — KIM LOẠI]** Nguồn kim loại khai thác được — ví dụ **thùng kim loại, vật kim loại** và các nguồn tương ứng — có thể **xuất hiện ngẫu nhiên trên bản đồ** và **tái tạo tại một vị trí ngẫu nhiên gần vị trí cũ**, theo ý định của người dùng. Đây là nguồn tài nguyên có tương tác được chỉ định, không đồng nghĩa **mọi** thùng, đạo cụ kim loại hoặc vật trang trí đều có thể khai thác/phá hủy (§122).
- **[CHƯA CHỐT]** Thời điểm/khoảng thời gian phục hồi đá và kim loại, giới hạn vùng ngẫu nhiên, điều kiện chỗ trống/va chạm, số lượng, tần suất, phân bố theo Chunk và cách bảo đảm không chồng lên HouseCell/đồ Player đặt; cũng chưa quyết nguồn khác như thùng Loot không phải nguồn kim loại có tái tạo hay không. Không tự bịa thông số hoặc các loại nguyên liệu mới. Mọi thông số cân bằng về sau triển khai phải chỉnh được trong Unity Inspector theo §77.
- **[RÀNG BUỘC THIẾT KẾ ĐÃ CÓ]** World vô hạn theo **seed, Chunk prefab thủ công và load/unload theo Player** (§118), nhiều World save độc lập với auto/manual save (§§114–115). Hệ thống tài nguyên **không được reset hoặc nhân đôi khi Chunk được tải lại**; cây đã khai thác/trồng mầm và nguồn đá/kim loại đã cạn hoặc tái tạo cần được khôi phục phù hợp theo World. Việc nguồn tài nguyên động xuất hiện ngẫu nhiên **không thay thế** nguyên tắc không sinh procedural từng món decor của Chunk prefab. Quy tắc lưu cụ thể và thuật toán chưa được duyệt/chưa code.
- **[TRẠNG THÁI]** Quyết định gameplay cho V1, **chưa có xác nhận code hoặc kiểm thử Unity**. Các cơ chế Loot/Crafting/Inventory khác vẫn tuân theo §§107,111,122–123 và các quyết định đã có; không suy ra tài nguyên vô hạn ngay lập tức.

**[Q125 ĐÃ TRẢ LỜI — XEM §125]** Người dùng chọn **C — cả khai thác/thu hoạch cây và Loot** là nguồn mầm. Chưa chọn thời gian tăng trưởng, số lượng mầm, tỉ lệ hoặc loại cây cụ thể.

**Trạng thái:** GDD v0.112 vẫn trong quá trình hoàn thiện, chưa đạt v1.0. Không sửa gameplay, prefab, asset hoặc nhánh `main`.

## 125. Mầm cây có thể thu từ cây và tìm thấy qua Loot (31/10/2026)

**[NGƯỜI DÙNG CHỐT — PHƯƠNG ÁN C]** Trả lời nguyên văn: **“GDD câu 125: C”**. Trong câu hỏi Q125, phương án C là **“Cả hai nguồn — Vừa thu từ cây, vừa tìm được qua Loot”**. Đây là quyết định về **nguồn cung mầm cây** trong phạm vi gameplay sinh tồn V1, liên kết với cơ chế cây cần được trồng lại bằng mầm ở §124.

- **[ĐÃ CHỐT — THU TỪ CÂY]** Khi **khai thác hoặc thu hoạch cây**, người chơi **có thể nhận được mầm cây** để trồng cây mới; không mặc định tất cả cây chắc chắn cho mầm hay mỗi lần thu đều cho một mầm.
- **[ĐÃ CHỐT — TÌM QUA LOOT]** Mầm cây **cũng có thể tìm thấy trong Loot** của thế giới. Chưa xác định loại vật chứa Loot cụ thể, phân bố, độ hiếm hay tỉ lệ xuất hiện; không tự mặc định cây mọc trên mọi Chunk hoặc mọi thùng đều chứa mầm.
- **[GIỮ QUY TẮC §124]** Cây bị khai thác không tự hồi phục theo kiểu đá hoặc nguồn kim loại; người chơi **phải trồng lại mầm cây** để có cây mới. Đá và kim loại khai thác được tiếp tục tái tạo ở một vị trí ngẫu nhiên **gần nơi cũ**. Không mở rộng quyền phá hủy sang decor không tương tác (§122).
- **[CHƯA CHỐT]** Tỉ lệ và số lượng mầm nhận được, danh sách cây/nguồn Loot, vị trí/điều kiện trồng, thời gian và yêu cầu cây trưởng thành, cơ chế chăm sóc (nếu có). Các con số cân bằng khi triển khai phải chỉnh được trong Unity Inspector theo §77.
- **[RÀNG BUỘC]** Trạng thái cây trồng và tài nguyên phải nhất quán với từng World Save, Chunk theo seed và việc load/unload (§§114–115,118). Đây là **quyết định thiết kế**, chưa có bằng chứng đã lập trình, compile hoặc kiểm thử Unity.

**[Q126 ĐÃ TRẢ LỜI — XEM §126]** Người dùng chọn C: cây tự lớn theo thời gian; tưới nước/chăm sóc chỉ hỗ trợ tăng tốc. Không bắt buộc chăm sóc mới có thể trưởng thành. **Q127 tiếp tục vấn đề sống còn khi đói/khát cạn (§112)**.

**Trạng thái tại thời điểm Q125:** GDD v0.113 đang hoàn thiện, chưa phải bản v1.0; Q126 được trả lời sau, xem §126. Không thay đổi code Unity, asset, prefab hoặc gameplay branch.

## 126. Cây tự phát triển sau khi trồng; chăm sóc giúp lớn nhanh hơn (31/10/2026)

**[NGƯỜI DÙNG ĐÃ CHỐT — PHƯƠNG ÁN C]** Trả lời nguyên văn: **“GDD câu 126: C”**. Trong bộ lựa chọn câu 126, C là **“Kết hợp — Cây tự phát triển, nhưng tưới nước/chăm sóc giúp lớn nhanh hơn.”** Đây là luật gameplay cho cây trồng bằng mầm trong V1, không phải tính năng đã code.

- **[ĐÃ CHỐT — TỰ SINH TRƯỞNG]** Sau khi Player **trồng mầm cây**, cây **có thể tự phát triển theo thời gian** mà **không bắt buộc** phải tưới nước hoặc chăm sóc mới trưởng thành. Không tự đặt điều kiện cây sẽ ngừng phát triển vĩnh viễn vì thiếu chăm sóc.
- **[ĐÃ CHỐT — CHĂM SÓC TĂNG TỐC]** Nếu người chơi **tưới nước hoặc chăm sóc**, cây **phát triển nhanh hơn** so với khi để tự lớn. Việc chăm sóc là cách tăng tốc, **không phải điều kiện tối thiểu** để cây sống và phát triển.
- **[CHƯA CHỐT]** Thời gian trưởng thành, từng giai đoạn sinh trưởng, độ tăng tốc, cách thức chăm sóc, có cần nước dự trữ/công cụ hay không, cơ chế thời tiết tác động đến cây, cách trồng/các vị trí hợp lệ, cây có thể bị hư hại hay không. Không tự suy ra điều kiện đất ẩm, hệ tưới, mưa hoặc phân bón đã được duyệt.
- **[GIỮ QUYẾT ĐỊNH §§124–125]** Cây sau khi khai thác **cần trồng lại mầm**; mầm thu từ **khai thác/thu hoạch cây và từ Loot**. Đá/nguồn kim loại khai thác được vẫn tái tạo ở **vị trí ngẫu nhiên gần chỗ cũ**. Không mở rộng sang decor không thể phá (§122).
- **[RÀNG BUỘC TRIỂN KHAI SAU]** Các thông số cân bằng khi code phải được cấu hình trong Unity Inspector (§77); trạng thái cây và thời gian lớn cần tương thích cơ chế World Save riêng, seed và Chunk stream (§§114–115,118). Chưa có xác nhận đã viết code, biên dịch hoặc kiểm thử trong Unity.

**[Q127 ĐÃ TRẢ LỜI — XEM §127]** Người dùng chọn **C**, nhưng ghi chú yêu cầu **mất HP theo thời gian ngay lúc đói hoặc khát cạn**, kèm đi chậm và màn hình tối dần; ghi chú này thay thế phần trì hoãn mất HP trong phương án C được đề xuất. Q128 hỏi quy tắc HP phục hồi sau khi ăn/uống.

**Trạng thái tại thời điểm Q126:** GDD v0.114 đang hoàn thiện, chưa phải v1.0; Q127 được chốt sau, xem §127. Đây chỉ là cập nhật thiết kế, không sửa gameplay/Editor, prefab, asset, roadmap hoặc `main`.

## 127. Đói hoặc khát cạn: mất HP dần, di chuyển chậm, màn hình tối dần (31/10/2026)

**[NGƯỜI DÙNG CHỐT — C KÈM GHI CHÚ CHỈNH NGHĨA QUAN TRỌNG]** Nguyên văn: **“GDD câu 127: C. Ghi chú: Mất HP dần — Player bắt đầu mất máu theo thời gian khi đói hoặc khát cạn. và có thêm hiệu ứng đi chậm và màn hình tồi dần”**. Người dùng chọn phương án kết hợp nhưng **ghi chú tự do quyết định điều kiện và thời điểm thực sự**: **bắt đầu mất HP theo thời gian khi đói HOẶC khát cạn**, **đồng thời** với hai hiệu ứng suy yếu bổ sung. **Không** ghi thành phải đợi một giai đoạn bất lợi kéo dài mới bị mất HP, dù câu trả lời C gốc mô tả theo thứ tự đó.

- **[ĐÃ CHỐT — MẤT HP DẦN]** Khi **một trong hai chỉ số Hunger hoặc Thirst cạn**, Player **bắt đầu mất HP theo thời gian ngay từ trạng thái cạn**. Không phải damage tức thời một lần, không đòi cả hai cạn mới kích hoạt, cũng không giả định mất HP chỉ sau khoảng trì hoãn. Chưa chốt tốc độ mất HP và cách cộng/trùng khi cả hai chỉ số đồng thời cạn.
- **[ĐÃ CHỐT — ĐI CHẬM]** Cùng tình trạng đói hoặc khát cạn, **Player di chuyển chậm hơn**. Chưa chốt hệ số giảm, cách tương tác với chạy/sprint hoặc các hiệu ứng khác; không tự ấn định.
- **[ĐÃ CHỐT — MÀN HÌNH TỐI DẦN]** Đồng thời có **hiệu ứng màn hình tối dần** nhằm biểu đạt Player suy yếu. Trong câu nói người dùng dùng chữ **“tồi dần”**; tạm diễn giải theo ngữ cảnh thành **“tối dần”**. Chưa chốt độ tối tối đa, nhịp tăng tối, giao diện/hiệu ứng kỹ thuật cụ thể (overlay, vignette, color grading...), mức ảnh hưởng khả năng quan sát hoặc cách phục hồi độ sáng.
- **[CHƯA CHỐT]** Lượng HP mất mỗi giây, độ chậm, cường độ tối, thời điểm/điều kiện ngừng mất HP và chấm dứt debuff sau khi ăn/uống, cách hai trạng thái đồng thời tác động với nhau, xử lý khi HP xuống 0 và cơ chế hồi HP sau khi hết đói/khát. **Không** áp cơ chế chỉ nhận debuff giai đoạn đầu rồi mới mất HP.
- **[LIÊN KẾT]** Hai thanh chỉ số đói/khát đã thuộc phạm vi sinh tồn V1 (§112), còn HP/Death và game over phải dựa trên cơ chế người dùng quyết định ở các mục liên quan, không tự suy ra chi tiết chết/respawn. Khi triển khai, mọi thông số cân bằng sẽ điều chỉnh bằng Unity Inspector theo §77; chưa có bằng chứng hệ này đã viết code hoặc test.

**[Q128 ĐÃ TRẢ LỜI — XEM §128]** Người dùng chọn **C** và ghi chú: chỉ ăn/uống lại thì hồi HP ít và tối đa khoảng **50% MaxHP**; cần **băng gạc** để hồi thêm HP. Không áp đặt giới hạn này lên hồi HP bằng băng gạc. Câu hỏi tiếp theo là Q129 về cách băng gạc hồi HP.

**Trạng thái tại thời điểm Q127:** GDD v0.115 đang xây dựng, chưa hoàn tất v1.0; Q128 đã được trả lời sau, xem §128. Đây là quyết định thiết kế V1, không phải chứng nhận gameplay đã có trong Unity. Chỉ ghi hai tài liệu AI được cho phép lên `ai-context`; không sửa `main`, code, asset, prefab hoặc roadmap.

## 128. Ăn/uống hồi HP giới hạn khoảng 50% MaxHP; cần băng gạc để hồi thêm (31/10/2026)

**[NGƯỜI DÙNG CHỐT — PHƯƠNG ÁN C KÈM GHI CHÚ CHỈNH LUẬT]** Nguyên văn: **“GDD câu 128: C. Ghi chú: nếu chỉ ăn uống lại thì chỉ hồi máu ít và khoảng tối đa 50% chỉ khi dùng băng gạt thì mới hồi máu thêm”**. Trong câu hỏi Q128, C là **“Kết hợp — HP tự hồi một phần, muốn hồi thêm phải sử dụng vật phẩm hoặc phương thức khác”**. Tuy nhiên, ghi chú của người dùng **ưu tiên và cụ thể hóa** cách hồi và **giới hạn khoảng 50%**; không suy ra ăn/uống có thể hồi đầy HP.

- **[ĐÃ CHỐT — ĂN/UỐNG HỒI ÍT HP]** Khi Player ăn/uống trở lại và thoát tình trạng đói/khát cạn, việc ăn/uống **có thể giúp hồi một ít HP**. Chưa chốt tốc độ hồi (ngay lập tức hay dần theo thời gian), mức mỗi lần ăn/uống hoặc có yêu cầu cả hai chỉ số ở mức nào để hồi.
- **[ĐÃ CHỐT — TRẦN HỒI DO ĂN/UỐNG]** HP mà Player có thể hồi lại **chỉ nhờ ăn/uống** đạt tối đa **khoảng 50% Max HP**. Đây là giới hạn của **phương pháp hồi từ ăn/uống**, **không** phải giới hạn Max HP thật của Player, không tự giảm MaxHP hay ngăn các phương thức hồi máu khác. Giá trị **khoảng 50%** mang tính cân bằng ban đầu và phải chỉnh được bằng Unity Inspector khi triển khai theo §77; chưa chốt chính xác trong game về làm tròn hay biên độ.
- **[ĐÃ CHỐT — BĂNG GẠC HỒI THÊM]** Người dùng nêu **“băng gạt”**, hiểu theo ngữ cảnh thành **băng gạc (bandage)**. Khi muốn hồi HP **vượt phần có thể phục hồi do ăn/uống**, Player phải **dùng băng gạc để hồi máu thêm**. Không tự khẳng định một băng gạc hồi đầy HP, tác dụng tức thì, số lần dùng, item Crafting/loot cụ thể, công thức chế tạo, hay cách tồn tại trong Inventory.
- **[GIỮ QUYẾT ĐỊNH §127]** Khi **Hunger HOẶC Thirst cạn**, Player mất HP dần, đi chậm và màn hình tối dần; sau ăn/uống và phục hồi trạng thái, chi tiết khi nào hết debuff/tối màn hình **chưa được chốt đầy đủ**. Không suy ra việc dùng băng gạc lúc vẫn đói/khát tự động chữa được nguyên nhân mất HP.
- **[CHƯA CHỐT]** Cách hồi HP từ ăn/uống (tức thì hay theo thời gian), mức từng lần; cách dùng và nhịp hồi HP của băng gạc, lượng HP hồi, giới hạn sử dụng, khả năng bị gián đoạn, tương tác với đói/khát và số HP còn lại. Các trường hợp ăn/uống khi HP đã trên 50% chưa được diễn giải riêng; không làm giảm HP chỉ vì sử dụng đồ ăn/uống.
- **[TRẠNG THÁI]** Đây là quyết định thiết kế sinh tồn V1 nối §§112,127, chưa có bằng chứng hệ HP/hồi máu/đói khát hoặc item băng gạc đã được code, chạy và kiểm thử.

**[Q129 ĐÃ TRẢ LỜI — XEM §129]** Người dùng chọn **A**: băng gạc hồi một lượng HP **ngay khi sử dụng**. Không tự thêm hồi HP theo thời gian, và chưa chốt lượng máu hồi. Câu hỏi tiếp theo **Q130 về nguồn nhận băng gạc**.

**Trạng thái tại thời điểm Q128:** GDD v0.116 còn đang hoàn thiện, chưa phải v1.0; Q129 đã được trả lời sau, xem §129. Chỉ cập nhật GDD và hồ sơ bàn giao trên `ai-context`; không sửa `main`, nhánh gameplay, code Unity, prefab, asset hoặc roadmap.

## 129. Băng gạc hồi HP ngay lập tức khi sử dụng (31/10/2026)

**[NGƯỜI DÙNG ĐÃ CHỐT — PHƯƠNG ÁN A]** Người dùng trả lời nguyên văn: **“GDD câu 129: A”**. Theo bộ lựa chọn ở cuối §128, **A = “Hồi ngay lập tức — HP tăng ngay khi sử dụng băng gạc.”** Phương án A chỉ chốt **thời điểm áp dụng hồi HP**, không chốt lượng máu cụ thể, độ dài hoạt ảnh hoặc thao tác dùng item.

- **[ĐÃ CHỐT — HIỆU QUẢ TỨC THỜI]** Khi Player dùng **băng gạc** thành công, một lượng HP được **cộng ngay vào HP hiện tại**. Không có cơ chế hồi thêm HP dần theo thời gian do chính lần sử dụng băng gạc đó; không tự chuyển sang phương án B hoặc C.
- **[GIỮ §128 — GIỚI HẠN ĂN/UỐNG]** Khi chỉ ăn/uống, Player chỉ hồi ít HP, lượng hồi chỉ nhờ ăn/uống có trần **khoảng 50% Max HP** (con số mặc định cân bằng có thể chỉnh trong Unity Inspector theo §77). **Băng gạc hồi thêm HP vượt giới hạn hồi do ăn/uống**, nhưng không mặc định một lần dùng băng gạc hồi đầy HP. Không giảm Max HP thực của Player.
- **[GIỮ §127 — TÌNH TRẠNG ĐÓI/KHÁT]** Khi đói **hoặc** khát cạn, Player mất HP dần theo thời gian, đi chậm và màn hình tối dần. Sử dụng băng gạc hồi HP **không tự động đồng nghĩa** đã giải quyết nguyên nhân đói/khát; chưa chốt điều kiện có được dùng băng gạc khi đang đói/khát, đang di chuyển hoặc bị tấn công.
- **[CHƯA CHỐT]** Lượng HP nhận từ mỗi băng gạc; có tiêu hao một hay nhiều vật phẩm sau mỗi lần dùng, cooldown, thao tác, điều kiện sử dụng, animation và gián đoạn (nếu có), nguồn vật phẩm (Crafting/Loot), recipe và độ hiếm. Các con số cân bằng sẽ chỉnh Inspector (§77), không tự đặt thành mặc định nếu chưa được duyệt.
- **[TRẠNG THÁI]** Chỉ mới xác nhận luật thiết kế của hệ sinh tồn V1; **chưa có bằng chứng đã lập trình hoặc kiểm thử trong Unity**. GDD v0.117 vẫn là bản đang hoàn thiện.

**[Q130 ĐÃ TRẢ LỜI — XEM §130]** User chọn C: có thể **Crafting băng gạc** và **tìm băng gạc qua Loot**. Không chốt recipe hoặc tỉ lệ xuất hiện. **Q131** tiếp tục về cách Player thao tác dùng băng gạc (thời gian/khả năng di chuyển trước khi hồi HP tức thì).

**Trạng thái tại thời điểm Q129:** GDD v0.117 đang xây dựng, chưa đạt v1.0; nguồn băng gạc đã được người dùng chốt ở §130. Chỉ cập nhật tài liệu AI trong phạm vi cho phép trên nhánh `ai-context`; không sửa `main`, code Unity, prefab, asset hoặc roadmap.

## 130. Băng gạc nhận từ cả Crafting và Loot (31/10/2026)

**[NGƯỜI DÙNG ĐÃ CHỐT — PHƯƠNG ÁN C]** Trả lời nguyên văn: **“GDD câu 130: C”**. Trong câu hỏi Q130 ở cuối §129, lựa chọn C là **“Cả hai nguồn — Vừa có thể chế tạo, vừa tìm được qua Loot”**. Đây là hai **nguồn nhận vật phẩm băng gạc** cùng tồn tại trong thiết kế sinh tồn V1; không phải chọn một nguồn thay nguồn còn lại.

- **[ĐÃ CHỐT — CRAFTING]** Người chơi **có thể chế tạo băng gạc từ nguyên liệu** bằng hệ Crafting V1 đã duyệt mở rộng ở §123. Việc chốt có recipe băng gạc không đồng nghĩa đã chốt **loại nguyên liệu, số lượng, trạm chế tạo, cấp chế tạo, điều kiện mở khóa, thời gian chế tạo** hay UI.
- **[ĐÃ CHỐT — LOOT]** Người chơi **cũng có thể tìm thấy băng gạc trong Loot** khi khám phá thế giới. **Chưa chốt** nguồn/vật chứa Loot cụ thể, tỉ lệ, số lượng, khu vực và độ hiếm. Không tự suy ra mọi container đều có băng gạc, không tự áp cơ chế tái tạo Loot khi chưa quyết định (§§122,124).
- **[GIỮ §§127–129]** Khi đói hoặc khát cạn, Player **mất HP dần, đi chậm và màn hình tối dần** (§127). **Ăn/uống chỉ có thể hồi ít HP đến khoảng 50% Max HP**, mốc cân bằng ban đầu có thể chỉnh Inspector (§128, §77). **Dùng băng gạc thành công hồi một lượng HP ngay tức thì**, có thể vượt mức hồi từ ăn/uống (§129). **Không tự đồng nhất hiệu lực HP tức thì với thao tác sử dụng không cần thời gian**, vì thao tác chưa được người dùng quyết định.
- **[CHƯA CHỐT]** Lượng hồi HP mỗi băng gạc, lượng vật phẩm tiêu hao, có thể dùng khi đang chạy/đang bị tấn công hay không, có phải thực hiện thao tác hoặc đứng yên trước khi hồi máu, thời gian và gián đoạn thao tác, nguyên liệu/recipe Crafting, loot table. Các thông số số sẽ cấu hình Unity Inspector theo §77 khi triển khai.
- **[TRẠNG THÁI]** Đây là quyết định ý tưởng/gameplay cho V1, **chưa có bằng chứng băng gạc, loot hoặc crafting đã được code và kiểm thử trong Unity**.

**[Q131 ĐÃ TRẢ LỜI — XEM §131]** User chọn **A**: băng gạc dùng tức thì, không cần thời gian thao tác trước khi HP được hồi. **Q132** tiếp tục về yêu cầu vị trí/bàn chế tạo của hệ Crafting V1.

**Trạng thái tại thời điểm Q130:** GDD v0.118 đang xây dựng, chưa đạt v1.0; Q131 đã được trả lời sau, xem §131. Chỉ cập nhật hai tài liệu AI được phép trên nhánh `ai-context`; không sửa gameplay, prefab, asset, roadmap hoặc `main`.

## 131. Băng gạc dùng tức thì, không cần thao tác băng bó chờ đợi (31/10/2026)

**[NGƯỜI DÙNG ĐÃ CHỐT — PHƯƠNG ÁN A]** Người dùng trả lời nguyên văn: **“GDD câu 131: A”**. Trong câu hỏi Q131 ở cuối §130, A là **“Dùng ngay — Không cần chờ thao tác, HP tăng ngay.”** Đây là quyết định về **thao tác sử dụng băng gạc**, khác với Q129 quyết định lúc áp dụng lượng HP hồi.

- **[ĐÃ CHỐT — SỬ DỤNG TỨC THÌ]** Khi người chơi chọn sử dụng băng gạc hợp lệ, **HP được hồi ngay**, không phải đứng yên hoặc hoàn thành một khoảng thời gian băng bó để có tác dụng. Không chuyển sang phương án đứng yên chờ hoặc vẫn đi chậm nhưng phải chờ hoàn thành.
- **[GIỮ §129 — HP HỒI NGAY]** Không phát sinh thêm giai đoạn hồi HP theo thời gian sau lần dùng băng gạc đó. **Không tự suy ra** băng gạc luôn sử dụng được trong mọi trạng thái gameplay, không giới hạn số lần, không có cooldown, hay không tiêu hao Item; các điều này vẫn chưa chốt.
- **[GIỮ §§128,130]** Đồ ăn/uống chỉ hồi ít HP với trần **khoảng 50% Max HP** của riêng nguồn hồi này (mốc cân bằng Inspector theo §77). **Băng gạc có thể hồi thêm HP vượt trần đó**, có thể nhận qua **Crafting hoặc Loot**; chưa chốt lượng HP mỗi lần, recipe hay tỉ lệ Loot.
- **[GIỮ §127]** Nếu Hunger hoặc Thirst cạn, Player mất HP dần, đi chậm và màn hình tối dần. Dùng băng gạc để hồi HP **không tự động xử lý** việc thiếu ăn hoặc nước; điều kiện dùng băng gạc trong các trạng thái gameplay cụ thể chưa chốt.
- **[CHƯA CHỐT]** Lượng HP một băng gạc phục hồi, số vật phẩm tiêu hao, nguồn nguyên liệu recipe, UI/phím sử dụng, khả năng dùng liên tục, cooldown, điều kiện khi chạy hoặc bị tấn công; không đặt giá trị hoặc tạo cơ chế mới. Mọi thông số cân bằng sau này phải chỉnh được trong Unity Inspector theo §77.
- **[TRẠNG THÁI]** Chỉ là quyết định thiết kế cho V1, chưa có xác nhận hệ băng gạc đã được triển khai, biên dịch hoặc kiểm thử Unity.

**[Q132 ĐÃ TRẢ LỜI — XEM §132]** User chọn **C**: món cơ bản craft từ Inventory ở bất cứ đâu; món nâng cao cần bàn/trạm thích hợp. **Q133** tiếp tục về quy tắc biết hoặc mở khóa công thức chế tạo.

**Trạng thái tại thời điểm Q131:** GDD v0.119 đang xây dựng, chưa đạt v1.0; Q132 đã được trả lời, xem §132. Chỉ cập nhật GDD và Project Context trên nhánh `ai-context`; không sửa `main`, gameplay, asset, prefab hoặc roadmap.

## 132. Crafting cơ bản mọi nơi; Crafting nâng cao cần bàn/trạm chế tạo (31/10/2026)

**[NGƯỜI DÙNG CHỐT — PHƯƠNG ÁN C]** Người dùng trả lời nguyên văn **“GDD câu 132: C”**. Trong câu hỏi Q132 cuối §131, **C = “Kết hợp — Vật phẩm cơ bản chế tạo được ở bất kỳ đâu; vật phẩm nâng cao cần bàn hoặc trạm chế tạo tương ứng.”** Đây là **luật vị trí và điều kiện trạm chế tạo**, chưa phải luật mở khóa hoặc phân loại từng recipe.

- **[ĐÃ CHỐT — CRAFTING CƠ BẢN]** Khi có nguyên liệu và các điều kiện Crafting phù hợp, Player **có thể chế tạo các vật phẩm/công thức cơ bản ngay từ Inventory ở bất kỳ đâu**, không bắt buộc tiếp cận một bàn hoặc trạm chế tạo chỉ để thực hiện công thức cơ bản.
- **[ĐÃ CHỐT — CRAFTING NÂNG CAO]** Các **vật phẩm/công thức nâng cao** phải được chế tạo thông qua **bàn hoặc trạm chế tạo tương ứng, phù hợp với công thức**; không được chế tạo ngay từ Inventory ngoài trạm như công thức cơ bản. Loại trạm cụ thể, số cấp trạm, vị trí có thể đặt trạm, khả năng liên hệ HouseCell và yêu cầu tiếp cận trạm **chưa chốt**.
- **[GIỮ PHẠM VI V1 §123]** Phạm vi Crafting rộng gồm **HouseCell, vật phẩm sinh tồn, công cụ, vũ khí, trang bị và nâng cấp**. Quyết định Q132 áp dụng nguyên tắc phân luồng Crafting trong phạm vi này nhưng **không mặc định** mọi item của một nhóm đều cùng cấp: ví dụ **chưa chốt** băng gạc (§§128–131) là cơ bản hay nâng cao, loại vũ khí nào cần trạm, hoặc HouseCell phải chế tạo ở trạm nào.
- **[CHƯA CHỐT]** Cách học/mở khóa công thức, danh sách phân loại cơ bản/nâng cao, recipe, nguyên liệu, số lượng, các loại trạm và cấp độ của trạm, thời gian chế tạo, UI/phương thức tương tác, điều kiện unlock, yêu cầu mở Invent­ory. Không suy ra cấp Player, XP hay thẻ nâng cấp (§107) là điều kiện tự động mở công thức.
- **[TRIỂN KHAI VỀ SAU]** Cơ chế chia hai nhóm và yêu cầu trạm cần tương thích World theo seed, Chunk stream, Inventory và HouseCell (§§111,114–115,118); khi code các con số cân bằng phải chỉnh Unity Inspector (§77). **Chưa có bằng chứng đã lập trình hoặc kiểm thử hệ Crafting trong Unity**.

**[Q133 ĐÃ TRẢ LỜI — XEM §133]** User chọn **C**: recipe cơ bản biết sẵn từ đầu, recipe nâng cao phải khám phá và học trước khi chế tạo được. **Q134** tiếp tục về phương thức khám phá/học công thức nâng cao.

**Trạng thái tại thời điểm Q132:** GDD v0.120 đang xây dựng, chưa hoàn tất v1.0; Q133 đã được trả lời sau, xem §133. Chỉ cập nhật hai tài liệu AI được phép trên `ai-context`; không thay đổi `main`, code, asset, prefab hoặc roadmap.

## 133. Recipe cơ bản có sẵn từ đầu; recipe nâng cao phải khám phá và học (31/10/2026)

**[NGƯỜI DÙNG CHỐT — PHƯƠNG ÁN C]** Trả lời nguyên văn **“GDD câu 133: C”**. Trong lựa chọn Q133 cuối §132, C là **“Kết hợp — Công thức cơ bản có sẵn từ đầu; công thức nâng cao cần được khám phá và học.”** Đây là **luật biết/mở khóa recipe** của hệ Crafting V1, không phải thay đổi luật vị trí/trạm chế tạo ở §132.

- **[ĐÃ CHỐT — CÔNG THỨC CƠ BẢN]** Khi bắt đầu một World mới, Player **biết sẵn các công thức được phân loại là cơ bản**. Khi có nguyên liệu và đáp ứng các điều kiện hợp lệ, có thể chế tạo chúng trực tiếp từ Inventory **ở bất kỳ đâu, không cần trạm** (§132). Không tự gán loại item hoặc recipe nào là cơ bản khi chưa được chỉ định.
- **[ĐÃ CHỐT — CÔNG THỨC NÂNG CAO]** Player **chưa mặc nhiên biết các công thức nâng cao từ đầu** mà phải **khám phá và học để mở khóa** trước khi có thể Crafting. Ngay cả khi đã học, vẫn **phải sử dụng bàn/trạm chế tạo phù hợp** theo §132. Ngược lại, tiếp cận đúng trạm hoặc sở hữu đủ nguyên liệu **không mặc nhiên** có nghĩa đã biết công thức, trừ khi luật khám phá sau này quy định khác.
- **[GIỮ PHẠM VI V1]** Hệ Crafting gồm HouseCell, sinh tồn, công cụ, vũ khí, trang bị và nâng cấp (§123). Băng gạc có thể chế tạo hoặc Loot (§130), dùng và hồi HP tức thì (§§129,131); **chưa quyết định băng gạc thuộc recipe cơ bản hay nâng cao** hoặc mỗi loại vật phẩm thuộc nhóm nào. Không mặc định recipe liên quan thẻ nâng cấp hiếm (§107) đều có thể chế tạo.
- **[CHƯA CHỐT]** Cách thức khám phá/học recipe nâng cao (bản vẽ, loot, nhận biết qua vật liệu, hoạt động khác), liệu công thức đã học có được chia sẻ giữa các World Save hay không, danh sách recipe, yêu cầu nguyên liệu, điều kiện trạm và UI thông báo. **Không** tự suy ra XP, level, kẻ địch, thẻ nâng cấp hoặc nhiệm vụ là nguồn mở khóa bắt buộc.
- **[RÀNG BUỘC SAVE]** Khi hệ thống học recipe được triển khai, cần bảo toàn trạng thái đã học phù hợp với các World Save riêng, autosave/manual save đã chốt (§§114–115); cách lưu/đồng bộ cụ thể chưa chốt. Các thông số cân bằng sau này chỉnh được trong Unity Inspector theo §77. **Chưa có xác nhận đã code, chạy hoặc kiểm thử hệ Crafting trong Unity.**

**[Q134 ĐÃ TRẢ LỜI — XEM §134]** User chọn **Khác**: khi chế tạo thành công một vật phẩm liên quan đến các công thức cấp cao hơn, những công thức cấp cao tương ứng được mở khóa. Đây là mở khóa **do chế tạo**, không phải mặc định Loot bản vẽ hoặc nhặt nguyên liệu. Q135 hỏi kiến thức công thức đã mở được giữ riêng từng World hay có thể mang sang World khác.

**Trạng thái tại thời điểm Q133:** GDD v0.121 đang xây dựng, chưa đạt v1.0; Q134 đã được trả lời sau, xem §134. Chỉ cập nhật GDD và Project Context trên `ai-context`; không sửa nhánh `main`, code, prefab, asset hoặc roadmap.

## 134. Mở khóa công thức nâng cao thông qua chế tạo vật phẩm có liên quan (31/10/2026)

**[NGƯỜI DÙNG CHỐT — PHƯƠNG ÁN KHÁC VÀ GHI CHÚ TỰ DO]** Nguyên văn: **“GDD câu 134: Khác. Ghi chú: khi chế tạo ra một thứ gì đó liên quan tới các công thức cao hơn thì mở khoá nó.”** Người dùng đưa ra **một cơ chế mở khóa qua kết quả Crafting** thay cho ba phương án từng đề xuất ở Q134 (bản vẽ/tài liệu trong Loot, khám phá nguyên liệu, hoặc kết hợp hai nguồn). **Không chuyển ý này thành A/B/C cũ**, không tự thêm yêu cầu bản vẽ, sổ tay, nhặt nguyên liệu hay XP làm điều kiện mặc định.

- **[ĐÃ CHỐT — SỰ KIỆN MỞ KHÓA]** Khi Player **chế tạo thành công một vật phẩm** có **mối liên hệ với một hoặc những công thức chế tạo cấp cao hơn**, hành động chế tạo đó **mở khóa công thức cấp cao liên quan**. Đây là **tiến trình học qua những gì Player đã tạo ra**; việc chỉ sở hữu hoặc nhặt được nguyên liệu, chỉ Loot một vật phẩm, hoặc đứng tại trạm chưa được xác nhận tự động kích hoạt mở khóa công thức.
- **[GIỮ §133 — KIẾN THỨC CƠ BẢN VÀ NÂNG CAO]** Recipe cơ bản **được biết sẵn từ đầu**. Recipe nâng cao **phải được mở khóa/học**; Q134 xác định **chế tạo vật phẩm có liên quan** là cơ chế mở khóa được duyệt. Không mặc định mọi recipe cao hơn được mở cùng một lúc: mối liên hệ, nhánh và số công thức mở cho từng sản phẩm chưa xác định.
- **[GIỮ §132 — CẦN TRẠM NẾU NÂNG CAO]** Việc mở khóa kiến thức **không bỏ qua yêu cầu chế tạo**: các công thức được phân loại nâng cao vẫn phải dùng **bàn/trạm phù hợp**; công thức cơ bản chế tạo trực tiếp từ Inventory ở bất kỳ đâu. Không tự đưa ra công thức đầu tiên, danh sách tầng, tên trạm hoặc yêu cầu cấp độ.
- **[RANH GIỚI VÀ CHƯA CHỐT]** Chưa xác định bản đồ quan hệ công thức, cách xem trước sản phẩm chưa mở, mở một hay nhiều recipe khi Crafting thành công, có yêu cầu chế tạo số lượng cụ thể hay không, thông báo mở khóa, cách xử lý công thức không có tiền nhiệm, việc Loot item hoàn chỉnh có ảnh hưởng unlock hay không và kiến thức Crafting có dùng chung giữa các World hay không. **Không mặc định mọi loại công thức nâng cao có cùng quy tắc chuỗi đơn** hoặc tự đặt cơ chế phụ.
- **[SAVE/LOAD VÀ TRẠNG THÁI]** Khi triển khai, các công thức đã mở cần được khôi phục nhất quán với cơ chế nhiều World Save và autosave/manual save (§§114–115); phạm vi lưu theo World hay chia sẻ vẫn chưa được người dùng duyệt. Đây là **quyết định thiết kế V1**, **chưa có xác nhận đã code, compile hoặc test hệ Crafting trong Unity**. Thông số cân bằng khi có phải chỉnh qua Unity Inspector (§77).

**[Q135 ĐÃ TRẢ LỜI — XEM §135]** User chọn **A**: mỗi World Save có danh sách recipe nâng cao đã mở riêng; World mới phải mở lại, World cũ vẫn giữ kiến thức đã học khi tải lại. Q136 hỏi cách hiển thị các recipe nâng cao chưa mở trong Crafting UI.

**Trạng thái tại thời điểm Q134:** GDD v0.122 đang xây dựng, chưa đạt v1.0; Q135 đã được trả lời sau, xem §135. Chỉ cập nhật GDD và Project Context trên nhánh `ai-context`; không sửa `main`, code Unity, asset, prefab hoặc roadmap.

## 135. Công thức nâng cao đã mở khóa chỉ lưu riêng trong từng World Save (31/10/2026)

**[NGƯỜI DÙNG CHỐT — PHƯƠNG ÁN A]** Trả lời nguyên văn: **“GDD câu 135: A”**. Theo câu hỏi Q135 ở cuối §134, **A = “Riêng từng World — World mới phải tự mở khóa lại công thức bằng cách chế tạo.”** Đây là luật **phạm vi lưu kiến thức Crafting theo từng World**, không phải thay đổi điều kiện hoặc cách mở khóa recipe.

- **[ĐÃ CHỐT — RIÊNG TỪNG WORLD]** Danh sách **công thức nâng cao đã học/mở khóa** thuộc **World Save nơi Player đã mở chúng**. Hai World độc lập có thể có tập công thức nâng cao đã mở khác nhau, cho dù cùng một người chơi. **Không tự động chia sẻ kiến thức giữa các World** và **không mặc định tùy chọn kế thừa khi tạo World mới**; người dùng chọn A, không phải B hay C.
- **[ĐÃ CHỐT — WORLD MỚI]** Player bắt đầu một World mới với **các công thức cơ bản có sẵn từ đầu** như §133; còn công thức nâng cao **phải mở lại** bằng cách **chế tạo thành công vật phẩm có liên hệ đến công thức cao hơn** như §134. Không tự suy ra có bản vẽ, sổ tay, nhặt nguyên liệu, XP/Level hoặc item hiếm thay thế điều kiện mở khóa.
- **[ĐÃ CHỐT — WORLD CŨ]** Khi tải lại World đã chơi, các công thức nâng cao **đã được mở tại World đó phải giữ nguyên**, không xóa tiến trình chỉ vì thoát game hoặc chuyển sang World khác. Phù hợp quy tắc nhiều World Save và save tự động/thủ công (§§114–115); không tự khẳng định hệ Save/Load và Crafting đã được viết hoặc kiểm thử.
- **[GIỮ §§132–134]** Công thức cơ bản biết sẵn, chế tạo ngay trong Inventory ở bất kỳ đâu; công thức nâng cao được mở nhờ chế tạo vật phẩm liên quan **và vẫn phải chế tạo ở bàn/trạm phù hợp**. Chưa chốt recipe thuộc nhóm nào, nhánh mở khóa, nguồn/độ hiếm nguyên liệu, loại trạm; không suy ra một công thức mở cho mọi World khi đã học ở một World.
- **[CHƯA CHỐT]** Cấu trúc dữ liệu Save, thời điểm cập nhật danh sách học sau một thao tác Crafting, UI hiển thị công thức chưa mở, cách quản lý World khi xóa/nhân bản/đổi tên Save và cơ chế kết hợp nhiều slot manual/autosave của cùng World. Không đặt thêm quy tắc kỹ thuật như là quyết định đã duyệt.
- **[TRẠNG THÁI]** Đây là **thiết kế gameplay V1**, chưa có bằng chứng đã code, compile, chạy hoặc test trong Unity. Khi triển khai, tuân theo nguyên tắc thông số cân bằng Inspector-editable (§77).

**[Q136 ĐÃ TRẢ LỜI — XEM §136]** User chọn A: ẩn hoàn toàn recipe chưa học; công thức hiện sau khi mở khóa. Q137 hỏi hình thức thông báo mở khóa.

**Trạng thái:** GDD v0.123 đang xây dựng, chưa đạt v1.0. Chỉ sửa GDD và Project Context trên `ai-context`; không cập nhật `main`, gameplay, prefab, asset hoặc roadmap.


## 136. Ẩn hoàn toàn recipe nâng cao chưa mở khóa trong danh sách Crafting (31/10/2026)

**[ĐÃ CHỐT — A]** Người dùng trả lời **“GDD câu 136: A”**. Công thức nâng cao chưa mở khóa **hoàn toàn không xuất hiện trong danh sách Crafting**, không có hàng khóa hoặc hình bóng công thức thay thế. Khi Player chế tạo thành công vật phẩm liên quan để mở khóa recipe (§134), recipe mới xuất hiện và có thể xem thông tin chế tạo. Công thức nâng cao vẫn yêu cầu bàn/trạm phù hợp (§132) và trạng thái mở khóa lưu riêng từng World (§135). Công thức cơ bản biết sẵn từ đầu (§133).

**[CHƯA CHỐT]** Hình thức thông báo khi có recipe mới, các thông tin UI của recipe sau khi mở, danh sách recipe cụ thể. Đây chỉ là quyết định thiết kế, chưa xác nhận code/test Unity.

**[Q137 ĐÃ TRẢ LỜI — XEM §137]** Người dùng chọn A: thông báo nhỏ về công thức mới, không dừng gameplay. Câu tiếp theo Q138 hỏi thời gian thực hiện Crafting.

**Trạng thái tại thời điểm Q136:** GDD v0.124 đang thiết kế, Q137 đã được trả lời sau, xem §137; chỉ tài liệu trên nhánh `ai-context`, không sửa code hoặc `main`.

## 137. Thông báo nhỏ không gián đoạn gameplay khi mở khóa công thức (31/10/2026)

**[NGƯỜI DÙNG ĐÃ CHỐT — PHƯƠNG ÁN A]** Trả lời nguyên văn: **“GDD câu 137: A”**. Lựa chọn A của Q137 là **“Thông báo nhỏ — Hiển thị tên công thức vừa mở khóa trên màn hình, không làm gián đoạn gameplay.”**

- **[ĐÃ CHỐT — THÔNG BÁO NHỎ]** Khi Player **mở khóa thành công một công thức mới**, game hiển thị **thông báo nhỏ trên màn hình**, thể hiện **tên công thức vừa mở khóa**. Đây là phản hồi tức thời để người chơi biết mình đã mở được recipe gì, không phải hộp thoại lớn bắt buộc xác nhận.
- **[ĐÃ CHỐT — KHÔNG DỪNG GAMEPLAY]** Thông báo **không tạm dừng gameplay**, **không yêu cầu Player bấm nút đóng** để tiếp tục, không buộc chuyển đến giao diện Crafting để xem thông báo.
- **[GIỮ Q134–Q136]** Công thức nâng cao mở khóa nhờ **chế tạo thành công vật phẩm có liên quan** (§134); recipe nâng cao chưa mở **ẩn hoàn toàn khỏi danh sách Crafting** (§136), và chỉ xuất hiện sau khi đã học. Tiến trình recipe đã mở **lưu riêng từng World Save** (§135); công thức nâng cao đã biết vẫn cần đúng bàn/trạm để chế tạo (§132).
- **[CHƯA CHỐT]** Vị trí trên màn hình, thời gian tồn tại, âm thanh, animation, màu sắc, hiệu ứng, cách xếp hàng khi nhiều công thức cùng mở, việc hiển thị thêm icon hay mô tả và có đánh dấu “mới” trong menu Crafting hay không. Không tự thêm cửa sổ modal, hiệu ứng game pause hoặc giá trị thời gian cụ thể.
- **[TRẠNG THÁI]** Đây là quyết định giao diện/thiết kế cho V1, **chưa có xác nhận đã code, compile hoặc test hệ Crafting trong Unity**; mọi con số cân bằng khi triển khai phải chỉnh bằng Unity Inspector (§77).

**[Q138 ĐÃ TRẢ LỜI — XEM §138]** User chọn C: chế tạo cơ bản tức thì, chế tạo nâng cao cần thời gian tại bàn/trạm phù hợp. Q139 hỏi Player có phải ở gần bàn/trạm trong lúc thời gian chế tạo đang diễn ra hay không.

**Trạng thái tại thời điểm Q137:** GDD v0.125 đang hoàn thiện, chưa phải v1.0; Q138 được chốt sau, xem §138. Chỉ cập nhật GDD và Project Context trên `ai-context`; không sửa gameplay, prefab, asset, roadmap hoặc nhánh `main`.

## 138. Crafting cơ bản tức thì, nâng cao cần thời gian (31/10/2026)

**[ĐÃ CHỐT — C]** Nguyên văn **“GDD câu 138: C”**: vật phẩm/recipe **cơ bản chế tạo tức thì** khi đủ nguyên liệu và điều kiện, biết sẵn từ đầu (§133), craft qua Inventory ở bất kỳ đâu không cần trạm (§132). Recipe **nâng cao cần thời gian chế tạo** tại bàn/trạm thích hợp (§132), sau khi mở khóa bằng chế tạo vật phẩm có liên quan (§134). Đây là **thời gian chế tạo**, không thay đổi luật dùng băng gạc ngay lập tức (§131).

**[GIỮ THIẾT KẾ]** Recipe học riêng từng World (§135), recipe chưa học ẩn khỏi Crafting UI (§136), khi mở recipe có thông báo nhỏ không dừng game (§137). Chưa xác định recipe nào thuộc nhóm cơ bản/nâng cao, thời gian từng recipe, hàng đợi, hủy, hoàn nguyên vật liệu, thành phẩm tự vào Inventory hay đến trạm nhận, trạng thái qua Chunk unload và Save/Load. Mọi thời gian cân bằng phải chỉnh Unity Inspector (§77). Hệ này chưa code/compile/test Unity.

**[Q139 ĐÃ TRẢ LỜI — XEM §139]** Chọn B, Player rời trạm mà tiến trình nâng cao vẫn tiếp tục.

## 139. Có thể rời trạm khi Crafting nâng cao tiếp tục (31/10/2026)

**[ĐÃ CHỐT — B]** Nguyên văn **“GDD câu 139: B”**. Sau khi bắt đầu một recipe nâng cao hợp lệ tại bàn/trạm phù hợp, **Player có thể rời xa trạm để làm việc khác, Crafting vẫn tiếp tục**. Không buộc Player đứng yên hoặc trong tầm tương tác chờ hoàn thành. Giữ §138 về thời gian Crafting và §132 về yêu cầu trạm.

**[CHƯA CHỐT]** Tiến trình khi Chunk chứa trạm bị unload, chuyển World, tắt game, Save/Load; hoạt động offline; hàng đợi, hủy, thông báo hoàn thành, nơi lưu thành phẩm và cách lấy. Không tự suy ra tiến trình vẫn chạy khi game tắt. Cần tương thích World/Save/Chunk (§§114–115,118), mọi giá trị thời gian chỉnh Inspector (§77). Đây là thiết kế V1, chưa code/test Unity.

**[Q140 ĐÃ TRẢ LỜI — XEM §140]** User chọn B: thành phẩm đã chế tạo xong nằm tại trạm, Player quay lại trạm để nhận. Q141 tiếp tục về số công việc trạm có thể xử lý.

**Trạng thái tại thời điểm Q139:** GDD v0.127 chưa phải v1.0; Q140 đã được trả lời ở §140. Chỉ cập nhật tài liệu trên `ai-context`; không sửa nhánh `main`, gameplay, code, prefab, asset hoặc roadmap.

## 140. Thành phẩm Crafting nâng cao được giữ tại trạm để Player đến nhận (31/10/2026)

**[ĐÃ CHỐT — PHƯƠNG ÁN B]** Nguyên văn người dùng: **“GDD câu 140: B”**. Thành phẩm sau khi chế tạo nâng cao hoàn tất **được lưu tại bàn/trạm chế tạo**; Player **phải quay lại trạm đó để nhận**, **không tự động chuyển vào Inventory** chỉ vì quá trình Crafting đã xong. Quyết định này áp dụng cho sản phẩm của quá trình Crafting nâng cao tại trạm, không thay đổi cơ chế Crafting cơ bản tức thì trong Inventory (§138).

- **[GIỮ §139]** Player có thể rời trạm sau khi bắt đầu Crafting nâng cao và tiến trình vẫn tiếp tục. Khi hoàn tất, trạm giữ thành phẩm cho đến khi Player quay lại nhận theo luật Q140.
- **[CHƯA CHỐT]** Dung lượng lưu thành phẩm tại trạm; số lần chế tạo được chờ; hành vi khi Inventory đầy vào lúc nhận; tương tác nhận sản phẩm; thông báo hoàn tất; cách bảo toàn thành phẩm nếu trạm/Chunk unload, trạm bị phá hủy hoặc World được Save/Load; có cần lấy thành phẩm trước khi tiếp tục chế tạo hay không. Không mặc định Inventory được tự động nạp hàng hoặc vật phẩm rơi xuống đất.
- **[TRẠNG THÁI]** Quyết định thiết kế V1, chưa xác nhận code hoặc kiểm thử Unity. Việc lưu trạm và thành phẩm phải được thiết kế nhất quán với World Save và Chunk streaming (§§114–115,118), không tự suy ra cơ chế đã triển khai.

**[Q141 ĐÃ TRẢ LỜI — XEM §141]** User chọn A: một trạm chỉ một công việc Crafting tại một thời điểm; không có hàng đợi hay chế tạo song song. Q142 hỏi có cần lấy thành phẩm cũ trước khi bắt đầu công việc mới.

**Trạng thái:** GDD v0.128 chưa đạt v1.0; chỉ cập nhật GDD và hồ sơ bàn giao trên `ai-context`, không sửa `main`, Unity code, prefab, asset hoặc roadmap.

## 141. Một trạm chỉ xử lý một công việc Crafting mỗi lần (31/10/2026)

**[ĐÃ CHỐT — PHƯƠNG ÁN A]** Nguyên văn: **“GDD câu 141: A”**. Một bàn/trạm chế tạo nâng cao **chỉ xử lý một công việc đang tiến hành tại một thời điểm**. Player phải đợi công việc hiện tại **hoàn thành** trước khi bắt đầu một công việc mới. **Không thiết kế hàng đợi tự động nhiều công việc hoặc nhiều công việc chế tạo song song** theo lựa chọn này.

- **[GIỮ §138–140]** Recipe cơ bản vẫn Crafting tức thì từ Inventory. Công thức nâng cao cần trạm và thời gian; Player có thể rời trạm khi Crafting tiếp tục (§139). Thành phẩm hoàn thành **được giữ tại trạm và Player quay lại nhận** (§140), không tự vào Inventory.
- **[CHƯA CHỐT]** Việc đã hoàn thành nhưng **chưa lấy thành phẩm** có ngăn bắt đầu công việc mới không; dung lượng lưu thành phẩm tại trạm; xử lý khi Inventory đầy; có thể hủy công việc đang chạy không; bảo toàn tiến trình/thành phẩm qua Chunk unload và Save/Load. Không mặc định chỉ được trữ một món thành phẩm vì Q141 mới quyết định **số công việc đang chạy**, không phải **sức chứa đầu ra**.
- **[TRẠNG THÁI]** Chỉ là thiết kế gameplay V1, chưa xác nhận đã code/compile/test Unity. Các tham số thời gian nếu được triển khai phải chỉnh được bằng Inspector (§77).

**[Q142 ĐÃ TRẢ LỜI — XEM §142]** User chọn A: phải nhận thành phẩm đã chế tạo xong tại trạm trước khi được bắt đầu công việc kế tiếp ở cùng trạm. Q143 hỏi cách thông báo lúc trạm hoàn thành công việc.

**Trạng thái:** GDD v0.129 đang xây dựng, chưa phải v1.0. Chỉ cập nhật GDD và Project Context trên nhánh `ai-context`, không sửa `main`, code gameplay, prefab, asset hoặc roadmap.

## 142. Phải lấy thành phẩm trước khi bắt đầu công việc Crafting mới (31/10/2026)

**[ĐÃ CHỐT — PHƯƠNG ÁN A]** Trả lời nguyên văn: **“GDD câu 142: A”**. Khi công việc **Crafting nâng cao đã hoàn thành** và **thành phẩm còn ở trạm chưa được nhận**, Player **phải quay lại lấy thành phẩm trước khi có thể bắt đầu một công việc Crafting khác tại chính trạm đó**. Không cho chế tạo tiếp và lưu sản phẩm cũ trong trạm theo phương án B, cũng không điều kiện hóa bằng sức chứa trạm như phương án C.

- **[GIỮ §§139–141]** Player có thể rời trạm trong lúc chế tạo vẫn tiếp tục (§139), **thành phẩm xong lưu tại trạm chờ Player quay lại lấy** (§140). Mỗi trạm xử lý **duy nhất một công việc đang chạy**, không có hàng đợi hay xử lý song song (§141). Trạm chưa sẵn sàng nhận công việc kế tiếp cho đến khi **đã hoàn thành công việc hiện tại và thành phẩm đã được lấy**.
- **[CHƯA CHỐT]** Cách nhận thành phẩm khi Inventory hết chỗ; trạm có sức chứa hoặc giao diện ô sản phẩm thế nào; tiến trình/đầu ra được giữ qua Chunk unload, Save/Load, trạm bị phá hủy; thông báo khi Crafting hoàn thành. Không suy ra số ô chứa hay thời gian chờ tối đa của trạm; không giả định item tự rơi ra ngoài.
- **[TRẠNG THÁI]** Quy tắc thiết kế V1, chưa xác nhận hệ trạm Crafting đã được code hoặc kiểm thử trong Unity. Khi triển khai cần đồng bộ World/Chunk/Save (§§114–115,118), các số cân bằng chỉnh được trong Inspector (§77).

**[Q143 ĐÃ TRẢ LỜI — XEM §143]** User chọn B: không có thông báo hoàn tất Crafting khi Player ở xa; Player phải quay lại trạm kiểm tra. **Q144** hỏi cách duy trì tiến trình nếu Chunk chứa trạm bị unload.

**Trạng thái:** GDD v0.130 vẫn đang xây dựng, chưa phải v1.0. Chỉ cập nhật GDD và Project Context trên `ai-context`; không sửa `main`, gameplay, code, prefab, asset hoặc roadmap.

## 143. Không thông báo từ xa khi Crafting nâng cao hoàn tất (31/10/2026)

**[ĐÃ CHỐT — PHƯƠNG ÁN B]** Người dùng trả lời nguyên văn: **“GDD câu 143: B”**. Khi trạm chế tạo nâng cao hoàn thành công việc trong lúc Player đã đi xa, **game không hiển thị thông báo hoàn tất từ xa**. Player **chủ động quay lại trạm kiểm tra** và lấy thành phẩm tại đó. Không ngầm thêm notification nhỏ hay tín hiệu trạng thái từ xa.

- **[GIỮ §§139–142]** Sau khi Player khởi động Crafting nâng cao tại trạm hợp lệ, Player có thể rời đi và công việc vẫn tiếp tục (§139); khi hoàn tất thành phẩm nằm tại trạm, không tự chuyển Inventory (§140); một trạm chỉ một công việc tại một thời điểm (§141); phải nhận thành phẩm cũ mới được bắt đầu việc kế tiếp (§142).
- **[PHÂN BIỆT §137]** Khi **mở khóa recipe mới**, vẫn có thông báo nhỏ kèm tên recipe, không dừng gameplay (§137). Quyết định Q143 **chỉ nói về sự kiện hoàn tất công việc Crafting khi Player ở xa**, không hủy thông báo mở khóa công thức.
- **[CHƯA CHỐT]** Cách trạm thể hiện đang làm/xong khi người chơi quay lại, hình thức xem tiến độ và thành phẩm, xử lý khi Chunk unload, Save/Load, World tắt, thông báo tại chỗ nếu Player đang cạnh trạm và Inventory đầy lúc nhận. Không tự coi “không thông báo từ xa” là không có bất kỳ thông tin nào tại trạm.
- **[TRẠNG THÁI]** Đây là quy tắc thiết kế V1, **chưa được xác nhận đã code hoặc test trong Unity**.

**[Q144 ĐÃ TRẢ LỜI — XEM §144]** User chọn A: Chunk có thể unload, tiến độ Crafting vẫn tiếp tục khi World đang chơi. Q145 hỏi cách tính tiến độ khi thoát World hoặc tắt game.

**Trạng thái:** GDD v0.131 đang xây dựng, chưa phải v1.0. Chỉ cập nhật hai tài liệu AI trên `ai-context`, không sửa `main`, gameplay, prefab, asset hoặc roadmap.

## 144. Chunk unload nhưng Crafting nâng cao vẫn tiếp tục trong World đang chơi (01/11/2026)

**[NGƯỜI DÙNG ĐÃ CHỐT — PHƯƠNG ÁN A]** User trả lời **“GDD câu 144: A”**. Khi Player đi xa, **Chunk chứa trạm chế tạo được unload bình thường**, **không cần giữ Chunk loaded chỉ để phục vụ Crafting**. Tiến độ Crafting nâng cao **vẫn tiếp tục được tính trong World đang chơi** ngay cả khi Chunk và trạm không hiện diện dưới dạng đối tượng đang loaded.

- **[ĐÃ CHỐT — TIẾN ĐỘ ĐỘC LẬP CHUNK LOADED]** Đang có công việc Crafting hợp lệ tại trạm không được tự làm ngưng tiến độ khi Chunk unload; khi Chunk được load trở lại, trạm cần thể hiện **đúng tiến độ hoặc trạng thái đã hoàn thành**. Công việc và thành phẩm không được mất chỉ do streaming. Đây là **yêu cầu hành vi**, chưa chọn cấu trúc dữ liệu, thuật toán tính giờ hay cách triển khai Unity.
- **[GIỮ Q139–143]** Player có thể rời trạm, tiến độ vẫn chạy (§139); sau khi hoàn thành, thành phẩm giữ ở trạm để Player quay lại nhận (§140), trạm chỉ thực hiện một công việc tại một thời điểm (§141), phải lấy thành phẩm mới được chế tạo tiếp (§142), không hiện thông báo hoàn tất từ xa (§143). Mở khóa recipe mới vẫn dùng thông báo nhỏ (§137).
- **[CHƯA CHỐT]** Crafting tiến triển thế nào khi **thoát World, đóng game hoặc không chơi**, và cách tính thời gian ngoài phiên chơi; cách lưu/khôi phục tiến độ khi Save/Load; tác động khi trạm bị phá hủy; cách xem trạng thái tại trạm. Không suy diễn **Chunk unload trong World đang chạy** là **chế tạo chạy offline khi game tắt**. Khi triển khai phải tương thích World Save/Chunk streaming (§§114–115,118) và thông số thời gian chỉnh Inspector (§77).
- **[TRẠNG THÁI]** Đây là quyết định thiết kế V1; chưa có xác nhận code, compile hoặc kiểm thử Crafting Unity.

**[Q145 ĐÃ TRẢ LỜI — XEM §145]** User chọn A: lưu và tạm dừng Crafting khi thoát World/tắt game; tiếp tục khi vào lại World. Q146 hỏi có thể hủy công việc Crafting nâng cao đang chạy không.

**Trạng thái:** GDD v0.132 đang xây dựng, chưa phải v1.0. Chỉ ghi GDD và Project Context trên `ai-context`; không sửa `main`, gameplay, prefab, asset hoặc roadmap.

## 145. Tiến độ Crafting khi thoát: chơi đơn tạm dừng; nhiều người còn chơi thì tiếp tục (01/11/2026)

**[NGƯỜI DÙNG ĐÍNH CHÍNH — KHÁC + GHI CHÚ, ƯU TIÊN HƠN ĐÁP ÁN A CŨ]** Q145 ban đầu được trả lời **“GDD câu 145: A”** (tạm dừng và lưu khi thoát World). Sau đó người dùng **chủ động sửa chính Q145**, nguyên văn: **“GDD câu 145: Khác. Ghi chú: tuỳ theo chơi đơn hay nhiều người nếu chơi đơn thì pause và lưu tiến độ còn nhiều người thì nếu còn người chơi thì vãn tiếp tục chạy”**. **Phương án Khác và ghi chú mới thay thế cách hiểu A áp dụng cho mọi chế độ**. Không gộp nguyên văn này vào Q146.

- **[ĐÃ CHỐT — CHƠI ĐƠN]** Khi Player rời World chơi đơn hoặc tắt game, tiến độ Crafting nâng cao đang chạy được **lưu rồi tạm dừng**. Khi vào lại **chính World Save đó**, công việc **tiếp tục từ tiến độ đã lưu**, không tự cộng thời gian thực ngoài phiên chơi.
- **[ĐÃ CHỐT — CHƠI NHIỀU NGƯỜI]** Trong World nhiều người chơi, **nếu vẫn còn người chơi đang ở trong World và World vẫn đang được chơi**, tiến độ Crafting **tiếp tục chạy**, kể cả khi Player đã bắt đầu công việc Crafting rời World. Không dừng **toàn bộ tiến trình Crafting của World** chỉ vì một người đã thoát trong khi các người chơi khác vẫn còn.
- **[PHẠM VI V1 — GIỮ §110]** **V1 chỉ có chơi đơn; multiplayer/co-op là định hướng sau V1**. Q145 cập nhật quy tắc gameplay dự kiến cho chế độ multiplayer tương lai và yêu cầu kiến trúc mở rộng được; **không** xác nhận đã có multiplayer, host, server, network sync hoặc buộc triển khai multiplayer trong V1.
- **[GIỮ §144 — CHUNK STREAMING]** Khi World đang hoạt động, tiến độ vẫn chạy dù Chunk chứa trạm được unload, không giữ Chunk loaded chỉ vì Crafting. Khi load lại phải khôi phục tiến độ hoặc trạng thái thành phẩm chính xác; với multiplayer, trạng thái trạm thuộc World chứ không phụ thuộc máy/nhân vật của một Player rời đi. Đây là yêu cầu hành vi, chưa chốt giải pháp đồng bộ mạng hoặc lưu dữ liệu.
- **[GIỮ §§139–143]** Player có thể rời trạm khi Crafting vẫn tiếp tục; thành phẩm hoàn thành **nằm tại trạm** để quay lại lấy; trạm một công việc một lần và phải lấy thành phẩm trước lượt tiếp theo; **không thông báo hoàn tất Crafting từ xa**. Thông báo **mở khóa recipe mới** (§137) là sự kiện khác.
- **[CHƯA CHỐT]** Trạng thái/tiến độ khi **người chơi cuối cùng rời World multiplayer**, khi **host/server ngừng hoạt động**, khi World nhiều người hoàn toàn không còn hoạt động, và chính sách lưu/khôi phục những tình huống đó; kiến trúc multiplayer, quyền sở hữu trạm, xử lý tranh chấp lấy sản phẩm, thao tác hủy Crafting và nguyên liệu, định dạng dữ liệu. **Không mặc định tiếp tục chế tạo theo thời gian offline khi không còn người chơi**. Các thông số thời gian nếu có phải chỉnh qua Inspector (§77).
- **[TRẠNG THÁI]** Đây là quyết định **thiết kế V1 và định hướng multiplayer sau V1**, chưa có xác nhận đã code/compile/test Unity Crafting hoặc multiplayer. Giữ hệ World Save/autosave/manual save (§§114–115).

**[Q146 ĐÃ TRẢ LỜI — XEM §146]** Chọn A: được hủy Crafting nâng cao đang chạy và hoàn lại toàn bộ nguyên liệu. Q147 hỏi nguyên liệu hoàn lại được nhận ở đâu.

**Trạng thái:** GDD v0.134 đang xây dựng, chưa đạt v1.0. Chỉ cập nhật GDD và Project Context trên `ai-context`; không sửa `main`, gameplay, Unity code, prefab, asset hoặc roadmap.

## 146. Cho phép hủy Crafting nâng cao và hoàn lại toàn bộ nguyên liệu (01/11/2026)

**[NGƯỜI DÙNG CHỐT — PHƯƠNG ÁN A]** User trả lời nguyên văn **“GDD câu 146: A”**. Theo lựa chọn Q146, A là **“Có thể hủy và hoàn nguyên liệu — Player hủy công việc và nhận lại toàn bộ nguyên liệu đã sử dụng.”**

- **[ĐÃ CHỐT — ĐƯỢC HỦY]** Trong khi một công việc Crafting nâng cao **đang chế tạo**, Player có thể chủ động **hủy** công việc đó; tiến trình chế tạo bị kết thúc và không tạo ra thành phẩm của công việc đã hủy. Không bắt buộc chờ tới lúc hoàn thành mới được dừng.
- **[ĐÃ CHỐT — HOÀN 100% NGUYÊN LIỆU]** Khi hủy hợp lệ, **toàn bộ nguyên liệu đã dùng cho công việc được hoàn lại**. Không mặc định khấu trừ theo phần trăm tiến độ hay thời gian đã chạy; người dùng chọn A chứ không phải phương án B mất nguyên liệu.
- **[GIỮ §§138–145]** Mỗi trạm xử lý tối đa một công việc đang chạy (§141), không có hàng đợi/sản xuất song song. Sau khi hủy và xử lý hoàn nguyên liệu, công việc đó **không còn chiếm trạng thái đang sản xuất của trạm**; việc bắt đầu công việc khác vẫn phải đáp ứng nguyên liệu, recipe đã mở, đúng trạm (§§132–134), và trạng thái nhận thành phẩm cũ nếu có (§142). Crafting đang chạy không phụ thuộc Chunk loaded (§144); chơi đơn tạm dừng khi thoát, nhiều người vẫn tiếp tục khi còn người chơi theo **Q145 Khác đã sửa** (§145).
- **[CHƯA CHỐT]** Nguyên liệu hoàn lại **được gửi vào Inventory hay giữ tại trạm**; nếu Inventory không đủ chỗ; thao tác hủy từ xa hay phải tương tác với trạm; ai có quyền hủy trong multiplayer tương lai; hủy khi trạm bị phá hủy và lưu trạng thái hoàn nguyên liệu qua Save/Load. **Không mặc định vật phẩm rơi xuống đất hoặc tự chuyển từ xa**.
- **[TRẠNG THÁI]** Đây là quyết định **thiết kế V1**, chưa được xác nhận đã code/compile/test Unity; các giá trị gameplay nếu triển khai phải chỉnh được từ Inspector (§77).

**[Q147 ĐÃ TRẢ LỜI — XEM §147]** User chọn Khác: trả Inventory nếu đủ chỗ, nếu không thì rơi đất, không lưu ở trạm. Q148 hỏi Inventory chỉ còn một phần chỗ.

**Trạng thái:** GDD v0.135 đang xây dựng, chưa đạt v1.0. Chỉ cập nhật GDD và Project Context trên nhánh `ai-context`; không sửa `main`, gameplay, Unity code, prefab, asset hoặc roadmap.

## 147. Hủy Crafting: Hoàn nguyên liệu vào Inventory hoặc rơi xuống đất (01/11/2026)

**[ĐÃ CHỐT — KHÁC]** Nguyên văn: **“GDD câu 147: Khác. Ghi chú: Nguyên liệu được trả vào Inventory nếu đủ chỗ; nếu không đủ thì rơi ra đất”**. Đây **không phải lựa chọn C** trước đó (lựa chọn C là giữ vật liệu tại trạm khi Inventory đầy).

- **Đủ chỗ:** Toàn bộ nguyên liệu được hoàn lại vào Inventory Player sau khi hủy Crafting nâng cao.
- **Không đủ chỗ:** Nguyên liệu hoàn lại không thể chứa trong Inventory **rơi ra đất**, **không giữ ở trạm**. Vẫn phải hoàn đủ **100% nguyên liệu** theo §146. Quy tắc này không thay đổi cách nhận **thành phẩm** Crafting nâng cao tại trạm (§140).
- **Chưa chốt:** Nếu Inventory đủ chỗ một phần, phải ưu tiên nhập phần nào hay rơi toàn bộ; nơi chính xác vật liệu rơi (gần Player hay trạm), lưu/khôi phục vật phẩm rơi khi Chunk unload/Save/Load, stack và pickup, thao tác hủy ở xa và quyền hủy trong multiplayer sau V1 (§110). Không tự chọn phương thức lập trình. Đây là thiết kế, chưa code/test Unity.

**[Q148 ĐÃ TRẢ LỜI — XEM §148]** User chọn A: trả tối đa vào Inventory, phần dư rơi đất. Q149 hỏi nơi vật phẩm rơi.

**Trạng thái:** GDD v0.136 chưa hoàn tất v1.0. Chỉ sửa tài liệu trên `ai-context`, không sửa `main`, code hoặc asset.

## 148. Trả nguyên liệu tối đa vào Inventory, phần dư rơi đất (01/11/2026)

**[ĐÃ CHỐT — A]** Nguyên văn: **“GDD câu 148: A”**. Khi hủy Crafting nâng cao và Inventory chỉ còn chỗ cho **một phần** nguyên liệu hoàn lại, **cho tối đa lượng có thể chứa vào Inventory; phần dư không chứa được rơi xuống đất**. Áp dụng cả khi chỉ chứa được một phần stack. **Không** cho cả lô rơi đất nếu vẫn còn chỗ cho một phần. Giữ §146: hoàn lại **100%** nguyên liệu và §147: phần thiếu chỗ **không giữ tại trạm**. Đây là vật liệu hoàn do hủy, không thay đổi việc nhận thành phẩm đã Craft xong tại trạm (§140).

**[CHƯA CHỐT]** Vị trí rơi chính xác; thứ tự xử lý các loại nguyên liệu khi tranh chỗ; cách tạo stack và nhặt lại; lưu vật phẩm rơi qua Chunk unload, Save/Load; đồng bộ multiplayer tương lai. Chưa xác nhận code/test Unity.

**[Q149 ĐÃ TRẢ LỜI — XEM §149]** Người dùng chọn B: nguyên liệu dư không chứa được rơi gần trạm Crafting liên quan. Q150 hỏi có thể hủy công việc từ xa hay phải quay lại gần trạm.

**Trạng thái:** GDD v0.137 chưa phải v1.0. Chỉ cập nhật GDD và Project Context trên `ai-context`, không sửa `main`, code, prefab, asset hoặc roadmap.


## 149. Nguyên liệu dư do hủy Crafting rơi gần trạm chế tạo (01/11/2026)

**[ĐÃ CHỐT — PHƯƠNG ÁN B]** Người dùng trả lời nguyên văn **“GDD câu 149: B”**. Khi Player hủy một công việc Crafting nâng cao và Inventory không chứa hết nguyên liệu hoàn trả, **phần dư rơi xuống đất gần chính trạm Crafting của công việc đó**. Không mặc định làm rơi gần Player tại thời điểm hủy (A), cũng không làm rơi tại vị trí Player đứng khi bắt đầu chế tạo (C).

- **[GIỮ §§146–148]** Hủy công việc đang chế tạo hoàn lại **100% nguyên liệu**; hệ thống đưa **tối đa số lượng có thể chứa** vào Inventory, kể cả một phần stack; **chỉ phần không thể chứa được tạo thành vật phẩm rơi gần trạm**. Không giữ nguyên liệu dư trong kho trạm. Vật phẩm rơi khác với **thành phẩm Crafting đã hoàn tất**, vốn được giữ tại trạm để Player quay lại nhận (§§140–142).
- **[PHẠM VI QUYẾT ĐỊNH]** “Gần trạm” xác định khu vực ưu tiên làm rơi, **chưa xác định tọa độ, bán kính, điều kiện vị trí trống, cách xử lý nếu xung quanh bị chiếm chỗ**, hoặc cách gộp pickup/stack. Không tự suy ra vật phẩm phải nằm đúng tâm trạm hoặc có thể xuyên collider.
- **[CHƯA CHỐT]** Cự ly cụ thể và thao tác hủy khi Player đã ở gần trạm; cách xử lý khi trạm/Chunk không loaded; thứ tự các loại nguyên liệu tranh sức chứa Inventory; cơ chế World pickup, Save/Load, Chunk streaming và quyền hạn multiplayer tương lai. Lựa chọn vị trí rơi **không tự quyết định quyền hủy từ xa**.
- **[TRẠNG THÁI]** Đây là quyết định thiết kế cho V1, **chưa có xác nhận đã lập trình, biên dịch hoặc kiểm thử trong Unity**. Khi triển khai, phải nhất quán với World Save và Chunk streaming (§§114–115, 144) và các giá trị cân bằng chỉnh được qua Inspector (§77).

**[Q150 ĐÃ TRẢ LỜI — XEM §150]** Người dùng chọn A: muốn hủy công việc Crafting nâng cao đang chạy, Player phải quay lại gần trạm Crafting; không hủy từ xa. Q151 hỏi cách nhận thành phẩm khi Inventory không đủ chỗ.

**Trạng thái:** GDD v0.138 đang hoàn thiện, chưa phải v1.0. Chỉ cập nhật GDD và Project Context trên nhánh `ai-context`; không chỉnh `main`, code, prefab, asset hoặc roadmap.


## 150. Phải quay lại gần trạm để hủy Crafting nâng cao (01/11/2026)

**[ĐÃ CHỐT — PHƯƠNG ÁN A]** Người dùng trả lời nguyên văn **“GDD câu 150: A”**. Khi một công việc Crafting nâng cao đang thực hiện ở trạm, **Player phải quay lại gần trạm Crafting đó mới được chủ động hủy công việc**. **Không cho hủy từ xa** khi Player đang ở vị trí khác trong World. Quyết định này chỉ xác nhận yêu cầu về khoảng cách/vị trí tương tác, chưa ấn định UI, phím bấm hoặc số đo cự ly cụ thể.

- **[GIỮ §§139–145]** Player vẫn được rời trạm trong lúc Crafting chạy; Chunk chứa trạm có thể unload mà tiến trình vẫn được tính khi World đang chạy (§144). Ở chơi đơn, thoát World lưu và tạm dừng, vào lại World tiếp tục (§145). **Yêu cầu quay lại gần trạm chỉ áp dụng khi Player muốn HỦY**, không buộc Player đứng gần trong suốt quá trình chế tạo.
- **[GIỮ §§146–149]** Hủy công việc đang chạy hoàn **100% nguyên liệu**, ưu tiên đưa tối đa vào Inventory; phần không chứa được **rơi trên đất gần trạm liên quan**, không lưu tại trạm. Việc Player đứng gần trạm theo Q150 không thay đổi nơi rơi đã chọn ở Q149. Công việc đã hoàn thành và thành phẩm còn ở trạm thuộc quy tắc nhận thành phẩm (§§140–142), **không tự coi là một công việc đang chạy có thể hủy để hoàn nguyên liệu**.
- **[CHƯA CHỐT]** Ngưỡng khoảng cách tương tác, màn hình/trình tự hủy hoặc phím bấm; xử lý trạm không thể tiếp cận; vị trí pickup chính xác; quyền tương tác và hủy trong multiplayer sau V1. Khi triển khai các số cân bằng chỉnh được trong Inspector (§77); không giả định đã có UI/trạm Crafting trong Unity.
- **[TRẠNG THÁI]** Đây là quyết định **thiết kế V1**, chưa xác nhận đã viết code, compile hoặc test Unity. Không thay đổi `main`, gameplay, prefab hoặc roadmap.

**[Q151 ĐÃ TRẢ LỜI — XEM §151]** Chọn B: nhận tối đa phần có chỗ trong Inventory, phần dư giữ tại trạm. Q152 hỏi thời điểm trừ nguyên liệu khi bắt đầu Crafting.

**Trạng thái:** GDD v0.139 đang hoàn thiện, chưa phải v1.0. Chỉ cập nhật GDD và Project Context trên nhánh `ai-context`; không sửa `main`, code, prefab, asset hoặc roadmap.


## 151. Nhận tối đa thành phẩm, phần dư giữ tại trạm (01/11/2026)

**[ĐÃ CHỐT — B]** Người dùng trả lời: “GDD câu 151: B”. Khi Crafting nâng cao đã hoàn tất mà Inventory không đủ chỗ, Player được **nhận tối đa lượng thành phẩm có thể chứa**; **phần dư tiếp tục nằm ở trạm để nhận sau**, không tự rơi xuống đất. Nếu Inventory hoàn toàn đầy thì toàn bộ sản phẩm vẫn tại trạm.

Giữ §§140–143: phải quay lại trạm nhận; chỉ một công việc mỗi trạm; **chưa nhận hết sản phẩm cũ thì chưa được bắt đầu công việc mới**. Quy tắc này khác hẳn nguyên liệu hoàn do hủy Crafting đang chạy (§§146–150), vốn có thể rơi gần trạm nếu Inventory thiếu chỗ. Chưa xác định UI nhận, xử lý trạm bị phá hủy, quyền multiplayer và chi tiết lưu World Save/Chunk. Đây là thiết kế V1, **chưa code hoặc kiểm thử trong Unity**.

**[Q152 ĐÃ TRẢ LỜI — XEM §152]** Người dùng chọn Khác: nguyên liệu chuyển vào các ô Crafting. Q153 làm rõ cách chuyển.

**Trạng thái:** GDD v0.140, chưa đạt v1.0. Chỉ chỉnh GDD và Context trên nhánh `ai-context`.


## 152. Chuyển nguyên liệu vào các ô Crafting (01/11/2026)

**[ĐÃ CHỐT — KHÁC]** Nguyên văn: “GDD câu 152: Khác. Ghi chú: sẽ chuyển vào ô trong Crafting”. Nguyên liệu từ Inventory **được chuyển vào các ô trong Crafting**. Không coi đây là phương án A, B hoặc C của câu hỏi cũ.

Giữ nguyên quy tắc: hủy khi ở gần trạm hoàn 100% nguyên liệu, trả tối đa vào Inventory và phần dư rơi gần trạm (§§146–150); thành phẩm hoàn tất giữ ở trạm và có thể lấy từng phần (§151). Chưa chốt cách chuyển nguyên liệu, số lượng ô, thời điểm tiêu hao cuối cùng, UI, Save/Load và Chunk. Đây là thiết kế, chưa code/test Unity.

**[Q153 ĐÃ TRẢ LỜI — XEM §153]** Chọn B: hệ thống tự động chuyển nguyên liệu theo công thức khi Player xác nhận Crafting. Q154 hỏi thời điểm tiêu hao nguyên liệu đã chuyển vào ô.

**Trạng thái:** GDD v0.141 chưa đạt v1.0. Chỉ cập nhật GDD và Context trên `ai-context`.


## 153. Tự chuyển nguyên liệu vào ô Crafting khi xác nhận công thức (01/11/2026)

**[ĐÃ CHỐT — B]** Người dùng trả lời nguyên văn: “GDD câu 153: B”. Khi Player chọn công thức và xác nhận chế tạo tại trạm, hệ thống **tự chuyển các nguyên liệu cần thiết từ Inventory vào các ô Crafting theo công thức**. Player không phải tự kéo thả từng nguyên liệu. Giữ §152: nguyên liệu được chuyển vào ô Crafting, không coi là chỉ khóa tại ô Inventory.

**Giữ §§139–151:** Crafting nâng cao có tiến trình; hủy khi quay lại gần trạm sẽ hoàn 100% nguyên liệu, trả tối đa vào Inventory và phần dư rơi gần trạm; thành phẩm hoàn tất giữ tại trạm và được nhận từng phần nếu thiếu chỗ. **Chưa chốt:** xử lý khi thiếu nguyên liệu, thời điểm thực sự tiêu hao nguyên liệu đang ở ô Crafting, giao diện, Save/Load và Chunk. Chỉ là thiết kế, chưa code hoặc kiểm thử Unity.

**[Q154 ĐÃ TRẢ LỜI — XEM §154]** Chọn B: nguyên liệu giữ trong ô Crafting suốt thời gian chế tạo và chỉ tiêu hao khi hoàn tất. Q155 hỏi quyền rút nguyên liệu trong lúc công việc đang chạy.

**Trạng thái:** GDD v0.142 chưa đạt v1.0. Chỉ cập nhật GDD và Context trên `ai-context`.


## 154. Nguyên liệu trong ô Crafting chỉ tiêu hao khi hoàn tất (01/11/2026)

**[ĐÃ CHỐT — B]** Người dùng trả lời: “GDD câu 154: B”. Nguyên liệu được tự chuyển vào các ô Crafting khi Player xác nhận công thức (§§152–153) sẽ **tiếp tục nằm trong các ô suốt quá trình chế tạo**; **chỉ bị tiêu hao khi công việc chế tạo hoàn tất**, không tiêu hao ngay lúc bắt đầu và không tiêu hao dần theo tiến trình.

**Giữ §§139–151:** Player được đi xa khi trạm đang chế tạo. Nếu Player quay lại gần trạm và hủy **trước khi hoàn tất**, hoàn 100% nguyên liệu từ công việc đã hủy, Inventory nhận tối đa lượng chứa được và phần dư rơi gần trạm. Khi chế tạo hoàn tất, nguyên liệu được tiêu hao và thành phẩm ở lại trạm để Player nhận, có thể nhận từng phần; trạm chỉ làm tiếp khi đã nhận hết thành phẩm cũ. Không đồng nhất hủy công việc đang chạy với nhận thành phẩm đã hoàn tất.

**Chưa chốt:** có được rút nguyên liệu khỏi ô riêng lẻ khi đang chế tạo không; giao diện, trường hợp mất trạm, cách lưu các ô nguyên liệu qua Save/Load/Chunk. Đây là quyết định thiết kế V1, chưa xác nhận code hoặc kiểm thử Unity.

**[Q155 ĐÃ TRẢ LỜI — XEM §155]** Chọn A: ô nguyên liệu bị khóa khi công việc đang chạy; muốn lấy lại phải chủ động hủy toàn bộ công việc tại trạm. Q156 hỏi thiếu nguyên liệu lúc xác nhận bắt đầu Crafting.

**Trạng thái:** GDD v0.143 chưa đạt v1.0; chỉ sửa GDD và Context trên `ai-context`, không sửa `main` hay code Unity.


## 155. Khóa ô nguyên liệu khi Crafting nâng cao đang chạy (01/11/2026)

**[ĐÃ CHỐT — A]** Người dùng trả lời nguyên văn: “GDD câu 155: A”. Khi một công việc Crafting nâng cao **đang chạy**, các ô chứa nguyên liệu của công việc đó **bị khóa**, Player **không được rút riêng từng nguyên liệu**. Muốn lấy lại nguyên liệu, Player **phải hủy toàn bộ công việc tại trạm**, không thể lấy nguyên liệu riêng lẻ để công việc tiếp tục hoặc tự chuyển sang trạng thái tạm dừng.

**Giữ §§146–150:** Player phải quay lại gần trạm để hủy, không hủy từ xa. Hủy công việc đang chạy hoàn **100% nguyên liệu**, ưu tiên trả tối đa vào Inventory, phần dư rơi xuống đất gần trạm Crafting. **Giữ §§152–154:** nguyên liệu được tự chuyển vào các ô Crafting theo công thức khi xác nhận, nằm trong ô suốt quá trình và chỉ tiêu hao khi công việc hoàn tất. Thành phẩm sau khi hoàn tất thuộc quy tắc nhận tại trạm (§§140–142, 151), không được hủy như công việc đang chạy.

**Chưa chốt:** UI và tín hiệu hiển thị ô bị khóa, xử lý thiếu nguyên liệu trước khi bắt đầu, chi tiết lưu tiến trình/ô nguyên liệu qua World Save/Chunk streaming, tình huống trạm bị phá hủy. Đây là quyết định thiết kế V1, **chưa code hoặc test Unity**.

**[Q156 ĐÃ TRẢ LỜI — XEM §156]** Chọn A: thiếu nguyên liệu thì không bắt đầu công việc, không chuyển bất kỳ nguyên liệu nào vào ô Crafting và hiển thị phần còn thiếu. Q157 hỏi điều kiện tháo dỡ/di chuyển trạm khi còn công việc hoặc thành phẩm.

**Trạng thái:** GDD v0.144, chưa đạt v1.0. Chỉ cập nhật GDD và Project Context trên nhánh `ai-context`.


## 156. Thiếu nguyên liệu thì không bắt đầu Crafting, không chuyển vật liệu (01/11/2026)

**[ĐÃ CHỐT — A]** Người dùng trả lời nguyên văn: “GDD câu 156: A”. Khi Player chọn công thức và xác nhận **Crafting nâng cao**, nếu Inventory **thiếu một phần hoặc toàn bộ nguyên liệu yêu cầu**, game **không bắt đầu công việc chế tạo**, **không chuyển bất kỳ nguyên liệu hiện có nào từ Inventory vào các ô Crafting** và **hiển thị nguyên liệu còn thiếu**. Không tạo tiến trình chờ bổ sung nguyên liệu theo lựa chọn B của câu hỏi trước.

**Giữ §§139–155:** Khi Inventory đủ nguyên liệu và công việc có thể bắt đầu, hệ thống mới tự chuyển đúng lượng theo công thức vào các ô Crafting (§§152–153). Các ô nguyên liệu bị khóa khi tiến trình đang chạy (§155); nguyên liệu giữ trong ô và chỉ tiêu hao khi hoàn tất (§154). Hủy trước khi hoàn tất phải quay lại gần trạm, hoàn 100% nguyên liệu, đưa tối đa vào Inventory; phần dư rơi gần trạm (§§146–150). Thành phẩm đã xong giữ ở trạm, có thể lấy từng phần; chỉ nhận việc mới sau khi thành phẩm cũ được lấy hết (§§140–142, 151).

**Chưa chốt:** cách hiển thị số lượng thiếu, phản hồi giao diện khi người chơi bổ sung vật liệu; xử lý nếu trạm Crafting được tháo dỡ hoặc di chuyển trong lúc có công việc/thành phẩm; cơ chế Save/Load/Chunk. Đây là quyết định thiết kế V1, chưa được code hoặc kiểm thử Unity.

**[Q157 ĐÃ TRẢ LỜI — XEM §157]** Người dùng chọn B: cho phép tháo dỡ/di chuyển loại trạm hỗ trợ thao tác này ngay cả khi còn công việc/thành phẩm. Cách xử lý công việc và tài nguyên chưa chốt; Q158 hỏi riêng trường hợp tháo dỡ khi công việc đang chạy.

**Trạng thái:** GDD v0.145 đang hoàn thiện, chưa phải v1.0. Chỉ cập nhật GDD và Project Context trên `ai-context`.


## 157. Cho phép tháo dỡ/di chuyển trạm có công việc hoặc thành phẩm, quy tắc xử lý chốt sau (01/11/2026)

**[ĐÃ CHỐT — B]** Người dùng trả lời nguyên văn: “GDD câu 157: B”. Đối với **trạm Crafting thuộc loại có thể tháo dỡ hoặc di chuyển**, Player **được phép thao tác khi trạm đang thực hiện công việc Crafting nâng cao hoặc vẫn còn thành phẩm chưa nhận**. Việc còn công việc/thành phẩm **không phải điều kiện cấm tuyệt đối** tháo dỡ/di chuyển.

**[LỊCH SỬ THIẾT KẾ — ĐÃ CẬP NHẬT §§158–160]** Cách xử lý việc tháo dỡ đã được chốt tiếp: khi đang chế tạo, hủy việc và hoàn nguyên liệu (§158); khi đã xong nhưng chưa nhận, thành phẩm rơi đất (§159). **Theo đính chính §160, không có thao tác di chuyển trạm trực tiếp**. **Không tự coi người dùng đã chọn C** (di chuyển luôn giữ nguyên tiến trình và thành phẩm). Không suy ra rằng mọi loại trạm Crafting đều có chức năng tháo dỡ/di chuyển.

**Giữ §§139–156:** Khi đang chế tạo, nguyên liệu nằm tại các ô Crafting và bị khóa, chỉ tiêu hao khi hoàn tất (§§152–155). Hủy công việc theo thao tác hủy đã chốt phải thực hiện khi Player ở gần trạm, hoàn 100% nguyên liệu, đưa tối đa vào Inventory và phần dư rơi gần trạm (§§146–150). Thành phẩm đã hoàn tất giữ ở trạm cho đến khi nhận hết (§§140–142, 151). Q157 chưa xác định liệu việc tháo dỡ có tự được xem là hủy công việc hay không.

**[Q158 ĐÃ TRẢ LỜI — XEM §158]** Người dùng chọn A: tháo dỡ trạm khi đang Crafting tự hủy công việc, mất tiến trình và hoàn nguyên liệu theo quy tắc hủy. Q159 hỏi thành phẩm đã hoàn tất nhưng chưa nhận sẽ được xử lý ra sao khi tháo dỡ trạm.

**Trạng thái:** GDD v0.146, chưa phải v1.0. Chỉ chỉnh GDD và Project Context trên nhánh `ai-context`, không sửa `main` hay code/asset Unity.


## 158. Tháo dỡ trạm Crafting đang chạy tự động hủy công việc và hoàn nguyên liệu (01/11/2026)

**[ĐÃ CHỐT — A]** Người dùng trả lời nguyên văn: “GDD câu 158: A”. Khi Player **tháo dỡ một trạm Crafting thuộc loại được phép tháo dỡ** mà trạm đang có công việc Crafting nâng cao **chưa hoàn tất**, hệ thống **tự động hủy công việc đang chạy** và **mất toàn bộ tiến trình chế tạo của công việc đó**. **Không lưu tiến trình/nguyên liệu kèm trạm để đặt lại rồi tiếp tục** theo phương án B.

**[GIỮ §§146–150]** Công việc bị tự hủy do tháo dỡ được **hoàn 100% nguyên liệu**: chuyển tối đa phần Inventory chứa được, phần không thể chứa được **rơi xuống đất gần vị trí trạm Crafting liên quan** theo các quyết định đã chốt (§§146–149). Việc tháo dỡ và thao tác hủy Crafting thủ công là hai tình huống khác nhau; §150 yêu cầu đứng gần trạm khi hủy thủ công, và Q158 không quyết định thêm về khoảng cách thao tác tháo dỡ. Việc hoàn nguyên liệu phải được xử lý nhất quán khi trạm biến mất, chưa chốt cách xác định vị trí rơi chính xác.

**[PHẠM VI QUYẾT ĐỊNH]** Chỉ xét trường hợp **tháo dỡ khi công việc đang chạy**. Chưa chốt riêng việc **di chuyển trạm mà không tháo dỡ**, hoặc **tháo dỡ khi công việc đã hoàn tất và còn thành phẩm chờ nhận**. Giữ §157: loại trạm hỗ trợ tháo dỡ/di chuyển vẫn cho thao tác lúc có công việc hoặc thành phẩm; không mặc định tất cả trạm đều hỗ trợ. Đây là thiết kế V1, chưa lập trình hoặc kiểm thử Unity.

**[Q159 ĐÃ TRẢ LỜI — XEM §159]** Chọn B: khi tháo dỡ trạm có thành phẩm chưa nhận, toàn bộ thành phẩm còn lại rơi xuống đất gần trạm; không đưa vào Inventory. Q160 hỏi cách xử lý tiến trình khi di chuyển trạm mà không tháo dỡ.

**Trạng thái:** GDD v0.147, chưa đạt v1.0. Chỉ chỉnh tài liệu GDD và Project Context trên nhánh `ai-context`, không sửa `main`, gameplay, prefab hoặc asset.


## 159. Tháo dỡ trạm Crafting khiến toàn bộ thành phẩm chưa nhận rơi gần vị trí trạm (01/11/2026)

**[ĐÃ CHỐT — B]** Người dùng trả lời nguyên văn: “GDD câu 159: B”. Khi Player **tháo dỡ trạm Crafting thuộc loại có thể tháo dỡ**, nếu công việc đã hoàn thành nhưng **vẫn còn thành phẩm chưa được Player nhận**, **toàn bộ thành phẩm chưa nhận sẽ rơi xuống đất gần vị trí trạm tại thời điểm tháo dỡ**. **Không tự chuyển thành phẩm vào Inventory**, kể cả khi Inventory còn chỗ; **không lưu thành phẩm kèm trạm** để nhận lại sau khi đặt trạm trở lại.

**[PHÂN BIỆT CÁC QUY TẮC]** Khi trạm còn tồn tại, việc lấy thành phẩm tuân theo §§140–142, 151: Player có thể lấy tối đa lượng Inventory chứa được và phần còn lại ở trạm, đến khi lấy hết mới Craft tiếp. **Khi tháo dỡ trạm**, phần chưa nhận **rơi toàn bộ** theo §159, kể cả phần còn lại sau khi Player đã nhận một phần trước đó. Nếu trạm đang có **công việc chưa hoàn thành**, áp dụng §158: tự hủy, mất tiến trình và hoàn 100% nguyên liệu theo §§146–149; **không áp dụng §159 cho nguyên liệu của công việc chưa hoàn thành**.

**[CHƯA CHỐT]** Tọa độ và khoảng cách rơi cụ thể, tách/gộp các stack thành phẩm, quyền nhặt, lưu pickup qua Chunk unload/Save/Load; xử lý trạm bị phá hủy ngoài thao tác tháo dỡ. Theo §160, **không tồn tại thao tác di chuyển trực tiếp mà không tháo dỡ**. Đây là quyết định thiết kế V1, chưa code/test Unity. Chỉ loại trạm hỗ trợ tháo dỡ/di chuyển mới thuộc các quy tắc này (§157).

**[Q160 ĐÃ TRẢ LỜI — XEM §160]** Chọn Khác: bắt buộc tháo dỡ trạm, không thể di chuyển trực tiếp. Q161 hỏi tháo dỡ trạm sẽ nhận lại vật phẩm trạm hay nguyên liệu.

**Trạng thái:** GDD v0.148, chưa phải v1.0. Chỉ cập nhật GDD và Project Context trên `ai-context`, không sửa `main`, code, prefab, asset hay roadmap.


## 160. Trạm Crafting không di chuyển trực tiếp; muốn đổi vị trí phải tháo dỡ (01/11/2026)

**[ĐÃ CHỐT — KHÁC + GHI CHÚ]** Nguyên văn: **“GDD câu 160: Khác. Ghi chú: phải tháo dỡ chứ không di chuyển được”**. Trạm Crafting **không có thao tác di chuyển trực tiếp** sang vị trí mới trong khi vẫn là trạm đang đặt. Muốn đổi vị trí, Player **phải tháo dỡ trạm trước**, sau đó thực hiện quy trình đặt trạm tại vị trí mới. Không áp dụng các lựa chọn A/B/C trước đó về việc giữ, dừng hay hủy tiến trình khi “di chuyển mà không tháo dỡ”, bởi loại thao tác này **không tồn tại**.

**[ĐÍNH CHÍNH §§157–159]** Những chỗ trước đây ghi “tháo dỡ/di chuyển” chỉ là cách đặt câu hỏi hoặc ghi chép lịch sử, **không phải xác nhận có hai tính năng độc lập**. Quyết định mới §160 ưu tiên: **chỉ tháo dỡ rồi đặt lại**, với loại trạm cho phép tháo dỡ. Khi tháo dỡ trạm có công việc đang chạy, công việc tự hủy, mất tiến trình và hoàn 100% nguyên liệu theo §158. Khi tháo dỡ trạm có thành phẩm chưa nhận, toàn bộ phần thành phẩm còn lại rơi gần trạm theo §159. Không tự khẳng định trạm sau tháo dỡ sẽ thành vật phẩm nguyên vẹn hoặc hoàn vật liệu, vì điều này chưa được quyết định.

**[CHƯA CHỐT]** Tháo dỡ trả lại chính vật phẩm trạm hay trả nguyên liệu chế tạo; trường hợp trạm không thể tháo dỡ, thủ tục đặt lại, dung lượng Inventory, vật phẩm rơi, UI, World Save/Load và Chunk. Đây là quyết định thiết kế V1, **chưa xác nhận code/test Unity**.

**[Q161 ĐÃ TRẢ LỜI — XEM §161]** Chọn A: tháo dỡ nhận lại nguyên vật phẩm trạm để có thể đặt ở vị trí khác; không hoàn nguyên liệu tạo trạm. Q162 hỏi cách xử lý nếu Inventory không có chỗ nhận trạm.

**Trạng thái:** GDD v0.149 chưa phải v1.0. Chỉ cập nhật GDD và Project Context trên `ai-context`, không sửa `main`, code, prefab, asset hoặc roadmap.


## 161. Tháo dỡ trạm Crafting hoàn trả nguyên vẹn vật phẩm trạm (01/11/2026)

**[ĐÃ CHỐT — A]** Người dùng trả lời nguyên văn: “GDD câu 161: A”. Khi Player tháo dỡ trạm Crafting **thuộc loại cho phép tháo dỡ**, Player **nhận lại vật phẩm trạm Crafting nguyên vẹn**, có thể dùng vật phẩm đó để **đặt trạm tại vị trí khác**. Thao tác tháo dỡ **không phân rã bản thân trạm thành nguyên liệu chế tạo**, cũng không yêu cầu Craft lại một trạm mới để đổi vị trí.

**[GIỮ §§157–160]** Không thể di chuyển trực tiếp trạm khi còn đang đặt trong World; phải tháo dỡ trước. Nếu khi tháo dỡ có công việc đang chạy thì công việc **tự hủy, mất tiến trình, hoàn 100% nguyên liệu đang chế tạo** theo §158; Inventory nhận tối đa, dư rơi gần trạm theo §§146–149. Nếu trạm có **thành phẩm hoàn tất chưa nhận**, toàn bộ thành phẩm còn lại **rơi xuống đất gần trạm**, không tự vào Inventory (§159). **Vật phẩm trạm được hoàn nguyên vẹn (§161), nguyên liệu của công việc bị hủy (§158), thành phẩm còn dư (§159) là ba loại tài nguyên/trạng thái khác nhau**, không gộp luật của loại này sang loại khác.

**[CHƯA CHỐT]** Vật phẩm trạm sẽ vào Inventory ra sao nếu không còn chỗ; chi tiết giao diện, tháo dỡ/đặt lại, Save/Load và Chunk, trạm nào được phép tháo dỡ. Đây là **thiết kế V1**, chưa có xác nhận đã code hoặc kiểm thử Unity.

**[Q162 ĐÃ TRẢ LỜI — XEM §162]** Chọn A: khi Inventory thiếu chỗ nhận vật phẩm trạm nguyên vẹn, vẫn tháo dỡ và làm vật phẩm trạm rơi gần chỗ tháo dỡ. Q163 hỏi việc cảnh báo/xác nhận trước khi tháo dỡ.

**Trạng thái:** GDD v0.150 chưa đạt v1.0. Chỉ cập nhật GDD và Project Context trên `ai-context`; không sửa `main` hay code Unity.


## 162. Inventory đầy vẫn tháo dỡ; vật phẩm trạm rơi gần vị trí tháo dỡ (01/11/2026)

**[ĐÃ CHỐT — A]** Người dùng trả lời nguyên văn “GDD câu 162: A”. Nếu Player tháo dỡ trạm Crafting thuộc loại có thể tháo dỡ nhưng **Inventory không đủ chỗ chứa vật phẩm trạm Crafting nguyên vẹn** (§161), thao tác **vẫn được phép thực hiện**. Vật phẩm trạm được hoàn nguyên vẹn và **rơi xuống đất gần vị trí trạm vừa tháo dỡ** để Player có thể nhặt sau, **không bị mất** và không buộc Player dọn Inventory trước. Khi Inventory có chỗ, phương án A này không thay đổi dự kiến nhận lại vật phẩm trạm; hành vi đưa vật phẩm vào Inventory cần phù hợp sức chứa thực tế.

**[GIỮ §§158–161]** Vật phẩm trạm hoàn do tháo dỡ **khác** nguyên liệu của công việc đang chạy (tự hủy, hoàn 100%, đưa tối đa vào Inventory và dư rơi gần trạm, §158) và khác thành phẩm còn lại (khi tháo dỡ rơi toàn bộ gần trạm, §159). Muốn đổi vị trí trạm phải tháo dỡ rồi đặt lại (§160). Không đồng nhất ba loại vật phẩm khi thực hiện xử lý Inventory và vật phẩm rơi.

**[CHƯA CHỐT]** Vị trí rơi chính xác, cách nhặt và Save/Load pickup, cảnh báo khi tháo dỡ trạm có công việc hoặc thành phẩm, UI và trạm không được phép tháo dỡ. Đây là quyết định thiết kế V1, chưa code/test Unity.

**[Q163 ĐÃ TRẢ LỜI — XEM §163]** Chọn C: không hiện hộp thoại cảnh báo/xác nhận khi tháo dỡ, kể cả trạm có công việc đang chạy hoặc thành phẩm chờ nhận. Q164 hỏi khả năng trạm bị phá hủy ngoài thao tác tháo dỡ.

**Trạng thái:** GDD v0.151, chưa đạt v1.0. Chỉ cập nhật GDD và Project Context trên `ai-context`, không sửa `main`, gameplay, prefab, asset hoặc roadmap.


## 163. Tháo dỡ trạm Crafting ngay, không hiện xác nhận (01/11/2026)

**[ĐÃ CHỐT — C]** Người dùng trả lời nguyên văn: “GDD câu 163: C”. Khi Player thực hiện **thao tác tháo dỡ hợp lệ** đối với trạm Crafting thuộc loại cho phép tháo dỡ, game **xử lý tháo dỡ ngay, không yêu cầu xác nhận và không hiện cảnh báo trước thao tác**, kể cả khi trạm đang có công việc Crafting chưa hoàn tất hoặc còn thành phẩm chưa được nhận. Không bắt Player xác nhận riêng vì trạm đang hoạt động hay còn sản phẩm.

**[GIỮ §§158–162]** Tháo dỡ trạm đang Crafting tự hủy công việc, mất tiến trình, hoàn 100% nguyên liệu với phần dư Inventory không chứa được rơi gần trạm (§§146–149, 158). Tháo dỡ trạm có thành phẩm đã xong khiến toàn bộ thành phẩm chưa nhận rơi gần trạm (§159). Vật phẩm trạm hoàn nguyên vẹn (§161), nếu Inventory không đủ chỗ thì vật phẩm trạm rơi gần vị trí tháo dỡ (§162). Không thể di chuyển trực tiếp, phải tháo dỡ rồi đặt lại (§160). **Không có xác nhận UI không có nghĩa bỏ qua bất kỳ quy tắc xử lý tài nguyên nào.**

**[CHƯA CHỐT]** Điều khiển/phím tháo dỡ, chi tiết giao diện không phải xác nhận, phạm vi trạm cho phép tháo dỡ; việc trạm có thể bị phá hủy ngoài thao tác tháo dỡ; lưu Save/Load/Chunk, tọa độ vật phẩm rơi. Quyết định thiết kế V1, chưa code/test Unity.

**[Q164 ĐÃ TRẢ LỜI — XEM §164]** Chọn C kèm ghi chú: Zimbo và Player đều phá được trạm bằng đòn tấn công; trên khối Crafting khi chế tạo hiện icon vật phẩm và thanh tiến độ. Q165 hỏi nguyên liệu trong trạm bị phá hủy sẽ ra sao.

**Trạng thái:** GDD v0.152 đang hoàn thiện, chưa phải v1.0. Chỉ chỉnh GDD và Context trên nhánh `ai-context`, không sửa `main` hoặc Unity gameplay.


## 164. Trạm Crafting bị phá hủy bởi Zimbo hoặc Player; hiển thị icon vật phẩm và thanh tiến độ trên khối (01/11/2026)

**[ĐÃ CHỐT — C + GHI CHÚ]** Người dùng lần đầu trả lời “GDD câu 164: C”, sau đó bổ sung câu đầy đủ “GDD câu 164: C. Ghi chú: trên khối crafting lúc chế tạo sẽ hiện icon vật phẩm và thanh thời gian tiến độ nữa nha.” Đây là **một quyết định Q164 có ghi chú bổ sung**, không phải hai câu khác nhau.

**Khả năng bị phá hủy:** Trạm Crafting **có thể nhận tác động của đòn tấn công và bị phá hủy bởi cả Zimbo lẫn Player**, khác với tháo dỡ chủ động đã chốt ở §§157–163. Chưa chốt HP tối đa, loại sát thương áp dụng, tốc độ gây sát thương, điều kiện mục tiêu hoặc hiệu ứng phá hủy. **Không tự cho rằng phá hủy do sát thương sẽ hoàn nguyên liệu/vật phẩm trạm giống thao tác tháo dỡ**, vì cách xử lý tài nguyên riêng chưa được quyết định.

**Hiển thị trên khối Crafting:** **Trong lúc trạm đang chế tạo, trực tiếp trên khối/trạm Crafting có icon của vật phẩm đang được chế tạo và thanh thể hiện thời gian/tiến độ hoàn thành**. Đây là thành phần hiển thị trong World gắn với khối Crafting, không chỉ là thông tin trong cửa sổ Inventory. Chưa chốt vị trí neo UI, kiểu billboard, số giây, phần trăm, khoảng cách hiển thị, hướng nhìn hay cách ẩn/hiện sau khi hoàn tất. Chỉ một công việc trên mỗi trạm (§141), tiến độ vẫn tuân theo §§138–145.

**Giữ quy tắc tháo dỡ riêng:** Player tháo dỡ trạm thì tự hủy công việc đang chạy và hoàn 100% nguyên liệu (§158); thành phẩm chưa nhận rơi gần trạm (§159); vật phẩm trạm trả nguyên vẹn (§161), Inventory thiếu chỗ thì rơi đất (§162); không yêu cầu xác nhận (§163). Những quy tắc này **không mặc định áp dụng khi trạm bị phá hủy do đòn tấn công**. Đây là thiết kế V1, chưa code/test Unity.

**[Q165 ĐÃ TRẢ LỜI — XEM §165]** Chọn A: nguyên liệu trong các ô Crafting rơi toàn bộ xuống đất gần nơi trạm bị phá hủy do đòn tấn công. Q166 hỏi xử lý thành phẩm đã hoàn tất nếu trạm bị phá hủy.

**Trạng thái:** GDD v0.153, chưa đạt v1.0; chỉ cập nhật GDD và Context trên `ai-context`, không sửa `main` hay code/asset Unity.


## 165. Trạm Crafting bị phá hủy lúc đang chế tạo: toàn bộ nguyên liệu rơi gần trạm (01/11/2026)

**[ĐÃ CHỐT — A]** Người dùng trả lời nguyên văn: “GDD câu 165: A”. Khi trạm Crafting **bị phá hủy do đòn tấn công của Zimbo hoặc Player trong lúc đang chế tạo**, **toàn bộ nguyên liệu đang ở các ô Crafting rơi xuống đất gần vị trí trạm bị phá hủy**. Hệ thống **không tự động hoàn các nguyên liệu này vào Inventory**, cũng **không làm mất toàn bộ**. Player có thể thu nhặt các nguyên liệu đã rơi theo cơ chế pickup sẽ được xác định/triển khai.

**[PHÂN BIỆT CƠ CHẾ]** Đây là trường hợp **phá hủy bởi tấn công (§164)**, không phải **Player tháo dỡ chủ động (§158)**. Tháo dỡ công việc đang chạy hoàn 100% nguyên liệu theo luật ưu tiên Inventory rồi mới rơi phần dư (§§146–149, 158); bị phá hủy do tấn công làm **toàn bộ nguyên liệu đang trong ô rơi gần trạm**, không ưu tiên Inventory (§165). Khi trạm bị phá hủy thì công việc đang chạy không còn trạm để tiếp tục; không hiểu là tiến trình được chuyển sang trạm mới. Giữ §164: trong lúc đang chế tạo trên khối Crafting phải hiển thị icon vật phẩm và thanh thời gian/tiến độ.

**[CHƯA CHỐT]** Vị trí rơi chính xác, cách phân stack/pickup và lưu qua Save/Load/Chunk; bản thân vật phẩm trạm bị phá hủy có rơi hay mất; nếu trạm **đã hoàn tất** nhưng còn thành phẩm thì thành phẩm xử lý thế nào khi bị phá hủy. Không mặc định luật hoàn trạm nguyên vẹn của thao tác tháo dỡ (§161) áp dụng cho phá hủy do tấn công. Thiết kế V1, **chưa code/test Unity**.

**[Q166 ĐÃ TRẢ LỜI — XEM §166]** Chọn A: toàn bộ thành phẩm chưa nhận rơi xuống đất gần vị trí trạm bị phá hủy do tấn công. Q167 hỏi về bản thân vật phẩm trạm Crafting khi bị tấn công phá hủy.

**Trạng thái:** GDD v0.154, chưa đạt v1.0; chỉ cập nhật GDD và Project Context trên `ai-context`, không sửa `main` hoặc Unity gameplay.


## 166. Trạm Crafting bị phá hủy do tấn công sau khi chế tạo xong: thành phẩm chưa nhận rơi gần trạm (01/11/2026)

**[ĐÃ CHỐT — A]** Người dùng trả lời nguyên văn: “GDD câu 166: A”. Nếu **Zimbo hoặc Player dùng đòn tấn công phá hủy trạm Crafting sau khi công việc đã hoàn tất, trong lúc trạm vẫn còn thành phẩm chưa được nhận**, thì **toàn bộ thành phẩm chưa nhận rơi xuống đất gần vị trí trạm bị phá hủy**. Không tự động chuyển thành phẩm vào Player Inventory; không xóa/mất những thành phẩm còn ở trạm. Nếu Player đã nhận một phần thành phẩm, chỉ số **chưa nhận** còn lại rơi xuống đất.

**[PHÂN BIỆT CÁC TRƯỜNG HỢP]** Khi trạm **đang chế tạo** bị phá hủy do tấn công, nguyên liệu trong các ô Crafting rơi toàn bộ gần trạm theo §165; đó **không** phải thành phẩm chế tạo xong. Khi trạm **đã chế tạo xong** và bị phá hủy, thành phẩm chưa nhận rơi toàn bộ gần trạm theo §166. Việc **tháo dỡ chủ động** khi còn thành phẩm cũng làm thành phẩm chưa nhận rơi đất (§159), nhưng quy tắc thu hồi **vật phẩm trạm nguyên vẹn khi tháo dỡ** (§161) **không tự động áp dụng** khi trạm bị phá hủy do sát thương. Trạm đang còn nguyên có thể cho Player nhận thành phẩm từng phần (§151).

**[CHƯA CHỐT]** Chính vật phẩm trạm Crafting khi bị phá hủy bởi tấn công có biến mất, rơi nguyên vẹn hoặc hoàn một phần nguyên liệu chế tạo không; vị trí rơi chính xác, phân stack/pickup, Save/Load/Chunk, loại sát thương và HP trạm. Vẫn giữ hiển thị icon vật phẩm và thanh tiến độ trực tiếp trên khối trong lúc Crafting đang chạy (§164). Đây là thiết kế V1, **chưa code hoặc kiểm thử Unity**.

**[Q167 ĐÃ TRẢ LỜI — XEM §167]** Chọn B: nếu trạm Crafting bị phá hủy do tấn công, bản thân vật phẩm trạm nguyên vẹn rơi gần vị trí bị phá hủy, có thể nhặt và đặt lại. Q168 hỏi về tình trạng/độ bền khi đặt lại trạm đã bị phá hủy.

**Trạng thái:** GDD v0.155 chưa đạt v1.0; chỉ cập nhật GDD và Project Context trên nhánh `ai-context`, không sửa `main`, code Unity, asset hoặc roadmap.


## 167. Trạm Crafting bị tấn công phá hủy rơi lại nguyên vẹn vật phẩm trạm (01/11/2026)

**[ĐÃ CHỐT — B]** Người dùng trả lời nguyên văn: “GDD câu 167: B”. Khi **trạm Crafting bị phá hủy bởi đòn tấn công của Zimbo hoặc Player** (§164), **bản thân trạm rơi xuống đất dưới dạng vật phẩm trạm Crafting nguyên vẹn**, gần vị trí trạm vừa bị phá hủy. Player **có thể nhặt vật phẩm trạm và đặt lại** ở vị trí hợp lệ. Không xóa vĩnh viễn vật phẩm trạm, cũng không chỉ trả một phần nguyên liệu đã dùng để Craft trạm.

**[PHÂN BIỆT §§158–166]** Nếu Player **chủ động tháo dỡ** trạm, vật phẩm trạm được hoàn nguyên vẹn và xử lý theo dung lượng Inventory (§§161–162). Nếu trạm **bị phá hủy do tấn công**, vật phẩm trạm **rơi đất gần vị trí bị phá hủy** (§167), không tự vào Inventory. Nguyên liệu còn ở các ô khi công việc chưa xong **rơi toàn bộ** gần trạm (§165); thành phẩm đã xong nhưng chưa nhận **rơi toàn bộ** gần trạm (§166). Nguyên liệu, thành phẩm và vật phẩm trạm **là ba loại vật phẩm khác nhau**, cần bảo toàn cả ba theo điều kiện thực tế; không nhập nhằng quy tắc tháo dỡ và phá hủy.

**[CHƯA CHỐT]** “Nguyên vẹn” ở đây xác định **loại vật phẩm trạm được thu hồi đầy đủ, có khả năng đặt lại**, chưa xác định **HP/độ bền khi đặt lại sau phá hủy**; cũng chưa chốt vị trí rơi chính xác, stack/pickup, Save/Load/Chunk, UI và tác động sát thương. Quyết định thiết kế V1, chưa code/test Unity.

**[Q168 ĐÃ TRẢ LỜI — XEM §168]** Người dùng chọn Khác: “ko có độ bền”. Không có cơ chế độ bền/trạng thái hỏng và không yêu cầu sửa chữa trước khi đặt lại. Q169 hỏi cách xác định số đòn cần để phá trạm dù không có độ bền.

**Trạng thái:** GDD v0.156 chưa phải v1.0. Chỉ cập nhật GDD và Project Context trên nhánh `ai-context`; không sửa `main`, code Unity, asset, prefab hoặc roadmap.


## 168. Không có độ bền sử dụng của trạm Crafting; phạm vi được đính chính ở §169 (01/11/2026)

**[ĐÃ CHỐT — KHÁC + GHI CHÚ]** Người dùng trả lời nguyên văn: **“GDD câu 168: Khác. Ghi chú: ko có độ bền”**. Đối với **trạm Crafting**, **không thiết kế hệ thống độ bền sử dụng/hao mòn theo thời gian hoặc số lần Crafting** của trạm/vật phẩm trạm như các phương án A/B/C trước đây đã giả định. **Đính chính theo §169:** quy tắc này **không phủ định độ bền chịu sát thương khi bị tấn công phá hủy**; hai khái niệm khác nhau. Không thêm cơ chế hao mòn độ bền, giá trị độ bền còn lại được giữ theo vật phẩm, trạng thái hỏng cần sửa chữa, hoặc yêu cầu phải sửa chữa trước khi đặt trạm trở lại. Không tự suy diễn người dùng đã chọn A “HP/độ bền hồi đầy”; lựa chọn Khác phủ nhận tiền đề độ bền.

**[GIỮ QUYẾT ĐỊNH TRƯỚC]** Theo §164, **Zimbo và Player đều có thể tấn công phá hủy trạm Crafting**. Theo §§165–167, trạm bị tấn công phá hủy khiến nguyên liệu Crafting đang chạy hoặc thành phẩm chưa nhận rơi đất theo trạng thái tương ứng, và **bản thân vật phẩm trạm nguyên vẹn rơi gần vị trí bị phá hủy để nhặt, đặt lại**. Trạm không có **độ bền sử dụng** không có nghĩa trạm miễn nhiễm đòn tấn công. **Theo ghi chú tại §169, độ bền chịu sát thương để phá hủy là loại riêng**, có thể được mô hình hóa bằng chỉ số chịu sát thương/HP công trình hoặc ngưỡng đòn đánh theo quyết định tiếp theo; không tự thêm cơ chế sửa chữa do hao mòn. Điều kiện tấn công, số đòn cần thiết và kỹ thuật xác nhận phá hủy sẽ được hỏi riêng. Giữ §164: khi đang Crafting, trên khối hiện icon vật phẩm và thanh thời gian/tiến độ **chế tạo**, không nhầm thanh này với thanh HP/độ bền.

**[CHƯA CHỐT]** Số đòn hoặc điều kiện cụ thể để trạm bị phá hủy; loại tấn công hợp lệ; chi tiết về pickup/đặt lại và lưu World/Chunk; không tự tạo cơ chế hồi HP, hao mòn, sửa chữa hoặc hệ thống độ bền mới. Đây mới là quyết định thiết kế V1, chưa triển khai hoặc kiểm thử Unity.

**[Q169 ĐÃ TRẢ LỜI — XEM §169]** Chọn B + ghi chú đính chính: độ bền sử dụng khác với độ bền khi phá hủy; trạm cần nhiều đòn hợp lệ để bị phá, nhưng không áp cơ chế hao mòn do sử dụng. Q170 sẽ làm rõ cách tính mức chịu sát thương/đòn đánh.

**Trạng thái:** GDD v0.157, chưa phải v1.0. Chỉ cập nhật GDD và Project Context trên nhánh `ai-context`; không sửa `main`, code Unity, prefab hoặc asset.


## 169. Trạm Crafting cần nhiều đòn mới bị phá; độ bền sử dụng khác độ bền chịu sát thương (01/11/2026)

**[ĐÃ CHỐT — B + GHI CHÚ ƯU TIÊN]** Người dùng trả lời nguyên văn: **“GDD câu 169: B. Ghi chú: độ bền sử dụng khác với độ bền lúc phá huỷ chứ.”** Chọn phương án B: trạm Crafting **không bị phá ngay sau một đòn tấn công hợp lệ thông thường**, mà cần **nhiều đòn tấn công hợp lệ** của Zimbo hoặc Player để bị phá hủy. Ngưỡng/giá trị cân bằng khi triển khai phải **chỉnh được trong Unity Inspector** theo nguyên tắc §77; chưa xác định con số mặc định.

**[ĐÍNH CHÍNH CÁCH HIỂU §168 — KHÔNG THAY ĐỔI LỜI USER]** Người dùng đã phân biệt hai khái niệm: **(1) độ bền sử dụng/hao mòn** của trạm hoặc vật phẩm trạm khi Crafting/đặt lại — **không có** theo câu 168; **(2) độ bền chịu sát thương/phá hủy** khi trạm bị Zimbo hoặc Player tấn công — **là cơ chế riêng, không bị loại bỏ bởi câu 168**, và cần đủ nhiều đòn theo câu 169. Đừng đồng nhất câu “ko có độ bền” của Q168 với việc trạm không thể có sức chịu đựng trước đòn đánh. Ghi chú của Q169 có ưu tiên khi diễn giải Q168; không tự hiểu phương án B là bắt buộc đếm số hit thuần túy **và cấm chỉ số chịu sát thương/HP**, vì người dùng đã làm rõ hai loại độ bền khác nhau.

**[CÁC ĐIỂM ĐÃ CHỐT KHÔNG ĐỔI]** Cả Zimbo và Player có thể tấn công phá trạm (§164); nếu phá trong lúc đang Crafting, toàn bộ nguyên liệu trong ô rơi gần trạm (§165); nếu sau khi chế tạo xong còn thành phẩm, toàn bộ thành phẩm chưa nhận rơi gần trạm (§166); bản thân vật phẩm trạm nguyên vẹn rơi gần nơi phá hủy và có thể nhặt, đặt lại (§167). Không có cơ chế hao mòn do sử dụng, không yêu cầu sửa chữa vật phẩm trạm trước khi đặt lại chỉ vì từng bị phá hủy (§168). Icon vật phẩm và thanh tiến độ trên khối là **tiến độ Crafting**, không phải mặc định thanh sức chịu sát thương (§164).

**[CHƯA CHỐT]** Số đòn cụ thể, độ bền chịu sát thương có dạng số hit cố định hay HP bị trừ theo lượng damage, nguồn đòn hợp lệ, thời điểm/tốc độ hồi chỉ số chịu sát thương (nếu có), hiển thị thanh sức chịu sát thương, Save/Load/Chunk và hiệu ứng. Không tự thêm độ bền sử dụng.

**[Q170 CHƯA TRẢ LỜI]** Đối với **độ bền chịu sát thương để phá hủy trạm Crafting** (khác độ bền sử dụng, theo Q169), game tính tác động của các đòn đánh thế nào? **A. Mỗi đòn hợp lệ tính một lần trúng, không phân biệt sát thương; trạm vỡ khi đủ số lần trúng (chỉnh trong Inspector)**; **B. Trạm có lượng HP/sức chịu sát thương riêng; từng đòn trừ theo sát thương thực tế của Zimbo hoặc vũ khí Player, phá khi lượng này về 0 (chỉnh trong Inspector)**; **C. Có nhiều mức tác động theo loại đòn đánh (nhẹ/nặng hoặc nguồn tấn công), thông số và quy tắc chốt sau**; hoặc **Chưa quyết định / Khác / Ghi chú**. Cả ba phương án không tạo độ bền hao mòn do sử dụng.

**Trạng thái:** GDD v0.158 chưa đạt v1.0; chỉ cập nhật GDD và Context trên nhánh `ai-context`, không sửa `main`, gameplay hoặc asset Unity.


## 170. Trạm Crafting có HP chịu sát thương riêng, giảm theo sát thương thực tế (01/11/2026)

**[ĐÃ CHỐT — B]** Người dùng trả lời nguyên văn: “GDD câu 170: B”. Trạm Crafting có **HP/sức chịu sát thương riêng**. Khi trạm bị **đòn tấn công hợp lệ của Zimbo hoặc Player**, HP trạm giảm theo **lượng sát thương thực tế của đòn đánh**, không phải mỗi hit mặc định trừ một điểm hoặc dùng bộ đếm số lần trúng cố định. **Khi HP trạm về 0, trạm bị phá hủy**.

**[PHÂN BIỆT ĐỘ BỀN]** HP chịu sát thương khi bị tấn công **khác hoàn toàn độ bền sử dụng**; trạm **không bị hao mòn vì chế tạo/hoạt động bình thường** theo §§168–169. Giữ mục tiêu cân bằng của §169 rằng **trạm thường cần nhiều đòn hợp lệ để bị phá**, nhưng Q170 không đặt một ngưỡng số hit bắt buộc độc lập với HP: kết quả phụ thuộc vào HP và lượng sát thương từng đòn. **HP tối đa và các số cân bằng liên quan phải điều chỉnh được trong Unity Inspector** theo §77; chưa chốt trị số mặc định, công thức giảm damage bổ sung, giáp/kháng hay loại đòn hợp lệ cụ thể.

**[KHÔNG THAY ĐỔI §§164–167]** Zimbo và Player đều có thể tấn công phá trạm. Nếu đang chế tạo mà trạm bị phá, toàn bộ nguyên liệu còn ở ô Crafting rơi gần trạm (§165). Nếu công việc đã hoàn tất, thành phẩm chưa nhận rơi gần trạm (§166). Bản thân vật phẩm trạm nguyên vẹn rơi gần vị trí bị phá để Player nhặt và đặt lại (§167). Icon vật phẩm và thanh tiến độ trên khối khi chế tạo (§164) là **tiến độ Crafting**, không mặc định là thanh HP trạm. Chưa code hoặc kiểm thử Unity.

**[CHƯA CHỐT]** HP hồi hay không hồi khi trạm bị thương nhưng chưa vỡ; nếu có thì điều kiện/cách hồi; giá trị HP khi tháo dỡ hoặc nhặt và đặt lại trạm đã bị phá; hiển thị HP, Save/Load qua Chunk/World và cân bằng cụ thể. Không tự chốt hành vi hồi HP chỉ từ chữ “vật phẩm trạm nguyên vẹn” ở §167.

**[Q171 CHƯA TRẢ LỜI]** Khi trạm Crafting còn đứng nhưng đã mất một phần HP vì bị tấn công, HP sẽ được hồi theo cách nào? **A. Không tự hồi khi còn đặt trong World**; **B. Tự hồi dần sau khi ngừng nhận sát thương**; **C. Player chủ động sửa chữa/khôi phục HP**; **D. Kết hợp tự hồi và sửa chữa chủ động**; hoặc **Chưa quyết định / Khác / Ghi chú**. Chỉ chọn một nguyên tắc, chưa gán nguyên liệu hay thời gian cụ thể.

**Trạng thái:** GDD v0.159 chưa đạt v1.0; chỉ cập nhật GDD và Project Context trên `ai-context`, không sửa `main`, gameplay hoặc asset Unity.


## 171. Player chủ động sửa chữa để khôi phục HP trạm Crafting, không tự hồi (01/11/2026)

**[ĐÃ CHỐT — C]** Người dùng trả lời nguyên văn: “GDD câu 171: C”. Khi **trạm Crafting còn tồn tại nhưng đã mất một phần HP do bị tấn công**, chỉ số HP **không tự phục hồi theo thời gian**; muốn khôi phục HP, **Player phải chủ động thực hiện việc sửa chữa/khôi phục**. Không chọn phương án tự hồi sau khi ngừng nhận sát thương (B), cũng không chọn kết hợp tự hồi và sửa chữa (D).

**[RANH GIỚI VỚI Q168–170]** Trạm **không mất độ bền sử dụng khi chế tạo** (§168); HP ở đây chỉ là **khả năng chịu sát thương khi bị tấn công** (§§169–170). Đòn hợp lệ của Zimbo/Player trừ HP theo sát thương thực tế và phá trạm khi HP về 0 (§170). Quyết định cần sửa chữa khi HP giảm **không tự biến thành yêu cầu sửa vật phẩm trạm đã rơi sau khi bị phá hủy**: §167 vẫn quy định vật phẩm trạm rơi nguyên vẹn để nhặt/đặt lại; HP sau khi đặt lại chưa chốt riêng.

**[BẢO TOÀN HỆ CRAFTING]** Trạm có thể bị cả Zimbo và Player tấn công (§164). Nếu phá hủy trong lúc Crafting, nguyên liệu đang nằm trong các ô rơi gần trạm (§165); nếu đã chế tạo xong, thành phẩm chưa nhận rơi gần trạm (§166); chính vật phẩm trạm rơi nguyên vẹn gần đó (§167). Icon và thanh tiến độ trên khối Crafting là **trạng thái công việc chế tạo**, chưa xác nhận thanh HP trạm. Đây là **thiết kế V1, chưa triển khai hoặc test Unity**.

**[CHƯA CHỐT]** Sửa chữa có tiêu hao nguyên liệu, vật phẩm sửa chuyên dụng, công cụ hay không; có cần thời gian/điều kiện đứng gần trạm hay không; mỗi lượt sửa hồi bao nhiêu HP; có cho sửa trong khi Crafting/đang bị tấn công không; HP sau tháo dỡ, rơi khi bị phá và đặt lại; hiển thị HP, Save/Load/Chunk. Những số cân bằng được chọn sau phải chỉnh trong Unity Inspector theo §77, không tự đặt giá trị mặc định lúc này.

**[Q172 CHƯA TRẢ LỜI]** Khi Player chủ động sửa trạm Crafting mất HP, **cần tiêu hao gì để sửa**? **A. Tiêu hao nguyên liệu Crafting thông thường**; **B. Tiêu hao vật phẩm sửa chữa chuyên dụng**; **C. Không tiêu hao vật phẩm/nguyên liệu**; **D. Kết hợp nguyên liệu với vật phẩm/công cụ sửa chữa**; hoặc **Chưa quyết định / Khác / Ghi chú**. Chỉ chốt loại chi phí/vật phẩm, chưa tự quyết thời gian sửa và số HP hồi.

**Trạng thái:** GDD v0.160 chưa đạt v1.0; chỉ ghi tài liệu AI trên `ai-context`, không sửa `main`, gameplay, prefab hoặc asset Unity.


## 172. Sửa HP trạm Crafting bằng nguyên liệu Crafting thông thường (01/11/2026)

**[ĐÃ CHỐT — A]** Người dùng trả lời nguyên văn: “GDD câu 172: A”. Khi Player **chủ động sửa chữa trạm Crafting đã mất HP do bị tấn công** (§171), thao tác sửa **tiêu hao nguyên liệu Crafting thông thường**. Ví dụ nguyên liệu có thể là gỗ, đá, kim loại tùy loại trạm; đây chỉ là các loại nguyên liệu minh họa trong lựa chọn A, **không phải danh sách bắt buộc hoặc công thức sửa chữa đã chốt**. Không mặc định bắt buộc vật phẩm sửa chữa chuyên dụng (B) hay kết hợp một dụng cụ chuyên dụng (D); không phải sửa miễn phí (C).

**[PHÂN BIỆT]** Trạm Crafting không hao mòn HP khi vận hành/chế tạo bình thường (§168); HP chỉ liên quan khả năng chịu sát thương khi bị Zimbo hoặc Player tấn công (§§169–170). HP trạm không tự hồi, chỉ được Player chủ động sửa (§171). Việc tiêu hao nguyên liệu để sửa **không làm thay đổi** quy tắc hoàn vật phẩm trạm nguyên vẹn sau khi bị phá (§167), và không suy ra cần sửa chữa vật phẩm trạm đã rơi trước khi đặt lại; trạng thái HP khi nhặt/đặt lại chưa chốt.

**[GIỮ NGUYÊN §§164–167]** Khi trạm bị phá trong lúc Crafting, nguyên liệu công việc còn ở các ô rơi gần trạm (§165); khi công việc đã xong, thành phẩm chưa lấy rơi gần trạm (§166); vật phẩm trạm nguyên vẹn rơi gần vị trí bị phá (§167). Icon vật phẩm và thanh tiến độ trên khối Crafting là trạng thái chế tạo, không mặc định là thanh HP. Đây là **thiết kế V1, chưa lập trình hoặc kiểm thử trong Unity**.

**[CHƯA CHỐT]** Loại nguyên liệu sửa cụ thể theo từng trạm, số lượng và tỉ lệ chi phí theo HP mất đi, thời gian/điều kiện sửa, lượng HP hồi, có cho sửa khi trạm đang chế tạo hoặc đang bị tấn công không, cách lưu HP khi Chunk unload/Save/Load, HP sau khi tháo dỡ hoặc nhặt đặt lại. Mọi con số cân bằng về sau phải chỉnh được trong Unity Inspector (§77).

**[Q173 CHƯA TRẢ LỜI]** Nguyên liệu Crafting thông thường dùng để sửa trạm phải được chọn theo quy tắc nào? **A. Cùng loại nguyên liệu đã dùng để chế tạo chính loại trạm đó** (chưa chốt số lượng); **B. Một bộ loại nguyên liệu sửa chung cho mọi trạm**, không phụ thuộc nguyên liệu xây trạm; **C. Mỗi loại trạm có công thức nguyên liệu sửa riêng**, có thể giống hoặc khác công thức xây trạm; hoặc **Chưa quyết định / Khác / Ghi chú**. Chưa xác định chi phí cụ thể hay số HP hồi.

**Trạng thái:** GDD v0.161 chưa đạt v1.0; chỉ cập nhật tài liệu AI trên nhánh `ai-context`, không sửa `main`, gameplay, prefab hoặc asset Unity.


## 173. Sửa trạm Crafting bằng đúng các loại nguyên liệu đã dùng để chế tạo trạm (01/11/2026)

**[ĐÃ CHỐT — A]** Người dùng trả lời nguyên văn: “GDD câu 173: A”. Khi Player **chủ động sửa chữa HP bị mất của một trạm Crafting**, **các loại nguyên liệu được dùng để sửa phải trùng với các loại nguyên liệu đã dùng trong công thức chế tạo chính loại trạm đó**. Đây là lựa chọn về **loại nguyên liệu**, chưa phải xác nhận **số lượng** nguyên liệu sửa bằng số lượng xây nguyên trạm, chưa xác nhận một vật liệu dùng để sửa được bao nhiêu HP. Không dùng một bộ nguyên liệu chung cho mọi trạm bất kể recipe (phương án B); không lập recipe sửa độc lập về loại nguyên liệu khác recipe trạm (phương án C).

**[KẾ THỪA §§168–172]** Trạm có HP riêng chịu sát thương thực tế khi bị Zimbo/Player tấn công, về 0 bị phá (§170); không có hao mòn do sử dụng/Crafting (§168); HP không tự hồi, Player phải chủ động sửa (§171); sửa tốn nguyên liệu Crafting thường (§172). Trường hợp trạm bị phá hoàn toàn vẫn áp dụng §§165–167 về nguyên liệu công việc đang chạy/thành phẩm chưa nhận/vật phẩm trạm nguyên vẹn rơi gần vị trí phá. Không tự suy ra HP khi nhặt và đặt lại vật phẩm trạm.

**[CHƯA CHỐT]** Lượng tiêu hao từng nguyên liệu, cách quy đổi giữa mức HP cần hồi và recipe chế tạo trạm, làm tròn số nguyên liệu, thao tác UI, thời gian sửa, trạng thái HP sau tháo/đặt lại hoặc sau bị phá, điều kiện cho phép sửa khi trạm đang Crafting và Save/Load/Chunk. Các giá trị số cân bằng phải chỉnh được Unity Inspector theo §77. Đây là thiết kế V1, **chưa code hoặc test Unity**.

**[Q174 CHƯA TRẢ LỜI]** Cách tính **số lượng nguyên liệu cần để sửa trạm** theo HP bị mất là gì? **A. Chi phí tỉ lệ với phần HP thiếu** (tính từ recipe chế tạo trạm, sau này chốt tỉ lệ và làm tròn); **B. Mỗi lần sửa tốn một lượng nguyên liệu cố định và hồi một lượng HP cố định** (có thể sửa nhiều lần); **C. Player chọn mức HP muốn hồi khi sửa và trả lượng nguyên liệu theo mức đã chọn**; hoặc **Chưa quyết định / Khác / Ghi chú**. Các ví dụ chỉ là phương án chưa chốt; không tự đặt số lượng hoặc % mặc định.

**Trạng thái:** GDD v0.162 chưa đạt v1.0; chỉ cập nhật GDD và Project Context trên `ai-context`, không sửa `main`, gameplay hoặc asset Unity.


## 174. Nguyên liệu sửa trạm theo tỉ lệ HP mất đi và làm tròn gần nhất (01/11/2026)

**[ĐÃ CHỐT — A + GHI CHÚ ƯU TIÊN]** Người dùng trả lời nguyên văn: “GDD câu 174: A. Ghi chú: theo phần trăm HP tương ứng với nguyên liệu chế tạo và làm tròn gần”. Theo đó, khi Player **chủ động sửa trạm Crafting đã bị mất HP nhưng chưa bị phá hủy**, chi phí sửa **tính theo phần trăm HP trạm đang thiếu**, tương ứng với **số lượng của từng loại nguyên liệu trong công thức chế tạo chính trạm** (§173), và **làm tròn gần nhất thành số nguyên cho từng loại nguyên liệu**. Ghi chú này xác định cả quan hệ tỉ lệ và quy tắc làm tròn; không thay bằng một chi phí cố định theo mỗi lần sửa.

**[QUY TẮC TÍNH ĐÃ CHỐT]** Với một loại nguyên liệu trong recipe trạm:
- `Tỉ lệ HP thiếu = (MaxHP − CurrentHP) / MaxHP` (chỉ áp dụng khi MaxHP hợp lệ và trạm còn tồn tại).
- `Lượng nguyên liệu sửa (trước làm tròn) = Lượng nguyên liệu chế tạo trạm của loại đó × Tỉ lệ HP thiếu`.
- `Lượng nguyên liệu phải trả = làm tròn về số nguyên gần nhất (Lượng nguyên liệu sửa trước làm tròn)` theo **từng** loại nguyên liệu; không làm tròn tổng chung các loại nguyên liệu và không nhân thêm một hệ số giá sửa chưa được người dùng chọn.

**[VÍ DỤ MINH HỌA, KHÔNG PHẢI RECIPE TRẠM ĐÃ CHỐT]** Một trạm giả định có **MaxHP = 100, CurrentHP = 60** nên thiếu **40% HP**, recipe giả định là **10 gỗ, 6 đá, 3 kim loại**. Nguyên liệu sửa tính ra lần lượt **4 gỗ**, **2,4 đá → làm tròn gần thành 2 đá**, **1,2 kim loại → làm tròn gần thành 1 kim loại**. Đây chỉ là ví dụ giúp diễn giải công thức; **không gán HP hoặc recipe này làm mặc định cho trạm nào**.

**[GIỚI HẠN CHƯA CHỐT]** Nếu kết quả chính xác nằm giữa hai số nguyên (ví dụ **2,5**), người dùng mới nói “làm tròn gần”, **chưa chọn quy tắc hòa** cho riêng sửa trạm (lên/xuống/về số chẵn). Không tự mượn quy tắc half-to-even ở §70 vốn đã được chọn **riêng cho thanh toán xây HouseCell**. Chưa chốt thao tác và thời gian sửa, sửa một phần hay toàn bộ HP trong mỗi lần, điều kiện đủ nguyên liệu khi chỉ có một phần, trường hợp chi phí rất nhỏ làm tròn về 0, HP sau tháo/nhặt/đặt lại, UI, Save/Load/Chunk. Các số cân bằng nếu cần phải chỉnh được qua Unity Inspector (§77).

**[GIỮ NGUYÊN]** Trạm không có hao mòn khi sử dụng (§168); HP giảm theo sát thương thật khi Zimbo hoặc Player tấn công (§170), **không tự hồi** mà cần Player chủ động sửa (§171); sửa sử dụng **nguyên liệu Crafting thông thường** (§172), cùng loại với nguyên liệu chế tạo trạm (§173). Khi trạm bị phá hủy, xử lý nguyên liệu công việc, thành phẩm và vật phẩm trạm nguyên vẹn theo §§165–167. Đây là **thiết kế V1, chưa lập trình hoặc kiểm thử Unity**.

**[Q175 CHƯA TRẢ LỜI — ƯU TIÊN GDD v1.0]** Không tiếp tục hỏi edge case sửa trạm ngay lúc này. Chuyển sang **câu hỏi chiến lược về vòng lặp hoạt động mỗi phiên chơi trong World**: trong một lần mở World để chơi (không có sự kiện Blood Moon), Player có một hoạt động trung tâm được ưu tiên hay được tự do chọn giữa khám phá/loot, chiến đấu/XP, thu thập/crafting/xây nhà và sinh tồn mà không có thứ tự bắt buộc? Phương án minh họa: A. trọng tâm khám phá/loot; B. trọng tâm chiến đấu/XP; C. trọng tâm thu thập/crafting/xây dựng; D. tự do chọn hoạt động, không có một hoạt động trung tâm bắt buộc; hoặc Chưa quyết định/Khác/Ghi chú. Đây là câu về **trọng tâm phiên chơi**, không thay đổi sandbox không có kết thúc bắt buộc (§107), không tự biến ví dụ thành quyết định.

**Trạng thái:** GDD v0.163 chưa đạt v1.0; chỉ cập nhật GDD và Project Context trên `ai-context`, không sửa `main`, gameplay hoặc asset Unity.


## 175. Phiên chơi tập trung chiến đấu, XP, nâng cấp và sống sót càng lâu càng tốt (01/11/2026)

**[ĐÃ CHỐT — B + GHI CHÚ ƯU TIÊN]** Người dùng trả lời nguyên văn: “GDD câu 175: B. Ghi chú: kèm sinh tồn sống sót càng lâu càng tốt”. Theo đó, trong **mỗi phiên vào World** (không chỉ riêng đợt Blood Moon), **trọng tâm là chiến đấu với Zimbo, nhận XP, lên cấp và nhận nâng cấp**. Đồng thời, hoạt động chiến đấu phải đi **cùng hệ thống sinh tồn**: người chơi tìm cách **sống sót càng lâu càng tốt**, không chỉ tiêu diệt quái và nhận XP như một game đấu trường tách rời yếu tố sinh tồn. **Ghi chú “kèm sinh tồn” là phần không thể bỏ qua** của lựa chọn B.

**[VÒNG LẶP CỐT LÕI — TỔNG HỢP TỪ CÁC QUYẾT ĐỊNH ĐÃ DUYỆT]** Đối phó Zimbo → nhận XP khi tiêu diệt Zimbo (§107) → lên cấp/nhận thẻ nâng cấp → tăng khả năng sống sót và tiếp tục chiến đấu trong World. Song song, Player phải quản lý **đói/khát bắt buộc** (§112) với các cơ chế mất HP/giảm tốc/tối màn khi cạn (§127), tìm thức ăn/nước, Loot, vật phẩm hồi phục, chế tạo hoặc xây dựng để duy trì sinh tồn và chuẩn bị cho thử thách; thế giới có ngày/đêm, thời tiết (§119) và Blood Moon (§116). **Các hoạt động hỗ trợ không bắt buộc phải diễn ra theo một thứ tự cứng**.

**[GIỮ NGUYÊN SANDBOX VÀ V1]** Game vẫn là **sinh tồn Sandbox thế giới mở, không có đoạn kết hoặc nhiệm vụ kết thúc bắt buộc** (§§107,113). “Sống sót càng lâu càng tốt” là mục tiêu trải nghiệm, **không tự động xác nhận** cần bảng kỷ lục, thanh đếm thời gian, tăng khó vô hạn, xóa World khi chết hay permadeath. **Hậu quả Player chết phụ thuộc mức khó định sẵn** (§§108–109), chi tiết sẽ chốt riêng. HouseCell, Crafting rộng, Loot và khám phá thuộc thiết kế V1 theo các mục đã duyệt, **không bị loại bỏ** bởi việc chọn chiến đấu làm trọng tâm. Multiplayer vẫn sau V1 (§110).

**[CHƯA CHỐT]** Cách khiến World tạo thách thức khi Player sinh tồn lâu hơn; mối quan hệ với thời gian/ngày, cấp Player, từng khu vực và Blood Moon; bảng thời gian/kỷ lục nếu có; cách hồi sinh/hậu quả chết theo từng preset; thông số và nội dung cụ thể. Không coi quyết định này là đã code/test Unity.

**[Q176 CHƯA TRẢ LỜI — ƯU TIÊN THIẾT KẾ V1.0]** Điều gì tạo **độ khó tăng dần khi Player cố gắng sống sót nhiều ngày** trong World? **A. Mức nguy hiểm của Zimbo tăng dần theo ngày/thời gian sống trong World**; **B. Mức nguy hiểm chủ yếu tăng đột biến trong các kỳ Blood Moon**, giữa hai lần ít/không tăng dài hạn; **C. Độ khó chủ yếu theo sức mạnh/cấp Player, không phụ thuộc số ngày**; **D. Kết hợp tăng áp lực theo ngày và các đỉnh nguy hiểm Blood Moon**; hoặc **Chưa quyết định / Khác / Ghi chú**. Đây mới là hỏi cơ chế cấp cao, **không** tự đặt tốc độ tăng, giá trị hay khoảng ngày cụ thể.

**Trạng thái:** GDD v0.164 chưa đạt v1.0; chỉ cập nhật GDD và Project Context trên `ai-context`, không sửa `main`, code gameplay, prefab hoặc asset Unity.


## 176. Độ nguy hiểm Zimbo tăng theo thời gian sống, Blood Moon là đỉnh thử thách (01/11/2026)

**[ĐÃ CHỐT — D]** Người dùng trả lời nguyên văn: “GDD câu 176: D”. Zimbo.exe dùng **kết hợp hai lớp tiến triển độ khó** trong cùng một World: **(1) theo số ngày/thời gian Player đã sinh tồn trong World, Zimbo dần nguy hiểm hơn**; **(2) mỗi kỳ Blood Moon tạo một đỉnh nguy hiểm nổi bật**, vượt nhịp sinh tồn/chiến đấu của những ngày bình thường. Đây là phương án D được lựa chọn, **không phải chỉ tăng nguy hiểm trong Blood Moon** (B) và **không coi độ khó chủ yếu tăng theo cấp Player** (C).

**[TƯƠNG QUAN VỚI GAMEPLAY]** Giữ trọng tâm phiên chơi §175: chiến đấu Zimbo → nhận XP → nâng cấp sức mạnh, kết hợp ăn uống/sinh tồn để **sống sót càng lâu càng tốt**. Độ khó tăng theo ngày tạo thách thức dài hạn khi người chơi sống lâu; Blood Moon đánh dấu những cao điểm thử thách. Các hoạt động khám phá, Loot, chế tạo và HouseCell vẫn giúp Player chuẩn bị/ứng phó; không tạo nhiệm vụ hay kết thúc Sandbox bắt buộc (§§107,113,175). Ngày/đêm, thời tiết vẫn thuộc phạm vi V1 (§119).

**[CHƯA CHỐT]** Chưa quyết định **độ nguy hiểm tăng bằng yếu tố nào** (số lượng Zimbo, máu/sát thương/tốc độ, loại Zimbo mới, AI hoặc phối hợp), theo ngày World hay thời gian sinh tồn tích lũy chính xác trong tình huống chết/hồi sinh, đường cong tăng khó, tần suất/lịch Blood Moon, độ mạnh của từng kỳ, trần tăng khó, các thông số cho từng preset. Các thông số cân bằng số khi được chọn phải chỉnh trong Unity Inspector (§77). Không mặc định hệ thống đã code hoặc test Unity.

**[Q177 CHƯA TRẢ LỜI — ƯU TIÊN GDD v1.0]** Khi **Player chết** trong World với **các mức độ khó định sẵn** (§§108–109), **World và các công trình đã xây** được xử lý ra sao? **A. Mọi mức độ khó đều giữ nguyên World/công trình; hậu quả chết chỉ áp lên Player và tiến trình liên quan**; **B. Mức khó cao nhất có thể mất World/công trình, còn các mức dễ hơn thì giữ lại**; hoặc **Chưa quyết định / Khác / Ghi chú**. Chỉ chốt nguyên tắc bảo toàn World; chưa quyết định mất item/XP, điểm hồi sinh, số lượng preset và luật save cụ thể.

**Trạng thái:** GDD v0.165 chưa đạt v1.0; chỉ ghi tài liệu AI trên nhánh `ai-context`, không sửa `main`, code gameplay hoặc asset Unity.


## 177. Player chết giữ nâng cấp từ level; đồ và vũ khí rơi ở chỗ chết; hồi sinh ngẫu nhiên ở xa (01/11/2026)

**[ĐÃ CHỐT — KHÁC + GHI CHÚ ƯU TIÊN]** Người dùng trả lời nguyên văn: “GDD câu 177: Khác. Ghi chú: khi player chết các nâng cấp do level sẽ giữ nguyên nhưng đồ và vũ khí sẽ rơi ở chỗ chết và sẽ hồi sinh ở 1 nơi ngẫu nhiên cách xa chỗ cũ”. **Lời ghi chú này là quyết định thiết kế chính**, không tự diễn giải thành phương án A hoặc B của câu hỏi Q177 ban đầu.

**[QUY TẮC CHẾT / HỒI SINH ĐÃ CHỐT]**
1. **Giữ các nâng cấp đã nhận do lên level**: những nâng cấp từ tiến trình lên cấp vẫn có hiệu lực sau khi Player chết và hồi sinh. **Không đồng nhất điều này với việc giữ nguyên level hiện tại hoặc số XP đã tích lũy**; hai yếu tố đó chưa được quyết định riêng. Cũng chưa chốt quy tắc đối với thẻ hiếm nhặt được ngoài thế giới nếu không phải nâng cấp nhận từ level (§107).
2. **Đồ và vũ khí rơi tại nơi Player chết**: các vật phẩm/đồ và vũ khí được người dùng nói tới **không được Player mang theo khi hồi sinh**, mà **rơi tại vị trí chết**. Chưa chốt chi tiết những slot/loại trang bị đặc biệt có ngoại lệ không, cách gộp stack, thời gian tồn tại, lưu qua Chunk unload/Save/Load và cơ chế tìm/nhặt lại; không tự mặc định bị xóa vĩnh viễn hoặc tự trả về Inventory.
3. **Hồi sinh ở một địa điểm ngẫu nhiên cách xa nơi chết**: Player không mặc định hồi sinh ngay chỗ chết hoặc tại điểm spawn ban đầu. Khoảng cách “cách xa” chưa được định lượng; cách kiểm tra vị trí hồi sinh an toàn/hợp lệ, ranh giới World, điều kiện tránh địch và cách chọn điểm ngẫu nhiên chưa chốt.

**[PHÂN BIỆT VỚI CÂU HỎI WORLD / ĐỘ KHÓ]** Q177 ban đầu hỏi **World và công trình đã xây được giữ hay mất khi chết**, nhưng ghi chú của người dùng chỉ xác nhận nâng cấp từ level, đồ/vũ khí rơi và vị trí hồi sinh. **Tại thời điểm trả lời Q177, chưa có lời xác nhận trực tiếp** về World, HouseCell, Crafting station và các công trình; **§178 sau đó đã chốt giữ nguyên tất cả ở mọi mức độ khó**. Không suy ngược quyết định Q178 từ việc đồ rơi gần chỗ chết. GDD §§108–109 đã chốt **có các preset độ khó định sẵn và hậu quả chết có thể phụ thuộc mức độ khó**, nhưng chưa có lời chỉ rõ Q177 áp dụng cho tất cả preset hay có ngoại lệ. Không tự đặt quy tắc permadeath/reset Save.

**[LIÊN HỆ CORE LOOP]** Giữ định hướng §175: chiến đấu nhận XP/nâng cấp đồng thời sinh tồn càng lâu càng tốt, và §176: Zimbo nguy hiểm dần theo ngày, Blood Moon là đỉnh thử thách. Sau khi chết, các nâng cấp từ lên level là tiến triển được giữ; việc rơi đồ/vũ khí và hồi sinh xa tạo áp lực tìm lại tài nguyên. **Đây là thiết kế**, không xác nhận tính năng đã code hoặc test trong Unity.

**[Q178 ĐÃ TRẢ LỜI — XEM §178]** Người dùng chọn **A**: mọi mức độ khó đều giữ nguyên World, HouseCell, trạm Crafting và công trình/vật thể đã đặt sau khi Player chết. Không tự tạo ngoại lệ xóa World cho độ khó cao. Q179 tiếp tục làm rõ XP và level khi chết, không hỏi lại luật giữ World hoặc rơi đồ.

**Trạng thái:** GDD v0.166 chưa đạt v1.0; chỉ cập nhật GDD và Project Context trên `ai-context`, không sửa `main`, gameplay, prefab hoặc asset Unity.


## 178. Player chết luôn giữ nguyên World và công trình ở mọi mức độ khó (01/11/2026)

**[ĐÃ CHỐT — A]** Người dùng trả lời nguyên văn: “GDD câu 178: A”. **Player chết và hồi sinh không làm mất, xóa hay reset World cùng các công trình đã xây/đặt**, ở **mọi mức độ khó**. Bao gồm **nhà HouseCell, trạm Crafting và những công trình/vật thể đã được đặt trong World**, vốn **giữ nguyên tại vị trí trước lúc chết**. Không có ngoại lệ mất World/công trình ở độ khó cao nhất theo lựa chọn B. Đây là quy tắc bảo toàn World khi Player chết, không tự cho rằng mọi loại vật thể đều bất tử trước các hình thức tác động khác như tấn công, tháo dỡ hoặc phá hủy đã chốt riêng.

**[GHÉP VỚI §177]** Khi chết, Player **giữ các nâng cấp nhận từ việc lên level**, **đồ và vũ khí rơi tại nơi chết**, và Player **hồi sinh tại một vị trí ngẫu nhiên cách xa**. World và công trình vẫn tồn tại, vì vậy việc hồi sinh xa **không tự dịch chuyển hoặc xóa công trình**, cũng không tự chuyển đồ đã rơi vào Inventory. Giữ các quy tắc về Crafting, HouseCell, Loot và Save theo các mục đã quyết định; tiến độ Crafting đang chạy và trạng thái World qua lúc chết cần xử lý theo đặc tả Save/Load sau, chưa tự suy ra một ngoại lệ mới.

**[RANH GIỚI VỚI ĐỘ KHÓ]** §108 đã xác nhận hậu quả chết có thể **khác nhau giữa các preset độ khó**, nhưng **Q178 loại riêng khả năng xóa/mất World hoặc công trình do chết ở mọi preset**. Những hậu quả khác (XP, level hiện tại, vật phẩm đặc biệt, tình trạng hồi sinh, hình phạt) chưa được chốt đầy đủ. Không tự diễn giải “giữ World” thành tất cả Player stat đều giữ nguyên.

**[CHƯA CHỐT]** Số lượng/tên preset, trạng thái các thẻ hiếm không phải nâng cấp từ level, vị trí hồi sinh hợp lệ/khoảng cách, vòng đời đồ rơi, chi tiết Save/Load và các quy tắc chết khác. **§179 đã chốt giữ cả level hiện tại và XP đang tích lũy** sau chết. Không tự coi đây là tính năng đã code hoặc kiểm thử Unity.

**[Q179 ĐÃ TRẢ LỜI — XEM §179]** Chọn A: Player chết vẫn **giữ nguyên cả level hiện tại và phần XP đang tích lũy tới level tiếp theo**. Việc giữ nâng cấp đã nhận từ level (§177), thả đồ/vũ khí và hồi sinh xa (§177), giữ World/công trình (§178) tiếp tục giữ nguyên. Q180 chuyển sang đặc trưng/bản sắc game để hoàn thiện GDD v1.0.

**Trạng thái:** GDD v0.167 chưa đạt v1.0; chỉ cập nhật GDD và hồ sơ AI trên nhánh `ai-context`, không sửa `main`, code gameplay, prefab hoặc asset Unity.


## 179. Player chết vẫn giữ level và XP đang tích lũy (01/11/2026)

**[ĐÃ CHỐT — A]** Người dùng trả lời nguyên văn: “GDD câu 179: A”. Khi Player chết và hồi sinh, **level hiện tại được giữ nguyên** và **toàn bộ XP đang tích lũy để đạt level tiếp theo cũng được giữ nguyên**, không trừ, đặt về 0 hoặc reset level vì sự kiện chết. Ví dụ minh họa: Player đang ở level 8, tích lũy được một phần XP để lên level 9, sau khi hồi sinh vẫn ở level 8 và giữ đúng phần XP tích lũy đó; không coi số level trong ví dụ là mức mặc định hay một công thức XP đã chốt.

**[KẾT HỢP §§177–178]** Cái chết **không làm mất nâng cấp nhận được từ việc lên level** (§177), **không làm mất level/XP** (§179), nhưng **đồ và vũ khí Player mang theo rơi ở vị trí chết**, và Player **hồi sinh ngẫu nhiên cách xa chỗ chết** (§177). **World và nhà HouseCell, trạm Crafting cùng công trình/vật thể đã đặt vẫn ở vị trí cũ** trong mọi mức độ khó (§178). Đồ rơi không được tự đem theo khi hồi sinh; vật phẩm rơi và công trình trong World là hai phạm trù khác nhau.

**[RANH GIỚI VỚI PRESET ĐỘ KHÓ]** §§108–109 vẫn xác nhận các mức độ khó định sẵn có thể mang hậu quả chết khác nhau, nhưng **không tự áp dụng ngoại lệ làm mất level/XP** cho Q179. Vẫn chưa chốt các hậu quả **khác** theo từng preset, tình trạng thẻ hiếm không phải nâng cấp từ level, số lượng/tên preset, cách nhặt lại đồ, thời gian tồn tại của đồ rơi, điều kiện/cự ly hồi sinh và UI/Save/Load.

**[ƯU TIÊN V1.0]** GDD còn cần chốt bản sắc/điểm khác biệt, những trụ cột chính và phạm vi nội dung để trở thành GDD v1.0. Không kéo dài chuỗi hỏi chi tiết nhỏ về level/XP chết ngay sau khi đã thống nhất nguyên tắc.

**[Q180 ĐÃ TRẢ LỜI — XEM §180]** Người dùng chọn D: kết hợp **cả ba đặc trưng** là bản sắc Zimbo.exe, không chọn một USP độc tôn. Q181 chuyển sang phạm vi NPC Game V1 và vai trò NPC nếu có; không thêm hệ nhiệm vụ trái §113.

**Trạng thái:** GDD v0.168 chưa đạt v1.0; chỉ cập nhật tài liệu AI trên nhánh `ai-context`, không sửa `main`, code gameplay hoặc asset Unity.


## 180. Bản sắc Zimbo.exe kết hợp cả ba đặc trưng: chiến đấu, sinh tồn và khám phá/xây dựng (01/11/2026)

**[ĐÃ CHỐT — D]** Người dùng trả lời nguyên văn: “GDD câu 180: D”. Zimbo.exe cần được nhận diện qua **sự kết hợp của cả ba nhóm đặc trưng quan trọng**, không ưu tiên một nhóm trở thành bản sắc độc tôn hay coi hai nhóm còn lại là tính năng phụ có thể loại bỏ:
1. **Chiến đấu và nâng cấp:** Player **ngắm/bắn thủ công**, tiêu diệt Zimbo nhận XP, lên level và nhận nâng cấp/thẻ sức mạnh (theo §107).
2. **Sinh tồn lâu dài:** cố gắng **sống sót càng lâu càng tốt**, quản lý sinh tồn và chống Zimbo ngày càng nguy hiểm theo ngày, với những đợt Blood Moon là đỉnh thử thách (§§112,116,127,175–176).
3. **Thế giới mở và xây dựng:** **khám phá, Loot, thu thập, Crafting và xây dựng HouseCell** trong World mở (theo §§111,118,122–123).

**[PHÂN BIỆT BẢN SẮC VÀ VÒNG LẶP PHIÊN CHƠI]** §175 đã chọn **chiến đấu + XP/nâng cấp kèm sinh tồn sống lâu** là trọng tâm hoạt động trong phiên. §180 chọn **cả ba nhóm cùng quan trọng trong bản sắc toàn game**. Hai điều không mâu thuẫn: không có nghĩa Player bắt buộc chia đều từng phút cho ba loại hoạt động, và không suy ra từng hệ thống đã lập trình xong. Quyết định Q180 **không thay đổi** game Sandbox không có kết thúc bắt buộc, V1 không có hệ nhiệm vụ (§§107,113), PC chơi đơn V1/multiplayer sau V1 (§110), hay các quyết định Save/Load, HouseCell và Crafting đã ghi.

**[TRỤ CỘT THIẾT KẾ]** Ba nhóm ở trên là **khung trụ cột nhận diện đã chốt theo lựa chọn D**. Câu giới thiệu ngắn/elevator pitch, thông điệp quảng bá, phong cách UI/âm thanh cụ thể, đối tượng người chơi và danh mục nội dung của V1 vẫn có thể cần định nghĩa rõ thêm để hoàn thiện GDD v1.0. Không tự công bố thành công hay chứng minh game khác biệt hoàn toàn trên thị trường. Chưa code/test tất cả cơ chế này trong Unity.

**[Q181 ĐÃ TRẢ LỜI — XEM §181]** Người dùng chọn A: Game V1 **không có NPC**. Q182 chuyển sang hướng trình bày HUD và UI cho Game V1; không tự thêm NPC/hệ nhiệm vụ.

**Trạng thái:** GDD v0.169 chưa đạt v1.0; chỉ cập nhật GDD và Project Context trên `ai-context`, không sửa `main`, code gameplay, prefab hoặc asset Unity.


## 181. Game V1 không có NPC (01/11/2026)

**[ĐÃ CHỐT — A]** Người dùng trả lời nguyên văn: “GDD câu 181: A”. **Game V1 không có hệ thống NPC**. Không cần đưa vào V1 các NPC chỉ làm bối cảnh/trang trí, NPC trao đổi/mua bán/tương tác hỗ trợ sinh tồn hay NPC giao nhiệm vụ. Giữ quyết định độc lập ở §113: **Game V1 không có hệ thống nhiệm vụ**, dù nhiệm vụ đến từ NPC hay nguồn khác. **Zimbo là hệ kẻ địch** được chốt ở §§6,117, không bị loại bỏ do lựa chọn “không NPC”.

**[PHẠM VI V1]** Quyết định này giúp tập trung V1 vào **ba nhóm trụ cột nhận diện đã chốt (§180)**: chiến đấu và nâng cấp, sinh tồn dài hạn, khám phá/Loot/Crafting/HouseCell trong World mở. Không thêm cơ chế thương nhân hoặc tiền tệ chỉ vì một phương án NPC từng được đề xuất. Không tự suy ra những bản phát hành **sau V1** tuyệt đối không được có NPC; chỉ khóa phạm vi của Game V1. Không đồng nhất đây là tính năng đã code/test Unity.

**[CÁC MỤC CÒN CẦN CHỐT ĐỂ ĐẠT GDD v1.0]** Tiếp tục làm rõ UI/UX, nội dung Zimbo/challenge ở cấp thiết kế, Save/Load và tiêu chí hoàn thành/phát hành V1 thay vì hỏi thêm chi tiết nhỏ về NPC không thuộc V1. Các giá trị cân bằng khi được quyết định phải chỉnh được ở Unity Inspector (§77).

**[Q182 ĐÃ TRẢ LỜI — XEM §182]** Chọn A: **HUD tối giản**, giữ thông tin thiết yếu thường trực; xem chi tiết qua menu. **Q183** chuyển sang môi trường/chủ đề chính của Game V1 (§120), không hỏi sâu các thành phần HUD ở giai đoạn này.

**Trạng thái:** GDD v0.170 chưa đạt v1.0; chỉ cập nhật GDD và Project Context trên `ai-context`, không sửa `main`, code gameplay, prefab hoặc asset Unity.


## 182. HUD tối giản, thông tin cần thiết khi chơi và chi tiết trong menu (01/11/2026)

**[ĐÃ CHỐT — A]** Người dùng trả lời nguyên văn: “GDD câu 182: A”. **HUD trong Game V1 theo hướng tối giản:** khi Player đang chơi, màn hình **chỉ thường trực hiển thị các thông tin thực sự cần thiết**, tránh bày toàn bộ chỉ số/trạng thái lên cùng màn hình. Những thông tin chi tiết khác có thể được truy cập **thông qua menu** khi cần.

**[RANH GIỚI]** Đây là **định hướng mật độ hiển thị HUD**, không phải quyết định loại bỏ hệ thống HP/đói/khát/vũ khí/XP hoặc cấm báo hiệu nguy hiểm. Chưa có danh sách được người dùng duyệt về chỉ số nào phải hiện liên tục, cách thu gọn/cảnh báo tạm thời, bố cục từng góc, icon/text, mini-map hay thao tác menu. Không tự xác nhận Player có thể chuyển đổi giữa HUD tối giản và HUD đầy đủ (phương án C), hoặc tất cả chỉ số phải luôn hiện (B). Những UI khác đã được chốt trong phần Crafting (như icon và thanh tiến độ trên trạm §164) vẫn giữ nguyên: đó không phải yêu cầu nhồi thêm vào HUD màn hình chính.

**[LIÊN HỆ VỚI BA TRỤ CỘT]** HUD tối giản phải phục vụ cả chiến đấu + XP/nâng cấp, sinh tồn dài hạn và khám phá/Loot/Crafting/HouseCell (§§175,180) mà không che khuất hành động, nhân vật hay khu vực chơi. Đây là nguyên tắc thiết kế, **chưa triển khai hoặc test Unity**.

**[Q183 ĐÃ TRẢ LỜI — XEM §183]** Người dùng chọn Khác và chỉ rõ bối cảnh **do asset và prefab họ làm quyết định**; không đặt lại câu hỏi A/B/C về chủ đề địa hình. Q184 chuyển sang tiêu chí đủ hoàn thành V1 ở cấp sản phẩm, không đòi người dùng mô tả loại prefab đã tạo.

**Trạng thái:** GDD v0.171 chưa đạt v1.0; chỉ cập nhật tài liệu AI trên nhánh `ai-context`, không sửa `main`, code gameplay, prefab hoặc asset Unity.


## 183. Bối cảnh của V1 dựa trên asset và prefab do người dùng làm, không ép chọn loại địa hình (01/11/2026)

**[ĐÃ CHỐT — KHÁC + GHI CHÚ SỬA ĐỀ BÀI]** Người dùng trả lời nguyên văn: “GDD câu 183: Khác. Ghi chú: cái đó do asset với prefab tôi làm hỏi làm gì?”. Đây là lời **đính chính cách làm GDD**: không cần yêu cầu người dùng chốt bằng lý thuyết một trong ba nhãn **đô thị/thị trấn, thiên nhiên/nông thôn, ven đô kết hợp**. **Môi trường thực tế của Game V1 phụ thuộc vào bộ asset và các Chunk prefab mà chính người dùng chọn, tạo và triển khai.** Phải xem nội dung đó khi đã có chứng cứ, thay vì áp đặt phong cách/bố cục trên giấy trước khi biết asset nào có thể dùng.

**[GIỮ GIỚI HẠN ĐÃ DUYỆT]** §118: World vô hạn sử dụng các **Chunk prefab thiết kế thủ công** và sắp xếp theo seed; không tự động rải từng decor/địa hình thay cho prefab. §120: V1 **tập trung phạm vi một chủ đề/môi trường chính**, nhưng không giới hạn số Chunk prefab, và **Q183 không ép chốt loại chủ đề bằng nhãn A/B/C**. Có thể dựa trên những prefab do người dùng làm để mô tả môi trường/địa điểm V1 khi cần; chưa xác nhận danh sách/diện mạo của tất cả asset. Nếu kho asset của người dùng có những cảnh khác nhau, không tự loại bỏ hoặc gán phân loại trái thiết kế thực tế.

**[NGUYÊN TẮC HỎI TIẾP]** Tránh đặt những câu hỏi về chi tiết do asset, sprite, model, Chunk prefab hoặc code hiện có của người dùng quyết định. Khi thiếu thông tin thuộc file/asset thật, trước hết kiểm tra nguồn đang có hoặc ghi nhận là phụ thuộc tài nguyên; **không liên tục bắt người dùng chọn giả định A/B/C**. Chỉ hỏi những quyết định thiết kế còn ảnh hưởng rõ đến gameplay, phạm vi hoặc tiêu chí hoàn thành V1. Không tuyên bố đã kiểm tra toàn bộ asset Unity khi chưa có chứng cứ.

**[Q184 ĐÃ TRẢ LỜI — XEM §184]** Người dùng chọn B: Game V1 chỉ gọi hoàn thành khi gameplay ổn định **và** nội dung, cân bằng, trải nghiệm được đánh bóng ở mức mong muốn; chưa đồng nghĩa bắt buộc phát hành công khai. Q185 chuyển sang hướng nhạc nền/âm thanh theo nhịp sinh tồn và chiến đấu, không hỏi thêm chi tiết phụ thuộc asset.

**Trạng thái:** GDD v0.172 chưa đạt v1.0; chỉ cập nhật GDD và Context trên `ai-context`, không sửa `main`, code gameplay, prefab hoặc asset Unity.


## 184. Tiêu chí hoàn thành Game V1: Gameplay ổn định, nội dung, cân bằng và trải nghiệm đạt yêu cầu (01/11/2026)

**[ĐÃ CHỐT — B]** Người dùng trả lời nguyên văn: “GDD câu 184: B”. Game V1 **chưa được coi là hoàn thiện chỉ vì các hệ thống đã kết nối và có thể chơi**. Để đạt mốc **Game V1 hoàn thành**, cần **đồng thời** có: (1) các hệ thống gameplay bắt buộc của V1 vận hành ổn định, nhất quán; (2) lượng nội dung và sự đa dạng tình huống phù hợp trải nghiệm mà người dùng mong muốn; (3) cân bằng gameplay đủ tốt cho sinh tồn/chiến đấu/phát triển, và (4) mức hoàn thiện trải nghiệm (polish, khả năng chơi, độ rõ UI, chất lượng vận hành) đáp ứng yêu cầu của chính người dùng. Không tự đặt số lượng asset, Chunk, Zimbo, thời lượng chơi, tỷ lệ lỗi hay KPI cụ thể khi chưa được xác nhận.

**[PHÂN BIỆT MỐC SẢN PHẨM]** Lựa chọn B **không phải** A (“các cơ chế chạy ổn định là đã hoàn thành V1, còn nội dung/balance có thể bổ sung sau”), cũng **không đồng nghĩa** C (“chỉ coi là V1 khi đã đóng gói và đủ điều kiện phát hành công khai”). Quy trình đóng gói, phát hành và kiểm thử trên nền tảng mục tiêu có thể được đặt thành mốc riêng; **không mặc định V1 đã phát hành**. **GDD v1.0** là mốc *tài liệu thiết kế được chốt đủ để định hướng triển khai*, hoàn toàn **khác mốc Game V1 đã lập trình/hoàn thiện**. Duyệt GDD không phải bằng chứng game đã hoàn thành.

**[GIỮ PHẠM VI]** Mức hoàn thiện V1 phải được đánh giá với ba trụ cột đã chọn tại §180: chiến đấu/XP/nâng cấp; sinh tồn dài hạn và Blood Moon; khám phá World mở, Loot, Crafting, HouseCell. V1 không có NPC hay quest (§§113,181), PC/chơi đơn trước multiplayer (§110), nội dung môi trường theo asset/prefab do người dùng tạo (§183). Chưa có xác nhận toàn bộ các hệ thống này đã được lập trình hay kiểm thử Unity. Các thông số cân bằng sau khi lựa chọn phải chỉnh được trong Unity Inspector (§77).

**[CÒN MỞ NHƯNG KHÔNG NÊN ĐẶT HÀNG CHỤC CÂU HỎI CHI TIẾT]** Tiêu chí định lượng/định tính cụ thể để người dùng thấy “nội dung đủ, balance tốt, trải nghiệm đạt yêu cầu”, lịch kiểm thử, thiết bị/hiệu năng đích và kế hoạch phát hành. Những điều này có thể chốt theo quá trình sản xuất/kiểm thử, không phải tất cả là điều kiện tiên quyết để viết GDD v1.0.

**[Q185 ĐÃ TRẢ LỜI VÀ BỔ SUNG — XEM §185]** Âm thanh môi trường là chính, có thể có nhạc nền nhẹ/nhỏ; nhạc hồi hộp khi HP thấp và vừa chịu sát thương; **chuyển lại bình thường sau một thời gian không nhận thêm sát thương, kể cả vẫn ít HP**. Q186 vẫn chờ trả lời về cơ chế chọn thẻ nâng cấp khi lên level.

**Trạng thái:** GDD v0.173 chưa đạt v1.0; chỉ cập nhật GDD và Project Context trên `ai-context`, không sửa `main`, gameplay, prefab hoặc asset Unity.


## 185. Âm thanh môi trường chủ đạo, nhạc hồi hộp khi HP thấp và trở lại bình thường sau một thời gian không nhận thêm sát thương (01/11/2026)

**[ĐÃ CHỐT — A + GHI CHÚ ƯU TIÊN]** Người dùng trả lời nguyên văn: “GDD câu 185: A. Ghi chú: có thể nhạc nền nhẹ nhỏ ở nền thoi và có chuyển mượt sang hồi hộp khi thấp máu”. Diễn giải đầy đủ:
- **Âm thanh môi trường và hiệu ứng trong thế giới là lớp âm thanh chủ đạo**, giữ cảm giác sinh tồn và nhận biết môi trường, không dựa vào nhạc hành động thường trực.
- **Có thể sử dụng nhạc nền nhẹ, ở âm lượng nhỏ**, nằm phía sau âm thanh môi trường. Từ “có thể” là **sự cho phép/định hướng linh hoạt**, không phải yêu cầu bắt buộc có nhạc nền ở mọi thời điểm hoặc một bản nhạc cố định.
- **Khi HP của Player xuống thấp và vừa chịu sát thương**, không khí âm thanh/nhạc **chuyển mượt sang trạng thái hồi hộp, căng thẳng**. Chuyển mượt nghĩa là không cắt gắt/nhảy trạng thái đột ngột. Không tự chuyển nhạc chỉ vì gặp Zimbo, vào Blood Moon hay bắt đầu combat.
- **[BỔ SUNG TRỰC TIẾP SAU Q185]** Người dùng: “sau khi nhận damage 1 thời gian và vẫn trạng thái ít máu không nhận sát thương nữa thì chuyển nhạc lại bình thường”. Nếu sau lần nhận sát thương gần nhất đã qua **một khoảng thời gian mà Player không nhận thêm damage**, **nhạc chuyển mượt về trạng thái bình thường, ngay cả khi HP vẫn còn thấp**. Không bắt buộc hồi HP qua ngưỡng mới hết nhạc căng thẳng; **HP thấp một mình không duy trì nhạc hồi hộp vô hạn**. Nếu tiếp tục chịu sát thương thì khoảng thời gian không nhận damage chưa đủ và chưa chuyển về nhạc bình thường theo quy tắc này.

**[KHÔNG SUY DIỄN THÊM]** Đã chốt **trở về nhạc bình thường sau một thời gian không chịu thêm sát thương dù HP vẫn thấp**. Chưa chốt **độ dài khoảng thời gian đó**, ngưỡng HP thấp (số HP hay phần trăm), có bao nhiêu lớp nhạc, thời gian fade, độ lớn/tempo, cách xử lý nếu HP tăng lại trước khi hết thời gian chờ, thay đổi nhạc khi Blood Moon, nhạc đánh quái và file/asset cụ thể. Chưa xác nhận đã code/test Unity. **Ngưỡng HP, thời gian không nhận sát thương và thời gian chuyển mượt** khi triển khai cần chỉnh được trong Unity Inspector theo §77.

**[LIÊN HỆ GDD]** Giữ tone sinh tồn căng thẳng kết hợp chiến đấu hành động (§116) và HUD tối giản (§182). Âm thanh phản hồi tình huống **HP thấp và bị sát thương gần đây**, nhưng khi Player không bị tấn công thêm một lúc thì **quay về bình thường dù chưa hồi máu**; không biến HP thấp thành nhạc căng thẳng liên tục.

**[Q186 ĐÃ TRẢ LỜI — XEM §186]** Người dùng chọn A: game đề xuất **một số thẻ ngẫu nhiên** khi Player lên level, Player **chọn một thẻ**. Thẻ hiếm nhặt trong World vẫn có nguồn riêng (§107). **Q187** sẽ xác nhận một câu elevator pitch dự thảo trước khi kiểm tra GDD v1.0; không hỏi tiếp microdetail thẻ.

**Trạng thái:** GDD v0.175 chưa đạt v1.0; chỉ ghi tài liệu AI trên nhánh `ai-context`, không sửa `main`, gameplay, prefab hoặc asset Unity.


## 186. Lên level: Game đề xuất các thẻ nâng cấp ngẫu nhiên, Player chọn một thẻ (01/11/2026)

**[ĐÃ CHỐT — A]** Người dùng trả lời nguyên văn: “GDD câu 186: A”. Khi Player tiêu diệt Zimbo để tích lũy XP và đạt cấp tiếp theo, game **đưa ra một số thẻ nâng cấp được chọn ngẫu nhiên từ tập thẻ hợp lệ**, sau đó **Player chủ động chọn một thẻ để nhận nâng cấp**. Không chuyển thành hệ thống tự động trao thẻ không hỏi Player (C), cũng không cho phép chọn bất kỳ thẻ nào trong toàn bộ danh sách mà không qua đề xuất ngẫu nhiên (B).

**[LIÊN KẾT TIẾN TRÌNH]** Đây là cơ chế lên cấp trong vòng lặp chiến đấu/XP/nâng cấp (§§107,175,180). **Thẻ nâng cấp hiếm có thể nhặt trong World** theo §107 là một nguồn khác, không bị thay thế hay buộc phải qua màn chọn thẻ khi level-up. Các nâng cấp do lên level đã nhận được giữ sau chết (§177); level hiện tại và XP vẫn giữ (§179). Quy tắc rơi đồ/vũ khí tại chỗ chết và bảo toàn World/công trình vẫn giữ nguyên (§§177–178).

**[CHƯA CHỐT]** Bao nhiêu thẻ xuất hiện mỗi lần, cách lựa chọn ngẫu nhiên/loại thẻ hợp lệ, xác suất, độ hiếm, giới hạn lặp/nâng cấp tối đa, giao diện lựa chọn, có dừng thời gian/gameplay hay không trong khi chọn, cách xử lý các lần lên nhiều cấp liên tiếp, ảnh hưởng của độ khó. Những chi tiết này có thể đưa vào backlog để triển khai/balance; không tự định số hoặc coi đã lập trình/test Unity.

**[Q187 ĐÃ TRẢ LỜI — XEM §187]** Chọn **A**, duyệt chính xác câu giới thiệu ở §2. **Q188** quyết định cách chốt khung GDD v1.0 và quản lý những điểm còn mở; không mặc định chốt luôn các con số hay tự công bố game đã xong.

**Trạng thái:** GDD v0.176 chưa đạt v1.0; tiếp tục kiểm tra tiêu chí §15 để chốt tài liệu, không mở rộng thành chuỗi câu hỏi chi tiết không cần thiết. Chỉ cập nhật tài liệu AI trên nhánh `ai-context`, không sửa `main`, gameplay, prefab hoặc asset Unity.


## 187. Duyệt nguyên văn câu giới thiệu và rà soát các điều kiện GDD v1.0 (01/11/2026)

**[ĐÃ CHỐT — A]** Người dùng trả lời nguyên văn: “GDD câu 187: A”. Điều này **duyệt nguyên văn** câu elevator pitch đã được đề xuất ở Q187:

> Zimbo.exe là game sinh tồn Sandbox thế giới mở, nơi người chơi ngắm bắn thủ công chống lại Zimbo, nhận XP và chọn thẻ nâng cấp, khám phá, Loot, Crafting và xây dựng để sống sót càng lâu càng tốt trước nguy hiểm tăng theo ngày và các kỳ Blood Moon.

**[VỊ TRÍ ÁP DỤNG]** Đưa nguyên câu này vào **§2 — Tầm nhìn và đặc trưng của game** như lời giới thiệu chính thức trong GDD, không còn gắn nhãn dự thảo. Đây là câu **giới thiệu định hướng game**, không phải xác nhận các hệ thống đã lập trình hoặc Game V1 đã hoàn tất; không tự thay đổi luật sandbox, nền tảng, V1 không NPC/nhiệm vụ, nguyên tắc asset/prefab hoặc Save/Load.

**[RÀ SOÁT TIÊU CHÍ §15 — KHUNG THIẾT KẾ ĐÃ CÓ]**
1. **Thể loại, mục tiêu và elevator pitch:** sinh tồn Sandbox thế giới mở, ngắm bắn thủ công, Zimbo/XP/nâng cấp, khám phá/Loot/Crafting/HouseCell, sống lâu nhất; elevator pitch đã được duyệt ở §187.
2. **Ba trụ cột thiết kế:** chiến đấu/nâng cấp; sinh tồn lâu dài, nguy hiểm tăng theo ngày/Blood Moon; khám phá/thu thập/chế tạo/xây dựng (§180).
3. **Core/session/meta loop và thắng/thua:** các vòng lặp và không có kết thúc bắt buộc (§§107,175), quy tắc chết/giữ tiến độ, rơi đồ/hồi sinh/giữ World (§§177–179).
4. **Phạm vi gameplay và nền tảng V1:** PC trước, V1 chơi đơn, multiplayer sau V1; xây nhà HouseCell, Crafting rộng, đói/khát, XP/thẻ, không NPC/nhiệm vụ; nhiều biến thể Zimbo, V1 chưa cần boss (§§110–113,117,123,181,186).
5. **Thế giới, độ khó, UI, âm thanh và lưu game:** Chunk prefab thủ công/seed/world vô hạn, môi trường theo asset thực tế (§§118,120,183); Zimbo tăng nguy hiểm theo thời gian/Blood Moon (§176); HUD tối giản (§182), âm thanh môi trường/nhạc hồi hộp khi HP thấp bị sát thương (§185); nhiều World và Auto/Manual Save (§§114–115).
6. **Tiêu chí hoàn thiện Game V1:** phải đủ hệ thống ổn định, nội dung, cân bằng, polish ở mức người dùng muốn (§184), **không đồng nghĩa** tiêu chí GDD v1.0 hoặc yêu cầu phát hành công khai đã chốt.

**[CÁC KHOẢNG TRỐNG CẦN QUẢN LÝ, KHÔNG TỰ LẤP]** Mục tiêu cụ thể của phát hành/đóng gói và cấu hình máy; đối tượng người chơi; số lượng/tên preset độ khó; thông số cân bằng và quy tắc sát thương/sinh tồn; danh mục Zimbo/vũ khí/thẻ/loot/Chunk và các asset/prefab theo hiện trạng sản xuất; bố cục UI chi tiết; độ dài/tần suất ngày/Blood Moon; lưu qua chunk và các trường hợp Save/Load; cách tạm dừng và số thẻ khi lên level; quy tắc thẻ hiếm khi Player chết. **Không biến những khoảng trống này thành cơ chế đã được người dùng duyệt.** Có thể xếp vào backlog kỹ thuật/nội dung/balance nếu không cản việc phê duyệt **GDD khung định hướng v1.0**; riêng những quyết định chiến lược còn thiếu chỉ chốt khi người dùng yêu cầu hoặc đồng ý.

**[Q188 ĐÃ TRẢ LỜI — XEM §188]** Người dùng chọn A: **chốt GDD v1.0 theo khung đã duyệt, đưa chi tiết chưa chốt vào backlog**. Không có Q189 bắt buộc.

**Trạng thái:** **GDD v1.0 KHUNG ĐÃ CHỐT** theo Q188 A; các chi tiết chưa duyệt ở backlog §188.4. Game V1 chưa được xác nhận hoàn thành. Chỉ sửa tài liệu trên nhánh ai-context.


## 188. GDD v1.0 — Khung thiết kế đã chốt và backlog (01/11/2026)

**[ĐÃ CHỐT — Q188 A]** Người dùng trả lời: “GDD câu 188: A”. **GDD v1.0 đã chốt ở mức khung định hướng** theo các quyết định §§1–187. Phần chi tiết chưa chốt **đưa vào backlog**, không tự điền số liệu, gameplay, asset hoặc giả định. Đây vẫn là GDD sống, có thể cập nhật sau khi có quyết định mới. **Không có Q189 tự động.**

### 188.1 Tầm nhìn, trụ cột, core loop

**Elevator pitch chính thức đã duyệt tại Q187 A:**

> Zimbo.exe là game sinh tồn Sandbox thế giới mở, nơi người chơi ngắm bắn thủ công chống lại Zimbo, nhận XP và chọn thẻ nâng cấp, khám phá, Loot, Crafting và xây dựng để sống sót càng lâu càng tốt trước nguy hiểm tăng theo ngày và các kỳ Blood Moon.

**Ba trụ cột đều quan trọng đối với bản sắc (§180):** (1) chiến đấu/ngắm bắn thủ công, XP và chọn thẻ nâng cấp; (2) sinh tồn lâu dài trước nguy hiểm tăng theo ngày/Blood Moon; (3) khám phá World, Loot, Crafting và HouseCell. Trọng tâm hoạt động từng phiên là chiến đấu/XP/nâng cấp kết hợp sinh tồn (§175), không buộc phải chia đều thời gian cho ba hoạt động. Tone kết hợp sinh tồn căng thẳng và chiến đấu hành động (§116).

**Vòng lặp:** tham gia World, đối phó nhu cầu sống còn, tìm Loot/tài nguyên, Crafting/xây dựng, ngắm bắn chống Zimbo kiếm XP, lên cấp được đề xuất vài thẻ ngẫu nhiên để chọn một, tiếp tục sinh tồn khi nguy hiểm tăng. Không có thứ tự hoạt động bắt buộc, nhiệm vụ hay ending ép buộc (§§3,107,113,175,186). Thẻ hiếm có thể nhặt trong World (§107).

### 188.2 Nội dung, cơ chế và ranh giới V1 đã được duyệt

- **Player:** chỉ số đói/khát bắt buộc; hậu quả và hồi phục theo §§127–131. Chết vẫn **giữ nâng cấp nhận từ level, level hiện tại và XP đang tích lũy**, đồ/vũ khí rơi tại nơi chết, hồi sinh ngẫu nhiên xa và **World/công trình giữ ở mọi preset** (§§177–179). Preset độ khó là lựa chọn định sẵn (§§108–109).
- **World:** gameplay 2.5D/pixel art trên XZ, mặt đất cùng cao độ; **thế giới vô hạn ghép các Chunk prefab nguyên khối dựng thủ công**, sắp xếp theo seed và tải/dỡ theo vị trí Player (§§89,118). Môi trường V1 giới hạn phạm vi một chủ đề chính nhưng **nội dung/bối cảnh thực tế do asset/prefab người dùng làm quyết định**, không ép chọn đô thị/nông thôn (§§120,183). Có ngày/đêm và thời tiết (§119).
- **Zimbo:** nhiều loại có hành vi khác nhau; nguy hiểm tăng dần theo ngày và có Blood Moon đỉnh cao; **không yêu cầu Boss/Miniboss ở V1** (§§117,176). Không tự suy ra danh sách địch từ sprite hiện có.
- **Loot, tài nguyên, Crafting:** Loot và khai thác có chọn lọc, decor không được đánh dấu khai thác thì không thể phá bằng cơ chế này (§122); cây/mầm, đá/kim loại theo §§124–126. **HouseCell và Crafting rộng** gồm đồ sinh tồn, công cụ, vũ khí, trang bị, nâng cấp trong V1 (§§111,123). Công thức, thời gian chế tạo, trạm, hoàn nguyên liệu, thành phẩm, tháo dỡ và sửa chữa theo **§§132–174**; phải đọc lại những mục này khi triển khai.
- **Save/Load:** nhiều World riêng, có **Auto-save và Manual Save** (§§114–115); chơi đơn thoát World lưu/tạm dừng, khi trở lại tiếp tục (§145). Tiến trình Crafting trong World/chunk unload có các quy tắc riêng §§138–145.
- **HUD/audio:** HUD tối giản, thông tin chi tiết xem qua menu (§182). Âm thanh môi trường chủ đạo, có thể có nhạc nhẹ/nhỏ; HP thấp và mới chịu sát thương thì âm thanh hồi hộp chuyển mượt, **hết nhận damage một thời gian thì trở lại bình thường dù HP còn thấp** (§185).
- **Phạm vi và nền tảng:** **V1 chơi đơn, PC trước**; kiến trúc dự phòng multiplayer sau V1 (§110). **V1 không có NPC, không có nhiệm vụ và không có kết thúc bắt buộc** (§§107,113,181). Không tự yêu cầu multiplayer hoặc thương nhân/boss ở V1.
- **Mốc Game V1 hoàn thành (§184 B):** gameplay ổn định, nội dung/đa dạng tình huống, cân bằng và trải nghiệm đạt mức người dùng yêu cầu; **khác với GDD v1.0 đã chốt khung**. Không khẳng định đã code/test tất cả hệ thống hoặc đã phát hành.

### 188.3 Kiểm tra đủ khung thiết kế

| Tiêu chí | Nguồn đã duyệt |
|---|---|
| Thể loại, câu giới thiệu | §§107,175,187 |
| Ba trụ cột, trải nghiệm | §§116,180 |
| Core/session/meta loop, mục tiêu | §§3,107,175 |
| Tiến trình, chết và tái chơi | §§107,177–179,186 |
| Phạm vi hệ thống Game V1 và những loại trừ | §§110–113,117,123,181 |
| Kẻ địch, độ khó, Blood Moon | §§108–109,117,176 |
| World/Chunk và nội dung theo asset | §§118–120,183 |
| UI/âm thanh | §§182,185 |
| Save/Load, nhiều World | §§114–115,145 |
| Tiêu chí hoàn thiện sản phẩm | §184 |

**Đã đủ để chốt khung định hướng GDD v1.0 theo Q188 A**. Một số thông số triển khai, nội dung và phát hành chưa chốt có chủ đích, không được coi là đã xác nhận.

### 188.4 Backlog chưa chốt — không phải cơ chế đã duyệt

| Mức | Nhóm còn mở | Nguyên tắc xử lý |
|---|---|---|
| **P1** | Danh sách và cân bằng Zimbo, spawn, vũ khí/đạn, thẻ ngẫu nhiên, preset độ khó và hậu quả còn lại; nhu cầu HP/đói/khát, thông số chu kỳ trăng tròn/Blood Moon và độ lệch thời điểm đã chọn khung trong Phụ lục A (§§108–109,117,127–131,176–179,186) | Theo cơ chế được duyệt; quyết định khi cần, thông số balance chỉnh bằng Unity Inspector theo §77, không tự gán giá trị |
| **P1** | Save dữ liệu Chunk, đồ rơi/công trình/tiến trình, các biên Save/Load; tích hợp World streaming với Crafting (§§114–115,118,132–174) | Kiểm tra code/asset và từng quy tắc đã chốt, rồi test; không suy diễn từ một câu tóm tắt |
| **P2** | Thành phần/layout HUD, UI Inventory, số thẻ đề xuất, pause lúc chọn, ngưỡng HP và fade/chờ không bị damage, âm thanh cụ thể (§§182,185–186) | Thiết kế chi tiết và kiểm thử UX theo nhu cầu, chưa đặt giá trị |
| **P2** | Asset/Chunk/prefab/biome thực tế, loot table, cây, công thức, vật phẩm, HouseCell, Zimbo và vũ khí (§§111,118,120–126,132–174,183) | Phụ thuộc asset và prefab người dùng chọn/làm, không ép nhãn hoặc bịa danh mục |
| **P2** | Chất lượng Game V1: độ ổn định, hiệu năng, đa dạng nội dung, cân bằng, polish theo §184 | Đánh giá từ playtest thật; không gán tình trạng đã hoàn thành |
| **P3** | Đối tượng người chơi, cấu hình máy/FPS, kênh và lịch phát hành, kế hoạch multiplayer sau V1 (§§110,184) | Chưa chốt; chỉ hỏi khi có quyết định sản phẩm thực sự |
| **P3** | Cự ly hồi sinh, thời gian tồn tại đồ rơi, thẻ hiếm sau chết, chi tiết save/time/weather, các trường hợp biên gameplay (§§108–109,114–115,119,176–179) | Để CHƯA CHỐT và hoàn thiện khi triển khai; không được điền tùy tiện |

### 188.5 Quy tắc vận hành sau khi chốt

- **ĐÃ CHỐT**: quyết định của người dùng có nguồn §/Q. **CHƯA CHỐT**: backlog. **ĐÃ TRIỂN KHAI/TEST**: chỉ khi có bằng chứng từ Unity, code, log hoặc người dùng.
- **GDD v1.0 là khung thiết kế**, không phải xác nhận Game V1 hoàn thành hoặc đặc tả kỹ thuật toàn bộ. Tài liệu vẫn được cập nhật nếu người dùng chỉnh thiết kế.
- **Không có Q189 bắt buộc; không có nghĩa ngừng hỏi về GDD.** Theo đính chính trực tiếp ngày 01/11/2026, khi phát hiện khoảng trống thiết kế đáng giá để GDD hoàn chỉnh hơn, **AI chủ động đặt một câu hỏi có chọn lọc** dù chưa cản công việc Unity; ưu tiên nội dung quan trọng, không hỏi dồn/nhắc lại điều đã duyệt. Vẫn ưu tiên thực hiện yêu cầu code, kiểm thử hoặc công việc cụ thể của người dùng và không để các câu hỏi phụ làm chậm việc đã rõ.
- Chỉ đồng bộ hai tài liệu AI trên nhánh ai-context; không tự sửa main, code gameplay, prefab, asset, roadmap hay dashboard.

**Trạng thái cuối Q188: GDD v1.0 — KHUNG THIẾT KẾ ĐÃ CHỐT; Game V1 chưa được xác nhận hoàn thành.**


## PHỤ LỤC A — Bổ sung GDD v1.0: Blood Moon gắn với chu kỳ trăng tròn (01/11/2026)

**[LỊCH WORLD CHÍNH THỨC — ĐÍNH CHÍNH 02/11/2026]** Lịch **ngày/tháng/năm** sử dụng **lịch dương Gregory thực tế**, tháng 28/29/30/31 ngày với quy tắc năm nhuận; **chỉ lịch trăng/Blood Moon là cách điệu**, một đêm trăng tròn đồng thời Blood Moon mỗi tháng, chọn ngẫu nhiên ngày 14/15/16. Không được hiểu cụm “lịch dương cách điệu” trong các ghi chú lịch sử là mọi tháng đều 30 ngày hoặc không có năm nhuận. Xem quyết định chi tiết ở cuối Phụ lục A.

**[ƯU TIÊN TUYỆT ĐỐI — ĐÍNH CHÍNH NGÀY 02/11/2026, ĐỌC TRƯỚC CÁC GHI CHÚ LỊCH SỬ BÊN DƯỚI]** Người dùng khẳng định: **“chỉ 1 ngày trăng tròn và đó cũng là trăng máu chứ không chia khái niệm như thế”**. Vì vậy **TRĂNG TRÒN VÀ BLOOD MOON LÀ CÙNG MỘT ĐÊM/CÙNG MỘT SỰ KIỆN TRONG ZIMBO.EXE**. Mỗi tháng World theo lịch dương cách điệu có **đúng một đêm trăng tròn — chính đêm đó là Blood Moon**, chọn trong **ngày 14, 15 hoặc 16** theo ghi chú gần nhất. **KHÔNG CÓ** đêm trăng tròn riêng biệt ở ngày 13–17 rồi một đêm Blood Moon lệch ngày; **KHÔNG còn cơ chế độ lệch giữa hai sự kiện**. Mọi câu/bullet phía dưới (lịch sử lựa chọn cũ) nói trăng tròn có thể khác đêm Blood Moon, tách hai lịch, tính khoảng lệch, hoặc lấy 13–17 làm khoảng ngày hiệu lực **ĐÃ BỊ THAY THẾ bởi quyết định mới nhất này**, không được dùng làm đặc tả hiện hành. Một kỳ kéo dài trọn đêm từ tối đến sáng; các cơ chế cảnh báo và độ khó Blood Moon đã chốt khác giữ nguyên. Chưa chốt cách chọn một ngày trong 14–16, các tham số lịch dương, seed và Save/Load.



#### Câu GDD Q189 — Quy luật xuất hiện Blood Moon

**[NGƯỜI DÙNG ĐÃ LỰA CHỌN — C + GHI CHÚ ƯU TIÊN]** Sau khi đã chốt khung GDD v1.0 tại §188, người dùng trả lời câu hỏi về quy luật xuất hiện Blood Moon: **“C. Chu kỳ có dao động ngẫu nhiên. Ghi chú: như ngày rằm vậy á theo trăng tròn”**.

- **Định hướng đã xác nhận:** Blood Moon có **tính chu kỳ và gắn với trăng tròn**, lấy hình dung **ngày rằm / chu kỳ trăng** làm cơ sở. Đây không phải hệ ngẫu nhiên hoàn toàn không liên hệ đến chu kỳ trăng. Trong lựa chọn C, người dùng cũng chọn yếu tố **dao động ngẫu nhiên quanh chu kỳ**; không được bỏ qua phần này chỉ vì ghi chú nhấn mạnh trăng tròn.
#### Câu GDD Q190 — Thời điểm Blood Moon lệch quanh trăng tròn

- **[ĐÃ CHỐT — B, LÀM RÕ TRỰC TIẾP 01/11/2026]** Người dùng chọn: **“B. Có thể sớm hoặc muộn vài đêm quanh trăng tròn”**. Lịch trăng tròn là **mốc chu kỳ**, nhưng **đêm Blood Moon không bắt buộc trùng chính xác đêm trăng tròn**; sự kiện được phép xuất hiện sớm hoặc muộn vài đêm quanh mốc đó. Đây là ý nghĩa được chọn cho dao động ngẫu nhiên trong lựa chọn C trước đó; không diễn giải dao động thành thay đổi độ dài lịch trăng tròn. Không tự ấn định độ lệch chính xác, phạm vi ±N đêm hay thuật toán xác suất.
- **Chưa chốt:** một chu kỳ trăng dài bao nhiêu **ngày trong game**, có mô phỏng đủ các pha trăng và hiển thị trăng trên trời/HUD hay không, **độ lệch cụ thể của Blood Moon quanh trăng tròn**, quy tắc mỗi kỳ trăng tròn có một Blood Moon đã chốt, sự kiện bắt đầu/kết thúc giờ nào, đêm trăng tròn đầu tiên khi tạo World, mức độ hiếm, tương tác với thời tiết, seed, thông báo/dấu hiệu dự báo, và cách lưu/khôi phục lịch trăng qua Save/Load. **Không tự quy đổi “ngày rằm” thành đúng 15 ngày game, hoặc gán mặc định 29–30 ngày trong game.** Mọi số cân bằng chốt sau phải chỉnh được Inspector theo §77.
- **Kế thừa §176:** Độ nguy hiểm Zimbo vẫn tăng dần theo thời gian sống, Blood Moon là đỉnh khó hơn. Bổ sung lịch trăng **không thay đổi** quy tắc Blood Moon về độ khó, không biến thành nhiệm vụ, không tự khẳng định đã có hệ trăng/Blood Moon trong Unity.

**[CÂU HỎI TRƯỚC — ĐÃ TRẢ LỜI B]** Blood Moon có thể sớm hoặc muộn vài đêm quanh đêm trăng tròn; xem quyết định B ở trên.

#### Câu GDD Q191 — Cảnh báo khi Blood Moon bắt đầu

**[ĐÃ CHỐT — C + GHI CHÚ, 01/11/2026: CẢNH BÁO BLOOD MOON]** Người dùng chọn: **“C. Dấu hiệu môi trường rồi cảnh báo rõ ràng”**, bổ sung nguyên văn: **“Hiện thông báo chỉ là 1 tab nhỏ không ảnh hưởng người chơi khi trời bắt đầu tối”**.

- **Thứ tự thông báo:** Trước tiên người chơi nhận thấy các **dấu hiệu thay đổi từ môi trường** báo hiệu Blood Moon sắp xảy ra; tiếp theo, **khi trời bắt đầu tối** ở thời điểm sự kiện sắp đến, giao diện hiển thị một **tab thông báo nhỏ** về Blood Moon.
- **Yêu cầu trải nghiệm đã chốt:** Tab cảnh báo **không được làm gián đoạn gameplay, không cản điều khiển người chơi**. Không biến thành pop-up chiếm màn hình, hộp thoại buộc xác nhận, hoặc làm ngừng game; ưu tiên HUD tối giản đã duyệt ở §182. Vị trí/định dạng/hiệu ứng của tab chưa chốt.
- **Chưa chốt:** Loại dấu hiệu môi trường cụ thể, chúng báo trước bao lâu, tab xuất hiện trong bao lâu, điều kiện một lần hay nhiều lần khi tối, thời điểm cảnh báo chính xác so với giờ bắt đầu Blood Moon, và mức độ tác động nếu người chơi đang ở nơi kín. Không suy diễn rằng **mọi lần trời tối** đều có cảnh báo; chỉ dùng thông báo này khi liên quan tới kỳ Blood Moon.

#### Câu GDD Q192 — Thời lượng Blood Moon

**[ĐÃ CHỐT — THỜI LƯỢNG BLOOD MOON, 01/11/2026]** Người dùng trả lời trực tiếp: **“GDD — Thời lượng Blood Moon: A. Trọn một đêm, từ tối đến sáng”**.

- **Một kỳ Blood Moon kéo dài trọn một đêm** trong World, tính theo chu kỳ ngày/đêm: **từ khi trời tối đến lúc trời sáng**. Không thiết kế mặc định chỉ xảy ra trong một phần ngắn của đêm, cũng không kéo dài liên tục sang nhiều đêm.
- **Liên kết cảnh báo đã chốt:** Dấu hiệu môi trường đến trước, tab thông báo **nhỏ, không cản gameplay** xuất hiện khi trời bắt đầu tối (§ Phụ lục A — Cảnh báo); không tự coi tab là màn hình chặn tương tác. Mốc thông báo tại thời điểm **bắt đầu tối** không được tự thay bằng một pop-up giữa đêm.
- **Ranh giới chưa chốt:** Giờ/độ dài ngày đêm trong game, cách xác định chính xác mốc tối và mốc sáng, chuyển tiếp ánh sáng/AI/âm thanh khi kết thúc Blood Moon, có tạm dừng khi pause/thoát World theo quy tắc Save/Load hiện có, và thuật toán duy trì chính xác một Blood Moon cho mỗi kỳ trăng tròn. Các thông số thời gian cân bằng về sau chỉnh trong Unity Inspector (§77). **Đây là thiết kế đã chốt; không đồng nghĩa đã code/test.**

#### Câu GDD Q193 — Tần suất Blood Moon

**[ĐÃ CHỐT — TẦN SUẤT BLOOD MOON, LỰA CHỌN A]** Người dùng chọn: “GDD — Tần suất Blood Moon: A. Mỗi kỳ trăng tròn đều có một Blood Moon, ngày có thể dao động”. **Chính xác một Blood Moon cho mỗi kỳ trăng tròn**, không bỏ qua kỳ theo xác suất và không tự tạo nhiều Blood Moon trong cùng một kỳ. Đêm sự kiện có thể lệch vài đêm quanh mốc trăng tròn (quy tắc B trước đó); sự kiện kéo dài trọn một đêm, từ tối đến sáng, và cảnh báo bằng dấu hiệu môi trường rồi tab nhỏ không làm gián đoạn gameplay. **Chưa chốt** số ngày/chu kỳ trăng, biên độ dao động, thuật toán chọn đêm và tính ổn định sau Save/Load; không tự gán số hay khẳng định đã lập trình.

#### Câu GDD Q194 — Cơ chế Blood Moon tăng sức mạnh Zimbo

**[ĐÃ CHỐT — CÁCH BLOOD MOON LÀM ZIMBO NGUY HIỂM HƠN, LỰA CHỌN KHÁC + GHI CHÚ A VÀ B]** Người dùng chọn “E. Khác / Chưa quyết định” rồi chỉ rõ **cả A và B**: (A) “Chủ yếu tăng số lượng và tần suất xuất hiện của Zimbo”; (B) “Chủ yếu tăng sức mạnh của Zimbo hiện có, như HP, sát thương và tốc độ”. **Kết luận theo ghi chú trực tiếp (ưu tiên hơn nhãn E): Blood Moon kết hợp tăng mật độ/tần suất xuất hiện và tăng các chỉ số chiến đấu của Zimbo hiện có.** Hai yếu tố này đều là trụ cột độ khó Blood Moon; chưa chốt tỉ trọng, ngưỡng, cấp số tăng hay thời điểm áp dụng/tháo buff. **Không mặc định Blood Moon bắt buộc sinh thêm biến thể Zimbo đặc biệt** (phương án C không được chọn trong ghi chú), nhưng điều này **không cấm** những biến thể Zimbo đã thuộc V1 theo §117 xuất hiện trong game, hoặc mở rộng sau khi người dùng chọn. Giữ §176: độ nguy hiểm thường ngày tăng theo ngày, Blood Moon là đỉnh thử thách bổ sung; không xem đây là code/test Unity đã hoàn thành.

#### Câu GDD Q195 — Nhịp xuất hiện Zimbo trong Blood Moon

**[ĐÃ CHỐT — C, NHỊP SINH ZIMBO TRONG BLOOD MOON, 01/11/2026]** Người dùng trả lời: **“GDD — Nhịp xuất hiện Zimbo trong Blood Moon: C. Liên tục kết hợp các đợt tăng mạnh”**.

- **Lớp nền liên tục:** Trong suốt đêm Blood Moon, Zimbo tiếp tục được sinh ra theo một nhịp nền duy trì áp lực, không chỉ xuất hiện một lần đầu đêm hoặc đợi các đợt lớn. Nhịp nền Blood Moon phải phản ánh quyết định tăng số lượng/tần suất so với đêm thường.
- **Các đợt tăng mạnh xen kẽ:** Thỉnh thoảng có những đợt tăng mật độ/số lượng Zimbo nổi bật trên nhịp sinh nền. **Không thay thế** dòng sinh liên tục bằng cơ chế chỉ sinh theo wave rồi ngừng hoàn toàn giữa các wave.
- **Kết hợp độ khó đã chốt:** Ngoài số lượng và tần suất, Zimbo trong Blood Moon được tăng sức mạnh (HP, sát thương, tốc độ) theo quyết định A+B phía trên. Không mặc định yêu cầu một loại Zimbo mới riêng cho Blood Moon; các biến thể Zimbo V1 theo §117 vẫn giữ nguyên phạm vi.
- **Chưa chốt:** tần suất nền, độ lớn mỗi đợt tăng mạnh, khoảng cách hoặc điều kiện kích hoạt từng đợt, giới hạn Zimbo đồng thời, cách phân bổ không gian spawn theo vị trí Player/HouseCell, hệ số buff, cách xử lý khi game lag, cũng như chi tiết lúc kết thúc đêm. Thông số cần chỉnh Inspector theo §77; không suy diễn thành code/kiểm thử Unity.

#### Câu GDD Q196 — Xử lý Zimbo sau Blood Moon

**[ĐÃ CHỐT — A: XỬ LÝ ZIMBO SAU BLOOD MOON, 01/11/2026]** Người dùng trả lời: **“GDD — Xử lý Zimbo sau Blood Moon: A. Tồn tại nhưng trở lại sức mạnh bình thường”**.

- **Khi trời sáng:** Blood Moon kết thúc; nhịp sinh quái nền tăng cường và các đợt bùng phát riêng của Blood Moon dừng lại, hệ sinh quái trở về quy luật bình thường của World.
- **Zimbo còn sống không tự biến mất:** Những Zimbo xuất hiện trong Blood Moon mà chưa bị tiêu diệt vẫn tồn tại theo cơ chế quản lý đối tượng/Chunk/World thông thường; không biến mất chỉ vì trời sáng.
- **Loại bỏ sức mạnh cộng thêm của Blood Moon:** Zimbo còn sống trở về **mức chỉ số bình thường tương ứng loại Zimbo và độ khó đã tiến triển theo ngày của World**, không giữ HP tối đa/sát thương/tốc độ tăng cường riêng cho Blood Moon. Điều này **không có nghĩa reset sức mạnh về ngày đầu tiên**, vì §176 đã chốt độ khó thường tăng theo thời gian sinh tồn.
- **Chưa chốt:** cách tính **HP hiện tại khi MaxHP giảm** từ mức Blood Moon về bình thường (theo tỉ lệ phần trăm, trừ phần cộng thêm, hay phương án khác); không mặc định hồi đầy máu. Các tình trạng AI/hành vi, trạng thái damage đang áp dụng, save/load giữa đêm và khi trở lại trời sáng, phạm vi đối tượng còn sống cũng cần quy tắc kỹ thuật khi triển khai. Không tự hiểu rằng Zimbo còn sống sẽ được chữa lành hoặc dịch chuyển. Chưa có bằng chứng đã code/test trong Unity.

#### Câu GDD Q197 — Phạm vi tăng sức mạnh Zimbo khi Blood Moon bắt đầu

**[ĐÃ CHỐT — A: TOÀN BỘ ZIMBO ĐANG SỐNG NHẬN BUFF BLOOD MOON, 01/11/2026]** Người dùng trả lời: **“GDD — Phạm vi tăng sức mạnh Zimbo khi Blood Moon bắt đầu: A. Tất cả Zimbo đang sống đều được tăng sức mạnh”**.

- **Khi Blood Moon bắt đầu, tất cả Zimbo đang sống thuộc World/sự kiện đều nhận sức mạnh Blood Moon**, kể cả những Zimbo đã sinh ra trước khi trời tối. Không giới hạn buff chỉ cho Zimbo sinh trong đêm Blood Moon.
- **Zimbo sinh thêm trong khi sự kiện đang diễn ra cũng mang sức mạnh Blood Moon**, nhất quán cơ chế tăng HP tối đa, sát thương và tốc độ đã chốt. Cách áp dụng cho những Zimbo ở Chunk đang unload/không có GameObject hoạt động phải thiết kế cùng dữ liệu World và Chunk streaming/Save-Load; không mặc định mọi Zimbo unload đều có đối tượng Unity còn sống.
- **Khi trời sáng, mọi Zimbo còn sống mất phần sức mạnh tăng riêng vì Blood Moon và tiếp tục tồn tại**, trở về sức mạnh bình thường theo độ khó tăng dần của World (§176). Không tự xóa Zimbo, không tự hồi đầy HP, không tự reset chỉ số về ngày đầu, không tự đưa Zimbo tới vị trí khác.
- **Đã chốt tại Phụ lục A ngay dưới:** giữ nguyên **tỷ lệ phần trăm HP hiện tại** khi MaxHP tăng/giảm do bật/tắt buff Blood Moon. **Chưa chốt:** hệ số tăng buff, quy tắc làm tròn, cách biểu diễn và cập nhật trạng thái Zimbo lưu qua Chunk/World, thứ tự áp dụng damage vào khoảnh khắc chuyển trạng thái. Các hệ số cân bằng phải chỉnh được Inspector theo §77. Quyết định này chỉ là GDD, chưa có chứng cứ code/test Unity.

#### Câu GDD Q198 — HP Zimbo khi buff Blood Moon thay đổi

**[ĐÃ CHỐT — A: GIỮ NGUYÊN TỶ LỆ HP KHI MAXHP THAY ĐỔI TRONG BLOOD MOON, 01/11/2026]** Người dùng chọn: **“GDD — HP Zimbo khi buff Blood Moon thay đổi: A. Giữ tỷ lệ phần trăm HP”**.

- Khi bắt đầu Blood Moon, Zimbo nhận buff làm **MaxHP tăng** nhưng **tỷ lệ HP hiện tại / MaxHP vẫn giữ nguyên** (ví dụ minh họa: 50/100 HP → 100/200 HP khi MaxHP giả sử tăng gấp đôi). Không tự hồi đầy HP.
- Khi trời sáng, buff Blood Moon được tháo và **MaxHP giảm về mức bình thường tương ứng loại Zimbo cùng độ khó theo ngày**, **tỷ lệ HP hiện tại cũng được giữ nguyên**. Ví dụ minh họa: nếu còn 25% HP trước khi gỡ buff thì sau khi gỡ buff vẫn còn 25% HP. Không reset HP về mức ngày đầu và không giữ nguyên con số HP tuyệt đối khi MaxHP thay đổi.
- **Đặc tả quan hệ:** HP_mới = (HP_cũ / MaxHP_cũ) × MaxHP_mới (với MaxHP hợp lệ), giới hạn trong [0, MaxHP_mới]. Zimbo đã hết HP không được sống lại chỉ nhờ sự kiện thay đổi buff; giá trị MaxHP bằng/nhỏ hơn 0 phải xử lý an toàn trong code. **Chưa chốt** quy tắc làm tròn nếu HP lưu bằng số nguyên và các trường hợp biên kỹ thuật khác; các hệ số buff/MaxHP cụ thể vẫn chưa chốt và cần cấu hình Inspector (§77).
- **Kết hợp các quyết định Phụ lục A trước:** Buff HP/sát thương/tốc độ áp dụng cho mọi Zimbo đang sống khi đêm Blood Moon bắt đầu cũng như Zimbo sinh ra trong đêm; sau bình minh Zimbo còn sống vẫn ở lại, mất buff nhưng không tự biến mất. Đây mới là quyết định thiết kế, **chưa chứng minh code/test Unity**.

#### Câu GDD Q199 — Hiển thị lịch World và trăng tròn

**[ĐÃ CHỐT MỘT PHẦN — HIỂN THỊ LỊCH WORLD VÀ MỐC TRĂNG TRÒN, LỰA CHỌN D + GHI CHÚ 01/11/2026]** Người dùng chọn **“D. Khác / Chưa quyết định”** và ghi chú trực tiếp: **“UI game sẽ hiện ngày tháng thế giới trong game và trăng tròn tương ứng với ngày 15 và 30 có thể lệch 1-2 ngày”**. Phải **ưu tiên ghi chú**; không hiểu nhãn D là từ chối tất cả nội dung đã mô tả.

- **[ĐÃ XÁC NHẬN]** UI game có **hiển thị ngày và tháng theo lịch của chính World trong game**. Đây là lịch nội bộ game, không mặc định lấy ngày tháng ngoài đời, không tự thêm hiển thị năm hoặc giờ nếu chưa chốt. Phối hợp UI tối giản đã duyệt tại §182; vị trí/cách hiện trên HUD hay menu chưa được người dùng xác định.
- **[ĐÃ XÁC NHẬN THEO LỜI NGƯỜI DÙNG]** Mốc **trăng tròn có quan hệ với các ngày 15 và 30**, cho phép **lệch 1–2 ngày**. Ghi nguyên hai mốc này; không tự sửa '30' thành trăng non, không tự gán mỗi tháng chính xác 30 ngày, cũng không tự tuyên bố lịch này tuân theo chu kỳ Mặt Trăng ngoài đời.
- **[ĐÃ ĐƯỢC LÀM RÕ Ở PHẦN TIẾP THEO]** Người dùng đã chọn **một kỳ trăng tròn mỗi tháng World**, không phải hai kỳ. **Chưa chốt** lịch của game mô phỏng lịch âm hay lịch riêng, số ngày/tháng, số tháng/năm, ngày bắt đầu World, cách chọn ngày lệch và việc Player nhìn thấy hình pha trăng ngoài World. Mốc ngày 15/30 được người dùng nêu khi chưa chắc về thiên văn; xem phần giải thích và câu hỏi bên dưới, không mặc định ngày 30 âm lịch là trăng tròn.
- **[PHÂN BIỆT HAI LOẠI DAO ĐỘNG]** Ghi chú **lệch 1–2 ngày quanh mốc 15/30** đang áp dụng cho **mốc trăng tròn** theo lời người dùng. Quy tắc Blood Moon **có thể sớm/muộn vài đêm quanh đêm trăng tròn thực tế của game** đã được chốt riêng trước đó. Không được gộp hai mức lệch hoặc tự cộng/trừ chúng thành một con số cố định trước khi hỏi làm rõ lịch.
- Không mặc định thêm widget lịch trăng, pha trăng nhìn thấy trên bầu trời, hệ thống lịch âm ngoài đời, số trăng tròn/tháng, hoặc cảnh báo Blood Moon khác với tab nhỏ đã chốt. Các thời điểm từ lịch trăng cần được lưu khôi phục nhất quán theo World/Seed/Save-Load khi triển khai; đây chưa phải bằng chứng code/test.

#### Câu GDD Q200 — Số lần trăng tròn mỗi tháng World

**[ĐÃ CHỐT — B, MỘT KỲ TRĂNG TRÒN MỖI THÁNG TRONG WORLD; NGÀY CỤ THỂ CHƯA CHỐT, 01/11/2026]** Người dùng chọn **“B. Một kỳ trăng tròn mỗi tháng, quanh ngày 15 hoặc 30”**, đồng thời hỏi **“tôi không chắc nhưng ngày trăng tròn thật thì nó ngày nào”**.

- **[ĐÃ CHỐT THEO Ý NGƯỜI DÙNG]** Mỗi **tháng của lịch World trong game có một kỳ trăng tròn**; không mặc định hai kỳ trăng tròn/ngày 15 và 30 trong cùng một tháng. UI tiếp tục hiển thị **ngày và tháng trong World**, không đồng nghĩa phải có lịch âm Việt Nam thực tế.
- **[CẦN XÁC NHẬN SAU KHI GIẢI THÍCH THIÊN VĂN]** Mốc **15 hoặc 30** mà người dùng chọn là diễn đạt đang cân nhắc, **không phải xác nhận đã biết ngày trăng tròn thật**. Trăng tròn ngoài đời lặp lại khoảng **29,5 ngày** và trong **lịch âm (ngày 1 gần trăng mới)** thường nằm gần ngày **15–16 âm lịch**; ngày 29–30 âm lịch gần **trăng mới**, không phải kỳ trăng tròn thứ hai. Trong **lịch dương**, trăng tròn có thể rơi vào nhiều ngày khác nhau, không cố định ngày 15/30. Dữ kiện thiên văn chỉ nhằm làm rõ; **chưa tự sửa lựa chọn của người dùng thành “ngày 15 cố định” hoặc ép áp dụng lịch âm**. Nguồn tham khảo: NASA Moon Phases (https://science.nasa.gov/moon/moon-phases/) và US Naval Observatory (https://aa.usno.navy.mil/faq/moon_phases).
- **[GIỮ QUY TẮC BLOOD MOON ĐÃ CHỐT]** Chính xác một Blood Moon cho mỗi kỳ trăng tròn trong World; đêm Blood Moon có thể lệch sớm hoặc muộn vài đêm quanh trăng tròn; diễn ra trọn một đêm, từ tối đến sáng. Độ lệch **1–2 ngày** của lời ghi chú trước dành cho mốc pha trăng theo lịch còn cần xác nhận, **không tự đồng nhất** với độ lệch của Blood Moon quanh mốc trăng tròn.
- **[CHƯA CHỐT]** Game dùng kiểu lịch mô phỏng **tháng âm 29/30 ngày với một lần trăng tròn khoảng ngày 15–16**, hay **tháng World tùy thiết kế với trăng tròn dao động theo lịch riêng**; chưa chốt số ngày/tháng, cách bù ngày/trôi lịch, ngày bắt đầu, cách hiển thị hình mặt trăng trong World và ngày trăng tròn thực tế được tính như thế nào. Thông số phải có khả năng cấu hình nếu triển khai (§77); vẫn là quyết định GDD, chưa code/test.

#### Câu GDD Q201 — Cách tính lịch World

**[ĐÃ CHỐT — C + GHI CHÚ “LỊCH DƯƠNG”, 01/11/2026]** Người dùng trả lời **“GDD — Cách tính lịch World: C. Khác / Chưa quyết định. Ghi chú: lịch dương”**. **Ghi chú tự do có giá trị quyết định cao hơn nhãn C**: lịch dùng cho World trong Zimbo.exe là **lịch dương**, không dùng lịch âm làm hệ lịch chính.

- **[ĐÃ CHỐT]** UI tiếp tục hiển thị **ngày/tháng của World theo lịch dương trong game**. Các quyết định chưa chốt không được tự biến thành yêu cầu dùng tháng âm 29/30 ngày, hoặc bắt buộc trăng tròn vào ngày 15–16 dương lịch. Phân biệt ngày tháng trong World với ngày tháng thời gian thực ngoài đời; không mặc định lịch game đồng bộ ngày hệ điều hành.
- **[THÔNG TIN THỰC TẾ ĐỂ TRÁNH MÂU THUẪN]** Trăng tròn không cố định vào một ngày dương lịch. Chu kỳ giữa hai lần trăng tròn khoảng 29,53 ngày; nếu dùng lịch dương kiểu thông dụng (tháng dài 28–31 ngày) và mô phỏng chu kỳ thiên văn, **thỉnh thoảng có tháng dương lịch không có trăng tròn hoặc có hai lần trăng tròn**. Đó là thông tin nền, **không phải cơ chế đã được người dùng duyệt cho game**.
- **[ĐÃ GIẢI QUYẾT BẰNG QUYẾT ĐỊNH TIẾP THEO — 02/11/2026]** Người dùng chọn **lịch dương cách điệu với chính xác một trăng tròn mỗi tháng World**, giữ một Blood Moon ứng với mỗi kỳ trăng tròn. **Không áp dụng** nhánh mô phỏng thiên văn có tháng 0 hoặc 2 trăng tròn. Cần xem mục quyết định chi tiết ở dưới; chưa chốt ngày xuất hiện trong tháng.
- **[CHƯA CHỐT]** Tháng/năm World có áp dụng chính xác số ngày của lịch Gregory (tháng 28/29/30/31 ngày, năm nhuận) hay không, cách neo mốc trăng tròn và độ lệch 1–2 ngày đã đề cập, sự liên hệ giữa lệch trăng tròn và lệch đêm Blood Moon, hiển thị pha trăng trên bầu trời, cách lưu lịch theo World/Seed. Không tự ấn định ngày trăng tròn hoặc số Blood Moon một tháng khác với quy tắc đã duyệt cho đến khi hỏi rõ.

#### Câu GDD Q202 — Chu kỳ trăng trên lịch dương

**[ĐÃ CHỐT — B: LỊCH DƯƠNG CÁCH ĐIỆU, CHÍNH XÁC MỘT KỲ TRĂNG TRÒN MỖI THÁNG WORLD, 02/11/2026]** Người dùng trả lời nguyên văn: **“GDD — Chu kỳ trăng trên lịch dương: B. Lịch dương cách điệu, đúng một trăng tròn mỗi tháng World”**.

- **Lịch dùng để hiển thị ngày và tháng trong UI World là lịch dương** theo lựa chọn trước. **Lịch trăng là cơ chế game cách điệu**, không nhất thiết tuân thủ chu kỳ thiên văn xấp xỉ 29,53 ngày ngoài đời.
- **Chính xác một mốc trăng tròn trong mỗi tháng của World.** Không có tháng không có trăng tròn, không có tháng có hai trăng tròn, kể cả các tháng dài ngắn khác nhau. **Ngày xuất hiện trong tháng có thể dao động**; chưa tự ấn định mốc ngày 15 hay biên độ lệch.
- **[ĐÍNH CHÍNH SAU ĐÓ — ÁP DỤNG HIỆN HÀNH]** Trăng tròn **chính là Blood Moon**, một đêm duy nhất mỗi tháng World, ngày 14–16. Phần phân biệt ngày trăng tròn và ngày Blood Moon ở các lựa chọn trước đã bị hủy theo ghi chú cuối của người dùng. Cần lưu/sinh lịch nhất quán giữa các lần Save/Load; các quy tắc thời lượng sự kiện, cảnh báo, nhịp xuất hiện Zimbo và buff HP vẫn giữ nguyên.
- **Đính chính trạng thái ở mục lịch dương ngay phía trên:** hai lựa chọn “mô phỏng thiên văn” và “cách điệu” đã được người dùng giải quyết theo **cách điệu**. Những phát biểu rằng lịch dương thiên văn có thể có 0 hoặc 2 lần trăng tròn/tháng chỉ là kiến thức thực tế, **không áp dụng cho lịch trăng game đã chốt**.
- **[LỊCH SỬ — ĐÃ ĐƯỢC THAY THẾ 02/11/2026]** Từng cân nhắc trăng tròn ngày 13–17 với độ lệch so với Blood Moon, nhưng người dùng đã sửa rõ: **chỉ một đêm trăng tròn đồng thời là Blood Moon**, trong **ngày 14–16**. Không tạo hai mốc. **[CHƯA CHỐT]** Cách chọn ngày 14–16, độ dài từng tháng/năm/năm nhuận, biểu diễn trăng trong World và Save/Load; chưa code/test Unity.

**[LỊCH SỬ — CÁC QUYẾT ĐỊNH CŨ ĐÃ ĐƯỢC SỬA]** Trước đây người dùng đã chọn trăng tròn quanh ngày 15 ±1–2 ngày (13–17), sau đó sửa câu hỏi về độ lệch Blood Moon bằng lựa chọn C và ghi chú **“14-16”**. Việc trợ lý tách thành **ngày trăng tròn 13–17** và **ngày Blood Moon 14–16** rồi hỏi giới hạn khoảng cách là **cách diễn giải sai ý định cuối cùng**. Đặc tả cũ **13–17 và cơ chế độ lệch giữa hai đêm không còn hiệu lực**.

#### Câu GDD Q203 — Liên kết ngày Blood Moon với trăng tròn

**[ĐÃ CHỐT MỚI NHẤT — TRĂNG TRÒN CHÍNH LÀ BLOOD MOON, 02/11/2026]** Người dùng trả lời **“GDD — Liên kết ngày Blood Moon với trăng tròn: C. Khác / Chưa quyết định. Ghi chú: chỉ 1 ngày trăng tròn và đó cũng là trăng máu chứ không chia khái niệm như thế”**.

- **Một đêm duy nhất:** Trong **mỗi tháng của World**, chỉ có **một đêm trăng tròn**, đồng thời **chính là đêm Blood Moon**. Không tồn tại trăng tròn bình thường vào một ngày khác trong cùng kỳ, không có hai hệ đếm lịch/song song, không áp thuật toán dịch ngày giữa trăng tròn và Blood Moon.
- **Ngày hợp lệ trong tháng:** Sử dụng ghi chú mới nhất **“14-16”**: đêm trăng tròn/Blood Moon xảy ra vào **một trong ba ngày 14, 15 hoặc 16**. **Chỉ một ngày được chọn mỗi tháng**, không kéo dài 3 ngày. Ngày 15 là mốc giữa. **Không áp ngày 13 hay 17** trong đặc tả mới. Cách chọn đã chốt tại mục tiếp theo: **ngẫu nhiên chọn một trong ba ngày 14, 15 hoặc 16 theo từng tháng**; phương pháp RNG/phân phối vẫn chưa chốt.
- **Hệ lịch:** UI hiển thị ngày và tháng World theo **lịch dương cách điệu**; một sự kiện trăng tròn/Blood Moon mỗi tháng bất kể số ngày của tháng. Đây là luật game, không phải mô phỏng thiên văn thực tế. Cần lưu lựa chọn ngày và trạng thái sự kiện nhất quán cùng World khi Save/Load.
- **Gameplay Blood Moon giữ nguyên:** Diễn ra **từ tối tới sáng** của đêm đó; trước khi trời tối có dấu hiệu môi trường, khi tối bắt đầu xuất hiện **tab cảnh báo nhỏ không cản gameplay**. Zimbo sinh liên tục, xen các đợt tăng mạnh; số lượng/tần suất và HP/sát thương/tốc độ tăng; tất cả Zimbo còn sống cùng Zimbo sinh mới được buff. Khi sáng Zimbo sống sót **không biến mất**, mất buff và trở về sức mạnh thường theo ngày. Khi MaxHP thay đổi vẫn **giữ tỷ lệ phần trăm HP**.
- **Đã chốt ở mục tiếp theo:** chọn ngày 14–16 **ngẫu nhiên theo từng tháng World**. **Chưa chốt:** trọng số/phân phối, chiều dài các tháng/năm/năm nhuận của World, cách thể hiện pha trăng trong World, seed và cách Save/Load thực hiện. Thông số triển khai phải cấu hình Inspector theo §77. **Đây là quyết định GDD, chưa có code/test Unity**.

#### Câu GDD Q204 — Cách chọn ngày trăng tròn/Blood Moon

**[ĐÃ CHỐT — A: CHỌN NGẪU NHIÊN NGÀY TRĂNG TRÒN / BLOOD MOON TRONG 14–16 MỖI THÁNG WORLD, 02/11/2026]** Người dùng chọn trực tiếp: **“GDD — Cách chọn ngày trăng tròn/Blood Moon: A. Ngẫu nhiên một ngày trong 14–16 mỗi tháng”**.

- **Mỗi tháng World có chính xác một đêm trăng tròn, cũng chính là Blood Moon**, được **chọn ngẫu nhiên một lần trong ba ngày 14, 15 hoặc 16** của tháng. **Không có ngày trăng tròn riêng rồi một sự kiện Blood Moon lệch sau đó**, không tạo ba đêm liên tiếp, không bắt buộc luôn ngày 15 hoặc chạy chuỗi 14→15→16 cố định.
- **Tính ngẫu nhiên áp dụng riêng từng tháng**. Ngày được chọn cho tháng đó phải ổn định theo dữ liệu World khi chơi, Save/Load hoặc tải Chunk; không tự chọn lại vào mỗi lần vào World hoặc mỗi khi mở UI, tránh thay đổi sự kiện đã lên lịch. **Chưa quyết định phương pháp hiện thực**: lựa chọn thông qua Seed/ngày/tháng/giá trị RNG lưu ở World, hoặc cách tương đương.
- **Không tự gán xác suất** ngày 14/15/16 là bằng nhau hay có trọng số, không tự chọn ngày tháng đầu tiên/khởi đầu World. Các tham số liên quan phải có khả năng cấu hình phù hợp trong Unity Inspector (§77).
- **Giữ nguyên các quyết định Blood Moon trước:** từ tối đến sáng; dấu hiệu môi trường rồi tab nhỏ không ngắt gameplay; Zimbo sinh liên tục kèm các đợt bùng phát, buff mật độ + HP/sát thương/tốc độ cho mọi Zimbo đang sống; khi sáng Zimbo sống sót vẫn tồn tại, bỏ buff và giữ nguyên tỷ lệ HP khi MaxHP đổi. Đây mới là thiết kế, **chưa có bằng chứng code/test Unity**.

#### Câu GDD Q205 — Độ dài tháng trong lịch World

**[ĐÃ CHỐT — A: LỊCH DƯƠNG WORLD THEO SỐ NGÀY THÁNG THỰC TẾ VÀ NĂM NHUẬN, 02/11/2026]** Người dùng chọn trực tiếp: **“GDD — Độ dài tháng trong lịch World: A. Lịch dương thực tế, tháng 28/29/30/31 ngày và năm nhuận”**.

- **Lịch ngày/tháng/năm trong World tuân theo lịch dương thông dụng (Gregory):** Tháng 1, 3, 5, 7, 8, 10, 12 có **31 ngày**; tháng 4, 6, 9, 11 có **30 ngày**; tháng 2 có **28 ngày**, hoặc **29 ngày trong năm nhuận**.
- **Quy tắc năm nhuận theo Gregory:** Năm chia hết cho 4 là năm nhuận, **trừ** năm chia hết cho 100, **nhưng** năm chia hết cho 400 vẫn là năm nhuận. Như vậy năm thường có **365 ngày**, năm nhuận có **366 ngày**. Đây là quy tắc của hệ lịch mà người dùng đã chọn, không phải cơ chế ngẫu nhiên.
- **Lịch dương chuẩn — lịch trăng cách điệu:** Dù số ngày tháng và năm nhuận giống ngoài đời, **lịch trăng/Blood Moon vẫn là luật riêng của game**: **một đêm trăng tròn chính là Blood Moon trong mỗi tháng**, được **chọn ngẫu nhiên từ 14, 15, 16**. Không áp mô phỏng trăng thiên văn 29,53 ngày dẫn đến tháng 0 hay 2 lần trăng tròn. Không có lịch trăng tròn riêng lệch ngày so với Blood Moon.
- **Giữ nguyên giao diện:** UI hiện **ngày và tháng trong World** theo quyết định đã chốt. **Chưa chốt** liệu hiển thị thêm năm, tên tháng/định dạng ngày hay giờ. Thời gian World vận hành nội bộ, **không tự đồng bộ với đồng hồ máy tính**.
- **Đã chốt bổ sung ngay dưới:** ngày/tháng của **World mới là 01/01 cố định**, không chọn ngẫu nhiên. **Chưa chốt:** **năm đầu tiên** của World, định dạng hiển thị, số phút thời gian thực cho một ngày game, ngẫu nhiên 14–16 theo xác suất nào, phương pháp Seed/Save/Load. Hệ lịch cần tiến ngày/tháng/năm chính xác kể cả khi đổi tháng và qua ngày nhuận, không tạo nhiều Blood Moon trong một tháng khi tải lại. Mọi đặc tả ở đây là **thiết kế đã chốt, chưa chứng minh code/test Unity**.

#### Câu GDD Q206 — Ngày bắt đầu World mới

**[ĐÃ CHỐT — A: NGÀY KHỞI ĐẦU WORLD MỚI CỐ ĐỊNH LÀ 01/01, 02/11/2026]** Người dùng trả lời nguyên văn: **“GDD — Ngày bắt đầu World mới: A. Cố định ngày 1/1, năm khởi đầu chốt riêng”**.

- **Khi tạo bất kỳ World mới nào, ngày/tháng trong lịch World luôn bắt đầu ở 01/01.** Không ngẫu nhiên hóa ngày/tháng khởi đầu và không mặc định đưa lựa chọn ngày khởi đầu cho Player ở màn hình tạo World. **[ĐÃ CHỐT SAU ĐÓ] Năm đầu World là 2050, nên mọi World mới bắt đầu 01/01/2050; xem quyết định cập nhật ở dưới.** Không lấy năm theo đồng hồ máy.
- **Ngày tháng World chạy theo lịch dương Gregory** như phần trên: tháng 28/29/30/31 ngày và năm nhuận đúng quy tắc; ngày hôm sau 31/12 sẽ sang 01/01 năm tiếp theo. Hệ thống không tự đồng bộ ngày tháng với đồng hồ thật của máy.
- **Blood Moon giữ nguyên:** Tháng đầu tiên cũng là một tháng World có một đêm trăng tròn **chính là Blood Moon** vào **một ngày ngẫu nhiên thuộc 14, 15, 16**, và các tháng sau cũng vậy. Không phát sinh Blood Moon vào ngày khởi đầu 01/01 do quy tắc mới; ngày được chọn của mỗi tháng phải ổn định qua Save/Load, không quay lại 01/01 khi vào World đã tồn tại.
- **[NĂM ĐÃ CHỐT TRONG QUYẾT ĐỊNH SAU]** Năm khởi đầu là **2050**, World mới bắt đầu 01/01/2050. **Chưa chốt:** giờ bắt đầu khi World mới được tạo (ban ngày hoặc ban đêm), số phút thực tế tương ứng một ngày game, năm có xuất hiện trên UI hay không, phương pháp Seed/Save/Load, phân phối xác suất ngày Blood Moon. Những mục chưa chốt không được tự xác định thay cho người dùng. Đây là quy tắc thiết kế, chưa có bằng chứng đã triển khai/kiểm thử trong Unity.

#### Câu GDD Q207 — Năm bắt đầu World mới

**[ĐÃ CHỐT — ĐÍNH CHÍNH MỚI NHẤT D + GHI CHÚ: WORLD MỚI BẮT ĐẦU 01/01/2050, 02/11/2026]** Người dùng ban đầu chọn **“B. Năm 2026, bắt đầu 01/01/2026”** và giải thích **“năm hiện tại của trò chơi”**, sau đó **chủ động đổi quyết định** bằng câu trả lời gần nhất: **“GDD — Năm bắt đầu World mới: D. Khác / Chưa quyết định. Ghi chú: tôi muốn đổi lại là năm 2050”**. **Ghi chú cuối chốt rõ số năm 2050**, không được hiểu là chưa quyết định. **QUY TẮC HIỆN HÀNH: 01/01/2050.** Mọi chỉ dẫn trước đó nêu 2026 chỉ còn là lịch sử bị thay thế.

- **Tất cả World mới bắt đầu đúng ngày 01 tháng 01 năm 2050 (01/01/2050)** trong lịch nội bộ World. **Năm 2050 là “năm hiện tại của trò chơi” tại thời điểm mở đầu**, tức mốc thời gian bối cảnh game, **không phải năm thực tế đọc từ máy tính**. Không đồng bộ ngày tháng theo thời gian ngoài đời hoặc ngày tạo World.
- **Năm game tăng dần theo thời gian:** Sử dụng lịch dương Gregory với tháng 28/29/30/31 ngày; tháng 2 năm 2050 có 28 ngày (2050 không nhuận). Khi qua 31/12/2050, World sang 01/01/2051; quy tắc nhuận tiếp tục như thật, năm nhuận kế tiếp là 2052. **World đã lưu phải tiếp tục mốc thời gian của World đó**, không reset về 01/01/2050 khi Save/Load.
- **Blood Moon giữ nguyên:** Mỗi tháng World có duy nhất **một đêm trăng tròn, chính là Blood Moon**, chọn ngẫu nhiên vào đêm 14, 15 hoặc 16 của tháng đó, không phân ra hai sự kiện. Tháng 1 năm 2050 cũng tuân theo cơ chế này. Lịch Blood Moon của mỗi tháng cần giữ ổn định khi tải World, tránh chọn lại ngày đã định.
- **UI:** Đã chốt hiển thị ngày/tháng World. **Chưa chốt có hiển thị năm 2050/2051/... trên HUD hay không**, định dạng hoặc vị trí cụ thể. **[GIỜ KHỞI ĐẦU ĐÃ CHỐT Ở MỤC TIẾP THEO: 06:00]**; chưa chốt thời lượng chu kỳ ngày/đêm, phân phối xác suất chọn 14–16, thuật toán Seed/Save-Load. Đây chỉ là đặc tả GDD, **không đồng nghĩa đã code/test Unity**.

#### Câu GDD Q208 — Giờ bắt đầu World mới

**[ĐÃ CHỐT — A: WORLD MỚI BẮT ĐẦU 06:00 SÁNG NGÀY 01/01/2050, 02/11/2026]** Người dùng trả lời trực tiếp: **“GDD — Giờ bắt đầu World mới: A. 06:00 sáng”**.

- **Mốc thời gian khởi đầu đầy đủ:** Mọi World mới đều bắt đầu **06:00 ngày 01/01/2050 theo giờ và lịch nội bộ World**; cùng một mốc ở mọi World mới, không ngẫu nhiên giờ, không lấy giờ/ngày thực tế từ hệ điều hành và không mặc định cho Player chọn giờ ở màn hình tạo World.
- **06:00 là giờ bắt đầu được duyệt**, không đồng nghĩa đã chốt rằng **mặt trời mọc đúng 06:00**, thời tiết luôn sáng rõ lúc đó, hoặc cùng một giờ bình minh/hoàng hôn ở mọi mùa. Giờ sáng/tối và điều kiện môi trường còn phải quyết định riêng nếu cần.
- **Khi Save/Load**, World tiếp tục tại ngày/tháng/năm/**giờ** đã lưu, không đặt lại 06:00 ngày 01/01/2050. Lịch Gregorian với tháng 28/29/30/31 và năm nhuận tiếp tục áp dụng. Mỗi tháng có **một đêm trăng tròn, cũng chính là Blood Moon**, chọn ngẫu nhiên trong các ngày 14–16 như đã chốt, không liên quan việc World bắt đầu lúc 06:00 ngày 1/1.
- **[CHƯA CHỐT]** Một ngày 24 giờ World quy đổi sang bao nhiêu phút thời gian thực; xác suất chọn ngày 14–16, cách lưu seed/RNG và lịch sự kiện; các mốc sáng/tối, mùa, định dạng giờ và năm trên UI. Chưa được hiểu là tính năng đã code/test Unity; các giá trị thời gian/balancing khi triển khai phải cấu hình phù hợp trong Inspector theo §77.

#### Câu GDD Q209 — Thời lượng một ngày World

**[ĐÃ CHỐT — D + GHI CHÚ: 1 NGÀY WORLD = 15 PHÚT THỰC, 02/11/2026]** Người dùng trả lời: “GDD — Thời lượng một ngày World: D. Khác / Chưa quyết định. Ghi chú: 15 phút”. **Ghi chú tự do chốt giá trị cụ thể 15 phút**, không hiểu nhãn D là chưa quyết định.

- **[ĐÃ CHỐT]** Một chu kỳ **24 giờ World tương ứng 15 phút thời gian chơi thực tế** khi World đang chạy bình thường và không Pause. Tốc độ quy đổi đều của đồng hồ: **1 giờ World = 37,5 giây thực**, **1 phút World = 0,625 giây thực**, hệ số **96 lần** so với thời gian thực. Đây là phép quy đổi từ giá trị đã duyệt, không phải cơ chế tăng tốc khác.
- **[ĐÃ CHỐT TỪ TRƯỚC, GIỮ NGUYÊN]** World mới bắt đầu lúc **06:00 ngày 01/01/2050**. Lịch dương Gregory, năm nhuận và đúng một đêm trăng tròn cũng là Blood Moon, chọn ngẫu nhiên vào 14/15/16 từng tháng, vẫn áp dụng. Tốc độ 15 phút/ngày không làm đổi số ngày trong tháng hay lịch Blood Moon.
- **[GIỚI HẠN PHẠM VI]** Quy đổi áp dụng lúc World đang chạy bình thường, không Pause. Chưa chốt đồng hồ game chạy khi mở Inventory/Crafting/menu chọn thẻ hay các loại pause khác; không tự giả định hệ thống khác (Crafting, cây, đói khát, hiệu ứng, cooldown) sử dụng cùng thang thời gian nếu GDD chưa nói rõ. Chưa chọn giờ bình minh/hoàng hôn, độ dài phần sáng/tối, xác suất chọn ngày Blood Moon, cách thực thi seed/save hay cách hiển thị giờ/năm.
- **[TRẠNG THÁI]** Đây là **quyết định GDD**, chưa xác nhận đã triển khai hoặc test trên Unity. Khi thực hiện cho phép cấu hình thời lượng ngày trong Inspector theo §77; giá trị thiết kế đã duyệt là 15 phút, không tự sửa thành 24/48/60 phút.

**[ĐÃ GIẢI QUYẾT 02/11/2026]** Mốc sáng/tối đã chốt cố định: 05:00 bắt đầu ban ngày và 19:00 bắt đầu ban đêm. Xem quyết định chi tiết ngay dưới.

#### Câu GDD Q210 — Chu kỳ sáng/tối World

**[ĐÃ CHỐT — B: SÁNG 05:00, TỐI 19:00 CỐ ĐỊNH, 02/11/2026]** Người dùng xác nhận nguyên văn: “GDD — Chu kỳ sáng/tối World: B. Cố định sáng 05:00 tối 19:00.” Đây là quyết định cuối cùng hiện hành về mốc chuyển sáng/tối, thay thế trạng thái “chưa chọn giờ” trong các ghi chú lịch sử phía trên.

- **[ĐÃ CHỐT]** Theo đồng hồ World, **05:00 bắt đầu ban ngày**, **19:00 bắt đầu ban đêm** mỗi ngày, cố định; không đổi giờ theo mùa. Ban ngày tính từ 05:00 đến trước 19:00 (**14 giờ World**), ban đêm từ 19:00 đến trước 05:00 hôm sau (**10 giờ World**).
- **[HỆ QUẢ SỐ HỌC, KHÔNG PHẢI LỰA CHỌN MỚI]** Với quy tắc đã chốt 24 giờ World = 15 phút thực khi World chạy bình thường không Pause: ban ngày tương ứng **8 phút 45 giây thực**, ban đêm **6 phút 15 giây thực**. Đây là quy đổi thời lượng, không mặc định làm thay đổi thời tiết hay độ sáng cụ thể.
- **[LIÊN KẾT BLOOD MOON]** Blood Moon đã chốt là **một đêm trăng tròn duy nhất** trong từng tháng, chọn ngày 14/15/16; vì sự kiện diễn ra **từ tối tới sáng**, cửa sổ theo đồng hồ là **19:00 ngày Blood Moon → 05:00 ngày kế tiếp**. Giữ toàn bộ luật cảnh báo, spawn, buff và kết thúc vào sáng của Phụ lục A; không tự chốt thêm số lượng spawn hoặc hệ số buff.
- **[KHÔNG MÂU THUẪN VỚI WORLD START]** World mới vẫn mở đầu **06:00 ngày 01/01/2050**, tức là đã vào thời gian ban ngày 1 giờ World sau mốc 05:00. Không đổi giờ khởi đầu World thành 05:00.
- **[CHƯA CHỐT]** Cách ánh sáng/bầu trời chuyển tiếp (chuyển ngay hay fade, độ dài bình minh/hoàng hôn), tương tác thời tiết với ánh sáng, đồng hồ có chạy khi mở các UI/menu/không Pause hay không và cách hiển thị giờ trên HUD. Không tự thêm cơ chế thay đổi giờ theo mùa. Các giá trị cấu hình kỹ thuật nếu triển khai tuân theo §77. **Đây là quyết định thiết kế, chưa xác minh code/test Unity.**

**[ĐÃ GIẢI QUYẾT 02/11/2026]** Giao diện gameplay không tự Pause và màn chọn thẻ chỉ mở khi Player chủ động nhấn icon hoặc phần level. Xem quyết định dưới đây.

#### Câu GDD Q211 — Quy tắc Pause khi mở giao diện

**[LỊCH SỬ — QUY TẮC KHÔNG PAUSE BẢNG NÂNG CẤP ĐÃ BỊ ĐÍNH CHÍNH 03/11/2026; GIỮ NGUYÊN QUY TẮC MỞ THỦ CÔNG, 02/11/2026]** Người dùng trả lời nguyên văn: “GDD — Quy tắc Pause khi mở giao diện: C. Không giao diện nào Pause World. Ghi chú: với giao diện chọn thẻ nâng cấp nó không hiện ngay dễ gây cản trở người chơi nên khi lên cấp thì thì chỉ hiện giao diện khi người dùng ấn vào icon hoặc phần level để mở ra phần chọn nâng cấp.” **Ghi chú bổ sung là quy tắc chính thức**, không được bỏ qua chỉ vì đáp án C.

- **[ĐÃ CHỐT]** Các giao diện gameplay gồm **Inventory, Crafting, xây dựng (Build UI) và lựa chọn thẻ nâng cấp** không làm Pause World khi được mở. **World Time, Zimbo và các diễn biến gameplay tiếp tục hoạt động** trong lúc những giao diện này hiển thị. Không tạo ưu tiên Pause riêng cho màn chọn thẻ.
- **[ĐÃ CHỐT]** Khi Player đạt level mới, **không tự bật hoặc ép hiện màn chọn thẻ nâng cấp**. Thay vào đó, người chơi **chủ động nhấn vào icon nâng cấp hoặc phần level trên giao diện** để mở lựa chọn. Tránh che màn hình hoặc làm gián đoạn chiến đấu ngay thời điểm lên cấp.
- **[GIỮ NGUYÊN §186]** Khi Player mở phần chọn thẻ, game đưa ra **một số thẻ nâng cấp ngẫu nhiên để Player chọn một**. Không tự biến thành hệ chọn mọi thẻ, không trao thẻ tự động. Chưa chốt số thẻ hiển thị/xác suất.
- **[KHÔNG SUY DIỄN]** Chưa quyết định cách tích lũy nhiều lượt chọn thẻ nếu Player lên nhiều level nhưng chưa mở icon, có thể đóng UI mà chưa chọn hay không, trạng thái thông báo icon khi còn lượt nâng cấp, có cấp thẻ mới ngay khi quay lại UI không, hoặc cơ chế ngăn Player bị tấn công khi menu đang mở (không có pause không đồng nghĩa miễn nhiễm). Không coi người dùng đã yêu cầu một hệ thống 'queue' cụ thể.
- **[PHÂN BIỆT PAUSE CHỦ ĐỘNG]** Quy tắc không tự Pause khi mở giao diện gameplay không đồng nghĩa người dùng đã bãi bỏ cơ chế **Pause game chủ động/thoát World/lưu game** nếu được định nghĩa riêng. Chưa chốt chi tiết menu Pause riêng; vẫn giữ quy tắc §145: thoát World chơi đơn thì lưu và tạm dừng tiến độ Crafting.
- **[TRẠNG THÁI]** Đây là thiết kế được người dùng phê duyệt, **chưa xác minh triển khai/test Unity**. Khi code cần đảm bảo lựa chọn không chặn tiếp diễn World và không tự mở lúc level tăng.

**[ĐÃ GIẢI QUYẾT 02/11/2026]** Các lượt chọn thẻ chưa sử dụng được tích lũy đầy đủ; Player được chọn một lượt, đóng UI và để các lượt còn lại chọn sau. Xem quyết định dưới đây.

#### Câu GDD Q212 — Xử lý lượt chọn thẻ chưa sử dụng

**[ĐÃ CHỐT — B: TÍCH LŨY TOÀN BỘ LƯỢT CHỌN THẺ, CÓ THỂ ĐÓNG UI ĐỂ CHỌN SAU, 02/11/2026]** Người dùng xác nhận: “GDD — Xử lý lượt chọn thẻ chưa sử dụng: B. Tích lũy toàn bộ, có thể chọn một lượt rồi đóng giao diện và để lượt còn lại sau.”

- **[ĐÃ CHỐT]** Mỗi lượt chọn thẻ nâng cấp mà Player được hưởng khi lên level nhưng chưa sử dụng **được tích lũy đầy đủ**, không mất các lượt trước chỉ vì Player tiếp tục lên level hoặc không mở màn chọn thẻ ngay.
- **[ĐÃ CHỐT]** Khi chủ động nhấn icon hoặc phần level để mở màn nâng cấp, Player **có thể dùng một lượt để chọn một thẻ**, sau đó **đóng giao diện mà không bắt buộc chọn hết**; các lượt còn lại vẫn được giữ để chọn trong lần mở sau. Không tự động ép chọn liên tục đến hết.
- **[GIỮ NGUYÊN]** §186: mỗi lượt mở lựa chọn cung cấp một số thẻ nâng cấp ngẫu nhiên để Player chọn một; số thẻ và cách sinh ngẫu nhiên chưa chốt. UI không tự mở khi lên cấp và **không Pause World** (§ phụ lục quyết định liền trước).
- **[CHƯA CHỐT]** Việc đóng giao diện **trước khi chọn bất kỳ thẻ nào**, bộ thẻ ngẫu nhiên đã hiện có được giữ hay tạo lại khi mở, cách hiển thị số lượt chưa dùng trên icon/level, và quy tắc cụ thể lưu/khôi phục các lượt qua Save/Load. Không tự quyết định các hành vi này từ lựa chọn B.
- **[TRẠNG THÁI]** Quyết định ở mức GDD, chưa có bằng chứng code/test Unity; khi triển khai cần bảo toàn số lượt chưa dùng trong tiến trình Player/World theo nguyên tắc Save/Load đã chốt (§§114–115), không coi chi tiết schema đã được duyệt.

**[ĐÃ GIẢI QUYẾT 02/11/2026]** Đóng/mở UI chưa chọn giữ nguyên bộ thẻ; mỗi thẻ có một lượt roll lại riêng. Xem quyết định mới nhất ngay dưới.

#### Câu GDD Q213 — Bộ thẻ nâng cấp khi đóng giao diện mà chưa chọn

**[ĐÃ CHỐT — A + GHI CHÚ: GIỮ NGUYÊN BỘ THẺ QUA ĐÓNG/MỞ, MỖI THẺ CÓ MỘT LƯỢT ROLL LẠI, 02/11/2026]** Người dùng trả lời: “GDD — Bộ thẻ nâng cấp khi đóng giao diện mà chưa chọn: A. Giữ nguyên bộ thẻ đến khi chọn một thẻ. Ghi chú: các thẻ giữ nguyên dù tắt mở lại. và mỗi thẻ đều có 1 lần roll lại.” Ghi chú là phần bắt buộc của quyết định, không chỉ xác nhận lựa chọn A.

- **[ĐÃ CHỐT]** Khi Player mở một lượt chọn nâng cấp mà chưa chọn thẻ nào rồi đóng giao diện, **bộ thẻ đã xuất hiện giữ nguyên khi mở lại**, không ngẫu nhiên hóa lại toàn bộ chỉ vì đóng/mở UI. Quy tắc áp dụng cho một lượt chọn đang chờ đến lúc Player chọn thẻ cho lượt đó.
- **[ĐÃ CHỐT]** **Mỗi thẻ được hiển thị có đúng một lần roll lại riêng** (reroll một lần trên chính thẻ đó). Không đánh đồng với một lượt roll lại chung cho cả bộ; không tự chuyển sang cơ chế mở UI nhiều lần để reroll miễn phí.
- **[ĐÃ CHỐT TỪ TRƯỚC]** Player tích lũy toàn bộ lượt nâng cấp chưa dùng, có thể chọn một thẻ rồi đóng UI và tiếp tục chọn lượt còn lại sau. Giao diện nâng cấp chỉ mở khi chủ động bấm icon/phần level và **không Pause World**. §186 vẫn yêu cầu mỗi lượt có một số thẻ ngẫu nhiên, Player chọn một.
- **[ĐỀ XUẤT TRIỂN KHAI, CHƯA DUYỆT CHI TIẾT]** Để giữ đúng trạng thái qua đóng/mở, hệ thống cần duy trì ID/nội dung bộ thẻ đang chờ và trạng thái đã roll lại riêng từng vị trí thẻ; việc lưu các trạng thái này qua Save/Load là hệ quả cần bảo đảm theo §§114–115 nhưng cấu trúc dữ liệu chưa chốt.
- **[CHƯA CHỐT]** Một lần roll lại tạo thẻ mới theo quy tắc nào; có được trùng thẻ trong cùng bộ hoặc trùng thẻ cũ không; roll lại có bắt buộc thay sang thẻ khác không; cách hiển thị nút và trạng thái roll đã dùng; khi đã chọn một thẻ, các quyền roll chưa dùng có chuyển sang lượt nâng cấp sau không (không tự mặc định); số lượng thẻ trong bộ. Không biến những điều này thành yêu cầu V1 đã duyệt nếu chưa hỏi người dùng.
- **[TRẠNG THÁI]** Quyết định GDD; chưa có bằng chứng code hoặc kiểm thử Unity. Khi triển khai cần đối chiếu các cơ chế Save/Load và Upgrade UI hiện có.

**[ĐÃ GIẢI QUYẾT 02/11/2026]** Roll lại không trùng thẻ cũ hoặc bất kỳ thẻ đang hiển thị; xem quyết định dưới đây.

#### Câu GDD Q214 — Quy tắc trùng thẻ khi roll lại

**[ĐÃ CHỐT — B: ROLL LẠI KHÔNG TRÙNG THẺ CŨ HOẶC BẤT KỲ THẺ ĐANG HIỂN THỊ, 02/11/2026]** Người dùng xác nhận: “GDD — Quy tắc trùng thẻ khi roll lại: B. Không trùng thẻ cũ và bất kỳ thẻ đang hiển thị.”

- **[ĐÃ CHỐT]** Khi Player dùng **một lượt roll lại riêng của một thẻ**, kết quả bắt buộc là **thẻ khác thẻ ngay trước khi roll tại vị trí đó**, đồng thời **không trùng với bất kỳ thẻ nào khác đang xuất hiện trong cùng bộ lựa chọn hiện hành**. Không chọn từ toàn bộ pool rồi chấp nhận kết quả trùng.
- **[ĐÃ CHỐT TỪ TRƯỚC, GIỮ NGUYÊN]** Mỗi thẻ có **một lượt roll lại riêng**; bộ thẻ và trạng thái roll giữ nguyên khi đóng/mở UI chưa chọn. Lượt lựa chọn thẻ chưa sử dụng được tích lũy, Player chủ động mở qua icon hoặc phần level; UI không Pause World; khi chọn thẻ cho một lượt, các lượt nâng cấp còn lại được giữ.
- **[CHƯA CHỐT — QUAN TRỌNG]** Nếu pool thẻ hợp lệ **không còn thẻ nào khác với thẻ cũ và tất cả thẻ đang hiển thị**, chưa chọn có ẩn/khóa nút roll, cho thao tác nhưng không trừ lượt, hay cách xử lý khác. Không tự cho ra thẻ trùng để thay thế luật đã chốt, không tự tiêu hao lượt roll khi không có kết quả hợp lệ.
- **[CHƯA CHỐT]** Phạm vi pool thẻ theo rarity/điều kiện đủ điều kiện, số thẻ hiển thị mỗi lượt, cách thông báo không có thẻ hợp lệ, việc chuyển lượt roll chưa dùng sang lượt chọn tiếp theo và cấu trúc lưu trạng thái Save/Load. Quyết định này **chỉ nói về điều kiện trùng**, không chốt những cơ chế đó.
- **[TRẠNG THÁI]** Đây là thiết kế đã duyệt, chưa xác minh code hoặc test Unity. Thiết kế dữ liệu cần bảo toàn lựa chọn và trạng thái roll qua đóng/mở và Save/Load theo các quy tắc World Save đã có.

**[ĐÃ GIẢI QUYẾT MỘT PHẦN 02/11/2026]** Khi hết ứng viên ban đầu, mở rộng danh sách ứng viên nhưng tiếp tục không trùng thẻ trên giao diện. Vấn đề cạn ứng viên sau mở rộng vẫn chưa chốt. Xem quyết định dưới đây.

#### Câu GDD Q215 — Xử lý khi không còn thẻ hợp lệ để roll

**[ĐÃ CHỐT — C + ĐÍNH CHÍNH: MỞ RỘNG DANH SÁCH THẺ CÓ THỂ ROLL, KHÔNG CẤM NÂNG CẤP ĐÃ SỞ HỮU, 02/11/2026]** Người dùng xác nhận nguyên văn: “GDD — Xử lý khi không còn thẻ hợp lệ để roll: C. Mở rộng danh sách thẻ hợp lệ, vẫn không cho trùng. Ghi chú: chỉ không trùng các thẻ đang hiển thị và thẻ được roll chứ không nhất thiết phải khác tất cả nâng cấp đang có. khi chọn thẻ đã có rồi thì sẽ nâng cấp nó lên.” **Ghi chú mới nhất làm rõ phạm vi chống trùng**, không được diễn giải thành loại trừ toàn bộ nâng cấp Player đã sở hữu.

- **[ĐÃ CHỐT]** Khi danh sách thẻ ứng viên ban đầu không còn kết quả roll hợp lệ, **mở rộng danh sách thẻ có thể xem xét để roll**, nhưng **vẫn phải loại kết quả trùng thẻ ở vị trí đang roll và mọi thẻ còn lại đang hiển thị**. Việc mở rộng không phải giấy phép bỏ quy tắc chống trùng hiện hành.
- **[ĐÃ CHỐT — ĐÍNH CHÍNH QUAN TRỌNG]** Bộ lọc chống trùng **chỉ đối chiếu với thẻ đang bị roll và các thẻ đang hiện trong lượt lựa chọn**, **KHÔNG tự loại thẻ nâng cấp đã sở hữu của Player**. Một nâng cấp Player đã có vẫn có thể xuất hiện trong bộ thẻ, nếu không vi phạm quy tắc chống trùng trên màn hình và các điều kiện hợp lệ khác (nếu có) chưa chốt.
- **[ĐÃ CHỐT]** Nếu Player **chọn thẻ của nâng cấp đã sở hữu**, thay vì coi là lựa chọn vô hiệu hoặc thêm bản sao độc lập, **nâng cấp tương ứng được tăng cấp**. Chưa chốt mức tăng chi tiết, giới hạn cấp và cách cân bằng từng thẻ; không tự đặt giá trị.
- **[GIỮ NGUYÊN]** Mỗi vị trí thẻ có một lượt roll lại riêng; bộ thẻ và trạng thái roll đã dùng giữ nguyên qua đóng/mở UI; mỗi lượt nâng cấp cho phép chọn một thẻ, có thể giữ các lượt khác cho sau; UI không tự mở khi lên cấp và không Pause World.
- **[CHƯA CHỐT]** “Mở rộng danh sách” cụ thể theo lớp thẻ nào (ví dụ rarity, loại nâng cấp, tiến trình, điều kiện xuất hiện) và **nếu đã mở rộng mà vẫn không tồn tại thẻ khác thẻ đang roll và tất cả thẻ đang hiển thị thì xử lý nút roll/lượt roll thế nào**. Không tự vượt các giới hạn chưa duyệt, không tự gán xác suất, không ép ra kết quả trùng hoặc tuyên bố chắc chắn luôn có ứng viên.
- **[TRẠNG THÁI]** Đây là quyết định GDD mới nhất, chưa có bằng chứng code/test Unity. Khi triển khai cần bảo toàn trạng thái thẻ, roll và các cấp nâng cấp theo yêu cầu Save/Load từng World đã được chốt.

**[ĐÃ GIẢI QUYẾT 02/11/2026]** Giới hạn cấp được cấu hình riêng cho mỗi loại nâng cấp, hỗ trợ một cấp, nhiều cấp hoặc không giới hạn theo thiết kế từng thẻ. Xem quyết định dưới đây.

#### Câu GDD Q216 — Giới hạn cấp thẻ nâng cấp

**[ĐÃ CHỐT — B + GHI CHÚ: GIỚI HẠN CẤP TÙY TỪNG LOẠI NÂNG CẤP, 02/11/2026]** Người dùng xác nhận: “GDD — Giới hạn cấp thẻ nâng cấp: B. Mỗi nâng cấp có giới hạn riêng cấu hình Inspector. Ghi chú: chắc là sẽ tùy theo mỗi loại năng cấp và tính thực dụng, sức mạnh của nó là sẽ có nâng cấp vô hạn hay không hay giới hạn hay chỉ 1.” **Ghi chú mở rộng lựa chọn B:** quy tắc không phải mọi thẻ bắt buộc có MaxLevel hữu hạn; giới hạn phụ thuộc tính thực dụng và sức mạnh từng nâng cấp.

- **[ĐÃ CHỐT]** **Mỗi loại nâng cấp** có cấu hình giới hạn cấp **riêng trong Unity Inspector**; có thể là **chỉ một cấp**, **một giới hạn hữu hạn nhiều cấp**, hoặc **không giới hạn cấp**. Không áp chung một giá trị MaxLevel cho toàn bộ thẻ.
- **[ĐÃ CHỐT Ở MỨC NGUYÊN TẮC]** Việc chọn mô hình giới hạn của từng thẻ dựa vào **đặc điểm sử dụng, tính thực dụng và sức mạnh của chính nâng cấp đó**. Người dùng chưa chỉ rõ thẻ cụ thể thuộc nhóm nào; **không tự gán danh mục, giá trị MaxLevel, chỉ số tăng hay công thức scaling**.
- **[GIỮ NGUYÊN]** Khi chọn lại một nâng cấp đang sở hữu **và nâng cấp đó vẫn có thể tăng cấp**, nâng cấp hiện có được tăng cấp chứ không tạo bản sao. Quy tắc reroll không trùng thẻ cũ/các thẻ đang hiển thị nhưng không loại tất cả nâng cấp đang sở hữu vẫn được giữ, với điều kiện hợp lệ và cấp tối đa còn cần chi tiết hóa.
- **[CHƯA CHỐT]** Cách xử lý **thẻ đã đạt cấp tối đa hữu hạn** trong pool thẻ ban đầu và pool mở rộng khi roll lại; thẻ một cấp sau khi đã chọn có thể xuất hiện lại không; nếu pool cạn dù mở rộng, cách thông báo/giữ lượt roll; số thẻ mỗi lượt, cấp độ tăng, rarity và giá trị cân bằng. Không tự quyết định rằng chọn thẻ max level vẫn có tác dụng hoặc bỏ lọc max level.
- **[TRẠNG THÁI]** Đây là quyết định GDD, **chưa chứng minh đã code/test Unity**. Inspector là yêu cầu cấu hình theo từng nâng cấp, không phải tuyên bố dữ liệu thẻ đã tồn tại.

**[ĐÃ GIẢI QUYẾT 02/11/2026]** Thẻ đạt Max Level bị loại khỏi lựa chọn và reroll; xem quyết định mới nhất.

#### Câu GDD Q217 — Xử lý thẻ nâng cấp đã đạt Max Level

**[ĐÃ CHỐT — A: LỌC THẺ ĐẠT MAX LEVEL, 02/11/2026]** Người dùng chọn: “GDD — Xử lý thẻ nâng cấp đã đạt Max Level: A. Không xuất hiện trong lựa chọn hoặc roll lại.”

- **[ĐÃ CHỐT]** Thẻ nâng cấp đã sở hữu đạt **giới hạn cấp hữu hạn** không xuất hiện khi tạo bộ thẻ ban đầu và không là kết quả reroll, kể cả khi mở rộng pool. Thẻ chỉ một cấp cũng bị loại sau khi đã nhận.
- **[GIỮ NGUYÊN]** Nâng cấp vô hạn không có Max Level; nâng cấp đã sở hữu nhưng chưa đạt giới hạn vẫn được phép xuất hiện và khi chọn lại sẽ tăng cấp. Mỗi nâng cấp có giới hạn riêng tùy thiết kế, cấu hình Inspector.
- **[GIỮ NGUYÊN]** Reroll không trùng thẻ bị roll và thẻ đang hiển thị, mỗi vị trí một lượt roll. Bộ thẻ giữ nguyên khi đóng/mở chưa chọn; lượt nâng cấp còn lại được tích lũy; màn chọn thẻ mở thủ công, không Pause World.
- **[CHƯA CHỐT]** Khi đã lọc thẻ Max Level, chống trùng và mở rộng pool mà vẫn không còn ứng viên hợp lệ, xử lý lượt roll thế nào? Khi số ứng viên nhỏ hơn số ô hiển thị hoặc hết toàn bộ thẻ hợp lệ thì xử lý thế nào? Chưa tự đặt quy tắc.
- **[TRẠNG THÁI]** Quy tắc tài liệu, chưa xác minh code hoặc test Unity.

**[ĐÃ PHÂN TÁCH VÀ GIẢI QUYẾT MỘT PHẦN 02/11/2026]** Endgame chỉ còn nâng cấp vô hạn đủ điều kiện; trường hợp không còn ứng viên thay thế khi reroll vẫn chưa chốt. Xem giải thích mới nhất.

#### Câu GDD Q218 — Xử lý khi pool mở rộng vẫn hết thẻ roll hợp lệ

**[ĐÃ CHỐT MỘT PHẦN — D + GHI CHÚ: VỀ LÂU DÀI CHỈ CÒN NÂNG CẤP VÔ HẠN, 02/11/2026]** Người dùng trả lời: “GDD — Xử lý khi pool mở rộng vẫn hết thẻ roll hợp lệ: D. Khác / Chưa quyết định. Ghi chú: tôi cần bạn nói rõ cụ thẻ trường hợp. còn nếu khi mà người chơi thật sự chơi đủ lâu và chọn tất cả các nâng cấp và các nâng cấp có giới hạn đã max thì chỉ ra các nâng cấp không giới hạn.” **Ghi chú là quyết định cho trường hợp endgame, còn câu hỏi về roll không có ứng viên vẫn chưa được giải quyết.**

- **[ĐÃ CHỐT]** Khi Player đã sở hữu tất cả nâng cấp liên quan và **mọi nâng cấp có giới hạn đều đạt Max Level**, danh sách nâng cấp còn có thể được đề xuất **chỉ gồm các nâng cấp không giới hạn cấp**. Những nâng cấp đã Max Level vẫn không quay lại pool, kể cả khi reroll/mở rộng danh sách.
- **[GIỮ NGUYÊN]** Thẻ vô hạn đã sở hữu vẫn có thể xuất hiện và khi chọn lại sẽ tiếp tục tăng cấp. Luật chống trùng của một lượt reroll vẫn áp dụng giữa thẻ bị thay thế và các thẻ khác đang hiển thị; quyết định endgame không bãi bỏ nó.
- **[LÀM RÕ HAI TRƯỜNG HỢP KHÁC NHAU]** (1) **Cạn loại nâng cấp do tiến trình lâu dài**: chỉ còn thẻ vô hạn đủ điều kiện — đã chốt cách lọc. (2) **Cạn ứng viên thay thế tại một vị trí reroll**: ví dụ giả định pool hiện chỉ còn 3 loại vô hạn A/B/C và cả 3 đang hiển thị; muốn roll thẻ A phải tìm loại khác A/B/C, nhưng không có. Trường hợp (2) **chưa được chốt** về nút roll, số slot thẻ hoặc hoàn/giữ lượt; không thể giải quyết chỉ bằng việc cho phép thẻ vô hạn xuất hiện.
- **[CHƯA CHỐT]** Nếu số loại nâng cấp vô hạn đủ điều kiện ít hơn số thẻ cần hiển thị thì game giảm số slot, cho trùng, hay giải pháp khác? Nếu không có ứng viên reroll dù đã mở rộng pool, nút roll xử lý thế nào? Không mặc định nâng cấp vô hạn đảm bảo luôn đủ số loại thẻ khác nhau. Chưa chốt danh mục thẻ hoặc số thẻ xuất hiện mỗi lượt.
- **[TRẠNG THÁI]** Đây là quyết định GDD về lựa chọn endgame, chưa xác minh code/test Unity.

**[ĐÃ ĐƯỢC NGƯỜI DÙNG ĐÍNH CHÍNH 02/11/2026]** Ví dụ ba thẻ không phải giới hạn thiết kế; cần có nhiều hơn ba loại thẻ. Xem quyết định và những giới hạn chưa chốt dưới đây.

#### Câu GDD Q219 — Khi mọi thẻ hợp lệ đều đang hiển thị và không còn ứng viên reroll

**[ĐÃ CHỐT ĐỊNH HƯỚNG — D + GHI CHÚ “THÌ LÀM NHIỀU HƠN 3 THẺ LÀ ĐƯỢC”, 02/11/2026]** Người dùng trả lời: “GDD — Khi mọi thẻ hợp lệ đều đang hiển thị và không còn ứng viên reroll: D. Khác / Chưa quyết định. Ghi chú: thì làm nhiều hơn 3 thẻ là được.” Đây là chỉ đạo **mở rộng số lượng loại thẻ/nội dung thẻ thay vì mặc định game chỉ có ba loại thẻ trong ví dụ A/B/C**. Ví dụ ba thẻ chỉ là ví dụ giả định của AI, không phải giới hạn thiết kế của game.

- **[ĐÃ XÁC NHẬN Ở MỨC ĐỊNH HƯỚNG]** Cần xây dựng **danh mục nâng cấp đa dạng hơn ba loại thẻ** để các lựa chọn và reroll không bị bó hẹp vào ví dụ A/B/C. Điều này áp dụng cả khi thiết kế tiến trình lâu dài; không tự chốt con số thẻ thực tế, phân bổ hữu hạn/vô hạn hoặc danh mục cụ thể.
- **[GIỮ NGUYÊN]** Nâng cấp hữu hạn đã Max Level vẫn bị loại, thẻ vô hạn vẫn hợp lệ; reroll không trùng thẻ vừa bị thay thế và thẻ khác đang hiển thị; mỗi thẻ có một lượt reroll riêng. Khi mở rộng pool vẫn phải tôn trọng những quy tắc đó.
- **[PHÂN BIỆT]** “Nhiều hơn 3 thẻ” chưa chỉ rõ **số loại nâng cấp tồn tại trong game** và **số ô thẻ được hiển thị đồng thời trong một lượt lựa chọn**. Không tự gán “mỗi lượt hiển thị 4 thẻ” hoặc “có đúng 4 nâng cấp vô hạn”. Nhiều hơn ba loại thẻ tổng thể vẫn không chứng minh luôn có thẻ thay thế ở mọi giai đoạn nếu các thẻ hữu hạn đạt Max Level.
- **[CHƯA CHỐT]** Xử lý tình huống hiếm mà **toàn bộ ứng viên hợp lệ còn lại đều đang hiển thị** dù đã tăng sự đa dạng: nút reroll, lượt reroll và số slot vẫn chưa có quy tắc cuối cùng. Không tự áp phương án A/B/C trước đó; không tự loại bỏ tình huống biên khỏi GDD.
- **[TRẠNG THÁI]** Đây là định hướng GDD, chưa xác minh code hoặc nội dung thẻ Unity đã có. Không tạo thông số hoặc danh mục thẻ khi chưa được duyệt.

**[ĐÃ GIẢI QUYẾT 02/11/2026]** Mỗi lượt đề xuất ba thẻ, không đồng nghĩa chỉ có ba loại nâng cấp toàn game. Xem quyết định mới nhất dưới đây.

#### Câu GDD Q220 — Số thẻ hiển thị mỗi lượt nâng cấp

**[ĐÃ CHỐT — A: MỖI LƯỢT HIỂN THỊ 3 THẺ NÂNG CẤP, 02/11/2026]** Người dùng trả lời trực tiếp: “GDD — Số thẻ hiển thị mỗi lượt nâng cấp: A. 3 thẻ.”

- **[ĐÃ CHỐT]** Trong **mỗi lượt chọn nâng cấp**, giao diện đề xuất **3 thẻ nâng cấp** để Player **chọn một**, phù hợp §186. Không diễn giải thành toàn game chỉ có ba loại nâng cấp; danh mục tổng thể vẫn được định hướng **nhiều hơn 3 loại thẻ** theo ghi chú mới nhất trước đó.
- **[GIỮ NGUYÊN]** Mỗi thẻ trong bộ có một lượt reroll riêng; reroll không trùng thẻ vừa bị thay thế hoặc các thẻ khác đang hiển thị. Đóng/mở UI chưa chọn giữ nguyên bộ thẻ và trạng thái reroll; các lượt nâng cấp chưa dùng được tích lũy. UI chỉ mở khi Player nhấn icon/phần level và **không Pause World**.
- **[GIỮ NGUYÊN]** Thẻ hữu hạn đã đạt Max Level không được xuất hiện; thẻ đang sở hữu nhưng chưa Max Level và thẻ vô hạn vẫn có thể xuất hiện, chọn lại để tăng cấp. Về endgame, nếu mọi thẻ hữu hạn đã Max Level thì chỉ còn thẻ vô hạn hợp lệ.
- **[CHƯA CHỐT]** Nếu pool ứng viên hợp lệ có **ít hơn 3 loại thẻ khác nhau**, xử lý việc lấp đủ ba vị trí ra sao (giảm số thẻ tạm thời, cho trùng hoặc cách khác) chưa được quyết định. Nếu pool mở rộng vẫn không có ứng viên mới để reroll, xử lý nút/lượt reroll cũng chưa chốt. Không tự suy ra rằng danh mục tổng thể >3 bảo đảm mọi thời điểm có đủ ba thẻ hợp lệ hoặc có ứng viên reroll.
- **[TRẠNG THÁI]** Đây là quyết định GDD, chưa phải bằng chứng triển khai/test Unity. Mọi thông số chưa chốt không được tự gán mặc định.

**[ĐÃ GIẢI QUYẾT 02/11/2026]** Cần bổ sung loại nâng cấp vô hạn để bảo đảm luôn đủ ít nhất ba thẻ hợp lệ khác nhau; xem quyết định mới nhất dưới đây.

#### Câu GDD Q221 — Xử lý khi pool chỉ còn 1–2 loại thẻ hợp lệ

**[ĐÃ CHỐT — C: BỔ SUNG LOẠI NÂNG CẤP VÔ HẠN ĐỂ LUÔN CÓ ÍT NHẤT BA LỰA CHỌN HỢP LỆ, 02/11/2026]** Người dùng chọn: “GDD — Xử lý khi pool chỉ còn 1–2 loại thẻ hợp lệ: C. Bổ sung loại nâng cấp vô hạn mới để luôn đủ ít nhất 3.”

- **[ĐÃ CHỐT]** Thiết kế danh mục nâng cấp cần **bổ sung đủ loại nâng cấp không giới hạn cấp** để ngay cả khi các nâng cấp hữu hạn đạt Max Level, mỗi lượt lựa chọn vẫn có **ít nhất 3 loại thẻ hợp lệ khác nhau** cho 3 vị trí hiển thị đã chốt. Không giải quyết tình huống thiếu loại thẻ bằng cách cho hiển thị trùng hoặc giảm số ô theo mặc định.
- **[GIỮ NGUYÊN]** Thẻ hữu hạn đã Max Level bị loại; thẻ nâng cấp vô hạn được phép xuất hiện dù Player sở hữu rồi và chọn lại sẽ tăng cấp. Trong một lần reroll, thẻ thay thế không được trùng thẻ bị roll hoặc các thẻ khác đang hiển thị. Mỗi vị trí có một lượt reroll, trạng thái giữ khi đóng/mở; UI không Pause World.
- **[GIỚI HẠN DIỄN GIẢI]** “Bổ sung loại nâng cấp vô hạn mới” là **yêu cầu thiết kế nội dung/danh mục**, không phải yêu cầu tạo thẻ mới một cách tự động trong gameplay ngay khi pool thiếu, và cũng không chốt tên/sức mạnh/số lượng thẻ cụ thể. Dù đủ 3 loại cho 3 ô, việc **reroll không trùng** còn cần **ít nhất một ứng viên thay thế khác ngoài 3 loại đang hiện**. Yêu cầu này chưa có cách giải quyết trường hợp biên cuối cùng.
- **[CHƯA CHỐT]** Danh sách những thẻ vô hạn cần bổ sung, cơ chế cấp sức mạnh, rarity, số loại dự phòng nhằm reroll và quy tắc nếu tất cả ứng viên reroll vẫn bị loại bởi các điều kiện khác. Không tự suy diễn mức tối thiểu tuyệt đối 4 thẻ hoặc bảo đảm 100% reroll nếu chưa được duyệt.
- **[TRẠNG THÁI]** Quyết định GDD, chưa được triển khai hoặc test Unity.

**[ĐÃ GIẢI QUYẾT 02/11/2026]** Endgame cần có một loại thẻ hợp lệ dự phòng ngoài ba thẻ đang hiện. Xem quyết định mới bên dưới.

#### Câu GDD Q222 — Thẻ dự phòng reroll cuối game

**[ĐÃ CHỐT — A: LUÔN CÓ ÍT NHẤT MỘT LOẠI THẺ DỰ PHÒNG CHO REROLL CUỐI GAME, 02/11/2026]** Người dùng xác nhận: “GDD — Thẻ dự phòng reroll cuối game: A. Bảo đảm luôn có ít nhất một loại thẻ dự phòng ngoài ba thẻ đang hiển thị.”

- **[ĐÃ CHỐT]** Thiết kế danh mục **nâng cấp vô hạn đủ điều kiện** phải bảo đảm trong giai đoạn endgame vẫn có ít nhất **một loại thẻ dự phòng hợp lệ, khác ba thẻ đang hiển thị**. Vì ba ô lựa chọn hiển thị ba loại khác nhau và reroll không được trùng thẻ cũ hoặc hai thẻ còn lại, một loại dự phòng độc lập là yêu cầu bắt buộc để reroll có thể tìm ứng viên.
- **[HỆ QUẢ LOGIC, KHÔNG PHẢI CHỐT DANH MỤC THẺ]** Theo quy tắc ba ô và không trùng, tại thời điểm lựa chọn/reroll phải có **ít nhất bốn loại nâng cấp hợp lệ khác nhau** trong pool endgame (ba đang hiển thị và ít nhất một dự phòng). Đây là **ngưỡng tối thiểu suy ra**, không phải giới hạn tối đa, cũng không có nghĩa game chỉ thiết kế đúng bốn nâng cấp vô hạn.
- **[GIỮ NGUYÊN]** Các thẻ hữu hạn đã Max Level vẫn bị loại; thẻ vô hạn đã sở hữu vẫn đủ điều kiện chọn lại để lên cấp; mỗi vị trí có một lần reroll riêng; khi đóng/mở giao diện chưa chọn vẫn giữ bộ thẻ và trạng thái reroll; UI không Pause World. Không phát sinh thẻ runtime tự động khi thiếu — cần thiết kế trước đủ loại thẻ theo yêu cầu.
- **[CHƯA CHỐT]** Danh mục/thống kê thẻ vô hạn cụ thể, rarity, điều kiện đủ điều kiện làm pool nhỏ lại, phân phối xác suất, và cách xử lý lỗi dữ liệu/mod hoặc điều kiện đặc biệt khiến không còn loại dự phòng trên thực tế. Không tự xác nhận hệ thống Unity đã bảo đảm invariant này.
- **[TRẠNG THÁI]** Đây là quyết định GDD, chưa có bằng chứng code/test Unity.

**[ĐÃ GIẢI QUYẾT 02/11/2026]** Mỗi lượt nâng cấp mới sinh 3 thẻ mới và cấp một lượt reroll riêng cho từng thẻ; đóng/mở UI chưa chọn vẫn giữ trạng thái. Xem quyết định dưới đây.

#### Câu GDD Q223 — Làm mới thẻ và quyền reroll giữa các lượt nâng cấp

**[ĐÃ CHỐT — A: MỖI LƯỢT NÂNG CẤP CÓ BỘ BA THẺ MỚI VÀ MỘT REROLL RIÊNG TRÊN MỖI THẺ, 02/11/2026]** Người dùng xác nhận: “GDD — Làm mới thẻ và quyền reroll giữa các lượt nâng cấp: A. Mỗi lượt sinh bộ 3 thẻ mới, mỗi thẻ một lượt reroll mới.”

- **[ĐÃ CHỐT]** Mỗi lần Player **chọn một thẻ để hoàn tất một lượt nâng cấp** và chuyển sang **lượt nâng cấp tiếp theo**, hệ thống sinh **một bộ mới gồm 3 thẻ nâng cấp ngẫu nhiên hợp lệ**; ba thẻ của lượt mới được áp dụng quy tắc chống trùng và lọc Max Level đã chốt.
- **[ĐÃ CHỐT]** **Mỗi thẻ của bộ mới nhận một lượt reroll riêng mới**. Quyền reroll cũ thuộc về lượt nâng cấp trước, **không chuyển/gộp** số reroll chưa sử dụng sang lượt tiếp theo. Việc dùng reroll ở lượt trước không làm giảm lượt reroll của bộ mới.
- **[PHÂN BIỆT QUAN TRỌNG]** **Đóng/mở UI mà chưa chọn** vẫn giữ **nguyên bộ ba thẻ đang chờ và trạng thái reroll từng thẻ**, không sinh bộ thẻ mới và không reset quyền reroll. Bộ thẻ mới chỉ được tạo cho một **lượt nâng cấp mới**, không phải mỗi lần mở UI.
- **[GIỮ NGUYÊN]** Các lượt chọn chưa dùng được tích lũy; Player được chọn từng lượt rồi đóng UI và tiếp tục sau. UI chọn nâng cấp chỉ mở khi Player nhấn icon hoặc phần level, không Pause World. Thẻ hữu hạn Max Level bị loại; thẻ vô hạn đã sở hữu vẫn có thể xuất hiện và chọn lại để tăng cấp; endgame phải còn ít nhất một loại thẻ hợp lệ dự phòng ngoài ba thẻ hiện tại để reroll.
- **[CHƯA CHỐT]** Khi Player có nhiều lượt tích lũy và vừa chọn xong một lượt, **giao diện tự chuyển sang bộ ba thẻ mới ngay lúc đó hay đóng/quay về UI danh sách để Player chủ động mở lượt kế tiếp**? Quy tắc về tạo bộ thẻ mới **không tự quyết định** quy tắc điều hướng UI. Chưa chốt cấu trúc lưu/khôi phục trạng thái thẻ qua Save/Load, rarity hoặc danh sách thẻ cụ thể.
- **[TRẠNG THÁI]** Quyết định tài liệu GDD; chưa xác minh code/test Unity.

**[ĐÃ GIẢI QUYẾT 02/11/2026]** Khi còn lượt tích lũy, UI đang mở tự hiển thị bộ ba thẻ mới; Player có thể đóng bất cứ lúc nào. Xem quyết định mới nhất dưới đây.

#### Câu GDD Q224 — Điều hướng UI giữa các lượt nâng cấp tích lũy

**[ĐÃ CHỐT — A: TỰ HIỆN BỘ THẺ LƯỢT KẾ TIẾP TRONG UI ĐANG MỞ, ĐƯỢC ĐÓNG BẤT CỨ LÚC NÀO, 02/11/2026]** Người dùng xác nhận: “GDD — Điều hướng UI giữa các lượt nâng cấp tích lũy: A. Tự hiện bộ ba thẻ mới trong UI đang mở, có thể đóng bất cứ lúc nào.”

- **[ĐÃ CHỐT]** Nếu Player vừa **chọn một thẻ và hoàn tất một lượt nâng cấp** nhưng vẫn còn lượt nâng cấp chưa sử dụng, **giao diện đang mở tự chuyển ngay sang bộ 3 thẻ mới của lượt tiếp theo**, không bắt Player đóng rồi nhấn lại icon/level hoặc bấm nút “Tiếp tục nâng cấp”.
- **[ĐÃ CHỐT]** Player **có thể tự đóng giao diện bất cứ lúc nào**, kể cả khi còn lượt nâng cấp tích lũy và đang xem bộ thẻ mới, không bị ép chọn đến hết. Khi mở lại, **bộ thẻ hiện hành và các trạng thái reroll trên từng vị trí được giữ nguyên** nếu chưa chọn thẻ ở lượt đó.
- **[PHÂN BIỆT]** Khi **lên cấp trong gameplay**, màn chọn thẻ **không tự bật**. Tự chuyển bộ thẻ chỉ xảy ra **bên trong giao diện mà Player đã chủ động mở**, sau khi hoàn thành một lượt chọn và vẫn còn lượt tiếp theo. Giao diện và World Time/gameplay **không Pause** trong khi chọn.
- **[GIỮ NGUYÊN]** Mỗi lượt nâng cấp mới tạo 3 thẻ ngẫu nhiên hợp lệ và cấp một lượt reroll mới cho mỗi vị trí; lượt reroll chưa dùng của lượt trước không chuyển sang lượt sau. Thẻ hữu hạn Max Level bị loại, thẻ đã sở hữu nhưng còn cấp có thể tăng tiếp; endgame phải bảo đảm ít nhất một loại thẻ dự phòng ngoài ba thẻ đang hiện.
- **[CHƯA CHỐT]** Khi vừa chọn **lượt nâng cấp cuối cùng** không còn lượt tích lũy, UI **tự đóng hay giữ màn kết thúc/xác nhận**; cách hiển thị icon/số lượt đang chờ; chi tiết lưu bộ thẻ và lượt reroll vào Save/Load; âm thanh/animation chuyển thẻ. Không tự đặt những điều này.
- **[TRẠNG THÁI]** Đây là quyết định GDD, chưa xác minh triển khai hoặc kiểm thử Unity.

**[ĐÃ GIẢI QUYẾT 02/11/2026]** Khi hết lượt nâng cấp tích lũy sau khi chọn thẻ cuối, UI tự đóng về gameplay. Xem quyết định mới nhất dưới đây.

#### Câu GDD Q225 — Xử lý UI khi hoàn tất lượt nâng cấp cuối cùng

**[ĐÃ CHỐT — A: TỰ ĐÓNG UI KHI HOÀN TẤT LƯỢT NÂNG CẤP CUỐI CÙNG, 02/11/2026]** Người dùng xác nhận trực tiếp: “GDD — Xử lý UI khi hoàn tất lượt nâng cấp cuối cùng: A. Tự động đóng UI.” Ghi chú bổ sung về lịch sử chat là yêu cầu vận hành bộ nhớ AI riêng, không thuộc cơ chế gameplay này.

- **[ĐÃ CHỐT]** Khi Player chọn thành công một thẻ ở **lượt nâng cấp cuối cùng đang chờ**, khiến số lượt nâng cấp tích lũy còn lại **bằng 0**, **giao diện chọn thẻ tự động đóng và trả Player về gameplay**. Không yêu cầu Player bấm nút đóng, xác nhận hoàn tất hoặc tự thoát khỏi màn kết thúc.
- **[PHÂN NHÁNH RÕ RÀNG]** Nếu sau lựa chọn vẫn **còn ít nhất một lượt nâng cấp đang chờ**, giữ UI đang mở và tự hiển thị **bộ ba thẻ mới** cho lượt kế tiếp theo quyết định ngay trước đó; **không** đóng UI ở trường hợp này.
- **[GIỮ NGUYÊN]** Player có thể tự đóng UI bất cứ lúc nào khi còn lượt; mở lại trong lượt đang chờ chưa chọn thì giữ nguyên bộ ba thẻ và trạng thái reroll. Lên level trong gameplay không tự mở UI; chỉ mở thủ công qua icon/phần level. World/gameplay không Pause khi đang ở màn chọn thẻ.
- **[GIỮ NGUYÊN]** Mỗi lượt mới có ba thẻ hợp lệ khác nhau, mỗi vị trí có một lượt reroll riêng mới; endgame cần còn ít nhất một loại thẻ dự phòng hợp lệ ngoài ba thẻ đang hiện; không tự phá các luật thẻ hữu hạn Max Level hoặc thẻ vô hạn.
- **[CHƯA CHỐT]** Chi tiết animation và âm thanh khi đóng/chuyển UI, hiển thị số lượt chờ và việc Save/Load bộ thẻ/trạng thái reroll, danh mục thẻ và rarity. Quyết định “tự đóng” không tự chốt những thông số đó.
- **[TRẠNG THÁI]** Quyết định GDD đã duyệt; chưa có bằng chứng code hoặc kiểm thử Unity. Chỉ cập nhật tài liệu trên `ai-context`, không sửa `main` hay gameplay.

#### Câu GDD Q226 — Save/Load trạng thái thẻ nâng cấp

**[ĐÃ CHỐT — A: SAVE/LOAD GIỮ NGUYÊN TOÀN BỘ TRẠNG THÁI LỰA CHỌN THẺ, 02/11/2026]** Người dùng xác nhận: “GDD — Save/Load trạng thái thẻ nâng cấp: A. Giữ nguyên hoàn toàn.”

- **[ĐÃ CHỐT]** Khi Player thoát World và sau đó tải lại, giữ nguyên **số lượt nâng cấp chưa sử dụng**, **bộ ba thẻ được đề xuất hiện hành** và **trạng thái/quyền reroll riêng của từng vị trí**, kể cả thẻ đã reroll và lượt reroll đã tiêu hao. Không tạo lại ngẫu nhiên ba thẻ, không cấp lại reroll chỉ vì Save/Load.
- **[GIỮ NGUYÊN]** Lượt mới chỉ sinh bộ ba thẻ mới với reroll mới khi Player đã chọn xong một lượt và vẫn còn lượt nâng cấp. Đóng/mở UI chưa chọn giữ nguyên trạng thái; lên level không tự mở UI; World không Pause khi chọn; khi chọn hết lượt thì UI tự đóng về gameplay.
- **[CHƯA CHỐT]** Dữ liệu kỹ thuật/schema lưu, cách xử lý file Save hỏng và trạng thái màn UI ngay lúc tải World chưa được xác định; không mặc định giao diện sẽ tự mở khi Load.
- **[TRẠNG THÁI]** Đây là quyết định GDD, chưa có bằng chứng triển khai hoặc kiểm thử Unity. Chỉ cập nhật `ai-context`, không sửa `main`.

**[ĐÃ CHỐT — A: GIỮ NGUYÊN TRẠNG THÁI THẺ VÀ REROLL QUA SAVE/LOAD, 02/11/2026]** Người dùng xác nhận: “GDD — Save/Load trạng thái thẻ nâng cấp: A. Giữ nguyên hoàn toàn.”

- **[ĐÃ CHỐT]** Khi Player lưu/thoát World rồi vào lại bằng Save/Load, hệ thống giữ nguyên **ba thẻ đang chờ lựa chọn của lượt nâng cấp hiện hành**: đúng danh tính thẻ sau mọi lần reroll trước đó, đúng vị trí đang hiển thị, không tự tạo lại bộ ngẫu nhiên chỉ vì tải Save.
- **[ĐÃ CHỐT]** Lưu và khôi phục **trạng thái quyền reroll của từng vị trí thẻ**, bao gồm lượt đã dùng/chưa dùng, không tự hoàn lại reroll đã tiêu và không làm mất reroll chưa dùng khi Save/Load.
- **[ĐÃ CHỐT]** Lưu và khôi phục đúng **số lượt nâng cấp tích lũy chưa lựa chọn**, không reset, tự tiêu hay tự tạo thêm lượt do tải lại World. Nếu đã chọn xong một lượt trước lúc lưu, trạng thái tương ứng phải là trạng thái sau lựa chọn.
- **[GIỮ NGUYÊN]** Mở UI nâng cấp chỉ khi Player chủ động nhấn icon/phần level; lên cấp không tự mở UI và World không Pause khi mở UI. Trong một lượt chưa chọn, đóng/mở UI giữ bộ thẻ và reroll. Nếu còn lượt sau khi chọn, tự chuyển bộ ba thẻ mới; nếu vừa chọn lượt cuối và hết lượt chờ, UI tự đóng.
- **[PHÂN BIỆT]** Quy tắc này chỉ quyết định **dữ liệu trạng thái phải được lưu**, **chưa quyết định khi tải World có tự mở lại UI nếu trước lúc Save UI đang mở hay không**; không tự suy ra thông tin đó. Chưa chốt cấu trúc file Save, tính tương thích phiên bản, xử lý Save hỏng, nguồn rarity, danh mục nâng cấp và hiệu ứng UI.
- **[TRẠNG THÁI]** Quyết định GDD, chưa phải bằng chứng triển khai hoặc kiểm thử Unity. Chỉ cập nhật GDD/Context trên `ai-context`; không sửa code/asset/`main`.

#### Câu GDD Q227 — Trạng thái UI nâng cấp sau khi Load World

**[ĐÃ CHỐT — A: KHÔNG TỰ MỞ UI NÂNG CẤP SAU LOAD WORLD, 02/11/2026]** Người dùng xác nhận: “GDD — Trạng thái UI nâng cấp sau khi Load World: A. Không tự mở, Player mở thủ công.” Sau Load, UI chọn thẻ **luôn đóng**, kể cả trước lúc lưu đang mở hay còn lượt tích lũy. Player chủ động nhấn icon hoặc phần Level để mở. **Giữ nguyên** số lượt chờ, ba thẻ theo vị trí, kết quả và quyền reroll đã dùng/chưa dùng từ Save/Load; không tự sinh thẻ hay cấp lại quyền reroll. UI mở thủ công và không Pause World. Chưa xác minh code/test Unity.

#### Câu GDD Q228 — Hiển thị lượt nâng cấp đang chờ trên HUD

**[ĐÃ CHỐT — A: BIỂU TƯỢNG NÂNG CẤP KÈM SỐ LƯỢT CHỜ CHỈ HIỆN KHI CÓ LƯỢT, 02/11/2026]** Người dùng xác nhận: “GDD — Hiển thị lượt nâng cấp đang chờ trên HUD: A. Biểu tượng kèm số lượt, chỉ hiện khi có lượt.” HUD **chỉ hiển thị biểu tượng nhắc nâng cấp kèm số lượt chưa sử dụng khi số lượt > 0**; khi không còn lượt (0), **ẩn biểu tượng nhắc lẫn số đếm**. Số đếm phản ánh đúng lượng lượt tích lũy hiện thời, giảm khi sử dụng lượt. Biểu tượng là nơi Player chủ động mở UI nâng cấp; không tự bật UI lúc lên level hoặc Load World. Vị trí, hình ảnh, âm thanh và animation chưa chốt. **[TRẠNG THÁI]** Quy tắc thiết kế, chưa triển khai/test Unity; không sửa `main`.

#### Câu GDD Q229 — Xử lý lượt nâng cấp chưa chọn khi Player chết

**[ĐÃ CHỐT — A: PLAYER CHẾT GIỮ NGUYÊN LƯỢT NÂNG CẤP CHƯA CHỌN, BA THẺ VÀ REROLL, 02/11/2026]** Người dùng xác nhận: “GDD — Xử lý lượt nâng cấp chưa chọn khi Player chết: A. Giữ nguyên số lượt chờ, ba thẻ và trạng thái reroll.”

- **[ĐÃ CHỐT]** Khi Player chết và hồi sinh, **không mất, không tăng, không tự sử dụng** các lượt nâng cấp tích lũy đang chờ; số lượt chờ vẫn y nguyên như trước cái chết.
- **[ĐÃ CHỐT]** Giữ nguyên **đúng bộ ba thẻ nâng cấp của lượt chọn hiện hành, danh tính và vị trí từng thẻ**, gồm kết quả reroll đã thực hiện; không roll lại bộ ba vì chết.
- **[ĐÃ CHỐT]** Giữ nguyên **quyền reroll của từng vị trí**: lượt đã dùng vẫn đã dùng, chưa dùng vẫn còn; không cấp bù/reset hay tự tiêu reroll khi chết/hồi sinh.
- **[GIỮ NGUYÊN]** Phù hợp §§177–179: Player giữ nâng cấp từ level đã chọn, level, XP; đồ và vũ khí mang theo rơi tại chỗ chết, Player hồi sinh ở vị trí ngẫu nhiên cách xa; World và công trình giữ nguyên. Những quy tắc này độc lập với việc giữ lượt thẻ chưa chọn.
- **[GIỮ NGUYÊN]** HUD chỉ hiện icon kèm số lượt nếu còn lượt; mở giao diện nâng cấp theo thao tác chủ động của Player và World không Pause khi chọn. Đóng/mở UI chưa chọn không đổi bộ ba thẻ/reroll; Save/Load cũng bảo toàn trạng thái.
- **[CHƯA CHỐT]** Nếu UI nâng cấp **đang mở đúng lúc Player chết**, giao diện sẽ tự đóng khi chết/hồi sinh hay giữ trạng thái hiển thị? Không tự áp dụng quy tắc UI sau Load cho tình huống chết; chưa chốt âm thanh/animation, cách hiển thị HUD khi hồi sinh.
- **[TRẠNG THÁI]** Đây là quyết định GDD, không phải bằng chứng Unity đã code/test; chỉ cập nhật `ai-context`, không chỉnh `main` hay Unity code.

#### Câu GDD Q230 — Xử lý UI nâng cấp đang mở khi Player chết

**[ĐÃ CHỐT — A: TỰ ĐÓNG UI NÂNG CẤP KHI PLAYER CHẾT, 02/11/2026]** Người dùng xác nhận: “GDD — Xử lý UI nâng cấp đang mở khi Player chết: A. Tự đóng, hồi sinh mở lại thủ công.”

- **[ĐÃ CHỐT]** Nếu UI thẻ nâng cấp đang mở lúc Player chết, UI tự đóng ngay. Sau hồi sinh, UI không tự mở; Player phải chủ động nhấn icon nâng cấp hoặc phần Level để mở lại.
- **[GIỮ NGUYÊN]** Không làm mất số lượt nâng cấp đang chờ, không thay đổi ba thẻ hiện hành và vị trí, không làm mới hoặc tiêu hao quyền reroll đã dùng/chưa dùng. Khi mở lại sau hồi sinh, Player tiếp tục với cùng bộ ba thẻ và trạng thái reroll.
- **[GIỮ NGUYÊN]** HUD tiếp tục hiện icon kèm số lượt khi còn lượt chờ; World không Pause khi chọn thẻ. Save/Load cũng không tự mở UI. Không tạo bộ ba mới khi Player chết.
- **[ĐÍNH CHÍNH]** Khoảng trống GDD trước đó về UI đang mở khi Player chết đã giải quyết bằng phương án A; không xem các câu [CHƯA CHỐT] lịch sử là trạng thái hiện hành. Chưa chốt hiệu ứng/âm thanh của màn chết hoặc đóng UI.
- **[TRẠNG THÁI]** Quyết định GDD, chưa triển khai/test Unity; chỉ cập nhật tài liệu trên `ai-context`, không sửa `main`.

#### Câu GDD Q231 — Xử lý thẻ nâng cấp hiếm nhặt trong World

**[ĐÃ CHỐT — A: THẺ NÂNG CẤP HIẾM NHẶT TRONG WORLD ÁP DỤNG NGAY, 02/11/2026]** Người dùng xác nhận: “GDD — Xử lý thẻ nâng cấp hiếm nhặt trong World: A. Nhặt là nhận nâng cấp ngay.”

- **[ĐÃ CHỐT]** Khi Player nhặt thành công một thẻ nâng cấp hiếm được tìm thấy trong World (§107), **nâng cấp của thẻ đó được nhận và áp dụng ngay** vào Player. Không đặt thẻ vào Inventory để sử dụng về sau, không cho chọn giữa dùng/cất và không yêu cầu thao tác sử dụng thứ hai sau nhặt.
- **[PHÂN BIỆT]** Đây là nguồn nâng cấp từ **khám phá/loot trong World**, tách biệt nguồn XP/lên level hiển thị ba thẻ ngẫu nhiên rồi chọn một (§186 và quyết định mới nhất). Nhặt thẻ hiếm **không mở UI ba thẻ** và không coi là đã tiêu một lượt chọn nâng cấp tích lũy từ level; vẫn giữ quy tắc UI chỉ mở khi Player chủ động.
- **[KHÔNG TỰ SUY DIỄN]** Người dùng chưa chốt liệu nâng cấp thu được từ thẻ hiếm nhặt ngoài World có **được giữ sau khi Player chết** như nâng cấp từ level (§177) hay chịu luật khác; cũng chưa chốt cách xử lý khi thẻ trùng nâng cấp đã có/đạt Max Level, xác suất spawn, hiệu ứng, âm thanh, nội dung/rarity cụ thể và thao tác nhặt vật phẩm. Không tự mặc định những trường hợp này.
- **[GIỮ NGUYÊN]** Nguyên tắc lên level, ba thẻ/một lựa chọn, reroll và Save/Load của các lượt level chưa chọn không bị sửa. Quyết định này là tài liệu thiết kế, chưa xác minh code hoặc test Unity; không sửa `main`/source/asset.

#### Câu GDD Q232 — Nâng cấp từ thẻ hiếm nhặt trong World khi Player chết

**[ĐÃ CHỐT — A: NÂNG CẤP THẺ HIẾM NHẶT TRONG WORLD ĐƯỢC GIỮ KHI PLAYER CHẾT, 02/11/2026]** Người dùng xác nhận: “GDD — Nâng cấp từ thẻ hiếm nhặt trong World khi Player chết: A. Giữ vĩnh viễn như nâng cấp từ level.”

- **[ĐÃ CHỐT]** Nâng cấp Player đã nhận và áp dụng ngay từ **thẻ hiếm nhặt trong World** được **giữ vĩnh viễn, không bị xóa khi chết/hồi sinh**, giống các nâng cấp đã nhận do lên level (§177). Quy tắc này giải quyết khoảng trống trước đó về quyền giữ nâng cấp nguồn World.
- **[ĐÃ CHỐT]** Khi chết, nâng cấp đã kích hoạt từ thẻ nhặt **không biến trở lại thành thẻ vật phẩm, không tự rơi ở chỗ chết, không quay vào Inventory**. Đây là hiệu ứng nâng cấp đã nhận, không đồng nhất với quy tắc vật phẩm/vũ khí mang theo bị rơi (§177).
- **[GIỮ NGUYÊN]** Thẻ hiếm khi nhặt sẽ kích hoạt ngay, không đưa vào Inventory và không cần mở UI chọn ba thẻ. Các lượt nâng cấp nhận từ level chưa sử dụng, bộ ba thẻ và quyền reroll vẫn giữ nguyên khi chết/hồi sinh. Save/Load và quy tắc đóng UI khi chết vẫn theo quyết định đã có.
- **[CHƯA CHỐT]** Xử lý khi nhặt phải thẻ nâng cấp trùng loại đã có, thẻ hữu hạn đã đạt Max Level, chi tiết danh mục thẻ, spawn/rarity, âm thanh, animation. Không tự coi nâng cấp vĩnh viễn là miễn mọi luật nâng cấp Max Level hoặc thiết kế riêng tương lai.
- **[TRẠNG THÁI]** Quyết định GDD đã duyệt, chưa xác minh triển khai hoặc kiểm thử Unity; chỉ sửa tài liệu trên `ai-context`, không thay đổi `main`/code/asset.

**[ĐÍNH CHÍNH MỚI NHẤT — 02/11/2026: THẺ HIẾM CỘNG 1 LƯỢT CHỌN, KHÔNG ÁP DỤNG NGAY]** Người dùng nói: “nhặt thẻ thì vẫn mở chọn 1 trong 3 thẻ chứ. nhặt thì công 1 lần mở chọn nâng cấp như lên level chứ khong hiện ngay để tránh cản trở người chơi khi đang chiến đấu”. **Đây là quy tắc mới nhất, ghi đè các đoạn cũ nói nhặt thẻ hiếm nhận hiệu ứng ngay.**

- Nhặt thẻ hiếm trong World **cộng 1 lượt chọn nâng cấp đang chờ**, không nâng cấp tức thì, không vào Inventory, không tự bật giao diện lúc nhặt.
- Player mở UI thủ công qua icon/phần Level khi muốn, thấy 3 thẻ hợp lệ và **chọn 1**; áp dụng cùng cơ chế chọn/reroll khi lên level. HUD hiện icon + số lượt khi có lượt. World không Pause trong UI.
- Lượt chờ từ nhặt World và từ lên level sử dụng chung cơ chế chọn, không tự trừ lượt cũ; bảo toàn lượt chờ, ba thẻ và reroll qua Save/Load và chết/hồi sinh.
- Quyết định trước về “thẻ trùng nâng cấp đang sở hữu nhưng chưa Max Level tăng thêm 1 cấp” chỉ áp dụng **khi Player lựa chọn một thẻ trùng trong bộ 3**, không phải lúc nhặt thẻ World. Ví dụ 2/5 thành 3/5 chỉ minh họa.
- Nâng cấp đã CHỌN và nhận từ lượt kiếm được trong World giữ khi chết như nâng cấp từ level; khi chưa chọn chỉ là lượt chờ, không phải nâng cấp đã kích hoạt.
- Loại thẻ Max Level, danh mục, xác suất, hiệu ứng nhặt chưa chốt. **Chưa lập trình/test Unity; không sửa main.**

#### Câu GDD Q233 — Độ hiếm của ba thẻ khi sử dụng lượt nhận từ nhặt thẻ hiếm

**[ĐÃ CHỐT — A: LƯỢT THẺ NHẶT WORLD DÙNG CÙNG POOL VÀ XÁC SUẤT THẺ VỚI LÊN LEVEL, 02/11/2026]** Người dùng xác nhận: “GDD — Độ hiếm của ba thẻ khi sử dụng lượt nhận từ nhặt thẻ hiếm: A. Giống lượt nâng cấp từ level.”

- **[ĐÃ CHỐT]** Lượt chọn nâng cấp được cộng khi nhặt vật/thẻ hiếm trong World sử dụng **cùng tập thẻ hợp lệ (card pool), cùng điều kiện đủ/loại trừ và cùng xác suất/độ hiếm xuất hiện** như lượt chọn từ lên level. Không áp thêm trọng số ưu tiên thẻ hiếm, không giới hạn toàn bộ ba lựa chọn là thẻ hiếm chỉ vì nguồn lượt chọn là vật phẩm nhặt.
- **[GIỮ NGUYÊN ĐÍNH CHÍNH MỚI NHẤT]** Nhặt thẻ hiếm **chỉ cộng một lượt chọn**, không trao hiệu ứng ngay, không mở UI; Player tự mở và chọn 1 trong 3 thẻ theo toàn bộ luật reroll, tích lũy, Save/Load và hồi sinh như lượt lên level. Lựa chọn một thẻ trùng loại nâng cấp đã có nhưng chưa Max Level sẽ tăng thêm một cấp, không tăng cấp ngay khi nhặt.
- **[CHƯA CHỐT]** Bảng xác suất cụ thể, các nhóm rarity, danh sách loại thẻ và xử lý vật phẩm thẻ nhặt trùng/không hợp lệ ở điểm spawn. “Cùng xác suất” chỉ yêu cầu không phân biệt nguồn lượt chọn, không tự định giá trị số.
- **[TRẠNG THÁI]** Quy tắc GDD được duyệt; chưa code/test Unity. Chỉ cập nhật tài liệu nhánh `ai-context`; không sửa `main`.


#### Câu GDD Q234 — Số bậc độ hiếm thẻ nâng cấp

**[ĐÃ CHỐT — B: BỐN BẬC ĐỘ HIẾM THẺ NÂNG CẤP, 02/11/2026]** Người dùng xác nhận nguyên văn: “GDD — Số bậc độ hiếm thẻ nâng cấp: B. 4 bậc: Thường, Hiếm, Sử thi, Huyền thoại”.

- **[ĐÃ CHỐT]** Hệ thống thẻ nâng cấp có **chính xác bốn bậc độ hiếm** theo thứ tự: **Thường → Hiếm → Sử thi → Huyền thoại**. Không tự thêm bậc Không phổ biến hoặc bậc khác; không thay tên bậc nếu chưa có quyết định tiếp theo.
- **[GIỮ NGUYÊN]** Lượt nâng cấp nhận qua lên level hoặc nhặt vật phẩm thẻ nâng cấp trong World sử dụng **cùng tập thẻ hợp lệ và cùng quy tắc xác suất/độ hiếm**; nhặt vật phẩm chỉ cộng một lượt chọn, không áp dụng ngay hoặc tự mở UI. Player chủ động chọn 1 trong 3 thẻ theo luật reroll, tích lũy, HUD, chết/hồi sinh và Save/Load đã chốt.
- **[KHÔNG ĐỒNG NHẤT]** Tên gọi “thẻ hiếm nhặt trong World” là mô tả vật phẩm sinh lượt nâng cấp; việc xác định bốn bậc của **các thẻ lựa chọn** không tự áp đặt rằng cả ba thẻ của lượt nhặt phải thuộc bậc Hiếm hoặc cao hơn.
- **[CHƯA CHỐT]** Xác suất/trọng số của bốn bậc, sự thay đổi xác suất theo tiến trình nếu có, cách phân bổ từng loại nâng cấp vào bậc, ảnh hưởng bậc đến sức mạnh và cấp tối đa, danh sách loại thẻ cụ thể, màu/icon/hiệu ứng UI. **Không tự giả định tỷ lệ phần trăm hoặc các bậc phải có cơ hội xuất hiện ngang nhau.**
- **[TRẠNG THÁI]** Quyết định thiết kế GDD đã duyệt, chưa có bằng chứng đã lập trình hoặc kiểm thử Unity. Chỉ cập nhật tài liệu trên `ai-context`, không chỉnh sửa `main`.


#### Câu GDD Q235 — Xác suất bậc thẻ theo tiến trình

**[ĐÃ CHỐT — 02/11/2026: ĐỘ HIẾM THẺ KHÔNG TĂNG THEO TIẾN TRÌNH]** Người dùng chọn A: “Cố định, không tăng theo level hoặc ngày World”. Bốn bậc Thường, Hiếm, Sử thi và Huyền thoại có trọng số xác suất cơ sở cố định, không tự tăng cơ hội thẻ cao theo level Player hay số ngày World. Cả lượt từ level và vật phẩm thẻ nhặt World dùng cùng xác suất. Tiếp tục lọc nâng cấp đã Max Level, đảm bảo đủ ứng viên reroll. **Chưa chốt** tỷ lệ của mỗi bậc và cách tính khi pool đủ điều kiện thay đổi. Đây là quyết định GDD, chưa code/test Unity.


#### Câu GDD Q236 — Tỷ lệ bốn bậc thẻ

**[ĐÃ CHỐT — A: TỶ LỆ CƠ SỞ BỐN BẬC THẺ 60% / 25% / 12% / 3%, 02/11/2026]** Người dùng xác nhận nguyên văn: “GDD — Tỷ lệ bốn bậc thẻ: A. Thường 60%, Hiếm 25%, Sử thi 12%, Huyền thoại 3%”.

- **[ĐÃ CHỐT]** Phân phối xác suất cơ sở theo **bậc độ hiếm của các thẻ nâng cấp** là: **Thường 60%**, **Hiếm 25%**, **Sử thi 12%**, **Huyền thoại 3%**; tổng bằng **100%**. Không tự thêm bậc thứ năm hoặc thay đổi tên bốn bậc.
- **[GIỮ NGUYÊN]** Đây là phân phối cơ sở **cố định**, không tăng độ hiếm theo **level Player** hoặc **ngày World**; hai nguồn lượt nâng cấp (lên level và nhặt vật phẩm thẻ trong World) dùng chung card pool, quy tắc rarity và tỷ lệ trên. Nhặt vật phẩm chỉ cộng một lượt chọn và không tự mở UI; Player tự mở để chọn 1 trong 3 thẻ, có reroll theo luật đã chốt.
- **[KHÔNG TỰ SUY DIỄN]** Các tỷ lệ là **trọng số/xác suất cơ sở theo bậc**, không bảo đảm 60%/25%/12%/3% sẽ là tỷ lệ thẻ thực tế trong mọi bộ ba khi các loại thẻ đã Max Level hoặc điều kiện hợp lệ giới hạn pool. Mọi bộ ba vẫn phải có 3 lựa chọn hợp lệ khác nhau và đủ ứng viên khác cho reroll cuối game; không tự chốt thuật toán lấy mẫu hay điều chỉnh lại tỷ lệ khi một bậc hết ứng viên.
- **[CHƯA CHỐT]** Cách rút bậc độ hiếm cho từng vị trí/cho toàn bộ bộ ba, cách phân bổ xác suất nếu bậc được rút không còn thẻ hợp lệ, cách chọn loại thẻ bên trong từng bậc, phân bổ danh mục nâng cấp theo rarity, chi tiết cân bằng và UI. Các giá trị phải có thể cấu hình theo quy tắc chung về Inspector nhưng chưa tự thêm trường hoặc code.
- **[TRẠNG THÁI]** Chỉ chốt GDD; chưa triển khai hoặc kiểm thử Unity, không sửa `main`.


#### Câu GDD Q237 — Cách rút độ hiếm ba thẻ

**[ĐÃ CHỐT — A: BA VỊ TRÍ RÚT ĐỘ HIẾM ĐỘC LẬP, CÓ THỂ TRÙNG BẬC NHƯNG KHÔNG TRÙNG LOẠI NÂNG CẤP, 02/11/2026]** Người dùng xác nhận nguyên văn: “GDD — Cách rút độ hiếm ba thẻ: A. Mỗi vị trí rút độ hiếm độc lập theo tỷ lệ đã chốt; có thể trùng bậc nhưng không trùng loại nâng cấp”.

- **[ĐÃ CHỐT]** Trong mỗi lượt chọn nâng cấp, mỗi vị trí trong **ba thẻ hiển thị** có phép rút bậc độ hiếm **độc lập** theo phân phối cơ sở đã duyệt: **Thường 60%, Hiếm 25%, Sử thi 12%, Huyền thoại 3%**. Các vị trí không dùng một lần rút bậc chung cho toàn bộ bộ ba.
- **[ĐÃ CHỐT]** Hai hoặc cả ba thẻ **được phép cùng bậc độ hiếm**; điều kiện chống trùng áp dụng cho **danh tính/loại nâng cấp**, tức ba lựa chọn phải là ba loại nâng cấp hợp lệ **khác nhau**, không phải ba bậc khác nhau. Thẻ thuộc cùng bậc vẫn phải chọn các nâng cấp khác loại; cùng loại không thể hiện hai lần trong bộ ba.
- **[GIỮ NGUYÊN]** Nguồn lượt từ lên level và nhặt vật phẩm thẻ trong World dùng chung pool và tỷ lệ; xác suất cơ sở không tăng theo level Player hoặc ngày World. Các nâng cấp hữu hạn đã Max Level bị lọc, thẻ vô hạn tiếp tục hợp lệ, và phải bảo đảm ít nhất một loại nâng cấp dự phòng ngoài ba thẻ để reroll; reroll không thay thành loại đang hiện hay loại vừa bị thay.
- **[CHƯA CHỐT]** Khi đã rút một bậc nhưng **không còn ứng viên nâng cấp hợp lệ khác loại** thuộc bậc đó, cách xử lý (rút lại bậc, phân phối lại trọng số cho bậc còn ứng viên, dùng dự phòng hay cách khác) chưa được người dùng chọn. Quy tắc giữ hoặc rút lại bậc riêng khi reroll cũng chưa xác định. Không mặc định bất kỳ thuật toán nào.
- **[TRẠNG THÁI]** Quyết định GDD, chưa code/kiểm thử Unity; chỉ ghi trên nhánh `ai-context`, không thay `main`.


#### Câu GDD Q238 — Bậc độ hiếm không còn ứng viên hợp lệ

**[ĐÃ CHỐT — 02/11/2026: RÚT LẠI ĐỘ HIẾM KHI BẬC KHÔNG CÒN THẺ HỢP LỆ]** Người dùng chọn A: “Rút lại trong các bậc còn thẻ hợp lệ, theo trọng số xác suất được chuẩn hóa”. Mỗi vị trí trong ba thẻ được rút độ hiếm độc lập. Nếu bậc vừa rút không có loại nâng cấp đủ điều kiện, khác các thẻ đang hiện, chỉ chọn lại trong các bậc còn ứng viên. Xác suất sau lọc của mỗi bậc = trọng số cơ sở của bậc đó / tổng trọng số cơ sở của các bậc còn ứng viên. Trọng số ban đầu là Thường 60%, Hiếm 25%, Sử thi 12%, Huyền thoại 3%. Ví dụ bậc Huyền thoại hết ứng viên thì các bậc còn lại có xác suất 60/97, 25/97, 12/97. Ba thẻ vẫn không trùng loại nâng cấp; các luật lọc Max Level, reroll, thẻ vô hạn và chung pool giữa nguồn level/World giữ nguyên. **Chưa chốt:** chọn loại nâng cấp trong cùng bậc, reroll giữ hay rút lại bậc, ngoại lệ khi không bậc nào còn ứng viên do lỗi dữ liệu. **Trạng thái:** mới chốt GDD, chưa code/test Unity; không sửa main.


#### Câu GDD Q239 — Độ hiếm khi reroll

**[ĐÃ CHỐT — A: REROLL RÚT LẠI CẢ BẬC ĐỘ HIẾM VÀ LOẠI NÂNG CẤP, 02/11/2026]** Người dùng xác nhận: “GDD — Độ hiếm khi reroll: A. Rút lại cả bậc độ hiếm và loại nâng cấp theo xác suất đã chốt”.

- Mỗi lần Player reroll một vị trí, hệ thống **rút mới cả bậc độ hiếm và danh tính loại nâng cấp**, không giữ bậc của thẻ cũ. Bậc mới có thể thấp hơn, bằng hoặc cao hơn bậc ban đầu.
- Áp dụng trọng số cơ sở cố định: **Thường 60%, Hiếm 25%, Sử thi 12%, Huyền thoại 3%**, giống lượt lên level và lượt từ thẻ nhặt World, không tăng theo level/ngày World.
- Thẻ được thay thế **không được trùng loại với thẻ vừa reroll hoặc hai thẻ đang hiển thị ở vị trí còn lại**, dù cùng bậc độ hiếm vẫn được phép. Tiếp tục lọc thẻ hữu hạn đã Max Level. Nếu một bậc không còn loại thẻ đủ điều kiện trong tập ứng viên thay thế, loại bậc đó và chuẩn hóa lại trọng số trên các bậc còn ứng viên theo quyết định trước.
- Giữ nguyên **một lượt reroll riêng trên mỗi vị trí trong mỗi bộ ba**, trạng thái đã dùng/chưa dùng được bảo toàn khi đóng/mở UI, chết/hồi sinh và Save/Load; lượt chọn mới tạo lại quyền reroll mới.
- **[CHƯA CHỐT]** Cách chọn loại nâng cấp giữa nhiều ứng viên trong cùng bậc, xử lý lỗi dữ liệu nếu toàn bộ pool thay thế không có ứng viên. Không tự suy ra xác suất của các thẻ cụ thể hoặc thiết kế một cơ chế reroll bổ sung.
- **[TRẠNG THÁI]** Quy tắc GDD đã chốt, chưa có bằng chứng Unity đã triển khai/kiểm thử; không thay `main`.


#### Câu GDD Q240 — Chọn loại nâng cấp trong cùng bậc

**[ĐÃ CHỐT — A: CÁC LOẠI NÂNG CẤP HỢP LỆ TRONG CÙNG BẬC CÓ XÁC SUẤT BẰNG NHAU, 02/11/2026]** Người dùng xác nhận nguyên văn: “GDD — Chọn loại nâng cấp trong cùng bậc: A. Mọi loại nâng cấp hợp lệ trong bậc có xác suất bằng nhau”.

- **[ĐÃ CHỐT]** Sau khi chọn được **bậc độ hiếm**, hệ thống lấy danh sách những **loại nâng cấp còn hợp lệ trong bậc đó** và chọn **ngẫu nhiên đều** giữa các loại. Nếu bậc đó có N loại nâng cấp hợp lệ, xác suất có điều kiện của mỗi loại là **1/N**. Không áp trọng số riêng cho từng loại bên trong cùng một bậc.
- **[GIỮ NGUYÊN]** Bậc độ hiếm được rút theo xác suất cơ sở **Thường 60%, Hiếm 25%, Sử thi 12%, Huyền thoại 3%**, không tăng theo level Player hoặc ngày World. Các vị trí của bộ ba rút bậc độc lập; **có thể cùng bậc nhưng không trùng loại nâng cấp**. Loại hữu hạn đã Max Level bị lọc. Lượt nhận từ level và vật phẩm nhặt World dùng cùng pool và xác suất.
- **[GIỮ NGUYÊN REROLL]** Khi reroll một vị trí, rút lại **cả bậc và loại nâng cấp**. Loại thay thế phải khác **loại thẻ vừa reroll và hai loại thẻ ở vị trí còn lại**; trong bậc được rút mới, chọn đều giữa các loại còn hợp lệ. Nếu bậc không còn ứng viên hợp lệ, chỉ rút bậc trong các bậc còn ứng viên và chuẩn hóa lại trọng số cơ sở. Không làm mới quyền reroll đã tiêu.
- **[PHÂN BIỆT]** “Đều nhau trong cùng bậc” **không** nghĩa mỗi loại thẻ trong toàn pool có cùng xác suất, cũng **không** nghĩa bốn bậc độ hiếm có tỷ lệ ngang nhau. Xác suất cuối cùng còn phụ thuộc bậc và những điều kiện loại trừ trong lượt.
- **[CHƯA CHỐT]** Mỗi **loại nâng cấp** được gán cố định vào một bậc hay có thể xuất hiện ở nhiều bậc và khác mức hiệu lực; danh mục các loại nâng cấp, cơ chế xử lý dữ liệu lỗi nếu không còn ứng viên hợp lệ trên toàn pool. Chưa chốt thông số giá trị/hiệu ứng thẻ.
- **[TRẠNG THÁI]** Quy tắc GDD được xác nhận, chưa có bằng chứng đã triển khai hay kiểm thử Unity; không thay nhánh `main`.


#### Câu GDD Q241 — Phân loại độ hiếm nâng cấp

**[ĐÃ CHỐT — A: MỖI LOẠI NÂNG CẤP CHỈ THUỘC MỘT BẬC ĐỘ HIẾM CỐ ĐỊNH, 02/11/2026]** Người dùng chọn: “GDD — Phân loại độ hiếm nâng cấp: A. Mỗi loại nâng cấp chỉ thuộc một bậc độ hiếm cố định”.

- **[ĐÃ CHỐT]** Mỗi **loại nâng cấp** chỉ được xếp vào **một trong bốn bậc độ hiếm cố định**: Thường, Hiếm, Sử thi hoặc Huyền thoại. Một loại nâng cấp không cùng lúc nằm ở nhiều bậc và không được đổi bậc tự động khi Player lên level, sống lâu hơn, nhận lại cùng loại hay dùng reroll.
- **[GIỮ NGUYÊN]** Bậc độ hiếm được rút riêng cho từng vị trí thẻ với xác suất cơ sở **60% / 25% / 12% / 3%**. Khi đã rút bậc, mọi loại nâng cấp hợp lệ trong bậc đó có xác suất bằng nhau. Ba thẻ trong một lượt có thể cùng bậc nhưng không trùng loại.
- **[GIỮ NGUYÊN REROLL]** Reroll rút lại cả bậc độ hiếm và loại nâng cấp, nhưng bậc của **mỗi loại nâng cấp** vẫn là cố định: nếu bậc mới khác bậc cũ thì hệ thống phải chọn **loại nâng cấp khác thuộc bậc mới**. Loại mới không được trùng loại thẻ vừa thay hoặc hai thẻ còn lại.
- **[GIỮ NGUYÊN BỘ LỌC]** Nâng cấp hữu hạn Max Level không nằm trong pool hợp lệ. Nếu bậc đã rút không còn ứng viên sau khi loại trùng/lọc Max Level thì chỉ rút lại trong những bậc còn ứng viên, với trọng số được chuẩn hóa. Lượt từ lên level và nhặt vật phẩm thẻ trong World có cùng pool và cùng xác suất.
- **[CHƯA CHỐT]** Danh sách cụ thể các loại nâng cấp và bậc cố định của từng loại; việc bậc cao có nhất thiết cho hiệu quả mạnh hơn; xử lý khi toàn pool lỗi/rỗng. Không gán sẵn thẻ hoặc hiệu ứng chỉ từ tên bậc.
- **[TRẠNG THÁI]** Quyết định GDD đã chốt, không phải bằng chứng code hay test Unity. Không sửa `main`.


#### Câu GDD Q242 — Sức mạnh theo độ hiếm

**[ĐÃ CHỐT — A: NÂNG CẤP BẬC CAO ĐƯỢC THIẾT KẾ MẠNH HƠN, 02/11/2026]** Người dùng xác nhận nguyên văn: “GDD — Sức mạnh theo độ hiếm: A. Bậc càng cao thì nâng cấp được thiết kế mạnh hơn”.

- **[ĐÃ CHỐT]** Độ hiếm là một cấp độ định hướng **sức mạnh/giá trị gameplay của nâng cấp**: bậc cao hơn được **thiết kế mạnh hơn** bậc thấp hơn theo thứ tự **Thường < Hiếm < Sử thi < Huyền thoại**. Không xem rarity chỉ là nhãn hình ảnh hoặc thuần túy xác suất rơi.
- **[GIỮ NGUYÊN]** Mỗi **loại nâng cấp** chỉ thuộc **một bậc cố định**; không tự thay đổi bậc theo cấp Player, ngày World hoặc reroll. Xác suất cơ sở của bốn bậc vẫn là **60% / 25% / 12% / 3%**; trong cùng bậc các loại hợp lệ có cơ hội xuất hiện ngang nhau. Lượt nhận từ level và vật phẩm thẻ World sử dụng cùng pool; ba vị trí rút độc lập, chống trùng loại và tuân thủ lọc Max Level, quyền reroll, lưu/khôi phục.
- **[KHÔNG TỰ SUY DIỄN]** Quy tắc mạnh hơn là **định hướng thiết kế nội dung và cân bằng**, chưa định nghĩa công thức nhân sức mạnh, số liệu chỉ số, so sánh tuyệt đối mọi nâng cấp khác cơ chế, hay mặc định bậc cao bắt buộc có hiệu ứng đặc biệt. Không tự nhân bốn mức hiệu quả bằng hệ số cố định, không tự gắn sức mạnh cho loại thẻ chưa được xác định.
- **[CHƯA CHỐT]** Sức mạnh bậc cao thể hiện bằng tăng chỉ số trực tiếp, hiệu ứng/cơ chế độc đáo, hay phối hợp; danh sách loại nâng cấp ở từng bậc, chỉ số và mức tăng theo cấp.
- **[TRẠNG THÁI]** Chỉ là quyết định GDD; chưa lập trình hoặc kiểm thử Unity. Không sửa `main`.


#### Câu GDD Q243 — Cách thể hiện sức mạnh theo độ hiếm

**[ĐÃ CHỐT — C: KẾT HỢP TĂNG CHỈ SỐ VÀ HIỆU ỨNG HOẶC CƠ CHẾ ĐẶC BIỆT THEO ĐỘ HIẾM, 02/11/2026]** Người dùng xác nhận: “GDD — Cách thể hiện sức mạnh theo độ hiếm: C. Kết hợp tăng chỉ số và các hiệu ứng hoặc cơ chế đặc biệt”.

- **[ĐÃ CHỐT]** Thiết kế sức mạnh nâng cấp ở các bậc độ hiếm cao hơn sử dụng **kết hợp hai hướng**: (1) tăng sức mạnh qua **chỉ số/tác dụng trực tiếp** và (2) các **hiệu ứng hoặc cơ chế gameplay đặc biệt**. Giữ định hướng **Thường < Hiếm < Sử thi < Huyền thoại** về sức mạnh/giá trị gameplay của nội dung nâng cấp.
- **[KHÔNG TỰ SUY DIỄN]** Cách “kết hợp” mới chốt ở **định hướng hệ thống**; chưa xác định mọi thẻ có bắt buộc chứa đồng thời cả hai yếu tố, các bậc nào bắt đầu có hiệu ứng đặc biệt, tỉ lệ sức mạnh từ chỉ số so với cơ chế, hay công thức/hệ số mặc định. Chưa thiết kế loại thẻ cụ thể hoặc cân bằng số liệu khi chưa được duyệt.
- **[GIỮ NGUYÊN]** Mỗi loại nâng cấp chỉ thuộc một bậc độ hiếm cố định; tỉ lệ chọn bậc Thường 60%, Hiếm 25%, Sử thi 12%, Huyền thoại 3%; chọn đều giữa các loại nâng cấp hợp lệ cùng bậc; ba thẻ được trùng bậc nhưng không trùng loại; reroll rút lại cả bậc và loại, loại trừ thẻ cũ/hai thẻ đang hiện; lọc Max Level và chuẩn hóa bậc hết ứng viên. Cả lượt lên level và vật phẩm nhặt World cùng quy tắc.
- **[CHƯA CHỐT]** Phân bổ cụ thể hai yếu tố trong từng thẻ, danh mục nâng cấp, điều kiện hiệu ứng đặc biệt và số liệu cân bằng.
- **[TRẠNG THÁI]** Quyết định GDD đã xác nhận, chưa chứng minh đã code hoặc test Unity. Không chỉnh `main`.


#### Câu GDD Q244 — Phân bổ sức mạnh từng thẻ

**[ĐÃ CHỐT — B: NỘI DUNG TỪNG THẺ NÂNG CẤP LINH HOẠT GIỮA CHỈ SỐ VÀ HIỆU ỨNG ĐẶC BIỆT, 02/11/2026]** Người dùng xác nhận: “GDD — Phân bổ sức mạnh từng thẻ: B. Linh hoạt theo loại nâng cấp, có thẻ tăng chỉ số, có thẻ hiệu ứng đặc biệt và có thẻ kết hợp cả hai”.

- **[ĐÃ CHỐT]** Mỗi loại nâng cấp được thiết kế **linh hoạt theo công dụng**, có thể thuộc một trong ba hướng: **(1) tăng chỉ số/tác dụng trực tiếp**, **(2) có hiệu ứng/cơ chế gameplay đặc biệt**, hoặc **(3) kết hợp tăng chỉ số và hiệu ứng/cơ chế đặc biệt**. Không bắt buộc mọi thẻ phải có đồng thời cả hai yếu tố.
- **[GIỮ NGUYÊN]** Quyết định trước về sức mạnh tổng thể qua **kết hợp hai hướng** áp dụng ở **cấp thiết kế danh mục nâng cấp**, không phải yêu cầu từng thẻ phải kết hợp. Thứ tự định hướng sức mạnh/giá trị gameplay vẫn là **Thường < Hiếm < Sử thi < Huyền thoại**, ngay cả khi có thẻ tập trung vào một loại tác dụng.
- **[GIỮ NGUYÊN]** Mỗi **loại nâng cấp** thuộc một bậc độ hiếm cố định. Xác suất bậc vẫn Thường 60%, Hiếm 25%, Sử thi 12%, Huyền thoại 3%; chọn đều giữa các loại hợp lệ trong cùng bậc, ba vị trí rút độc lập và không trùng loại, reroll có thể đổi cả bậc lẫn loại, lọc Max Level và chuẩn hóa trọng số nếu bậc hết ứng viên. Lượt nhận do lên level hoặc nhặt vật phẩm thẻ World dùng chung pool.
- **[KHÔNG TỰ SUY DIỄN]** Chưa chốt loại thẻ cụ thể, tính năng/chỉ số/hiệu ứng của mỗi thẻ, cấp tối đa hoặc công thức thay đổi hiệu lực khi tăng cấp. Việc thẻ chỉ có hiệu ứng đặc biệt không có nghĩa thẻ này phải đồng thời tăng một chỉ số nền; việc tăng cấp lặp lại cùng loại cũng chưa quy định cách phát triển hiệu ứng cụ thể.
- **[TRẠNG THÁI]** Đây là quyết định thiết kế được người dùng duyệt; chưa có bằng chứng đã lập trình, biên dịch hoặc kiểm thử Unity. Không thay đổi `main`.


#### Câu GDD Q245 — Phát triển hiệu ứng nâng cấp khi lên cấp

**[ĐÃ CHỐT — A: HIỆU ỨNG ĐẶC BIỆT TĂNG SỨC MẠNH Ở MỖI CẤP NÂNG CẤP, 02/11/2026]** Người dùng xác nhận nguyên văn: “GDD — Phát triển hiệu ứng nâng cấp khi lên cấp: A. Tăng sức mạnh hiệu ứng ở mỗi cấp”.

- **[ĐÃ CHỐT]** Đối với một **loại nâng cấp có hiệu ứng/cơ chế gameplay đặc biệt**, mỗi lần Player **chọn lại nâng cấp đó để tăng thêm một cấp hợp lệ**, **sức mạnh hoặc hiệu lực của hiệu ứng hiện có tăng theo cấp**. Việc chọn cùng loại nâng cấp không phải chỉ chờ một mốc cấp cố định mới mạnh hơn. Các loại có Max Level chỉ tăng tới Max Level; loại unlimited-level tiếp tục được tăng khi chọn lại.
- **[GIỮ NGUYÊN]** Cách tạo nâng cấp theo từng loại vẫn linh hoạt: có loại chỉ tăng chỉ số, loại chuyên hiệu ứng đặc biệt, loại kết hợp cả hai. Quy tắc tăng sức mạnh hiệu ứng **chỉ áp dụng cho loại có hiệu ứng đặc biệt**, không ép thẻ thuần chỉ số phải sinh ra hiệu ứng mới.
- **[KHÔNG TỰ SUY DIỄN]** “Tăng sức mạnh ở mỗi cấp” không chốt kiểu tính: tăng tuyến tính, tăng theo phần trăm, theo đường cong riêng hoặc ảnh hưởng thông số nào (cường độ, thời gian, phạm vi, tần suất, điều kiện, v.v.). Không tự thêm hiệu ứng mới ở mốc cấp hoặc ấn định giá trị nâng cấp cụ thể. Chưa chốt công thức tăng của thẻ có nhiều thành phần hiệu ứng.
- **[GIỮ NGUYÊN]** Một loại nâng cấp chỉ có một bậc rarity cố định. Phân phối rút bậc Thường 60%, Hiếm 25%, Sử thi 12%, Huyền thoại 3%; chọn đều các loại nâng cấp hợp lệ trong mỗi bậc; ba vị trí được trùng bậc nhưng không trùng loại; reroll đổi cả bậc và loại, giữ lọc Max Level và các luật trước. Nguồn lượt lên level và nhặt vật phẩm World có quy tắc như nhau.
- **[TRẠNG THÁI]** Quyết định GDD đã chốt; chưa có bằng chứng code/test Unity, không sửa `main`.


**[CHƯA CHỐT — 2026-11-02: Công thức hiệu ứng nâng cấp]** Người dùng chọn D: Khác / Chưa quyết định. Chưa có công thức tăng sức mạnh được phê duyệt. Giữ nguyên quy tắc hiệu ứng đặc biệt tăng hiệu lực tại mỗi cấp. Chưa triển khai Unity.


#### Câu GDD Q246 — Cách tăng cấp thẻ có cơ chế đặc biệt

**[ĐÃ CHỐT — A: CƠ CHẾ ĐẶC BIỆT CHỈ NÂNG CẤP THÔNG SỐ, KHÔNG MỞ THÊM CƠ CHẾ, 02/11/2026]** Người dùng xác nhận: “GDD — Cách tăng cấp thẻ có cơ chế đặc biệt: A. Chỉ tăng sức mạnh/thông số của cơ chế đã mở ở cấp 1”.

- **[ĐÃ CHỐT]** Đối với loại thẻ có **cơ chế đặc biệt và có thể tăng cấp**: lần nhận đầu (cấp 1) mở cơ chế; khi chọn lại cùng loại thẻ hợp lệ chỉ **cải thiện sức mạnh hoặc thông số của cơ chế đã có**, không mở thêm cơ chế/chức năng mới ở các mốc cấp sau.
- **[GIỮ NGUYÊN]** Cải thiện ở từng cấp hợp lệ theo quyết định trước. Không bắt buộc mỗi cơ chế đều có thể nâng cấp: giới hạn cấp được cấu hình riêng theo loại thẻ; thẻ một cấp không xuất hiện lại sau khi nhận.
- **[CHƯA CHỐT]** Thông số nào được tăng và mức tăng thực tế theo từng loại thẻ. Ví dụ số đạn thêm/phạm vi/xác suất chỉ là ví dụ nếu chưa được người dùng duyệt thành loại thẻ chính thức. Không tự tạo thêm tính năng tại cấp 2, 3 hoặc cao hơn.
- **[TRẠNG THÁI]** Đây là quyết định GDD, chưa code hoặc kiểm thử Unity; giữ nguyên `main`.

#### Câu GDD Q247 — Kiểu tăng sức mạnh khi chọn lại thẻ

**[ĐÃ CHỐT — D + GHI CHÚ: CÁCH TĂNG CHỈ SỐ THEO TÍNH CHẤT TỪNG THẺ, 02/11/2026]** Người dùng chọn D/Khác nhưng ghi chú cụ thể: “Chỉ số thì sẽ cộng theo % nếu nó phù hợp còn mấy dạng như + 1 tia đạn thì mỗi lần chỉ thêm 1. còn 1 số card thì nó chỉ xuất hiện 1 lần cho cơ chế nó quá bá thì không nâng cấp.” **Ghi chú có nội dung rõ là quy tắc đã duyệt**, không xem toàn bộ lựa chọn D là chưa quyết định.

- **[ĐÃ CHỐT — CHỈ SỐ]** Các **chỉ số phù hợp** sẽ được cộng/tăng theo **phần trăm** khi nâng cấp tiếp. Không mặc định mọi chỉ số đều tăng theo %, không mặc định dùng cùng tỷ lệ cho tất cả thẻ.
- **[ĐÃ CHỐT — THÔNG SỐ ĐẾM NGUYÊN]** Với các tác dụng thể hiện bằng **số lượng riêng lẻ**, chẳng hạn một thẻ thêm tia/viên đạn, mức cộng được thiết kế theo đơn vị đếm thay vì tỷ lệ %. Trong ví dụ người dùng nêu, **mỗi lần tăng cấp thêm đúng 1 tia đạn**; không biến thành thêm một tỷ lệ phần trăm tia đạn hoặc tự cộng nhiều tia hơn. Ví dụ này minh họa cách tăng theo số đếm, chưa tự ấn định một thẻ cụ thể vào danh mục chính thức.
- **[ĐÃ CHỐT — THẺ CHỈ XUẤT HIỆN MỘT LẦN]** Một số loại thẻ có cơ chế quá mạnh sẽ **chỉ được nhận một lần, không thể nâng cấp tiếp**. Thiết kế loại thẻ này với **Max Level = 1**; sau khi Player đã nhận thì thẻ bị loại khỏi pool tạo bộ ba và pool reroll theo quy tắc lọc Max Level đã chốt. Không tự biến mọi thẻ cơ chế đặc biệt thành thẻ một cấp; việc chọn thẻ nào thuộc nhóm này tùy theo sức mạnh và mục đích cân bằng của loại đó.
- **[TƯƠNG THÍCH QUY TẮC CŨ]** Thẻ cơ chế đặc biệt **có nhiều cấp** chỉ tăng sức mạnh/thông số của cơ chế mở ở cấp 1, không thêm cơ chế mới. Các loại thẻ vẫn có thể tăng chỉ số, có hiệu ứng, có cơ chế hoặc kết hợp. Thẻ đã sở hữu chưa Max Level được chọn lại để tăng cấp, không tạo bản sao; thẻ Max Level bị loại; các loại vô hạn tiếp tục hợp lệ. Độ hiếm, xác suất, ba vị trí không trùng loại và reroll không đổi.
- **[CHƯA CHỐT]** Danh mục thẻ và loại nào có Max Level=1, loại nào tăng theo %, số % cụ thể, cộng % trên chỉ số gốc hay chỉ số hiện tại, số cấp tối đa của từng thẻ, cách phối hợp các hệ số khi cùng tăng một chỉ số; công thức tăng sức mạnh của từng hiệu ứng/cơ chế cụ thể vẫn cần thiết kế riêng. Không mặc định tăng lũy tiến hay cộng dồn tuyến tính trước khi được chốt.
- **[TRẠNG THÁI]** Chỉ bổ sung quyết định thiết kế đã duyệt; chưa code, chưa compile/test Unity và không thay đổi nhánh `main`.


#### Câu GDD Q248 — Cách tính phần trăm tăng chỉ số

**[ĐÃ CHỐT — A: TỶ LỆ PHẦN TRĂM TÍNH TUYẾN TÍNH TRÊN CHỈ SỐ GỐC, 02/11/2026]** Người dùng xác nhận nguyên văn: “GDD — Cách tính phần trăm tăng chỉ số: A. Cộng phần trăm dựa trên chỉ số gốc. Ghi chú: Các game họ thường tính theo tuyến tính hay luỹ tiến”. **Lựa chọn A là quyết định chính thức**, còn câu hỏi trong ghi chú là yêu cầu giải thích thêm, không làm mất hiệu lực A.

- **[ĐÃ CHỐT]** Đối với nâng cấp thuộc nhóm **tăng chỉ số theo phần trăm**, mỗi lần tăng một cấp hợp lệ sẽ **cộng thêm một tỷ lệ tính trên giá trị chỉ số gốc**, theo cách **tuyến tính/cộng dồn phần trăm (additive)**; không lấy chỉ số đã tăng ở cấp trước để nhân tiếp theo kiểu lũy tiến. Mức cộng phần trăm của từng loại thẻ vẫn cấu hình/cân bằng riêng, chưa chốt đồng loạt.
- **[MINH HỌA, KHÔNG CHỐT TRỊ SỐ]** Một chỉ số gốc giả định bằng 100; một thẻ cho +10% mỗi cấp: cấp 1 = 110, cấp 2 = 120, cấp 3 = 130; không phải 110 → 121 → 133,1. Với một thẻ có mức tăng cố định p% trên giá trị gốc B ở mỗi cấp, phép tính minh họa là B × (1 + cấp × p/100). Đây là công thức cho **phần bonus của loại thẻ đó**; không tự suy rộng thành quy tắc cộng tất cả nguồn modifier khác của game.
- **[GIỮ NGUYÊN NGOẠI LỆ ĐÃ CHỐT]** Chỉ áp dụng tính % khi tính chất chỉ số phù hợp. Các thông số **số lượng nguyên** (ví dụ thêm 1 tia đạn mỗi cấp) dùng mức cộng đơn vị theo thiết kế, không đổi sang cộng %. Những thẻ có cơ chế quá mạnh được thiết kế **Max Level = 1**: nhận một lần, không xuất hiện lại. Thẻ có cơ chế đặc biệt được phép tăng cấp chỉ cải thiện thông số/sức mạnh cơ chế đã mở từ cấp 1, không mở cơ chế mới.
- **[KHÔNG THAY QUY TẮC THẺ]** Player chọn lại loại thẻ đã có nhưng chưa Max Level thì tăng cấp, không tạo bản sao. Thẻ hữu hạn Max Level bị lọc khỏi pool và reroll; loại vô hạn vẫn hợp lệ. Bốn bậc rarity 60/25/12/3, ba thẻ không trùng loại và reroll theo GDD không đổi.
- **[CHƯA CHỐT]** Định nghĩa chính xác **chỉ số gốc** trong hệ thống khi có trang bị, vũ khí, buff/debuff, nhiều loại thẻ cùng tăng một stat; thứ tự kết hợp các nguồn modifier và quy tắc giới hạn/chặn trần một số chỉ số; các mức p% theo từng thẻ và danh sách thẻ. Quy tắc tăng **hiệu ứng đặc biệt** riêng vẫn chưa có công thức thống nhất; quyết định này chỉ chốt trường hợp thẻ tăng **chỉ số theo %**.
- **[TRẠNG THÁI]** Đã chốt thiết kế GDD; chưa triển khai hoặc kiểm thử Unity, không ghi code/asset lên nhánh `main`.

#### Câu GDD Q249 — Cơ sở tính phần trăm từ thẻ

**[ĐÃ CHỐT — A: BONUS TỪ THẺ TÍNH TRÊN CHỈ SỐ NỀN, KHÔNG BAO GỒM BONUS TRANG BỊ, 02/11/2026]** Người dùng xác nhận nguyên văn: “GDD — Cơ sở tính phần trăm từ thẻ: A. Tính trên chỉ số nền, không bao gồm bonus trang bị”.

- **[ĐÃ CHỐT]** Với các loại thẻ **tăng chỉ số theo phần trăm**, giá trị nền để tính phần trăm là **chỉ số nền của đối tượng tương ứng đang được nâng cấp** (ví dụ MaxHP nền của Player hoặc sát thương nền của vũ khí liên quan), **không cộng bonus từ trang bị trước khi tính phần trăm của thẻ**. Quy tắc này cụ thể hóa quyết định trước rằng mỗi cấp thẻ cộng phần trăm tuyến tính trên chỉ số gốc; không tính lũy tiến theo giá trị hiện tại.
- **[MINH HỌA, KHÔNG CHỐT TRỊ SỐ HAY VẬT PHẨM]** Giả sử HP nền 100, một vật phẩm giả định cho +20 HP và thẻ cho +10% HP mỗi cấp. Bonus từ thẻ cấp 1 là **10% × 100 = 10 HP**, **không phải 10% × 120 = 12 HP**. Nếu riêng vật phẩm cũng cộng cố định +20 HP, tổng minh họa là 100 + 20 + 10 = 130 HP. Đây không phải bằng chứng game có vật phẩm áo giáp tăng HP hay đã chốt công thức chung cho mọi nguồn khác.
- **[GIỮ NGUYÊN]** Chỉ số phù hợp tăng theo phần trăm; thông số đếm nguyên (ví dụ +1 tia đạn mỗi lần tăng cấp) không dùng %. Thẻ quá mạnh Max Level = 1; các loại có nhiều cấp tăng cấp nâng cấp hiện có chứ không tạo bản sao. Nâng cấp có cơ chế đặc biệt không tự mở cơ chế mới ở các cấp sau. Các quy tắc chọn ba thẻ, chống trùng loại, rarity, reroll và lọc Max Level giữ nguyên.
- **[CHƯA CHỐT]** Cách kết hợp nhiều thẻ khác loại cùng tăng một chỉ số; thứ tự áp dụng bonus từ các nguồn khác nhau trong những trường hợp không đơn giản là cộng giá trị; chỉ số nền được lấy tại thời điểm nào nếu có biến động theo tiến trình; danh mục và giá trị cụ thể từng loại trang bị (nếu có), giới hạn chỉ số và mức phần trăm từng thẻ. Không tự coi hệ thống trang bị hay bonus trang bị giả định đã được lập trình.
- **[TRẠNG THÁI]** Quy tắc thiết kế mới được người dùng duyệt; chưa triển khai hoặc kiểm thử Unity. Không thay đổi `main`.

#### Câu GDD Q250 — Cách kết hợp nhiều thẻ cùng tăng một chỉ số

**[ĐÃ CHỐT — A: CỘNG PHẦN TRĂM NHIỀU THẺ TRÊN CÙNG CHỈ SỐ NỀN, 02/11/2026]** Người dùng xác nhận nguyên văn: “GDD — Cách kết hợp nhiều thẻ cùng tăng một chỉ số: A. Cộng các phần trăm trên cùng chỉ số nền”.

- **[ĐÃ CHỐT]** Khi Player sở hữu **nhiều loại thẻ khác nhau cùng tăng một chỉ số theo %**, bonus % của từng thẻ được **cộng với nhau** và tính trên **cùng một giá trị chỉ số nền**. Không nhân bonus của thẻ này với giá trị đã tăng từ thẻ khác, không chọn chỉ bonus cao nhất và không tự xem hai thẻ cùng tác dụng là xung đột.
- **[MINH HỌA, KHÔNG CHỐT MỨC %]** Chỉ số nền 100; thẻ X cho +10%, thẻ Y cho +15% → tổng bonus = +25% so với nền; kết quả riêng từ nền và hai thẻ là 100 × (1 + 0,10 + 0,15) = 125, **không phải** 126,5 do nhân 1,10 × 1,15. Nếu cùng loại thẻ được tăng nhiều cấp, tổng tỷ lệ của loại thẻ đó vẫn cộng theo cấp trên giá trị nền, sau đó cộng chung với các loại khác.
- **[GIỮ NGUYÊN]** Nền tính % không bao gồm bonus trang bị theo quyết định trước; nếu có bonus trang bị dạng cộng cố định thì bonus đó được xét riêng, không trở thành nền để nhân %. Thông số đếm nguyên (ví dụ thêm 1 tia mỗi cấp) không ép chuyển sang %. Nâng cấp một cấp Max Level=1 không tăng thêm; cơ chế nhiều cấp chỉ tăng sức mạnh của cơ chế cấp 1. Lọc Max Level, rarity và các luật reroll giữ nguyên.
- **[CHƯA CHỐT]** Danh sách những thẻ cùng tác dụng, mức % mỗi cấp của từng loại, tổng hợp bonus từ các nguồn không phải thẻ (trang bị, buff/debuff, thay đổi chỉ số nền trong runtime), giới hạn giá trị của một vài chỉ số. Không tự đặt cap hoặc tạo nội dung thẻ chưa được duyệt.
- **[TRẠNG THÁI]** Đã chốt GDD; chưa có bằng chứng code hay kiểm thử Unity, không chỉnh nhánh `main`.

#### Câu GDD Q251 — Phạm vi áp dụng giới hạn mềm

**[QUYẾT ĐỊNH MỚI NHẤT — BỎ GIỚI HẠN MỀM, KHÔNG GIẢM HIỆU QUẢ NÂNG CẤP, 03/11/2026]** Người dùng xác nhận nguyên văn: “GDD — Phạm vi áp dụng giới hạn mềm: D. Khác / Chưa quyết định. Ghi chú: à tôi nghĩa không cần giới hạn đâu sửa lại đi”. Đây là yêu cầu **đổi quyết định trước về giới hạn mềm**, không chỉ hoãn chọn phạm vi. **Quy tắc trước từng chọn B: hệ số làm hiệu quả thực tế giảm dần khi tổng chỉ số cao — nay bị hủy và không còn hiệu lực**; thông tin cũ chỉ là lịch sử thảo luận, không được dùng để triển khai.

- **[ĐÃ CHỐT]** Không áp đặt **giới hạn mềm, hệ số giảm dần hiệu quả hoặc đường cong diminishing returns** lên phần tăng sức mạnh từ các thẻ chỉ vì tổng chỉ số hoặc cấp nâng cấp đã cao. Các lần tăng cấp hợp lệ đóng góp **đúng mức cộng danh nghĩa đã chốt cho loại thẻ**, không tự giảm giá trị tác dụng dựa trên tổng chỉ số tích lũy.
- **[GIỮ NGUYÊN]** Với chỉ số được tăng bằng phần trăm: mỗi cấp cộng tỷ lệ tính trên **chỉ số nền**, không gồm bonus từ trang bị; nhiều loại thẻ cùng tăng một chỉ số thì **cộng các phần trăm** trên cùng nền (không nhân lũy tiến). Ví dụ minh họa nền 100, tổng bonus thẻ +25% thì được 125 từ nền và các thẻ, không áp thêm bộ giảm hiệu quả để biến thành số khác.
- **[GIỮ NGUYÊN]** Thông số đếm nguyên (ví dụ thêm đúng 1 tia mỗi cấp) tăng theo đơn vị đã thiết kế; thẻ quá mạnh có thể có Max Level=1; thẻ hữu hạn dừng ở Max Level của riêng loại đó, trong khi thẻ vô hạn được tiếp tục tăng khi chọn lại. Điều này **không đồng nghĩa xóa giới hạn cấp của mọi loại thẻ**.
- **[PHÂN BIỆT]** Không dùng giới hạn mềm để cân bằng gameplay **không loại bỏ kiểm tra giá trị hợp lệ và bảo vệ kỹ thuật bắt buộc** (chẳng hạn tránh lỗi số, hiệu năng hay đại lượng có giới hạn logic). Những bảo vệ kỹ thuật không phải là công thức làm yếu phần cộng từ thẻ, và chưa có thông số cụ thể được duyệt.
- **[CHƯA CHỐT]** Danh mục thẻ, tỷ lệ tăng cụ thể, cách kết hợp nguồn bonus ngoài thẻ, giá trị giới hạn kỹ thuật theo từng chỉ số. **Không tự đề xuất hay áp hệ số giảm hiệu quả mới** trái với quyết định hiện hành.
- **[TRẠNG THÁI]** Quyết định GDD đã xác nhận; chưa lập trình, biên dịch hoặc kiểm thử Unity; không chỉnh `main`.

**[ĐỀ XUẤT MỚI CẦN LÀM RÕ — GIỚI HẠN LV50 VÀ THẺ DỰ PHÒNG HỒI MÁU/TIỀN, 03/11/2026]** Người dùng nêu: “hoặc giới hạn các nâng cấp đó ở mức lv50 và nếu không còn thẻ hợp lệ thì sẽ có thẻ hồi máu và thẻ nhận 1 ít tiền của game”.

- **[ĐỀ XUẤT — CHƯA CHỐT PHẠM VI LV50]** Cân nhắc thay một phần hoặc toàn bộ loại nâng cấp trước đây không giới hạn cấp bằng **Max Level = 50**. Chữ “hoặc” và “các nâng cấp đó” chưa chỉ rõ áp dụng cho toàn bộ thẻ vô hạn, chỉ thẻ tăng chỉ số hay từng loại thẻ được chọn. Chưa tự chuyển tất cả thẻ thành Max Level=50; vẫn giữ quy tắc giới hạn riêng trong Inspector và Max Level=1 cho thẻ quá mạnh cho đến khi phạm vi được xác nhận.
- **[Ý TƯỞNG THẺ DỰ PHÒNG]** Khi **không còn thẻ nâng cấp hợp lệ**, người dùng đề xuất xuất hiện **thẻ hồi máu** và **thẻ nhận một ít tiền trong game** thay vì hết lựa chọn. Đây là phần thưởng sử dụng một lần trong lượt chọn, **chưa tự mặc định chúng có cấp, có bậc hiếm hay nằm trong pool nâng cấp bình thường**. Lượng HP hồi, cách xử lý khi đầy HP và số tiền được thưởng chưa chốt. Không tự coi giới hạn hồi máu qua ăn/uống hoặc cách dùng băng gạc trước đây là quy tắc áp trực tiếp lên thẻ hồi máu mới.
- **[XUNG ĐỘT CẦN GIẢI QUYẾT]** GDD đã chốt 3 loại thẻ khác nhau mỗi lượt, ít nhất một loại dự phòng để reroll, và endgame dựa trên thẻ nâng cấp vô hạn. Khi toàn bộ nâng cấp hữu hạn Max Level=50, **chỉ có hai thẻ dự phòng hồi máu và nhận tiền thì chưa đủ tạo ba thẻ khác nhau và một loại dự phòng reroll**. Phải chốt mô hình slot/thẻ thưởng/reroll cho tình huống pool cạn trước khi áp dụng; không tự phá quy tắc chống trùng cũ.
- **[PHẠM VI TIỀN TỆ]** GDD V1 trước đây không xác nhận hệ thống tiền tệ riêng hoặc thương nhân/NPC. “Tiền của game” là ý tưởng mới, chưa chốt có loại tiền chính thức nào, dùng để làm gì, lưu World và hiển thị ra sao. Không tự tạo wallet/currency, hoặc đổi nguyên liệu gỗ/đá/kim loại thành tiền.
- **[ĐÃ CHỐT TRƯỚC VÀ VẪN HIỆU LỰC]** Không áp hệ số giảm hiệu quả (soft cap); nâng cấp theo % cộng tuyến tính trên chỉ số nền, nhiều thẻ cùng chỉ số cộng phần trăm. Trần cấp hữu hạn nếu chốt sau này là **giới hạn số lần nhận loại thẻ**, không phải làm yếu bonus ở cấp cao.
- **[TRẠNG THÁI]** Đề xuất mới được ghi để thảo luận, **chưa phải phê duyệt cuối** cho Lv50, thẻ dự phòng hoặc kinh tế V1. Chưa viết code/test Unity; không chỉnh `main`.

#### Câu GDD Q252 — Phạm vi giới hạn nâng cấp Lv50

**[CHỐT A — TOÀN BỘ THẺ VỐN VÔ HẠN CHUYỂN MAX LEVEL 50 — 03/11/2026]** Người dùng chốt: “GDD — Phạm vi giới hạn nâng cấp Lv50: A. Tất cả nâng cấp trước đây được thiết kế không giới hạn cấp sẽ chuyển sang Max Level 50”.

- **[ĐÃ CHỐT]** Mọi loại thẻ **trước đây có cấp vô hạn** chuyển sang **Max Level 50**. Khi chọn lại loại còn dưới cấp 50, tăng cấp loại đang sở hữu; đạt 50 thì không xuất hiện trong lựa chọn hoặc reroll nữa. Các loại có giới hạn hữu hạn riêng từ trước (kể cả Max Level 1) giữ nguyên giới hạn đó, không đổi tất cả thành 50.
- **[THAY THẾ QUY TẮC CŨ]** Không còn dựa vào thẻ tăng cấp vô hạn để bảo đảm luôn có 3 loại khác nhau cộng 1 dự phòng reroll ở cuối game. Luật bộ ba không trùng và reroll cũ chưa tự bị xóa; cần giải quyết việc thiếu pool sau khi tất cả đã Max Level.
- **[Ý TƯỞNG THẺ DỰ PHÒNG CHƯA CHỐT CHI TIẾT]** Người dùng trước đó đề xuất hồi máu và nhận ít tiền trong game khi hết nâng cấp. Hai loại này chưa đủ thay thế 3 lựa chọn khác nhau cộng 1 dự phòng; chưa chốt số ô, reroll, số HP/tiền, độ hiếm hay hệ thống tiền tệ chính thức trong V1.
- **[GIỮ NGUYÊN]** Không dùng giới hạn mềm/giảm hiệu quả. Các thẻ tăng % cộng tuyến tính trên chỉ số nền, cộng % giữa thẻ; thẻ cộng số nguyên giữ số nguyên. **Max Level 50 là cấp của loại nâng cấp, không phải Player Level hoặc giới hạn của mọi trị số.**
- **[TRẠNG THÁI]** Chỉ thay đổi GDD trên ai-context; không có code/test Unity hay thay đổi main.

#### Câu GDD Q253 — Thẻ dự phòng khi mọi nâng cấp đã Max Level

**[ĐÃ CHỐT — A: CHỈ HAI THẺ THƯỞNG KHI HẾT TOÀN BỘ NÂNG CẤP HỢP LỆ, 03/11/2026]** Người dùng chọn: “GDD — Thẻ dự phòng khi mọi nâng cấp đã Max Level: A. Chỉ hiện 2 thẻ: Hồi máu và Nhận tiền; không có reroll trong trường hợp này”.

- **[ĐÃ CHỐT — CHỈ KHI SỐ NÂNG CẤP HỢP LỆ = 0]** Khi mọi loại nâng cấp đã đạt Max Level hoặc không còn loại nâng cấp nào hợp lệ, UI chọn phần thưởng **chỉ hiển thị đúng hai thẻ**: **Hồi máu** và **Nhận một ít tiền trong game**. Player chọn một trong hai thẻ cho lượt đang xử lý; không tự tặng đồng thời cả hai. Không bắt buộc duy trì 3 ô, không bổ sung thẻ thứ ba và **không có reroll** ở chế độ đặc biệt này.
- **[NGOẠI LỆ ĐƯỢC PHÊ DUYỆT]** Quy tắc thông thường “3 thẻ khác loại và có ứng viên dự phòng cho reroll” **không áp dụng trong trạng thái pool nâng cấp đã cạn hoàn toàn**. Với những lượt vẫn có các nâng cấp hợp lệ, các quy tắc thông thường giữ nguyên trừ khi có quyết định mới về pool thiếu 1–2 thẻ.
- **[GIỮ NGUYÊN]** Mỗi loại nâng cấp từng vô hạn hiện được giới hạn Max Level=50; thẻ có giới hạn khác vẫn giữ Max Level riêng và bị loại khỏi lựa chọn khi đạt Max Level. Lượt nâng cấp chờ, cách mở UI thủ công và tính liên tục của World giữ theo GDD; không tự động mở UI hay dừng gameplay chỉ vì hết pool. Nhặt thẻ vật phẩm World vẫn cấp một lượt chọn như lên cấp.
- **[CHƯA CHỐT]** Mức HP thực tế hồi và xử lý khi Player đầy máu; số lượng tiền, tên và công dụng của loại tiền, cơ chế kinh tế V1; việc lưu/hiển thị giá trị thưởng; cách xử lý khi chỉ còn 1 hoặc 2 loại nâng cấp hợp lệ, và cách reroll trong trường hợp thiếu ứng viên trước khi cạn hoàn toàn. Không tự suy ra có hệ thống tiền game đã được lập trình.
- **[TRẠNG THÁI]** Đã chốt nguyên tắc UI phần thưởng khi pool bằng 0; chưa code/compile/test Unity, không sửa `main`.

**[ĐÍNH CHÍNH ƯU TIÊN CAO — THẺ HỒI MÁU VÀ NHẬN TIỀN LÀ HAI LOẠI THẺ THƯỜNG TRỰC TRONG CÙNG POOL, 03/11/2026]** Người dùng đính chính nguyên văn: “ý là cái hồi máu với tiền nó cũng tính là 2 thẻ bình thường và 2 thứ này có thể xuất hiện vô hạn chứ không chia ra như thế”. **Cách hiểu mới nhất này thay thế việc tách chế độ/thẻ dự phòng riêng khi pool nâng cấp cạn** trong các đoạn lịch sử trước; không tạo pool dự phòng riêng hay chuyển mode.

- **[ĐÃ CHỐT — CÙNG POOL]** “Hồi máu” và “Nhận một ít tiền trong game” là **hai loại thẻ bình thường trong cùng hệ thống thẻ được roll** với các loại thẻ nâng cấp, không phải chỉ được đưa vào khi các thẻ khác đạt Max Level. Chúng có thể được rút và hiển thị ngay cả khi các nâng cấp khác vẫn hợp lệ. Từ “bình thường” ở đây là **thẻ thuộc hệ thống lựa chọn thông thường**, KHÔNG tự xác định bậc độ hiếm **Thường/Common** cho cả hai.
- **[ĐÃ CHỐT — TÁI XUẤT HIỆN KHÔNG GIỚI HẠN]** Hai loại thẻ này **có thể xuất hiện và được chọn lặp lại không giới hạn qua nhiều lượt chọn**; nhận thẻ sẽ thực hiện thưởng hồi HP hoặc thưởng tiền của lượt đó, **không phải tăng cấp nâng cấp tích lũy và không bị giới hạn Max Level=50**. Chúng vẫn là hai **loại thẻ khác nhau**; không được xuất hiện bản sao cùng loại ở hai vị trí trong một bộ theo quy tắc chống trùng hiện hành.
- **[SỐ LỰA CHỌN LÀ KẾT QUẢ TỪ POOL THỐNG NHẤT]** Khi còn **từ 2 loại nâng cấp hợp lệ trở lên**, cộng với 2 loại thẻ hồi máu/nhận tiền sẽ có từ 4 ứng viên, bộ thẻ thông thường hiển thị 3 loại khác nhau, còn ít nhất 1 loại tiềm năng thay thế khi reroll (vẫn phải tuân luật lọc các thẻ đang thấy và thẻ vừa thay). Khi còn **1 loại nâng cấp hợp lệ**, tổng là 3 loại, hiển thị 3 lựa chọn. Khi **0 loại nâng cấp hợp lệ**, chỉ còn hai thẻ Hồi máu và Nhận tiền nên hiển thị đúng 2 lựa chọn. **Không phát sinh một “chế độ thưởng” riêng**; màn hình hiển thị theo ứng viên hợp lệ thực tế.
- **[REROLL]** Reroll tiếp tục tuân quy tắc cùng pool, không trùng loại với các thẻ đang hiện hoặc thẻ bị thay. Khi chỉ còn 3 hoặc 2 loại hợp lệ thì không có ứng viên thứ tư/ứng viên thay thế theo luật chống trùng; **không tự tạo thẻ trùng hoặc ép reroll ra kết quả vô hiệu**. Trạng thái quyền reroll/nút reroll khi không có ứng viên thay thế (ẩn, khóa, giữ quyền, thông báo...) chưa được người dùng duyệt. Quyết định trước “không reroll khi chỉ còn hai thẻ” là **hệ quả thiếu ứng viên**, KHÔNG phải luật riêng theo mode.
- **[GIỮ NGUYÊN]** Các thẻ nâng cấp từng vô hạn chuyển Max Level=50; thẻ có giới hạn hữu hạn riêng giữ nguyên; các loại đạt Max Level bị loại khỏi pool. Rarity 60/25/12/3 và cơ chế chọn đều giữa các loại trong cùng bậc, lựa chọn ba thẻ, reroll, UI thủ công và World không Pause vẫn áp dụng khi đủ ứng viên. Hai loại thẻ thưởng được thêm vào pool nhưng **chưa chốt bậc độ hiếm riêng** cho mỗi loại, cách phân phối thực tế hoặc giá trị thưởng.
- **[CHƯA CHỐT]** Lượng hồi HP và xử lý khi HP đầy, lượng tiền và hệ thống tiền tệ V1, bậc độ hiếm cố định của hai loại thẻ thưởng, luật UI của nút reroll khi còn dưới 4 loại hợp lệ. Không tự suy ra hệ thống tiền đã có trong Unity hoặc rằng chọn “Hồi máu” tăng một cấp nâng cấp nào đó.
- **[TRẠNG THÁI]** Đây là quyết định thiết kế sửa cách hiểu GDD, chưa chỉnh code/asset hay kiểm thử Unity; không đổi nhánh `main`.

#### Câu GDD Q254 — Độ hiếm của thẻ Hồi máu và Nhận tiền

**[ĐÍNH CHÍNH ĐÃ CHỐT — ĐỘ HIẾM PHỤ THUỘC BỘ THÔNG SỐ VÀ HIỆU ỨNG CỦA PHIÊN BẢN THẺ, 03/11/2026]** Người dùng xác nhận nguyên văn: “GDD — Độ hiếm của thẻ Hồi máu và Nhận tiền: D. Khác / Chưa quyết định. Ghi chú: bậc hiếm hay thường thì phụ thuộc vào thông số chứ không phải thẻ, ví dụ thẻ hồi máu nhưng chỉ hồi 20 máu thì thường còn thẻ hồi 50% máu và tăng 20% máu tối đa thì hiếm. tương tự các thẻ khác cũng thế”.

- **[ĐÃ CHỐT — QUY TẮC THAY THẾ]** Độ hiếm của **phiên bản thẻ cụ thể** dựa trên mức độ mạnh của **bộ thông số, hiệu ứng hoặc cơ chế** mà phiên bản đó đem lại; **không khóa cứng mỗi tên/loại thẻ vào một bậc duy nhất**. Cùng một loại thẻ, ví dụ “Hồi máu”, có thể có nhiều phiên bản cùng tên/chủ đề tại **nhiều bậc độ hiếm khác nhau**, với giá trị hoặc thành phần tác dụng khác nhau. Nguyên tắc áp dụng **cho mọi loại thẻ**, không chỉ Hồi máu và Nhận tiền.
- **[VÍ DỤ TỪ NGƯỜI DÙNG — CHƯA CHỐT CHỈ SỐ THÀNH DANH MỤC CHÍNH THỨC]** Phiên bản Hồi máu **Thường** có thể chỉ hồi 20 HP; phiên bản Hồi máu **Hiếm** có thể hồi 50% HP đồng thời tăng 20% MaxHP. Đây là ví dụ diễn giải quan hệ rarity với hiệu lực và tổ hợp tác dụng, **không phải quyết định mặc định về lượng HP, cách xử lý % HP, tác dụng kéo dài của +MaxHP hoặc công thức cụ thể** cho game.
- **[GHI ĐÈ LỊCH SỬ]** Quyết định cũ ngày 02/11 “mỗi loại nâng cấp chỉ thuộc một bậc cố định” và mọi diễn giải trong các mục tiếp theo ràng buộc bậc **theo loại thay vì phiên bản** **không còn hiệu lực**. Chỉ giữ định hướng **phiên bản có độ hiếm cao hơn được thiết kế mạnh/giá trị hơn**, có thể tăng chỉ số, thêm hiệu ứng hay phối hợp; không bắt buộc tăng theo một hệ số cố định.
- **[GIỮ NGUYÊN]** Bốn bậc **Thường 60% / Hiếm 25% / Sử thi 12% / Huyền thoại 3%**, mỗi vị trí rút bậc độc lập; reroll rút mới cả bậc và lựa chọn thẻ; khi bậc không còn ứng viên thì chuẩn hóa trọng số qua các bậc còn ứng viên. Trong một bộ thẻ không hiển thị trùng **loại thẻ**, kể cả hai phiên bản có rarity khác nhau của cùng loại; reroll không thay bằng cùng loại với thẻ bị thay hay các thẻ đang hiển thị. Các thẻ thưởng Hồi máu và Nhận tiền tiếp tục nằm **chung pool** và có thể tái xuất hiện qua nhiều lượt không giới hạn. Các loại nâng cấp trước đây vô hạn đã được giới hạn Max Level 50; không áp giới hạn mềm.
- **[CẦN LÀM RÕ ĐỂ TRIỂN KHAI]** Khi đã sở hữu một loại nâng cấp và lần sau rút được **phiên bản khác bậc**, tác dụng mới cộng vào nâng cấp đang có như thế nào (tăng chung level và nhận bonus theo phiên bản chọn, tách riêng theo bậc, hoặc quy tắc khác)? Cách chọn ngẫu nhiên giữa **nhiều phiên bản cùng loại trong một bậc** trong khi giữ quy tắc chọn đều giữa các loại hợp lệ cũng chưa được chốt; không tự nhân trọng số của loại có nhiều phiên bản. Thẻ hồi máu/tiền thưởng một lần không bị coi là nâng cấp tích lũy chỉ vì có nhiều rarity.
- **[TRẠNG THÁI]** GDD mới được quyết định ở mức nguyên tắc. Chưa tạo dữ liệu thẻ thực tế, mã Unity hay kiểm thử; không sửa `main`.

#### Câu GDD Q255 — Tăng cấp khi chọn phiên bản khác độ hiếm của cùng loại nâng cấp

**[ĐÍNH CHÍNH — MỖI LẦN CHỌN ÁP DỤNG ĐỘC LẬP HIỆU LỰC PHIÊN BẢN THẺ, 03/11/2026]** Người dùng phản đối suy diễn rằng thẻ mới phụ thuộc vào rarity/cấp của thẻ từng chọn: “GDD — Tăng cấp khi chọn phiên bản khác độ hiếm của cùng loại nâng cấp: D. Khác / Chưa quyết định. Ghi chú: sao lại nghĩ như vậy sai rồi. khi chọn 1 nâng cấp bất kể nó là bậc gì thì cộng chỉ số vô rồi lần sau cũng vậy chứ sao liên quan gì nhau mà lần trước với lần sau?”

- **[ĐÃ CHỐT]** Mỗi lần Player chọn thẻ, áp dụng ngay **đúng chỉ số, hiệu ứng hoặc phần thưởng ghi trên phiên bản thẻ được chọn ở lượt đó**. Lần chọn tiếp theo tiếp tục áp dụng **riêng hiệu lực của phiên bản mới**, bất kể phiên bản trước mang bậc độ hiếm nào. Không có cơ chế nâng bậc thẻ cũ, thay đổi/nhân lại toàn bộ bonus đã nhận, hoặc cần so sánh phiên bản trước với phiên bản sau. Bậc độ hiếm phản ánh sức mạnh **của lần chọn hiện tại**, không là trạng thái tiến hóa rarity liên kết các lượt.
- **[MINH HỌA, KHÔNG CHỐT TRỊ SỐ]** Giả sử cùng nhóm tăng sát thương: lần trước chọn phiên bản +10%, lần sau chọn phiên bản +25%; kết quả hai khoản bonus là **+10% và +25% = +35% trên cùng chỉ số nền** (theo luật cộng tuyến tính đã chốt), không phải thay +10% bằng +25%, không nhân chúng và không tự tăng thêm cấp sức mạnh cho thẻ cũ. Đảo thứ tự lựa chọn không đổi tổng bonus. Tác dụng tức thời như hồi HP hoặc nhận tiền thì thực hiện mỗi lần nhận, không cộng thành buff sức mạnh thường trực nếu thẻ không ghi vậy.
- **[GHI ĐÈ CÁCH HIỂU CŨ]** Bỏ phần câu hỏi/mô hình trước “các phiên bản khác độ hiếm của cùng một nâng cấp dùng chung level và nâng cấp cũ theo rarity”, “mỗi rarity có level riêng”, “rarity mới thay hiệu lực các cấp trước”: đây là **các suy diễn sai**, chưa từng được duyệt và không dùng làm đặc tả gameplay. Các mô tả cũ “chọn lại cùng loại thì tăng cấp” không được dùng để làm biến đổi **hiệu lực đã nhận ở những lượt trước**.
- **[GIỮ NGUYÊN]** Rarity theo bộ thông số/hiệu ứng của **phiên bản thẻ**, không cố định theo loại; bốn bậc 60/25/12/3. Ba vị trí tránh trùng loại; reroll tránh loại vừa thay và thẻ còn hiện. Các thẻ Hồi máu/Nhận tiền ở chung pool và tái xuất hiện không giới hạn. Các thẻ nâng cấp trước đây được thiết kế vô hạn nay bị giới hạn **Max Level=50**, nhưng giới hạn này không tự tạo phụ thuộc giữa hiệu lực từng lần chọn. Thẻ hiệu ứng/tác dụng được ghi thế nào thì áp dụng thế đó.
- **[CẦN CHỐT RIÊNG]** Max Level 50 đếm theo **số lần chọn cùng loại/nhóm** hay theo cách khác khi một loại có nhiều phiên bản rarity? Chưa tự gán quy tắc đếm. Tỷ lệ %/cơ chế riêng của từng phiên bản thẻ, tác dụng lâu dài hay tức thời và thứ tự tính với các nguồn ngoài thẻ cũng chưa có dữ liệu cuối.
- **[TRẠNG THÁI]** GDD chỉ ghi nhận quy tắc gameplay; chưa sửa code/test Unity hoặc nhánh `main`.

#### Câu GDD Q256 — Giới hạn tổng lượt chọn thẻ nâng cấp

**[QUYẾT ĐỊNH MỚI NHẤT — GIỚI HẠN TỔNG LƯỢT CHỌN THƯỜNG, KHÔNG GIỚI HẠN LV50 THEO THẺ, 03/11/2026]** Người dùng chọn C, nhưng ghi chú chỉ rõ phương án thay thế: “cho tôi thông số có thể chỉnh trong inspector để thử tìm ra cách phù hợp giới hạn đổi lại nhận tối đa 50 lần chọn thẻ không phân biệt thẻ mà đếm theo level và thẻ nhặt được sau 50 lần này chỉ ra các thẻ mà tôi setup là vô hạn”. **Ghi chú là quyết định có nội dung cụ thể, không được hiểu thành không giới hạn tổng lượt chọn.**

- **[ĐÃ CHỐT — THAY THẾ GIỚI HẠN LV50 TỪNG THẺ]** HỦY quy tắc “tất cả loại thẻ trước đây vô hạn thành Max Level 50”. Thay bằng một **ngưỡng tổng số lần Player đã hoàn tất chọn thẻ**, mặc định **50 lần** và **cấu hình chỉnh được trong Unity Inspector** để thử nghiệm cân bằng. Đây là **ngưỡng chuyển pool thẻ**, không phải giới hạn cấp Player, không phải số lần riêng của một loại thẻ, và cũng không cấm Player nhận lựa chọn mới sau ngưỡng.
- **[ĐÃ CHỐT — CỘNG CẢ HAI NGUỒN]** Mỗi lần Player thực sự **chọn 1 thẻ và hoàn tất một lượt lựa chọn** thì tăng bộ đếm chung **+1**, không phân biệt loại, bậc độ hiếm, thẻ Hồi máu/Nhận tiền, hay nguồn cấp lượt là **lên level** hoặc **nhặt vật phẩm thẻ hiếm trong World**. Chỉ lên level để nhận lượt chờ, chỉ nhặt vật phẩm để cộng lượt chờ, mở/đóng UI hoặc reroll **không làm tăng bộ đếm** cho tới khi Player chọn thẻ. Một lần chọn chỉ tính 1.
- **[ĐÃ CHỐT — SAU NGƯỠNG]** Trong **50 lần chọn đã hoàn tất đầu tiên** (hoặc ngưỡng Inspector đang cấu hình), pool hoạt động theo luật hợp lệ thông thường. **Từ lần chọn thứ 51 trở đi**, chỉ roll/hiển thị các **thẻ được người phát triển chủ động cấu hình là vô hạn**; các thẻ khác bị loại khỏi pool, ngay cả khi chưa đạt Max Level riêng. Các thẻ đánh dấu vô hạn tiếp tục có thể được chọn lặp lại, mỗi lần cộng **đúng thông số/hiệu ứng của phiên bản được chọn**, không giảm hiệu quả và không liên kết rarity của các lượt trước.
- **[CẤU HÌNH INSPECTOR CẦN CÓ — CHƯA CODE]** (1) **NormalSelectionLimit** — số nguyên mặc định **50**, Tooltip tiếng Việt giải thích đây là tổng **lượt chọn đã hoàn tất** tính cả nguồn level và World, sau ngưỡng chỉ roll thẻ vô hạn; cần kiểm tra giá trị hợp lệ. (2) Cờ cấu hình **IsUnlimited** trên dữ liệu từng thẻ/phiên bản thẻ — đánh dấu loại nào **vẫn có thể xuất hiện và được chọn vô hạn** sau ngưỡng; Tooltip tiếng Việt chỉ rõ không bị giới hạn 50 lần theo loại. Tên trường chỉ là đặc tả gợi ý cho triển khai, không phải bằng chứng script đã có. Các loại khác có thể vẫn có Max Level riêng theo thiết kế; **Max Level=50 tự động trên từng thẻ không còn áp dụng**.
- **[GIỮ NGUYÊN]** Hồi máu và Nhận tiền cùng pool thông thường, có thể tái xuất hiện vô hạn; khi cấu hình chúng là thẻ vô hạn sẽ đủ điều kiện sau ngưỡng. Rarity phụ thuộc phiên bản thông số; trọng số Thường/Hiếm/Sử thi/Huyền thoại vẫn **60/25/12/3**, chống trùng loại giữa các ô, reroll đổi bậc và loại theo quy tắc hợp lệ, UI mở thủ công và World không Pause. Mỗi lần chọn thẻ áp hiệu lực của chính phiên bản ấy, các bonus % cộng tuyến tính trên chỉ số nền.
- **[CHƯA CHỐT]** Cờ vô hạn cấu hình theo **loại thẻ** hay từng **phiên bản rarity** nếu cần phân biệt ở Inspector; khi danh sách vô hạn có dưới 3 ứng viên thì UI/reroll xử lý theo quy tắc không trùng và số ứng viên thực có, nhưng chi tiết nút reroll chưa chốt. Trường hợp người phát triển không đánh dấu thẻ nào vô hạn cần kiểm tra cấu hình, không tự sinh thẻ hoặc tự mở chế độ thưởng riêng.
- **[TRẠNG THÁI]** Đây là yêu cầu thiết kế/cấu hình Inspector, **chưa viết code, tạo trường Inspector, compile hoặc test Unity**; giữ nguyên nhánh main.

#### Câu GDD Q257 — Phạm vi cấu hình thẻ vô hạn trong Inspector

**[ĐÃ CHỐT — A: THẺ VÔ HẠN CẤU HÌNH THEO LOẠI, ÁP DỤNG MỌI PHIÊN BẢN ĐỘ HIẾM, 03/11/2026]** Người dùng xác nhận nguyên văn: “GDD — Phạm vi cấu hình thẻ vô hạn trong Inspector: A. Theo loại thẻ; mọi phiên bản độ hiếm của loại đó đều vô hạn”.

- **[ĐÃ CHỐT — PHẠM VI CẤU HÌNH]** Cờ Inspector **IsUnlimited** thuộc dữ liệu **LOẠI/nhóm thẻ**, không gán độc lập theo từng phiên bản hoặc bậc rarity. Khi một loại được đặt IsUnlimited = true, **mọi phiên bản độ hiếm của loại đó** đều được phép xuất hiện, được chọn lặp lại không giới hạn và tiếp tục thuộc pool sau ngưỡng chọn thẻ. Không thiết kế cơ chế phiên bản override cờ này. Loại không được bật cờ bị loại khỏi pool sau ngưỡng, bất kể có phiên bản rarity nào.
- **[THỐNG NHẤT VỚI NGƯỠNG TOÀN CỤC]** NormalSelectionLimit mặc định **50**, chỉnh được Inspector. **50 lần chọn thẻ đã hoàn tất đầu tiên** (bao gồm lượt có nguồn từ level hoặc thẻ nhặt trong World) tuân theo pool thường; **từ lần chọn 51 trở đi** chỉ xét các loại được bật IsUnlimited. Mỗi lần chọn hợp lệ +1 bộ đếm chung; nhận lượt chờ và reroll không tính lượt chọn. **Không áp Max Level 50 riêng cho từng loại thẻ.**
- **[RARITY VÀ CHỐNG TRÙNG]** Mỗi phiên bản cùng loại có thể có chỉ số/hiệu ứng và bậc độ hiếm khác nhau; khi chọn, áp ngay hiệu lực của phiên bản đang được chọn, không làm thay đổi bonus của lần trước. Cờ vô hạn chỉ kiểm soát tính đủ điều kiện của **loại**, không ép tất cả các phiên bản về cùng rarity. Giữ bốn bậc với trọng số 60% / 25% / 12% / 3%, chuẩn hóa nếu một bậc không có ứng viên, chọn đều giữa những loại hợp lệ cùng bậc và không hiển thị hai phiên bản của cùng loại trong một bộ ba; reroll vẫn tránh loại cũ/loại đang hiển thị.
- **[THẺ HỒI MÁU VÀ NHẬN TIỀN]** Cả hai vẫn là loại thẻ thông thường trong chung pool, được thiết kế có thể xuất hiện lặp lại không giới hạn và nhận thưởng mỗi lượt. Theo cấu hình đã chốt, khi muốn chúng tiếp tục xuất hiện sau ngưỡng phải đánh dấu **IsUnlimited = true cho từng loại** (mọi phiên bản rarity cùng được kế thừa). Không tự tạo hệ thống tiền tệ/công thức HP chưa chốt.
- **[TRÁNH CẤU HÌNH MÂU THUẪN]** Nếu một loại đã được thiết kế với Max Level hữu hạn (ví dụ chỉ được nhận một lần), cờ IsUnlimited = true có thể xung đột với giới hạn đó. Cần kiểm tra và thiết kế dữ liệu nhất quán trước khi chạy; không tự ấn định ưu tiên khi cấu hình đồng thời hai luật đối nghịch. Không tự giả định có đủ 3 loại khác nhau/ứng viên reroll trong pool vô hạn; các quy tắc UI khi pool ít loại vẫn cần tuân theo số loại hợp lệ thực tế.
- **[TRẠNG THÁI]** Đây là quyết định thiết kế cho cấu hình Inspector; chưa chỉnh code/prefab, chưa compile/test Unity; không thay nhánh main.

#### Câu GDD Q258 — Xử lý xung đột IsUnlimited và Max Level

**[ĐÃ CHỐT — CHẾ ĐỘ GIỚI HẠN THẺ LOẠI TRỪ NHAU TRONG INSPECTOR, 03/11/2026]** Người dùng đính chính: “GDD — Xử lý xung đột IsUnlimited và Max Level: D. Khác / Chưa quyết định. Ghi chú: sau lại có chuyện này xảy ra? chỉ có 1 được chọn thoi”. Đây là **quy tắc thiết kế UI dữ liệu**, không phải yêu cầu chọn ưu tiên khi một lỗi cấu hình xảy ra: **ngay từ đầu mỗi loại thẻ chỉ được chọn MỘT trong hai cách giới hạn**.

- **[ĐÃ CHỐT — HAI CHẾ ĐỘ LOẠI TRỪ NHAU]** Mỗi **loại thẻ** có đúng **một chế độ** được chọn trong Inspector: **(1) Vô hạn (Unlimited)** — loại có thể được nhận lặp lại không giới hạn và là ứng viên sau ngưỡng tổng lượt chọn; **HOẶC (2) Có giới hạn (Limited)** — hiện một tham số **Max Level** hữu hạn phù hợp với loại, đạt giới hạn thì bị lọc khỏi lượt chọn và reroll; loại Limited cũng không còn là ứng viên sau ngưỡng tổng lượt chọn. Không có trạng thái “vừa Unlimited vừa Max Level hữu hạn”, không có quy tắc so thứ tự ưu tiên hai cờ.
- **[CÁCH THỂ HIỆN INSPECTOR]** Đặc tả cấu hình **một trường lựa chọn duy nhất** (ví dụ enum “Chế độ giới hạn: Vô hạn / Có giới hạn”). Khi chọn **Có giới hạn**, chỉ lúc đó mới hiện trường **Max Level** để chỉnh; khi chọn **Vô hạn**, trường Max Level không áp dụng và nên được ẩn hoặc khóa trong Inspector. Việc này thay cho cách diễn giải cũ rằng người dùng phải bật cờ IsUnlimited cùng lúc nhập Max Level. Các tên trường/kiểu enum là gợi ý triển khai, chưa có code; tất cả Tooltip/help phải tiếng Việt đúng nội dung.
- **[PHẠM VI]** Chế độ giới hạn chọn **theo loại thẻ**, mọi phiên bản rarity cùng loại kế thừa nguyên chế độ; mỗi phiên bản vẫn có chỉ số, hiệu ứng và độ hiếm riêng. Bật Vô hạn cho loại không phải tăng độ hiếm hoặc thay đổi sức mạnh của những phiên bản đã nhận trước.
- **[NGƯỠNG TỔNG LƯỢT CHỌN VẪN ĐỘC LẬP]** Ngưỡng lựa chọn toàn cục chỉnh Inspector, mặc định 50 lần chọn đã hoàn tất từ cả lên level và thẻ nhặt World, **không phải Max Level của thẻ**. Từ lượt chọn thứ 51 chỉ các loại chọn chế độ Vô hạn được đưa vào pool. Người chơi vẫn được tiếp tục chọn sau ngưỡng. Các loại Limited đạt Max Level bị lọc từ trước nếu đã tới giới hạn.
- **[GIỮ NGUYÊN]** Hồi máu và Nhận tiền là hai loại thẻ cùng pool và được thiết kế có thể xuất hiện lặp lại; cấu hình Vô hạn cho các loại muốn tiếp tục sau ngưỡng. Rarity 60/25/12/3 theo phiên bản thông số; không trùng loại trong một bộ thẻ; reroll dựa vào ứng viên hợp lệ; mỗi lần chọn áp hiệu lực của riêng phiên bản ấy; không dùng diminishing returns.
- **[THAY THẾ CẢNH BÁO XUNG ĐỘT]** Những dòng GDD/Context trước đặt câu hỏi “nếu IsUnlimited và Max Level hữu hạn cùng bật thì ưu tiên cái nào?” nay **không còn là trường hợp cấu hình hợp lệ**, và không cần hỏi lại. Thiết kế dữ liệu/Inspector phải ngăn trạng thái đó ngay từ đầu. Chưa triển khai mã Unity, chưa compile/test; không đổi nhánh main.

#### Câu GDD Q259 — Reroll khi không còn thẻ thay thế hợp lệ

**[ĐÃ CHỐT — A: ẨN NÚT REROLL KHI KHÔNG CÓ ỨNG VIÊN THAY THẾ HỢP LỆ, 03/11/2026]** Người dùng chọn: “GDD — Reroll khi không còn thẻ thay thế hợp lệ: A. Ẩn nút reroll nếu không có ứng viên thay thế hợp lệ”.

- **[ĐÃ CHỐT — THEO TỪNG VỊ TRÍ]** Nếu tại một vị trí thẻ đang hiển thị, hệ thống không thể tìm được **bất kỳ loại thẻ thay thế hợp lệ nào** theo các điều kiện lọc hiện hành thì **ẩn nút reroll của chính vị trí đó**. Không hiển thị nút bị khóa và cũng không cho nhấn thử để báo lỗi. Kiểm tra ứng viên từ **pool thực tế đang được phép** tại thời điểm đó, bao gồm ngưỡng lựa chọn tổng, chế độ giới hạn theo loại thẻ, Max Level nếu thuộc nhóm hữu hạn, rarity có ứng viên và quy tắc không trùng.
- **[CHỐNG TRÙNG]** Ứng viên reroll phải **khác loại thẻ đang bị thay** và **khác mọi loại thẻ còn đang hiển thị trong lượt lựa chọn**, kể cả khi một loại có nhiều phiên bản độ hiếm. Các thẻ Hồi máu/Nhận tiền là loại thẻ thông thường trong cùng pool; có phiên bản độ hiếm khác của cùng loại không tự tạo ra một ứng viên thay thế hợp lệ.
- **[KHÔNG TRỪ QUYỀN REROLL]** Khi nút bị ẩn vì không có ứng viên, không thực hiện reroll và **không tiêu hao lượt reroll riêng** của thẻ; trạng thái thẻ hiện tại và số lượt chọn nâng cấp đang chờ giữ nguyên. Nếu danh sách ứng viên hợp lệ thay đổi, nút được xét lại theo điều kiện mới; không tự tạo thêm thẻ hay bỏ chống trùng để buộc xuất hiện kết quả.
- **[PHẠM VI VÀ NGOẠI LỆ]** Nếu ở một vị trí khác vẫn có ứng viên thay thế hợp lệ, nút của vị trí đó vẫn có thể xuất hiện nếu chưa sử dụng quyền reroll; không ẩn hàng loạt chỉ vì một vị trí không có ứng viên. Khi pool chỉ còn đúng 2 hoặc 3 loại thẻ và tất cả đang hiển thị thì không còn loại mới để reroll, nên các nút tương ứng bị ẩn. Trường hợp chỉ còn 2 loại, số thẻ hiển thị vẫn theo pool thực tế; không sinh một loại thứ ba giả.
- **[GIỮ NGUYÊN]** Mỗi vị trí một quyền reroll trong mỗi lượt; reroll thành công rút lại cả bậc và phiên bản/loại theo trọng số 60/25/12/3, chuẩn hóa nếu bậc không có ứng viên, chọn đều giữa loại hợp lệ trong bậc; đóng/mở UI, chết/hồi sinh giữ bộ thẻ và trạng thái reroll; World không Pause. Ngưỡng tổng lượt chọn mặc định 50 (chỉnh Inspector), từ lựa chọn thứ 51 chỉ loại cấu hình Vô hạn xuất hiện; cờ Vô hạn áp theo loại cho mọi phiên bản rarity.
- **[TRẠNG THÁI]** Quy tắc UI đã chốt trong GDD; chưa lập trình, biên dịch hoặc kiểm thử Unity và không chỉnh nhánh main.


#### Câu GDD Q260 — Điều khiển Player khi mở UI nâng cấp

**[ĐÃ CHỐT — D + GHI CHÚ: PAUSE BẢNG CHỌN NÂNG CẤP PHỤ THUỘC CHẾ ĐỘ CHƠI, 03/11/2026]** Người dùng xác nhận: “GDD — Điều khiển Player khi mở UI nâng cấp: D. Khác / Chưa quyết định. Ghi chú: khi chơi online multiplay thì không pause player có thể di chuyển, nếu có thẻ nâng cấp tự động bắn thì vẫn tự động bắn. còn khi chơi 1 mình thì khi mở thẻ sẽ pause game để quái không tấn công”. **Ghi chú là quyết định rõ ràng, không phải trạng thái chưa quyết định chỉ vì nhãn D. Đây là QUY TẮC HIỆN HÀNH có ưu tiên hơn mọi câu cũ nói World không Pause khi mở UI chọn thẻ ở mọi chế độ.**

- **[ĐÃ CHỐT — SINGLE-PLAYER V1]** Khi Player **chủ động mở bảng chọn thẻ nâng cấp** ở chế độ chơi một mình, **game/World tạm dừng**, trong đó Zimbo không tiếp tục tấn công Player khi bảng đang mở. UI thẻ vẫn cho phép xem, reroll hợp lệ và chọn một thẻ; không buộc mở bảng ngay lúc lên level hay nhặt thẻ trong World. Khi Player đóng bảng hoặc kết thúc lựa chọn, trạng thái Pause do bảng nâng cấp phải được giải phóng theo luồng đóng UI thích hợp; không coi đây là reset World hay làm mất thẻ/lượt chờ. **[ĐÃ CHỐT BỔ SUNG 03/11/2026]** Pause áp dụng cho **toàn bộ thời gian gameplay**, bao gồm đồng hồ World, hành vi Zimbo, đạn đang bay, tiến độ Crafting và các hệ gameplay phụ thuộc thời gian; **UI chọn thẻ vẫn tương tác được**. Chi tiết kỹ thuật điều phối Pause và hành vi âm thanh giao diện chưa chốt.
- **[ĐÃ CHỐT — MULTIPLAYER ONLINE SAU V1]** Khi Player mở bảng chọn thẻ trong một World online có nhiều người chơi, **không Pause World** và **Player vẫn có thể di chuyển**. Nếu Player đã có thẻ/cơ chế nâng cấp cho phép **tự động bắn**, hoạt động tự động bắn **tiếp tục trong khi bảng chọn thẻ mở**. Không suy ra mọi vũ khí đều tự bắn, không tự chuyển bắn thủ công thành tự động bắn và không quyết định thay cho người dùng cách xử lý chuột/phím bắn thủ công khi tương tác UI. World và các người chơi khác không bị Pause bởi một bảng nâng cấp cá nhân.
- **[PHẠM VI ĐÍNH CHÍNH]** Quy tắc Pause theo chế độ áp dụng **cho UI CHỌN THẺ NÂNG CẤP**. Các UI gameplay khác (Inventory, Crafting, Build UI) vẫn theo quyết định cũ không tự Pause nếu chưa được người dùng sửa riêng. Quy tắc “mọi UI gameplay, kể cả bảng nâng cấp, không Pause” ngày 02/11/2026 là **lịch sử đã bị thay thế ở phần bảng nâng cấp chơi đơn**, không được dùng ghi đè quyết định mới.
- **[KHÔNG ĐỔI]** Game V1 chỉ chơi đơn (§110), multiplayer online là phạm vi sau V1. Lên level hoặc nhặt vật phẩm thẻ trong World chỉ cấp lượt chờ, không tự bật UI; HUD icon/Level là điểm mở thủ công. Bộ ba thẻ, giới hạn theo loại, ngưỡng tổng lượt chọn 50 chỉnh Inspector, rarity, reroll, trạng thái Save/Load/chết/hồi sinh vẫn theo các quyết định mới nhất. Không suy ra V1 đã triển khai Pause hay tự bắn.
- **[ĐÃ CHỐT BỔ SUNG — XEM QUYẾT ĐỊNH NGÀY 03/11/2026 Ở CUỐI GDD]** Trong Multiplayer, khi bảng chọn thẻ đang mở thì **khóa bắn thủ công**, còn **tự động bắn từ nâng cấp vẫn hoạt động**. Không còn xem hành vi bắn thủ công khi mở bảng là câu hỏi chưa chốt. **[ĐÃ CHỐT BỔ SUNG 03/11/2026]** Không còn khoảng trống về thời gian World, hành vi Zimbo, đạn, tiến độ Crafting khi Pause bảng thẻ chơi đơn: đều dừng; UI tiếp tục hoạt động. Chỉ còn chi tiết kỹ thuật và âm thanh/hiệu ứng không ảnh hưởng gameplay.
- **[TRẠNG THÁI]** Đây là thay đổi thiết kế GDD, **chưa code/compile/test Unity**, không sửa gameplay/asset/nhánh `main`.


#### Câu GDD Q261 — Bắn thủ công khi mở UI nâng cấp trong Multiplayer

**[ĐÃ CHỐT — A: KHÓA BẮN THỦ CÔNG KHI BẢNG CHỌN THẺ MỞ TRONG MULTIPLAYER; TỰ ĐỘNG BẮN VẪN CHẠY, 03/11/2026]** Người dùng chọn nguyên văn: “GDD — Bắn thủ công khi mở UI nâng cấp trong Multiplayer: A. Khóa bắn thủ công khi bảng mở; tự động bắn vẫn hoạt động.”

- **[MULTIPLAYER ONLINE — SAU V1]** Khi Player **mở bảng chọn 3 thẻ nâng cấp**, **bắn thủ công bị khóa** (không xử lý thao tác dùng vũ khí bắn tay khi đang tương tác bảng). Việc nhấn chuột chọn thẻ hay nhấn nút reroll không được gây bắn thủ công. **Tự động bắn từ thẻ/nâng cấp Player đã sở hữu vẫn hoạt động bình thường** trong thời gian mở bảng; không tự tắt auto-attack vì khóa manual attack.
- **[KHÔNG PAUSE VÀ VẪN DI CHUYỂN]** World multiplayer **tiếp tục hoạt động**, Player được **di chuyển** khi mở bảng. Bảng của một người không khiến Zimbo hoặc những người chơi khác dừng; không thêm miễn nhiễm khi mở UI. Không mặc định Player có auto-fire nếu chưa sở hữu thẻ tương ứng, không chuyển toàn bộ vũ khí bắn tay sang tự động.
- **[SINGLE-PLAYER V1 KHÔNG THAY ĐỔI]** Khi chủ động mở bảng nâng cấp ở chơi đơn, game **Pause để Zimbo không tấn công**; đây là cơ chế dành cho V1. UI vẫn cho phép chọn thẻ và reroll; đóng UI hoặc tự đóng khi hết lượt thì kết thúc Pause do bảng gây ra. **[ĐÃ CHỐT BỔ SUNG 03/11/2026]** Toàn bộ thời gian gameplay chơi đơn dừng khi bảng nâng cấp mở, đặc biệt World Time, Zimbo, đạn đang bay và Crafting; UI chọn thẻ vẫn thao tác được. Xem quyết định mới nhất ở cuối GDD.
- **[GIỮ QUY TẮC CŨ]** Bảng chỉ mở thủ công bằng icon/phần Level khi có lượt chờ. Đóng/mở không mất bộ thẻ và trạng thái reroll; nếu còn lượt sau khi chọn 1 thẻ, UI tự chuyển bộ ba thẻ tiếp; nếu hết lượt, UI tự đóng. Giữ ngưỡng tổng 50 lựa chọn chỉnh Inspector, chế độ giới hạn từng loại, rarity, chống trùng và reroll như GDD đã duyệt. Các UI Inventory/Crafting/Build không thuộc thay đổi này.
- **[RANH GIỚI]** Quyết định này **chỉ liên quan bắn thủ công khi mở UI chọn thẻ trong Multiplayer**, không chốt bắn tay ở các menu khác hoặc hành vi phím tấn công không phải bắn nếu có. Không tự thêm cơ chế tự bắn vào Game V1; multiplayer vẫn là giai đoạn sau V1 (§110).
- **[TRẠNG THÁI]** Quyết định GDD đã duyệt, **chưa lập trình, biên dịch hoặc kiểm thử Unity**. Chỉ đồng bộ tài liệu trên nhánh `ai-context`, không thay code/asset/nhánh `main`.


#### Câu GDD Q262 — Phạm vi Pause khi mở UI nâng cấp trong Single-player

**[ĐÃ CHỐT — A: PAUSE TOÀN BỘ THỜI GIAN GAMEPLAY KHI MỞ UI NÂNG CẤP SINGLE-PLAYER, 03/11/2026]** Người dùng xác nhận nguyên văn: “GDD — Phạm vi Pause khi mở UI nâng cấp trong Single-player: A. Dừng toàn bộ thời gian gameplay: đồng hồ World, Zimbo, đạn đang bay và tiến độ Crafting; UI chọn thẻ vẫn hoạt động.”

- **[PHẠM VI ÁP DỤNG — SINGLE-PLAYER V1]** Khi Player **chủ động mở bảng chọn thẻ nâng cấp**, **toàn bộ thời gian gameplay tạm dừng**. Bao gồm **(1) đồng hồ World/ngày đêm; (2) hành vi, di chuyển và tấn công của Zimbo; (3) vị trí/chuyển động và tiến trình gameplay của đạn đang bay; (4) bộ đếm và tiến độ Crafting đang chế tạo**, cùng các hệ gameplay phụ thuộc thời gian. Không coi đây là miễn sát thương riêng cho Player trong khi thời gian World vẫn chạy: chính hoạt động gameplay dừng. Không hủy đạn, hủy Crafting, xóa kẻ địch hay reset tiến độ chỉ vì Pause.
- **[UI VẪN HOẠT ĐỘNG]** Trong lúc World dừng, UI bảng chọn thẻ **vẫn cho xem thông tin, chọn một thẻ, reroll theo luật hợp lệ và chủ động đóng bảng**. Pause gameplay không được khóa tương tác UI. Khi bảng vẫn đang mở và tự chuyển sang bộ ba thẻ lượt tiếp theo (vì còn lượt chờ) thì **tiếp tục Pause**. Khi bảng được đóng (chủ động hoặc tự đóng sau khi hết lượt) thì kết thúc Pause **do bảng nâng cấp tạo ra**, không làm mất lượt chờ, bộ thẻ hoặc quyền reroll. Không tự biến mở UI thành thao tác Save/Load.
- **[ĐỒNG BỘ VỚI QUY TẮC CŨ]** Khi vừa lên level hoặc nhặt thẻ trong World chỉ cộng lượt chờ và hiện icon HUD, **không tự mở UI** và **không tự Pause World**. Chỉ khi Player chọn mở bảng trong Single-player mới kích hoạt Pause. Quy tắc Crafting **tiếp tục khi Chunk unload nhưng World đang chạy (§144)** vẫn có hiệu lực; khi **toàn bộ World tạm dừng do bảng thẻ**, tiến độ Crafting **cũng dừng** và tiếp tục sau khi gameplay tiếp tục; không thay đổi quyền Crafting tiếp tục qua unload hay Pause khi rời World theo §145.
- **[MULTIPLAYER SAU V1 KHÔNG ĐỔI]** World online không Pause vì một người mở UI nâng cấp; Player vẫn di chuyển, bắn thủ công bị khóa khi UI mở, tự động bắn từ nâng cấp đã có vẫn hoạt động; những người chơi khác và Zimbo tiếp tục vận hành theo thời gian World.
- **[CHƯA CHỐT CHI TIẾT KỸ THUẬT]** Cách điều phối Pause (ví dụ quản lý timescale hay state), thời điểm đồng bộ animation/SFX chỉ mang tính giao diện và cách xử lý âm thanh nhạc nền khi Pause. Không biến những chi tiết chưa chốt này thành lựa chọn đã xác nhận. Game V1 vẫn chơi đơn (§110).
- **[TRẠNG THÁI]** Đã chốt **thiết kế GDD**, **chưa lập trình, compile hoặc test Unity**; không chỉnh code/asset/nhánh `main`.


#### Câu GDD Q263 — Công dụng của tiền trong game V1

**[ĐÃ CHỐT — 03/11/2026: TIỀN DÙNG CHO REROLL MUA THÊM VÀ HỒI SINH CÓ THỜI HẠN]** Người dùng xác nhận: “GDD — Công dụng của tiền trong game V1: D. Khác / Kết hợp nhiều công dụng / Chưa quyết định. Ghi chú: dùng để roll lại thêm 1 lần duy nhất nữa khi đã reroll hết lượt rồi với tiền và khi chết có 5s đếm ngược để có thể dùng tiền để hồi sinh với 50% máu và tiếp tục chơi”. **Ghi chú là quyết định chính thức; nhãn D không có nghĩa hai công dụng này chưa chốt.**

- **[REROLL BẰNG TIỀN]** Sau khi người chơi đã dùng hết các quyền reroll miễn phí theo luật hiện tại, có thể **tiêu tiền để được thêm đúng một lần reroll**. Không cho phép mua lặp vô hạn. Reroll mua bằng tiền vẫn chịu quy tắc thẻ hợp lệ, chống trùng loại, trọng số độ hiếm và ẩn nút khi không còn ứng viên thay thế. **Đã chốt bổ sung 03/11/2026:** một lượt mua thêm theo **từng vị trí** khi vị trí đó đã dùng lượt miễn phí (xem quyết định mới nhất cuối GDD); giá tiền và cách hiển thị nút chưa chốt.
- **[HỒI SINH BẰNG TIỀN]** Khi Player chết, có **cửa sổ đếm ngược 5 giây** cho phép **dùng tiền để hồi sinh với 50% MaxHP và tiếp tục chơi**. **[ĐÃ CHỐT BỔ SUNG 03/11/2026]** Nếu hồi sinh trả tiền thành công trong cửa sổ 5 giây thì **hồi sinh ngay tại vị trí chết, giữ nguyên đồ và vũ khí đang mang**; xem mục quyết định mới ở cuối GDD. **[CHƯA CHỐT]** Giá tiền, cách chạy đồng hồ 5 giây khi gameplay Pause, giao diện xác nhận, và cách xử lý khi hết cửa sổ; không tự đặt. Quy tắc §178 giữ World/công trình và §179 giữ Level/XP vẫn giữ nguyên trừ khi có chỉ đạo sửa cụ thể.
- **[LIÊN KẾT THẺ NHẬN TIỀN]** Loại thẻ Nhận tiền vẫn cùng pool thẻ nâng cấp với các loại khác, rarity theo bộ hiệu ứng phiên bản; chưa chốt số tiền của từng phiên bản, nguồn tiền khác, tổng tiền giữ sau khi chết và mức giá cho hai công dụng.
- **[TRẠNG THÁI]** GDD thiết kế, chưa có code/kiểm thử trong Unity; không sửa `main`.

#### Câu GDD Q264 — Xử lý thẻ Hồi máu khi Player đầy HP

**[ĐÃ CHỐT BỔ SUNG CÒN THIẾU TỪ LƯỢT TRƯỚC — 03/11/2026: HỒI MÁU KHI HP ĐẦY]** Thẻ Hồi máu vẫn được roll/chọn dù Player đủ HP, phần hồi HP không vượt MaxHP, các hiệu ứng khác của cùng thẻ vẫn áp dụng. Lượt chọn vẫn được tính +1 trong bộ đếm tổng. Không tự chuyển lượng hồi dư thành giáp hoặc thưởng; thứ tự hiệu ứng tăng MaxHP và hồi HP cùng thẻ chưa chốt. Không áp giới hạn hồi khoảng 50% MaxHP dành riêng cho ăn/uống lên thẻ Hồi máu.


#### Câu GDD Q265 — Vị trí và trang bị khi hồi sinh bằng tiền

**[ĐÃ CHỐT — A: HỒI SINH BẰNG TIỀN TẠI CHỖ, GIỮ NGUYÊN ĐỒ VÀ VŨ KHÍ, 03/11/2026]** Người dùng chọn: “GDD — Vị trí và trang bị khi hồi sinh bằng tiền: A. Hồi sinh ngay tại vị trí chết, giữ nguyên đồ và vũ khí đang mang.”

- Khi Player chọn **hồi sinh bằng tiền hợp lệ trong cửa sổ 5 giây**, Player **hồi sinh ngay tại vị trí chết** với **50% MaxHP** (§quyết định tiền trước đó), **giữ nguyên mọi đồ và vũ khí đang mang**; không áp dụng quy tắc làm rơi trang bị của **hồi sinh thông thường** cho lần hồi sinh trả tiền này.
- **Phân biệt hai nhánh:** Luật §177 “đồ/vũ khí rơi, hồi sinh tại điểm ngẫu nhiên xa” vẫn áp dụng cho **hồi sinh thông thường**; không xóa quy tắc cũ. Các luật giữ level/XP (§179), nâng cấp, World và công trình (§178) vẫn có hiệu lực.
- **Chưa chốt:** Mức tiền cần trả; hành vi sau khi hết 5 giây/không mua; đồng hồ 5 giây có dừng gameplay hay không; trạng thái tác động/miễn sát thương ngay khi hồi sinh. Không tự mặc định bất kỳ mục nào trong số đó. Quyết định chỉ ở mức GDD, chưa có code hoặc kiểm thử Unity; không đổi `main`.


#### Câu GDD Q266 — Pause World trong cửa sổ hồi sinh 5 giây

**[QUYẾT ĐỊNH MỚI NHẤT — 03/11/2026: PAUSE KHI CHỜ HỒI SINH BẰNG TIỀN]** Người dùng chọn A: Trong cửa sổ **5 giây** sau khi Player chết để quyết định **hồi sinh trả tiền**, **toàn bộ gameplay/World tạm dừng**. Đồng hồ ngày/đêm, Zimbo, đạn đang bay, tiến độ Crafting và thời gian gameplay khác không tiếp tục chạy khi cửa sổ đang hiển thị. Riêng **đồng hồ đếm ngược 5 giây vẫn chạy theo thời gian thực**, độc lập với thời gian gameplay đang dừng; **UI hồi sinh vẫn thao tác được**. Nếu chọn hồi sinh bằng tiền hợp lệ thì theo quyết định trước: hồi sinh tại vị trí chết, giữ đồ và vũ khí, với 50% MaxHP. Chưa chốt giá tiền, thao tác khi không chọn mua hoặc hết 5 giây và cơ chế kỹ thuật Pause. Không sửa quy tắc hồi sinh thông thường §177, không thay quyết định về multiplayer sau V1, không sửa nhánh `main`. Đây là quyết định thiết kế, chưa code/compile/test Unity.


**[ĐÍNH CHÍNH MỚI NHẤT — 03/11/2026: HẾT 5 GIÂY KHÔNG HỒI SINH TRẢ TIỀN THÌ KẾT THÚC LƯỢT CHƠI VÀ RESET TOÀN BỘ]** Người dùng đính chính nguyên văn: “payer có 5s để ấn dùng tiền còn hết thời gian thì chết và reset mọi thứ ở 1 nơi mới và mọi thứ reset”. Đây là **quyết định mới nhất, có ưu tiên hơn những quy tắc cũ cho phép tiếp tục lượt chơi với level/XP/World còn nguyên sau khi không trả tiền**.

- **[CỬA SỔ LỰA CHỌN]** Player có **5 giây thực** để nhấn dùng tiền hồi sinh. Trong thời gian này, World/gameplay Pause, UI và bộ đếm thời gian thực tiếp tục hoạt động theo quyết định đã chốt. Nếu trả tiền hợp lệ trước khi hết hạn, hồi sinh ngay tại vị trí hiện tại với **50% MaxHP, giữ trang bị/vũ khí**, tiếp tục lượt chơi cũ; không reset.
- **[HẾT HẠN KHÔNG CHỌN HỒI SINH TRẢ TIỀN]** Lượt chơi hiện tại **kết thúc**, thay vì tự hồi sinh bình thường rồi giữ tiến trình. **Reset mọi thứ để bắt đầu lại tại một nơi mới** như người dùng nói. Ở cấp định hướng gameplay, "mọi thứ" bao gồm tiến trình nhân vật (level, XP, nâng cấp, thẻ/lượt chọn, tiền, Inventory/vũ khí) và trạng thái World/công trình/crafting của lượt chơi đã kết thúc, **không được mặc định mang các tiến trình cũ sang lượt mới**. Đây là diễn giải phạm vi tổng quát của chữ "mọi thứ reset", không phải đặc tả kỹ thuật đã quyết định hết chi tiết.
- **[THAY THẾ CÁC QUY TẮC CŨ TRONG NHÁNH HẾT HẠN]** Các quy tắc §§177–179 về hồi sinh xa nhưng giữ World, công trình, level, XP, nâng cấp và đồ rơi **không còn áp dụng cho nhánh hết 5 giây không dùng tiền**; xem chúng là quyết định lịch sử trong tình huống này, không tự phục dựng tiến trình cũ. Điều này không sửa luật riêng của **hồi sinh thành công bằng tiền**. Các chi tiết Save/Load, lịch sử thống kê hoặc dữ liệu ngoài lượt chơi chưa có xác nhận bị xóa.
- **[ĐÃ GIẢI QUYẾT 03/11/2026 — XEM QUYẾT ĐỊNH Ở CUỐI GDD]** “Nơi mới” là **một World mới hoàn toàn**, không tái sử dụng World cũ sau khi chỉ xóa trạng thái của nó. Vẫn chưa chốt thuật toán chọn seed, vị trí xuất hiện, việc xóa hay giữ save World cũ và dữ liệu meta/setting ngoài lượt chơi.
- **[TRẠNG THÁI]** Đây là điều chỉnh GDD, chưa triển khai hoặc thử nghiệm Unity; không sửa `main`.


#### Câu GDD Q267 — World sau khi hết 5 giây không hồi sinh bằng tiền

**[ĐÃ CHỐT — A: HẾT 5 GIÂY KHÔNG DÙNG TIỀN HỒI SINH THÌ TẠO WORLD MỚI HOÀN TOÀN VÀ RESET TIẾN TRÌNH, 03/11/2026]** Người dùng xác nhận: “GDD — World sau khi hết 5 giây không hồi sinh bằng tiền: A. Tạo World mới hoàn toàn, reset tiến trình và bắt đầu tại vị trí mới.”

- **[KẾT THÚC LƯỢT VÀ KHỞI ĐẦU WORLD MỚI]** Khi cửa sổ 5 giây đã hết mà Player **không hồi sinh bằng tiền**, lượt chơi hiện tại kết thúc. Game **tạo World mới hoàn toàn** và bắt đầu một lượt chơi mới tại **vị trí xuất hiện của World mới**. Không chỉ chuyển Player sang địa điểm khác trong World cũ, cũng không tái dùng World cũ rồi xóa sạch công trình như một phương án thay thế.
- **[RESET TIẾN TRÌNH LƯỢT CHƠI]** Player bắt đầu theo trạng thái khởi đầu của World mới. Không mang theo level/XP, nâng cấp và lượt chọn thẻ đang chờ, tiền, đồ/vũ khí, tiến độ Crafting, công trình, các thay đổi Chunk hay trạng thái ngày/đêm của **lượt chơi đã kết thúc**. Không tự gán chỉ số khởi đầu cụ thể ngoài những gì GDD đã chốt. Các recipe nâng cao có trạng thái mở khóa **theo từng World** (§135), do đó World mới phải tuân theo luật mở khóa khởi đầu như một World mới; recipe cơ bản được biết sẵn theo quy tắc đó.
- **[GIỮ ĐẶC TẢ WORLD MỚI ĐÃ DUYỆT]** World mới bắt đầu lúc **06:00 ngày 01/01/2050** theo đồng hồ World đã chốt; sử dụng cơ chế bố trí các Chunk prefab theo seed (§118) trong phạm vi thiết kế đã được duyệt. Quyết định này không tự chốt seed mới ngẫu nhiên hay do Player nhập, không tự quyết định tọa độ spawn cụ thể.
- **[NHÁNH HỒI SINH TRẢ TIỀN KHÔNG ĐỔI]** Nếu Player **kịp dùng tiền hồi sinh trong 5 giây**, gameplay tiếp tục trong **World hiện tại**: hồi sinh tại vị trí chết với **50% MaxHP**, giữ đồ và vũ khí đang mang. Trong cửa sổ đếm ngược, World Pause nhưng UI hồi sinh hoạt động và đồng hồ 5 giây dùng thời gian thực.
- **[ƯU TIÊN SO VỚI §§177–179]** Các quy tắc hồi sinh cũ với World/công trình/XP/nâng cấp được giữ **không áp dụng cho việc bắt đầu lượt mới do hết hạn 5 giây**. Không xóa nội dung lịch sử các mục cũ; quyết định mới hơn được ưu tiên cho trường hợp này.
- **[ĐÃ CHỐT BỔ SUNG 03/11/2026 — XEM CÁC MỤC MỚI NHẤT]** Khi hết 5 giây mà không mua hồi sinh, **xóa Save của chính World vừa kết thúc**, tạo World mới và không cho tải lại lượt đã kết thúc. Không tự động xóa World độc lập khác. **Seed được game tạo ngẫu nhiên mỗi lần tạo World mới; không yêu cầu Player nhập Seed** (xem quyết định mới nhất). **[CÒN MỞ]** Cách chọn điểm spawn của World mới, dữ liệu meta và cơ chế kỹ thuật xóa dữ liệu.
- **[TRẠNG THÁI]** Thiết kế GDD đã chốt, **chưa code/compile/test Unity**; không sửa nhánh `main`.


#### Câu GDD Q268 — Xử lý Save World cũ khi hết 5 giây hồi sinh

**[ĐÃ CHỐT — A: XÓA SAVE WORLD VỪA KẾT THÚC KHI HẾT 5 GIÂY HỒI SINH BẰNG TIỀN, 03/11/2026]** Người dùng chọn nguyên văn: “GDD — Xử lý Save World cũ khi hết 5 giây hồi sinh: A. Xóa Save của World vừa kết thúc, chỉ giữ World mới; không thể tải lại lượt chơi đã kết thúc.”

- **[NHÁNH HẾT HẠN]** Khi Player không trả tiền hồi sinh trong **5 giây thời gian thực** sau khi chết, **lượt chơi kết thúc vĩnh viễn về mặt tiến trình**. Xóa **Save của World vừa kết thúc**; World này không còn khả năng được tải lại qua danh sách Save/Load, kể cả dùng bản tự lưu của cùng lượt đã hết hạn để khôi phục lượt chơi. Game **tạo một World mới hoàn toàn**, lưu độc lập và bắt đầu lại từ tiến trình mới như quyết định ngay trước đó.
- **[PHẠM VI XÓA]** Xóa Save gắn với **đúng World vừa kết thúc**, không tự đồng nghĩa xóa mọi World độc lập khác, cài đặt game hoặc dữ liệu meta không thuộc World đó. Chi tiết kỹ thuật tránh tải lại bản Save cũ, xử lý sao lưu và lỗi lưu/xóa chưa chốt, phải đáp ứng mục tiêu không thể khôi phục lượt đã kết thúc từ Save trò chơi.
- **[NHÁNH HỒI SINH THÀNH CÔNG]** Nếu trả tiền kịp trong 5 giây và hợp lệ, **không xóa Save**, tiếp tục đúng World hiện tại; Player hồi sinh tại chỗ với **50% MaxHP** và giữ trang bị/vũ khí theo quyết định đã chốt. Không áp dụng reset toàn bộ khi đã hồi sinh thành công.
- **[GIỮ NGUYÊN]** Trong cửa sổ 5 giây, gameplay World Pause nhưng UI và đếm ngược thời gian thực tiếp tục. World mới sau khi hết hạn bắt đầu **06:00 ngày 01/01/2050**, đúng hệ Chunk/seed đã chốt. Seed World mới đã chốt là ngẫu nhiên. **Giá hồi sinh là cố định mỗi lần và chỉnh được trong Unity Inspector** theo quyết định mới nhất; **mức tiền cụ thể chưa chốt**.
- **[TRẠNG THÁI]** Đây là yêu cầu thiết kế GDD, chưa triển khai/xóa Save thật, chưa code/compile/test Unity; không sửa nhánh `main`.


#### Câu GDD Q269 — Cách chọn Seed khi tạo World mới

**[ĐÃ CHỐT — A: TỰ TẠO SEED NGẪU NHIÊN MỖI KHI TẠO WORLD MỚI, 03/11/2026]** Người dùng xác nhận: “GDD — Cách chọn Seed khi tạo World mới: A. Tự tạo Seed ngẫu nhiên mỗi lần, Player không cần nhập.”

- **[TẠO WORLD MỚI]** Mỗi lần khởi tạo **một World mới**, game **tự tạo Seed ngẫu nhiên**, không bắt Player nhập hoặc chọn Seed thủ công. Bao gồm World mới tự tạo sau khi lượt chơi kết thúc vì hết **5 giây** chờ hồi sinh bằng tiền, theo các quyết định đã chốt.
- **[CƠ CHẾ CHUNK]** Seed điều khiển bố cục/sắp xếp **các Chunk prefab nguyên khối thiết kế thủ công**, theo §118. Seed ngẫu nhiên **không** có nghĩa tự tạo từng vật thể/trang trí bên trong Chunk thay vì dùng prefab đã dựng. Seed được gắn với **đúng World mới đó** và cần được bảo toàn khi Save/Load để World cũ tải lại với bố cục nhất quán, không tự tạo Seed mới khi tải lại.
- **[PHẠM VI CHƯA CHỐT]** Chưa chỉ định thuật toán sinh Seed, miền giá trị, cách thể hiện Seed trên UI, xử lý trường hợp ngẫu nhiên trùng Seed giữa các World, hoặc chi tiết thuật toán/tiêu chí an toàn của Spawn Player (đã chốt sau đó: chọn **vị trí ngẫu nhiên hợp lệ trong World mới**, xem quyết định mới nhất cuối GDD). Không tự coi “ngẫu nhiên” là cam kết các Seed luôn khác nhau tuyệt đối. World mới vẫn bắt đầu **06:00 ngày 01/01/2050** theo các quyết định thời gian trước đó.
- **[GIỮ QUY TẮC CŨ]** Sau khi hết 5 giây mà không trả tiền hồi sinh, Save của World vừa kết thúc bị xóa và bắt đầu World mới hoàn toàn, reset tiến trình; nếu trả tiền kịp thời thì tiếp tục đúng World cũ, **không đổi Seed** chỉ vì hồi sinh. Các World khác có Save độc lập không bị xóa theo luật này.
- **[TRẠNG THÁI]** Đây là thiết kế GDD; **chưa code/compile/test Unity**, không sửa `main`.


#### Câu GDD Q270 — Cách tính giá hồi sinh bằng tiền

**[ĐÃ CHỐT — A: GIÁ HỒI SINH TRẢ TIỀN CỐ ĐỊNH VÀ CHỈNH ĐƯỢC TRONG UNITY INSPECTOR, 03/11/2026]** Người dùng chọn nguyên văn: “GDD — Cách tính giá hồi sinh bằng tiền: A. Giá cố định mỗi lần hồi sinh, chỉnh được trong Unity Inspector.”

- **[CẤU HÌNH GIÁ]** Một **mức tiền cố định** được dùng cho **mỗi lần hồi sinh trả tiền hợp lệ**. Giá này **chỉnh được trong Unity Inspector** để cân bằng game; không tự tăng theo số lần hồi sinh, Level Player, ngày World hoặc độ hiếm thẻ. Chưa có mức tiền số học được phê duyệt, không bịa giá mặc định hoặc tên API Inspector cố định.
- **[ĐIỀU KIỆN GIAO DỊCH]** Người chơi dùng tiền trong cửa sổ **5 giây thực** sau khi Player chết để hồi sinh theo các luật đã chốt: World tạm Pause trong khi chọn, UI và đồng hồ thời gian thực vẫn chạy; thành công thì ở lại đúng World, hồi sinh tại vị trí chết với 50% MaxHP, giữ trang bị. Chưa chốt mức giá, cách hiển thị khi không đủ tiền, lỗi thao tác trả tiền hoặc thứ tự xử lý giao dịch trùng.
- **[HẾT THỜI GIAN]** Nếu hết 5 giây mà không dùng tiền thành công, lượt chơi kết thúc: xóa Save World vừa kết thúc, tạo **World mới hoàn toàn** với Seed tự tạo ngẫu nhiên, đặt lại tiến trình theo quyết định mới nhất; không thể tải lượt cũ. Giá cố định không thay những quy tắc này.
- **[PHÂN BIỆT]** Đây là **giá hồi sinh**, không tự chốt giá **Reroll mua thêm** hoặc phạm vi lượt Reroll trả tiền. Chưa có code, prefab hoặc thử nghiệm Unity; không sửa `main`.


#### Câu GDD Q271 — Giới hạn Reroll mua thêm bằng tiền

**[ĐÃ CHỐT — B: MỖI VỊ TRÍ THẺ MUA THÊM TỐI ĐA MỘT REROLL SAU KHI ĐÃ DÙNG REROLL MIỄN PHÍ, 03/11/2026]** Người dùng chọn nguyên văn: “GDD — Giới hạn Reroll mua thêm bằng tiền: B. Mỗi vị trí thẻ được mua thêm 1 lượt Reroll sau khi sử dụng hết lượt miễn phí của vị trí đó.”

- **[THEO TỪNG VỊ TRÍ, KHÔNG THEO CẢ BỘ]** Trong mỗi lần mở bộ thẻ để chọn một nâng cấp, **mỗi vị trí thẻ** có **một Reroll miễn phí** theo luật cũ. Sau khi **vị trí đó dùng hết Reroll miễn phí**, Player có thể **trả tiền để Reroll thêm đúng một lần cho vị trí đó**, độc lập với quyền Reroll tại các vị trí khác. Không cần cả ba vị trí đều dùng hết lượt miễn phí mới được mua tại một vị trí.
- **[GIỚI HẠN]** Một vị trí tối đa có **một Reroll trả tiền** trong cùng một lượt/bộ thẻ; không mua lần thứ hai trên vị trí đó. Khi Player chọn xong một thẻ và chuyển sang lượt chọn kế tiếp, quyền Reroll được tạo mới cho bộ mới theo quy tắc hiện hành; đóng/mở bảng chưa chọn hoặc Save/Load không được làm mới trạng thái Reroll của bộ thẻ đang chờ.
- **[ỨNG VIÊN HỢP LỆ]** Cả Reroll miễn phí và Reroll trả tiền vẫn bắt buộc tuân luật **khác loại thẻ bị thay, khác các loại đang hiển thị**, lọc Max Level, ngưỡng tổng 50 lượt chọn chỉnh Inspector, chỉ thẻ Vô hạn sau ngưỡng, rarity 60/25/12/3 có chuẩn hóa. **Không có ứng viên hợp lệ thì ẩn điều khiển Reroll**, không cho mất tiền vì một Reroll không thể thực hiện và không tự cấp thẻ không hợp lệ.
- **[ĐÃ CHỐT BỔ SUNG — 03/11/2026, XEM MỤC MỚI NHẤT]** Giá Reroll trả tiền **tăng theo tổng số lượt Reroll đã mua thành công trong World hiện tại**, các thông số giá chỉnh Inspector; không dùng chung giá hồi sinh cố định. **[CÒN MỞ]** Công thức tăng và giá khởi điểm, UX khi thiếu tiền, chi tiết giao dịch và kỹ thuật Save/Load.
- **[TRẠNG THÁI]** Đây là GDD đã chốt, chưa code/compile/test Unity, không sửa `main`.


#### Câu GDD Q272 — Cách tính giá Reroll mua thêm bằng tiền

**[ĐÃ CHỐT — B: GIÁ REROLL TRẢ TIỀN TĂNG THEO TỔNG SỐ LẦN MUA TRONG WORLD, CẤU HÌNH INSPECTOR, 03/11/2026]** Người dùng xác nhận nguyên văn: “GDD — Cách tính giá Reroll mua thêm bằng tiền: B. Giá tăng theo tổng số lần Player đã mua Reroll trong World hiện tại; các thông số chỉnh trong Inspector.”

- **[ĐƠN VỊ ĐẾM]** Dùng **một bộ đếm tổng số lần Reroll trả tiền đã mua thành công trong World hiện tại** cho Player; **không chia bộ đếm tăng giá riêng theo từng ô**, dù quyền mua Reroll vẫn **tối đa một lần cho mỗi vị trí thẻ sau khi đã dùng lượt miễn phí của vị trí đó**. Khi chuyển sang bộ ba thẻ mới, quyền Reroll từng vị trí được tạo mới, nhưng **bộ đếm mua Reroll cộng dồn trong World không reset**.
- **[QUY TẮC GIÁ]** Giá tiền của một Reroll mua thêm **tăng dựa trên tổng số lần đã mua trước đó trong cùng World**; các tham số để cân bằng giá phải **chỉnh được trong Unity Inspector**. **[ĐÃ CHỐT SAU ĐÓ — xem quyết định mới nhất ở cuối tài liệu]** Công thức đã được chọn là **tăng theo tỷ lệ phần trăm sau mỗi lần mua**, giá thanh toán **làm tròn lên số nguyên**. Giá khởi điểm, tỷ lệ % và giá tối đa vẫn chưa chốt; không tự gán số.
- **[GIAO DỊCH THÀNH CÔNG]** Chỉ **Reroll mua bằng tiền được thực hiện thành công** mới tăng số lần đã mua để tính giá tiếp theo. Reroll miễn phí, việc chỉ mở UI, chọn thẻ, thao tác không đủ tiền, hoặc khi không có ứng viên hợp lệ **không được tính là lần mua thành công**. Nếu không có ứng viên hợp lệ thì ẩn nút theo quyết định trước; không trừ tiền cho lần không thể Reroll.
- **[LƯU VÀ RESET]** Bộ đếm tăng giá thuộc **trạng thái World**: cùng World qua đóng/mở UI, chết rồi hồi sinh bằng tiền, hoặc Save/Load **giữ bộ đếm**, để tránh lấy giá khởi đầu bằng cách tải lại; **World mới hoàn toàn** (do hết 5 giây hồi sinh hoặc tạo World mới bình thường) **khởi tạo bộ đếm lại từ đầu**. Mọi World độc lập không dùng chung bộ đếm này.
- **[PHÂN BIỆT]** Giá hồi sinh bằng tiền là **một mức cố định chỉnh Inspector**, không tăng theo bộ đếm mua Reroll. Bốn bậc rarity, chống trùng loại, lọc Max Level, ngưỡng 50 lựa chọn và quyền Reroll miễn phí vẫn giữ nguyên. Không tự áp giới hạn tổng số lần được mua Reroll trong cả World ngoài giới hạn từng vị trí đã chốt.
- **[TRẠNG THÁI]** Chỉ chốt thiết kế GDD, **chưa code/compile/test Unity**, không sửa `main`.


#### Câu GDD Q273 — Công thức tăng giá Reroll mua bằng tiền

**[ĐÃ CHỐT — B: CÔNG THỨC GIÁ REROLL TRẢ TIỀN TĂNG THEO TỶ LỆ PHẦN TRĂM SAU MỖI LẦN MUA, 03/11/2026]** Người dùng xác nhận nguyên văn: “GDD — Công thức tăng giá Reroll mua bằng tiền: B. Giá tăng theo tỷ lệ phần trăm sau mỗi lần mua”.

- **[CÔNG THỨC TĂNG GIÁ ĐƯỢC CHỌN]** Giá mua Reroll tiếp theo tăng theo **tỷ lệ phần trăm (%) so với giá của lượt mua trước đó**, không tăng bằng một khoản tiền cộng cố định và không dùng đường cong do AI tự chọn. Với giá khởi điểm `P0`, tỷ lệ tăng phần trăm `r`, và `n` lần Reroll trả tiền đã mua thành công trước đó trong World hiện tại, dạng tính toán **trước khi áp dụng quy tắc làm tròn chưa chốt** là `P(n) = P0 × (1 + r / 100)^n`. Đây là cách diễn đạt toán học của phương án tăng phần trăm qua từng lần mua; không tự ấn định giá hay tỷ lệ cụ thể.
- **[INSPECTOR]** Cả **giá khởi điểm** lẫn **tỷ lệ tăng phần trăm** phải cấu hình được trong Unity Inspector để cân bằng game. Chưa xác định giá trị mặc định hay mức tăng %; **cách làm tròn đã chốt sau đó là làm tròn lên số nguyên, giá trần đã chốt là không có**. Không tự áp đặt giá trị.
- **[BỘ ĐẾM]** Chỉ một bộ đếm tổng số lần **mua Reroll thành công** trong **World hiện tại** quyết định `n`. Reroll miễn phí, giao dịch không thành công, thiếu tiền hoặc không có thẻ thay thế hợp lệ không tăng bộ đếm. Bộ đếm giữ qua đóng/mở UI, hồi sinh trả tiền và Save/Load đúng World; chỉ World mới bắt đầu lại từ 0.
- **[GIỚI HẠN QUYỀN MUA KHÔNG ĐỔI]** Mỗi vị trí trong bộ ba thẻ có một Reroll miễn phí; sau khi dùng hết lượt miễn phí của chính vị trí đó chỉ được mua thêm tối đa một Reroll. Không có ứng viên thay thế hợp lệ thì ẩn nút, không trừ tiền. Quy tắc chống trùng, lọc Max Level, giới hạn lựa chọn thẻ chỉnh Inspector và thẻ Vô hạn vẫn được áp dụng.
- **[KHÁC VỚI HỒI SINH]** Giá hồi sinh trả tiền là giá **cố định** chỉnh Inspector, độc lập công thức tăng phần trăm của Reroll. Lượt chơi hết 5 giây không hồi sinh thì xóa Save World kết thúc và tạo World mới theo GDD đã chốt.
- **[TRẠNG THÁI]** Quyết định thiết kế đã chốt; **chưa có code/compile/test Unity** cho cơ chế này. Chỉ cập nhật tài liệu trên `ai-context`, không sửa `main` hoặc gameplay.


#### Câu GDD Q274 — Quy tắc làm tròn giá Reroll mua bằng tiền

**[ĐÃ CHỐT — A: GIÁ REROLL MUA BẰNG TIỀN LUÔN LÀM TRÒN LÊN SỐ NGUYÊN, 03/11/2026]** Người dùng xác nhận nguyên văn: “GDD — Quy tắc làm tròn giá Reroll mua bằng tiền: A. Làm tròn lên số nguyên gần nhất”.

- **[QUY TẮC LÀM TRÒN]** Khi giá Reroll trả tiền được tính từ công thức tăng theo tỷ lệ phần trăm và có phần lẻ, **luôn làm tròn lên số nguyên gần nhất** (ceiling); giá đã là số nguyên thì giữ nguyên. Ví dụ giá tính được `125,01` trở thành `126`, còn `125,00` vẫn là `125`. Không dùng làm tròn về số gần nhất hoặc làm tròn xuống.
- **[CÔNG THỨC ĐƯỢC GHI NHẬN]** Với giá khởi điểm `P0`, tỷ lệ tăng `r` (%) cấu hình Inspector và tổng số lần mua Reroll thành công trước đó trong World là `n`, giá tiền phải trả cho lần mua hiện tại là `P(n) = ceil[P0 × (1 + r/100)^n]`. Toán tử `ceil` áp dụng lên **giá tính được của lần mua cần thanh toán**, không có cơ sở để tự thêm hệ số hoặc mức tiền cố định. Không tự ấn định giá khởi điểm, tỷ lệ %, giá trần hay các điều kiện giao dịch chưa duyệt.
- **[GIỮ CÁC QUY TẮC CŨ]** Một bộ đếm số lần mua Reroll thành công chung cho World, giữ qua Save/Load và hồi sinh bằng tiền, reset khi tạo World mới. Mỗi vị trí thẻ có một Reroll miễn phí và chỉ được mua thêm tối đa một lần sau khi hết lượt miễn phí của chính vị trí đó; không có ứng viên hợp lệ thì ẩn Reroll, không trừ tiền. Giá hồi sinh trả tiền vẫn **cố định** trong Inspector và không liên quan công thức này.
- **[CHƯA CHỐT]** Giá khởi điểm thực tế, tỷ lệ tăng % thực tế và UI khi thiếu tiền. **Giá trần đã chốt sau đó là không có giới hạn** (xem quyết định mới nhất ở cuối tài liệu). Không coi ví dụ số học là thông số cân bằng đã duyệt.
- **[TRẠNG THÁI]** Chỉ chốt thiết kế GDD, chưa triển khai/compile/test Unity; cập nhật `ai-context`, không sửa `main`.


#### Câu GDD Q275 — Giới hạn giá Reroll mua bằng tiền

**[ĐÃ CHỐT — A: KHÔNG CÓ GIÁ TRẦN CHO REROLL MUA BẰNG TIỀN, 03/11/2026]** Người dùng xác nhận nguyên văn: “GDD — Giới hạn giá Reroll mua bằng tiền: A. Không giới hạn, giá tiếp tục tăng theo phần trăm”.

- **[KHÔNG CÓ GIÁ TRẦN]** Giá Reroll trả tiền **không bị chặn bởi một giá tối đa trong gameplay**. Sau mỗi lần mua Reroll thành công, giá của lần mua tiếp theo tiếp tục tăng theo **tỷ lệ phần trăm được chỉnh trong Unity Inspector**, không chuyển sang tăng tuyến tính và không dừng tăng khi chạm ngưỡng tiền cố định.
- **[CÔNG THỨC ĐANG ÁP DỤNG VỀ MẶT THIẾT KẾ]** Với `P0` là giá khởi điểm, `r` là mức tăng % trong Inspector, `n` là tổng lượt mua Reroll thành công trước đó trong cùng World: `P(n) = ceil[P0 × (1 + r/100)^n]`. Giá được **làm tròn lên số nguyên**; đây là giá tính cho lần mua hiện tại, không có thao tác `min(giá, giá trần)`. Giá khởi điểm và tỷ lệ % cụ thể vẫn **[CHƯA CHỐT]**.
- **[PHÂN BIỆT GIỚI HẠN]** Quyết định **không có trần giá** hoàn toàn **khác** với giới hạn mua Reroll: mỗi vị trí thẻ chỉ được mua thêm tối đa **một lần** sau khi đã dùng lượt Reroll miễn phí của vị trí đó trong mỗi bộ thẻ. Giá tăng dùng bộ đếm toàn World, chỉ cộng khi giao dịch thành công; các lượt miễn phí hoặc giao dịch thất bại không làm tăng giá. World mới reset bộ đếm; Save/Load cùng World giữ bộ đếm. Không có ứng viên thay thế hợp lệ thì ẩn Reroll và không trừ tiền.
- **[CHƯA CHỐT VÀ LƯU Ý TRIỂN KHAI]** Chưa có giá khởi điểm, tỷ lệ tăng %, quy tắc UI khi thiếu tiền hoặc chi tiết kiểu số/giới hạn kỹ thuật để tránh tràn số trong code. Giới hạn kiểu số khi triển khai là vấn đề an toàn kỹ thuật, **không được tự biến thành trần giá gameplay**. Giá hồi sinh trả tiền vẫn cố định, độc lập giá Reroll.
- **[TRẠNG THÁI]** Mới chốt thiết kế GDD; **chưa viết code, compile hay kiểm thử Unity**. Chỉ chỉnh GDD/Context trên `ai-context`, không tác động `main`.


#### Câu GDD Q276 — Xử lý khi không đủ tiền mua Reroll

**[ĐÃ CHỐT — A: NÚT REROLL BỊ VÔ HIỆU HÓA KHI KHÔNG ĐỦ TIỀN, 03/11/2026]** Người dùng chọn: “GDD — Xử lý khi không đủ tiền mua Reroll: A. Giữ nút nhưng vô hiệu hóa, vẫn hiện giá và trạng thái không đủ tiền”.

- **[GIAO DIỆN]** Khi một vị trí thẻ đã dùng lượt Reroll miễn phí, vẫn được mua thêm theo giới hạn đã chốt, còn ứng viên thay thế hợp lệ, nhưng Player thiếu tiền: **giữ nút mua hiện trên giao diện, chuyển sang trạng thái disabled, đồng thời hiển thị giá tiền hiện tại và trạng thái không đủ tiền**.
- **[GIAO DỊCH]** Khi nút disabled vì không đủ tiền, không mua, không thay thẻ, không trừ tiền và không cộng lượt mua thành công.
- **[KHÔNG CÓ ỨNG VIÊN]** Quy tắc cũ vẫn ưu tiên: **không có thẻ hợp lệ thay thế thì ẩn nút Reroll**, thay vì hiển thị nút disabled. Thiếu tiền và không có ứng viên hợp lệ là hai tình huống khác nhau.
- **[GIỮ NGUYÊN]** Mỗi vị trí tối đa một Reroll mua thêm sau lượt miễn phí. Giá tăng theo tỷ lệ %, làm tròn lên số nguyên, không có giá trần; giá khởi điểm và tỷ lệ tăng chỉnh Inspector, bộ đếm thuộc World. Không mở rộng quyết định này sang UI hồi sinh bằng tiền.
- **[TRẠNG THÁI]** GDD đã chốt; chưa code hoặc test Unity. Không sửa gameplay trên `main`.


#### Câu GDD Q277 — Xử lý nút hồi sinh khi không đủ tiền

**[ĐÃ CHỐT — B: ẨN NÚT HỒI SINH TRẢ TIỀN KHI PLAYER KHÔNG ĐỦ TIỀN, 03/11/2026]** Người dùng xác nhận nguyên văn: “GDD — Xử lý nút hồi sinh khi không đủ tiền: B. Ẩn nút hồi sinh khi không đủ tiền”.

- **[UI HỒI SINH]** Trong cửa sổ 5 giây để Player quyết định hồi sinh trả tiền sau khi chết, nếu Player **không đủ số tiền cần thiết** theo mức giá hồi sinh cố định cấu hình trong Unity Inspector, **ẩn nút hồi sinh bằng tiền**; không hiển thị nút disabled và không cho bấm nút để rồi báo thiếu tiền.
- **[PHÂN BIỆT VỚI REROLL]** Chỉ UI hồi sinh có luật **ẩn nút khi thiếu tiền**. Với mua thêm Reroll, khi thiếu tiền nhưng còn ứng viên hợp lệ thì **giữ nút disabled, hiện giá và trạng thái không đủ tiền** theo quyết định đã chốt. Hai giao dịch không dùng chung quy tắc hiển thị.
- **[THỜI GIAN VÀ KẾT THÚC LƯỢT]** Không đủ tiền **không tự dừng hoặc kéo dài** thời hạn 5 giây thực. Trong cửa sổ này gameplay/World vẫn Pause, bộ đếm và UI vẫn hoạt động. Nếu không hồi sinh trả tiền thành công trước khi hết hạn, **kết thúc lượt, xóa Save World vừa kết thúc, tạo World mới hoàn toàn với Seed ngẫu nhiên và reset tiến trình**. Nếu đủ tiền và mua hợp lệ trong hạn thì tiếp tục World cũ, hồi sinh tại vị trí chết với 50% MaxHP và giữ trang bị.
- **[PHẠM VI CHƯA CHỐT]** Chưa chọn riêng việc có hiển thị giá hồi sinh bằng nhãn ngoài nút đã ẩn, giao diện báo lý do nút biến mất, chi tiết xử lý nếu số dư thay đổi ngay trong cửa sổ và trình tự giao dịch ở sát mốc hết thời gian. Không tự suy ra từ quyết định ẩn nút.
- **[TRẠNG THÁI]** Chỉ chốt thiết kế; **chưa viết code/compile/test Unity**. Chỉ cập nhật tài liệu `ai-context`, không sửa `main`.


#### Câu GDD Q278 — Vị trí xuất hiện của Player khi tạo World mới

**[ĐÃ CHỐT — A: PLAYER XUẤT HIỆN Ở VỊ TRÍ NGẪU NHIÊN HỢP LỆ KHI TẠO WORLD MỚI, 03/11/2026]** Người dùng xác nhận nguyên văn: “GDD — Vị trí xuất hiện của Player khi tạo World mới: A. Vị trí ngẫu nhiên hợp lệ trong World đã tạo”.

- **[VỊ TRÍ SPAWN LƯỢT MỚI]** Mỗi khi game **tạo World mới**, Player xuất hiện ở **một vị trí được chọn ngẫu nhiên, hợp lệ để đứng/xuất hiện, trong chính World vừa tạo**. Áp dụng cả World mới khởi tạo bình thường và World mới được tạo sau khi hết cửa sổ hồi sinh trả tiền 5 giây. **Không bắt buộc** dùng điểm Spawn cố định của Chunk mở đầu hoặc chỉ rút trong các điểm Spawn được thiết kế sẵn trên Chunk prefab như hai lựa chọn khác.
- **[KHÔNG ĐỔI WORLD GENERATION]** Seed vẫn do game tạo ngẫu nhiên khi tạo World mới, quyết định cách sắp xếp **Chunk prefab thủ công nguyên khối** theo §118. Tính ngẫu nhiên của điểm xuất hiện không thay thế hệ Chunk bằng sinh địa hình/vật thể tự động.
- **[PHÂN BIỆT HỒI SINH]** Nếu Player chết và kịp mua hồi sinh trong 5 giây, hồi sinh **ngay vị trí chết trong World hiện tại** với 50% MaxHP và giữ đồ; **không** áp dụng việc chọn Spawn ngẫu nhiên dành cho World mới. Nếu không hồi sinh trả tiền kịp, lượt cũ kết thúc, xóa Save World vừa kết thúc, tạo World mới Seed ngẫu nhiên, reset tiến trình và chọn Spawn ngẫu nhiên hợp lệ trong World mới.
- **[SAVE/LOAD]** Khi tải lại một World đã lưu, không coi đó là lệnh **tạo World mới** để chọn điểm Spawn khởi đầu ngẫu nhiên lần nữa; giữ trạng thái Player theo dữ liệu lưu thực tế. Chưa chốt cách kỹ thuật chọn, ghi hay kiểm tra vị trí Spawn.
- **[ĐÃ ĐÍNH CHÍNH SAU ĐÓ — XEM QUYẾT ĐỊNH MỚI NHẤT CUỐI GDD]** Ngoài việc Player đứng được, điểm Spawn tránh vị trí có Zimbo và không nằm tại công trình/vật cản không thể đứng. Không có vùng nguy hiểm riêng. **[CHƯA CHỐT]** Cách kiểm tra vị trí hợp lệ và phương án dự phòng khi không tìm được điểm. Không tự gán bán kính an toàn hoặc điểm Spawn prefab bắt buộc khi chưa được duyệt.
- **[TRẠNG THÁI]** Đã chốt hướng thiết kế GDD; **chưa code/compile/test Unity**, không sửa `main`; lưu trên `ai-context`.


#### Câu GDD Q279 — Điều kiện an toàn khi Spawn ngẫu nhiên

**[QUYẾT ĐỊNH CŨ ĐÃ ĐƯỢC ĐÍNH CHÍNH — SPAWN WORLD MỚI, 03/11/2026]** Người dùng xác nhận nguyên văn: “GDD — Điều kiện an toàn khi Spawn ngẫu nhiên: C. Vị trí hợp lệ, tránh cả Zimbo lẫn những khu vực nguy hiểm khi xuất hiện”.

- **[TIÊU CHÍ SPAWN]** Khi tạo World mới, hệ thống chọn **ngẫu nhiên một vị trí hợp lệ để Player đứng/xuất hiện**, đồng thời **tránh Zimbo** và **tránh những khu vực nguy hiểm khi Player xuất hiện**. Không chỉ kiểm tra chỗ đứng mà bỏ qua mối đe dọa gần vị trí Spawn.
- **[PHẠM VI]** Áp dụng cho tất cả trường hợp **tạo World mới**, bao gồm World mới sau khi không hồi sinh trả tiền trong 5 giây. Không thay luật **hồi sinh trả tiền tại vị trí chết** trong World cũ. Tải lại Save hiện có cũng không phải một lần chọn Spawn của World mới.
- **[GIỮ NGUYÊN THẾ GIỚI]** World mới dùng Seed ngẫu nhiên và các Chunk prefab thủ công theo §118. Quy tắc an toàn này không tự tạo vùng an toàn mới, xóa Zimbo, thay nội dung Chunk hoặc ép Spawn tại marker cố định.
- **[ĐÍNH CHÍNH MỚI NHẤT]** Không có cơ chế khu vực nguy hiểm riêng. Chỉ xét vật cản/công trình không thể đứng và chỗ có Zimbo; cách kiểm tra và dự phòng kỹ thuật chưa chốt. Không tự đặt thông số mới.
- **[TRẠNG THÁI]** Chỉ chốt thiết kế; **chưa code/compile/test Unity**, không chỉnh `main`.

#### Câu GDD Q280 — Khoảng cách an toàn khi Spawn

**[ĐÍNH CHÍNH MỚI NHẤT — SPAWN WORLD MỚI]** Theo ghi chú người dùng: điểm Spawn phải đứng được, không bị công trình chiếm chỗ và tránh Zimbo. Không tồn tại cơ chế khu vực nguy hiểm riêng như nội dung AI đã giả định. Bỏ yêu cầu vùng nguy hiểm khỏi quy tắc hiện hành. Chưa chốt số đo khoảng cách cụ thể và không đặt câu hỏi nhỏ không có căn cứ. Phải kiểm tra GDD và dữ liệu Unity trước khi hỏi. Chưa triển khai code; nhánh main giữ nguyên.


#### Câu GDD Q281 — Cách Player thu thập XP từ Zimbo

**[ĐÃ CHỐT — B + GHI CHÚ: XP RƠI RA, HÚT DẦN VỀ PLAYER VÀ CHỈ CỘNG KHI CHẠM, 03/11/2026]** Người dùng xác nhận: “GDD — Cách Player thu thập XP từ Zimbo: B. XP rơi trên mặt đất, tự hút về Player khi đến gần, khoảng cách hút chỉnh được trong Inspector”. Ghi chú nguyên văn: “kinh nghiệm sẽ rơi ra và player có 1 phạm vi hút khi ở trong phạm vi đó kinh nghiệm hút từ từ về phía player và chạm player thì cộng kinh nghiệm, cách nâng cấp sẽ có thể tăng nhập vi này”.

- **[XP RƠI THÀNH VẬT NHẶT]** Khi Zimbo bị tiêu diệt, XP **rơi ra trong World** dưới dạng thứ có thể thu thập; không cộng XP trực tiếp vào Player ngay lúc Zimbo chết.
- **[PHẠM VI HÚT CỦA PLAYER]** Player có **phạm vi hút XP**. Khi XP rơi nằm trong phạm vi đó, XP **dịch chuyển từ từ về phía Player**; không tự cộng XP chỉ vì XP vừa vào phạm vi hút.
- **[ĐIỀU KIỆN CỘNG XP]** **Chỉ khi XP thực sự chạm Player** thì mới cộng giá trị XP cho Player. Khi đang tiến về Player nhưng chưa chạm, XP vẫn chưa được cộng. Đây là hai bước riêng: phát hiện phạm vi hút → di chuyển hút → chạm để nhận XP.
- **[CẤU HÌNH INSPECTOR]** Khoảng cách/phạm vi hút XP ban đầu **chỉnh được trong Unity Inspector**. Không đặt giới hạn thanh trượt hoặc số cố định khi chưa được duyệt; tooltip tiếng Việt cần giải thích ý nghĩa, đơn vị và tác dụng của thông số.
- **[NÂNG CẤP]** Hệ thống nâng cấp của Player **có thể tăng phạm vi hút XP**. Đây là khả năng nâng cấp được người dùng yêu cầu, không tự chốt tên thẻ, bậc hiếm, mức tăng mỗi cấp, cách cộng dồn hoặc công thức chỉ số khi chưa có quyết định. Phải tương thích hệ lựa chọn thẻ/nâng cấp và giới hạn thẻ đã có.
- **[KHÔNG ĐƯỢC SUY DIỄN]** Chưa chốt vận tốc/hành vi tăng tốc hút, hình thức/giá trị từng vật XP, cách xử lý XP bị cách bởi công trình hoặc thời gian biến mất. **Đã chốt sau đó — xem quyết định mới nhất cuối GDD: vật XP chưa nhặt được lưu và khôi phục qua Chunk unload và Save/Load cùng World.** Không tự đưa ra luật mới khi không có bằng chứng.
- **[THIẾT KẾ VÀ TRIỂN KHAI]** Quy tắc này bổ sung cách lấy XP cho vòng chiến đấu → XP → level → thẻ (§§107,175,186). **Chỉ chốt GDD; chưa code/compile/test Unity**, không sửa gameplay trên `main`.


#### Câu GDD Q282 — Xử lý XP chưa nhặt khi Chunk unload hoặc Save/Load

**[ĐÃ CHỐT — A: XP CHƯA NHẶT ĐƯỢC LƯU CÙNG WORLD QUA CHUNK UNLOAD VÀ SAVE/LOAD, 03/11/2026]** Người dùng xác nhận nguyên văn: “GDD — Xử lý XP chưa nhặt khi Chunk unload hoặc Save/Load: A. XP được giữ trong World qua Chunk unload và Save/Load”.

- **[LƯU XP CHƯA THU]** XP do Zimbo rơi ra **chưa chạm Player và chưa được cộng** là vật XP **còn tồn tại trong chính World đang chơi**. Khi Chunk chứa vật XP được dỡ (unload) rồi tải (load) lại, **XP chưa nhặt phải được khôi phục**, không tự biến mất chỉ vì Chunk không còn đang được render.
- **[SAVE/LOAD]** Khi lưu và tải lại **đúng World đó**, vật XP chưa nhặt vẫn được khôi phục cùng trạng thái chưa thu và giá trị XP tương ứng. XP đã được Player chạm và cộng thì **không được tạo lại** vì Chunk load hoặc Save/Load, tránh cộng kinh nghiệm hai lần. Không đồng bộ vật XP giữa các World khác nhau.
- **[KHÔNG THAY CƠ CHẾ HÚT XP]** Player có phạm vi hút cấu hình Unity Inspector và có thể tăng qua thẻ/nâng cấp. Khi XP nằm trong phạm vi, vật XP **di chuyển từ từ về phía Player**; chỉ khi vật XP **chạm Player** mới cộng XP. Việc tồn tại qua Chunk unload hoặc Save/Load **không phải tự cấp XP**, cũng không cho vật XP tự dịch chuyển về Player khi Chunk đang dỡ nếu chưa có luật riêng.
- **[KẾT THÚC WORLD]** Nếu người chơi không hồi sinh bằng tiền thành công trong 5 giây, Save World vừa kết thúc **bị xóa** theo luật đã chốt; các vật XP chưa nhặt thuộc World đó **không được chuyển sang World mới**. Nếu hồi sinh thành công trong World hiện tại, quy tắc lưu XP chưa nhặt của World đó vẫn tiếp tục.
- **[CHƯA CHỐT]** Định dạng lưu vật XP, cách khôi phục trạng thái đang bay/hút, thời gian tồn tại riêng nếu có, cách xử lý khi công trình/vật cản thay đổi sau khi XP rơi, và giới hạn số vật XP được mô phỏng. **Việc gom nhiều vật XP đã được chốt là không tự gộp tại Q283.** Không tự suy ra XP tồn tại vĩnh viễn không có thời hạn ngoài phạm vi quyết định lưu/khôi phục.
- **[TRẠNG THÁI]** Chỉ chốt thiết kế GDD; chưa có code/compile/test Unity cho hệ XP này, không sửa `main` hoặc gameplay.



#### Câu GDD Q283 — Xử lý nhiều vật XP trên mặt đất

**[ĐÃ CHỐT — B: MỖI VẬT XP TỒN TẠI RIÊNG, KHÔNG TỰ GỘP, 03/11/2026]** Người dùng xác nhận nguyên văn: “GDD — Q283 — Xử lý nhiều vật XP trên mặt đất: B. Mỗi vật XP tồn tại riêng, không tự gộp”.

- **[QUY TẮC VẬT XP]** Các vật XP do Zimbo rơi ra tồn tại **riêng biệt**, kể cả khi nhiều Zimbo bị tiêu diệt gần nhau hoặc các vật XP nằm gần/chồng vị trí. **Không tự động gộp nhiều vật XP thành một vật** theo khoảng cách, số lượng hay nhằm giảm tải.
- **[PHÙ HỢP Q281]** Mỗi vật XP riêng được hút dần về Player khi nằm trong phạm vi hút đã chốt, và **chỉ cộng lượng XP tương ứng khi chính vật đó chạm Player**; không cộng khi mới bắt đầu hút. Phạm vi hút vẫn chỉnh trong Unity Inspector và có thể được tăng bởi nâng cấp.
- **[PHÙ HỢP Q282]** Mỗi vật XP chưa nhặt phải được bảo toàn qua Chunk unload/reload và Save/Load **World hiện tại**, không tự nhân bản hoặc biến mất chỉ vì thao tác tải. Những vật đã chạm Player và cộng XP không xuất hiện lại. Khi World bị kết thúc/xóa theo luật đã chốt, XP chưa nhặt của World đó không chuyển sang World mới.
- **[KHÔNG TỰ MỞ RỘNG THIẾT KẾ]** Không suy ra giới hạn số vật XP, cơ chế xóa XP theo thời gian, gộp ngầm theo dữ liệu, cơ chế vượt vật cản, tốc độ hút hay cách hiện thực pooling là đã được duyệt. Việc tối ưu code hoặc tái sử dụng đối tượng nếu có **không được làm thay đổi hành vi mỗi vật XP tồn tại riêng**.
- **[TRẠNG THÁI]** Đây là quyết định thiết kế, chưa triển khai/compile/test Unity; không sửa `main` hoặc gameplay.


#### Câu GDD Q284 — Thời gian tồn tại của XP chưa nhặt

**[ĐÃ CHỐT — A: XP CHƯA NHẶT KHÔNG TỰ BIẾN MẤT THEO THỜI GIAN, 03/11/2026]** Người dùng chọn: “GDD — Q284 — Thời gian tồn tại của XP chưa nhặt: A. Không tự biến mất theo thời gian; tồn tại đến khi được nhặt hoặc World kết thúc”.

- **[KHÔNG TỰ DESPAWN THEO THỜI GIAN]** Mỗi vật XP rơi xuống mặt đất và chưa được Player nhặt **không có thời gian sống tối đa tự động làm nó biến mất**. Dù nằm trên mặt đất lâu bao nhiêu, vật XP chưa nhặt vẫn còn thuộc World đang chơi.
- **[ĐIỀU KIỆN KẾT THÚC]** Vật XP ngừng tồn tại với trạng thái chưa thu khi **Player chạm và nhận lượng XP tương ứng**, hoặc khi **World đó thật sự kết thúc và dữ liệu World bị xóa** theo quy tắc kết thúc lượt đã chốt. Đóng game, thoát World để lưu, Chunk unload và tải Save cùng World **không phải kết thúc World**, nên không làm mất XP chưa nhặt.
- **[KHỚP Q281–Q283]** XP từ Zimbo vẫn rơi thành **từng vật độc lập, không tự gộp** (Q283), được hút dần về Player trong phạm vi hút của Player và chỉ cộng khi chạm Player (Q281). Mỗi vật chưa nhặt được lưu qua Chunk unload và Save/Load **World hiện tại** (Q282), không tự nhân bản, xóa hoặc gộp khi khôi phục.
- **[RANH GIỚI THIẾT KẾ]** Chưa chốt tốc độ hút, cách khôi phục khi đang hút, giới hạn số vật đang mô phỏng và kỹ thuật pooling/serialization. **Q285 đã chốt XP được hút xuyên vật cản**. Bất kỳ giải pháp hiệu năng nào cũng phải giữ hành vi không tự xóa XP chưa nhặt vì trôi qua thời gian.
- **[TRẠNG THÁI]** Chỉ chốt GDD, chưa triển khai, compile hoặc kiểm thử Unity; không chỉnh gameplay hay nhánh `main`.


#### Câu GDD Q285 — XP bị công trình hoặc vật cản chắn

**[ĐÃ CHỐT — A: XP ĐƯỢC HÚT XUYÊN QUA VẬT CẢN, 03/11/2026]** Người dùng xác nhận nguyên văn: “GDD — Q285 — XP bị công trình hoặc vật cản chắn: A. XP được hút và bay xuyên qua vật cản để đến Player”.

- **[HÀNH VI HÚT XP]** Khi vật XP rơi nằm trong phạm vi hút của Player, vật XP **được hút và bay xuyên qua công trình, tường nhà hoặc vật cản rắn** trên đường về phía Player. Không yêu cầu đường nhìn thông thoáng, không bị công trình chặn hút, và không bắt buộc tự tìm đường đi vòng.
- **[GIỮ CƠ CHẾ ĐÃ CHỐT]** XP vẫn di chuyển dần về phía Player và **chỉ cộng khi vật XP chạm Player** (Q281); mỗi vật XP độc lập, không tự gộp (Q283), và không tự biến mất theo thời gian (Q284).
- **[PERSISTENCE]** Nếu chưa chạm Player, vật XP tiếp tục thuộc World hiện tại và phải được giữ qua Chunk unload/Save/Load cùng World (Q282). XP đã nhặt không tự xuất hiện lại. Khi World kết thúc và bị xóa theo luật đã duyệt, XP chưa nhặt của World đó cũng kết thúc, không mang sang World mới.
- **[ĐÃ CHỐT SAU TẠI Q286]** Khi Player rời phạm vi hút, XP dừng bay và nằm tại vị trí hiện tại; khi Player quay vào phạm vi, XP tiếp tục được hút. **[CHƯA CHỐT]** Tốc độ hút cụ thể, trạng thái vị trí/vận tốc khi tải Save, và cách tối ưu khi có nhiều vật XP. Không đồng nhất xuyên vật cản với cơ chế xuyên tất cả giới hạn thế giới hoặc quyền tự cộng XP từ xa.
- **[TRẠNG THÁI]** Chỉ cập nhật thiết kế GDD. Chưa viết code/compile/test Unity; không thay đổi gameplay hoặc `main`.



#### Câu GDD Q286 — XP đang được hút khi Player đi ra xa

**[ĐÃ CHỐT — B: XP DỪNG TẠI VỊ TRÍ HIỆN TẠI KHI PLAYER RỜI PHẠM VI HÚT, 03/11/2026]** Người dùng xác nhận nguyên văn: “GDD — Q286 — XP đang được hút khi Player đi ra xa: B. XP ngừng bay và nằm lại ở vị trí hiện tại, chờ Player đến gần”.

- **[NGỪNG HÚT KHI NGOÀI PHẠM VI]** Khi một vật XP đang được hút về Player mà Player di chuyển ra xa khiến vật XP nằm ngoài phạm vi hút, **vật XP ngừng di chuyển và nằm lại đúng vị trí hiện tại**. Không tiếp tục đuổi theo Player ở ngoài phạm vi và **không bay ngược về vị trí rơi ban đầu**.
- **[HÚT LẠI KHI TIẾP CẬN]** Khi Player tới gần đủ để vật XP nằm lại **trở vào phạm vi hút**, vật XP tiếp tục di chuyển dần về Player theo cơ chế Q281. Chỉ khi **vật XP chạm Player** mới cộng XP. Phạm vi hút thuộc Player, chỉnh trong Unity Inspector và có thể được tăng bằng nâng cấp.
- **[KHỚP CÁC LUẬT Q282–Q285]** Mỗi vật XP là vật riêng, không tự gộp (Q283), không tự biến mất do thời gian (Q284), có thể bay xuyên tường/công trình/vật cản trong khi được hút (Q285), và được bảo toàn qua Chunk unload cũng như Save/Load trong cùng World (Q282). Khi World thực sự kết thúc và bị xóa theo luật đã chốt, XP chưa nhặt không mang sang World mới.
- **[CHƯA CHỐT]** Tốc độ và gia tốc hút, cách khôi phục vận tốc/vị trí khi đang hút lúc Save/Load, chi tiết va chạm nhận XP, và tối ưu số vật XP. Không tự bổ sung tự hút ngoài phạm vi hoặc thời hạn mất XP.
- **[TRẠNG THÁI]** Mới chốt GDD; chưa viết code, compile hay kiểm thử Unity. Không sửa gameplay/nhánh `main`.



#### Câu GDD Q287 — Quy luật XP cần để lên cấp

**[ĐÃ CHỐT — C: XP YÊU CẦU TĂNG THEO TỶ LỆ PHẦN TRĂM SAU MỖI LEVEL, 03/11/2026]** Người dùng xác nhận nguyên văn: “GDD — Q287 — Quy luật XP cần để lên cấp: C. XP yêu cầu tăng theo tỷ lệ phần trăm sau mỗi Level”.

- **[TIẾN TRÌNH LEVEL]** Mức XP cần tích lũy để từ Level hiện tại lên Level kế tiếp **tăng theo phần trăm sau mỗi lần Player lên Level**. Đây không phải mô hình ngưỡng XP giữ nguyên mỗi Level hoặc cộng thêm một lượng XP cố định độc lập với Level.
- **[INSPECTOR]** XP yêu cầu ban đầu và **tỷ lệ phần trăm tăng qua mỗi Level** là các thông số cần chỉnh được trong Unity Inspector để cân bằng. Chưa chọn các giá trị mặc định hoặc mức cân bằng cụ thể. Tính toán phần trăm cần được triển khai nhất quán theo tiến trình Level; **cách làm tròn XP cần cho mỗi Level và xử lý dữ liệu số lớn chưa chốt**.
- **[KHÔNG ĐỔI CÁCH NHẶT XP]** Q281–Q286 vẫn giữ nguyên: từng vật XP từ Zimbo rơi riêng, được hút từ từ trong phạm vi Player, xuyên vật cản, dừng khi Player đi khỏi phạm vi, tiếp tục khi vào lại và **chỉ cộng lúc chạm**; vật XP chưa nhặt không tự mất theo thời gian, phải được lưu qua Chunk unload và Save/Load trong cùng World.
- **[LIÊN KẾT CÁC HỆ THỐNG]** Khi chết theo cơ chế đã chốt mà vẫn tiếp tục cùng World, Level và phần XP đang tích lũy được giữ (GDD §179); không tự thay đổi số lượt chọn thẻ được phép nhận, pool thẻ, số lượt đang chờ, hoặc giới hạn tổng lượt chọn thẻ từ các quyết định khác. **[ĐÃ CHỐT TẠI Q294]** Player không có Level tối đa, không dừng tiến trình vì đạt một Level nhất định.
- **[ĐÃ CHỐT Q293]** Vượt nhiều ngưỡng trong một lần nhận sẽ lên liên tiếp tất cả Level đủ XP, cộng lượt chọn nâng cấp chờ tương ứng và giữ XP dư. **[CHƯA CHỐT]** Quy tắc làm tròn, giá trị XP ban đầu, tỷ lệ tăng cụ thể và giới hạn số học. Không tự đặt thông số thành thiết kế đã xác nhận.
- **[TRẠNG THÁI]** Mới chốt GDD, chưa viết code, compile hay kiểm thử Unity; không chỉnh `main` hoặc gameplay.



#### Câu GDD Q288 — Giá trị XP do từng loại Zimbo rơi ra

**[ĐÃ CHỐT — C: XP PHỤ THUỘC LOẠI ZIMBO VÀ TĂNG THEO SỐ NGÀY WORLD, 03/11/2026]** Người dùng xác nhận nguyên văn: “GDD — Q288 — Giá trị XP do từng loại Zimbo rơi ra: C. XP phụ thuộc loại Zimbo và tăng theo số ngày đã trôi qua trong World, chỉnh được trong Inspector”.

- **[XP THEO LOẠI ZIMBO]** Lượng XP mà Zimbo để lại khi bị tiêu diệt **phụ thuộc vào loại Zimbo**. Không áp chung một giá trị XP cố định cho mọi loại. Các loại/biến thể trong dữ liệu game được cấu hình bằng tham số có thể chỉnh trong **Unity Inspector**; chưa chốt lượng XP của từng loại cụ thể.
- **[XP TĂNG THEO NGÀY WORLD]** Giá trị XP nhận được từ Zimbo **tăng theo số ngày đã trôi qua trong World hiện tại**, bên cạnh khác biệt do loại Zimbo. Sự gia tăng là một quy tắc của ngày World trong game, **không phụ thuộc số ngày ngoài đời hoặc thời gian thực của máy tính**. Tham số tăng theo ngày cần điều chỉnh được trong Inspector. **Chưa chốt** công thức (tăng một lượng cố định/tỷ lệ phần trăm/đường cong), giá trị và cách làm tròn, hoặc hệ số riêng của từng loại.
- **[PHÂN BIỆT VỚI Q287]** Q287 quy định **ngưỡng XP cần để lên Level tăng theo phần trăm sau mỗi Level**; Q288 quy định **XP rơi từ Zimbo tăng theo ngày World và loại Zimbo**. Đây là hai đại lượng và hai cơ chế độc lập; không mặc định sử dụng cùng một tỷ lệ tăng hoặc cùng công thức.
- **[GIỮ NGUYÊN Q281–Q286]** XP vẫn là vật rơi có thể hút, mỗi vật riêng, chỉ cộng khi chạm Player; bảo toàn qua Chunk unload/Save/Load cùng World, không tự mất theo thời gian, bay xuyên vật cản và dừng hút nếu Player rời phạm vi. Không mặc định thay đổi số vật XP rơi mỗi Zimbo, cách chia XP thành vật nhặt, hoặc bổ sung thưởng XP riêng trong Blood Moon chỉ từ Q288.
- **[ĐÃ CHỐT TẠI Q289]** XP tăng theo tỷ lệ phần trăm qua mỗi ngày World. **[ĐÃ CHỐT TẠI Q290]** Phần trăm tăng XP tính lũy tiến trên XP ngày trước của từng loại Zimbo. **[CHƯA CHỐT]** Giá trị XP cơ sở theo loại và phương pháp làm tròn. **[ĐÃ CHỐT TẠI Q292]** Mỗi Zimbo rơi một vật XP mang toàn bộ XP thưởng. **[ĐÃ CHỐT TẠI Q291]** Giá trị XP của vật rơi được cố định khi Zimbo chết. Các vấn đề này không được tự biến thành quyết định.
- **[TRẠNG THÁI]** Chỉ chốt thiết kế; chưa viết code, compile hay kiểm thử trong Unity; không sửa `main` hoặc gameplay.



#### Câu GDD Q289 — Công thức tăng XP Zimbo theo ngày World

**[ĐÃ CHỐT — B: XP ZIMBO TĂNG THEO TỶ LỆ PHẦN TRĂM SAU MỖI NGÀY WORLD, 03/11/2026]** Người dùng xác nhận nguyên văn: “GDD — Q289 — Công thức tăng XP Zimbo theo ngày World: B. Tăng theo tỷ lệ phần trăm sau mỗi ngày, tính dựa trên XP của loại Zimbo”.

- **[CƠ SỞ XP THEO LOẠI]** Mỗi loại Zimbo có **giá trị XP riêng** (Q288), dùng làm cơ sở để tính XP thưởng khi tiêu diệt Zimbo thuộc loại đó. Không áp một giá trị XP mặc định chung cho tất cả loại Zimbo.
- **[TĂNG THEO PHẦN TRĂM MỖI NGÀY]** Khi một ngày World trôi qua, mức XP thưởng của từng loại Zimbo **tăng theo tỷ lệ phần trăm**, dựa trên XP của loại Zimbo đó. Tỷ lệ % tăng XP theo ngày và các giá trị XP theo loại Zimbo **chỉnh được trong Unity Inspector**. Không tính theo ngày ngoài đời hoặc thời gian thực máy tính.
- **[PHÂN BIỆT Q287]** Ngưỡng XP cần để Player lên Level tiếp theo cũng tăng theo tỷ lệ phần trăm (Q287), nhưng đó là **đại lượng khác** với giá trị XP thưởng từ Zimbo theo ngày (Q288–Q289). Không mặc định dùng chung tỷ lệ, giá trị XP ban đầu hay bộ đếm.
- **[KHÔNG TỰ CHỐT THÔNG SỐ/CHI TIẾT CHƯA HỎI]** Chưa có con số XP cơ sở, tỷ lệ %, quy tắc làm tròn, mốc ngày đầu và **[ĐÃ CHỐT TẠI Q291]** vật XP giữ nguyên lượng XP xác định khi Zimbo chết. Không tự coi một ví dụ số học hoặc công thức riêng là đã được duyệt.
- **[GIỮ Q281–Q286]** XP vẫn rơi thành vật riêng biệt, được hút về Player trong phạm vi, bay qua vật cản, chỉ cộng khi chạm; ngừng bay khi ngoài phạm vi hút, tồn tại khi chưa nhặt qua Chunk unload và Save/Load cùng World và không tự biến mất theo thời gian. Q289 không tự thay đổi số vật XP mỗi Zimbo.
- **[TRẠNG THÁI]** Chỉ chốt thiết kế GDD, chưa triển khai, compile hoặc kiểm thử Unity; không sửa gameplay hoặc nhánh `main`.



#### Câu GDD Q290 — Cách tính phần trăm tăng XP theo ngày World

**[ĐÃ CHỐT — A: TĂNG LŨY TIẾN DỰA TRÊN XP ĐÃ TĂNG CỦA NGÀY TRƯỚC, 04/11/2026]** Người dùng xác nhận nguyên văn: “GDD — Q290 — Cách tính phần trăm tăng XP theo ngày World: A. Tăng lũy tiến: mỗi ngày tăng phần trăm dựa trên XP đã tăng của ngày trước”.

- **[QUY LUẬT LŨY TIẾN]** Khi sang ngày World tiếp theo, giá trị XP thưởng của **mỗi loại Zimbo** tăng thêm một tỷ lệ phần trăm tính dựa trên **XP thưởng đang áp dụng của chính loại đó ở ngày ngay trước**, không tính lại phần tăng như một lượng cố định dựa trên XP cơ sở ban đầu. Việc tăng là tăng kép/lũy tiến qua các ngày.
- **[MÔ HÌNH TÍNH, KHÔNG CHỐT GIÁ TRỊ SỐ]** Với `XP_truoc` là XP thưởng của một loại Zimbo ở ngày World trước và `r` là tỷ lệ tăng phần trăm cấu hình trong Unity Inspector, giá trị chưa làm tròn của ngày sau là `XP_sau = XP_truoc × (1 + r/100)`. Cách làm tròn số XP ở từng ngày vẫn **[CHƯA CHỐT]**. Giá trị XP cơ sở tùy loại và `r` đều chỉnh được trong Inspector; **không tự gán số mặc định**.
- **[NGUỒN ĐỘC LẬP]** Q288 chốt XP thưởng theo loại Zimbo và ngày World, Q289 chốt tăng theo phần trăm mỗi ngày, Q290 làm rõ phần trăm **cộng dồn từ ngày trước**. Q287 là tỷ lệ tăng **ngưỡng XP để Player lên Level** theo Level và độc lập với phần thưởng XP của Zimbo.
- **[GIỮ NGUYÊN HỆ XP]** Không thay các quyết định Q281–Q286 về XP rơi, hút, xuyên vật cản, dừng bay ngoài phạm vi hút, lưu cùng World, không gộp và không tự biến mất do thời gian. Chỉ nhận XP khi vật XP chạm Player. Chưa tự quy định vật XP đã rơi có thay đổi giá trị nếu qua ngày World trước lúc nhặt.
- **[CHƯA CHỐT]** XP cơ sở của từng loại, tỷ lệ tăng phần trăm cụ thể, mốc ngày áp dụng lần tăng đầu, cách làm tròn và bảo vệ giới hạn số học. **Thời điểm cố định XP của vật đã rơi đã được chốt ở Q291: khi Zimbo chết**. Không coi công thức minh họa là quy tắc làm tròn đã chọn.
- **[TRẠNG THÁI]** Quyết định thiết kế GDD, chưa viết code/compile/test trong Unity, không sửa nhánh `main`.



#### Câu GDD Q291 — Giá trị XP đã rơi khi ngày World thay đổi

**[ĐÃ CHỐT — A: XP ĐƯỢC CHỐT THEO NGÀY ZIMBO CHẾT VÀ KHÔNG ĐỔI KHI NHẶT VỀ SAU, 04/11/2026]** Người dùng xác nhận nguyên văn: “GDD — Q291 — Giá trị XP đã rơi khi ngày World thay đổi: A. Theo ngày Zimbo chết; XP đã rơi giữ nguyên giá trị dù nhặt vào ngày nào”.

- **[THỜI ĐIỂM CỐ ĐỊNH GIÁ TRỊ]** Khi một Zimbo bị tiêu diệt, hệ thống xác định lượng XP dựa trên **loại Zimbo đó** và **mức XP đang áp dụng vào ngày World Zimbo chết** theo Q288–Q290. Lượng XP thuộc vật XP đã rơi được cố định tại thời điểm đó.
- **[XP ĐÃ RƠI KHÔNG TỰ TĂNG]** Dù Player để vật XP ngoài World qua nhiều ngày World rồi mới nhặt, **giá trị XP của vật đó không đổi**, không tính lại theo mức thưởng của ngày nhặt và không cộng thêm phần tăng theo ngày vừa trôi qua. Việc sang ngày World mới chỉ áp dụng mức thưởng cao hơn khi xác định XP rơi từ những Zimbo bị tiêu diệt vào ngày đó, không tăng các vật XP đã có.
- **[LƯU/LOAD VÀ CHẠM ĐỂ NHẬN]** Mỗi vật XP chưa nhặt giữ nguyên **giá trị XP đã chốt** khi Chunk unload/reload hoặc Save/Load cùng World (Q282), không tự biến mất theo thời gian (Q284) và không tự gộp (Q283). XP chỉ cộng khi vật XP chạm Player (Q281); các quy tắc xuyên vật cản và dừng hút ngoài phạm vi (Q285–Q286) giữ nguyên.
- **[TÁCH BIỆT CÔNG THỨC]** XP từ Zimbo tăng lũy tiến theo tỷ lệ phần trăm qua mỗi ngày World (Q290) nhưng **chỉ ảnh hưởng việc tạo giá trị XP cho lần tiêu diệt mới**. Quy luật này không thay đổi ngưỡng XP lên Level của Player (Q287).
- **[CHƯA CHỐT]** XP cơ sở theo từng loại Zimbo, tỷ lệ tăng cụ thể, mốc ngày đầu áp dụng, phương pháp làm tròn XP. **Xử lý XP vượt nhiều ngưỡng Level đã chốt tại Q293.** **Số vật XP đã chốt ở Q292: một vật cho mỗi Zimbo bị tiêu diệt.** Không tự thêm giới hạn thời gian sống hoặc điều chỉnh XP đã rơi khi đổi ngày.
- **[TRẠNG THÁI]** Đây chỉ là quyết định thiết kế GDD; chưa viết code, compile hay kiểm thử Unity. Không chỉnh gameplay hoặc nhánh `main`.



#### Câu GDD Q292 — Số vật XP rơi khi một Zimbo bị tiêu diệt

**[ĐÃ CHỐT — A: MỖI ZIMBO RƠI ĐÚNG MỘT VẬT XP CHỨA TOÀN BỘ XP, 04/11/2026]** Người dùng xác nhận nguyên văn: “GDD — Q292 — Số vật XP rơi khi một Zimbo bị tiêu diệt: A. Mỗi Zimbo rơi đúng một vật XP chứa toàn bộ lượng XP tương ứng”.

- **[SỐ VẬT XP MỖI ZIMBO]** Khi một Zimbo bị tiêu diệt, Zimbo đó tạo **đúng một vật XP** trên mặt đất, mang **toàn bộ giá trị XP thưởng đã tính cho lần tiêu diệt đó**. Không chia tổng XP của một Zimbo thành nhiều vật rơi riêng.
- **[GIÁ TRỊ XP]** XP được xác định từ loại Zimbo và mức thưởng theo ngày World của **thời điểm Zimbo chết** (Q288–Q291); vật XP đã rơi giữ nguyên giá trị qua những ngày tiếp theo, và cũng khi được lưu/khôi phục cùng World.
- **[KHỚP CƠ CHẾ CŨ]** Mỗi vật XP tồn tại riêng, không tự gộp với vật XP từ các Zimbo khác (Q283). Vật XP không tự biến mất theo thời gian (Q284); giữ qua Chunk unload/reload và Save/Load cùng World (Q282); khi ở trong phạm vi Player thì bay dần, xuyên vật cản, chỉ cộng XP khi chạm Player (Q281, Q285); khi ra ngoài phạm vi hút thì nằm lại tại vị trí hiện tại, đợi Player tới gần (Q286). Khi World kết thúc và dữ liệu World bị xóa theo luật đã chốt, XP chưa nhặt của World đó không chuyển sang World mới.
- **[KHÔNG SUY DIỄN]** Không suy từ quy tắc một vật XP mỗi Zimbo ra giá trị XP cố định chung cho mọi Zimbo, quy tắc làm tròn, hiệu ứng vật lý khi rơi, cách tối ưu bộ nhớ hoặc các quy tắc khác không được duyệt. **Luật nhận XP vượt nhiều ngưỡng Level đã chốt tại Q293:** lên tất cả Level đủ XP, tích lũy lượt chờ và giữ XP dư.
- **[TRẠNG THÁI]** Đây là thiết kế đã xác nhận, chưa viết code, compile hoặc test Unity; không sửa gameplay hay nhánh `main`.



#### Câu GDD Q293 — XP nhận được đủ để lên nhiều Level

**[ĐÃ CHỐT — A: LÊN LIÊN TIẾP MỌI LEVEL ĐỦ XP, TÍCH LŨY LƯỢT CHỌN NÂNG CẤP VÀ GIỮ XP DƯ, 04/11/2026]** Người dùng xác nhận nguyên văn: “GDD — Q293 — XP nhận được đủ để lên nhiều Level: A. Lên liên tiếp tất cả Level đủ điều kiện, cộng một lượt chọn nâng cấp đang chờ cho mỗi Level và giữ XP dư”.

- **[XỬ LÝ XP VƯỢT NHIỀU NGƯỠNG]** Khi một lần nhận XP (kể cả nhận trọn XP từ một vật XP theo Q292) đủ vượt qua nhiều ngưỡng lên Level, Player **lên liên tiếp toàn bộ số Level đủ điều kiện**. Không chỉ xử lý một Level rồi trì hoãn những Level tiếp theo trong khi đã đủ XP.
- **[XP DƯ KHÔNG MẤT]** Sau khi trừ lần lượt XP cần cho từng Level theo ngưỡng tăng % đã chốt ở Q287, **phần XP còn lại được giữ làm tiến trình lên Level kế tiếp**; không đặt XP về 0 hay bỏ qua XP thừa. Không tạo thêm XP hoặc lặp nhận XP từ cùng vật.
- **[LƯỢT NÂNG CẤP ĐANG CHỜ]** **Mỗi lần tăng một Level tạo thêm một lượt chọn nâng cấp đang chờ**, kể cả khi nhiều lần tăng Level diễn ra ngay trong cùng một lần nhận XP. Tất cả lượt được tích lũy, không mất lượt vì lên nhiều Level cùng lúc. Player sử dụng sau theo UI nâng cấp đã chốt (Q212, các câu liên quan); không tự buộc bật giao diện lựa chọn ngay giữa lúc chiến đấu.
- **[GIỮ GIỚI HẠN NÂNG CẤP ĐÃ CHỐT]** Cơ chế cộng lượt chờ **không bãi bỏ** quyết định Q256–Q258 về giới hạn 50 lần chọn thẻ thông thường, thẻ được cấu hình vô hạn hoặc quy tắc pool sau ngưỡng. Những giới hạn đó áp dụng **khi chọn loại thẻ hợp lệ cho từng lượt**, không làm mất các Level đã đạt hoặc XP dư theo Q293. Không tự sửa các trường hợp chưa duyệt của pool.
- **[GIỮ Q281–Q292]** XP chỉ được cộng khi vật XP chạm Player; mỗi Zimbo rơi đúng một vật chứa toàn bộ XP đã xác định khi Zimbo chết, và các quy tắc rơi/hút/lưu/không gộp/không tự mất theo thời gian vẫn giữ nguyên.
- **[CHƯA CHỐT]** XP cơ sở cần cho Level đầu, tỷ lệ tăng % cụ thể, cách làm tròn XP từng ngưỡng và kiểu số để chống tràn. **[ĐÃ CHỐT TẠI Q294]** Player không có giới hạn Level tối đa. Q293 không tự đặt ngưỡng Level hay mức XP mặc định.
- **[TRẠNG THÁI]** Chỉ chốt GDD; chưa triển khai code, compile hoặc kiểm thử Unity. Không thay đổi gameplay hoặc nhánh `main`.



#### Câu GDD Q294 — Giới hạn Level tối đa của Player

**[ĐÃ CHỐT — A: LEVEL PLAYER KHÔNG GIỚI HẠN, 04/11/2026]** Người dùng xác nhận nguyên văn: “GDD — Q294 — Giới hạn Level tối đa của Player: A. Không giới hạn Level. Player tiếp tục tích lũy XP và lên Level nếu đủ ngưỡng”.

- **[KHÔNG CÓ LEVEL TỐI ĐA TRONG GAMEPLAY]** Player **không bị giới hạn bởi một Level tối đa**. Khi tiếp tục nhận XP và tích lũy đủ ngưỡng cho Level kế tiếp, Player được lên Level tiếp, kể cả khi đã vượt Level 50 hoặc những mốc Level cao hơn. Không tự đặt trần Level gameplay nhằm cân bằng hay giới hạn tiến trình.
- **[XP VÀ LƯỢT NÂNG CẤP]** Ngưỡng XP để lên Level vẫn tăng theo phần trăm qua các Level (Q287), còn giá trị XP từ Zimbo vẫn theo loại và ngày World (Q288–Q292). Nếu một lần nhận XP đủ vượt nhiều Level, xử lý liên tiếp mọi Level đủ điều kiện, tích lũy lượt nâng cấp chờ tương ứng và bảo toàn XP dư (Q293).
- **[PHÂN BIỆT GIỚI HẠN 50 LẦN CHỌN THẺ]** Giới hạn cấu hình mặc định 50 lần chọn thẻ nâng cấp thông thường theo Q256–Q258 **không phải giới hạn Level**. Sau khi đạt ngưỡng lượt chọn thông thường, pool thẻ chuyển sang các loại thẻ được thiết lập vô hạn theo những quy tắc đã chốt; Player vẫn tiếp tục lên Level và nhận lượt chờ đúng hệ thống đã duyệt. Không tự sửa số giới hạn 50 hoặc quy tắc chọn thẻ từ kết luận không giới hạn Level.
- **[PHẠM VI KỸ THUẬT]** Khi triển khai cần chọn cách biểu diễn số Level và giá trị XP phù hợp để tránh tràn số hoặc sai lệch ở Level lớn; những biện pháp an toàn số học không được lặng lẽ biến thành giới hạn Level gameplay. Chưa chốt giá trị XP khởi điểm, tỷ lệ tăng cụ thể, cách làm tròn ngưỡng và chi tiết lưu dữ liệu Level lớn.
- **[TRẠNG THÁI]** Đây là thiết kế GDD đã chốt, chưa triển khai, compile hoặc kiểm thử trong Unity; không thay đổi gameplay hay nhánh `main`.



#### Câu GDD Q295 — Quy tắc làm tròn XP

**[ĐÃ CHỐT — A: LÀM TRÒN LÊN, 04/11/2026]** Người dùng xác nhận nguyên văn: “GDD — Q295 — Quy tắc làm tròn XP: A. Làm tròn lên”.

- **[NGƯỠNG XP LÊN LEVEL]** Khi áp dụng tỷ lệ tăng ngưỡng XP cần cho Level tiếp theo theo Q287 mà kết quả có phần thập phân, dùng làm tròn **lên số nguyên** (`ceil`); nếu đã là số nguyên thì giữ nguyên. Giữ cơ chế tăng ngưỡng theo tỷ lệ phần trăm qua từng Level, không tự chốt XP đầu hoặc phần trăm tăng.
- **[XP RƠI TỪ ZIMBO]** Giá trị XP thưởng tính từ loại Zimbo và ngày World theo Q288–Q290 cũng áp dụng làm tròn **lên số nguyên** khi có phần thập phân. Q290 vẫn yêu cầu tăng lũy tiến theo XP của ngày World trước. Giá trị XP thực tế của một vật XP được chốt tại thời điểm Zimbo chết (Q291), mỗi Zimbo rơi đúng một vật (Q292).
- **[VÍ DỤ]** 10,2 XP được tính thành 11 XP; 15 XP nguyên vẫn là 15 XP. Ví dụ chỉ làm rõ quy tắc làm tròn, không phải mức XP cân bằng đã được duyệt.
- **[BẢO TOÀN QUYẾT ĐỊNH]** Giữ nguyên Q281–Q294 về rơi/hút/lưu XP, lên nhiều Level liên tiếp, lượt nâng cấp chờ và XP dư; Level Player không có trần. Không tự quyết XP khởi điểm, tỷ lệ tăng, cách lưu số rất lớn hoặc thông số cân bằng khác.
- **[TRẠNG THÁI]** Chỉ chốt thiết kế GDD, chưa viết code, compile hay kiểm thử Unity; không sửa `main`.

#### Câu GDD Q296 — XP thưởng trong Blood Moon

**[ĐÃ CHỐT — A: KHÔNG CỘNG THÊM XP RIÊNG CHO BLOOD MOON, 04/11/2026]** Người dùng xác nhận nguyên văn: “GDD — Q296 — XP thưởng trong Blood Moon: A. Không cộng thêm XP”.

- **[KHÔNG CÓ BONUS XP BLOOD MOON]** Khi tiêu diệt Zimbo trong đêm Blood Moon, Player **không nhận hệ số nhân hoặc lượng XP thưởng cộng thêm chỉ vì sự kiện Blood Moon đang diễn ra**. Không thiết lập XP bonus riêng mặc định cho Blood Moon và không suy ra hệ số thưởng từ mức tăng HP/sát thương/tốc độ của Zimbo trong sự kiện.
- **[CÔNG THỨC XP VẪN GIỮ NGUYÊN]** XP rơi vẫn được xác định theo **loại Zimbo** (Q288) và **ngày World Zimbo chết** (Q289–Q291), với phần trăm tăng XP theo ngày lũy tiến từ ngày trước (Q290) và làm tròn lên số nguyên (Q295). Cùng một loại Zimbo và cùng ngày World sẽ có mức XP từ công thức chung như nhau, dù được tiêu diệt trong Blood Moon hay ngoài sự kiện; không phát sinh thưởng sự kiện riêng.
- **[KHOẢNH KHẮC XP ĐƯỢC CỐ ĐỊNH]** Mỗi Zimbo chết rơi đúng **một vật XP chứa toàn bộ XP tương ứng** (Q292); giá trị đó cố định khi Zimbo chết, không thay đổi sau khi Blood Moon kết thúc hoặc ngày World chuyển (Q291). Các quy tắc XP riêng vật, tồn tại qua Chunk unload và Save/Load, hút về Player/chạm mới nhận, không tự biến mất theo thời gian vẫn giữ nguyên (Q281–Q286).
- **[BLOOD MOON VẪN TĂNG ĐỘ KHÓ]** Không thay các quyết định tăng tần suất/số lượng Zimbo, những đợt spawn mạnh xen kẽ và buff HP/sát thương/tốc độ trong Blood Moon. Số lượng Zimbo đông hơn có thể tạo cơ hội thu thập nhiều vật XP hơn **do số Zimbo bị tiêu diệt nhiều hơn**, không phải mỗi Zimbo được thưởng thêm XP.
- **[TRẠNG THÁI]** Chỉ chốt thiết kế GDD, chưa triển khai/compile/kiểm thử trong Unity, không sửa gameplay hay nhánh `main`. Chưa chốt các giá trị XP cơ sở, tỷ lệ phần trăm tăng và thông số cân bằng.

#### Câu GDD Q297 — Cách tính tăng phần trăm ngưỡng XP lên Level

**[ĐÃ CHỐT — A: TĂNG LŨY TIẾN TRÊN NGƯỠNG XP CỦA LEVEL TRƯỚC, 04/11/2026]** Người dùng xác nhận nguyên văn: “GDD — Q297 — Cách tính tăng phần trăm ngưỡng XP lên Level: A. Tăng lũy tiến dựa trên ngưỡng XP Level trước”.

- **[CƠ SỞ TĂNG NGƯỠNG]** XP cần để Player từ Level hiện tại lên Level tiếp theo được tăng theo **tỷ lệ phần trăm tính trên ngưỡng XP cần cho lần lên Level trước**, không cộng một lượng XP cố định bằng tỷ lệ của ngưỡng ban đầu. Quy tắc này làm rõ Q287.
- **[CÔNG THỨC VÀ LÀM TRÒN]** Gọi `T(n)` là XP yêu cầu cho một lần lên Level, `r` là phần trăm tăng cấu hình trong Inspector, thì `T(n+1) = ceil(T(n) × (1 + r/100))`. Dùng **ngưỡng đã làm tròn lên của Level trước** làm cơ sở tính tiếp, đúng Q295. Ngưỡng khởi điểm và tỷ lệ phần trăm chưa được ấn định giá trị cân bằng; các giá trị này phải chỉnh được trong Inspector.
- **[VÍ DỤ MINH HỌA, KHÔNG PHẢI GIÁ TRỊ ĐÃ DUYỆT]** Với ngưỡng XP ban đầu 100 và tăng 10%: các ngưỡng liên tiếp là `100 → 110 → 121 → 134 → 148`. Ví dụ thể hiện cả hiệu ứng tăng lũy tiến và làm tròn lên sau từng Level.
- **[KHÔNG TRỘN HỆ THỐNG]** Q297 áp dụng cho **ngưỡng XP cần lên Level của Player**; quy tắc XP thưởng theo loại Zimbo và ngày World có công thức lũy tiến riêng theo Q288–Q290 và làm tròn lên Q295. Không tự gắn ngưỡng Level vào ngày World, Blood Moon hay Level Zimbo. Theo Q296, Blood Moon không tạo bonus XP riêng.
- **[GIỮ NGUYÊN]** Khi nhận XP đủ vượt nhiều ngưỡng, Player lên toàn bộ Level đủ điều kiện, tích lũy một lượt chọn nâng cấp chờ theo Level và giữ XP dư (Q293). Không giới hạn Level tối đa (Q294). Hệ thống vật XP, Save/Load và UI nâng cấp trước đó không đổi.
- **[CHƯA CHỐT]** Ngưỡng XP đầu tiên, phần trăm tăng thực tế, xử lý vượt khả năng lưu trữ số khi Level rất lớn. Không đặt trần Level gameplay vì giới hạn kỹ thuật.
- **[TRẠNG THÁI]** Đây là quyết định thiết kế GDD, chưa code/compile/test Unity; không sửa `main`.

#### Câu GDD Q298 — Tỷ lệ tăng XP theo ngày của từng loại Zimbo

**[ĐÃ CHỐT — A: MỘT TỶ LỆ TĂNG XP THEO NGÀY WORLD CHUNG CHO MỌI LOẠI ZIMBO, 04/11/2026]** Người dùng xác nhận nguyên văn: “GDD — Q298 — Tỷ lệ tăng XP theo ngày của từng loại Zimbo: A. Tỷ lệ chung cho mọi loại Zimbo”.

- **[TỶ LỆ CHUNG]** Mọi loại Zimbo dùng **cùng một tỷ lệ phần trăm tăng XP sau mỗi ngày World**. Tỷ lệ % tăng XP theo ngày này phải được cấu hình trong Unity Inspector và áp dụng nhất quán cho tất cả loại Zimbo; **không có tỷ lệ tăng theo ngày riêng tùy loại hoặc chế độ ghi đè riêng từng loại theo quyết định Q298**.
- **[XP CƠ SỞ RIÊNG THEO LOẠI]** Mỗi loại Zimbo vẫn có **giá trị XP cơ sở độc lập**, chỉnh được trong Inspector theo Q288. Tỷ lệ % chung không làm mọi loại thưởng lượng XP bằng nhau. Không tự chốt giá trị XP cơ sở hoặc phần trăm tăng cụ thể.
- **[TĂNG LŨY TIẾN VÀ LÀM TRÒN]** Với mỗi loại Zimbo `i`, gọi `X_i(d)` là XP thưởng đã làm tròn được áp dụng cho ngày World `d` và `r` là tỷ lệ % tăng XP chung, thì `X_i(d+1) = ceil(X_i(d) × (1 + r/100))`. Việc sử dụng giá trị XP đã tăng của ngày trước giữ Q290; làm tròn lên từng lần theo Q295. Đây là công thức mô tả quan hệ giữa các ngày liên tiếp, **không tự chốt số ngày bắt đầu tăng lần đầu**.
- **[VÍ DỤ MINH HỌA, KHÔNG PHẢI THÔNG SỐ CHỐT]** Nếu tỷ lệ chung 10% và hai loại có XP khởi điểm lần lượt 100 và 200, ở lần tăng đầu sẽ thành 110 và 220. Đây chỉ là ví dụ, không xác nhận XP gốc hoặc mức tăng thật.
- **[GIỮ NGUYÊN]** XP rơi được cố định theo loại Zimbo và ngày World khi Zimbo chết (Q291), mỗi Zimbo rơi đúng một vật XP chứa toàn bộ giá trị (Q292), Blood Moon không có bonus XP riêng (Q296). Quy luật ngưỡng XP lên Level của Player là hệ độc lập theo Q287/Q297, không dùng chung tỷ lệ % này trừ khi có quyết định rõ khác. Các luật vật XP Q281–Q286 giữ nguyên.
- **[TRẠNG THÁI]** Quyết định GDD, chưa viết code, compile hay kiểm thử trong Unity, không sửa `main`.

#### Câu GDD Q299 — Cách vật XP di chuyển khi được hút về Player

**[ĐÃ CHỐT — C: CÀNG GẦN PLAYER CÀNG NHANH, CHỈNH ĐƯỢC TRONG INSPECTOR, 04/11/2026]** Người dùng xác nhận nguyên văn: “GDD — Q299 — Cách vật XP di chuyển khi được hút về Player: C. Càng gần Player càng nhanh, chỉnh Inspector”.

- **[TỐC ĐỘ PHỤ THUỘC KHOẢNG CÁCH]** Khi vật XP ở trong phạm vi hút hợp lệ của Player, vật XP bay từ từ về Player. **Càng gần Player, tốc độ di chuyển về Player càng lớn**; vật ở xa di chuyển chậm hơn vật ở gần trong quá trình hút. Không áp một tốc độ cố định không phụ thuộc khoảng cách.
- **[TÙY CHỈNH INSPECTOR]** Cung cấp các thông số phù hợp để cân bằng tốc độ hút theo khoảng cách trong Unity Inspector, có Tooltip tiếng Việt. **Chưa chốt** tốc độ tối thiểu/tối đa, khoảng cách tham chiếu, đường cong/hàm chuyển đổi khoảng cách thành tốc độ hay giá trị mặc định. Không tự chọn công thức/curve duy nhất hoặc áp giới hạn Inspector tùy tiện khi ghi nhận GDD.
- **[PHẠM VI HÚT VÀ DỪNG]** Giữ Q281: vật XP chỉ bay về Player khi nằm trong phạm vi hút, phạm vi cấu hình trong Inspector và có thể tăng nhờ thẻ nâng cấp. Giữ Q286: khi Player ra xa khiến vật XP không còn trong phạm vi hút, vật **dừng tại chỗ**, chỉ tiếp tục bay khi Player lại ở trong phạm vi; không được tự thêm quán tính khiến vật tiếp tục bay ra ngoài phạm vi. Càng gần càng nhanh áp dụng trong trạng thái vật đang được hút.
- **[THU NHẬN VÀ TƯƠNG TÁC WORLD]** Vật XP chỉ cộng XP khi **chạm Player** (Q281), có thể hút **xuyên công trình/vật cản** (Q285), tồn tại riêng không tự gộp (Q283), không tự mất theo thời gian (Q284), và giữ qua Chunk unload cùng Save/Load trong cùng World (Q282). Giá trị XP được xác định tại lúc Zimbo chết (Q291) không thay đổi vì chuyển động hay thời điểm nhặt.
- **[TRẠNG THÁI]** Quyết định thiết kế GDD; chưa viết code, compile hay test Unity. Không thay đổi `main` hoặc những cơ chế XP đã chốt.

#### Câu GDD Q300 — Thời điểm bắt đầu tăng XP Zimbo theo ngày World

**[ĐÃ CHỐT — A: NGÀY WORLD THỨ NHẤT DÙNG XP CƠ SỞ, TĂNG TỪ NGÀY THỨ HAI, 04/11/2026]** Người dùng xác nhận nguyên văn: “GDD — Q300 — Thời điểm bắt đầu tăng XP Zimbo theo ngày World: A. Ngày World đầu tiên dùng XP cơ sở, bắt đầu tăng từ ngày thứ 2”.

- **[NGÀY ĐẦU TIÊN]** Vào **ngày World thứ nhất**, Zimbo bị tiêu diệt cho giá trị XP **cơ sở của chính loại Zimbo đó**, không áp trước một lần tăng % nào. XP cơ sở là tham số theo loại Zimbo chỉnh trong Unity Inspector (Q288); chưa chốt số cụ thể cho từng loại.
- **[LẦN TĂNG ĐẦU TIÊN]** Khi World chuyển sang **ngày thứ hai**, lần đầu tiên áp tỷ lệ phần trăm tăng XP theo ngày World. Những ngày tiếp theo tiếp tục tăng lũy tiến trên XP đã tăng của ngày liền trước theo Q290. Toàn bộ loại Zimbo dùng cùng một tỷ lệ % tăng XP theo ngày World (Q298); chưa chốt giá trị %.
- **[CÔNG THỨC THAM CHIẾU]** Với mỗi loại Zimbo `i`, gọi `B_i` là XP cơ sở và `r` là tỷ lệ tăng chung: `X_i(1) = B_i`; `X_i(d+1) = ceil(X_i(d) × (1 + r/100))` khi `d >= 1`. Theo Q295, giá trị tính cho mỗi ngày mới làm tròn lên số nguyên. Việc trình bày `X_i(1) = B_i` không tự chốt các XP cơ sở là số nguyên hay cách xác thực dữ liệu Inspector; các tham số cân bằng vẫn để cấu hình.
- **[CHỐT XP VẬT RƠI]** Zimbo chết vào ngày nào thì vật XP rơi chứa giá trị tính cho ngày đó và **giữ nguyên giá trị về sau**, kể cả qua ngày World mới, Chunk unload và Save/Load trong World (Q291–Q292, Q282). Việc ngày thứ hai bắt đầu tăng XP không tính lại các vật XP đã rơi trước đó.
- **[GIỮ HỆ THỐNG ĐÃ CHỐT]** Không thay quy tắc XP rơi, hút, tính ngưỡng Level hoặc tích lũy XP dư; Blood Moon không cộng thêm XP riêng (Q296). Không suy diễn một mốc ngày ngoài đời hoặc quy tắc thời gian khác từ lựa chọn này.
- **[TRẠNG THÁI]** Chỉ chốt thiết kế GDD; chưa triển khai, compile, kiểm thử trong Unity. Không sửa gameplay hay nhánh `main`.

#### Câu GDD Q301 — Hiển thị Level và XP trên HUD

**[ĐÃ CHỐT — B: LEVEL LUÔN HIỆN, THANH XP CHỈ HIỆN TẠM THỜI KHI NHẬN XP HOẶC LÊN LEVEL, 04/11/2026]** Người dùng xác nhận nguyên văn: “GDD — Q301 — Hiển thị Level và XP trên HUD: B. Level luôn hiện, thanh XP chỉ hiện tạm thời khi nhận XP hoặc lên Level”.

- **[LEVEL THƯỜNG TRỰC]** Trên HUD khi Player đang chơi World, **Level hiện tại của Player luôn được hiển thị** để người chơi theo dõi tiến trình. Không chọn phương án ẩn Level thường trực, chỉ xem trong menu. Cách bố trí, kiểu chữ/kích thước và định dạng số Level chưa chốt.
- **[THANH XP TẠM THỜI]** **Thanh tiến độ XP không hiển thị thường trực**. Thanh XP **xuất hiện tạm thời khi Player thực sự nhận XP hoặc lên Level**, rồi có thể ẩn khi không còn cần báo tiến trình. Việc một vật XP bắt đầu hút/bay về Player **không đồng nghĩa đã nhận XP**: XP chỉ được cộng khi vật chạm Player theo Q281. Quy tắc này không cản trở việc xem XP chi tiết trong menu nếu có thiết kế UI tương ứng.
- **[KHÔNG TỰ CHỐT CHI TIẾT CHƯA ĐƯỢC HỎI]** Chưa quyết định thời gian thanh XP tồn tại sau lần nhận XP cuối, có làm mới thời gian khi nhận liên tục hay không, kiểu animation/ẩn hiện, số XP chính xác có hiển thị kèm hay không, vị trí thanh trên màn hình và xử lý khi menu mở. Những chi tiết đó sẽ được chốt riêng nếu cần; không lấy một thời gian hiển thị mặc định làm quyết định thiết kế.
- **[GIỮ HUD TỐI GIẢN VÀ THÔNG BÁO NÂNG CẤP]** Phù hợp định hướng HUD tối giản §182: Level là chỉ số thường trực, thanh XP chỉ xuất hiện lúc có diễn biến liên quan. Giữ Q228: **biểu tượng nâng cấp kèm số lượt chờ chỉ hiển thị khi còn lượt chọn (> 0)**, không đồng nhất biểu tượng này với thanh XP hoặc bắt buộc mở UI nâng cấp khi lên Level. Giữ Q293 về nhận đủ XP để tăng nhiều Level và tích lũy mọi lượt nâng cấp đang chờ.
- **[TRẠNG THÁI]** Chỉ chốt thiết kế GDD; chưa triển khai code, compile hay kiểm thử trong Unity. Không thay đổi gameplay hoặc nhánh `main`.

#### Câu GDD Q302 — Cách hiển thị HP của Player trên HUD

**[ĐÃ CHỐT — A: LUÔN HIỂN THỊ THANH HP KÈM SỐ HP HIỆN TẠI VÀ HP TỐI ĐA, 04/11/2026]** Người dùng xác nhận nguyên văn: “GDD — Q302 — Cách hiển thị HP của Player trên HUD: A. Luôn hiển thị thanh HP kèm số HP hiện tại và tối đa”.

- **[HUD HP THƯỜNG TRỰC]** Trong khi Player đang chơi World, HUD **luôn hiển thị thanh HP** thể hiện lượng máu của Player. Không chỉ hiện thanh HP khi nhận sát thương, hồi máu hoặc gặp nguy hiểm.
- **[HIỂN THỊ HP BẰNG SỐ]** Đồng thời với thanh HP, HUD **luôn hiển thị số HP hiện tại và HP tối đa**. Thông tin số được cập nhật để phản ánh HP thực tế khi Player mất máu, được hồi máu hoặc MaxHP thay đổi theo những cơ chế đã chốt. Không chọn phương án giấu số HP chi tiết trừ lúc HP thay đổi hoặc chỉ xem trong menu.
- **[TƯƠNG THÍCH HUD TỐI GIẢN]** Đây là thành phần thông tin thiết yếu được duyệt cho HUD tối giản §182; không suy rộng thành toàn bộ chỉ số luôn hiện. Giữ Q301: Level luôn hiện, thanh XP chỉ xuất hiện tạm thời khi Player nhận XP hoặc lên Level. Giữ Q228: biểu tượng nâng cấp kèm số lượt chờ chỉ hiện khi có lượt.
- **[PHẠM VI CHƯA CHỐT]** Chưa quyết định vị trí/kích thước thanh HP, định dạng số chi tiết, màu sắc, hiệu ứng mất/hồi HP, thông báo HP thấp hoặc cách hiển thị HP trong các menu và cửa sổ chết/hồi sinh. Không tự áp thêm hành vi/cảnh báo hoặc sửa cơ chế máu trong gameplay.
- **[TRẠNG THÁI]** Quyết định thiết kế GDD; chưa code/compile/test Unity. Không thay đổi gameplay hay nhánh `main`.

#### Câu GDD Q303 — Hiển thị đói và khát trên HUD

**[ĐÃ CHỐT — D + GHI CHÚ ƯU TIÊN: CHỈ HIỆN HAI THANH ĐÓI/KHÁT, KHÔNG CÓ SỐ CHI TIẾT, 04/11/2026]** Người dùng trả lời nguyên văn: “GDD — Q303 — Hiển thị đói và khát trên HUD: D. Khác / Chưa quyết định” và ghi chú “chỉ hiện 2 thanh mà không có số chi tiết”. **Ghi chú tự do là quyết định cụ thể cần ưu tiên hơn nhãn D**; không ghi nhận chung là toàn bộ nội dung còn chưa chốt.

- **[THÀNH PHẦN HIỂN THỊ]** HUD chỉ hiển thị **hai thanh trạng thái** cho **đói** và **khát**. Hai thanh thể hiện mức trạng thái tương ứng để Player theo dõi trong khi chơi, không yêu cầu hiển thị bằng con số.
- **[KHÔNG CÓ SỐ CHI TIẾT TRÊN HUD]** Không hiển thị số đói/khát hiện tại, tối đa hoặc phần trăm bằng chữ kèm hai thanh HUD. Không áp dụng phương án Q303 A (hai thanh kèm số) hoặc tự thêm nhãn số. **Chưa có xác nhận rằng menu phải hoặc không được hiển thị số chi tiết**, nên không thêm quy tắc về menu từ câu này.
- **[THỜI ĐIỂM HIỂN THỊ]** Cách nói “chỉ hiện 2 thanh” trong ngữ cảnh lựa chọn hiển thị HUD được ghi nhận là **hai thanh đói và khát xuất hiện trên HUD khi Player chơi**, không yêu cầu cơ chế chỉ hiện thoáng qua lúc chỉ số thay đổi. Không tự quyết vị trí, kích thước, màu sắc, ngưỡng cảnh báo hay hiệu ứng.
- **[GIỮ NGUYÊN CÁC QUY TẮC ĐÃ CHỐT]** Giữ §182 HUD tối giản, Q301 Level luôn hiện và thanh XP tạm hiện khi nhận XP/lên Level, Q302 thanh HP **kèm số HP hiện tại và tối đa** luôn hiện, Q228 biểu tượng lượt chọn nâng cấp chỉ hiện khi có lượt. Lựa chọn không hiện số đói/khát **không thay đổi cách thể hiện HP đã chốt** hoặc tác động sinh tồn của đói/khát.
- **[TRẠNG THÁI]** Đây là quyết định thiết kế GDD, chưa code/compile/test Unity; không sửa nhánh `main`.

#### Câu GDD Q304 — Hiển thị vũ khí đang trang bị trên HUD

**[ĐÃ CHỐT — C: KHÔNG HIỂN THỊ THÔNG TIN VŨ KHÍ ĐANG TRANG BỊ THƯỜNG TRỰC TRÊN HUD, XEM TRONG INVENTORY, 04/11/2026]** Người dùng xác nhận nguyên văn: “GDD — Q304 — Hiển thị vũ khí đang trang bị trên HUD: C. Không hiện thường trực, xem trong Inventory”.

- **[HUD KHÔNG HIỆN VŨ KHÍ THƯỜNG TRỰC]** Khi Player đang chơi World, HUD **không hiển thị thường trực biểu tượng hay tên của vũ khí đang trang bị**. Không bổ sung riêng một vùng thông tin vũ khí luôn hiện trên màn hình chỉ để nhắc lại vũ khí đang cầm.
- **[TRA CỨU TRONG INVENTORY]** Khi muốn xem thông tin vũ khí đang trang bị, Player **mở Inventory** để kiểm tra. Quyết định này không thay đổi quyền trang bị, cầm hoặc sử dụng vũ khí đang có, và không tự bổ sung cách sắp xếp ô đồ, bố cục Inventory hoặc thao tác đổi vũ khí.
- **[GIỮ RANH GIỚI QUYẾT ĐỊNH]** Q304 chỉ chốt **việc hiển thị thường trực thông tin vũ khí đang cầm**, không phải quyết định về hiển thị đạn, crosshair, thanh công cụ, thông báo đổi trang bị hoặc hiệu ứng chiến đấu. Các thành phần khác chưa duyệt không tự bị ẩn/hiện theo suy diễn từ lựa chọn này.
- **[PHÙ HỢP HUD TỐI GIẢN]** Giữ §182 HUD tối giản, Q301 Level luôn hiển thị còn thanh XP xuất hiện tạm thời, Q302 thanh HP kèm HP hiện tại/tối đa luôn hiện, Q303 chỉ có hai thanh đói và khát không kèm số, và Q228 biểu tượng lượt nâng cấp đang chờ chỉ hiện khi có lượt. Không thay bất kỳ lựa chọn đã chốt nào trong các mục đó.
- **[TRẠNG THÁI]** Chỉ là quyết định thiết kế GDD. Chưa code, compile hoặc kiểm thử Unity; không thay đổi gameplay hoặc nhánh `main`.

#### Câu GDD Q305 — Thời gian hiển thị thanh XP trên HUD

**[ĐÃ CHỐT — A: LÀM MỚI THỜI GIAN HIỂN THỊ SAU MỖI LẦN NHẬN XP HOẶC LÊN LEVEL; THỜI LƯỢNG CHỈNH INSPECTOR, 04/11/2026]** Người dùng xác nhận nguyên văn: “GDD — Q305 — Thời gian hiển thị thanh XP trên HUD: A. Làm mới thời gian sau mỗi lần nhận XP hoặc lên Level, thời lượng chỉnh Inspector”.

- **[CƠ CHẾ HIỆN TẠM THỜI]** Theo Q301, thanh tiến độ XP không luôn hiện trên HUD mà xuất hiện khi Player **nhận XP thực sự** hoặc **lên Level**. Khi sự kiện kích hoạt xảy ra, thanh XP được hiển thị và bộ đếm thời gian hiện được đặt lại từ đầu, thay vì tiếp tục thời gian còn lại của lần kích hoạt cũ.
- **[NHẬN XP LIÊN TỤC]** Mỗi lần Player nhận XP hoặc lên Level trong lúc thanh đang hiện đều **làm mới toàn bộ khoảng thời gian hiển thị**, bảo đảm thanh không biến mất giữa một chuỗi nhận XP liên tục. Khi không có lần nhận XP hoặc lên Level mới và thời lượng đã kết thúc, thanh được ẩn. Một lần nhận XP có thể đồng thời tạo sự kiện lên Level; không cần mặc định cộng dồn thời gian, chỉ đặt lại bộ đếm.
- **[THAM SỐ INSPECTOR]** **Thời lượng hiển thị thanh XP** là tham số chỉnh được trong Unity Inspector với Tooltip tiếng Việt. Chưa chọn số giây mặc định, animation hiện/ẩn, lựa chọn thời gian thực hay thời gian World/Pause, vị trí hiển thị hoặc cách trình bày số XP trên thanh. Không tự áp giới hạn Inspector tùy tiện.
- **[PHÂN BIỆT HÚT VÀ NHẬN XP]** Vật XP bắt đầu bay vào Player không phải sự kiện cộng XP; theo Q281, XP chỉ cộng khi vật XP chạm Player. Không làm mới thời gian chỉ vì vật đang nằm trong phạm vi hút hoặc đang bay; điều kiện kích hoạt được chốt là **nhận XP hoặc lên Level**.
- **[GIỮ NGUYÊN HUD]** Giữ Q301 Level thường trực và thanh XP tạm thời; Q302 thanh HP và số HP hiện tại/tối đa thường trực; Q303 chỉ hai thanh đói/khát không số; Q304 không hiện vũ khí thường trực, xem Inventory; Q228 biểu tượng lượt nâng cấp khi có lượt. Q293 lên nhiều Level từ một lần nhận XP và giữ lượt chờ vẫn áp dụng.
- **[TRẠNG THÁI]** Mới chốt GDD, chưa code/compile/test Unity; không sửa gameplay hoặc nhánh `main`.

#### Câu GDD Q306 — Thông tin số trên thanh XP tạm thời của HUD

**[ĐÃ CHỐT — B: HIỂN THỊ XP HIỆN TẠI / XP CẦN ĐỂ LÊN LEVEL TIẾP THEO, 04/11/2026]** Người dùng xác nhận nguyên văn: “GDD — Q306 — Thông tin số trên thanh XP tạm thời của HUD: B. Hiển thị XP hiện tại / XP yêu cầu lên Level tiếp theo”.

- **[THÔNG TIN HIỂN THỊ]** Mỗi khi thanh XP tạm thời hiện trên HUD, thanh phải **đi kèm hai số** thể hiện **XP Player đang tích lũy hướng tới Level tiếp theo** và **ngưỡng XP phải đạt để lên Level kế tiếp**, theo dạng `XP hiện tại / XP yêu cầu` (ví dụ minh họa `150 / 300 XP`). Không chỉ hiện đồ họa thanh không số (Q306 A), cũng không thay số XP bằng phần trăm duy nhất (Q306 C).
- **[CƠ SỞ DỮ LIỆU]** Tử số phản ánh lượng XP đã nhận và còn tích lũy trong tiến trình của Level hiện tại; mẫu số phản ánh ngưỡng XP của **Level kế tiếp** theo Q287/Q297 và làm tròn theo Q295. Không dùng XP tổng cộng của toàn World hoặc XP đang bay trên mặt đất làm tử số. Theo Q281, XP chỉ được cộng khi vật XP chạm Player.
- **[LÊN NHIỀU LEVEL]** Giữ Q293: khi một lần nhận XP đủ vượt nhiều ngưỡng, Player tăng tất cả Level đủ điều kiện, tích lũy các lượt chọn nâng cấp chờ và giữ XP dư. Thanh XP cùng cặp số phải **phản ánh Level sau khi đã xử lý các lần tăng Level**: tử số là XP dư hướng tới Level kế, mẫu số là ngưỡng yêu cầu tiếp theo; không để hiện một tiến trình cũ đã bị vượt.
- **[QUY TẮC ẨN HIỆN]** Giữ Q301 và Q305: thanh XP chỉ hiện tạm khi thực sự nhận XP hoặc lên Level; mỗi sự kiện này làm mới thời gian hiển thị điều chỉnh trong Inspector. Hai số XP là **thành phần của thanh XP tạm thời**, không bắt buộc hiển thị thường trực khi thanh XP đang ẩn. Level của Player vẫn hiện thường trực (Q301).
- **[PHẠM VI CHƯA CHỐT]** Chưa chốt kiểu font/vị trí số XP trên hoặc bên cạnh thanh, hiệu ứng số chạy, thời gian hiển thị mặc định, cách rút gọn số cực lớn, hoặc thông tin XP nào được xem ở các menu. Không tự thêm giới hạn Level trái Q294.
- **[GIỮ HUD]** Giữ §182 HUD tối giản, Q302 HP kèm số luôn hiển thị, Q303 hai thanh đói/khát không số, Q304 không hiển thị thông tin vũ khí đang cầm thường trực và Q228 biểu tượng nâng cấp kèm lượt chờ chỉ khi có lượt.
- **[TRẠNG THÁI]** Đây là quyết định GDD; chưa triển khai code, compile hoặc kiểm thử Unity. Không sửa nhánh `main`.


#### Câu GDD Q307 — Hiển thị số lượng đạn trên HUD

**[ĐÃ CHỐT — A: LUÔN HIỂN THỊ SỐ ĐẠN KHI PLAYER CẦM SÚNG, 04/11/2026]** Người dùng xác nhận nguyên văn: “GDD — Q307 — Hiển thị số lượng đạn trên HUD: A. Luôn hiển thị số đạn khi cầm súng”.

- **[HIỂN THỊ THƯỜNG TRỰC]** Khi Player đang trang bị **súng**, HUD luôn hiển thị **số viên đạn hiện có trong băng / sức chứa tối đa của băng**. Số liệu phải phản ánh trạng thái băng đạn hiện hành của khẩu súng đang cầm; không chỉ xuất hiện thoáng qua khi bắn, nạp đạn hoặc đổi súng. Ví dụ định dạng minh họa: `7 / 12` (không phải số liệu cân bằng đã chốt).
- **[PHẠM VI ÁP DỤNG]** Chỉ khẳng định hiển thị khi **đang cầm súng**. Q307 không buộc hiện số đạn khi cầm Bat/vũ khí cận chiến hoặc không cầm súng; không tự tạo trường “đạn dự trữ” hay giá trị vô hạn. Cách xử lý loại vũ khí không có băng đạn, định dạng đạn dự trữ (nếu về sau có), vị trí và hình thức trình bày chưa được quyết định ở câu này.
- **[KHÔNG MÂU THUẪN Q304]** Q304 chỉ loại **tên/biểu tượng vũ khí đang trang bị** khỏi HUD thường trực và chuyển thông tin vũ khí sang Inventory; **số đạn là thông tin chiến đấu độc lập**, được Q307 cho phép hiển thị thường trực khi cầm súng.
- **[ĐỒNG BỘ THÔNG TIN]** Khi triển khai về sau, số đạn phải cập nhật theo dữ liệu thực tế của súng đang cầm (bắn, nạp, đổi súng và Load). Không thay đổi cơ chế nạp thủ công, trạng thái băng đạn riêng từng WeaponData hoặc Shotgun nạp từng viên đã ghi nhận trong hồ sơ kỹ thuật; Q307 chỉ quyết định HUD, không phải yêu cầu sửa gameplay.
- **[GIỮ NGUYÊN HUD]** §182 HUD tối giản, Q301 Level thường trực/thanh XP tạm hiện, Q302 HP với số hiện tại/tối đa, Q303 hai thanh đói/khát không số, Q228 biểu tượng lượt nâng cấp đang chờ, Q305–Q306 bộ đếm và số XP giữ nguyên.
- **[TRẠNG THÁI]** Đã chốt thiết kế GDD; chưa viết code, compile hoặc test Unity cho HUD số đạn. Không sửa `main`.


#### Câu GDD Q308 — Hiển thị giờ World trên HUD

**[ĐÃ CHỐT — A, 04/11/2026]** Người dùng xác nhận: “GDD — Q308 — Hiển thị giờ World trên HUD: A. Luôn hiển thị giờ:phút cùng ngày/tháng”.

- **[HIỂN THỊ]** HUD trong World luôn thể hiện **giờ:phút (HH:MM)** cùng **ngày/tháng World**; không cần mở menu mới thấy giờ. Dùng thời gian nội bộ World, không dùng giờ thật trên máy.
- **[QUY TẮC THỜI GIAN]** World mới khởi đầu 06:00 ngày 01/01/2050; World đã lưu tiếp tục thời gian đã lưu, đồng bộ thay đổi ngày/tháng theo lịch Gregorian. Không thay quy luật ngày/đêm, lịch hoặc Blood Moon đã chốt.
- **[RANH GIỚI]** Q308 không tự quyết hiển thị năm, giây, vị trí trên HUD, phông chữ hoặc biểu tượng. Việc hiển thị năm được chốt riêng ở Q309 bên dưới.
- **[TRẠNG THÁI]** Đã chốt thiết kế, chưa triển khai/compile/test Unity; không sửa `main`.

#### Câu GDD Q309 — Hiển thị năm trên HUD

**[ĐÃ CHỐT — A, 04/11/2026]** Người dùng xác nhận: “GDD — Q309 — Hiển thị năm trên HUD: A. Luôn hiện ngày/tháng/năm và giờ:phút”.

- **[HIỂN THỊ ĐẦY ĐỦ]** HUD luôn hiển thị **ngày, tháng, năm và giờ:phút** của World. Ví dụ cách trình bày minh họa `01/01/2050 — 06:00`; yêu cầu chốt là đủ bốn thông tin, chưa ấn định vị trí, font, dấu phân cách, màu hoặc cách bố trí.
- **[ĐỒNG BỘ WORLD]** Ngày/tháng/năm tiến theo lịch Gregorian đã chốt, kể cả năm nhuận; khi Save/Load phải hiển thị thời gian của World được khôi phục. Không hiển thị theo ngày/giờ thật của máy. Q309 bổ sung năm vào Q308, không loại bỏ bất kỳ thành phần thời gian nào.
- **[TRẠNG THÁI]** Đã chốt GDD, chưa code/compile/test Unity; không sửa `main`.

#### Câu GDD Q310 — Hiển thị số tiền trên HUD

**[ĐÃ CHỐT — A, 04/11/2026]** Người dùng xác nhận nguyên văn: “GDD — Q310 — Hiển thị số tiền trên HUD: A. Luôn hiển thị số tiền hiện có”.

- **[HIỂN THỊ THƯỜNG TRỰC]** HUD hiển thị **số tiền hiện có của Player** khi đang chơi World, không chỉ hiện tạm lúc nhận hoặc tiêu tiền, và không đòi mở Inventory hay giao diện Reroll/hồi sinh để biết số dư.
- **[ĐỒNG BỘ SỐ DƯ]** Số tiền HUD phản ánh số dư thực tế của Player khi biến động do thẻ Nhận tiền, Reroll mua thêm, hồi sinh bằng tiền hoặc nguồn thu/chi hợp lệ khác nếu được quyết định trong tương lai. Q310 không tạo ra nguồn tiền mới, giá giao dịch mới hoặc luật cộng/trừ tiền mới.
- **[RANH GIỚI]** Chưa chốt tên/biểu tượng tiền, vị trí số tiền, định dạng rút gọn số lớn, thông báo +/− khi giao dịch hoặc số tiền được giữ/mất khi World kết thúc. Giữ §182 HUD tối giản, Q301–Q309 và toàn bộ cơ chế tiền đã chốt tại Q263–Q277.
- **[TRẠNG THÁI]** Chỉ chốt thiết kế GDD, chưa code, compile, test Unity cho hiển thị tiền; không sửa `main`.


#### Câu GDD Q311 — Nguồn kiếm tiền trong World

**[ĐÃ CHỐT — D: THẺ NHẬN TIỀN, ZIMBO VÀ LOOT, 04/11/2026]** Người dùng xác nhận nguyên văn: “GDD — Q311 — Nguồn kiếm tiền trong World: D. Thẻ Nhận tiền, Zimbo và Loot”.

- **[BA NGUỒN NHẬN TIỀN]** Player có thể kiếm tiền thông qua (1) **chọn thẻ Nhận tiền** trong hệ thống lựa chọn nâng cấp, (2) **tiền nhận được từ Zimbo**, và (3) **tiền tìm thấy khi Loot** trong World. Không giới hạn nguồn tiền chỉ ở thẻ nâng cấp. Nguồn Loot tuân phạm vi vật chứa/đối tượng Loot của game, không mặc định tất cả vật thể đều có tiền.
- **[THẺ NHẬN TIỀN]** Thẻ Nhận tiền tiếp tục là một loại thẻ trong pool nâng cấp, áp dụng luật độ hiếm/theo phiên bản và IsUnlimited đã chốt. Q311 không thay cách roll, chọn hoặc nhận thẻ.
- **[ZIMBO VÀ LOOT]** Q311 xác nhận **nguồn** tiền, nhưng **chưa xác nhận** cơ chế thu từ Zimbo (vật tiền rơi và nhặt thủ công/tự hút hay được cộng thẳng), tỷ lệ Zimbo cho tiền, lượng tiền theo loại/ngày, vật chứa Loot nào có tiền và xác suất/số lượng tiền trong Loot. Không mặc định Zimbo luôn rơi tiền, tiền gộp chung với vật XP hay sử dụng quy tắc hút XP cho tiền khi chưa chốt.
- **[HIỂN THỊ VÀ SỬ DỤNG]** Số dư từ cả ba nguồn phải phản ánh trên HUD thường trực theo Q310 khi Player **thực sự nhận** tiền. Tiền dùng cho mua Reroll và hồi sinh theo Q263–Q277; không tạo thêm công dụng mới.
- **[SAVE/LOAD]** Thiết kế nguồn tiền mới không tự quyết cách giữ/mất tiền khi chết, World kết thúc, hoặc chi tiết Save/Load từng vật tiền chưa thu. Giữ các luật World và Save đã chốt, nhưng các luật riêng cho tiền còn chưa xác định phải được làm rõ khi thiết kế.
- **[TRẠNG THÁI]** Chỉ chốt GDD, chưa có code/compile/test Unity cho ba nguồn tiền; không sửa nhánh `main` hoặc cơ chế XP/Loot hiện tại.


#### Câu GDD Q312 — Cách nhận tiền từ Zimbo

**[ĐÃ CHỐT — B: TIỀN RƠI TRÊN MẶT ĐẤT, PLAYER CHỦ ĐỘNG NHẶT, 04/11/2026]** Người dùng xác nhận nguyên văn: “GDD — Q312 — Cách nhận tiền từ Zimbo: B. Tiền rơi, Player chủ động nhặt”.

- **[VẬT TIỀN RƠI]** Khi Zimbo bị tiêu diệt và có tiền thưởng theo nguồn tiền đã chốt Q311, **tiền xuất hiện trên mặt đất để Player nhặt**; không cộng tự động vào ví khi Zimbo chết. Player phải **chủ động thực hiện việc nhặt tiền** mới nhận được số tiền tương ứng.
- **[KHÔNG TỰ HÚT]** Khác với **vật XP của Zimbo** đã chốt Q281/Q299 (được hút về Player trong phạm vi và chỉ cộng XP khi chạm), **vật tiền không tự hút về Player** chỉ vì Player tiến lại gần. Q312 không sửa bất cứ cơ chế XP nào.
- **[CẬP NHẬT TIỀN HUD]** Theo Q310, HUD luôn hiển thị số tiền hiện có; khoản tiền từ Zimbo chỉ cộng vào số dư **khi nhặt thành công**, không phải lúc vật tiền rơi.
- **[CHƯA CHỐT]** Thao tác nhặt cụ thể (phím tương tác hoặc cách chủ động khác), phạm vi nhặt, số vật tiền rơi mỗi Zimbo, xác suất xuất hiện, số tiền nhận theo loại Zimbo/ngày, lưu và khôi phục vật tiền khi Chunk unload hoặc Save/Load, xử lý túi đồ, hiển thị và hiệu ứng của vật tiền. Không đồng nhất tiền với vật XP; không mặc định mọi Zimbo đều chắc chắn có tiền.
- **[PHẠM VI VÀ TRẠNG THÁI]** Q312 chỉ áp dụng cho tiền rơi **từ Zimbo**, chưa quyết quy trình nhận tiền trong Loot hoặc thẻ Nhận tiền. Quyết định mới ở mức GDD, **chưa code/compile/test Unity**; không thay đổi nhánh `main`.


#### Câu GDD Q313 — Xác suất và lượng tiền rơi từ Zimbo

**[ĐÃ CHỐT — B + GHI CHÚ, 04/11/2026]** Người dùng trả lời nguyên văn:

> GDD — Q313 — Xác suất rơi tiền từ Zimbo: B. Mỗi loại Zimbo có tỷ lệ rơi tiền riêng, chỉnh Inspector  
> Ghi chú: và tiền rơi ra cũng random trong q khoảng

- **[XÁC SUẤT RIÊNG THEO LOẠI]** Mỗi loại Zimbo có **tỷ lệ xác suất rơi tiền riêng**, cấu hình trong **Unity Inspector**. Không dùng một tỷ lệ chung bắt buộc cho tất cả loại Zimbo, cũng không coi mọi Zimbo chắc chắn rơi tiền. Khi Zimbo bị tiêu diệt, hệ thống kiểm tra xác suất của loại tương ứng để quyết định có rơi tiền hay không.
- **[SỐ TIỀN NGẪU NHIÊN]** Ghi chú trực tiếp yêu cầu **số tiền rơi được lấy ngẫu nhiên trong một khoảng giá trị**, không phải mỗi lần cố định một số tiền. Cần có hai mốc giới hạn dưới/trên (Min/Max) để cân chỉnh khoảng tiền trong Inspector theo quy tắc cấu hình của dự án. Chưa chốt con số Min/Max, phân phối xác suất trong khoảng, cách làm tròn, và **khoảng tiền có riêng theo loại Zimbo hay dùng chung**; không tự ấn định những chi tiết này. Giữ nguyên văn “q khoảng” trong trích dẫn để không làm sai nguồn, hiểu ý tối thiểu là có một khoảng ngẫu nhiên.
- **[TIỀN RƠI VÀ NHẶT]** Nếu kiểm tra tỷ lệ cho kết quả có tiền, vật tiền rơi trên mặt đất và **Player chủ động nhặt** theo Q312. **Không hút tự động** như XP Q281/Q299, không cộng tiền ngay khi Zimbo chết; HUD số tiền Q310 chỉ đổi khi thực sự nhận được tiền. Số vật tiền ứng với một lần rơi chưa được chốt.
- **[KHÔNG ĐỔI XP/LOOT]** XP từ Zimbo vẫn rơi một vật XP có cơ chế hút riêng và tính theo loại/ngày World (Q288–Q300). Q313 không quyết định lượng tiền nhận từ thẻ Nhận tiền hay Loot; không áp tự động công thức tăng XP theo ngày cho tiền.
- **[TRẠNG THÁI]** Chỉ chốt thiết kế GDD; chưa có code, compile hoặc kiểm thử Unity. Không sửa `main`.


#### Câu GDD Q314 — Khoảng tiền rơi theo từng loại Zimbo

**[ĐÃ CHỐT — B: MỘT KHOẢNG MIN/MAX TIỀN CHUNG CHO TẤT CẢ LOẠI ZIMBO, 04/11/2026]** Người dùng xác nhận nguyên văn: “GDD — Q314 — Khoảng tiền rơi theo từng loại Zimbo: B. Một khoảng Min/Max chung”.

- **[MIN/MAX CHUNG]** Khi một Zimbo đạt điều kiện rơi tiền, **số tiền thưởng được chọn ngẫu nhiên trong một khoảng Min/Max chung** áp dụng cho **tất cả loại Zimbo**. Hai mốc Min và Max phải chỉnh được trong Unity Inspector theo nguyên tắc cấu hình GDD. Không cấu hình Min/Max riêng theo từng loại Zimbo.
- **[PHÂN BIỆT VỚI XÁC SUẤT]** Giữ Q313: **tỷ lệ xác suất rơi tiền là thông số riêng của từng loại Zimbo**, chỉnh trong Inspector. Q314 chỉ thống nhất khoảng **lượng tiền**, không thống nhất xác suất rơi. Vì vậy cùng một khoảng tiền chung có thể được dùng khi những loại Zimbo khác nhau rơi tiền.
- **[RANH GIỚI]** Chưa chốt giá trị số Min/Max, cách phân phối giá trị ngẫu nhiên trong khoảng và quy tắc làm tròn; không tự tạo hệ số tiền theo loại Zimbo hoặc tăng tiền theo ngày World. Khi tiền rơi thì giữ Q312: vật tiền nằm trên mặt đất, Player chủ động nhặt mới cộng vào số dư thường trực của HUD theo Q310. Không thay quyết định về ba nguồn tiền Q311.
- **[TRẠNG THÁI]** Quyết định GDD; chưa code, compile hoặc kiểm thử Unity cho tiền rơi. Không thay đổi nhánh `main`.


#### Câu GDD Q315 — Tiền chưa nhặt khi Chunk unload hoặc Save/Load

**[ĐÃ CHỐT — A: GIỮ NGUYÊN QUA CHUNK UNLOAD VÀ SAVE/LOAD, 04/11/2026]** Người dùng xác nhận nguyên văn: “GDD — Q315 — Tiền chưa nhặt khi Chunk unload hoặc Save/Load: A. Giữ nguyên qua Chunk unload và Save/Load”.

- **[BẢO TOÀN TRẠNG THÁI VẬT TIỀN]** Các vật tiền đã rơi từ Zimbo nhưng **Player chưa nhặt** phải được giữ lại trong **World hiện tại** khi Chunk chứa vật tiền unload/reload hoặc khi Save/Load. Khi Chunk được load trở lại hay World được tải từ Save, vật tiền vẫn tồn tại với **vị trí và số tiền tương ứng**; không xóa, không tự chuyển vào ví, không cho nhận trùng tiền.
- **[QUY TẮC NHẶT]** Giữ Q312: Player phải chủ động nhặt vật tiền mới cộng số tiền vào ví và cập nhật HUD Q310. XP tiếp tục có quy tắc giữ qua Chunk unload/Save/Load riêng tại Q282; Q315 **không áp dụng tự hút XP cho tiền** hoặc sửa cơ chế XP.
- **[RANH GIỚI WORLD]** Quy tắc bảo toàn chỉ áp dụng trong **cùng World**. Khi lượt World kết thúc và Save World cũ bị xóa theo Q267–Q268, không chuyển vật tiền chưa nhặt sang World mới. Chưa quyết thời hạn tồn tại theo thời gian World của vật tiền, nếu có; Q315 không mặc nhiên cấm mọi cơ chế dọn vật tiền theo thời gian.
- **[KHÔNG ĐỔI NGUỒN TIỀN]** Q313 giữ xác suất rơi riêng theo loại Zimbo; Q314 giữ Min/Max tiền chung; Q311 giữ ba nguồn tiền là thẻ Nhận tiền, Zimbo và Loot. Q315 chưa quyết cách lưu tiền phát sinh trong Loot, thao tác/phím nhặt hay số vật tiền rơi.
- **[TRẠNG THÁI]** Quyết định thiết kế GDD, chưa triển khai code hoặc test Unity. Không sửa nhánh `main`.


#### Câu GDD Q316 — Thời gian tồn tại của tiền rơi chưa nhặt

**[ĐÃ CHỐT — B + GHI CHÚ 60 GIÂY, ĐÍNH CHÍNH LỰA CHỌN A TRƯỚC ĐÓ, 04/11/2026]**

- **[LỊCH SỬ ĐƯỢC GIỮ NGUYÊN]** Trong cùng cuộc trò chuyện, người dùng **đầu tiên chọn A**: “GDD — Q316 — Thời gian tồn tại của tiền rơi chưa nhặt: A. Không tự mất, tồn tại đến khi nhặt hoặc World kết thúc”. Sau đó người dùng **đính chính Q316 thành B**, với nguyên văn: “GDD — Q316 — Thời gian tồn tại của tiền rơi chưa nhặt: B. Tự mất sau một khoảng thời gian chỉnh trong Inspector” và ghi chú “60s”. **Lựa chọn B mới nhất thay thế A**, không tạo mã câu khác.
- **[THỜI HẠN]** Tiền rơi trên mặt đất do Zimbo tạo ra **tự biến mất khi đã tồn tại đủ thời lượng cấu hình** mà Player chưa nhặt. **Thời lượng mặc định ban đầu là 60 giây** theo ghi chú của người dùng; phải cho phép điều chỉnh tham số thời lượng này trong **Unity Inspector** với Tooltip tiếng Việt. Không hard-code cố định 60 giây. Khi được nhặt trước hạn, vật tiền bị thu và giá trị tương ứng được cộng vào số dư theo Q312/Q310; nếu hết hạn khi chưa nhặt, vật tiền mất mà không cộng vào ví.
- **[KẾT HỢP Q315]** Q315 vẫn giữ nguyên: vật tiền chưa nhặt và **chưa bị xóa theo thời hạn** phải được bảo toàn qua Chunk unload/reload và Save/Load trong cùng World, bao gồm giá trị và trạng thái cần thiết để duy trì luật hết hạn. Q316 **không** có nghĩa vật tiền được giữ vĩnh viễn; việc Save/Load không được tự sinh thêm tiền. Cách **đồng hồ 60 giây vận hành khi Chunk unload, World Pause và khi thoát game** (tiếp tục đếm hay tạm dừng) **chưa được chốt**; không tự mặc định reset hoặc tiếp tục bằng thời gian thực.
- **[GIỮ CÁC QUYẾT ĐỊNH]** Q313 giữ xác suất rơi tiền riêng theo loại Zimbo, Q314 giữ chung khoảng Min/Max số tiền, Q312 nhặt chủ động và không tự hút như XP, Q310 HUD số dư, Q311 ba nguồn tiền. Q284 về vật XP không tự mất theo thời gian **không áp dụng cho vật tiền**. Không tự mở rộng thời hạn này sang tiền tìm trong Loot nếu chưa có quyết định riêng.
- **[TRẠNG THÁI]** Đã chốt quyết định GDD, **chưa triển khai code, compile hoặc kiểm thử Unity**. Không sửa nhánh `main`.


#### Câu GDD Q317 — Bộ đếm thời gian tồn tại của tiền rơi khi Chunk unload

**[ĐÃ CHỐT — B: TIẾP TỤC ĐẾM THEO THỜI GIAN WORLD KHI CHUNK UNLOAD, 04/11/2026]** Người dùng xác nhận nguyên văn: “GDD — Q317 — Bộ đếm 60 giây khi Chunk unload: B. Tiếp tục đếm theo thời gian World khi Chunk unload”.

- **[CHUNK UNLOAD KHÔNG LÀM DỪNG ĐẾM]** Tiền do Zimbo rơi đang nằm trên mặt đất và chưa được nhặt **tiếp tục tính thời gian tồn tại trong lúc Chunk chứa nó unload**. Sự tiến triển của bộ đếm bám theo **thời gian World đang chạy**. Đến hạn thì vật tiền hết hiệu lực và không còn xuất hiện khi Chunk load lại, kể cả khi Player không ở gần Chunk.
- **[KẾT HỢP Q316]** Thời hạn mặc định của vật tiền là **60 giây**, cho phép chỉnh trong Unity Inspector (Q316 B, thay thế lựa chọn Q316 A cũ). Việc Chunk unload và reload **không đặt lại bộ đếm** về đủ 60 giây, không kéo dài tuổi thọ vật tiền. Nếu vật tiền hết hạn khi Chunk unload, khi quay lại không có vật tiền để nhặt, cũng không được cộng tiền.
- **[SAVE/LOAD VÀ PAUSE]** Giữ Q315: tiền **chưa hết hạn** được bảo toàn qua Chunk unload và Save/Load, bao gồm số tiền, vị trí và dữ liệu thời gian tồn tại. Không hồi sinh tiền đã hết hạn hoặc đã nhặt. Q317 chỉ chốt hành vi **khi Chunk unload trong World đang chạy**; không tự coi thời gian ngoài game khi đã thoát là thời gian World đã trôi qua, và không tạo luật riêng để đồng hồ tiếp tục khi World Pause. Các hành vi Pause vẫn theo quy tắc chung của World đã chốt.
- **[GIỮ NGUYÊN TIỀN/XP]** Q312 yêu cầu Player chủ động nhặt tiền, không tự hút; Q313 xác suất rơi riêng theo loại Zimbo; Q314 khoảng Min/Max chung; HUD số dư Q310 chỉ đổi khi nhặt tiền thành công. XP theo Q282/Q284 vẫn lưu qua Chunk unload và không tự hết hạn; Q317 không thay cơ chế XP.
- **[TRẠNG THÁI]** Chỉ quyết định GDD, chưa triển khai code/compile/test Unity; không sửa `main`.


#### Câu GDD Q318 — Số vật tiền rơi từ một Zimbo

**[ĐÃ CHỐT — A, 04/11/2026]** Người dùng chọn: “GDD — Q318 — Số vật tiền rơi từ một Zimbo: A. Một vật tiền chứa toàn bộ số tiền”.

- Khi Zimbo có tiền rơi theo xác suất riêng từng loại Q313, tạo **đúng một vật tiền** trên mặt đất, chứa **toàn bộ giá trị tiền thưởng** ngẫu nhiên trong khoảng Min/Max chung Q314. Nếu không rơi tiền thì không tạo vật.
- Vật tiền không tự hút. Player phải chủ động nhặt theo Q312; nhặt thành công thì cộng toàn bộ giá trị tiền vào số dư HUD Q310 **một lần**.
- Vật tiền chưa nhặt giữ qua Chunk unload và Save/Load theo Q315 khi còn hạn; tự mất sau thời gian mặc định 60 giây chỉnh Inspector Q316; bộ đếm tiếp tục theo thời gian World khi Chunk unload theo Q317.
- Không thay cơ chế vật XP, Loot hay thẻ Nhận tiền. Chưa chốt phím và khoảng cách nhặt vật tiền.
- **[TRẠNG THÁI]** Quyết định GDD; chưa code/compile/test Unity, không sửa `main`.


#### Câu GDD Q319 — Cách Player chủ động nhặt tiền và các item/vật phẩm trong World

**[ĐÃ CHỐT — A + GHI CHÚ MỞ RỘNG CHO TẤT CẢ ITEM TRỪ XP, 04/11/2026]** Người dùng xác nhận nguyên văn:

> GDD — Q319 — Cách Player chủ động nhặt tiền: A. Trong phạm vi nhặt, nhấn phím tương tác; không cần ngắm chính xác  
> Ghi chú: không chỉ tiền mà các item cũng vật trừ exp

- **[QUY TẮC NHẶT CHUNG]** Khi một **vật phẩm/item nhặt được trong World**, bao gồm **vật tiền rơi**, nằm **trong phạm vi nhặt của Player**, Player **nhấn phím tương tác** để chủ động nhặt; **không cần hướng tâm ngắm chính xác vào vật phẩm**. Ghi chú mở rộng quy tắc này cho **các world pickup/item có thể nhặt**, **ngoại trừ vật XP**. Không tự giới hạn Q319 chỉ ở tiền.
- **[NGOẠI LỆ XP]** **XP không cần nhấn phím tương tác**: từng vật XP tiếp tục tự hút về Player khi vào phạm vi hút và chỉ cộng khi chạm Player, theo Q281–Q299 đã chốt. Phạm vi hút XP và phạm vi nhặt vật phẩm thông thường là hai khái niệm độc lập; không tự coi chúng cùng một khoảng cách hoặc làm tiền tự hút.
- **[INVENTORY / THU THẬP]** Giữ nguyên luật số lượng và khả năng chứa của các world pickup đã chốt ở §§56–59: khi nhặt item thường mà Inventory không đủ chỗ, chỉ lấy số lượng thực tế còn chứa được và giữ phần dư trong vật dưới đất, nếu áp dụng cho loại item tương ứng. Nhặt vật tiền Q318 thì nhận toàn bộ giá trị chứa trong đúng một vật khi nhặt thành công và cập nhật số dư HUD Q310. Không mặc định tiền phải đi vào slot Inventory nếu hệ ví tiền không quy định vậy.
- **[KHÔNG SUY DIỄN THÊM]** Chưa chốt **phím cụ thể**, giá trị phạm vi nhặt, nếu có nhiều pickup cùng nằm trong phạm vi thì nhấn một lần nhặt một vật hay nhiều vật, quy tắc chọn ưu tiên, UI nhắc phím, và cách tương tác với vật thể không phải pickup (như mở container hoặc vận hành trạm). Q319 xác định cơ chế thu nhặt **vật phẩm trên World**, không tự thay toàn bộ tương tác với công trình/NPC/đồ vật khác.
- **[TRẠNG THÁI]** Quyết định GDD, chưa code, compile hoặc kiểm thử Unity; không sửa nhánh `main`.


#### Câu GDD Q320 — Nhặt nhiều vật phẩm trong cùng phạm vi

**[ĐÃ CHỐT — A: MỖI LẦN NHẤN CHỈ NHẶT MỘT VẬT GẦN PLAYER NHẤT, 04/11/2026]** Người dùng xác nhận nguyên văn: “GDD — Q320 — Nhặt nhiều vật phẩm trong cùng phạm vi: A. Mỗi lần nhấn chỉ nhặt một vật gần nhất”.

- **[MỘT LẦN NHẤN, MỘT WORLD PICKUP]** Khi nhiều vật phẩm/item có thể nhặt cùng nằm trong phạm vi nhặt (theo Q319), **mỗi lần Player nhấn phím tương tác chỉ nhắm đến đúng một world pickup gần Player nhất** để nhặt. Không nhặt hàng loạt tất cả vật trong phạm vi bằng một lần nhấn, không tự thực hiện nhiều lượt nhặt khi giữ phím; Q320 chỉ chốt hành vi **mỗi lần nhấn**.
- **[XÁC ĐỊNH VẬT GẦN NHẤT]** Xét các world pickup thuộc phạm vi tương tác nhặt đã chốt Q319; ưu tiên vật có khoảng cách nhỏ nhất đến Player **mà không yêu cầu Player ngắm chính xác**. **Không bao gồm vật XP** trong tập cần xét, vì XP dùng cơ chế tự hút/chạm theo Q281–Q299. Chưa chốt cách phá hòa nếu nhiều pickup có cùng khoảng cách. Trường hợp Inventory đầy đã chốt ở Q321: không bỏ qua vật gần nhất để chuyển sang vật phía sau.
- **[GIỮ QUY TẮC NHẶT CHỒNG ITEM]** Nếu một world pickup chứa nhiều đơn vị vật phẩm, thao tác nhặt một world pickup vẫn tuân quy tắc chỉ nhận số lượng Inventory chứa được, để phần dư dưới đất theo §§56–59; **không đồng nghĩa bắt buộc lấy một đơn vị item mỗi lần nhấn**. Với một vật tiền rơi Q318, Player nhặt thành công thì nhận toàn bộ giá trị tiền chứa trong vật đó và cập nhật số dư HUD Q310. Không tự quy đổi tiền thành stack item trong Inventory.
- **[CHƯA CHỐT]** Bán kính nhặt, UI làm nổi bật vật gần nhất và trường hợp các pickup có khoảng cách ngang nhau. Phím nhặt mặc định F đã chốt ở Q322; xử lý Inventory đầy đã chốt ở Q321. Các tương tác ngoài nhặt vật phẩm không bị Q320 thay đổi.
- **[TRẠNG THÁI]** Quyết định GDD; chưa code/compile/test Unity, không sửa `main`.


#### Câu GDD Q321 — Khi vật gần nhất không thể nhặt vì Inventory đầy

**[ĐÃ CHỐT — B: CHỈ XÉT VẬT GẦN NHẤT, THÔNG BÁO INVENTORY ĐẦY, 04/11/2026]** Người dùng xác nhận: “GDD — Q321 — Khi vật gần nhất không thể nhặt vì Inventory đầy: B. Chỉ xét vật gần nhất, thông báo Inventory đầy”.

- **[ƯU TIÊN KHÔNG ĐỔI]** Khi Player nhấn phím tương tác trong phạm vi nhặt theo Q319–Q320, hệ thống chỉ xét đúng **world pickup gần Player nhất**, không tự chuyển sang pickup thứ hai dù pickup thứ hai có thể nhặt được.
- **[KHÔNG ĐỦ CHỖ]** Nếu world pickup gần nhất không thể nhặt **vì Inventory đầy**, không nhặt vật đó, không tự nhặt vật xa hơn; hiển thị thông báo **Inventory đầy** cho Player. Không tự xóa hay đổi vị trí pickup gần nhất.
- **[KHÔNG THAY CƠ CHẾ NHẶT MỘT PHẦN]** Nếu Inventory còn đủ chỗ để nhận **một phần** stack của vật gần nhất thì vẫn áp dụng §§56–59: nhặt tối đa phần chứa được và giữ phần chưa nhận trên đất. Q321 chỉ nói về trường hợp không thể nhặt vật gần nhất vì không còn chỗ phù hợp.
- **[NGOẠI LỆ ĐÃ CÓ]** XP tự hút theo Q281–Q299, không đi qua thao tác nhấn nhặt, và tiền nhặt theo Q312/Q318 cộng vào số dư, không tự chuyển thành stack Inventory. Không áp thông báo Inventory đầy cho XP hoặc suy ra tiền cần ô Inventory mới.
- **[CHƯA CHỐT]** Phạm vi tương tác, xử lý hòa khoảng cách và giao diện/thời gian hiển thị thông báo Inventory đầy. Phím nhặt mặc định F đã chốt ở Q322.
- **[TRẠNG THÁI]** Quyết định GDD; chưa có bằng chứng code/compile/test Unity; không thay đổi `main`.


#### Câu GDD Q322 — Phím tương tác mặc định để nhặt vật phẩm

**[ĐÃ CHỐT — B: PHÍM F LÀ PHÍM NHẶT MẶC ĐỊNH, 04/11/2026]** Người dùng xác nhận:

> GDD — Q322 — Phím tương tác mặc định để nhặt vật phẩm: B. Phím F  
> Ghi chú: nếu có thể thì thêm phần chỉnh gán phím trong setting

- **[ĐÃ CHỐT — PHÍM MẶC ĐỊNH]** Trên PC, phím **F** mặc định thực hiện hành động tương tác **nhặt world pickup** trong phạm vi theo Q319–Q321. Một lần nhấn chỉ xét vật gần nhất, không cần ngắm chính xác. Nếu vật gần nhất không thể nhặt do Inventory đầy, thông báo và không chuyển sang vật khác. Vật XP tự hút, không dùng phím F để nhặt.
- **[ĐÃ GHI NHẬN — MONG MUỐN CÓ ĐIỀU KIỆN]** Người dùng muốn **bổ sung mục chỉnh gán phím trong Settings nếu có thể triển khai**. Đây là mong muốn thiết kế có điều kiện, **chưa chứng minh** đã có menu Settings hoặc cơ chế remap trong Unity, và **chưa chốt** phạm vi cho đổi phím (chỉ nhặt hay các hành động khác), xử lý trùng phím, cách lưu và khôi phục mặc định. Không coi tính năng này đã code hoặc chắc chắn hoàn tất trong V1 nếu chưa được xác nhận khả thi và phạm vi.
- **[PHÂN BIỆT]** Q322 chỉ chốt phím cho **hành động nhặt vật phẩm**; không tự gán cùng phím cho tất cả hành động tương tác khác, không đổi các phím di chuyển/ngắm/bắn/nạp đạn/chọn trang bị đã có.
- **[CHƯA CHỐT]** Phạm vi đổi phím đã được chốt tại Q323: tất cả phím điều khiển gameplay trên PC. Q324 đã chốt không cho gán trùng phím và phải cảnh báo, chọn lại phím khác. Còn chưa chốt cách lưu thiết lập sau khi Player đổi, cự ly nhặt và giao diện nhắc tương tác.
- **[TRẠNG THÁI]** Quyết định GDD, chưa code/compile/test Unity; không sửa `main`.


#### Câu GDD Q323 — Phạm vi cho phép đổi phím trong Settings

**[ĐÃ CHỐT — A: TẤT CẢ PHÍM ĐIỀU KHIỂN GAMEPLAY TRÊN PC, 04/11/2026]** Người dùng xác nhận nguyên văn: “GDD — Q323 — Phạm vi cho phép đổi phím trong Settings: A. Tất cả phím điều khiển gameplay trên PC”.

- **[PHẠM VI ĐÃ CHỐT]** Settings của bản PC cho phép Player **gán lại tất cả các phím điều khiển gameplay trên PC**, không giới hạn riêng phím F nhặt vật phẩm hay chỉ nhóm phím chức năng. Bao gồm phím bàn phím cho di chuyển, hành động chiến đấu, chuyển vũ khí, tương tác/nhặt và các hành động gameplay khác có phím bàn phím phù hợp khi được triển khai. **Q327 B đã làm rõ: chỉ gán lại phím bàn phím; nút chuột giữ cấu hình mặc định và không được gán lại trong Settings.** Không tự thêm hành động gameplay mới chỉ để đáp ứng mục đổi phím.
- **[GIỮ MẶC ĐỊNH]** Q322 tiếp tục quy định **F là phím nhặt vật phẩm mặc định**; người chơi có thể đổi theo mục Settings khi cơ chế gán phím được triển khai. Các phím mặc định khác giữ theo cấu hình gameplay hiện hành, trừ khi người dùng quyết định riêng. Việc gán lại phím không làm thay đổi logic nhặt vật gần nhất Q319–Q321 hay cơ chế XP tự hút.
- **[PHÂN BIỆT THIẾT KẾ VÀ TRIỂN KHAI]** Q323 chốt **phạm vi thiết kế hỗ trợ gán lại phím**, làm rõ mong muốn có điều kiện từ ghi chú Q322; **không chứng minh** Settings đã được tạo, đã tích hợp Unity Input System rebinding hay đã test. Chi tiết khả thi/triển khai và UI vẫn thuộc công việc phát triển sau.
- **[CHƯA CHỐT]** Q324 đã chốt từ chối gán trùng phím và yêu cầu chọn phím khác. Q325 đã chốt lưu trên thiết bị, Q326 đã chốt nút khôi phục mặc định và Q327 đã chốt **không đổi nút chuột**. Còn chưa chốt phạm vi gamepad, tình huống thiết bị đặc biệt và chi tiết thiết kế UI; không tự suy ra.
- **[TRẠNG THÁI]** Đã chốt GDD; chưa có code/compile/test Unity hay thay đổi `main`.


#### Câu GDD Q324 — Xử lý khi gán trùng phím trong Settings

**[ĐÃ CHỐT — A: KHÔNG CHO PHÉP TRÙNG PHÍM, CẢNH BÁO VÀ YÊU CẦU CHỌN PHÍM KHÁC, 04/11/2026]** Người dùng xác nhận nguyên văn: “GDD — Q324 — Xử lý khi gán trùng phím trong Settings: A. Không cho phép trùng phím, cảnh báo và yêu cầu chọn phím khác”.

- **[KIỂM TRA TRÙNG PHÍM]** Khi Player gán lại một phím cho hành động gameplay trong Settings theo Q323 mà phím đó **đã được gán cho một hành động khác**, hệ thống **không chấp nhận cấu hình trùng**.
- **[THÔNG BÁO VÀ CHỌN LẠI]** Hiện **cảnh báo trùng phím**, yêu cầu Player chọn một phím khác không xung đột. Không tự động hoán đổi phím giữa hai hành động và không cho lưu một cấu hình có gán trùng. Các gán phím hợp lệ đang có được giữ nguyên khi lần gán mới bị từ chối, tránh vô tình làm mất chức năng điều khiển.
- **[KẾ THỪA]** Q322 tiếp tục dùng **F làm phím nhặt vật phẩm mặc định**; Q323 cho phép đổi tất cả phím điều khiển gameplay trên PC. Q324 chỉ quyết định xử lý **xung đột gán phím** trong Settings, không đổi logic gameplay hoặc các hành động đã có.
- **[CHƯA CHỐT]** Xử lý nhiều binding thuộc cùng một hành động, các ngữ cảnh điều khiển tách biệt, phím/tổ hợp phím đặc biệt, nội dung/hình thức cảnh báo chi tiết và thao tác hủy gán phím. Q325 đã chốt cách lưu cấu hình; Q326 đã chốt nút khôi phục toàn bộ về mặc định và xử lý nếu phím được nhấn để hủy thao tác gán. Q327 đã chốt không remap nút chuột; phạm vi gamepad chưa được chốt.
- **[TRẠNG THÁI]** Quyết định GDD; chưa code/compile/test Unity, không sửa `main`.


#### Câu GDD Q325 — Phạm vi lưu cấu hình gán lại phím

**[ĐÃ CHỐT — A, 04/11/2026]** Người dùng xác nhận: “GDD — Q325 — Phạm vi lưu cấu hình gán lại phím: A. Lưu trên thiết bị, áp dụng cho mọi World và giữ sau khi mở lại game”.

- **[LƯU CỤC BỘ]** Cấu hình phím đã gán lại được lưu trên thiết bị, vẫn có hiệu lực sau khi thoát và mở lại game.
- **[DÙNG CHUNG]** Cấu hình dùng chung mọi World trên thiết bị; tạo World mới, tải World khác hoặc xóa World không tự làm thay đổi cấu hình phím. Không lưu riêng theo World Save.
- **[KẾ THỪA]** Giữ Q322: phím nhặt mặc định F; Q323: có thể đổi tất cả phím gameplay PC; Q324: không cho gán trùng, cảnh báo chọn lại.
- **[CHƯA CHỐT]** Kỹ thuật lưu, hỗ trợ đồng bộ giữa các thiết bị và các thiết lập quản lý tài khoản; không tự suy ra có cloud sync.
- **[TRẠNG THÁI]** GDD đã chốt, chưa code/compile/test Unity; không sửa `main`.

#### Câu GDD Q326 — Khôi phục phím điều khiển mặc định

**[ĐÃ CHỐT — A, 04/11/2026]** Người dùng xác nhận: “GDD — Q326 — Khôi phục phím điều khiển mặc định: A. Có nút khôi phục tất cả phím về mặc định”.

- **[KHÔI PHỤC TOÀN BỘ]** Trong Settings có **nút khôi phục tất cả phím điều khiển về mặc định**. Nút áp dụng cho toàn bộ cấu hình **phím bàn phím** gameplay trên PC, không chỉ phím nhặt vật phẩm; theo Q327 không thay đổi nút chuột mặc định.
- **[BỘ PHÍM MẶC ĐỊNH]** Khi dùng chức năng này, các gán phím quay về cấu hình mặc định của game. Phím nhặt trở lại **F** theo Q322; những phím mặc định khác giữ theo thiết lập chính thức của các hành động tương ứng, không tự sáng tạo giá trị.
- **[GIỮ QUY TẮC LƯU]** Q325 đã chốt cấu hình gán phím lưu trên thiết bị và dùng chung mọi World; việc khôi phục mặc định thuộc cùng phạm vi cấu hình, không thay đổi World Save hoặc dữ liệu gameplay. Q324 cấm xung đột gán phím vẫn áp dụng.
- **[CHƯA CHỐT]** Q328 đã chốt có hộp thoại Xác nhận/Hủy trước khi khôi phục. Còn chưa chốt cho phép hoàn tác sau khi xác nhận và chi tiết cách báo thao tác hoàn tất.
- **[TRẠNG THÁI]** GDD đã chốt, chưa code/compile/test Unity; không sửa `main`.


#### Câu GDD Q327 — Cho phép thay đổi nút chuột trong Settings

**[ĐÃ CHỐT — B: CHỈ ĐỔI PHÍM BÀN PHÍM; NÚT CHUỘT GIỮ MẶC ĐỊNH, 04/11/2026]** Người dùng xác nhận nguyên văn: “GDD — Q327 — Cho phép thay đổi nút chuột trong Settings: B. Chỉ đổi phím bàn phím, nút chuột giữ mặc định”.

- **[PHẠM VI ĐỔI PHÍM]** Settings chỉ cho gán lại **phím trên bàn phím** đối với các hành động gameplay PC đã có. **Không cho đổi/gán lại nút chuột** trong giao diện Settings; các nút chuột dùng cho gameplay giữ nguyên gán mặc định.
- **[LÀM RÕ Q323]** Q323 A từng chốt “tất cả phím điều khiển gameplay trên PC”; Q327 B là quyết định mới làm rõ **tất cả phím bàn phím có thể gán**, nhưng **nút chuột không nằm trong phạm vi gán lại**. Không coi quyết định này là xóa hỗ trợ chơi bằng chuột hoặc thay đổi cách các nút chuột đang hoạt động.
- **[KẾ THỪA Q322–Q326]** Phím nhặt mặc định F; nếu đổi phím bàn phím thì không cho phép gán trùng, có cảnh báo; cấu hình lưu trên thiết bị dùng chung mọi World và giữ sau khi mở lại; nút khôi phục đưa toàn bộ phím bàn phím về gán mặc định. Các nút chuột không bị sửa bởi thao tác gán phím hoặc khôi phục phím bàn phím.
- **[CHƯA CHỐT]** Gamepad hoặc các thiết bị nhập khác (nếu có); không tự suy ra game có hỗ trợ các thiết bị đó.
- **[TRẠNG THÁI]** Chốt thiết kế GDD, chưa code/compile/test Unity, không sửa `main`.


#### Câu GDD Q328 — Xác nhận trước khi khôi phục phím mặc định

**[ĐÃ CHỐT — A: HIỆN HỘP THOẠI XÁC NHẬN/HỦY, 04/11/2026]** Người dùng xác nhận nguyên văn: “GDD — Q328 — Xác nhận trước khi khôi phục phím mặc định: A. Hiện hộp thoại Xác nhận/Hủy, chỉ khôi phục khi xác nhận”.

- **[THAO TÁC HAI BƯỚC]** Player nhấn nút khôi phục phím mặc định trong Settings theo Q326 thì hiển thị **hộp thoại Xác nhận/Hủy**, không lập tức đặt lại cấu hình.
- **[XÁC NHẬN]** Khi Player chọn **Xác nhận**, khôi phục **toàn bộ phím bàn phím gameplay** về cấu hình mặc định theo Q326 (bao gồm F là phím nhặt mặc định theo Q322). Theo Q325, cấu hình đã khôi phục vẫn là thiết lập cục bộ dùng chung mọi World và tồn tại sau khi đóng/mở lại game.
- **[HỦY]** Khi Player chọn **Hủy**, không thay đổi bất kỳ gán phím nào đang có và đóng hộp thoại khôi phục.
- **[RÀNG BUỘC CŨ]** Giữ Q324 không cho phép gán phím trùng nhau; Q327 giữ nút chuột nguyên mặc định, không đưa nút chuột vào phạm vi thao tác khôi phục/phân hệ remap.
- **[CHƯA CHỐT]** Hình thức thông báo sau khi khôi phục thành công, có hỗ trợ hoàn tác thao tác đã xác nhận và các chi tiết điều hướng giao diện.
- **[TRẠNG THÁI]** Đã chốt GDD; chưa có code/compile/test Unity, không thay đổi nhánh `main`.


#### Câu GDD Q329 — Phạm vi nhặt world pickup thuộc Player, không đặt theo từng item

**[ĐÃ CHỐT THEO GHI CHÚ — D + GHI CHÚ, 04/11/2026]** Người dùng trả lời: “GDD — Q329 — Cấu hình phạm vi nhặt vật phẩm trong World: D. Khác / Chưa quyết định” và ghi chú nguyên văn: “phạm vi đó là của player chứ không đặt theo từng vật phẩm”.

- **[CHỐT NGUYÊN TẮC SỞ HỮU]** Phạm vi tương tác **nhặt vật phẩm thường** là **phạm vi của Player**, không phải thuộc tính mỗi world pickup và **không đặt bán kính nhặt riêng cho từng vật phẩm/loại vật phẩm**. Player dùng phạm vi nhặt của mình để xác định các vật phẩm xung quanh có thể nhặt theo Q319–Q321; không cần ngắm chính xác, mỗi lần nhấn phím nhặt chọn vật gần Player nhất trong phạm vi.
- **[GIỮ NGOẠI LỆ XP]** Vật XP tiếp tục tự hút theo Q281–Q299 và không sử dụng phạm vi nhặt bằng phím tương tác của Player. Phạm vi hút XP là cơ chế riêng; không được gộp hai phạm vi.
- **[PHÂN BIỆT QUYẾT ĐỊNH]** Trả lời D không có nghĩa toàn bộ Q329 đều chưa chốt: ghi chú đã xác nhận rõ **phạm vi thuộc Player**, đồng thời **bác bỏ phương án phạm vi riêng theo từng item (B)**. Không tự suy diễn người dùng đã chọn A hoặc đã duyệt cách cài đặt Inspector từ các phương án đưa ra.
- **[BỔ SUNG Q330]** Q330 đã chốt một bán kính cơ sở thuộc Player chỉnh được trong Unity Inspector, có thể thay đổi do nâng cấp hoặc hiệu ứng gameplay. **[CHƯA CHỐT]** Trị số mặc định và công thức, giới hạn, thời lượng hay cách cộng dồn các thay đổi.
- **[TRẠNG THÁI]** Chốt một phần theo ghi chú; chưa code/compile/test Unity; không sửa `main`.


#### Câu GDD Q330 — Bán kính nhặt cơ sở của Player và tác động nâng cấp/hiệu ứng

**[ĐÃ CHỐT — C, 04/11/2026]** Người dùng xác nhận: “GDD — Q330 — Cấu hình bán kính nhặt của Player: C. Bán kính cơ sở chỉnh trong Inspector và có thể thay đổi bằng nâng cấp hoặc hiệu ứng gameplay”.

- **[CẤU HÌNH PLAYER]** Player có **một bán kính nhặt vật phẩm cơ sở**, được chỉnh trực tiếp trong **Unity Inspector** ở cấu hình Player. Không gắn các bán kính nhặt riêng theo mỗi item/loại item; giữ nguyên nguyên tắc Q329.
- **[BÁN KÍNH CÓ THỂ THAY ĐỔI]** Bán kính nhặt đang có hiệu lực của Player **có thể được thay đổi bởi nâng cấp hoặc hiệu ứng gameplay**. Đây là hướng thiết kế cho khả năng thay đổi phạm vi nhặt, không có nghĩa một thẻ nâng cấp/hiệu ứng cụ thể đã được thiết kế hoặc triển khai. Phạm vi nhặt của Player thay đổi thì những world pickup nằm trong phạm vi hiện hành được xét theo Q319–Q321.
- **[KHÔNG ẢNH HƯỞNG XP]** Bán kính nhặt bằng phím này không thay thế phạm vi hút XP độc lập theo Q281–Q299. Phím nhặt mặc định là F theo Q322, có thể được đổi theo quy tắc Settings Q323–Q328.
- **[ĐÃ LÀM RÕ — Q331]** Mức tăng/giảm do nâng cấp hoặc hiệu ứng được tính theo **phần trăm bán kính cơ sở của Player**, không dựa trên bán kính đã được buff/debuff. **[CHƯA CHỐT]** Giá trị bán kính mặc định, cách cộng dồn khi nhiều hiệu ứng đồng thời, giới hạn Min/Max và vòng đời hiệu ứng. Không tự tạo thẻ nâng cấp chưa được xác nhận.
- **[TRẠNG THÁI]** Quyết định GDD, chưa code/compile/test Unity, không thay đổi nhánh `main`.


#### Câu GDD Q331 — Mức tăng/giảm bán kính nhặt theo phần trăm bán kính cơ sở

**[ĐÃ CHỐT — B, 04/11/2026]** Người dùng xác nhận nguyên văn: “GDD — Q331 — Cách tính thay đổi bán kính nhặt của Player: B. Tăng hoặc giảm theo phần trăm bán kính cơ sở của Player”.

- **[CƠ SỞ TÍNH PHẦN TRĂM]** Khi nâng cấp hoặc hiệu ứng gameplay làm thay đổi bán kính nhặt, mức thay đổi được tính theo **phần trăm của bán kính nhặt cơ sở của Player** đã cấu hình trong Unity Inspector theo Q330, không lấy bán kính đã bị tăng/giảm trước đó làm cơ sở mới.
- **[TĂNG VÀ GIẢM]** Một hiệu ứng tăng X% đóng góp mức tăng bằng **bán kính cơ sở × X/100**; hiệu ứng giảm Y% đóng góp mức giảm bằng **bán kính cơ sở × Y/100**. Đây là cách diễn giải một hiệu ứng độc lập; **cách cộng dồn nhiều hiệu ứng đồng thời đã được chốt ở Q332**. Ví dụ minh họa không phải trị số game được chốt: bán kính cơ sở 3 m, hiệu ứng tăng 20% thì bán kính khi chỉ có hiệu ứng này là 3,6 m.
- **[GIỮ QUY TẮC CŨ]** Bán kính nhặt thuộc Player theo Q329, không thuộc từng item, áp dụng cho world pickup nhặt bằng phím tương tác theo Q319–Q322; XP vẫn sử dụng cơ chế/phạm vi hút riêng theo Q281–Q299.
- **[CHƯA CHỐT]** Giá trị bán kính mặc định, quy tắc chặn bán kính âm hoặc quá nhỏ, giới hạn tối đa, làm tròn và thời lượng hiệu ứng. **Q332 đã chốt cộng đại số các phần trăm và áp dụng một lần trên bán kính cơ sở**, không nhân lũy tiến.
- **[TRẠNG THÁI]** Chỉ chốt GDD, chưa code/compile/test Unity, không thay đổi `main`.


#### Câu GDD Q332 — Cộng dồn nhiều hiệu ứng thay đổi bán kính nhặt

**[ĐÃ CHỐT — A: CỘNG CÁC PHẦN TRĂM TĂNG VÀ TRỪ CÁC PHẦN TRĂM GIẢM TRÊN BÁN KÍNH CƠ SỞ, 04/11/2026]** Người dùng xác nhận nguyên văn: “GDD — Q332 — Cộng dồn nhiều hiệu ứng thay đổi bán kính nhặt: A. Cộng tất cả phần trăm tăng và trừ phần trăm giảm, tính trên bán kính cơ sở”.

- **[CỘNG DỒN THEO PHẦN TRĂM]** Với nhiều nâng cấp/hiệu ứng đồng thời tác động tới bán kính nhặt Player, **cộng tất cả tỷ lệ phần trăm tăng**, **trừ tất cả tỷ lệ phần trăm giảm**, rồi **áp dụng tổng tỷ lệ đó một lần vào bán kính nhặt cơ sở** đã khai báo trong Unity Inspector theo Q330–Q331. Các hiệu ứng không nhân liên tiếp và không làm thay đổi gốc tính phần trăm của hiệu ứng sau.
- **[CÔNG THỨC THIẾT KẾ TRƯỚC GIỚI HẠN]** `BánKínhTạmTính = BánKínhCơSở × (1 + (Tổng%Tăng − Tổng%Giảm) / 100)`. Các ký hiệu `Tổng%Tăng` và `Tổng%Giảm` là tổng các giá trị phần trăm tương ứng của **những hiệu ứng đang có hiệu lực**; không ngầm quy định cách giới hạn/kiểm soát giá trị cuối.
- **[VÍ DỤ MINH HỌA, KHÔNG PHẢI THÔNG SỐ CHÍNH THỨC]** Bán kính cơ sở 3 m; có +20%, +10%, −5% đồng thời thì tổng là +25% và bán kính tạm tính là **3,75 m**. Không tính theo `3 × 1,2 × 1,1 × 0,95`.
- **[GIỮ NGUYÊN PHẠM VI]** Bán kính nhặt thuộc Player, không theo từng vật phẩm (Q329), có thể chỉnh gốc trong Inspector và chịu nâng cấp/hiệu ứng (Q330), dùng phần trăm bán kính gốc (Q331); không làm thay đổi phạm vi hút XP độc lập hoặc logic nhặt Q319–Q322.
- **[CHƯA CHỐT]** Khi tổng hiệu ứng giảm đạt/vượt 100% hoặc bán kính tạm tính trở thành 0/âm thì xử lý thế nào; giới hạn Min/Max, cách làm tròn, các quy tắc kích hoạt và thời lượng hiệu ứng cụ thể. Không tự áp đặt giới hạn cho công thức vừa chốt.
- **[TRẠNG THÁI]** Quyết định thiết kế GDD, chưa có xác nhận code/compile/test Unity; không thay đổi `main`.

#### Câu GDD Q333 — Giới hạn bán kính nhặt tối thiểu của Player

**[ĐÃ CHỐT — B, 04/11/2026]** Người dùng xác nhận nguyên văn: “GDD — Q333 — Giới hạn bán kính nhặt tối thiểu của Player: B. Bán kính tối thiểu cố định chỉnh Inspector”.

- **[GIỚI HẠN TỐI THIỂU]** Player có một **bán kính nhặt tối thiểu cố định**, cho phép chỉnh riêng trong Unity Inspector. Sau khi tính tổng các hiệu ứng phần trăm theo Q330–Q332, bán kính nhặt hiệu lực **không được thấp hơn mức tối thiểu đã cấu hình**, kể cả khi tổng các hiệu ứng giảm đạt/vượt 100%.
- **[CÔNG THỨC]** `BánKínhHiệuLực = max(BánKínhTốiThiểu, BánKínhCơSở × (1 + (Tổng%Tăng − Tổng%Giảm)/100))`. Đây là cách áp dụng quyết định Q333 B vào phép cộng phần trăm đã chốt ở Q332, không phải phép nhân tuần tự các hiệu ứng. Các giá trị bán kính hợp lệ và mối quan hệ khi cấu hình tối thiểu lớn hơn cơ sở chưa được chốt cụ thể.
- **[GIỮ PHẠM VI]** Phạm vi nhặt là của Player, không theo từng item (Q329); chỉ một vật gần nhất mỗi lần nhấn F hoặc phím tương tác đã remap (Q319–Q328). **XP hút tự động có bán kính hút riêng**, không chịu giới hạn bán kính nhặt vật phẩm này.
- **[CHƯA CHỐT]** Giá trị số mặc định của bán kính tối thiểu, cách xử lý cấu hình Inspector không hợp lệ, có hay không bán kính tối đa, thời lượng hiệu ứng và cách làm tròn.
- **[TRẠNG THÁI]** Mới duyệt thiết kế GDD; chưa code/compile/test Unity; không thay đổi nhánh `main`.

#### Câu GDD Q334 — Giới hạn trên của bán kính nhặt và hiệu quả tăng giảm dần

**[CHỐT ĐỊNH HƯỚNG, CHƯA CHỐT CÔNG THỨC — D + GHI CHÚ, 04/11/2026]** Người dùng trả lời: “GDD — Q334 — Giới hạn bán kính nhặt tối đa: D. Khác / Chưa quyết định. Ghi chú: sẽ có kiểu càng lớn thì giá trị cộng thêm càng giảm”.

- **[Ý ĐỊNH ĐÃ XÁC NHẬN]** Khi bán kính nhặt Player đã lớn hơn, **phần bán kính thực tế được cộng thêm nhờ tăng tiếp sẽ nhỏ dần** (hiệu quả tăng giảm dần). Ghi chú tự do là yêu cầu chính, không diễn giải D thành chọn giới hạn cứng A/B/C.
- **[GIỮ CÁC QUYẾT ĐỊNH TRƯỚC]** Q329–Q333: phạm vi nhặt là của Player; bán kính cơ sở chỉnh Inspector; các hiệu ứng tăng/giảm biểu diễn theo phần trăm của bán kính cơ sở và cộng đại số; giới hạn tối thiểu cố định chỉnh Inspector. Cách chuyển tổng tăng theo phần trăm sang bán kính tăng thực tế có hiệu quả giảm dần cần được xác định để **không ngầm thay đổi công thức Q332**. XP có phạm vi hút riêng.
- **[CHƯA CHỐT]** Có hay không giới hạn trên tuyệt đối; hàm giảm dần (đường cong, ngưỡng theo bậc, hệ số hoặc phương án khác); mức bắt đầu giảm, sức mạnh giảm, các tham số Inspector, và cách tương tác với hiệu ứng giảm bán kính hoặc giới hạn tối thiểu. Không tự lựa chọn công thức hay mặc định giá trị số.
- **[TRẠNG THÁI]** Đã ghi nhận câu hỏi Q334 và ghi chú, chốt định hướng giảm hiệu quả tăng thêm; công thức/giới hạn trên còn mở. Chỉ cập nhật GDD trên `ai-context`, chưa code/compile/test Unity, không sửa `main`.

#### Câu GDD Q335 — Cách giảm hiệu quả tăng bán kính nhặt

**[ĐÃ CHỐT — A: GIẢM DẦN LIÊN TỤC THEO ĐƯỜNG CONG MƯỢT, 04/11/2026]** Người dùng xác nhận nguyên văn: “GDD — Q335 — Cách giảm hiệu quả tăng bán kính nhặt: A. Giảm dần liên tục theo đường cong mượt”.

- **[NGUYÊN TẮC]** Khi bán kính nhặt Player càng lớn, hiệu quả của phần tăng bán kính tiếp theo càng nhỏ, với sự giảm hiệu quả **liên tục và mượt**, không thay đổi đột ngột tại các mốc bán kính cố định và không chỉ phụ thuộc số lần đã nâng cấp.
- **[TƯƠNG THÍCH QUYẾT ĐỊNH ĐÃ CHỐT]** Q329–Q333 vẫn có hiệu lực: bán kính nhặt thuộc Player và khác phạm vi hút XP; bán kính cơ sở chỉnh Inspector; các hiệu ứng tăng/giảm theo phần trăm của bán kính cơ sở, cộng đại số theo Q332; bán kính tối thiểu cố định chỉnh Inspector. Đường cong giảm dần tác động lên **phần tăng hiệu quả thực tế** và không được tự diễn giải thành cơ chế nhân tuần tự mỗi buff hoặc tự phá quy tắc tính tổng phần trăm trước đó.
- **[CHƯA CHỐT]** Phương trình/định dạng đường cong (ví dụ AnimationCurve hay tham số của hàm), độ cong và cách chỉnh Inspector, có hoặc không bán kính tối đa tuyệt đối, vị trí đường cong trong chuỗi tính toán khi có cả buff lẫn debuff, trường hợp giới hạn tối thiểu, và trị số cân bằng. Chưa gán công thức cụ thể vì người dùng mới duyệt **dạng hành vi** chứ chưa chọn cách tham số hóa.
- **[TRẠNG THÁI]** Quyết định thiết kế GDD, chưa có code/compile/test Unity; không sửa `main`.

#### Câu GDD Q336 — Cấu hình đường cong giảm hiệu quả tăng bán kính nhặt

**[ĐÃ CHỐT — B: DÙNG HỆ SỐ GIẢM DẦN ĐỂ TỰ TÍNH ĐƯỜNG CONG MƯỢT, 04/11/2026]** Người dùng xác nhận nguyên văn: “GDD — Q336 — Cách cấu hình đường cong giảm dần: B. Hệ số giảm dần tự tính đường cong mượt”.

- **[CÁCH CẤU HÌNH]** Sử dụng **một hoặc một vài hệ số cấu hình trong Unity Inspector** để hệ thống tự tính đường cong giảm hiệu quả tăng bán kính nhặt, thay vì yêu cầu người dùng chỉnh các điểm điều khiển `AnimationCurve` thủ công. Đường cong phải liên tục, mượt và cho hiệu quả phần tăng thêm giảm khi bán kính đã lớn, theo Q334–Q335.
- **[KHÔNG THAY ĐỔI QUYẾT ĐỊNH CŨ]** Q329–Q333 vẫn có hiệu lực: phạm vi nhặt thuộc Player, khác phạm vi hút XP; bán kính cơ sở cấu hình trong Inspector; hiệu ứng tăng/giảm tính theo phần trăm bán kính cơ sở và cộng đại số; bán kính tối thiểu cố định chỉnh Inspector. Cách chuyển đổi từ tổng phần trăm sang mức tăng hiệu lực sau giảm dần chưa được xác định, không tự viết lại Q332.
- **[CHƯA CHỐT]** Công thức toán học cụ thể, tên và số lượng hệ số, giới hạn hợp lệ/giá trị mặc định của hệ số, có hay không giới hạn bán kính tối đa tuyệt đối, cách kết hợp tăng/giảm và bán kính tối thiểu. Không tự ấn định đường cong mũ, logarithm hoặc dạng khác chỉ từ việc chọn phương án B.
- **[TRẠNG THÁI]** Quyết định thiết kế GDD, chưa code/compile/test Unity; không sửa `main`.

#### Câu GDD Q337 — Phạm vi tác động của đường cong giảm dần

**[ĐÃ CHỐT — A: CHỈ GIẢM HIỆU QUẢ PHẦN TĂNG, 04/11/2026]** Người dùng xác nhận nguyên văn: “GDD — Q337 — Cách áp dụng đường cong giảm dần: A. Chỉ giảm hiệu quả phần tăng”.

- **[CHỈ ÁP DỤNG CHO TĂNG]** Đường cong giảm dần được thiết kế ở Q334–Q336 **chỉ làm giảm hiệu quả của phần tăng bán kính nhặt**, nghĩa là bán kính đã lớn thì cùng một mức tăng sẽ mang lại phần tăng thực tế nhỏ hơn. Các hiệu ứng **giảm** bán kính nhặt không bị đường cong này làm yếu đi; vẫn tính mức giảm theo phần trăm bán kính cơ sở đúng Q331–Q332.
- **[CỘNG DỒN VÀ GIỚI HẠN]** Vẫn tổng hợp các phần trăm tăng và giảm trên cùng bán kính cơ sở theo Q332, không nhân hiệu ứng tuần tự. Cần giữ phần giảm không chịu đường cong và áp dụng mức bán kính tối thiểu cố định cấu hình trong Inspector theo Q333. Phương trình hợp nhất cuối cùng chưa chốt; không được tự thay thế phép cộng đại số bằng nhân lần lượt.
- **[PHẠM VI]** Bán kính nhặt thuộc Player (Q329–Q330), áp dụng nhặt item bằng tương tác; XP tự hút trong phạm vi độc lập không chịu đường cong này.
- **[CHƯA CHỐT]** Dạng hàm giảm dần chính xác và hệ số trong Inspector; cách tính mức tăng hiệu lực khi đồng thời có nhiều hiệu ứng tăng/giảm; có hay không giới hạn tối đa tuyệt đối; giá trị cân bằng và các trường hợp biên.
- **[TRẠNG THÁI]** Đã chốt hành vi GDD; chưa code/compile/test Unity; không thay đổi `main`.

#### Câu GDD Q338 — Dạng công thức giảm hiệu quả tăng bán kính nhặt

**[ĐÃ CHỐT — B: ĐƯỜNG CONG GIẢM DẦN HƯỚNG TỚI GIỚI HẠN TỐI ĐA, 04/11/2026]** Người dùng chọn: “GDD — Q338 — Công thức đường cong giảm dần: B. Giảm dần hướng tới một giới hạn tối đa”.

- **[HÀNH VI ĐƯỜNG CONG]** Phần tăng bán kính nhặt có hiệu quả giảm dần **liên tục, mượt**, khiến bán kính tăng càng chậm khi **tiến gần giới hạn tối đa**. Đây là lựa chọn có giới hạn đích, khác các phương án logarithm hoặc căn bậc hai không có trần do riêng hàm đó.
- **[THÔNG SỐ]** Giữ Q336: một hoặc một vài hệ số trong Unity Inspector cho hệ thống tự tính đường cong; **chưa xác định** công thức cụ thể (ví dụ dạng tiệm cận nào), giá trị giới hạn, hệ số hay quan hệ của giới hạn với bán kính cơ sở. Không tự gán trần số học hoặc mặc định chỉ số.
- **[TƯƠNG THÍCH Q329–Q337]** Bán kính nhặt thuộc Player, khác phạm vi hút XP; hiệu ứng tăng/giảm tính theo phần trăm bán kính cơ sở và cộng dồn theo Q332, không nhân tuần tự. Theo Q337, **chỉ phần tăng** chịu hiệu quả giảm dần; các hiệu ứng giảm vẫn áp dụng bình thường. Bán kính tối thiểu cố định chỉnh Inspector theo Q333 luôn được bảo toàn. Cách kết hợp đường cong, phần giảm và ràng buộc giới hạn vẫn phải chốt chi tiết trước khi có phương trình thực thi.
- **[CHƯA CHỐT]** Giá trị/kiểu cấu hình giới hạn tối đa (cố định hay theo bán kính cơ sở), hình thức tiệm cận hay có thể chạm trần, loại hàm/hệ số, trường hợp cấu hình trần thấp hơn cơ sở hoặc tối thiểu, và cách tính khi đồng thời có hiệu ứng tăng/giảm.
- **[TRẠNG THÁI]** Quyết định thiết kế GDD, chưa code/compile/test Unity; không sửa `main`.

#### Câu GDD Q339 — Cách xác định giới hạn bán kính nhặt tối đa

**[ĐÃ CHỐT — A: GIÁ TRỊ CỐ ĐỊNH CHỈNH INSPECTOR, 04/11/2026]** Người dùng xác nhận nguyên văn: “GDD — Q339 — Cách xác định giới hạn bán kính nhặt tối đa: A. Giá trị cố định chỉnh Inspector”.

- **[GIỚI HẠN TỐI ĐA]** Giới hạn đích của đường cong tăng bán kính nhặt Player là **một giá trị bán kính tuyệt đối, cố định, chỉnh trực tiếp trong Unity Inspector theo đơn vị Unity unit**. Giới hạn này không tính bằng tỷ lệ phần trăm của bán kính cơ sở; đổi bán kính cơ sở không tự làm đổi con số giới hạn tối đa đã cấu hình.
- **[TƯƠNG THÍCH Q329–Q338]** Bán kính nhặt là thuộc Player; các hiệu ứng tăng/giảm tính phần trăm trên bán kính cơ sở và cộng dồn theo Q332. Chỉ phần tăng chịu hiệu quả giảm dần liên tục theo đường cong mượt (Q334–Q337) tiến tới giới hạn cố định (Q338–Q339), phần giảm không chịu đường cong. Bán kính tối thiểu cố định chỉnh Inspector theo Q333 vẫn được giữ; XP dùng phạm vi hút độc lập.
- **[CHƯA CHỐT]** Con số giới hạn tối đa mặc định; công thức tiệm cận và các hệ số giảm dần; cách xử lý cấu hình giới hạn tối đa nhỏ hơn bán kính cơ sở hoặc bán kính tối thiểu; cách giải quyết các hiệu ứng tăng/giảm đồng thời và việc đường cong có đạt chính xác giá trị trần hay chỉ tiến dần đến gần trần. Không tự áp công thức hoặc giá trị số ngoài quyết định này.
- **[TRẠNG THÁI]** Chỉ chốt thiết kế GDD; chưa code/compile/test Unity; không thay đổi `main`.

#### Câu GDD Q340 — Giới hạn tối đa nhỏ hơn bán kính cơ sở

**[ĐÃ CHỐT — B: LUÔN GIỚI HẠN BÁN KÍNH THỰC TẾ Ở GIÁ TRỊ TỐI ĐA, 04/11/2026]** Người dùng xác nhận nguyên văn: “GDD — Q340 — Xử lý khi giới hạn tối đa thấp hơn bán kính cơ sở: B. Luôn giới hạn bán kính thực tế ở giá trị tối đa”.

- **[GIỚI HẠN THỰC TẾ]** Khi bán kính nhặt cơ sở của Player trong Unity Inspector lớn hơn giới hạn tối đa cố định ở Q339, **bán kính nhặt thực tế không được vượt qua giới hạn tối đa**. Không giữ nguyên giá trị cơ sở lớn hơn giới hạn và không coi riêng tình huống này là lỗi bắt buộc chỉnh Inspector trước khi chơi.
- **[ÁP DỤNG CHUNG]** Giới hạn tối đa là ràng buộc của **bán kính nhặt hiệu lực**, kể cả khi bán kính đã có hiệu ứng tăng. Đường cong mượt giảm hiệu quả phần tăng hướng tới trần theo Q334–Q338 tiếp tục được giữ. Hiệu ứng giảm theo % của bán kính cơ sở (Q331–Q332) không bị đường cong giảm dần làm yếu đi (Q337). XP hút trong phạm vi độc lập.
- **[CHƯA CHỐT — XUNG ĐỘT GIỚI HẠN]** Nếu người dùng đặt giới hạn tối thiểu đã chốt Q333 **lớn hơn** giới hạn tối đa Q339, hai ràng buộc mâu thuẫn; **không tự quyết** ưu tiên giới hạn nào, tự đổi giá trị hay cảnh báo cấu hình. Công thức tổng hợp phần tăng có đường cong, phần giảm và hai giới hạn cũng chưa được chốt.
- **[TRẠNG THÁI]** Đã chốt GDD Q340; chưa code/compile/test Unity; không chỉnh `main`.

#### Câu GDD Q341 — Xử lý khi bán kính nhặt tối thiểu lớn hơn tối đa

**[ĐÃ CHỐT — B: TỰ ĐIỀU CHỈNH GIỚI HẠN TỐI ĐA BẰNG TỐI THIỂU, 04/11/2026]** Người dùng xác nhận nguyên văn: “GDD — Q341 — Xử lý khi bán kính tối thiểu lớn hơn tối đa: B. Tự điều chỉnh giới hạn tối đa bằng tối thiểu”.

- **[XỬ LÝ CẤU HÌNH MÂU THUẪN]** Nếu giá trị bán kính nhặt tối thiểu cấu hình trong Unity Inspector **lớn hơn** giá trị giới hạn tối đa, hệ thống **tự nâng giới hạn tối đa lên bằng giới hạn tối thiểu**. Không hạ giới hạn tối thiểu, không giữ cấu hình mâu thuẫn và không chỉ hiện cảnh báo để chờ người dùng sửa.
- **[ƯU TIÊN GIỚI HẠN]** Với hai giá trị sau khi được chuẩn hóa, bán kính nhặt hiệu lực luôn nằm trong khoảng từ tối thiểu đến tối đa, kể cả khi bán kính cơ sở đặt cao hơn trần (Q340) hoặc hiệu ứng giảm mạnh (Q333). Giới hạn tối đa vẫn là giá trị cố định chỉnh trong Inspector theo Q339; việc tự điều chỉnh chỉ giải quyết trường hợp tối thiểu lớn hơn tối đa.
- **[GIỮ QUY TẮC CŨ]** Q329–Q338 vẫn áp dụng: bán kính nhặt thuộc Player, tách biệt hút XP; hiệu ứng tăng/giảm biểu diễn theo phần trăm bán kính cơ sở và cộng dồn; chỉ phần tăng chịu đường cong giảm hiệu quả mượt tiến tới trần, phần giảm không bị đường cong làm yếu.
- **[CHƯA CHỐT]** Thời điểm và cách ghi giá trị tự điều chỉnh vào dữ liệu Inspector/serialized, giá trị mặc định của hai giới hạn, công thức đường cong cụ thể và các hệ số; không tự suy ra chi tiết chưa được người dùng duyệt.
- **[TRẠNG THÁI]** Chỉ chốt thiết kế GDD, chưa code/compile/test Unity; không sửa `main`.

#### Câu GDD Q342 — Cách đường cong tăng bán kính nhặt tiến tới giới hạn tối đa

**[ĐÃ CHỐT — A: TIỆM CẬN GIỚI HẠN TỐI ĐA, 04/11/2026]** Người dùng xác nhận nguyên văn: “GDD — Q342 — Cách đường cong đạt giới hạn tối đa: A. Tiệm cận giới hạn tối đa”.

- **[CÁCH TIẾN TỚI GIỚI HẠN]** Với trường hợp có khoảng tăng khả dụng và các hiệu ứng tăng bán kính, đường cong giảm dần theo Q334–Q339 phải **tiệm cận giới hạn tối đa**: mỗi phần tăng tiếp theo ngày càng kém hiệu quả, bán kính tiến gần trần nhưng **không tự chạm chính xác trần chỉ nhờ đường cong**, dù tích lũy nhiều hiệu ứng tăng. Không dùng cơ chế đặt bán kính bằng trần khi đạt một lượng nâng cấp hữu hạn do riêng đường cong.
- **[PHÂN BIỆT TRẦN VÀ TIỆM CẬN]** Q340 vẫn có hiệu lực: khi **bán kính cơ sở** đã vượt giới hạn tối đa, bán kính **thực tế** vẫn phải bị giới hạn ở trần; Q341 tự nâng trần lên sàn nếu hai giới hạn mâu thuẫn. Đây là ràng buộc cấu hình, **không phải đường cong tăng tự chạm trần**. Không diễn giải “tiệm cận” thành vô hiệu hóa trần cứng.
- **[GIỮ CƠ CHẾ]** Q329–Q339: bán kính nhặt thuộc Player, độc lập với hút XP; phần tăng/giảm dựa trên bán kính cơ sở và cộng dồn theo Q332; **chỉ phần tăng** chịu đường cong mượt giảm hiệu quả theo Q337; phần giảm không bị đường cong điều chỉnh; giới hạn trên/dưới chỉnh Inspector. Không tự chọn hàm toán học, hệ số hay thông số số học.
- **[CHƯA CHỐT]** Phương trình tiệm cận cụ thể, hệ số giảm dần và giá trị Inspector mặc định, phương pháp kết hợp với hiệu ứng giảm đồng thời, sai số tính toán số thực, xử lý giá trị cấu hình biên.
- **[TRẠNG THÁI]** Đã chốt thiết kế GDD; chưa code/compile/test Unity; không sửa `main`.

#### Câu GDD Q343 — Lựa chọn dạng hàm tiệm cận

**[ĐÃ CHỐT — A: HÀM MŨ TIỆM CẬN, XÁC NHẬN SAU Q343 D, 04/11/2026]** Trả lời ban đầu của người dùng: “GDD — Q343 — Chọn dạng hàm tiệm cận: D. Khác / Chưa quyết định. Ghi chú: tôi không biết, lựa chon cái nào phù hợp”. AI đã tư vấn ưu tiên hàm mũ. Sau đó người dùng **chính thức xác nhận**: “GDD — Q343 — Xác nhận dạng hàm tiệm cận: A. Hàm mũ tiệm cận”. **Lựa chọn A thay thế trạng thái chưa chốt trước đó trong cùng Q343**, không tạo câu hỏi mới.

- **[ĐÃ CHỐT]** Dùng **hàm mũ tiệm cận** để tính hiệu quả tăng bán kính nhặt Player. Khi tổng phần trăm tăng lớn lên, bán kính tăng liên tục, mượt, tăng thêm ít dần và tiến tới giới hạn tối đa cố định trong Inspector. Đường cong không tự chạm chính xác trần chỉ do các hiệu ứng tăng theo Q342.
- **[CẤU HÌNH]** Dùng một hoặc vài **hệ số chỉnh trong Unity Inspector** để hệ thống tự tính đường cong theo Q336, không yêu cầu chỉnh các điểm AnimationCurve thủ công.
- **[GIỮ QUY TẮC ĐÃ CHỐT]** Q329–Q342: bán kính nhặt thuộc Player, không phải hút XP; hiệu ứng tăng/giảm theo % trên bán kính cơ sở và cộng dồn theo Q332; **chỉ phần tăng** đi qua hàm mũ, phần giảm không bị giảm hiệu quả; Min và Max cố định trong Inspector; Q340 áp giới hạn tối đa lên bán kính thực tế ngay cả khi cơ sở lớn hơn; Q341 tự nâng Max bằng Min nếu Min > Max.
- **[VÍ DỤ CÔNG THỨC CHƯA CHỐT]** `R_tăng = R_gốc + (R_max - R_gốc) × (1 - exp(-k × x))` chỉ là biểu thức tham khảo cho trường hợp `R_gốc < R_max`; không phải công thức cuối cùng đã được duyệt. **[CHƯA CHỐT]** Phương trình hoàn chỉnh, cách quy đổi x từ tổng %, hệ số k mặc định và khoảng hợp lệ, thứ tự áp dụng giảm và clamp, trường hợp cơ sở lớn hơn trần.
- **[TRẠNG THÁI]** Quyết định thiết kế; chưa code/compile/test Unity; không sửa `main`. Câu hỏi thực sự mới tiếp theo là **Q344**, không tăng chỉ mục cho việc sửa Q343.


#### Câu GDD Q344 — Mức độ cấu hình đường cong tăng bán kính nhặt

**[D + GHI CHÚ, 04/11/2026 — DỪNG HỎI CHI TIẾT KỸ THUẬT]** Người dùng trả lời: “GDD — Q344 — Cách điều chỉnh độ mạnh của đường cong: D. Khác / Chưa quyết định. Ghi chú: sao phức tạp vậy 1 cái đường cong tiệm cận cái tối đa thoi hỏi nhiều vl”.

- **[Ý ĐỊNH RÕ RÀNG]** Người dùng muốn **một cơ chế đường cong tăng bán kính nhặt tiệm cận giới hạn tối đa đơn giản**, không cần thêm chuỗi câu hỏi về việc có một hay hai hệ số, cách tham số hóa hoặc tinh chỉnh công thức.
- **[HƯỚNG XỬ LÝ]** Giữ nguyên tất cả lựa chọn đã chốt Q329–Q343, nhất là Q343 chọn hàm mũ tiệm cận, Q336 hệ số có thể chỉnh Inspector và Q339 giới hạn trên cố định Inspector. **Giao chi tiết số hệ số, lựa chọn công thức thực thi và giá trị mặc định cho giai đoạn lập trình/cân bằng gameplay**, với tiêu chí đơn giản và đáp ứng đúng hành vi đã duyệt; không coi phương án A/B/C của Q344 là được người dùng lựa chọn.
- **[QUY TẮC LÀM VIỆC]** Không tiếp tục hỏi các câu nhỏ về toán học, đường cong, hệ số hoặc ngoại lệ của cùng cơ chế; chỉ hỏi lại khi xuất hiện lựa chọn gameplay thực sự cần chủ dự án quyết định. Không tự chọn một đáp án Q344 rồi gán cho người dùng. Nếu chuyển sang chủ đề GDD khác về sau, mã câu mới kế tiếp là Q345.
- **[TRẠNG THÁI]** Đã ghi nhận ý kiến, không sửa `main`, chưa code/compile/test Unity.

#### Câu GDD Q345 — Xử lý khi túi đồ Player đầy

**[ĐÃ CHỐT — A: KHÔNG NHẶT, GIỮ VẬT PHẨM TRONG WORLD VÀ THÔNG BÁO TÚI ĐỒ ĐẦY, 04/11/2026]** Người dùng xác nhận nguyên văn: “GDD — Q345 — Xử lý khi túi đồ Player đầy: A. Không nhặt, giữ vật phẩm trong World và thông báo túi đồ đầy”.

- **[INVENTORY KHÔNG CÒN SỨC CHỨA CHO ITEM]** Khi Player nhấn tương tác nhặt vật phẩm nhưng **Inventory không thể nhận bất kỳ đơn vị nào của vật phẩm đó**, thao tác nhặt thất bại, **vật phẩm giữ nguyên trên mặt đất trong World** và Player nhận thông báo **túi đồ đầy**. Không xóa, không chuyển vào Inventory, không tự mở giao diện túi và không tự bỏ vật gần nhất để nhặt vật khác.
- **[GIỮ QUY TẮC NHẶT STACK TRƯỚC ĐÓ]** Q345 hỏi tình huống túi đầy/không thể chứa thêm, **không thay thế** quyết định §§56–59 và Q319–Q321: nếu Inventory vẫn chứa được **một phần** world pickup dạng stack, Player **vẫn tự nhặt tối đa phần chứa được**, còn lại giữ trên đất, hiển thị lại số lượng. Chỉ khi không nhận được đơn vị nào thì áp dụng thông báo túi đồ đầy theo Q345. Đây là cách hiểu nhất quán với Q321 đã chốt; không biến Q345 thành hủy luật nhặt một phần.
- **[PHẠM VI]** Áp dụng nhặt item phải vào Inventory qua phím tương tác mặc định F (Q319–Q322). XP tự hút và tiền cộng vào số dư riêng không phụ thuộc slot Inventory; không tự áp thông báo túi đồ đầy cho hai loại đó. Những vật phẩm hoàn trả từ tháo dỡ HouseCell/thiết bị có cơ chế rơi ra đất riêng theo các quyết định cũ.
- **[CHƯA CHỐT]** Hình thức và thời lượng hiển thị thông báo, hiệu ứng âm thanh/UI và các chi tiết kỹ thuật khác; không hỏi vi mô trừ khi cần quyết định gameplay quan trọng.
- **[TRẠNG THÁI]** Chốt GDD; chưa code/compile/test Unity, không chỉnh nhánh `main`.

#### Câu GDD Q346 — Mở rộng túi đồ trong quá trình chơi

**[ĐÃ CHỐT — B: MỞ RỘNG INVENTORY BẰNG NÂNG CẤP, 04/11/2026]** Người dùng xác nhận nguyên văn: “GDD — Q346 — Mở rộng túi đồ trong quá trình chơi: B. Mở rộng bằng nâng cấp”.

- **[GAMEPLAY]** Player có thể **tăng số ô chứa vật phẩm (Inventory slots) nhờ nâng cấp** trong quá trình chơi; số ô không bị cố định suốt một World. Việc tăng số ô là hiệu quả của nâng cấp, **không mặc định** yêu cầu chế tạo hoặc trang bị túi lớn hơn.
- **[TƯƠNG THÍCH CƠ CHẾ ĐÃ CHỐT]** Max Stack thông thường là 25 và công cụ/vũ khí có Max Stack = 1 theo §§58–59; nâng cấp số ô **không tự thay đổi Max Stack**. Khi túi không đủ chỗ, giữ luật nhặt một phần chồng theo §57, Q319–Q321 và Q345; nếu không thể chứa bất kỳ đơn vị nào, world pickup vẫn ở World và thông báo túi đầy. Mở rộng số ô giúp tăng sức chứa tổng mà không bỏ các luật đó.
- **[CHƯA CHỐT]** Nâng cấp Inventory thuộc nhóm thẻ khi Player lên Level, vật phẩm hiếm hoặc cơ chế khác; số ô mỗi cấp nâng cấp, có/không giới hạn tổng số ô, ô mặc định ban đầu và bố cục UI. Không tự suy diễn nguồn nâng cấp chỉ từ chữ “nâng cấp”.
- **[TRẠNG THÁI]** Chỉ chốt thiết kế GDD; chưa code/compile/test Unity; không sửa `main`.

---

## PHỤ LỤC B — SỔ CÂU HỎI GDD BỔ SUNG SAU Q188

**Phục hồi mã số (03/11/2026).** §§1–188 giữ nguyên số lịch sử. Q189 trở đi là **mã được gán hồi tố theo thứ tự ghi nhận trong GDD sau §188**, không phải mã đã hiển thị trong các chat cũ. Không có Q189 *bắt buộc* nghĩa là không cần ép đặt câu mới, **không phải ngừng đánh số**. Chữ `Q` là mã câu hỏi, không phải số mục bàn giao. Mã chỉ tăng khi có câu hỏi mới, cố định sau khi gán; câu trả lời D/Khác, ghi chú, đính chính hay hủy **giữ nguyên mã cũ**. Nếu thực sự có một câu hỏi mới thì cấp mã tiếp theo, không tái dùng. Nội dung quyết định mới nhất luôn ưu tiên hơn lịch sử bị đính chính.

| Mã câu | Chủ đề câu hỏi | Trả lời ghi nhận | Trạng thái |
|---|---|---|---|
| **Q189** | Quy luật xuất hiện Blood Moon | C + ghi chú | Đã ghi nhận — xem nội dung quyết định |
| **Q190** | Thời điểm Blood Moon lệch quanh trăng tròn | B | Lịch sử — xem đính chính mới nhất |
| **Q191** | Cảnh báo khi Blood Moon bắt đầu | C + ghi chú | Đã ghi nhận — xem nội dung quyết định |
| **Q192** | Thời lượng Blood Moon | A | Đã ghi nhận — xem nội dung quyết định |
| **Q193** | Tần suất Blood Moon | A | Đã ghi nhận — xem nội dung quyết định |
| **Q194** | Cơ chế Blood Moon tăng sức mạnh Zimbo | E + ghi chú A/B | Đã ghi nhận — xem nội dung quyết định |
| **Q195** | Nhịp xuất hiện Zimbo trong Blood Moon | C | Đã ghi nhận — xem nội dung quyết định |
| **Q196** | Xử lý Zimbo sau Blood Moon | A | Đã ghi nhận — xem nội dung quyết định |
| **Q197** | Phạm vi tăng sức mạnh Zimbo khi Blood Moon bắt đầu | A | Đã ghi nhận — xem nội dung quyết định |
| **Q198** | HP Zimbo khi buff Blood Moon thay đổi | A | Đã ghi nhận — xem nội dung quyết định |
| **Q199** | Hiển thị lịch World và trăng tròn | D + ghi chú | Chốt một phần / xem cập nhật |
| **Q200** | Số lần trăng tròn mỗi tháng World | B | Đã ghi nhận — xem nội dung quyết định |
| **Q201** | Cách tính lịch World | C | Đã ghi nhận — xem nội dung quyết định |
| **Q202** | Chu kỳ trăng trên lịch dương | B | Đã ghi nhận — xem nội dung quyết định |
| **Q203** | Liên kết ngày Blood Moon với trăng tròn | C | Đã ghi nhận — xem nội dung quyết định |
| **Q204** | Cách chọn ngày trăng tròn/Blood Moon | A | Đã ghi nhận — xem nội dung quyết định |
| **Q205** | Độ dài tháng trong lịch World | A | Đã ghi nhận — xem nội dung quyết định |
| **Q206** | Ngày bắt đầu World mới | A | Đã ghi nhận — xem nội dung quyết định |
| **Q207** | Năm bắt đầu World mới | D | Đã ghi nhận — xem nội dung quyết định |
| **Q208** | Giờ bắt đầu World mới | A | Đã ghi nhận — xem nội dung quyết định |
| **Q209** | Thời lượng một ngày World | D | Đã ghi nhận — xem nội dung quyết định |
| **Q210** | Chu kỳ sáng/tối World | B | Đã ghi nhận — xem nội dung quyết định |
| **Q211** | Quy tắc Pause khi mở giao diện | C | Lịch sử — xem đính chính mới nhất |
| **Q212** | Xử lý lượt chọn thẻ chưa sử dụng | B | Đã ghi nhận — xem nội dung quyết định |
| **Q213** | Bộ thẻ nâng cấp khi đóng giao diện mà chưa chọn | A | Đã ghi nhận — xem nội dung quyết định |
| **Q214** | Quy tắc trùng thẻ khi roll lại | B | Đã ghi nhận — xem nội dung quyết định |
| **Q215** | Xử lý khi không còn thẻ hợp lệ để roll | C | Đã ghi nhận — xem nội dung quyết định |
| **Q216** | Giới hạn cấp thẻ nâng cấp | B | Đã ghi nhận — xem nội dung quyết định |
| **Q217** | Xử lý thẻ nâng cấp đã đạt Max Level | A | Đã ghi nhận — xem nội dung quyết định |
| **Q218** | Xử lý khi pool mở rộng vẫn hết thẻ roll hợp lệ | D | Chốt một phần / xem cập nhật |
| **Q219** | Khi mọi thẻ hợp lệ đều đang hiển thị và không còn ứng viên reroll | D | Đã ghi nhận — xem nội dung quyết định |
| **Q220** | Số thẻ hiển thị mỗi lượt nâng cấp | A | Đã ghi nhận — xem nội dung quyết định |
| **Q221** | Xử lý khi pool chỉ còn 1–2 loại thẻ hợp lệ | C | Đã ghi nhận — xem nội dung quyết định |
| **Q222** | Thẻ dự phòng reroll cuối game | A | Đã ghi nhận — xem nội dung quyết định |
| **Q223** | Làm mới thẻ và quyền reroll giữa các lượt nâng cấp | A | Đã ghi nhận — xem nội dung quyết định |
| **Q224** | Điều hướng UI giữa các lượt nâng cấp tích lũy | A | Đã ghi nhận — xem nội dung quyết định |
| **Q225** | Xử lý UI khi hoàn tất lượt nâng cấp cuối cùng | A | Đã ghi nhận — xem nội dung quyết định |
| **Q226** | Save/Load trạng thái thẻ nâng cấp | A | Đã ghi nhận — xem nội dung quyết định |
| **Q227** | Trạng thái UI nâng cấp sau khi Load World | A | Đã ghi nhận — xem nội dung quyết định |
| **Q228** | Hiển thị lượt nâng cấp đang chờ trên HUD | A | Đã ghi nhận — xem nội dung quyết định |
| **Q229** | Xử lý lượt nâng cấp chưa chọn khi Player chết | A | Đã ghi nhận — xem nội dung quyết định |
| **Q230** | Xử lý UI nâng cấp đang mở khi Player chết | A | Đã ghi nhận — xem nội dung quyết định |
| **Q231** | Xử lý thẻ nâng cấp hiếm nhặt trong World | A | Lịch sử — xem đính chính mới nhất |
| **Q232** | Nâng cấp từ thẻ hiếm nhặt trong World khi Player chết | A | Đã ghi nhận — xem nội dung quyết định |
| **Q233** | Độ hiếm của ba thẻ khi sử dụng lượt nhận từ nhặt thẻ hiếm | A | Đã ghi nhận — xem nội dung quyết định |
| **Q234** | Số bậc độ hiếm thẻ nâng cấp | B | Đã ghi nhận — xem nội dung quyết định |
| **Q235** | Xác suất bậc thẻ theo tiến trình | A | Đã ghi nhận — xem nội dung quyết định |
| **Q236** | Tỷ lệ bốn bậc thẻ | A | Đã ghi nhận — xem nội dung quyết định |
| **Q237** | Cách rút độ hiếm ba thẻ | A | Đã ghi nhận — xem nội dung quyết định |
| **Q238** | Bậc độ hiếm không còn ứng viên hợp lệ | A | Đã ghi nhận — xem nội dung quyết định |
| **Q239** | Độ hiếm khi reroll | A | Đã ghi nhận — xem nội dung quyết định |
| **Q240** | Chọn loại nâng cấp trong cùng bậc | A | Đã ghi nhận — xem nội dung quyết định |
| **Q241** | Phân loại độ hiếm nâng cấp | A | Lịch sử — xem đính chính mới nhất |
| **Q242** | Sức mạnh theo độ hiếm | A | Đã ghi nhận — xem nội dung quyết định |
| **Q243** | Cách thể hiện sức mạnh theo độ hiếm | C | Đã ghi nhận — xem nội dung quyết định |
| **Q244** | Phân bổ sức mạnh từng thẻ | B | Đã ghi nhận — xem nội dung quyết định |
| **Q245** | Phát triển hiệu ứng nâng cấp khi lên cấp | A | Đã ghi nhận — xem nội dung quyết định |
| **Q246** | Cách tăng cấp thẻ có cơ chế đặc biệt | A | Đã ghi nhận — xem nội dung quyết định |
| **Q247** | Kiểu tăng sức mạnh khi chọn lại thẻ | D + ghi chú | Đã ghi nhận — xem nội dung quyết định |
| **Q248** | Cách tính phần trăm tăng chỉ số | A | Đã ghi nhận — xem nội dung quyết định |
| **Q249** | Cơ sở tính phần trăm từ thẻ | A | Đã ghi nhận — xem nội dung quyết định |
| **Q250** | Cách kết hợp nhiều thẻ cùng tăng một chỉ số | A | Đã ghi nhận — xem nội dung quyết định |
| **Q251** | Phạm vi áp dụng giới hạn mềm | D | Đã ghi nhận — xem nội dung quyết định |
| **Q252** | Phạm vi giới hạn nâng cấp Lv50 | A | Lịch sử — xem đính chính mới nhất |
| **Q253** | Thẻ dự phòng khi mọi nâng cấp đã Max Level | A | Lịch sử — xem đính chính mới nhất |
| **Q254** | Độ hiếm của thẻ Hồi máu và Nhận tiền | D | Đã ghi nhận — xem nội dung quyết định |
| **Q255** | Tăng cấp khi chọn phiên bản khác độ hiếm của cùng loại nâng cấp | D | Đã ghi nhận — xem nội dung quyết định |
| **Q256** | Giới hạn tổng lượt chọn thẻ nâng cấp | C + ghi chú | Đã ghi nhận — xem nội dung quyết định |
| **Q257** | Phạm vi cấu hình thẻ vô hạn trong Inspector | A | Đã ghi nhận — xem nội dung quyết định |
| **Q258** | Xử lý xung đột IsUnlimited và Max Level | D | Đã ghi nhận — xem nội dung quyết định |
| **Q259** | Reroll khi không còn thẻ thay thế hợp lệ | A | Đã ghi nhận — xem nội dung quyết định |
| **Q260** | Điều khiển Player khi mở UI nâng cấp | D | Đã ghi nhận — xem nội dung quyết định |
| **Q261** | Bắn thủ công khi mở UI nâng cấp trong Multiplayer | A | Đã ghi nhận — xem nội dung quyết định |
| **Q262** | Phạm vi Pause khi mở UI nâng cấp trong Single-player | A | Đã ghi nhận — xem nội dung quyết định |
| **Q263** | Công dụng của tiền trong game V1 | D | Đã ghi nhận — xem nội dung quyết định |
| **Q264** | Xử lý thẻ Hồi máu khi Player đầy HP | Đã chốt bổ sung | Đã ghi nhận — xem nội dung quyết định |
| **Q265** | Vị trí và trang bị khi hồi sinh bằng tiền | A | Đã ghi nhận — xem nội dung quyết định |
| **Q266** | Pause World trong cửa sổ hồi sinh 5 giây | A | Đã ghi nhận — xem nội dung quyết định |
| **Q267** | World sau khi hết 5 giây không hồi sinh bằng tiền | A | Đã ghi nhận — xem nội dung quyết định |
| **Q268** | Xử lý Save World cũ khi hết 5 giây hồi sinh | A | Đã ghi nhận — xem nội dung quyết định |
| **Q269** | Cách chọn Seed khi tạo World mới | A | Đã ghi nhận — xem nội dung quyết định |
| **Q270** | Cách tính giá hồi sinh bằng tiền | A | Đã ghi nhận — xem nội dung quyết định |
| **Q271** | Giới hạn Reroll mua thêm bằng tiền | B | Đã ghi nhận — xem nội dung quyết định |
| **Q272** | Cách tính giá Reroll mua thêm bằng tiền | B | Đã ghi nhận — xem nội dung quyết định |
| **Q273** | Công thức tăng giá Reroll mua bằng tiền | B | Đã ghi nhận — xem nội dung quyết định |
| **Q274** | Quy tắc làm tròn giá Reroll mua bằng tiền | A | Đã ghi nhận — xem nội dung quyết định |
| **Q275** | Giới hạn giá Reroll mua bằng tiền | A | Đã ghi nhận — xem nội dung quyết định |
| **Q276** | Xử lý khi không đủ tiền mua Reroll | A | Đã ghi nhận — xem nội dung quyết định |
| **Q277** | Xử lý nút hồi sinh khi không đủ tiền | B | Đã ghi nhận — xem nội dung quyết định |
| **Q278** | Vị trí xuất hiện của Player khi tạo World mới | A | Đã ghi nhận — xem nội dung quyết định |
| **Q279** | Điều kiện an toàn khi Spawn ngẫu nhiên | C | Lịch sử — xem đính chính mới nhất |
| **Q280** | Khoảng cách an toàn khi Spawn | D / đính chính | Hủy câu hỏi sai giả định |
| **Q281** | Cách Player thu thập XP từ Zimbo | B | Đã ghi nhận — xem nội dung quyết định |
| **Q282** | Xử lý XP chưa nhặt khi Chunk unload hoặc Save/Load | A | Đã ghi nhận — xem nội dung quyết định |
| **Q283** | Xử lý nhiều vật XP trên mặt đất | B | Đã chốt — mỗi vật XP riêng, không tự gộp |
| **Q284** | Thời gian tồn tại của XP chưa nhặt | A | Đã chốt — không tự mất theo thời gian, tồn tại đến khi nhặt hoặc World kết thúc |
| **Q285** | XP bị công trình hoặc vật cản chắn | A | Đã chốt — XP hút và bay xuyên qua vật cản đến Player |
| **Q286** | XP đang được hút khi Player đi ra xa | B | Đã chốt — XP dừng lại tại chỗ, hút tiếp khi Player trở vào phạm vi |
| **Q287** | Quy luật XP cần để lên cấp | C | Đã chốt — XP yêu cầu tăng theo tỷ lệ % sau mỗi Level |
| **Q288** | Giá trị XP do từng loại Zimbo rơi ra | C | Đã chốt — phụ thuộc loại Zimbo, tăng theo ngày World và chỉnh Inspector |
| **Q289** | Công thức tăng XP Zimbo theo ngày World | B | Đã chốt — tăng theo tỷ lệ phần trăm mỗi ngày World |
| **Q290** | Cách tính phần trăm tăng XP theo ngày World | A | Đã chốt — lũy tiến trên XP của ngày World trước |
| **Q291** | Giá trị XP đã rơi khi ngày World thay đổi | A | Đã chốt — theo ngày Zimbo chết, không đổi dù nhặt ngày khác |
| **Q292** | Số vật XP rơi khi một Zimbo bị tiêu diệt | A | Đã chốt — mỗi Zimbo rơi một vật chứa toàn bộ XP |
| **Q293** | XP nhận được đủ để lên nhiều Level | A | Đã chốt — lên tất cả Level đủ XP, cộng lượt nâng cấp chờ theo Level, giữ XP dư |
| **Q294** | Giới hạn Level tối đa của Player | A | Đã chốt — không giới hạn Level Player, tiếp tục nhận XP và lên Level |
| **Q295** | Quy tắc làm tròn XP | A | Đã chốt — làm tròn lên cho cả ngưỡng XP lên Level và XP thưởng Zimbo |
| **Q296** | XP thưởng trong Blood Moon | A | Đã chốt — không có thưởng XP riêng cho Blood Moon, vẫn tính theo loại Zimbo và ngày World |
| **Q297** | Cách tính tăng phần trăm ngưỡng XP lên Level | A | Đã chốt — lũy tiến dựa trên ngưỡng XP của Level trước, làm tròn lên từng lần |
| **Q298** | Tỷ lệ tăng XP theo ngày của từng loại Zimbo | A | Đã chốt — một tỷ lệ phần trăm chung cho mọi loại, XP cơ sở từng loại vẫn riêng |
| **Q299** | Cách vật XP di chuyển khi được hút về Player | C | Đã chốt — tốc độ hút tăng khi càng gần Player, chỉnh Inspector |
| **Q300** | Thời điểm bắt đầu tăng XP Zimbo theo ngày World | A | Đã chốt — ngày đầu dùng XP cơ sở, bắt đầu tăng từ ngày thứ hai |
| **Q301** | Hiển thị Level và XP trên HUD | B | Đã chốt — Level luôn hiện, thanh XP tạm hiện khi nhận XP hoặc lên Level |
| **Q302** | Cách hiển thị HP của Player trên HUD | A | Đã chốt — luôn hiện thanh HP kèm số HP hiện tại và tối đa |
| **Q303** | Hiển thị đói và khát trên HUD | D + ghi chú | Đã chốt theo ghi chú — chỉ hiện 2 thanh, không số chi tiết |
| **Q304** | Hiển thị vũ khí đang trang bị trên HUD | C | Đã chốt — không hiện biểu tượng/tên vũ khí thường trực, xem Inventory |
| **Q305** | Thời gian hiển thị thanh XP trên HUD | A | Đã chốt — làm mới thời gian mỗi lần nhận XP/lên Level, thời lượng chỉnh Inspector |
| **Q306** | Thông tin số trên thanh XP tạm thời của HUD | B | Đã chốt — hiển thị XP đang tích lũy / ngưỡng XP lên Level tiếp theo |
| **Q307** | Hiển thị số lượng đạn trên HUD | A | Đã chốt — luôn hiển thị số đạn hiện tại / sức chứa băng khi cầm súng |
| **Q308** | Hiển thị giờ World trên HUD | A | Đã chốt — giờ:phút luôn hiện cùng ngày/tháng World |
| **Q309** | Hiển thị năm trên HUD | A | Đã chốt — luôn hiện ngày/tháng/năm và giờ:phút |
| **Q310** | Hiển thị số tiền trên HUD | A | Đã chốt — luôn hiển thị số tiền hiện có của Player |
| **Q311** | Nguồn kiếm tiền trong World | D | Đã chốt — Thẻ Nhận tiền, Zimbo và Loot |
| **Q312** | Cách nhận tiền từ Zimbo | B | Đã chốt — vật tiền rơi trên đất, Player chủ động nhặt, không tự hút |
| **Q313** | Xác suất và khoảng tiền rơi từ Zimbo | B + ghi chú | Đã chốt — tỷ lệ rơi riêng theo loại, số tiền ngẫu nhiên trong khoảng; Min/Max chưa chốt |
| **Q314** | Khoảng tiền rơi theo từng loại Zimbo | B | Đã chốt — một khoảng Min/Max tiền chung, tỷ lệ rơi vẫn riêng theo loại |
| **Q315** | Tiền chưa nhặt khi Chunk unload hoặc Save/Load | A | Đã chốt — bảo toàn vật tiền chưa nhặt trong cùng World qua Chunk unload và Save/Load |
| **Q316** | Thời gian tồn tại của tiền rơi chưa nhặt | B + ghi chú 60s (đính chính A) | Đã chốt — tự mất sau 60 giây mặc định, thời lượng chỉnh Inspector; A cũ không còn hiệu lực |
| **Q317** | Bộ đếm 60 giây khi Chunk unload | B | Đã chốt — vẫn đếm theo thời gian World, hết hạn không còn vật tiền khi Chunk load lại |
| **Q318** | Số vật tiền rơi từ một Zimbo | A | Đã chốt — một vật tiền chứa toàn bộ số tiền của lần rơi |
| **Q319** | Cách Player nhặt tiền và item trên World | A + ghi chú | Đã chốt — trong phạm vi, bấm tương tác không cần ngắm; áp dụng mọi item có thể nhặt, trừ XP |
| **Q320** | Nhặt nhiều vật phẩm trong cùng phạm vi | A | Đã chốt — mỗi lần nhấn tương tác nhặt một world pickup gần Player nhất, trừ XP |
| **Q321** | Khi vật gần nhất không thể nhặt vì Inventory đầy | B | Đã chốt — chỉ xét vật gần nhất, thông báo Inventory đầy, không chuyển sang vật khác |
| **Q322** | Phím nhặt vật phẩm mặc định và mong muốn đổi phím | B + ghi chú | Đã chốt F mặc định; phạm vi Settings được làm rõ ở Q323 |
| **Q323** | Phạm vi cho phép đổi phím trong Settings | A | Đã chốt — tất cả phím điều khiển gameplay trên PC có thể gán lại trong Settings |
| **Q324** | Xử lý khi gán trùng phím trong Settings | A | Đã chốt — chặn gán trùng, cảnh báo và yêu cầu Player chọn phím khác |
| **Q325** | Phạm vi lưu cấu hình gán lại phím | A | Đã chốt — lưu trên thiết bị, dùng chung mọi World và giữ sau khi mở lại game |
| **Q326** | Khôi phục phím điều khiển mặc định | A | Đã chốt — có nút khôi phục toàn bộ phím điều khiển về mặc định |
| **Q327** | Cho phép thay đổi nút chuột trong Settings | B | Đã chốt — chỉ gán lại phím bàn phím; nút chuột gameplay giữ mặc định |
| **Q328** | Xác nhận trước khi khôi phục phím mặc định | A | Đã chốt — hiện hộp thoại Xác nhận/Hủy; chỉ khôi phục khi xác nhận, Hủy giữ nguyên |
| **Q329** | Phạm vi nhặt vật phẩm trong World thuộc về ai | D + ghi chú | Chốt một phần — phạm vi thuộc Player, không đặt theo item; chi tiết cấu hình được làm rõ tại Q330 |
| **Q330** | Cấu hình bán kính nhặt của Player | C | Đã chốt — bán kính cơ sở chỉnh trong Inspector; có thể thay đổi do nâng cấp hoặc hiệu ứng gameplay |
| **Q331** | Cách tính thay đổi bán kính nhặt của Player | B | Đã chốt — tăng/giảm theo phần trăm bán kính cơ sở của Player; phép cộng dồn được chốt ở Q332 |
| **Q332** | Cộng dồn nhiều hiệu ứng thay đổi bán kính nhặt | A | Đã chốt — cộng mọi phần trăm tăng, trừ mọi phần trăm giảm, áp dụng một lần trên bán kính cơ sở |
| **Q333** | Giới hạn bán kính nhặt tối thiểu của Player | B | Đã chốt — bán kính tối thiểu cố định chỉnh Inspector; áp giới hạn sau phép cộng dồn % |
| **Q334** | Giới hạn bán kính nhặt tối đa và hiệu quả tăng giảm dần | D + ghi chú | Chốt định hướng — bán kính càng lớn thì phần tăng thêm càng nhỏ; chưa chọn công thức hoặc giới hạn tối đa tuyệt đối |
| **Q335** | Cách giảm hiệu quả tăng bán kính nhặt | A | Đã chốt — hiệu quả phần tăng bán kính giảm dần liên tục theo đường cong mượt; công thức và tham số chưa chốt |
| **Q336** | Cách cấu hình đường cong giảm dần | B | Đã chốt — chỉnh một hoặc vài hệ số trong Inspector để hệ thống tự tính đường cong mượt; công thức và thông số chưa chốt |
| **Q337** | Cách áp dụng đường cong giảm dần | A | Đã chốt — đường cong chỉ làm giảm hiệu quả phần tăng bán kính; phần giảm vẫn tính bình thường trên bán kính cơ sở |
| **Q338** | Công thức đường cong giảm dần | B | Đã chốt — đường cong mượt giảm hiệu quả phần tăng khi tiến gần giới hạn tối đa; giá trị trần và công thức chi tiết chưa chốt |
| **Q339** | Cách xác định giới hạn bán kính nhặt tối đa | A | Đã chốt — giới hạn tối đa là bán kính cố định bằng Unity unit, chỉnh trực tiếp Inspector, không theo % bán kính cơ sở |
| **Q340** | Xử lý khi giới hạn tối đa thấp hơn bán kính cơ sở | B | Đã chốt — luôn khống chế bán kính nhặt thực tế không vượt mức tối đa, kể cả bán kính cơ sở lớn hơn |
| **Q341** | Xử lý khi bán kính nhặt tối thiểu lớn hơn tối đa | B | Đã chốt — tự điều chỉnh giới hạn tối đa bằng giới hạn tối thiểu, giữ giá trị tối thiểu |
| **Q342** | Cách đường cong đạt giới hạn tối đa | A | Đã chốt — đường cong tăng tiệm cận giới hạn tối đa, không chạm trần chính xác chỉ do tăng nâng cấp; giới hạn cứng Q340 vẫn có hiệu lực |
| **Q343** | Chọn dạng hàm tiệm cận | A (xác nhận sau D + ghi chú) | Đã chốt — dùng hàm mũ tiệm cận, hệ số chỉnh Inspector; công thức và hệ số cụ thể vẫn chưa chốt |
| **Q344** | Cách điều chỉnh độ mạnh của đường cong | D + ghi chú | Không chọn số hệ số; dừng hỏi vi mô về đường cong, giữ hàm mũ tiệm cận và chuyển chi tiết kỹ thuật sang triển khai Unity |
| **Q345** | Xử lý khi túi đồ Player đầy | A | Đã chốt — nếu không chứa được item thì không nhặt, để nguyên trong World và thông báo túi đầy; giữ luật nhặt một phần stack khi còn chỗ |
| **Q346** | Mở rộng túi đồ trong quá trình chơi | B | Đã chốt — Player tăng số ô Inventory bằng nâng cấp; không mặc định yêu cầu chế tạo hoặc trang bị túi |
| **Q347** | Nguồn nâng cấp mở rộng Inventory | A + ghi chú | Đã chốt — qua thẻ nâng cấp; có loại cộng +1, +2, +3 hoặc +4 ô tùy thẻ |
| **Q348** | Giới hạn tối đa số ô Inventory | B + ghi chú | Đã chốt — giới hạn số ô tối đa chỉnh Unity Inspector; khi đạt giới hạn, các thẻ tăng slot không xuất hiện nữa |
| **Q349** | Thẻ nâng cấp vượt giới hạn ô Inventory | B | Đã chốt — loại khỏi ứng viên mọi thẻ +slot vượt số ô còn thiếu tới giới hạn tối đa; không xuất hiện trong lượt chọn |
| **Q350** | Số ô Inventory ban đầu | B | Đã chốt — số ô ban đầu chỉnh được trong Unity Inspector; không cố định 10 ô hoặc mặc định theo độ khó |
| **Q351** | Sắp xếp vật phẩm trong Inventory | C | Đã chốt — kết hợp kéo thả thủ công và nút sắp xếp tự động |
| **Q352** | Gom Stack khi tự động sắp xếp Inventory | A | Đã chốt — tự gom Stack cùng loại đến giới hạn Stack, đồng thời sắp xếp lại Inventory |
| **Q353** | Thứ tự tự động sắp xếp Inventory | C | Đã chốt — cho Player chọn nhiều kiểu sắp xếp như theo nhóm, tên hoặc số lượng; vẫn tự gom Stack theo Q352 |
| **Q354** | Chia Stack vật phẩm trong Inventory | D + ghi chú | Đã chốt định hướng — thao tác quản lý/chia Stack tương tự Minecraft; chưa mặc định sao chép mọi phím tắt hay chức năng ngoài phạm vi chia Stack |
| **Q355** | Trạng thái World khi mở Inventory | B | Đã chốt — World không Pause, tiếp tục hoạt động bình thường; Zimbo vẫn di chuyển và tấn công |
| **Q356** | Điều khiển Player khi mở Inventory | B | Đã chốt — di chuyển bằng WASD, không tấn công khi Inventory mở |
| **Q357** | Thả vật phẩm từ Inventory ra World | C | Đã chốt — hỗ trợ kéo vật phẩm ra ngoài Inventory và dùng phím thả đồ |
| **Q358** | Số lượng vật phẩm được thả | C | Thả từng item hoặc cả Stack theo thao tác tương tự Minecraft |
| **Q359** | Vị trí vật phẩm khi thả ra World | A | Vật phẩm xuất hiện tại chân Player |
| **Q360** | Thời gian tồn tại của vật phẩm thả ra World | xem nội dung | Đã ghi nhận — xem mục Q360 |
| **Q361** | Gộp vật phẩm cùng loại trên mặt đất | A | Đã ghi nhận — xem mục Q361 |
| **Q362** | Thanh Hotbar của Player | xem nội dung | Đã ghi nhận — xem mục Q362 |
| **Q363** | Mối quan hệ giữa Hotbar và Inventory | A | Đã ghi nhận — xem mục Q363 |
| **Q364** | Số ô trang bị Hotbar | A | Đã ghi nhận — xem mục Q364 |
| **Q365** | Vị trí trang bị công cụ | A | Đã ghi nhận — xem mục Q365 |
| **Q366** | Cách sử dụng vật phẩm ở ô Hotbar số 4 | B | Đã ghi nhận — xem mục Q366 |
| **Q367** | Trang bị sau khi sử dụng vật phẩm ô 4 | A | Đã ghi nhận — xem mục Q367 |
| **Q368** | Sử dụng liên tục vật phẩm ở ô Hotbar số 4 | B | Đã ghi nhận — xem mục Q368 |
| **Q369** | Tự bổ sung vật phẩm vào Hotbar số 4 | B | Đã ghi nhận — xem mục Q369 |
| **Q370** | Thay thế vật phẩm đang có trong Hotbar | A | Đã ghi nhận — xem mục Q370 |
| **Q371** | Gộp Stack vật phẩm trong ô Hotbar số 4 | A | Đã ghi nhận — xem mục Q371 |
| **Q372** | Chuyển đổi ô Hotbar bằng con lăn chuột | A | Đã ghi nhận — xem mục Q372 |
| **Q373** | Tháo trang bị khỏi Hotbar | A | Đã ghi nhận — xem mục Q373 |
| **Q374** | Tháo trang bị khi Inventory đầy | A | Đã ghi nhận — xem mục Q374 |
| **Q375** | Gộp Stack khi tháo vật phẩm khỏi Hotbar | A | Đã ghi nhận — xem mục Q375 |
| **Q376** | Cuộn chuột khi mở Inventory | C | Đã ghi nhận — xem mục Q376 |
| **Q377** | Phím số khi mở Inventory | A | Đã ghi nhận — xem mục Q377 |
| **Q378** | Đóng Inventory khi đang cầm vật phẩm bằng chuột | A | Đã ghi nhận — xem mục Q378 |
| **Q379** | Inventory khi Player nhận sát thương | A | Đã ghi nhận — xem mục Q379 |
| **Q380** | Inventory khi Player chết | A | Đã ghi nhận — xem mục Q380 |
| **Q381** | Tháo vật phẩm đang được chọn khỏi Hotbar | A | Đã ghi nhận — xem mục Q381 |
| **Q382** | Hoán đổi trực tiếp giữa hai ô súng Hotbar | A | Đã ghi nhận — xem mục Q382 |
| **Q383** | Kéo vật phẩm vào ô Hotbar không phù hợp | A | Đã ghi nhận — xem mục Q383 |
| **Q384** | Ô đang chọn khi hoán đổi hai khẩu súng | A | Đã ghi nhận — xem mục Q384 |
| **Q385** | Dùng vật phẩm hồi phục khi chỉ số đã đầy | A | Đã ghi nhận — xem mục Q385 |
| **Q386** | Sử dụng vật phẩm Hotbar khi Inventory đang mở | A | Đã ghi nhận — xem mục Q386 |
| **Q387** | Mở Inventory khi vật phẩm đã bắt đầu được sử dụng | D | Đã ghi nhận — xem mục Q387 |
| **Q388** | Thời gian sử dụng thức ăn và nước uống | B | Đã ghi nhận — xem mục Q388 |
| **Q389** | Di chuyển khi đang ăn hoặc uống | B | Đã ghi nhận — xem mục Q389 |
| **Q390** | Tấn công khi đang ăn hoặc uống | B | Đã ghi nhận — xem mục Q390 |
| **Q391** | Vật phẩm khi quá trình ăn/uống bị hủy | A | Đã ghi nhận — xem mục Q391 |
| **Q392** | Nhận sát thương khi đang ăn hoặc uống | A | Đã ghi nhận — xem mục Q392 |
| **Q393** | Chuyển ô Hotbar khi đang ăn hoặc uống | A | Đã ghi nhận — xem mục Q393 |
| **Q394** | Di chuyển Stack vật phẩm đang ăn/uống trong Inventory | A | Đã ghi nhận — xem mục Q394 |
| **Q395** | Thả vật phẩm đang ăn/uống ra World | xem nội dung | Đã đính chính bởi Q396 |
| **Q396** | Một quy tắc chung cho mọi thao tác Inventory khi đang ăn/uống | D | Đã ghi nhận — xem mục Q396 |
| **Q397** | Các loại Zimbo thuộc phạm vi Game V1 | A | Có đính chính phạm vi V1 phía sau |
| **Q398** | Phân bố các loại Zimbo trong World | B | Đã ghi nhận — xem mục Q398 |
| **Q399** | Ngày World quyết định mở khóa Zimbo | A | Đã ghi nhận — xem mục Q399 |
| **Q400** | Các loại Zimbo đã mở tiếp tục có thể Spawn | A | Đã ghi nhận — xem mục Q400 |
| **Q401** | Ngày mở riêng cho Big, Axe và Shot | B | Đã ghi nhận — xem mục Q401 |
| **Q402** | Xác suất Spawn riêng cố định sau mở khóa | A | Đã ghi nhận — xem mục Q402 |
| **Q403** | Zombie_Axe: ném rìu, No-Axe và tùy chọn chủ động nhặt lại | A | Đã ghi nhận — xem mục Q403 |
| **Q404** | Zombie_Axe ưu tiên nhặt rìu trong quá trình truy tìm | B | Đã ghi nhận — xem mục Q404 |
| **Q405** | Zombie_Big: ba đòn thường rồi một đòn đánh mạnh xuống đất | A | Đã ghi nhận — xem mục Q405 |
| **Q406** | Second-Attack Zombie_Big tạo sóng tròn lan từ điểm nện đất, theo cơ chế Bat Wave | B | Đã ghi nhận — xem mục Q406 |
| **Q407** | Zombie_Small V1 chỉ dùng First-Attack; ghi nhớ động tác Second-Attack cho sau V1 | C | Đã ghi nhận — xem mục Q407 |
| **Q408** | Kiểm tra phạm vi và hướng đánh đúng thời điểm hiệu lực | A | Đã ghi nhận — xem mục Q408 |
| **Q409** | Zimbo dừng di chuyển trong lúc thực hiện animation cận chiến thông thường | A | Đã ghi nhận — xem mục Q409 |
| **Q410** | Khóa hướng đánh trong animation cận chiến | A | Đã ghi nhận — xem mục Q410 |
| **Q411** | Nhận sát thương thường không ngắt đòn; choáng hoặc Knockback đủ điều kiện mới ngắt | C | Đã ghi nhận — xem mục Q411 |
| **Q412** | Bất kỳ Knockback hợp lệ nào cũng ngắt đòn tấn công Zimbo | A | Đã ghi nhận — xem mục Q412 |
| **Q413** | Rìu Zombie_Axe chỉ gây damage khi bay va chạm Player | A | Đã ghi nhận — xem mục Q413 |
| **Q414** | Rìu Zombie_Axe sau va chạm | A | Đã ghi nhận — xem mục Q414 |
| **Q415** | Quyền nhặt/sử dụng rìu Zombie_Axe | A + ghi chú | Đã ghi nhận — xem mục Q415 |
| **Q416** | Zombie_Axe khi rìu biến mất | A + ghi chú | Đã chốt, có phần trùng Q403–Q404 |
| **Q417** | Friendly fire giữa các Zimbo | A | Đã ghi nhận — xem mục Q417 |
| **Q418** | Mất dấu Player và tìm kiếm | B + ghi chú | Đã ghi nhận — xem mục Q418 |
| **Q419** | Tầm nhìn, thính giác và điều tra tiếng động | B | Đã ghi nhận — xem mục Q419 |
| **Q420** | Chia sẻ cảnh báo giữa Zimbo gần nhau | B | Đã ghi nhận — xem mục Q420 |
| **Q421** | Tránh chen chúc khi truy đuổi theo đàn | B | Đã ghi nhận — xem mục Q421 |
| **Q422** | Lang thang tự do trong World | C | Đã ghi nhận — xem mục Q422 |
| **Q423** | Tìm đường vòng rồi phá vật cản khi cần | B | Đã ghi nhận — xem mục Q423 |
| **Q424** | Mô phỏng ngầm khi Chunk Unload | B + ghi chú | Đã ghi nhận — xem mục Q424 |
| **Q425** | Không gây damage hay phá công trình khi Chunk Unload | A | Đã ghi nhận — xem mục Q425 |
| **Q426** | Hành vi Zimbo ngày/đêm thường | A | Đã ghi nhận — xem mục Q426 |
| **Q427** | Điều tra vùng nghi ngờ khi bị tấn công từ xa | B + ghi chú | Đã ghi nhận — xem mục Q427 |
| **Q428** | Tấn công Player, phá vật cản và thỉnh thoảng đánh đồ vật | A + ghi chú | Đã chốt — có ngoại lệ đánh đồ vật ngẫu nhiên |
| **Q429** | Đòn đánh ngẫu nhiên của Zimbo gây sát thương thật lên đồ vật có HP, phá hủy được | A | Đã chốt — xem mục Q429 |
| **Q430** | Phạm vi nghe/thu hút Zimbo theo loại nguồn tiếng động | A | Đã chốt — mỗi loại nguồn tiếng động có phạm vi riêng chỉnh Inspector |
| **Q431** | Vật cản ảnh hưởng đến khả năng nghe Zimbo | B | Đã chốt — không giảm/chặn âm thanh qua vật cản; vẫn nghe theo bán kính riêng Q430 |
| **Q432** | Độ chính xác của nhận biết nguồn tiếng động | B | Đã chốt — chỉ phát hiện vùng nghi ngờ rộng, điều tra bằng tầm nhìn/thính giác |
| **Q433** | Tiếng động khác khi đang truy đuổi Player | A | Đã chốt — ưu tiên Player khi còn theo dấu; chỉ cân nhắc âm khác khi mất dấu |
| **Q434** | Hình dạng và tham số vùng tầm nhìn Zimbo | A | Đã chốt — hình nón phía trước, góc nhìn và tầm xa chỉnh Inspector |
| **Q435** | Cảnh báo phát hiện Player có truyền tiếp qua nhiều Zimbo không | A | Đã chốt — chỉ cá thể trực tiếp phát hiện phát cảnh báo tới Zimbo gần; cá thể nhận không relay |
| **Q436** | Độ chính xác thông tin Player mà Zimbo nhận cảnh báo biết được | A | Đã chốt — chỉ vùng nghi ngờ rộng, không có tọa độ Player chính xác |
| **Q437** | Tiếng kêu cảnh báo khi Zimbo phát hiện Player; đổi trọng tâm làm việc sang Unity | A + ghi chú | Đã chốt — phát tiếng kêu Player nghe được, giữ Q420/Q435; tạm dừng hỏi GDD vi mô |

**Tổng kiểm kê:** 249 câu/mục truy vết bổ sung, **Q189–Q437**. **Mã tiếp theo nếu có câu hỏi lớn thật sự là Q438; hiện tạm dừng hỏi để ưu tiên Unity**. Mục này là chỉ mục đối chiếu; **không biến quyết định lịch sử thành luật hiện hành**, không tự tạo câu hỏi mới. Các ghi chú, sửa sai và phản hồi tiếp theo cho cùng câu phải liên kết mã đã cấp. Mỗi câu hỏi giao diện phải hiển thị rõ mã và khi gửi lựa chọn/ghi chú phải kèm mã đó. GDD là nguồn chính, Context dẫn tới mã hiện hành.


### Q347 — Nguồn nâng cấp mở rộng Inventory (04/11/2026)

**[ĐÃ CHỐT — A + GHI CHÚ]** Người dùng chọn: “GDD — Q347 — Nguồn nâng cấp mở rộng Inventory: A. Qua hệ thống thẻ nâng cấp”; ghi chú: “thẻ sẽ có dạng +1 ô đồ, 2/3/4 tuỳ theo loại thẻ”. Theo đó số ô Inventory của Player tăng nhờ **thẻ nâng cấp** thuộc hệ thống lựa chọn nâng cấp đã có (lên Level và lượt chọn thẻ nhận từ World). Các loại thẻ mở rộng Inventory có mức cộng **+1, +2, +3 hoặc +4 ô** tùy loại thẻ; mỗi thẻ cộng đúng số ô ghi trên thẻ. Không tự thay bằng item mở rộng túi nhặt trực tiếp hay yêu cầu Crafting/trang bị túi. Giữ nguyên cơ chế Max Stack và nhặt vật phẩm đã duyệt, không suy ra tăng sức chứa mỗi stack. **[CHƯA CHỐT]** Số ô Inventory ban đầu, giới hạn số ô cuối cùng, cách phân bổ độ hiếm/xác suất và cấp của từng loại thẻ, quy tắc các mức thẻ xuất hiện; chưa có code/test Unity. Câu hỏi mới tiếp theo: **Q348**.


### Q348 — Giới hạn số ô Inventory (04/11/2026)

**[ĐÃ CHỐT — B + GHI CHÚ]** Người dùng xác nhận: “GDD — Q348 — Giới hạn số ô Inventory: B. Có giới hạn tối đa chỉnh Inspector”; ghi chú: “khi đạt giới hạn ô đồ thì không ra thẻ nâng slot nữa”. Số ô Inventory của Player có **giới hạn tối đa cấu hình trong Unity Inspector**. Khi số ô đã đạt giới hạn đó, mọi thẻ nâng số ô Inventory **không còn là ứng viên xuất hiện** trong những lần lựa chọn thẻ nâng cấp tiếp theo; không lãng phí lựa chọn vào thẻ không còn tác dụng. Các thẻ tăng ô có mức +1/+2/+3/+4 đã chốt Q347. **[CHƯA CHỐT]** Giá trị số ô khởi đầu, trị số mặc định giới hạn tối đa, cách xử lý khi số ô còn thiếu nhỏ hơn mức cộng của thẻ (ví dụ còn 1 ô đến trần nhưng có thẻ +4), phân bố thẻ và giao diện. Không suy diễn rằng mọi thẻ tăng ô đều biến mất trước khi chạm trần, cũng không tự cho phép vượt trần. **[TRẠNG THÁI]** Thiết kế GDD, chưa code/compile/test Unity; không thay đổi main. Mã câu hỏi mới tiếp theo Q349.


### Q349 — Xử lý thẻ nâng cấp vượt giới hạn ô Inventory (04/11/2026)

**[ĐÃ CHỐT — B]** Người dùng chọn: “GDD — Q349 — Xử lý thẻ nâng cấp vượt giới hạn ô Inventory: B. Thẻ vượt số ô còn thiếu không được xuất hiện”. Khi tạo bộ ứng viên thẻ nâng Inventory, chỉ giữ loại thẻ có mức tăng **không lớn hơn số ô còn thiếu** trước khi đạt giới hạn Inspector của Q348. Ví dụ 19/20 ô: thẻ +1 còn hợp lệ, thẻ +2/+3/+4 không xuất hiện. Khi đạt 20/20, không thẻ tăng ô nào xuất hiện. Không tự cắt mức cộng của thẻ, không cho vượt trần, không để thẻ không sử dụng được chiếm lựa chọn. Giữ Q347 về các mức +1/+2/+3/+4 và Q348 về trần Inspector. **[CHƯA CHỐT]** Số ô Inventory ban đầu, trị số trần mặc định và xác suất/độ hiếm các loại thẻ. **[TRẠNG THÁI]** Chỉ quyết định GDD; chưa triển khai/kiểm thử Unity; không sửa `main`. Mã câu hỏi GDD mới tiếp theo **Q350**.


### Q350 — Số ô Inventory ban đầu (04/11/2026)

**[ĐÃ CHỐT — B]** Người dùng xác nhận: “GDD — Q350 — Số ô Inventory ban đầu: B. Số ô ban đầu chỉnh được trong Inspector”. Khi bắt đầu World mới, số slot Inventory khởi đầu của Player lấy từ một thông số **chỉnh được trong Unity Inspector**, không bắt buộc cố định 10 ô và không tự gắn với độ khó World. Giữ Q346–Q349: có thể mở rộng bằng hệ thống thẻ +1/+2/+3/+4 ô; tổng slot không vượt giới hạn tối đa cấu hình Inspector; thẻ nào cộng vượt số ô còn thiếu bị loại khỏi ứng viên. **[CHƯA CHỐT]** Trị số mặc định cho số ô ban đầu và số ô tối đa; chỉ đảm bảo cấu hình nhất quán khi triển khai. Không hỏi dồn về các giá trị cân bằng có thể tự thử trong Inspector. **[TRẠNG THÁI]** Đã chốt thiết kế, chưa triển khai/test Unity, không thay đổi main. Câu hỏi mới tiếp theo **Q351**.


### Q351 — Sắp xếp vật phẩm trong Inventory (04/11/2026)

**[ĐÃ CHỐT — C]** Player có thể kéo thả các vật phẩm giữa các slot Inventory để tự sắp xếp. Đồng thời Inventory có nút tự động sắp xếp. Hai cách cùng tồn tại. Giữ Max Stack và giới hạn số ô đã chốt Q345–Q350. Quy tắc thứ tự sắp xếp tự động và gom stack chưa chốt; chưa có code hoặc test Unity. Câu kế tiếp Q352.


### Q352 — Tự động gom Stack khi sắp xếp Inventory (04/11/2026)

**[ĐÃ CHỐT — A]** Người dùng chọn “GDD — Q352 — Tự động gom Stack khi sắp xếp Inventory: A. Tự gom Stack và sắp xếp Inventory”. Nhấn nút tự động sắp xếp sẽ **gom các Stack cùng loại** đến giới hạn số lượng của một Stack, đồng thời **sắp xếp lại vật phẩm**. Ví dụ hai Stack gỗ 10 và 12 có Max Stack 25 sẽ thành một Stack 22 và giải phóng ô còn lại. Không làm vượt Max Stack (25 với vật phẩm thông thường, 1 với vũ khí/công cụ theo luật hiện hành); không thêm hoặc mất vật phẩm. Giữ kéo thả thủ công Q351. **[CHƯA CHỐT]** Quy tắc ưu tiên thứ tự khi tự sắp xếp. **[TRẠNG THÁI]** Chỉ GDD, chưa code/test Unity, không sửa main. Câu kế tiếp **Q353**.


### Q353 — Thứ tự tự động sắp xếp Inventory (04/11/2026)

**[ĐÃ CHỐT — C]** Người dùng chọn: “GDD — Q353 — Thứ tự tự động sắp xếp Inventory: C. Cho chọn nhiều kiểu sắp xếp”. Player có thể chọn giữa **nhiều kiểu sắp xếp** Inventory thay vì chỉ một thứ tự cố định; những ví dụ đã nêu trong phương án C là theo nhóm vật phẩm, tên hoặc số lượng. Không coi thứ tự cụ thể hay kiểu mặc định đã được chốt, cũng không tự quyết cơ chế UI chọn kiểu. Khi sử dụng tính năng tự sắp xếp vẫn **gom các Stack cùng loại** tới giới hạn theo Q352 và giữ tính năng kéo thả thủ công Q351. **[TRẠNG THÁI]** Chỉ quyết định thiết kế; chưa code/compile/test Unity, không sửa main. Câu hỏi mới kế tiếp **Q354**.


### Q354 — Chia Stack vật phẩm trong Inventory (04/11/2026)

**[ĐÃ CHỐT ĐỊNH HƯỚNG — D + GHI CHÚ ƯU TIÊN]** Người dùng trả lời “GDD — Q354 — Chia Stack vật phẩm trong Inventory: D. Khác / Chưa quyết định”; ghi chú: “cơ chế tương tự game minecraft”. Ghi nhận yêu cầu làm cơ chế **chia và thao tác Stack bằng chuột theo phong cách Minecraft**, thay vì buộc chọn một trong các phương án A/B/C trước đó hoặc mặc định phải mở hộp thoại nhập số. Tham chiếu Minecraft Java survival PC để triển khai cơ bản: chuột trái nhấc/đặt cả Stack, chuột phải nhấc khoảng một nửa Stack, khi đang cầm Stack chuột phải đặt từng đơn vị; có thể phân phối vật phẩm qua nhiều ô bằng kéo chuột. Đây là **mô tả tham khảo cơ chế** để cụ thể hóa giao diện khi triển khai, không mặc nhiên chốt toàn bộ các phím tắt, Hotbar, Creative inventory hay các thao tác ngoài chủ đề chia Stack từ Minecraft. Mọi thao tác vẫn phải tôn trọng Max Stack, loại item, số slot hợp lệ của Zimbo.exe và giữ tổng số lượng item. Không yêu cầu người dùng duyệt thêm hàng loạt tiểu tiết chuột khi có thể áp dụng quy ước tham khảo nhất quán. **[TRẠNG THÁI]** Chỉ GDD; chưa code/test Unity, không sửa main. Câu tiếp theo **Q355**.


### Q355 — Trạng thái World khi mở Inventory (04/11/2026)

**[ĐÃ CHỐT — B]** Người dùng trả lời: “GDD — Q355 — Trạng thái World khi mở Inventory: B. World tiếp tục hoạt động bình thường”. Khi Player mở Inventory, **không tạm dừng hoặc đóng băng World**: thời gian World, hành vi và hoạt động gameplay tiếp tục chạy như bình thường, bao gồm Zimbo tiếp tục di chuyển và tấn công Player khi có điều kiện. Quyết định này áp dụng trực tiếp cho trải nghiệm chơi đơn V1; không mặc định nút Inventory là Pause. **[CHƯA CHỐT]** Player còn được điều khiển di chuyển/bắn khi Inventory đang mở không, chuyển focus chuột giữa gameplay và UI, cách đóng UI. Không suy ra rằng mở Inventory bảo vệ Player khỏi sát thương. **[TRẠNG THÁI]** Chỉ GDD, chưa triển khai/test Unity, không sửa main. Câu hỏi tiếp theo **Q356**.


### Q356 — Điều khiển Player khi mở Inventory (04/11/2026)

**[ĐÃ CHỐT — B]** Khi Inventory mở, Player vẫn di chuyển bằng WASD nhưng không thể tấn công. Chuột phục vụ thao tác Inventory, không dùng để bắn/đánh. Theo Q355, World vẫn hoạt động và Zimbo vẫn di chuyển/tấn công; Player không được miễn sát thương. Chưa code/test Unity, không sửa main. Câu kế tiếp Q357.


### Q357 — Thả vật phẩm từ Inventory ra World (04/11/2026)

**[ĐÃ CHỐT — C]** Người dùng xác nhận: “GDD — Q357 — Thả vật phẩm từ Inventory ra World: C. Cả kéo ra ngoài và phím thả đồ”. Player có thể chủ động thả vật phẩm đang có trong Inventory xuống World bằng **hai cách**: kéo vật phẩm ra ngoài vùng Inventory hoặc sử dụng **phím thả đồ**, phím gameplay có thể gán lại trong Settings theo Q323–Q327 (nút chuột giữ mặc định). Vật phẩm được thả là vật phẩm có thể nhặt lại theo hệ nhặt đồ hiện hành, không tự mất đi; xử lý vật thể World phải phù hợp va chạm và vị trí hợp lệ. **[CHƯA CHỐT]** Thao tác thả một đơn vị hay cả Stack, phím mặc định và điểm xuất hiện cụ thể. Giữ Q354 về thao tác Stack kiểu Minecraft, Q355 World tiếp tục chạy, Q356 vẫn đi WASD nhưng không tấn công khi mở Inventory. **[TRẠNG THÁI]** Chỉ GDD, chưa code/test Unity, không sửa main. Câu mới tiếp theo **Q358**.


### Q358 — Số lượng vật phẩm được thả (04/11/2026)

**[ĐÃ CHỐT — C]** Có thể thả một item hoặc toàn bộ Stack ra World với thao tác khác nhau, theo phong cách Minecraft. Bảo toàn tổng số lượng vật phẩm, áp dụng Q357.

### Q359 — Vị trí vật phẩm khi thả ra World (04/11/2026)

**[ĐÃ CHỐT — A]** User chọn “GDD — Q359 — Vị trí vật phẩm khi thả ra World: A. Tại chân Player”. Vật phẩm được thả từ Inventory xuất hiện tại chân Player, không mặc định xuất hiện phía trước hay tại vị trí con trỏ chuột. Áp dụng cả cách thả từng item và cả Stack theo Q358, bằng thao tác Q357. Cần bảo đảm vị trí spawn hợp lệ về va chạm khi triển khai. Chưa code/test Unity, không sửa main. Câu kế tiếp Q360.


### Q360 — Thời gian tồn tại của vật phẩm thả ra World (04/11/2026)

**[ĐÃ CHỐT NGUYÊN TẮC — D + GHI CHÚ]** Người dùng trả lời nguyên văn: “GDD — Q360 — Thời gian tồn tại của vật phẩm thả ra World: D. Khác / Chưa quyết định. Ghi chú: giống như các vật phẩm khác”. **Vật phẩm Player chủ động thả từ Inventory không có cơ chế tồn tại hoặc tự xóa riêng**, mà tuân theo **quy tắc vòng đời chung dành cho world pickup/vật phẩm khác cùng loại** trong World; không phụ thuộc vào cách thả từng item hay cả Stack (Q357–Q359). Không diễn giải ghi chú thành chọn A/B/C, không tự ấn định số giây, không mặc nhiên áp thời hạn 60 giây riêng của **vật tiền** (Q316) hoặc quy tắc **XP** (Q284) cho mọi item. Khi đặc tả vòng đời chung của item được xác định/triển khai, vật phẩm thả từ Inventory dùng đúng cùng quy tắc đó. **[CHƯA CHỐT RIÊNG]** Thời hạn và chi tiết xử lý vòng đời chung của vật phẩm thông thường nếu chưa có quyết định chung khác; không hỏi lặp thời gian riêng cho nguồn thả. **[TRẠNG THÁI]** GDD, chưa code/test Unity; không thay đổi `main`. Câu kế tiếp Q361.


### Q361 — Gộp vật phẩm cùng loại trên mặt đất (04/11/2026)

**[ĐÃ CHỐT — A]** Người dùng xác nhận: “GDD — Q361 — Gộp vật phẩm cùng loại trên mặt đất: A. Tự động gộp vật phẩm cùng loại ở gần, không vượt Max Stack”. Những **world pickup cùng loại** nằm gần nhau sẽ **tự động gộp số lượng** mà không cần Player tương tác; số lượng trong mỗi chồng sau gộp không vượt **Max Stack của loại vật phẩm** đã chốt (vật phẩm thông thường tối đa 25, vũ khí/công cụ không vượt 1 theo quy tắc hiện hành). Nếu tổng số lượng lớn hơn Max Stack thì bảo toàn toàn bộ số lượng bằng những chồng hợp lệ còn lại, không xóa hoặc tạo thêm vật phẩm. Quy tắc áp dụng cho vật phẩm Player thả tại chân theo Q357–Q360 và các world pickup cùng loại khác khi hợp lệ, không áp dụng gộp XP hay giá trị tiền vào Inventory vì chúng có cơ chế riêng. **[CHƯA CHỐT]** Khoảng cách gộp và chi tiết thuật toán chọn pickup gốc; thông số kỹ thuật có thể cấu hình khi triển khai, tránh hỏi thêm các trường hợp biên không thiết yếu. **[TRẠNG THÁI]** Mới chốt GDD, chưa code/compile/test Unity, không sửa `main`. Câu tiếp theo Q362.


### Q362 — Thanh Hotbar của Player (04/11/2026)

**[ĐÃ CHỐT PHẠM VI — D + GHI CHÚ ƯU TIÊN]** Người dùng trả lời: “GDD — Q362 — Thanh Hotbar của Player: D. Khác / Chưa quyết định. Ghi chú: hotbar chỉ là các vũ khí và công cụ”. **Hotbar của Player chỉ dành cho vũ khí và công cụ**, không phải thanh sử dụng nhanh mọi vật phẩm có trong Inventory. Đây là mô tả phạm vi/chức năng Hotbar, **không đồng nghĩa người dùng chọn A (ô liên kết Inventory), B (ô độc lập) hay C (không Hotbar)**. Không mặc nhiên đưa vật liệu, đồ ăn, băng gạc hoặc mọi vật phẩm tiêu hao vào Hotbar, và không tự đồng nhất Hotbar với toàn bộ Inventory. **[CHƯA CHỐT]** Mối quan hệ slot Hotbar với các slot Inventory (chung dữ liệu hay ô riêng), số ô Hotbar, cơ chế trang bị/đổi nhanh và phần nào hiển thị thường trực trên HUD; các vấn đề này cần được làm rõ theo giá trị gameplay thực sự, không giả định từ Minecraft. Giữ tất cả luật Inventory Q345–Q361. **[TRẠNG THÁI]** Chỉ thiết kế GDD, chưa có bằng chứng code/test Unity mới; không sửa `main`. Câu mới tiếp theo Q363.


### Q363 — Mối quan hệ giữa Hotbar và Inventory (04/11/2026)

**[ĐÃ CHỐT — A]** Người dùng xác nhận: “GDD — Q363 — Mối quan hệ giữa Hotbar và Inventory: A. Hotbar có ô trang bị riêng; kéo từ Inventory để trang bị”. Hotbar là **tập hợp các ô trang bị riêng với các ô chứa Inventory**; Player **kéo vũ khí/công cụ từ Inventory vào ô Hotbar để trang bị**. Theo Q362, chỉ **vũ khí và công cụ** được đưa vào Hotbar, không phải nguyên liệu, thức ăn, băng gạc hoặc vật phẩm thông thường. Không tự diễn giải các ô Hotbar là bản sao tham chiếu khiến cùng một item có thể sử dụng hai lần, và phải tránh nhân bản/mất vật phẩm khi chuyển giữa hai vùng. **[CHƯA CHỐT]** Số ô Hotbar, cách chuyển trả vật phẩm về Inventory khi tháo trang bị hoặc khi đổi ô, và cách chọn ô Hotbar trong gameplay. Những trường hợp tràn túi khi tháo trang bị phải tuân cơ chế Inventory đã chốt khi được làm rõ. **[TRẠNG THÁI]** Quyết định GDD, chưa triển khai hoặc test Unity; không sửa `main`. Câu mới tiếp theo Q364.


### Q364 — Số ô trang bị Hotbar (04/11/2026)

**[ĐÃ CHỐT — A + GHI CHÚ ƯU TIÊN]** Người dùng chọn “GDD — Q364 — Số ô trang bị Hotbar: A. Cố định 4 ô” và ghi chú “2 súng 1 cận chiến và 1 item sử dụng như đồ ăn và đồ hồi máu”. **Hotbar cố định chính xác 4 ô, phân loại theo vị trí:** ô 1 và 2 dành cho súng; ô 3 dành cho vũ khí cận chiến; ô 4 dành cho **một loại vật phẩm sử dụng**, ví dụ thức ăn hoặc vật phẩm hồi máu. Đây là cấu trúc 2+1+1, **không phải 4 ô vũ khí/công cụ tự do**, và không mở rộng ô bằng nâng cấp. **[ĐÍNH CHÍNH Q362–Q363]** Ghi chú Q364 mới nhất có hiệu lực ưu tiên: Hotbar *không còn chỉ chứa vũ khí/công cụ*, vì **ô 4 dành cho consumable**; khi kéo từ Inventory sang Hotbar phải kiểm tra loại vật phẩm tương thích từng ô. Giữ nguyên Q363 về các ô Hotbar riêng và thao tác kéo từ Inventory, không tạo bản sao vật phẩm. Các câu mô tả cũ Q362–Q363 loại trừ hoàn toàn đồ ăn/đồ hồi máu khỏi Hotbar **đã bị Q364 thay thế**, không còn là quy tắc hiện hành. **[CHƯA CHỐT]** Cách sử dụng ô 4 bằng input, nguyên tắc chuyển đổi/đổi súng trong hai ô súng, quan hệ công cụ không phải vũ khí với 4 ô đã định, thời điểm tiêu hao và cách trả lại Inventory. **[TRẠNG THÁI]** Đã chốt thiết kế, chưa code/test Unity, không thay đổi main. Câu hỏi mới tiếp theo Q365.
 

### Q365 — Vị trí trang bị công cụ (04/11/2026)

**[ĐÃ CHỐT — A]** Người dùng xác nhận nguyên văn: “GDD — Q365 — Vị trí trang bị công cụ: A. Dùng chung ô số 3 với vũ khí cận chiến”. **Ô số 3 trên Hotbar dùng chung cho vũ khí cận chiến và công cụ** (như rìu, cuốc), cho phép Player thay thế vật đang trang bị tại ô đó thông qua kéo/thao tác với Inventory theo Q363. **Không tạo thêm ô Hotbar**, giữ chính xác **4 ô** theo Q364: hai ô súng (1, 2), một ô cận chiến/công cụ (3), một ô vật phẩm sử dụng như thức ăn/đồ hồi máu (4). Mỗi ô phải giữ đúng nhóm đồ; vật phẩm khi chuyển giữa Inventory và Hotbar không được tự nhân bản hoặc mất. **[CHƯA CHỐT]** Trường hợp ô 3 đã chứa vật phẩm khi Player đưa đồ mới vào, cách trả đồ cũ về Inventory, cách kích hoạt vật phẩm tiêu hao ở ô 4. **[TRẠNG THÁI]** Chỉ GDD, chưa code/compile/test Unity, không sửa `main`. Mã câu hỏi tiếp theo **Q366**.


### Q366 — Cách sử dụng vật phẩm ở ô Hotbar số 4 (04/11/2026)

**[ĐÃ CHỐT — B]** Người dùng xác nhận nguyên văn: “GDD — Q366 — Cách sử dụng vật phẩm ở ô Hotbar số 4: B. Nhấn phím 4 chọn ô rồi chuột trái sử dụng”. Player **nhấn phím 4 để chuyển ô trang bị đang chọn sang Hotbar số 4**, sau đó **nhấn chuột trái để dùng vật phẩm** ở ô này, ví dụ thức ăn, nước uống hoặc vật phẩm hồi máu hợp lệ. **Không dùng phím 4 như hành động tiêu hao tức thời**, cũng không mặc định thêm phím sử dụng riêng. Giữ Q363–Q365: Hotbar 4 ô riêng với Inventory, kéo vật phẩm từ Inventory sang ô tương ứng; hai ô súng, một ô cận chiến/công cụ, một ô vật phẩm sử dụng. Khi ô 4 được chọn, chuột trái là thao tác sử dụng vật phẩm thay vì tấn công bằng vũ khí khác; các điều kiện và hiệu quả tiêu hao riêng của vật phẩm tiếp tục theo luật sinh tồn/HP đã chốt. **[CHƯA CHỐT]** Sau khi dùng vật phẩm, giữ nguyên ô 4 hay tự quay lại vũ khí trước đó; hành vi khi ô rỗng/hết vật phẩm và thao tác giữ chuột có lặp sử dụng không. Không tự quyết các điểm này từ Q366. **[TRẠNG THÁI]** Quyết định GDD, chưa triển khai/kiểm thử Unity, không sửa `main`. Câu kế tiếp Q367.


### Q367 — Trang bị sau khi sử dụng vật phẩm ô 4 (04/11/2026)

**[ĐÃ CHỐT — A]** Người dùng xác nhận nguyên văn: “GDD — Q367 — Trang bị sau khi sử dụng vật phẩm ô 4: A. Giữ nguyên ô 4, chủ động chuyển ô”. Sau khi Player dùng thức ăn, nước uống hoặc vật phẩm hồi máu từ Hotbar số 4 (Q366: nhấn phím 4 chọn ô, rồi chuột trái sử dụng), **ô Hotbar đang chọn vẫn là ô số 4**. Hệ thống **không tự chuyển về vũ khí/công cụ trước đó**; Player tự chọn ô khác khi muốn. Quy tắc chọn ô áp dụng cả khi vật phẩm vừa dùng hết và ô số 4 trở nên trống: không tự chuyển ô chỉ vì hết vật phẩm. Giữ bố cục Q364–Q365 và quy tắc ô trang bị riêng Q363. **[CHƯA CHỐT]** Cách phản hồi khi nhấn sử dụng ở ô rỗng, giữ chuột trái có lặp dùng hay không và xử lý thao tác thay item trong Hotbar. **[TRẠNG THÁI]** Chỉ thiết kế GDD; chưa code/compile/test Unity, không sửa `main`. Câu mới kế tiếp Q368.


### Q368 — Sử dụng liên tục vật phẩm ở ô Hotbar số 4 (04/11/2026)

**[ĐÃ CHỐT — B]** Người dùng xác nhận: “GDD — Q368 — Sử dụng liên tục vật phẩm ở ô Hotbar số 4: B. Giữ chuột tự sử dụng liên tục theo thời gian”. Khi Player đã chọn ô Hotbar số 4 bằng phím 4 (Q366), **giữ chuột trái sẽ tự động lặp lại thao tác sử dụng vật phẩm hợp lệ trong ô này theo một khoảng thời gian giữa các lần dùng**; không yêu cầu nhả rồi nhấn lại cho mỗi lần. Mỗi lần sử dụng thành công vẫn phải tôn trọng điều kiện và số lượng vật phẩm thực tế, không tự nhân bản hay sử dụng quá số lượng có sẵn. Khi không còn vật phẩm, không được tiếp tục tạo hiệu quả dùng; **ô 4 vẫn là ô đang chọn** theo Q367, không tự chuyển sang vũ khí khác. **[CHƯA CHỐT]** Khoảng thời gian cụ thể/cách cấu hình giữa các lần dùng, quy tắc tự bổ sung Stack từ Inventory, và các hạn chế sử dụng riêng của từng item; không gán mặc định một con số. Đây là thiết kế, chưa code/test Unity; không sửa `main`. Câu mới tiếp theo **Q369**.


### Q369 — Tự bổ sung vật phẩm vào Hotbar số 4 (04/11/2026)

**[ĐÃ CHỐT — B]** Người dùng xác nhận nguyên văn: “GDD — Q369 — Tự bổ sung vật phẩm vào Hotbar: B. Ô 4 trống, Player tự kéo Stack mới”. Khi Stack vật phẩm sử dụng ở ô Hotbar số 4 đã dùng hết, **ô số 4 trở thành ô trống**, kể cả Inventory vẫn còn Stack của chính loại vật phẩm đó. **Không tự động chuyển, gộp hoặc nạp lại Stack từ Inventory**; Player phải chủ động mở Inventory và kéo Stack hợp lệ mới vào ô số 4 theo thao tác trang bị Q363. Theo Q367, **Hotbar vẫn chọn ô 4** sau khi hết đồ, không tự đổi sang vũ khí/công cụ; theo Q368, giữ chuột trái không được tiếp tục tạo hiệu quả sử dụng khi ô 4 đã trống. Giữ bố cục bốn ô tại Q364–Q365. **[CHƯA CHỐT]** Cách thay thế vật phẩm khi ô còn đồ, cách xử lý khi kéo đồ mới vào ô đang có và phản hồi thao tác nhấn sử dụng trên ô trống. **[TRẠNG THÁI]** Quyết định GDD, chưa code/compile/test Unity, không thay đổi `main`. Câu hỏi kế tiếp **Q370**.


### Q370 — Thay thế vật phẩm đang có trong Hotbar (04/11/2026)

**[ĐÃ CHỐT — A]** Người dùng xác nhận nguyên văn: “GDD — Q370 — Thay thế vật phẩm đang có trong Hotbar: A. Hoán đổi với ô Inventory nguồn”. Khi Player kéo vật phẩm hợp lệ từ một ô Inventory vào ô Hotbar **đã có vật phẩm**, game **hoán đổi trực tiếp hai vị trí**: vật phẩm mới vào đúng ô Hotbar đích, còn vật phẩm cũ trong Hotbar chuyển về **chính ô Inventory nguồn** vừa kéo. Không tìm ô Inventory trống khác, không yêu cầu tháo đồ cũ trước. Giao dịch hoán đổi phải bảo toàn vật phẩm, số lượng và các dữ liệu đi kèm; không được nhân bản hoặc làm mất item. Chỉ cho phép đưa vật phẩm phù hợp với nhóm ô Hotbar theo Q364–Q365: ô 1–2 súng, ô 3 cận chiến/công cụ, ô 4 vật phẩm sử dụng; không tự cho phép item sai loại đi vào ô. Q363 giữ ô Hotbar tách biệt với ô Inventory, kéo thả để trang bị. **[CHƯA CHỐT]** Xử lý kéo Stack vào ô 4 đã có Stack cùng loại, thao tác đổi vị trí giữa các ô Hotbar hoặc tháo Hotbar khi không có nguồn Inventory tương ứng; không tự mặc định gộp Stack theo quy tắc tự sắp xếp Q352. **[TRẠNG THÁI]** Quyết định GDD, chưa có code/compile/test Unity mới; không sửa `main`. Câu tiếp theo Q371.


### Q371 — Gộp Stack vật phẩm trong ô Hotbar số 4 (04/11/2026)

**[ĐÃ CHỐT — A]** Người dùng xác nhận nguyên văn: “GDD — Q371 — Gộp Stack vật phẩm trong ô Hotbar số 4: A. Tự gộp đến Max Stack, phần dư ở Inventory”. Nếu Player kéo một **Stack cùng loại** từ Inventory lên ô Hotbar số 4 **đang có Stack của chính loại vật phẩm đó**, hệ thống **tự gộp số lượng vào Stack ở ô 4 đến tối đa Max Stack của vật phẩm** (theo quy tắc Max Stack hiện hành, thường 25 với item thông thường). Số lượng không thể đưa thêm do đã đạt Max Stack được **giữ lại tại ô Inventory nguồn**, không mất, không nhân đôi, không vượt trần. Đây là **ngoại lệ có chủ đích đối với Q370**: Q370 hoán đổi hai item/Stack trong trường hợp thay thế khác loại; Q371 gộp khi **cùng loại và có thể Stack**. Nếu ô Hotbar 4 trống, thao tác đưa Stack vào theo Q363; nếu Stack ô 4 đầy, không chuyển số lượng và giữ nguyên lượng tại Inventory. Không tự động hút Stack từ Inventory để nạp ô 4 khi dùng hết (Q369); thao tác gộp chỉ xảy ra khi Player **chủ động kéo thả**. **[TRẠNG THÁI]** Chỉ GDD; chưa code/test Unity; không thay đổi `main`. Câu mới tiếp theo **Q372**.


### Q372 — Chuyển đổi ô Hotbar bằng con lăn chuột (04/11/2026)

**[ĐÃ CHỐT — A]** Người dùng xác nhận: “GDD — Q372 — Chuyển đổi ô Hotbar bằng con lăn chuột: A. Cuộn chuột chuyển giữa 4 ô và quay vòng”. Bên cạnh phím số 1–4 để chọn ô tương ứng, **cuộn con lăn chuột sẽ chọn lần lượt các ô Hotbar theo thứ tự**. **Chuyển vòng ở hai đầu:** khi cuộn vượt ô cuối thì quay lại ô đầu, và khi cuộn ngược từ ô đầu thì chuyển sang ô cuối. Chỉ có đúng bốn vị trí theo Q364–Q365: 1–2 súng, 3 cận chiến/công cụ, 4 vật phẩm sử dụng. Con lăn dùng để **chọn ô**, không tự kích hoạt sử dụng vật phẩm ở ô 4; việc dùng vật phẩm theo Q366 (chuột trái), Q368 (giữ chuột dùng liên tục), và Q367 (sau sử dụng giữ ô đã chọn). Không tạo ô mới hoặc bỏ qua ô trống nếu chưa được chốt riêng. **[CHƯA CHỐT]** Xử lý cuộn Hotbar khi đang mở Inventory hoặc giao diện khác, và thao tác tháo vũ khí/công cụ khỏi Hotbar. **[TRẠNG THÁI]** Quyết định GDD, chưa code/compile/test Unity; không sửa `main`. Câu tiếp theo **Q373**.


### Q373 — Tháo trang bị khỏi Hotbar (04/11/2026)

**[ĐÃ CHỐT — A]** Người dùng trả lời nguyên văn: “GDD — Q373 — Tháo trang bị khỏi Hotbar: A. Kéo từ Hotbar vào ô trống Inventory”. Để **tháo riêng** vũ khí, công cụ hoặc vật phẩm sử dụng khỏi ô Hotbar, Player **kéo vật phẩm từ ô Hotbar đến một ô trống trong Inventory**. Khi thả thành công, vật phẩm được chuyển khỏi Hotbar và xuất hiện ở đúng ô Inventory đích, **ô Hotbar nguồn trở thành ô trống**, không nhân bản hay thất lạc số lượng/trạng thái vật phẩm. Không tự chốt thao tác nhấp chuột phải để tháo nhanh (phương án B/C không được chọn). Giữ Q370 về hoán đổi khi kéo item từ Inventory đè vào Hotbar đang có item; giữ Q371 về gộp hai Stack cùng loại ở ô Hotbar 4; giữ Q364–Q365 về cấu trúc 4 ô theo loại. **[CHƯA CHỐT]** Nếu không có ô Inventory trống, cách Player xử lý tháo trang bị; trạng thái ô Hotbar đang chọn nếu vừa tháo món đồ của ô đó, và thao tác chuyển item giữa hai ô Hotbar. **[TRẠNG THÁI]** Chỉ chốt GDD, chưa code/compile/test Unity; không sửa `main`. Câu tiếp theo **Q374**.


### Q374 — Tháo trang bị khi Inventory đầy (04/11/2026)

**[ĐÃ CHỐT — A]** Người dùng xác nhận nguyên văn: “GDD — Q374 — Tháo trang bị khi Inventory đầy: A. Không cho tháo vào Inventory, giữ nguyên trong Hotbar”. Khi Player muốn tháo vật phẩm đang trang bị từ Hotbar về Inventory theo Q373, nhưng **Inventory không còn ô trống để chứa**, hành động tháo vào Inventory **không được thực hiện**: vật phẩm vẫn giữ nguyên trong ô Hotbar hiện tại, không bị tự động thả ra World, mất hoặc chuyển sang vị trí khác. Không tự tạo ô Inventory mới và không tự hoán đổi theo thao tác tháo; việc hoán đổi trực tiếp từ Inventory vào Hotbar có luật riêng tại Q370, không bị Q374 phủ định. Nếu không có ô trống nhưng vẫn có Stack cùng loại có thể gộp ở Inventory, **Q374 chưa xác nhận cho phép tháo qua gộp**; không tự giả định khả năng này. Theo Q345, hệ thống đã có xử lý túi đầy trong thao tác nhặt item, nhưng không đồng nhất thông báo cụ thể ở đó thành quy tắc bắt buộc khi tháo Hotbar. **[TRẠNG THÁI]** Chỉ thiết kế GDD; chưa code/compile/test Unity; không sửa `main`. Câu tiếp theo **Q375**.


### Q375 — Gộp Stack khi tháo vật phẩm khỏi Hotbar (05/11/2026)

**[ĐÃ CHỐT — A]** Người dùng xác nhận: “GDD — Q375 — Gộp Stack khi tháo vật phẩm khỏi Hotbar: A. Tự gộp đến Max Stack, phần dư giữ trong Hotbar”. Khi Player kéo một Stack của vật phẩm sử dụng từ Hotbar ô số 4 vào một ô Inventory đang chứa **cùng loại vật phẩm có thể xếp chồng** và chưa đạt Max Stack, hệ thống tự chuyển số lượng tối đa vừa ô Inventory, **không vượt Max Stack**. Phần còn dư **giữ lại ở ô Hotbar số 4**, không thả ra World hay tìm ô khác. Khi chuyển hết, ô Hotbar trở thành trống. Bảo toàn tổng số lượng. Đây là chiều thao tác Hotbar → Inventory; Q371 quy định riêng chiều Inventory → Hotbar. Q374 không ngăn chuyển nếu vẫn có sức chứa hợp lệ trong Stack cùng loại dù Inventory không có ô trống. **[TRẠNG THÁI]** Chỉ chốt GDD, chưa code/compile/test Unity; không chỉnh `main`.


### Q376 — Cuộn chuột khi mở Inventory (05/11/2026)

**[ĐÃ CHỐT — C]** Người dùng xác nhận: “GDD — Q376 — Cuộn chuột khi mở Inventory: C. Tùy vị trí con trỏ chuột”. Khi giao diện Inventory đang mở, **cuộn con lăn chuột trên vùng giao diện Inventory** được dùng để cuộn nội dung giao diện khi có thể cuộn, **không chuyển ô Hotbar**; **khi con trỏ nằm ngoài vùng giao diện Inventory**, con lăn vẫn chọn ô Hotbar, tuân theo thứ tự bốn ô và quy tắc quay vòng đã chốt tại Q372. Không tự áp cơ chế mới cho các màn hình UI khác. Giữ Q355 (World tiếp tục chạy) và Q356 (WASD hoạt động, không tấn công khi Inventory mở). **[CHƯA CHỐT]** Khả năng chọn ô Hotbar bằng phím 1–4 khi Inventory đang mở, quy định riêng với nhập phím và kéo thả. **[TRẠNG THÁI]** Chỉ chốt GDD; chưa code/compile/test Unity; không thay đổi `main`. **Câu tiếp theo: Q377.**

### Q377 — Phím số khi mở Inventory (05/11/2026)

**[ĐÃ CHỐT — A]** Người dùng xác nhận nguyên văn: “GDD — Q377 — Phím số khi mở Inventory: A. Vẫn dùng phím 1–4 để chuyển ô Hotbar”. Khi Inventory đang mở, Player **vẫn được nhấn phím số 1–4 để chọn ô Hotbar tương ứng**, không vô hiệu hóa các phím này và không yêu cầu con trỏ rời khỏi Inventory. Việc chọn ô **không tự sử dụng vật phẩm** (Q366); khi Inventory đang mở Player vẫn **không được tấn công** (Q356), World tiếp tục chạy (Q355). Cuộn chuột khi Inventory mở vẫn phụ thuộc vị trí con trỏ theo Q376. Không suy ra phím số kích hoạt tấn công hay dùng vật phẩm khi đang thao tác Inventory. **[TRẠNG THÁI]** Chỉ quyết định GDD, chưa có bằng chứng code/compile/test Unity, không sửa `main`. **Câu tiếp theo Q378.**

### Q378 — Đóng Inventory khi đang cầm vật phẩm bằng chuột (05/11/2026)

**[ĐÃ CHỐT — A]** Người dùng xác nhận nguyên văn: “GDD — Q378 — Đóng Inventory khi đang cầm vật phẩm bằng chuột: A. Tự trả vật phẩm về ô nguồn ban đầu rồi đóng Inventory”. Khi Player nhấc một vật phẩm hoặc một Stack (kể cả Stack được chia theo thao tác Q354) lên con trỏ chuột nhưng chưa đặt vào ô đích, rồi yêu cầu đóng Inventory, hệ thống **trả toàn bộ phần đang cầm về đúng ô nguồn ban đầu trước**, sau đó **đóng Inventory**. Không thả vật phẩm xuống World, không giữ Stack bám con trỏ khi Inventory đã đóng, không bắt Player phải tự đặt xong mới cho đóng. **Bảo toàn loại, số lượng và trạng thái vật phẩm**, tuân thủ giới hạn Max Stack; nếu phát sinh xung đột ô nguồn trong triển khai, không được tự làm mất hoặc nhân bản item. Giữ Q355–Q377 về World tiếp tục chạy, WASD, Hotbar và thao tác chuột. **[TRẠNG THÁI]** Chỉ chốt thiết kế GDD; chưa có code/compile/test Unity, không thay đổi `main`. **Câu tiếp theo Q379.**

### Q379 — Inventory khi Player nhận sát thương (05/11/2026)

**[ĐÃ CHỐT — A]** Người dùng xác nhận nguyên văn: “GDD — Q379 — Inventory khi Player nhận sát thương: A. Inventory vẫn mở, Player nhận sát thương bình thường”. Khi Player đang mở Inventory và bị Zimbo gây sát thương, **Inventory vẫn mở**, không tự đóng chỉ vì Player trúng đòn; **Player nhận và xử lý sát thương bình thường** theo các hệ HP/damage của game, không được miễn nhiễm hay dừng World. Tiếp tục áp dụng Q355 (World hoạt động khi mở Inventory), Q356 (WASD vẫn di chuyển nhưng không tấn công), Q376 (cuộn chuột tùy vị trí con trỏ) và Q377 (phím 1–4 vẫn chọn Hotbar). Không tự xác lập xử lý UI khi Player chết trong lúc Inventory còn mở; xem câu kế tiếp. **[TRẠNG THÁI]** Mới là quyết định thiết kế GDD; chưa có bằng chứng code/compile/test Unity, không sửa `main`. **Câu tiếp theo Q380.**

### Q380 — Inventory khi Player chết (05/11/2026)

**[ĐÃ CHỐT — A]** Người dùng xác nhận nguyên văn: “GDD — Q380 — Inventory khi Player chết: A. Tự đóng Inventory ngay khi Player chết, hiển thị giao diện hồi sinh”. Khi Player chết trong lúc Inventory đang mở, hệ thống **đóng Inventory ngay tại thời điểm Player chết** và **hiển thị giao diện hồi sinh** theo cơ chế hồi sinh đã được duyệt trước đó; không để Inventory nằm bên dưới hoặc phủ lên giao diện hồi sinh. Q379 vẫn áp dụng khi Player chỉ nhận sát thương nhưng chưa chết: Inventory tiếp tục mở. Với vật phẩm còn được giữ trên con trỏ tại thời điểm đóng, tiếp tục bảo toàn và hoàn về ô nguồn theo Q378 trước khi xử lý hậu quả mất vật phẩm/trang bị lúc chết theo các quyết định GDD hiện hành; không được nhân bản hoặc làm mất item. Không tự thay đổi thời hạn và điều kiện hồi sinh đã chốt. **[TRẠNG THÁI]** Chỉ chốt thiết kế; chưa code/compile/test Unity, không thay đổi `main`. **Câu tiếp theo Q381.**

### Q381 — Tháo vật phẩm đang được chọn khỏi Hotbar (05/11/2026)

**[ĐÃ CHỐT — A]** Người dùng xác nhận nguyên văn: “GDD — Q381 — Tháo vật phẩm đang được chọn khỏi Hotbar: A. Giữ nguyên ô Hotbar đang chọn dù đã trống”. Khi Player tháo thành công vật phẩm khỏi chính ô Hotbar đang được chọn, **chỉ vật phẩm được chuyển về Inventory; trạng thái chọn vẫn giữ ở ô Hotbar đó dù ô đã trống**. Không tự chuyển sang ô gần nhất có vật phẩm hoặc trở về ô số 1. Thao tác tháo phải tuân thủ Q373–Q375 về ô đích, Inventory đầy và gộp Stack cùng loại; trường hợp Stack chỉ chuyển một phần và ô Hotbar còn item không làm mất lượng còn lại. Việc thay đổi ô đang chọn vẫn thực hiện bằng phím số 1–4 hoặc con lăn theo Q372/Q377. Không tự dùng vật phẩm hoặc kích hoạt tấn công chỉ vì ô được giữ chọn. **[TRẠNG THÁI]** Chỉ chốt thiết kế GDD, chưa có bằng chứng code/compile/test Unity; không thay đổi `main`. **Câu tiếp theo: Q382.**

### Q382 — Hoán đổi trực tiếp giữa hai ô súng Hotbar (05/11/2026)

**[ĐÃ CHỐT — A]** Người dùng xác nhận nguyên văn: “GDD — Q382 — Hoán đổi trực tiếp giữa hai ô súng Hotbar: A. Hoán đổi trực tiếp; ô đích trống thì chuyển sang”. Hai ô Hotbar số 1 và số 2 đều dành cho súng theo Q364. Khi Player kéo khẩu súng từ một ô sang ô còn lại, nếu **cả hai ô đều chứa súng**, hai khẩu súng **hoán đổi vị trí trực tiếp**; nếu **ô đích trống**, khẩu súng được **chuyển sang ô đích**, để ô nguồn trống. Không bắt buộc đưa qua Inventory và không tự bỏ vật phẩm ra World, bảo toàn trạng thái của từng khẩu súng (ví dụ dữ liệu đạn đang giữ theo hệ vũ khí). Quyết định này là về **vị trí vật phẩm**; không tự đổi ô Hotbar đang được chọn chỉ do thao tác kéo thả, phù hợp Q381. Các ô 3 và 4 vẫn chịu giới hạn loại đồ đã chốt Q364–Q365, chưa tự cho phép hoán đổi giữa các ô không tương thích. **[TRẠNG THÁI]** Chỉ GDD, chưa code/compile/test Unity, không sửa `main`. **Câu tiếp theo Q383.**

### Q383 — Kéo vật phẩm vào ô Hotbar không phù hợp (06/11/2026)

**[ĐÃ CHỐT — A]** Người dùng xác nhận nguyên văn: “GDD — Q383 — Kéo vật phẩm vào ô Hotbar không phù hợp: A. Từ chối thao tác, vật phẩm giữ nguyên ở ô nguồn”. Khi Player kéo một vật phẩm vào ô Hotbar **không hỗ trợ loại vật phẩm đó**, thao tác bị từ chối; vật phẩm **giữ nguyên ở ô nguồn** với đầy đủ số lượng, trạng thái và dữ liệu, **không tự chuyển sang ô Hotbar khác** và không cho đặt sai loại. Áp dụng ràng buộc Q364–Q365: ô 1–2 cho súng, ô 3 cho vũ khí cận chiến/công cụ, ô 4 cho vật phẩm sử dụng. Không làm mất/nhân bản item, không tác động vật phẩm đang có tại ô đích. Q370/Q371 (hoán đổi hoặc gộp hợp lệ) và Q382 (đổi súng giữa ô 1/2) chỉ thực hiện khi loại đồ ở các ô tương thích. **[TRẠNG THÁI]** Chỉ quyết định thiết kế GDD; chưa code/compile/test Unity, không sửa `main`. **Câu tiếp theo Q384.**

### Q384 — Ô đang chọn khi hoán đổi hai khẩu súng (06/11/2026)

**[ĐÃ CHỐT — A]** Người dùng xác nhận nguyên văn: “GDD — Q384 — Ô đang chọn khi hoán đổi hai khẩu súng: A. Giữ nguyên ô đang chọn và sử dụng súng mới trong ô đó”. Khi Player hoán đổi trực tiếp hai khẩu súng giữa Hotbar số 1 và 2 theo Q382, **ô Hotbar đang được chọn giữ nguyên theo vị trí**, không đi theo khẩu súng được chuyển. Ví dụ đang chọn ô số 1, kéo súng ở ô 1 sang ô 2 có súng: hai khẩu súng đổi chỗ, ô 1 vẫn được chọn và Player sử dụng khẩu súng vừa chuyển vào ô 1. Nếu ô đích trống, khẩu súng chuyển đi và ô đang chọn vẫn giữ nguyên dù đã trống, phù hợp Q381. Không tự chọn ô khác, không làm mất dữ liệu, đạn hoặc trạng thái riêng của vũ khí. Giữ Q355–Q356: khi Inventory đang mở thì Player không được tấn công, kể cả khi đã chọn súng mới. **[TRẠNG THÁI]** Chỉ quyết định GDD; chưa code/compile/test Unity, không thay đổi `main`. **Câu tiếp theo Q385.**

### Q385 — Dùng vật phẩm hồi phục khi chỉ số đã đầy (06/11/2026)

**[ĐÃ CHỐT — A + GHI CHÚ ĐÍNH CHÍNH]** Người dùng chọn: “GDD — Q385 — Dùng vật phẩm hồi phục khi chỉ số đã đầy: A. Không cho sử dụng, không tiêu hao vật phẩm”. Ghi chú mới nhất: “Nhưng vẽ check theo từng loại nếu là item hồi máu thì check máu còn nếu là đồ ăn hay nước uống thì check theo thanh đồ ăn nước uống”. **Quy tắc kiểm tra theo loại item:** (1) item hồi máu kiểm tra HP Player; nếu HP đã đạt giới hạn hồi phục hợp lệ thì không cho dùng và không tiêu hao; (2) thức ăn kiểm tra **thanh đói/no**, nếu thanh đồ ăn đã đầy thì không cho ăn và không tiêu hao; (3) nước uống kiểm tra **thanh khát**, nếu thanh nước đã đầy thì không cho uống và không tiêu hao. **Không lấy HP làm điều kiện khóa đồ ăn hoặc nước uống**, kể cả khi chúng có hiệu ứng hồi HP phụ theo Q128. Phần HP do ăn/uống vẫn tuân thủ trần hồi khoảng 50% MaxHP đã chốt Q128; không suy ra cho vượt trần. Khi chỉ số chính còn thiếu, thao tác dùng có thể hợp lệ theo điều kiện khác của item, không mặc định bắt mọi chỉ số đều thiếu. Áp dụng Hotbar số 4 theo Q364–Q369. **[TRẠNG THÁI]** Mới là thiết kế GDD, chưa có code/compile/test Unity; không chỉnh `main`. **Câu tiếp theo Q386.**

### Q386 — Sử dụng vật phẩm Hotbar khi Inventory đang mở (06/11/2026)

**[ĐÃ CHỐT — A]** Người dùng xác nhận nguyên văn: “GDD — Q386 — Sử dụng vật phẩm Hotbar khi Inventory đang mở: A. Không thể sử dụng; chuột trái chỉ thao tác giao diện”. Trong khi Inventory đang mở, **không được kích hoạt sử dụng vật phẩm từ ô Hotbar số 4 bằng chuột trái**, bất kể vị trí con trỏ chuột ở trong hay ngoài khu vực Inventory; chuột trái chỉ phục vụ thao tác UI/Inventory, không gửi lệnh dùng item/tấn công ra World. Việc chọn ô Hotbar bằng phím số 1–4 vẫn được phép theo Q377 và cuộn Hotbar tùy vị trí con trỏ theo Q376, nhưng **chọn ô không đồng nghĩa sử dụng**. Q366/Q368 về click hoặc giữ chuột để sử dụng vật phẩm chỉ áp dụng khi điều kiện sử dụng được phép, không vượt Q386. Giữ Q355–Q356: World tiếp tục hoạt động, Player có thể di chuyển WASD nhưng không tấn công khi mở Inventory. Không tự tiêu hao item hoặc áp dụng hiệu ứng hồi phục từ thao tác chuột trên Inventory. **[TRẠNG THÁI]** Quyết định thiết kế GDD, chưa code/compile/test Unity; không sửa `main`. **Câu tiếp theo Q387.**

### Q387 — Mở Inventory khi vật phẩm đã bắt đầu được sử dụng (06/11/2026)

**[ĐÃ CHỐT — D + GHI CHÚ; ĐÍNH CHÍNH Q368]** Người dùng trả lời: “GDD — Q387 — Đang giữ chuột sử dụng vật phẩm rồi mở Inventory: D. Khác / Chưa quyết định. Ghi chú: vật phẩm sử dụng dạng click chứ không giữ chuột. khi đã ấn và đang dùng thì mở inventory thì vẫn dùng bình thường”. Ghi chú trực tiếp có hiệu lực ưu tiên: **Q368 được sửa** từ “giữ chuột để tự sử dụng liên tục” sang **một lần nhấp chuột trái khởi động một lượt sử dụng vật phẩm ở Hotbar ô 4; giữ chuột không tự lặp nhiều lượt sử dụng**. Khi Player đã nhấp sử dụng hợp lệ và quá trình sử dụng đang diễn ra, **mở Inventory không hủy, không tạm dừng lượt đang thực hiện**; quá trình đó tiếp tục bình thường đến khi kết thúc theo cơ chế từng item. Q386 vẫn cấm **khởi động lượt sử dụng mới bằng chuột trái khi Inventory đang mở**; không mâu thuẫn với việc lượt sử dụng đã khởi động trước đó được tiếp tục. Giữ Q366 (chọn ô 4 rồi nhấp trái để dùng), Q367 (giữ ô đã chọn), Q369 (không tự lấy Stack mới); số lượng chỉ tiêu hao theo thời điểm sử dụng hợp lệ, không phát sinh lặp chỉ vì giữ nút chuột. Không tự gán một thời lượng chung cho tất cả vật phẩm hoặc thay luật băng gạc tức thì Q129–Q131. **[TRẠNG THÁI]** Quyết định GDD chưa có code/compile/test Unity; không sửa `main`. **Câu tiếp theo Q388.**

### Q388 — Thời gian sử dụng thức ăn và nước uống (06/11/2026)

**[ĐÃ CHỐT — B]** Người dùng xác nhận nguyên văn: “GDD — Q388 — Thời gian sử dụng thức ăn và nước uống: B. Có thời gian sử dụng riêng từng vật phẩm, hoàn tất mới hồi chỉ số”. Khi Player nhấn chuột trái một lần để bắt đầu ăn hoặc uống hợp lệ tại Hotbar ô 4 theo Q368 (đã đính chính tại Q387), **mỗi loại vật phẩm có thời gian sử dụng riêng có thể cấu hình trong Unity Inspector**. **Chỉ khi hoàn thành toàn bộ thời gian sử dụng**, thanh đói hoặc thanh khát tương ứng mới được hồi theo thông số vật phẩm; **không hồi dần trong thời gian đang sử dụng** và không tự hồi tức thì khi vừa nhấn. Việc dùng một item chỉ khởi động bằng một lần click, không tự kích hoạt thêm lượt khi giữ chuột. Giữ Q385: kiểm tra đúng chỉ số mục tiêu theo loại item trước khi dùng; thức ăn kiểm tra thanh đói, nước uống kiểm tra thanh khát, không khóa ăn/uống chỉ vì HP đầy; hồi HP phụ từ ăn/uống vẫn tuân trần theo Q128. Theo Q387, nếu đã bắt đầu dùng trước khi mở Inventory thì lượt dùng đó tiếp tục; Q386 cấm khởi động lượt mới trong Inventory. **Không tự áp thời gian ăn/uống cho băng gạc:** băng gạc vẫn hồi HP tức thì theo Q129–Q131. **[CHƯA CHỐT]** Thao tác khác hoặc sát thương có làm gián đoạn thời gian ăn/uống không; có thể di chuyển hoặc tấn công trong khi dùng không; thời gian cụ thể và thời điểm tiêu hao vật phẩm. **[TRẠNG THÁI]** Chỉ GDD, chưa code/compile/test Unity; không thay đổi `main`. **Câu tiếp theo Q389.**

### Q389 — Di chuyển khi đang ăn hoặc uống (06/11/2026)

**[ĐÃ CHỐT — B]** Người dùng xác nhận nguyên văn: “GDD — Q389 — Di chuyển khi đang ăn hoặc uống: B. Vẫn di chuyển nhưng bị giảm tốc độ, chỉnh trong Inspector”. Trong khoảng thời gian Player đang thực hiện lượt **ăn hoặc uống** (thời gian riêng từng vật phẩm theo Q388), Player **vẫn có thể di chuyển bằng WASD**, nhưng **tốc độ di chuyển bị giảm** so với tốc độ đang áp dụng trong điều kiện bình thường. **Mức giảm tốc độ có thể cấu hình trong Unity Inspector** để cân chỉnh. Khi quá trình sử dụng kết thúc, trạng thái giảm tốc do ăn/uống kết thúc; việc tính các hiệu ứng tốc độ khác vẫn theo quy tắc hệ thống movement, không xóa/ghi đè các hiệu ứng độc lập. Theo Q387, nếu Player đã bắt đầu ăn/uống rồi mở Inventory thì việc sử dụng tiếp tục; Q355–Q356 cho phép di chuyển WASD khi Inventory mở, nên hạn chế tốc độ trong lúc đang ăn/uống vẫn có hiệu lực. Chưa chốt cơ chế tấn công và gián đoạn trong lúc đang ăn/uống, không tự thêm quyết định. **[TRẠNG THÁI]** Chỉ GDD, chưa triển khai hoặc kiểm thử Unity; không sửa `main`. **Câu tiếp theo Q390.**

### Q390 — Tấn công khi đang ăn hoặc uống (06/11/2026)

**[ĐÃ CHỐT — B]** Người dùng xác nhận nguyên văn: “GDD — Q390 — Tấn công khi đang ăn hoặc uống: B. Tấn công sẽ hủy quá trình ăn/uống”. Khi Player đang trong thời gian sử dụng thức ăn hoặc nước uống theo Q388, **nếu Player thực hiện thao tác tấn công hợp lệ thì quá trình ăn/uống đang diễn ra bị hủy** thay vì chặn thao tác tấn công hoặc cho ăn/uống đồng thời với tấn công. Vì Q388 quy định chỉ hồi chỉ số sau khi hoàn tất, **lượt ăn/uống đã hủy không được áp dụng hiệu ứng hồi đói/khát hoặc HP phụ từ lượt chưa hoàn thành**. Chưa tự quyết việc vật phẩm có bị tiêu hao khi hủy; đây là vấn đề cần chốt riêng tại Q391. Khi quá trình ăn/uống bị hủy, hiệu ứng giảm tốc do ăn/uống theo Q389 kết thúc, không tác động các hiệu ứng tốc độ độc lập. Tuân thủ Q386: khi Inventory mở không tấn công, do đó click thao tác giao diện không được xem là tấn công gây hủy lượt đang dùng; lượt đang dùng tiếp tục theo Q387. **[TRẠNG THÁI]** Chỉ GDD, chưa code/compile/test Unity; không sửa `main`. **Câu tiếp theo Q391.**

### Q391 — Vật phẩm khi quá trình ăn/uống bị hủy (06/11/2026)

**[ĐÃ CHỐT — A]** Người dùng xác nhận nguyên văn: “GDD — Q391 — Vật phẩm khi quá trình ăn/uống bị hủy: A. Không tiêu hao, chỉ trừ vật phẩm khi hoàn tất ăn/uống”. Một lượt sử dụng thức ăn/nước uống được bắt đầu bằng một click (Q387) và diễn ra trong thời gian riêng từng vật phẩm (Q388). **Chỉ khi lượt ăn/uống hoàn tất thành công mới trừ đúng một đơn vị vật phẩm khỏi Stack**, đồng thời áp dụng hiệu ứng hồi chỉ số theo loại vật phẩm (Q385). Nếu lượt sử dụng bị hủy trước khi hoàn tất, bao gồm khi Player tấn công theo Q390, **không trừ số lượng item và không áp dụng hiệu ứng hồi đói/khát hay HP phụ**; Stack giữ nguyên. Hiệu ứng giảm tốc di chuyển do đang ăn/uống theo Q389 kết thúc khi hủy. Mở Inventory giữa lượt không tự hủy (Q387) và không khởi động lượt mới từ chuột trái trong Inventory (Q386). **[TRẠNG THÁI]** Chỉ quyết định GDD, chưa code/compile/test Unity, không thay đổi `main`. **Câu tiếp theo Q392.**

### Q392 — Nhận sát thương khi đang ăn hoặc uống (06/11/2026)

**[ĐÃ CHỐT — A]** Người dùng xác nhận nguyên văn: “GDD — Q392 — Nhận sát thương khi đang ăn hoặc uống: A. Tiếp tục ăn/uống, không bị gián đoạn”. Khi Player đang trong quá trình sử dụng thức ăn hoặc nước uống có thời gian theo Q388 và **nhận sát thương từ Zimbo hoặc nguồn sát thương thông thường mà vẫn còn sống**, quá trình ăn/uống **không bị hủy, không tạm dừng, không đặt lại bộ đếm thời gian**; Player vẫn mất HP theo cơ chế sát thương hiện hành. Khi lượt ăn/uống hoàn tất thành công, áp dụng hiệu ứng hồi chỉ số và tiêu hao đúng một item theo Q388/Q391. Giảm tốc di chuyển khi đang ăn/uống vẫn áp dụng theo Q389. **Không thay đổi Q390:** thao tác tấn công hợp lệ của Player vẫn hủy lượt ăn/uống; nhận damage không phải là tự tấn công. **Ngoại lệ Player chết** vẫn tuân thủ hệ thống chết/hồi sinh hiện hành, không suy ra tiếp tục ăn/uống sau khi chết. Khi mở Inventory sau khi đã bắt đầu dùng, lượt vẫn tiếp tục theo Q387, không được khởi động lượt mới trong Inventory theo Q386. **[TRẠNG THÁI]** Chỉ GDD, chưa code/compile/test Unity; không sửa `main`. **Câu tiếp theo Q393.**

### Q393 — Chuyển ô Hotbar khi đang ăn hoặc uống (06/11/2026)

**[ĐÃ CHỐT — A]** Người dùng xác nhận nguyên văn: “GDD — Q393 — Chuyển ô Hotbar khi đang ăn hoặc uống: A. Chuyển ô ngay và hủy quá trình ăn/uống”. Khi Player đang thực hiện lượt ăn/uống có thời gian (Q388) ở Hotbar ô số 4 và chủ động chọn ô Hotbar khác (1, 2 hoặc 3) bằng phím số hoặc con lăn theo Q372/Q377, **ô Hotbar được chuyển ngay lập tức** và **lượt ăn/uống chưa hoàn thành bị hủy ngay**. Theo Q391, lượt dùng bị hủy **không tiêu hao vật phẩm và không áp dụng hồi chỉ số**; hiệu ứng giảm tốc do ăn/uống (Q389) kết thúc. Không giữ quá trình ăn/uống chạy ngầm sau khi chuyển sang vũ khí. Giữ quy tắc Q386: khi Inventory đang mở, lệnh chọn ô Hotbar vẫn được phép nhưng không được kích hoạt dùng item hoặc tấn công mới từ chuột trái; nếu đang ăn/uống rồi đổi ô, vẫn hủy như trên. Q392 vẫn áp dụng: đơn thuần nhận sát thương không hủy quá trình ăn/uống. **[TRẠNG THÁI]** Chỉ GDD, chưa code/compile/test Unity, không sửa `main`. **Câu tiếp theo Q394.**

### Q394 — Di chuyển Stack vật phẩm đang ăn/uống trong Inventory (06/11/2026)

**[ĐÃ CHỐT — A]** Người dùng xác nhận nguyên văn: “GDD — Q394 — Di chuyển vật phẩm đang ăn/uống trong Inventory: A. Tiếp tục ăn/uống, trừ vật phẩm khi hoàn tất”. Khi Player đã bắt đầu lượt ăn hoặc uống hợp lệ từ Hotbar ô 4 (Q387–Q388), sau đó mở Inventory và **kéo Stack vật phẩm đang được sử dụng sang một ô khác**, **lượt ăn/uống tiếp tục không bị hủy hoặc khởi động lại chỉ vì việc thay đổi vị trí chứa Stack**. Khi hoàn tất thành công, **trừ đúng một đơn vị khỏi Stack vật phẩm đã chuyển đến vị trí mới** và hồi chỉ số theo loại vật phẩm (Q385/Q388/Q391); không trừ ở vị trí cũ, không tự nhân bản hoặc mất vật phẩm. Trong quá trình đang dùng, áp dụng giảm tốc di chuyển theo Q389. Việc mở Inventory không hủy lượt đang chạy theo Q387, trong khi Inventory đang mở không thể click để bắt đầu lượt sử dụng/tấn công mới theo Q386. **Phân biệt Q393:** nếu Player chủ động chuyển ô Hotbar được chọn sang ô khác, **hủy lượt sử dụng ngay** và không tiêu hao vật phẩm; kéo Stack sang ô Inventory khác không đồng nghĩa thao tác chọn ô Hotbar. **[CHƯA CHỐT]** Nếu Player thả, xóa, tiêu thụ bằng cơ chế khác hoặc đưa Stack đang dùng ra khỏi phạm vi Inventory trước khi hoàn tất thì xử lý thế nào; không tự suy diễn từ thao tác chuyển ô. **[TRẠNG THÁI]** Chỉ quyết định GDD, chưa triển khai/compile/test Unity; không sửa `main`. **Câu tiếp theo Q395.**

### Q395 — Thả vật phẩm đang ăn/uống ra World (06/11/2026) — ĐÃ ĐÍNH CHÍNH BỞI Q396

**[LỊCH SỬ LỰA CHỌN — A]** Người dùng đã trả lời: “GDD — Q395 — Thả vật phẩm đang ăn/uống ra World: A. Cho thả và hủy lượt ăn/uống ngay, không tiêu hao thêm”. Tuy nhiên, **ghi chú Q396 mới nhất sửa quy tắc hủy theo hành động thả riêng lẻ**: không tự hủy chỉ vì thả một Stack nếu Player vẫn còn ít nhất một vật phẩm cùng loại đang dùng trong túi đồ. Chỉ khi không còn vật phẩm cùng loại trong túi thì hủy; không trừ thêm item hoặc hồi chỉ số khi hủy. **Áp dụng quyết định mới nhất Q396**, không coi phương án A Q395 là luật tuyệt đối. **Trạng thái:** thiết kế GDD, chưa code/test.

### Q396 — Một quy tắc chung cho mọi thao tác Inventory khi đang ăn/uống (06/11/2026)

**[ĐÃ CHỐT — D + GHI CHÚ, ƯU TIÊN HƠN CHI TIẾT Q394–Q395]** Người dùng phản hồi nguyên văn: “GDD — Q396 — Chia Stack khi đang ăn/uống: D. Khác / Chưa quyết định. Ghi chú: sao hỏi nhiều quá nói tóm lại khi dùng thao tác gì tôi không biết kéo thả tách gì đó nếu có ít nhất 1 vật phẩm còn trong túi đồ thì tiếp tục dùng và trừ còn mà bỏ ra word trong túi không còn gì thì huỷ dùng.”

**Quy tắc duy nhất:** Khi Player đã bắt đầu sử dụng một loại thức ăn hoặc nước uống có thời gian (Q387–Q388), mọi thao tác quản lý vật phẩm trong Inventory như kéo thả, chuyển ô chứa, chia/gộp Stack, sắp xếp hoặc thả ra World **không tự là lý do hủy**. Sau thao tác, nếu **túi đồ của Player còn ít nhất một đơn vị vật phẩm cùng loại với vật phẩm đang dùng**, quá trình sử dụng **tiếp tục giữ thời gian đã chạy**; khi hoàn tất thành công, tiêu hao đúng **một vật phẩm cùng loại còn trong túi** và hồi chỉ số tương ứng theo Q385/Q388/Q391. **Không bắt buộc lấy từ đúng Stack/ô nguồn ban đầu** vì Stack có thể đã chuyển, tách hoặc gộp. Nếu tất cả vật phẩm cùng loại đã bị đưa ra World hoặc không còn trong túi trước khi hoàn tất, **hủy ngay lượt sử dụng**, không hồi chỉ số và không tiêu hao thêm vật phẩm. Không coi vật phẩm loại khác là điều kiện hợp lệ để tiếp tục.

**Phạm vi:** Quy tắc này **đính chính cách hiểu Q394** (không khóa tiêu hao vào Stack đã kéo) và **thay thế ngoại lệ Q395** (không mặc nhiên hủy vì thả một Stack còn bản sao cùng loại trong túi). **Q393 vẫn giữ nguyên:** chủ động chuyển ô Hotbar *đang chọn* sẽ hủy lượt ăn/uống; thao tác Inventory không đồng nghĩa thay đổi ô Hotbar được chọn. Q386–Q392 về click, Inventory đang mở, giảm tốc, tấn công, tiêu hao khi hoàn tất và nhận sát thương vẫn giữ. Cách cấu trúc nguồn chứa Inventory/Hotbar để đếm item là chi tiết kỹ thuật, không cần đặt thêm câu hỏi vi mô.

**[QUY TẮC HỎI GDD]** Người dùng yêu cầu ngừng hỏi quá nhiều câu riêng cho từng biến thể thao tác đã được một luật tổng quát bao phủ. Không tự tạo câu GDD tiếp theo chỉ để xét một thao tác kéo/thả/chia/gộp khác; chỉ hỏi vấn đề thiết kế mới thực sự quan trọng khi cần. **[TRẠNG THÁI]** Chốt thiết kế; chưa triển khai/compile/test Unity; không sửa `main`. **Chưa có Q397 được hỏi hoặc chốt.**

### Q397 — Các loại Zimbo thuộc phạm vi Game V1 (06/11/2026)

**[ĐÃ CHỐT — A]** Người dùng xác nhận nguyên văn: “GDD — Q397 — Các loại Zimbo trong Game V1: A. Cả 4 loại hiện có đều thuộc V1”. **Bốn loại Zimbo đã có nhóm asset trong dự án** đều thuộc **phạm vi thiết kế Game V1**: **Zombie_Small, Zombie_Big, Zombie_Axe và Shot** (tên nhóm asset đã được ghi nhận trong hồ sơ kỹ thuật). Quyết định này **làm rõ và bổ sung Q117**, vốn yêu cầu V1 có nhiều biến thể Zimbo với hành vi chiến đấu khác nhau và không bắt buộc có Boss/Miniboss. Mục tiêu Game V1 bao gồm phát triển nội dung và gameplay cho cả bốn loại, không chỉ ZimboSmall; không loại các biến thể còn lại sang phiên bản sau.

**[CHƯA CHỐT]** Hành vi/đòn tấn công cụ thể, thông số từng loại, cách spawn/phân bố theo ngày hoặc Chunk, tỉ lệ và cân bằng. Không mặc định loại tên Shot phải dùng vũ khí tầm xa hay tự ấn định vai trò AI khi chưa có xác nhận. **[PHÂN BIỆT TIẾN ĐỘ]** Có asset trong Unity hoặc đã duyệt phạm vi GDD không chứng minh đầy đủ prefab, code AI/attack, animation, health/damage và test của cả bốn loại. Trạng thái hiện có chỉ xác nhận kỹ thuật ZimboSmall ở mức đã có từ trước; các loại còn lại chưa có bằng chứng triển khai/kiểm thử hoàn chỉnh. Không thay đổi `main`. **Câu tiếp theo dự kiến Q398 nếu còn câu thiết kế quan trọng.**

### Q398 — Phân bố các loại Zimbo trong World (06/11/2026)

**[ĐÃ CHỐT — B]** Người dùng xác nhận: “GDD — Q398 — Phân bố các loại Zimbo trong World: B. Các loại mở dần theo số ngày sống sót”. Bốn loại đã chọn tại Q397 được mở dần điều kiện xuất hiện khi tăng số ngày sống sót, không mặc định cả bốn có thể xuất hiện ngay ngày đầu. Mốc ngày, thứ tự mở từng loại, xác suất xuất hiện và cách tính số ngày sau khi hồi sinh bằng tiền chưa chốt. Mọi thông số cân bằng chỉnh Inspector theo §77. Giữ nguyên quy tắc Blood Moon và các cơ chế đã chốt. **[TRẠNG THÁI]** GDD, chưa code/test Unity, không sửa `main`. Câu GDD kế tiếp nếu cần: Q399.

### Q399 — Ngày World quyết định mở khóa Zimbo (06/11/2026)

**[ĐÃ CHỐT — A]** Người dùng xác nhận: “GDD — Q399 — Cách đếm ngày mở khóa Zimbo: A. Theo ngày World, hồi sinh không reset tiến trình”. Mở dần các loại Zimbo theo số ngày của World đang chơi. Hồi sinh bằng tiền trong cùng World giữ nguyên ngày và các loại đã mở, không tính lại từ lúc Player hồi sinh. Khi tạo World mới hoàn toàn theo quy tắc đã chốt, tiến trình ngày bắt đầu lại theo World mới. Thứ tự, mốc ngày và tỷ lệ Spawn chưa chốt; thông số cân bằng chỉnh Inspector theo §77. Chỉ GDD, chưa code/test Unity, không sửa `main`. Câu tiếp theo nếu cần: Q400.

### Q400 — Các loại Zimbo đã mở tiếp tục có thể Spawn (06/11/2026)

**[ĐÃ CHỐT — A]** Người dùng xác nhận: “GDD — Q400 — Các loại Zimbo sau khi mở khóa: A. Tất cả loại đã mở tiếp tục có thể xuất hiện”. Trong cùng World, mỗi khi ngày World đạt mốc mở một loại Zimbo mới theo Q398–Q399, loại mới được bổ sung vào tập ứng viên Spawn; **các loại đã được mở trước đó vẫn có thể xuất hiện**, không bị tự động thay thế, khóa lại hay loại khỏi danh sách chỉ vì có biến thể mới. Khi World tiến triển, nhiều loại Zimbo đã mở có thể cùng tồn tại, tạo sự đa dạng chiến đấu theo Q117 và Q397. Quy tắc này không buộc mọi loại phải xuất hiện trong mỗi đợt Spawn; loại cụ thể được chọn theo điều kiện và tỷ lệ Spawn hợp lệ. Tiếp tục giữ cơ chế Blood Moon đã chốt; không mặc định mở loại chưa tới mốc trong Blood Moon. Mốc ngày, thứ tự mở loại và tỷ lệ Spawn còn chưa chốt; các giá trị cân bằng chỉnh được trong Unity Inspector theo §77. Chỉ GDD, chưa code/compile/test Unity; không sửa `main`. Câu kế tiếp nếu có giá trị: Q401.


### Q401 — Ngày mở riêng cho Big, Axe và Shot (06/11/2026)

**[ĐÃ CHỐT — B]** Người dùng xác nhận: “GDD — Q401 — Thứ tự mở khóa 4 loại Zimbo: B. Small từ ngày đầu, ba loại còn lại có ngày mở riêng không cố định thứ tự”. **Small** được phép Spawn từ **ngày World đầu tiên**. **Big, Axe, Shot** có **mốc ngày bắt đầu được Spawn riêng cho từng loại**, có thể cấu hình trong Unity Inspector theo §77, **không áp thứ tự cố định bắt buộc giữa ba loại này**. Theo Q399 ngày World quyết định mở, hồi sinh cùng World không reset; theo Q400 các loại đã mở tiếp tục đủ điều kiện Spawn sau khi mở loại mới. Mốc ngày cụ thể chưa chốt, không tự suy diễn số ngày hoặc thứ tự mặc định. **[TRẠNG THÁI]** Chỉ GDD; chưa code/compile/test Unity, không sửa `main`. Câu tiếp theo Q402 đã được người dùng trả lời.

### Q402 — Xác suất Spawn riêng cố định sau mở khóa (06/11/2026)

**[ĐÃ CHỐT — A]** Người dùng xác nhận nguyên văn: “GDD — Q402 — Xác suất Spawn của từng loại Zimbo: A. Xác suất riêng cố định sau mở khóa, chỉnh Inspector”. Mỗi loại trong **Small, Big, Axe, Shot** có **giá trị xác suất/trọng số Spawn riêng** có thể chỉnh trong Unity Inspector để cân bằng. Khi loại đó đủ điều kiện Spawn theo Q398–Q401, dùng **giá trị đã cấu hình, không tự tăng hoặc giảm giá trị riêng của loại đó chỉ vì ngày World tiếp tục trôi qua**. Loại chưa tới mốc chưa được đưa vào tập ứng viên dù có giá trị cấu hình. Q400 tiếp tục giữ các loại cũ sau khi mở loại mới, nên tỷ lệ tương đối khi chọn trong tập hợp có thể thay đổi nếu thành phần tập ứng viên thay đổi; không tự hiểu là các xác suất thực tế luôn bằng đúng tỷ lệ độc lập cộng dồn không có chuẩn hóa. **[CHƯA CHỐT]** Giá trị xác suất cụ thể và quy tắc kỹ thuật chuẩn hóa trọng số; không hỏi tiếp từng phép tính khi chưa có nhu cầu triển khai. Các cơ chế biến động tổng số lượng Spawn hoặc sức mạnh theo ngày World/Blood Moon vẫn độc lập và giữ nguyên, không mặc định làm thay đổi tỷ lệ Spawn từng loại. **[TRẠNG THÁI]** Chỉ quyết định thiết kế GDD; chưa triển khai/compile/test Unity; không sửa `main`. **Câu GDD tiếp theo nếu có vấn đề thiết kế quan trọng: Q403.**


### Xác minh ZIP asset sau Q402 (06/11/2026) — đính chính thông tin nền, chưa chốt Q403

**[BẰNG CHỨNG FILE ZIP, KHÔNG PHẢI THAY ĐỔI QUYẾT ĐỊNH CỦA NGƯỜI DÙNG]** Đã đọc lại trực tiếp ZIP `PostApocalypse_AssetPack_v1.1.2 (1).zip`; báo cáo có số lượng tệp, animation theo từng hướng, nguồn và SHA-256 tại `ZIMBO_ASSET_PACK_AUDIT_V1_1_2.md` trên `ai-context`. ZIP có **ba nhóm nhân vật zombie có sprite/animation đầy đủ** là `Zombie_Small`, `Zombie_Big`, `Zombie_Axe`; `Enemies/Shot` chỉ có `shot_1` và `shot_2` (mỗi loại 1 PNG sprite sheet + 1 GIF 3 frame), không có sprite/animation `Zombie_Shot` như nhân vật. `Zombie_Axe/No-Axe` là một trạng thái hình ảnh của Axe, không tự động là loại địch mới. Bản quét cũ tại Context mục E đã ghi đúng các tệp Zombie_Small nhưng chỉ liệt kê `Shot` chung trong Enemies; bản kiểm kê mới làm rõ phân loại.

**[RÀ SOÁT Q397]** Q397 A được chọn từ câu hỏi của AI vốn **mặc nhiên gọi Shot là Zimbo thứ tư**; đó là tiền đề chưa được asset chứng minh. **Không xóa hay tự thay đổi lựa chọn lịch sử Q397** (người dùng chọn bốn loại trong phạm vi V1), nhưng **chưa thể xác định danh tính Zimbo thứ tư dựa trên ZIP này**. Q398–Q402 vẫn là các quy tắc cho các **loại Zimbo thực tế được xác nhận**; không tự biến `Shot` thành một Prefab/AI enemy. Các tham chiếu “Shot là loại Zimbo” trong đoạn lựa chọn cũ chỉ là lịch sử cần làm rõ trước khi triển khai.

**[Q403 CHƯA CHỐT]** Các lựa chọn Q403 được AI đưa ra trước khi kiểm tra ZIP; không coi A (Shot tấn công tầm xa) là sự thật. Để đề xuất đúng asset, có thể dùng animation First/Second-Attack của Small/Big; Axe có animation mang rìu, không rìu, ném/tiếp đất và lấy rìu. Sprite/animation là **khả năng biểu đạt**, không chứng minh AI, sát thương, cách ném hoặc cơ chế nhặt rìu đã được duyệt hay code/test. Không suy diễn hệ chiến đấu mới từ tên tệp. **Chưa có đáp án Q403 của người dùng.** Không sửa `main`.

### Đính chính phạm vi V1: 3 loại Zimbo theo asset (06/11/2026) — LỰA CHỌN MỚI NHẤT, ƯU TIÊN Q397

**[ĐÃ CHỐT — NGƯỜI DÙNG XÁC NHẬN TRỰC TIẾP]** Người dùng trả lời nguyên văn: “3 loại theo asset”, khi được hỏi rõ chọn giữa 3 nhân vật zombie có trong ZIP và mục tiêu 4 loại từ Q397. Do vậy **Game V1 có đúng BA loại Zimbo dựa theo asset pack hiện có: Zombie_Small, Zombie_Big, Zombie_Axe**. **Không có loại Zimbo thứ tư mang tên Shot**; `Enemies/Shot` là thư mục hiệu ứng hình, không phải nhân vật. `Zombie_Axe/No-Axe` là trạng thái hình ảnh trong bộ Zombie Axe, **không tính thành một loại Zimbo thứ tư**.

**[THỨ TỰ ƯU TIÊN]** Đây là đính chính được chính người dùng chấp thuận sau khi kiểm tra ZIP và **THAY THẾ phần đếm “4 loại” và danh sách “Small, Big, Axe, Shot” trong Q397–Q402**; giữ lịch sử nguyên văn các lựa chọn trước để truy vết, nhưng **không dùng Shot là enemy** trong đặc tả hiện hành. Các luật Q398–Q402 vẫn áp dụng cho **ba loại**: Small được phép Spawn từ ngày World 1; Big và Axe có ngày mở riêng trong Inspector, không ép thứ tự; ngày World quyết định unlock, hồi sinh trong World không reset; các loại đã mở vẫn tiếp tục được Spawn; mỗi loại có trọng số/xác suất riêng cố định sau khi mở, chỉnh Inspector. Chưa chốt giá trị ngày/trọng số và hành vi AI cụ thể.

**[CƠ SỞ TÀI NGUYÊN]** Xem `ZIMBO_ASSET_PACK_AUDIT_V1_1_2.md`, kiểm kê lại nguồn ZIP v1.1.2. **Q403 chưa được trả lời** và phải đặt lại để hỏi thiết kế hành vi dựa trên ba bộ sprite/animation có thật. Đây là quyết định phạm vi GDD, **chưa triển khai/test Unity**; không thay đổi `main`.

### Q403 — Zombie_Axe: ném rìu, No-Axe và tùy chọn chủ động nhặt lại (06/11/2026)

**[ĐÃ CHỐT — A + GHI CHÚ NGƯỜI DÙNG; ƯU TIÊN NỘI DUNG GHI CHÚ]** Người dùng xác nhận: “GDD — Q403 — Hành vi đặc trưng của Zombie_Axe: A. Đánh cận chiến và có thể ném rìu, sau khi ném chuyển sang No-Axe”. Ghi chú nguyên văn: “zombie sẽ ban đầu là cầm rìu và khi lại đủ gần player sẽ ném rìu và rơi rìu ngay đó. quái sẽ mất rìu chuyển sang đánh thường, cơ chế di chuyển lại nhặt rìu sẽ được bật tắt ở inspector để tìm lỗi đánh tối ưu. khi nhặt rìu xong quay về khoảng cách an toàn sau đó chờ 1 khoảng thời gian mới ném tiếp, nếu tắt thì rơi rìu rồi thì không nhặt rìu mà lao vào đánh thường thoi, nếu di chuyển vô tính chạm lại rìu thì sẽ nhặt lại rìu và như cơ chế vừa nói”.

**Luồng gameplay đã chốt:**
1. Zombie_Axe **bắt đầu ở trạng thái đang cầm rìu**. Khi đến đủ gần Player theo điều kiện tấn công, có thể ném rìu; rìu trở thành **vật thể rơi trong World**, không biến mất ngay theo logic ném. Kết quả tấn công có thể liên quan đến animation ném/rìu từ asset, nhưng không mặc định đã tích hợp.
2. **Sau khi ném**, Zombie_Axe **mất rìu**, chuyển trạng thái hình ảnh/chiến đấu **No-Axe** và dùng **đòn đánh thường/cận chiến không rìu**.
3. Unity Inspector có **tùy chọn bật/tắt chủ động di chuyển trở lại để nhặt rìu đã ném**. Khi **bật**, zombie có thể chủ động tìm đường/di chuyển tới rìu rơi để nhặt; khi **tắt**, zombie **không tự đặt mục tiêu đi nhặt**, mà tiếp tục lao tới Player và đánh thường khi không có rìu.
4. **Dù tùy chọn chủ động nhặt đang tắt**, nếu zombie **vô tình chạm rìu đã ném trong lúc di chuyển** thì vẫn **nhặt lại được**; checkbox chỉ tắt **hành vi tự tìm rìu**, **không tắt tương tác nhặt khi chạm**. Không chuyển lựa chọn này thành lệnh vô hiệu hóa toàn bộ khả năng nhặt rìu.
5. **Mỗi khi nhặt lại rìu thành công**, zombie trở về trạng thái có rìu, **di chuyển lui về khoảng cách an toàn so với Player**, sau đó **đợi thêm một khoảng thời gian** rồi mới được ném lại. Quy tắc này áp dụng cả khi chủ động nhặt và khi tình cờ chạm rìu; không tự ném liên tục ngay lúc chạm. Nếu tắt chủ động nhặt và không tình cờ chạm rìu, zombie tiếp tục đánh thường không rìu.
6. Lựa chọn Q403 mở rộng hành vi tấn công dựa trên một loại Zimbo **Zombie_Axe**, **không tạo loại Zimbo thứ tư**. Q397 đã đính chính là ba loại theo asset, Q398–Q402 tiếp tục quyết định Spawn theo ngày/trọng số riêng.

**[CHỈNH ĐƯỢC TRONG INSPECTOR]** Bật/tắt chủ động tìm rìu là yêu cầu rõ ràng; các khoảng cách ném, khoảng cách rút lui an toàn, thời gian chờ ném lại và tham số hành vi dùng để thử tối ưu nên được thiết kế là dữ liệu chỉnh được trong Inspector theo quy tắc §77, nhưng **chưa có giá trị mặc định hoặc công thức cụ thể nào được người dùng chốt**.

**[CHƯA CHỐT]** Ngưỡng khoảng cách ném, cách xác định điểm rơi chính xác và physics của rìu, điều kiện nào ưu tiên đánh thường thay vì ném khi đang cầm rìu, khi chủ động đi nhặt thì mức ưu tiên giao chiến với Player, rìu có thể được Player hoặc Zimbo khác nhặt hay không, trường hợp rìu không còn/không thể tiếp cận, thời gian chờ và khoảng cách an toàn. Không tự phát minh cơ chế mới hoặc giá trị cân bằng.

**[TRẠNG THÁI]** Đã chốt thiết kế Q403; **chưa chứng minh code/compile/test Unity** cho cơ chế AI này; **không sửa `main` hoặc prefab/gameplay**. Vấn đề thiết kế lớn tiếp theo có thể hỏi ở Q404 nếu thực sự cần: ưu tiên AI khi đang chủ động quay lại nhặt rìu.

### Q404 — Zombie_Axe ưu tiên nhặt rìu trong quá trình truy tìm (06/11/2026)

**[ĐÃ CHỐT — B]** Người dùng xác nhận nguyên văn: “GDD — Q404 — Ưu tiên AI khi quay lại nhặt rìu: B. Ưu tiên nhặt rìu, không chủ động đánh thường trong lúc đi nhặt”.

**Quy tắc hành vi:** Khi đã ném rìu và **tùy chọn chủ động nhặt rìu của Zombie_Axe đang bật** (Q403), trong **giai đoạn AI chủ động di chuyển tới rìu đã rơi**, zombie **ưu tiên hoàn tất hành động nhặt**. Dù Player tiến gần hoặc lọt vào tầm đánh thường trong giai đoạn này, zombie **không tự chuyển mục tiêu để đánh thường Player**; vẫn tiếp tục quá trình tiếp cận/nhặt rìu. Không tự biến hành vi này thành miễn nhiễm sát thương hay bất tử; chỉ quyết định **ưu tiên hành động tấn công so với nhặt rìu**. Nếu chạm rìu và nhặt thành công, Zombie_Axe trở lại trạng thái cầm rìu, **lùi về khoảng cách an toàn so với Player và chờ một khoảng thời gian trước khi ném tiếp**, như Q403.

**Phạm vi và ngoại lệ:** Khi **tùy chọn chủ động tìm rìu tắt**, Q403 vẫn áp dụng: zombie không chủ động đi nhặt mà **lao vào đánh thường ở trạng thái No-Axe**; nếu tình cờ chạm lại rìu vẫn nhặt và quay về trình tự lùi/chờ ném. Q404 **không cấm** đòn đánh thường nói chung, mà cấm **chủ động đánh thường trong lúc đang thực hiện mục tiêu đi nhặt rìu**. Quy tắc này không thay đổi việc Zombie_Axe ném rìu khi đã cầm rìu, cũng không ảnh hưởng ba loại Zimbo trong V1 hay mở khóa Spawn theo Q397–Q402.

**[CHƯA CHỐT]** Trường hợp rìu bị chặn, mất khả năng tiếp cận, biến mất hoặc bị đối tượng khác nhặt; khi nào AI bỏ ý định tìm rìu để quay về chiến đấu; thời gian chờ và cự ly cụ thể. Không ngầm mặc định AI đứng mãi hoặc tự huỷ rìu. Các số liệu triển khai và Inspector tiếp tục để cấu hình/test theo luật chung, không đưa trị số đề xuất thành quyết định.

**[TRẠNG THÁI]** Q404 mới chốt thiết kế, **chưa triển khai/compile/test Unity**. Không sửa `main`/prefab/asset. Câu GDD tiếp theo Q405 nên chuyển sang đặc trưng của **Zombie_Big** để tránh hỏi thêm những biến thể nhỏ của cùng hành vi nhặt rìu khi chưa cần.

### Q405 — Zombie_Big: ba đòn thường rồi một đòn đánh mạnh xuống đất (06/11/2026)

**[ĐÃ CHỐT — A + GHI CHÚ NGƯỜI DÙNG]** Người dùng trả lời nguyên văn: “GDD — Q405 — Hai kiểu tấn công của Zombie_Big: A. First-Attack đánh thường; Second-Attack mạnh hơn nhưng chậm hơn”. Ghi chú nguyên văn: “theo asset thì First là đánh thường. Second thì sẽ là đòn đánh mạnh và có thời gian animation gồng đnahs xuống đất. tôi muốn bước này nhắc tôi chỉnh thời gian gây dame khớp với animation, và tôi muốn đòn này có hiệu ứng đất văng lên đúng lúc gây damage. và đánh 3 đòn thường sẽ có 1 đòn này”.

**Quy tắc gameplay đã chốt:**
1. **First-Attack** của `Zombie_Big` là **đòn đánh thường**; **Second-Attack** là **đòn đánh mạnh**, có giai đoạn **gồng lấy đà rồi đánh xuống đất** trong animation, sức tấn công mạnh hơn nhưng thực hiện chậm hơn First-Attack.
2. Chuỗi hành động chiến đấu lặp theo thứ tự **First-Attack × 3 → Second-Attack × 1 → lặp lại**. Cần tính theo lần **thực hiện đòn đánh**, **không tự đánh đồng thành ba lần đánh trúng Player**; cách xử lý đòn bị ngắt/hủy và reset chu kỳ khi đổi mục tiêu chưa chốt.
3. **Thời điểm áp dụng damage của Second-Attack phải khớp chính xác khoảnh khắc đòn đánh chạm đất trong animation**, không gây damage ngay khi bắt đầu gồng hoặc chỉ dựa trên toàn bộ chiều dài clip. Hiệu ứng **đất văng lên** phát **cùng thời điểm damage**. Đây là điểm yêu cầu triển khai quan trọng, không chỉ là trang trí độc lập.
4. **[LỜI NHẮC BẮT BUỘC KHI THỰC HIỆN TÍNH NĂNG TRONG UNITY]** Chủ động **nhắc người dùng chỉnh/matching thời điểm gây damage theo frame hoặc timeline của `Zombie_Big_Second-Attack` trong Inspector**, và kiểm tra Particle đất phát đúng **frame chạm đất / thời điểm áp dụng damage**. Không tự ấn định frame/số giây dựa vào số frame sheet; cần xem clip và thử trực tiếp trong Unity rồi điều chỉnh. Hệ thống nên có thời điểm tác động chỉnh được trong Inspector và dùng **một mốc sự kiện chung** để kích hoạt damage + FX đất.
5. Asset ZIP v1.1.2 có First-Attack 8 frame và Second-Attack 15 frame theo bốn hướng của Zombie_Big; đó là **bằng chứng tài nguyên hình**, không chứng minh độ dài hoạt ảnh thực tế, frame chạm đất đã chốt, prefab hiệu ứng hay mã AI đã chạy.

**[CHƯA CHỐT]** Tỷ lệ sát thương mạnh so với thường, thời gian ra đòn/cooldown cụ thể, kích thước và hình dạng vùng damage khi đánh đất (chỉ trúng một mục tiêu hay tác động một vùng), phạm vi/vị trí đất văng, trường hợp combo bị ngắt hoặc Player ra khỏi tầm đánh và quy tắc AI tiếp tục chuỗi. Không tự coi đòn nện đất là sát thương diện rộng khi người dùng mới mô tả hiệu ứng.

**[TRẠNG THÁI]** Chốt thiết kế Q405; **chưa triển khai/compile/test Unity**. Không sửa gameplay, prefab, animation hoặc `main`. Giữ GDD Q403–Q404 và phạm vi ba loại Zimbo V1 không đổi. Câu hỏi thiết kế kế tiếp Q406 nên xác định **phạm vi damage của đòn Second-Attack**, vì ảnh hưởng trực tiếp kỹ thuật va chạm/FX/AI.

### Q406 — Second-Attack Zombie_Big tạo sóng tròn lan từ điểm nện đất, theo cơ chế Bat Wave (06/11/2026)

**[ĐÃ CHỐT — B + GHI CHÚ NGƯỜI DÙNG]** Người dùng xác nhận nguyên văn: “GDD — Q406 — Phạm vi sát thương Second-Attack của Zombie_Big: B. Vùng tròn quanh điểm đánh xuống đất, bán kính chỉnh Inspector”. Ghi chú nguyên văn: “1 vùng sóng hình tròn như cái đánh thường với bat của player”.

**Quy tắc thiết kế hiện hành:**
1. **Second-Attack** của Zombie_Big (Q405) sau thời gian gồng sẽ **nện xuống đất**, từ điểm va chạm phát ra **một sóng hình tròn 360° lan ra ngoài** tương tự nguyên tắc sóng cung Bat của Player khi được cấu hình góc 360°. **Không phải chỉ một mục tiêu**, cũng không phải hình quạt góc hẹp.
2. **Vùng gây sát thương là sóng quét lan theo bán kính trên mặt phẳng gameplay XZ**, lấy **điểm nện đất** làm tâm, không mặc định lấy tâm ở Player hoặc một vị trí cố định khác. Phạm vi/bán kính tối đa phải có thông số **chỉnh được trong Unity Inspector**. Mô hình tham chiếu gameplay là Bat Wave (sóng lan và dải quét theo tiến trình), **không tự biến thành vùng tròn gây damage tức thời toàn bộ tại một frame**.
3. **Thời điểm bắt đầu damage/sóng** phải canh **đúng frame animation nện đất** của `Zombie_Big Second-Attack`, theo lời nhắc bắt buộc ở Q405. **Hiệu ứng đất văng lên cũng kích hoạt ngay tại mốc nện đất đó**; sau đó sóng lan gây damage cho mục tiêu khi dải sóng tới vị trí tương ứng. Phân biệt thời điểm **kích hoạt đợt tấn công/FX** với thời điểm **từng mục tiêu bị sóng chạm** để không diễn giải sai việc damage khớp animation Q405.
4. **Định hướng kỹ thuật, chưa phải code đã có:** ưu tiên **tái sử dụng logic/thuật toán Bat Wave hiện hành của Player** về dựng vòng tròn và kiểm tra dải quét, thay vì tạo hệ sóng độc lập trùng trách nhiệm. Hai đòn có nguồn phát riêng (Player-Bat và Zombie_Big-điểm nện) và điều kiện nhận sát thương phù hợp theo vai trò; không tự đổi cơ chế Bat của Player đã kiểm thử. Không tự coi prefab/material hiện tại của Player là hiệu ứng đất của Zombie_Big; hiệu ứng đất cần cấu hình hình ảnh riêng phù hợp asset và nghệ thuật.
5. Khi chuẩn bị triển khai, giữ chu kỳ **ba First-Attack rồi một Second-Attack** đã chốt ở Q405. Inspector nên có điểm/mốc damage trong animation, bán kính sóng, thời gian lan và phần hiển thị xem trước cần thiết; chưa ấn định giá trị, kích thước, tốc độ hay vùng khởi phát cụ thể.

**[CHƯA CHỐT]** Bán kính trong và ngoài cụ thể, bề rộng và tốc độ lan của vành sóng, giá trị damage, cách xử lý mục tiêu nằm trong vùng giữa trước khi vành sóng quét qua, hiệu ứng có gây đẩy lùi không, tác động lên các Zimbo khác/công trình, thông số/trạng thái khi animation bị ngắt, màu và kết cấu đất văng. Không tự suy diễn toàn bộ thông số Bat Wave phải áp nguyên xi cho Zombie_Big.

**[TRẠNG THÁI]** Chỉ **đã chốt GDD Q406**, chưa có bằng chứng triển khai/compile/test Unity. Không sửa `main`, scene, script hoặc prefab. **Câu hỏi GDD tiếp theo Q407 nếu cần: xác định hành vi First-Attack và Second-Attack của Zombie_Small theo asset**, để hoàn thiện ba loại Zimbo trong V1.

### Q407 — Zombie_Small V1 chỉ dùng First-Attack; ghi nhớ động tác Second-Attack cho sau V1 (06/11/2026)

**[ĐÃ CHỐT — C + GHI CHÚ NGƯỜI DÙNG]** Người dùng trả lời nguyên văn: “GDD — Q407 — Hai kiểu tấn công của Zombie_Small: C. V1 chỉ sử dụng First-Attack, Second-Attack để sau”. Ghi chú nguyên văn: “Second nó là dạng lao tới tấn công rồi bay qua rời xuống. aniamtion nó lúc lao qua rồi có animation quay lại nên khi làm thì nhớ thao tác đó là khi animtion này xong là quái đã quay đầu rồi.”

**Quy tắc phạm vi V1:** Trong Game V1, **Zombie_Small chỉ dùng First-Attack** làm hoạt ảnh tấn công. **Không triển khai hoặc tự kích hoạt Second-Attack trong V1**. Việc để dành Second-Attack không loại Zombie_Small khỏi V1 và không thay đổi bộ hoạt ảnh Idle/Walk/Death hoặc các luật spawn đã duyệt.

**Ghi chú thiết kế cho phiên bản sau V1 (CHƯA TRIỂN KHAI):** Khi phát triển Second-Attack của Zombie_Small, chuyển động được người dùng mô tả là **lao tới tấn công, vượt/lướt qua rồi tiếp đất**. **Trong phần cuối của chính animation có động tác quay lại**, nên **sau khi animation kết thúc, quái được hiểu là đã quay đầu**. Đặc biệt cần đảm bảo hướng/logic AI và biểu diễn sprite sau clip phù hợp trạng thái đã quay đầu; **không tự phát thêm một lần quay đầu thứ hai** làm chuyển hướng lặp hoặc giật hình. Cần đối chiếu hướng sprite và cách áp dụng di chuyển thực tế khi triển khai; các clip không tự chứng minh physics/đường đi đã có.

**[BẰNG CHỨNG ASSET]** ZIP PostApocalypse v1.1.2 có `Zombie_Small First-Attack` 4 frame và `Second-Attack` 11 frame mỗi hướng. Đây là thông tin tài nguyên; bản thân số frame không quyết định timing chuyển động, thời gian sát thương hoặc vị trí cuối.

**[CHƯA CHỐT]** Cơ chế sát thương cụ thể và thời điểm trúng đòn của First-Attack, damage/độ dài/khoảng cách lao của Second-Attack về sau, cách di chuyển vật lý tương ứng với từng frame, điểm cuối lao, xử lý vật cản và hướng quay ở mức mã nguồn. Không tự cho phép sử dụng Second-Attack trong V1 chỉ vì có asset.

**[LỜI NHẮC KHI PHÁT TRIỂN SECOND-ATTACK SAU V1]** Kiểm tra phần chuyển hướng **đã nằm sẵn trong animation sau khi lao qua/tiếp đất**; tránh viết AI quay đầu thêm một lần sau khi clip hoàn tất. Chỉ khi người dùng yêu cầu mở rộng sau V1 mới triển khai. **[TRẠNG THÁI]** Đã chốt GDD Q407, chưa code/compile/test Unity; không sửa `main` hoặc asset. Nếu tiếp tục hỏi GDD, Q408 nên tập trung quy tắc chung của đòn đánh cận chiến (ví dụ xác định trúng mục tiêu tại frame tác động) thay vì hỏi các thông số nhỏ riêng từng animation.

### Q408 — Kiểm tra phạm vi và hướng đánh đúng thời điểm hiệu lực (06/11/2026)

**[ĐÃ CHỐT — A]** Người dùng xác nhận nguyên văn: “GDD — Q408 — Cách xác định trúng đòn cận chiến của Zimbo: A. Kiểm tra phạm vi và hướng tại thời điểm damage; Player ra khỏi vùng thì đòn trượt”.

**Quy tắc:** Khi bắt đầu animation đánh cận chiến thông thường, Zimbo **không khóa sẵn kết quả trúng đòn lên Player**. Tại **thời điểm tác động của animation**, hệ thống kiểm tra **lại cả phạm vi và hướng/vùng đánh hợp lệ**. Nếu Player đã né ra ngoài vùng hợp lệ trước mốc đó thì **đòn trượt**, không áp dụng sát thương. Nếu còn nằm trong vùng hợp lệ thì đòn có thể trúng theo logic va chạm của hệ thống. Mốc kiểm tra phải khớp animation tương ứng và có thể cân chỉnh theo kỹ thuật trong Inspector theo quy tắc dự án; **không suy diễn một frame/số giây cố định từ số sprite sheet**.

**Phạm vi:** Áp dụng đòn cận chiến thông thường của Zimbo theo quy tắc chung, đặc biệt First-Attack Zombie_Small V1 và First-Attack Zombie_Big. **Không làm mất ngoại lệ đã chốt ở Q405–Q406**: Second-Attack Zombie_Big đánh xuống đất phát sóng tròn lan; tại mốc nện bắt đầu sóng và hiệu ứng, còn mục tiêu được kiểm tra khi sóng quét qua vị trí của họ. Các điều kiện trúng đòn không được đánh đồng với khóa mục tiêu lúc bắt đầu animation.

**[TRẠNG THÁI]** Đây là quyết định thiết kế của người dùng từ lượt Q408 trước Q409; lần ghi GitHub trực tiếp ở Q408 trước đó không thực hiện được, nay đồng bộ vào GDD chính thức cùng Q409. **Chưa triển khai/kiểm thử Unity; không sửa `main`.**

### Q409 — Zimbo dừng di chuyển trong lúc thực hiện animation cận chiến thông thường (06/11/2026)

**[ĐÃ CHỐT — A]** Người dùng xác nhận nguyên văn: “GDD — Q409 — Di chuyển khi Zimbo tấn công cận chiến: A. Dừng di chuyển khi bắt đầu đánh, hoàn tất animation mới di chuyển tiếp”.

**Quy tắc:** Khi Zimbo khởi động **animation đánh cận chiến thông thường**, AI **ngừng di chuyển tịnh tiến ngay từ lúc bắt đầu animation**. Trong thời gian clip tấn công còn đang phát, **không tiếp tục chạy/đuổi Player bằng di chuyển thông thường**; chỉ tiếp tục di chuyển và truy đuổi khi animation đã hoàn tất. Nếu Player né đi trong khoảng đó, Zimbo không tự tiến theo để bù khoảng cách khi đang đánh; **Q408 vẫn kiểm tra phạm vi và hướng tại đúng mốc tác động**, do đó đòn có thể trượt.

**Giới hạn diễn giải:** Quyết định nói về **di chuyển khi đánh cận chiến thông thường**, chưa tự chốt có khóa hoàn toàn hướng quay/aim hay không, xử lý knockback/physics ngoài ý muốn, đòn bị hủy, phản ứng va chạm hoặc điều kiện ngắt animation. Không diễn giải thành cấm mọi di chuyển do tác động vật lý, hoặc phủ định **sóng nện đất của Zombie_Big** (Q405–Q406) hay **Second-Attack lao qua mục tiêu của Zombie_Small được để dành sau V1** (Q407). Những chuyển động đặc biệt của kỹ năng, nếu có, phải được thiết kế/triển khai riêng đúng animation và quyết định liên quan; không tự áp chuyển động lao vào V1.

**[KHI TRIỂN KHAI]** Phối hợp cơ chế AI tìm đường NavMeshAgent và dịch chuyển bằng CharacterController đang có, tránh việc quái trượt theo quỹ đạo đuổi trong lúc animation đánh, nhưng không phá thiết lập đồng bộ agent/CharacterController hiện hữu. Kiểm tra kết hợp Q408 để Player có thể né khỏi vùng đánh.

**[TRẠNG THÁI]** Chỉ GDD Q409 đã chốt; chưa code/compile/test Unity. Nhánh gameplay `main` không được chỉnh. Câu tiếp theo nếu có giá trị Q410: Zimbo có được tiếp tục xoay mặt theo vị trí Player khi đang đánh tại chỗ hay khóa hướng trong suốt clip?

### Q410 — Khóa hướng đánh trong animation cận chiến (06/11/2026)

**[ĐÃ CHỐT — A]** Người dùng xác nhận: “GDD — Q410 — Hướng đánh của Zimbo khi đứng tấn công: A. Khóa hướng đánh từ lúc bắt đầu animation”.

Với các đòn cận chiến thông thường, Zimbo **chốt hướng đánh khi bắt đầu animation**, đứng lại đến khi clip hoàn tất theo Q409 và **không tự xoay hướng đánh theo Player** trong lúc ra đòn. Đúng thời điểm damage, Q408 kiểm tra lại phạm vi và vùng/hướng đánh **theo hướng đã khóa**: Player né ra khỏi vùng thì đòn trượt. Sau khi hoàn tất animation, Zimbo mới cập nhật hướng và tiếp tục di chuyển.

Không nhầm khóa hướng tấn công với tắt **Camera Face** của sprite. Đòn đặc biệt (sóng tròn Zombie_Big Q405–Q406, hành vi lao vượt và tự quay lại của Zombie_Small ở phiên bản sau V1 Q407) giữ đặc tả riêng, không tự áp dụng hướng đánh thường. **[CHƯA CHỐT]** Có ngắt đòn khi trúng đạn/knockback không. **[CHƯA CODE/TEST UNITY]** Không chỉnh `main`. Q411 có thể hỏi cách xử lý gián đoạn tấn công.

### Q411 — Nhận sát thương thường không ngắt đòn; choáng hoặc Knockback đủ điều kiện mới ngắt (06/11/2026)

**[ĐÃ CHỐT — C]** Người dùng xác nhận nguyên văn: “GDD — Q411 — Zimbo nhận sát thương khi đang tấn công: C. Chỉ hủy khi choáng hoặc Knockback đáp ứng điều kiện, damage thường không hủy”.

**Quy tắc gameplay:** Khi Zimbo đang thực hiện animation tấn công, việc **nhận damage thông thường** (ví dụ trúng đạn nhưng còn sống) **không tự hủy, không tự khởi động lại đòn đang thực hiện**; animation và thời điểm tác động có thể tiếp tục theo Q408–Q410. Chỉ **trạng thái choáng (Stun)** hoặc **Knockback đủ điều kiện gây gián đoạn** mới cho phép **hủy đòn tấn công đang phát**. Nếu Zimbo chết trong khi đánh, thực hiện quy trình chết hiện hành thay vì tiếp tục tấn công sau khi chết. Khi hủy đòn do choáng/Knockback hợp lệ, **không được thực thi damage còn chờ của chính đòn đã hủy**, tránh gây sát thương từ animation không còn đang diễn ra.

**Phạm vi:** Đây là luật gián đoạn đòn đánh Zimbo, không tự tạo hệ thống Stun hoặc ngưỡng Knockback mới nếu hiện chưa có. Phải bảo toàn quy tắc Q408 kiểm tra vùng trúng tại thời điểm damage, Q409 đứng lại trong animation cận chiến thường, Q410 khóa hướng đánh, cùng các mô tả riêng về Axe/B ig/Small tại Q403–Q407. Không diễn giải mọi va chạm hoặc bất kỳ lần trừ HP nào thành Knockback đủ điều kiện.

**[CHƯA CHỐT]** Chính xác **điều kiện Knockback nào đủ mạnh để ngắt đòn**, cách thiết lập ngưỡng (nếu dùng), thời gian/loại Stun, thời gian hồi phục, trường hợp liên tục bị khống chế, xử lý chu kỳ ba đòn thường rồi một đòn mạnh của Zombie_Big khi một đòn bị hủy, và hành vi riêng đối với hoạt ảnh đặc biệt. Không mặc nhiên xác nhận những cơ chế này đã được lập trình. Quy tắc bảo vệ damage đã hủy là hệ quả kỹ thuật của việc hủy đòn, không phải quyết định về reset chuỗi combo.

**[TRẠNG THÁI]** Chốt GDD Q411, chưa triển khai/compile/test Unity. Không thay đổi `main`, scene hoặc prefab. Nếu cần hỏi câu thiết kế có ý nghĩa, Q412 xác định điều kiện Knockback ngắt đòn.

### Q412 — Bất kỳ Knockback hợp lệ nào cũng ngắt đòn tấn công Zimbo (06/11/2026)

**[ĐÃ CHỐT — A]** Người dùng xác nhận nguyên văn: “GDD — Q412 — Điều kiện Knockback làm gián đoạn đòn đánh: A. Bất kỳ Knockback hợp lệ nào cũng hủy đòn”.

**Quy tắc:** Khi Zimbo đang thực hiện đòn tấn công mà **thực sự nhận hiệu ứng Knockback hợp lệ**, phải **hủy ngay đòn tấn công đang diễn ra**, không phân biệt lực Knockback lớn hay nhỏ và **không cần so sánh ngưỡng lực riêng để xác định có hủy đòn hay không**. Hủy trạng thái/animation tấn công và **không gây damage còn chờ từ đòn đã bị ngắt**. Quá trình đẩy lùi/đổi trạng thái và phục hồi sẽ tuân theo hệ thống Knockback và AI thực tế khi triển khai, không tự sáng tạo một quy tắc hồi phục chưa được duyệt.

**Kết hợp Q411:** **Chỉ mất HP / nhận sát thương thông thường không tự ngắt đòn** nếu không tạo Knockback hợp lệ hoặc Stun. Nếu hiệu ứng Stun xảy ra, vẫn ngắt đòn theo Q411. Nếu Zimbo chết, hành vi chết hiện hành ưu tiên. Phân biệt **Knockback hợp lệ đã áp dụng** với lực va chạm không cấu thành Knockback, hoặc cú đánh chỉ gây damage; không suy ra rằng mọi viên đạn trúng đều luôn đẩy lùi. Quy tắc không đặt yêu cầu thêm một ngưỡng gián đoạn hoặc nhiều biến điều chỉnh gây phức tạp Inspector.

**[CHƯA CHỐT / CẦN ĐỐI CHIẾU KHI CODE]** Nguồn nào thật sự gây Knockback hợp lệ, thời lượng phục hồi khi bị đẩy lùi, trạng thái AI quay lại hành động nào sau gián đoạn, cách xử lý bộ đếm combo 3 First-Attack → 1 Second-Attack của Zombie_Big nếu đòn bị hủy. Đây không phải lý do tự tạo ngưỡng lực mới. Q408–Q410 về thời điểm kiểm tra trúng, dừng di chuyển và khóa hướng vẫn giữ cho đòn cận chiến thông thường **chưa bị ngắt**; Q403–Q407 về từng biến thể Zimbo vẫn giữ.

**[TRẠNG THÁI]** Đã chốt GDD Q412, chưa triển khai/compile/test Unity. Không chỉnh `main` hoặc prefab. Câu thiết kế kế tiếp nếu cần Q413: quy tắc gây damage của rìu Zombie_Axe khi đang bay, một khác biệt gameplay quan trọng chưa chốt ở Q403.

### Q413 — Rìu Zombie_Axe chỉ gây damage khi bay va chạm Player (06/11/2026)

**[ĐÃ CHỐT — A]** Người dùng xác nhận nguyên văn: “GDD — Q413 — Cách rìu Zombie_Axe gây sát thương: A. Gây damage khi bay va chạm Player, không gây damage thêm khi rơi”.

**Quy tắc gameplay:** Khi `Zombie_Axe` ném rìu theo Q403, rìu **gây damage cho Player khi đang bay và thực sự va chạm Player**. Không khóa kết quả gây damage ngay khi bắt đầu animation ném. Nếu rìu bay không va chạm Player thì **không gây damage cho Player chỉ vì đòn ném đã được thực hiện**. Khi rìu tiếp đất, nằm trên mặt đất hoặc được Zombie_Axe nhặt lại, **không phát sinh thêm damage vì sự kiện tiếp đất/nhặt rìu**. Không tự thêm vùng sát thương nổ đất hoặc sóng gây damage như Second-Attack của Zombie_Big (Q405–Q406).

**Giữ Q403–Q404:** Rìu rời tay, Zimbo chuyển trạng thái **No-Axe** và có thể đánh thường. Rìu rơi vào World và có thể được nhặt lại; toggle Inspector chỉ điều khiển **chủ động trở lại nhặt** hay không, còn vô tình chạm rìu vẫn nhặt. Nếu đang chủ động đi nhặt rìu thì ưu tiên nhặt, không chủ động đánh thường theo Q404. Nhặt lại thành công phải **lùi về khoảng cách an toàn và chờ** trước khi ném tiếp. Q411–Q412 về gián đoạn animation do Stun/Knockback hợp lệ tiếp tục được giữ ở phạm vi phù hợp.

**[CHƯA CHỐT]** Điểm/đường bay, tốc độ, Collider và vật lý của rìu; vị trí rìu rơi sau khi **trúng Player**, trượt hoặc va chạm vật cản; liệu một lượt ném có thể trúng nhiều mục tiêu hay không; rìu có thể bị đối tượng khác nhặt hoặc mất hay không. Không tự suy diễn rìu xuyên qua Player, tự quay về tay, gây damage nhiều lần hoặc tiêu biến ngay sau khi va chạm. Các số liệu cân bằng cần kiểm tra cùng asset và mã khi triển khai.

**[TRẠNG THÁI]** Đã chốt GDD Q413, chưa code/compile/test Unity. Không sửa `main` hay prefab. Câu GDD tiếp theo Q414 nếu cần có giá trị: cách xử lý vị trí rìu dừng/rơi khi đã va chạm Player hoặc địa hình.


---

## PHỤ LỤC C — QUYẾT ĐỊNH GDD Q414–Q428 (ĐỒNG BỘ NGÀY 07/11/2026)

Các quyết định Q414–Q427 dưới đây được chuyển từ hồ sơ bàn giao đã ghi nhận trước đó; giữ nguyên mã câu và phạm vi quyết định. Những chú thích về tình trạng đồng bộ trong hồ sơ cũ chỉ mô tả thời điểm trước khi phụ lục này được đưa vào GDD. Các quyết định ghi nhận **thiết kế**, không xác nhận đã code hoặc kiểm thử Unity.

### BỔ SUNG GDD Q414–Q415 — RÌU ZOMBIE_AXE (06/11/2026)

**[Q414 ĐÃ CHỐT A]** Khi rìu Zombie_Axe đang bay va chạm Player hoặc vật cản, rìu dừng bay, rơi trên đất, tồn tại tạm thời rồi tự biến mất sau thời gian chỉnh **Unity Inspector**. Q413 vẫn chỉ gây sát thương khi bay va chạm Player, không gây thêm damage lúc rơi/tiếp đất. Q403–Q404 đã duyệt việc Zombie_Axe nhặt rìu còn tồn tại và chọn chủ động tìm nhặt bằng checkbox Inspector, nên không hỏi lại.

**[Q415 ĐÃ CHỐT A + GHI CHÚ]** Rìu đã ném **không thể được Player nhặt hoặc sử dụng** trong Game V1; **chỉ Zombie mới được nhặt**. Quy trình Zombie_Axe nhặt lại đã chốt Q403–Q404. Không tự coi mọi Zombie khác đều có animation hoặc AI nhặt rìu. **Hiện chưa có asset rìu cho Player**; người dùng nói tương lai *có thể* thêm asset rìu để Player nhặt và đánh cận chiến — ghi **[Ý TƯỞNG TƯƠNG LAI/CHƯA CHỐT]**, không tự biến thành phạm vi V1.

**[CHƯA CHỐT]** Rìu mất vì hết thời gian mà Zombie_Axe chưa nhặt thì AI duy trì No-Axe hay tái sinh/tìm rìu khác; chi tiết thời gian cụ thể và vật lý của rìu. **[CHƯA TRIỂN KHAI/CHƯA TEST UNITY]** Đây chỉ là cập nhật GDD; tuyệt đối không sửa main/gameplay/prefab. Câu hỏi GDD tiếp theo: Q416 về hậu quả rìu biến mất.

### ĐÍNH CHÍNH GDD Q416 — TRÙNG Ý Q403–Q404 (06/11/2026)

**[Q416 ĐÃ CHỐT A + GHI CHÚ]** Người dùng xác nhận: “GDD — Q416 — Khi rìu đã biến mất, Zombie_Axe sẽ làm gì: A. Tiếp tục chiến đấu bằng đòn đánh thường trong trạng thái No-Axe cho đến khi chết”. Ghi chú: “tôi nhớ phần này tôi từng nói rồi mà, quái sẽ có thể bật tắt ở inspector zimbo có thể đi nhặt rìu hoặc khi ném rìu ròi thì chỉ đánh thường, đừng hỏi lại mấy cái tôi đã nói rồi chứ”.

**[ĐÍNH CHÍNH QUY TRÌNH]** Q416 phần lớn lặp lại Q403–Q404 vốn đã chốt: toggle Inspector bật thì Zombie_Axe chủ động tìm/nhặt lại rìu rơi còn tồn tại; tắt thì không chủ động nhặt và tiếp tục cận chiến No-Axe; dù tắt, vô tình chạm rìu vẫn nhặt. Khi nhặt thành công phải lùi khoảng cách an toàn và chờ mới ném lại. Q416 chỉ xác nhận thêm **nếu rìu đã hết thời gian và biến mất**, Zombie_Axe **không tự có rìu mới**, tiếp tục đánh thường No-Axe cho đến khi chết. **Không hỏi lại** những trường hợp/tình huống đã được bao phủ bởi Q403–Q404, không biến ngoại lệ vi mô thành câu hỏi GDD mới. Trước khi đưa câu tiếp theo phải kiểm tra GDD và các câu đã chốt, chỉ hỏi khoảng trống thiết kế thực sự có giá trị.

**[TRẠNG THÁI]** Chỉ chốt yêu cầu thiết kế, chưa code/compile/test Unity; không sửa `main`.

### GDD Q417 — ZIMBO KHÔNG GÂY SÁT THƯƠNG CHO NHAU (06/11/2026)

**[ĐÃ CHỐT — A]** Người dùng xác nhận nguyên văn: “GDD — Q417 — Zimbo có thể gây sát thương cho nhau không: A. Mọi đòn đánh của Zimbo đều không gây sát thương cho Zimbo khác”.

**Quy tắc chiến đấu V1:** Mọi loại Zimbo **không gây damage cho Zimbo khác** bởi bất kỳ đòn đánh nào của chúng. Bao gồm đòn cận chiến thường, rìu bay `Zombie_Axe` và đòn diện rộng của `Zombie_Big`. Quy tắc chặn friendly fire chỉ áp dụng sát thương Zimbo → Zimbo; **không làm mất sát thương tới Player** khi thỏa điều kiện trúng đòn đã chốt ở Q408/Q413. Không tự suy diễn thêm về collision, đẩy lùi, sát thương từ nguồn khác hoặc phá công trình khi chưa được hỏi/chốt.

**[TRẠNG THÁI]** GDD đã chốt, chưa code/compile/test Unity. Không chỉnh gameplay hoặc nhánh `main`. Sau Q417, không hỏi lại các tình huống nhỏ của cùng quy tắc miễn nhiễm sát thương giữa Zimbo.

### GDD Q418 — ZIMBO GHI NHỚ VỊ TRÍ CUỐI VÀ TÌM KIẾM PLAYER (06/11/2026)

**[ĐÃ CHỐT — B + GHI CHÚ NGƯỜI DÙNG]** Người dùng xác nhận nguyên văn: “GDD — Q418 — Zimbo mất dấu Player khi truy đuổi: B. Đến vị trí cuối cùng phát hiện Player, tìm kiếm một khoảng thời gian rồi bỏ cuộc”. Ghi chú nguyên văn: “hệ thông AI thông minh chứ không chỉ đơn thuần là quái di chuyển theo code”.

**Quy tắc gameplay:** Khi Zimbo mất dấu Player (ra ngoài phạm vi phát hiện / không còn xác định Player), Zimbo **ghi nhớ vị trí Player được phát hiện lần cuối**, tiếp tục di chuyển đến đó và **chủ động tìm kiếm trong một khoảng thời gian**. Nếu phát hiện lại Player trong thời gian tìm, quay lại truy đuổi; nếu không, bỏ cuộc và trở lại trạng thái hành vi bình thường. Thời gian, chuyển trạng thái, hoạt ảnh và chiến thuật tìm kiếm chi tiết có thể cấu hình khi triển khai; **chưa có giá trị cân bằng được chốt**.

**[ĐỊNH HƯỚNG AI ĐÃ XÁC NHẬN]** Hệ thống AI Zimbo phải có phản ứng hợp lý, linh hoạt và nhận biết tình huống, không chỉ di chuyển máy móc theo Player bằng một đoạn code đuổi đơn giản. Mô tả này **không tự phê duyệt** nghe tiếng động, điều tra âm thanh, hợp tác bầy đàn, dự đoán đường chạy, né đạn hoặc cảm biến đặc biệt: các cơ chế đó chỉ được coi là đã chốt khi người dùng xác nhận riêng. Giữ nguyên quy tắc AI/NavMesh/CharacterController đã xác nhận ở phần kỹ thuật; đây là GDD, **chưa code/compile/test Unity**.

**[TRÁNH HỎI TRÙNG]** Q418 đã bao gồm trường hợp phát hiện lại Player trong lúc tìm kiếm và thất bại khi tìm kiếm. Không hỏi lại các nhánh hiển nhiên đó. Nếu hỏi câu tiếp theo, ưu tiên vấn đề cấp hệ thống còn trống, như những tín hiệu Zimbo có thể dùng để nhận biết Player.

### GDD Q419 — ZIMBO PHÁT HIỆN PLAYER BẰNG TẦM NHÌN VÀ THÍNH GIÁC (06/11/2026)

**[Q419 ĐÃ CHỐT — B]** Người dùng xác nhận nguyên văn: “GDD — Q419 — Khả năng phát hiện Player của AI Zimbo: B. Kết hợp tầm nhìn và thính giác, điều tra nguồn tiếng động”.

**Quy tắc gameplay:** Zimbo có thể phát hiện Player bằng **quan sát hợp lệ** và bằng **nghe tiếng động** phát ra trong World, gồm tiếng súng hoặc hoạt động phát tiếng động của Player. Khi nghe nguồn âm thanh đáng chú ý, Zimbo có khả năng **điều tra khu vực phát ra âm thanh**, không chỉ đi thẳng theo Player đã nhìn thấy. Hệ nhận biết cần phù hợp định hướng AI linh hoạt đã chốt tại Q418, với hành vi ghi nhớ vị trí cuối cùng phát hiện Player và tìm kiếm một thời gian nếu mất dấu; khi tìm lại thấy Player thì tiếp tục đuổi.

**[CHƯA CHỐT CHI TIẾT]** Cách kiểm tra vật che tầm nhìn, phân nhóm mức độ âm thanh, bán kính/độ nhạy, loại tiếng động cụ thể ngoài ví dụ, độ chính xác của vị trí nguồn âm, thời gian điều tra, điều kiện hủy điều tra, cách các Zombie chia sẻ thông tin. Không tự gán khả năng đánh hơi, theo dấu chân hay định vị chính xác qua mọi bức tường. Thông số phục vụ cân chỉnh (ví dụ bán kính, thời gian, độ nhạy) cần có Tooltip tiếng Việt và chỉnh Inspector khi triển khai, không ấn định số.

**[HỎI TIẾP, TRÁNH LẶP]** Q419 đã bao hàm quan sát, nghe và điều tra tiếng động. Không hỏi lại từng hành vi đó; nếu cần làm rõ tiếp thì hỏi riêng vấn đề cấp hệ thống mới, ví dụ việc phát hiện Player của một Zimbo có truyền thông tin/thu hút những Zimbo khác hay không.

### GDD Q420 — ZIMBO CHIA SẺ CẢNH BÁO TRONG PHẠM VI GẦN (06/11/2026)

**[ĐÃ CHỐT — B]** Người dùng xác nhận nguyên văn: “GDD — Q420 — Zimbo có chia sẻ thông tin phát hiện Player không: B. Zimbo gần nhau truyền trạng thái cảnh báo để cùng điều tra hoặc truy đuổi”.

**Quy tắc gameplay:** Khi một Zimbo phát hiện Player, nó **có thể truyền trạng thái cảnh báo đến những Zimbo ở gần**, khiến các cá thể nhận cảnh báo **tham gia điều tra hoặc truy đuổi** phù hợp với thông tin được truyền. **Không yêu cầu tất cả Zimbo phải tự nhìn thấy Player** mới có phản ứng. Kết hợp Q418 (ghi nhớ vị trí cuối và tìm kiếm khi mất dấu) và Q419 (cảm nhận bằng tầm nhìn/thính giác, điều tra tiếng động). Phạm vi và tham số cảnh báo phải có khả năng điều chỉnh trong Unity Inspector với Tooltip tiếng Việt.

**[CHƯA CHỐT]** Cách truyền tín hiệu (logic hoặc tiếng kêu), bán kính mặc định, độ trễ, truyền tiếp nhiều tầng, mức chính xác của vị trí Player, cơ chế ưu tiên giữa cảnh báo và việc đang làm, thuật toán phối hợp chiến thuật. Không tự suy diễn cảnh báo xuyên suốt toàn World hoặc cập nhật tọa độ Player chính xác liên tục khi không có nguồn quan sát. Định hướng AI thông minh đã chốt Q418 vẫn giữ.

### GDD Q421 — DI CHUYỂN ĐÀN ZIMBO TRÁNH CHEN CHÚC, KHÔNG PHỐI HỢP CHIẾN THUẬT PHỨC TẠP (06/11/2026)

**[ĐÃ CHỐT — B]** Người dùng xác nhận nguyên văn: “GDD — Q421 — AI Zimbo có phối hợp bao vây Player không: B. Zimbo tránh chen chúc và phân tán tiếp cận nhiều hướng, không có chiến thuật nhóm phức tạp”.

**Thiết kế AI Zimbo khi cùng truy đuổi:** Mỗi Zimbo giữ hệ thống tìm đường/di chuyển tránh vật cản; đồng thời tránh chen chúc, chồng lấn để có thể **phân tán tiếp cận Player từ nhiều hướng** theo điều kiện thực tế, nhưng **không có chiến thuật nhóm phức tạp** như chia đội hình/đánh bọc sườn có chủ đích, đoán hướng chạy hay lập kế hoạch chặn đường. Không diễn giải việc phân tán thành cơ chế bao vây chủ động. Giữ Q420 cảnh báo giữa Zimbo gần nhau và Q418–Q419 về tìm kiếm, tầm nhìn và thính giác; **không biến AI thành quái chỉ chạy máy móc theo Player**.

**[CHƯA CHỐT]** Thuật toán separation/avoidance cụ thể, giới hạn đông địch, trọng số phân tán, bán kính, ưu tiên va chạm và đánh giá hiệu năng. Trị số dùng cân chỉnh cần cấu hình Unity Inspector với Tooltip Việt; không tự gán mặc định thành quyết định gameplay.

**[TRẠNG THÁI]** Đã chốt GDD Q421, chưa code/compile/test Unity; không sửa `main`. Kiểm tra phần đã duyệt trước câu tiếp theo để tránh câu hỏi trùng; phần AI khi không có Player/không có mục tiêu chưa có quyết định rõ ràng trong bản GDD đã đọc.

### GDD Q422 — ZIMBO LANG THANG TỰ DO TRONG WORLD (07/11/2026)

**[ĐÃ CHỐT — C]** Người dùng xác nhận nguyên văn: “GDD — Q422 — Hành vi Zimbo khi chưa phát hiện Player: C. Tự do lang thang khắp World, tìm đường và tránh vật cản”.

**Thiết kế AI:** Khi chưa phát hiện Player bằng các kênh Q419 (tầm nhìn/thính giác) và chưa nhận cảnh báo Q420, Zimbo **không bị khóa trong bán kính quanh điểm Spawn**, mà có thể **lang thang tự do trong World**, sử dụng tìm đường để tránh vật cản hiện hữu. Khi có tín hiệu Player/tiếng động/cảnh báo, AI chuyển hành vi nhận biết, điều tra hoặc truy đuổi theo Q418–Q420. Nếu mất dấu, tìm kiếm thất bại và quay về bình thường theo Q418, Zimbo có thể tiếp tục trạng thái lang thang tự do. Không thêm đội hình phức tạp (Q421).

**[RANH GIỚI QUAN TRỌNG]** “Tự do lang thang khắp World” là **phạm vi thiết kế hành vi**, không đồng nghĩa Unity phải mô phỏng mọi Zimbo ở các Chunk đã Unload bằng AI/NavMesh chạy liên tục. Cách lưu vị trí, trạng thái, spawn/despawn hoặc mô phỏng Zimbo khi Chunk Unload/Save–Load chưa được quyết định tại Q422, không tự đặt luật. Cũng không mặc định Zimbo đi xuyên vật cản hoặc mất giới hạn hiệu năng.

**[TRẠNG THÁI]** Chốt GDD Q422, **chưa code/compile/test Unity**. Không sửa `main`. Khi có câu tiếp theo, ưu tiên khoảng trống thiết kế có tác động đến gameplay chứ không chia các biến thể nhỏ của Q418–Q422.

### GDD Q423 — ZIMBO ƯU TIÊN ĐƯỜNG VÒNG, PHÁ VẬT CẢN NẾU KHÔNG CÓ ĐƯỜNG (07/11/2026)

**[ĐÃ CHỐT — B]** Người dùng xác nhận nguyên văn: “GDD — Q423 — Zimbo xử lý vật cản khi truy đuổi Player: B. Ưu tiên tìm đường vòng; nếu không có đường hợp lệ thì có thể phá vật cản phá hủy được để mở đường”.

**Quy tắc hành vi:** Khi truy đuổi Player và gặp vật cản, Zimbo trước hết sử dụng hệ thống tìm đường hợp lệ để **đi vòng/né vật cản**. Chỉ khi **không có đường hợp lệ** để tiếp cận Player, AI **có thể tấn công các vật cản thực sự có thể bị phá hủy** để mở lối; sau khi có lối, tiếp tục truy đuổi. Không tự giả định mọi vật cản đều bị phá được, không cho phép Zimbo xuyên Collider và không tự đổi cơ chế NavMeshAgent tìm đường/CharacterController di chuyển đã kiểm thử. Đây là thứ tự ưu tiên hành vi AI, không tự xác định nguyên tắc kiểm tra đường hoặc phạm vi vật thể cụ thể trong code.

**[LIÊN QUAN GDD ĐÃ CHỐT]** Trạm Crafting có HP và có thể bị Zimbo/Player tấn công phá hủy theo §§164–170. Q423 **không đồng nghĩa** AI sẽ phá mọi trạm, nhà, vách hoặc đồ trang trí ở mọi tình huống; điều kiện phải là vật cản phá được đang chặn đường và không tìm được lối vòng. Giữ Q418–Q422: tìm kiếm vị trí cuối, thị giác/thính giác, chia sẻ cảnh báo, phân tán giảm chen chúc, lang thang World.

**[CHƯA CHỐT]** Danh mục cụ thể vật thể có thể bị phá bằng đòn nào; chi tiết chọn vật cản, xác nhận không có lối vòng, chuyển trạng thái nếu phá không thành; các thông số thời gian/phạm vi/cân bằng; cách mô phỏng Zimbo trong Chunk Unload. Không biến các trường hợp kỹ thuật nhỏ thành hàng loạt câu hỏi GDD trùng nhau.

### GDD Q424 — MÔ PHỎNG NGẦM ZIMBO KHI CHUNK UNLOAD (07/11/2026)

**[ĐÃ CHỐT — B + GHI CHÚ NGƯỜI DÙNG]** Xác nhận nguyên văn: “GDD — Q424 — Xử lý Zimbo khi Chunk bị Unload: B. Lưu trạng thái và mô phỏng đơn giản hoạt động Zimbo theo thời gian World khi Chunk Unload”. Ghi chú nguyên văn: “khi unload thì vẫn mất nhưng hệ thống vẫn tính ngầm cách nó di chuyển và hoạt động cho đến khi vào chunk load”.

**Thiết kế đã duyệt:** Khi Chunk Unload, **GameObject/biểu diễn Zimbo đang hoạt động được gỡ khỏi Scene** để tiết kiệm tài nguyên, nhưng **dữ liệu mô phỏng từng Zimbo được giữ lại**. Khi không có đối tượng Unity đang hoạt động, hệ thống vẫn **tính ngầm di chuyển và hoạt động AI** theo tiến trình thời gian World; Zimbo không bị đóng băng ở tọa độ và trạng thái thời điểm Unload. Mô phỏng cần cho phép thay đổi vị trí, bao gồm chuyển qua khu vực Chunk khác khi hợp lý, và khi Chunk liên quan Load trở lại phải dựng Zimbo với **vị trí và trạng thái mô phỏng mới nhất**, không khôi phục máy móc vị trí cũ. Tiếp tục bảo toàn dữ liệu qua Save/Load World phù hợp các luật Save/Load; không coi đây là chạy AI đầy đủ trong Scene khi Unload.

**[ĐỊNH HƯỚNG TRIỂN KHAI, CHƯA DUYỆT CHI TIẾT]** Có thể lưu position/HP/trạng thái AI/mục tiêu và sử dụng cập nhật nhẹ hoặc theo bước thời gian, thay cho toàn bộ Animator, CharacterController, NavMeshAgent và physics của từng Zombie khi Unload. Tần suất tick, cách tránh vật cản, phân bố vị trí qua Chunk, xử lý lúc game tắt và các tương tác thế giới vẫn cần thiết kế để vừa hợp lý vừa tối ưu. Không tự coi có hệ thống nền hoạt động ngoài tiến trình game; không hứa chạy khi game tắt.

**[RANH GIỚI]** Q424 xác nhận sự *tiếp tục hoạt động mô phỏng ngầm* khi Chunk Unload, nhưng **chưa chốt** có mô phỏng phá công trình, phá trạm Crafting hoặc tương tác combat ngoài vùng đã Load hay không. Q423 về ưu tiên tìm đường vòng rồi phá vật cản phù hợp vẫn giữ cho AI trong khu vực hoạt động; không tự suy diễn toàn bộ tương tác vật lý phải chạy ở những Chunk đang Unload.

**[TRẠNG THÁI]** Thiết kế Q424 đã chốt; chưa code/compile/test Unity; không sửa `main` hoặc asset. Ưu tiên hỏi một quyết định cấp hệ thống còn mở về phạm vi mô phỏng tương tác khi Unload; không hỏi lại liệu Zimbo mất GameObject nhưng vẫn di chuyển ngầm.

### GDD Q425 — CHUNK UNLOAD CHỈ MÔ PHỎNG AI/DI CHUYỂN, KHÔNG PHÁ CÔNG TRÌNH (07/11/2026)

**[ĐÃ CHỐT — A]** Người dùng xác nhận nguyên văn: “GDD — Q425 — Zimbo khi Unload có tiếp tục phá công trình không: A. Chỉ mô phỏng di chuyển và hành vi AI, không gây sát thương hay phá hủy công trình trong Chunk Unload”.

**Quy tắc gameplay và World:** Khi Chunk chứa Zimbo đang **Loaded**, AI và cơ chế chiến đấu/phá vật cản hoạt động theo Q423 và quy tắc sát thương đã chốt. Khi **Chunk Unload**, đối tượng Zimbo rời Scene, dữ liệu/AI được mô phỏng nhẹ liên tục theo thời gian World như Q424: lưu và tính vị trí, di chuyển và trạng thái hoạt động. Trong chế độ mô phỏng ngầm này, **không áp dụng damage hoặc phá hủy công trình/vật cản**. Không giả lập phá công trình khi không có GameObject; không thay đổi HP/cấu trúc của công trình trong Chunk Unload do Zimbo. Khi Zimbo đi vào Chunk được Load, khôi phục đối tượng và tiếp tục hành vi hợp lệ, có thể kiểm tra lại đường đi/vật cản tại thực trạng hiện tại.

**[KHÔNG TỰ SUY DIỄN]** Chưa chốt chi tiết xử lý kẹt đường trong mô phỏng ngầm, tốc độ tick, hành vi động trước vật cản, chiến đấu với đối tượng khác ngoài phạm vi mô phỏng hay thuật toán chính xác. Q425 không vô hiệu hóa Q423 trong Chunk đang Load và không có nghĩa Zimbo hoàn toàn bất động khi Unload.

**[TRẠNG THÁI]** Đã chốt thiết kế Q425, chưa code/compile/test Unity; không chỉnh `main`. Tránh hỏi lặp các biến thể vi mô về “đã bắt đầu phá thì sao, khi nào khôi phục phá” vì đã có nguyên tắc tổng quát. Câu tiếp theo nếu cần nên giải quyết khoảng trống thiết kế cấp hệ thống mới: liệu Zimbo có sự khác biệt giữa ban ngày và ban đêm thường (khác với Blood Moon), kiểm tra để không xung đột đặc tính Blood Moon đã chốt.

### GDD Q426 — NGÀY VÀ ĐÊM THƯỜNG KHÔNG THAY ĐỔI CHỈ SỐ/HÀNH VI ZIMBO (07/11/2026)

**[ĐÃ CHỐT — A]** Người dùng xác nhận nguyên văn: “GDD — Q426 — Zimbo vào ban đêm thường có nguy hiểm hơn ban ngày không: A. Không khác biệt, Zimbo có sức mạnh và hành vi như nhau giữa ngày và đêm thường”.

**Quy tắc V1:** Trong **ngày thường và đêm thường**, Zimbo có **chỉ số sức mạnh và hành vi AI tương đương**. Thời điểm trời tối **không tự cấp** bonus HP, damage, tốc độ, phạm vi phát hiện, độ hung hãn, hay những hành vi AI mới. Các hành vi Q418–Q425 (mất dấu/tìm kiếm, tầm nhìn-thính giác, chia sẻ cảnh báo, tránh chen chúc, lang thang World, tìm vòng-phá vật cản khi truy đuổi, mô phỏng ngầm khi Chunk Unload và không phá trong Chunk Unload) không bị đổi riêng vì đêm thường.

**[GIỮ NGUYÊN QUY TẮC KHÁC]** Blood Moon có cơ chế tăng độ nguy hiểm riêng đã duyệt, không bị Q426 xóa bỏ. Tăng độ khó theo ngày World nếu đã duyệt vẫn độc lập với chu kỳ ngày/đêm; không đồng nhất đêm thường với Blood Moon. Q426 không tự quy định spawn theo ngày/đêm hoặc thay đổi hiệu ứng ánh sáng của World khi đêm.

### GDD Q427 — ZIMBO BỊ TẤN CÔNG CHỈ PHÁT HIỆN VÙNG NGHI NGỜ (07/11/2026)

**[ĐÃ CHỐT — B + GHI CHÚ NGƯỜI DÙNG]** Người dùng xác nhận nguyên văn: “GDD — Q427 — AI Zimbo phản ứng khi bị Player tấn công từ xa nhưng chưa phát hiện Player: B. Nhận biết hướng hoặc khu vực nguồn tấn công, đến điều tra và tìm Player bằng tầm nhìn, thính giác”. Ghi chú nguyên văn: “sẽ chỉ phát hiện 1 vùng rộng quanh player chứ không biết cụ thể vị trí khi tới vùng đó nếu thầy player thì tầng công còn khôgn thấy thì vẫn về trạng thái ban đầu”.

**Quy tắc gameplay:** Khi Zimbo bị Player gây sát thương từ xa mà **chưa nhìn thấy Player và chưa xác định vị trí bằng nghe**, AI chỉ có được **một vùng nghi ngờ tương đối rộng quanh vị trí Player vào thời điểm tấn công**, không biết chính xác tọa độ. Zimbo di chuyển đến vùng nghi ngờ và điều tra bằng khả năng quan sát/thính giác đã chốt Q419. Nếu tới khu vực và **phát hiện Player**, chuyển sang truy đuổi/tấn công phù hợp; nếu **không phát hiện**, **trở về trạng thái AI trước đó**, trong trường hợp đang lang thang thì tiếp tục lang thang tự do Q422. Không tự biến hướng/vùng nghi ngờ thành điểm định vị Player chính xác, không tự khóa mục tiêu vào Player xuyên vật cản hoặc tiếp tục cập nhật vị trí Player khi không có dữ kiện. Điều kiện chuyển trạng thái khi đã nhìn thấy và sau đó mất dấu tiếp tục do Q418 điều chỉnh, không lẫn với trường hợp chưa từng phát hiện mục tiêu ở Q427.

**[INSPECTOR / CHƯA CHỐT SỐ]** Kích thước/bán kính vùng nghi ngờ, thời gian và cách chọn các điểm điều tra bên trong vùng là thông số cần điều chỉnh/thiết kế khi triển khai; chưa chốt số hoặc thuật toán. Không hỏi các nhánh hiển nhiên đã bao phủ: thấy Player thì tấn công; không thấy thì quay lại trạng thái trước đó. Không tự tạo cơ chế biết tọa độ khi chỉ nhận sát thương.

### Q428 — Mục tiêu tấn công chính và hành vi đánh đồ vật ngẫu nhiên của Zimbo (07/11/2026)

**[ĐÃ CHỐT — A + GHI CHÚ]** Người dùng xác nhận: “GDD — Q428 — AI Zimbo có thể tấn công những mục tiêu nào ngoài Player: A. Chỉ chủ động tấn công Player; phá vật cản khi cần mở đường truy đuổi”. Ghi chú nguyên văn: “kiểu lâu lâu có thể zimbo đánh vài cái vào đồ vật”.

**Quy tắc gameplay:** Player là mục tiêu **chủ động ưu tiên** của AI Zimbo. Khi truy đuổi, Zimbo ưu tiên tìm đường vòng; chỉ phá vật cản thực sự phá hủy được nếu không có đường hợp lệ theo Q423. **Ngoại lệ hành vi tự phát:** Thỉnh thoảng Zimbo có thể đánh vài đòn vào đồ vật xung quanh mà không xem công trình là đối tượng phải liên tục truy sát/phá cho bằng được. Hành vi ngẫu nhiên có thể xảy ra cả lúc không truy đuổi Player. Không tự suy ra Zimbo tự săn lùng công trình, tàn phá có hệ thống hoặc chủ động xóa toàn bộ căn cứ khi Player không có mặt. Q425 vẫn ưu tiên: Zimbo trong Chunk Unload chỉ được mô phỏng nhẹ AI/di chuyển, **không gây damage hay phá đồ vật/công trình**.

**[CHƯA CHỐT CHI TIẾT]** Chưa xác định danh sách loại đồ vật có thể bị đánh tự phát, tần suất/xác suất, số đòn, thời điểm tạm dừng và xử lý gián đoạn nếu phát hiện Player. **Q429 đã làm rõ: nếu đồ vật có HP và phá hủy được, đòn đánh ngẫu nhiên hợp lệ gây sát thương thật; không chỉ là animation.** Những điểm này cần được quyết định hoặc cân chỉnh khi triển khai, không được áp đặt trị số mới.

**[TRẠNG THÁI]** Đã chốt quyết định GDD Q428; chưa code/compile/test Unity; không chỉnh `main`, prefab hoặc asset.


### Q429 — Đòn đánh ngẫu nhiên của Zimbo gây sát thương thật lên đồ vật hợp lệ (07/11/2026)

**[ĐÃ CHỐT — A]** Người dùng xác nhận nguyên văn: “GDD — Q429 — Đòn đánh ngẫu nhiên của Zimbo vào đồ vật có gây sát thương thật không: A. Có, nếu đồ vật có HP và có thể phá hủy thì đòn đánh trừ HP thật”.

**Quy tắc gameplay:** Bổ sung Q428: khi Zimbo thỉnh thoảng đánh vào một đồ vật trong World mà **đồ vật có HP và được phép bị phá hủy**, cú đánh hợp lệ **gây damage thật và trừ HP của đồ vật**. Có thể phá hủy đồ vật khi cơ chế HP/điều kiện phá hủy của chính đối tượng cho phép. Hành vi này mang tính thỉnh thoảng/đánh vài cái theo Q428, không phải nhiệm vụ liên tục tìm kiếm công trình và phá sạch. Trong lúc truy đuổi Player, vẫn ưu tiên di chuyển vòng, và chỉ cần phá vật cản hợp lệ nếu không có lối đi (Q423). Khi Chunk Unload, **không gây sát thương hay phá công trình** (Q425).

**[CHƯA CHỐT]** Danh mục đối tượng chịu đòn ngẫu nhiên, xác suất/tần suất, số đòn cụ thể, giá trị damage, cách chọn mục tiêu và độ ưu tiên gián đoạn. Không tự coi mọi đồ vật đều có HP hoặc được phép phá.

**[TRẠNG THÁI]** Đã chốt GDD Q429, chưa triển khai/compile/test Unity. Không sửa `main` hoặc asset.


### Q430 — Phạm vi thu hút Zimbo theo loại nguồn tiếng động (07/11/2026)

**[ĐÃ CHỐT — A]** Người dùng xác nhận nguyên văn: “GDD — Q430 — Zimbo phân biệt độ lớn của tiếng động như thế nào: A. Mỗi loại nguồn tiếng động có phạm vi thu hút Zimbo riêng, chỉnh được trong Inspector”.

**Quy tắc gameplay:** Mỗi **loại nguồn tiếng động** hợp lệ trong World có **bán kính/phạm vi thu hút AI Zimbo riêng**; mỗi thông số phải **chỉnh được trong Unity Inspector** và có Tooltip tiếng Việt phù hợp quy tắc kỹ thuật dự án. Khi tiếng động phát sinh, những Zimbo ở phạm vi nghe hợp lệ có thể điều tra khu vực nguồn âm theo Q419, phối hợp Q420 (truyền trạng thái cảnh báo giữa Zimbo ở gần), Q418 (ghi nhớ, tìm kiếm và từ bỏ khi không tìm thấy) và Q427 (chỉ điều tra vùng nghi ngờ khi bị tấn công từ xa). Đây là phạm vi phát hiện/thu hút riêng theo **loại nguồn tiếng động**, không áp cùng một bán kính cho mọi âm; không tự giới hạn hai nhóm tiếng lớn/nhỏ.

**[CHƯA CHỐT]** Danh sách chính xác các loại nguồn phát tiếng động trong V1, bán kính mặc định từng nguồn, độ chính xác xác định vị trí âm thanh đã được Q432 chốt là **chỉ vùng nghi ngờ rộng**, quy tắc vật cản đã được Q431 xác nhận không gây giảm âm, mức ưu tiên so với hành vi AI hiện hành và cách xử lý nhiều nguồn tiếng cùng lúc. Các vấn đề này chưa được tự động xác nhận chỉ bởi việc chọn A; không tự đặt giá trị Inspector cố định.

**[TRẠNG THÁI]** Chốt thiết kế Q430, chưa code/compile/test Unity; không sửa `main`, prefab hoặc asset.


### Q431 — Vật cản không ảnh hưởng đến phạm vi Zimbo nghe tiếng động (07/11/2026)

**[ĐÃ CHỐT — B]** Người dùng xác nhận nguyên văn: “GDD — Q431 — Vật cản có ảnh hưởng đến khả năng nghe của Zimbo không: B. Không, Zimbo nghe theo bán kính riêng bất kể vật cản”.

**Quy tắc gameplay:** Hệ thống **thính giác** AI Zimbo kiểm tra nguồn tiếng động trong **bán kính thu hút tương ứng với loại nguồn âm thanh** đã chốt Q430. **Tường, nhà và các vật cản giữa nguồn tiếng và Zimbo không làm giảm hoặc loại bỏ phạm vi nghe**; không yêu cầu đường truyền trực tiếp (line-of-sight) cho âm thanh. Zimbo nằm trong phạm vi hợp lệ có thể nhận tín hiệu âm thanh và điều tra theo Q419. Không tạo hiệu ứng cách âm, giảm bán kính vì vật cản hoặc chặn tiếng từ phía bên kia tường trong V1 nếu không có đính chính thiết kế sau này.

**[RANH GIỚI]** Quyết định này chỉ áp dụng **nghe tiếng động**, không cho phép Zimbo nhìn xuyên tường, không xác nhận Player như mục tiêu đã được nhìn thấy, không cập nhật liên tục vị trí Player khi không có dữ kiện. Q418–Q420, Q427 về điều tra vùng nghi ngờ, mất dấu, chia sẻ cảnh báo và Q423 tìm đường vẫn giữ. Nghe được tiếng không có nghĩa đi xuyên tường; Zimbo vẫn phải tìm đường hợp lệ. Q431 không tự ấn định tọa độ chính xác của nguồn tiếng, thời gian điều tra hay mức ưu tiên các kích thích cùng lúc.

**[CHƯA CHỐT]** Cách xác định khu vực điều tra từ nguồn âm, ưu tiên khi có nhiều tín hiệu hoặc đang truy đuổi, danh mục nguồn âm, bán kính cụ thể. Thông số cấu hình phải có Tooltip tiếng Việt khi triển khai.

**[TRẠNG THÁI]** Đã chốt GDD Q431, chưa code/compile/test Unity; không sửa `main`, prefab hoặc asset.


### Q432 — Tiếng động chỉ cho Zimbo biết vùng nghi ngờ, không xác định chính xác vị trí (08/11/2026)

**[ĐÃ CHỐT — B]** Người dùng xác nhận nguyên văn: “GDD — Q432 — Zimbo xác định vị trí nguồn tiếng động chính xác đến mức nào: B. Chỉ xác định vùng nghi ngờ tương đối rộng, đến điều tra bằng tầm nhìn và thính giác”.

**Quy tắc gameplay:** Khi Zimbo nghe một nguồn tiếng động hợp lệ trong **phạm vi thu hút riêng của loại âm thanh** (Q430), AI **chỉ xác định được một khu vực nghi ngờ tương đối rộng quanh nguồn phát tiếng**, không được biết tọa độ chính xác của nguồn âm hoặc Player chỉ từ tín hiệu nghe được. Zimbo có thể tìm đường đến vùng nghi ngờ và **điều tra bằng cả tầm nhìn và thính giác** đã chốt ở Q419. Trong quá trình điều tra, nếu thực sự phát hiện Player bằng cảm biến hợp lệ thì bắt đầu truy đuổi/tấn công theo AI đã chốt; nếu không tìm ra mục tiêu thì xử lý theo cơ chế điều tra/tìm kiếm/bỏ cuộc phù hợp với Q418. Không cập nhật vị trí Player chính xác liên tục nếu chưa có dữ liệu mới; không đồng nhất nơi nghe tiếng với vị trí Player hiện tại.

**[LIÊN KẾT ĐÃ CHỐT]** Q431: tường/nhà không làm giảm hoặc chặn phạm vi **nghe** tiếng động nhưng vẫn có thể cản đường đi hoặc tầm nhìn; không cho Zimbo đi xuyên Collider hoặc nhìn xuyên vật cản. Q427: Zimbo bị Player tấn công từ xa mà chưa phát hiện Player cũng chỉ biết một vùng nghi ngờ. Q432 mở rộng nguyên tắc không định vị chính xác **cho tín hiệu tiếng động**, không thay thế tình huống bị tấn công Q427 hoặc cơ chế đã nhìn thấy/mất dấu Q418.

**[CHƯA CHỐT]** Kích thước vùng nghi ngờ, cách chọn điểm kiểm tra và thời gian điều tra, loại âm nào có thể tạo tín hiệu, ưu tiên khi có nhiều âm hoặc đang truy đuổi Player. Chưa xác nhận thuật toán/ngẫu nhiên hay giá trị Inspector cụ thể; tham số cần Tooltip tiếng Việt khi triển khai.

**[TRẠNG THÁI]** Thiết kế Q432 đã chốt, chưa code/compile/test Unity; không sửa `main`, prefab hay asset.


### Q433 — Ưu tiên truy đuổi Player hơn tiếng động khác khi còn theo dấu (08/11/2026)

**[ĐÃ CHỐT — A]** Người dùng xác nhận nguyên văn: “GDD — Q433 — Khi đang truy đuổi Player, Zimbo có bị phân tâm bởi tiếng động khác không: A. Ưu tiên Player khi còn theo dấu, chỉ cân nhắc tiếng động khác khi mất dấu”.

**Quy tắc gameplay:** Khi Zimbo đã phát hiện và **vẫn còn theo dấu được Player**, AI **tiếp tục ưu tiên truy đuổi Player**; tiếng động từ nguồn khác không làm Zimbo tự động bỏ Player để chuyển hướng điều tra. Chỉ khi **mất dấu Player**, AI mới **cân nhắc** tiếng động khác như thông tin điều tra, phối hợp Q418 (ghi nhớ vị trí cuối cùng và tìm kiếm một thời gian, sau đó bỏ cuộc nếu thất bại), Q419 (tầm nhìn và thính giác), Q430 (bán kính theo từng loại nguồn âm), Q431 (vật cản không làm giảm/chặn tiếng) và Q432 (nghe âm chỉ xác định vùng nghi ngờ rộng). Không mặc định mất dấu là lập tức quên vị trí cuối hay chắc chắn chuyển sang tiếng động mới nhất.

**[RANH GIỚI]** Q433 chỉ chốt **thứ tự ưu tiên mục tiêu đang theo dấu so với các tiếng động khác**; không thay đổi việc Zimbo vẫn có thính giác, không hủy hệ tìm kiếm sau khi mất dấu, và không tự tạo quy tắc về tiếng động của Player đang bị đuổi hoặc thông báo cảnh báo Q420. Nếu mất dấu Player nhưng có nhiều tín hiệu đồng thời, cách xếp ưu tiên và chọn khu vực điều tra chưa được quyết định.

**[CHƯA CHỐT]** Điều kiện cụ thể để xác định còn theo dấu/mất dấu trong code, thứ tự ưu tiên giữa vùng tìm kiếm cuối và tiếng mới khi đã mất dấu, xử lý nhiều âm đồng thời, thời lượng và bán kính cân chỉnh. Không tự gán thông số hay thuật toán.

**[TRẠNG THÁI]** Q433 đã chốt thiết kế, chưa code/compile/test Unity; không sửa `main`, prefab hoặc asset.


### Q434 — Tầm nhìn Zimbo dùng hình nón phía trước, góc nhìn và khoảng cách phát hiện chỉnh Inspector (08/11/2026)

**[ĐÃ CHỐT — A]** Người dùng xác nhận nguyên văn: “GDD — Q434 — Phạm vi tầm nhìn của Zimbo được xác định như thế nào: A. Hình nón phía trước, góc nhìn và khoảng cách phát hiện chỉnh được trong Inspector”.

**Quy tắc gameplay:** Zimbo chỉ **phát hiện Player bằng tầm nhìn** khi mục tiêu ở trong **hình nón quan sát phía trước**, thỏa mãn cả **góc nhìn** và **khoảng cách phát hiện** hợp lệ, đồng thời không bị vật cản che khuất tầm nhìn theo hệ quan sát đã chốt Q419/Q431. **Góc mở hình nón và khoảng cách nhìn là hai thông số độc lập**, phải cho chỉnh trong Unity Inspector với Tooltip tiếng Việt. Không tự thêm phạm vi quan sát 360° toàn thân, khoảng phát hiện gần 360°, hoặc tầm nhìn xuyên vật cản. Việc nghe tiếng động vẫn hoạt động độc lập theo Q419, Q430–Q432; nghe được không đồng nghĩa nhìn thấy Player. Nếu Player ra khỏi vùng quan sát và không còn theo dấu bằng cảm biến hợp lệ, áp dụng quy tắc mất dấu/tìm kiếm Q418 và ưu tiên Q433 phù hợp.

**[CHƯA CHỐT]** Góc nhìn mặc định, khoảng cách nhìn, kiểm tra điểm trên Player khi bị che một phần, độ cao/điểm xuất phát tia nhìn, tốc độ cập nhật và các tham số cân bằng. Không tự áp trị số. Q434 xác nhận hình dạng và Inspector, không xác nhận Zimbo có hay không cơ chế quay đầu tự động để tìm mục tiêu.

**[TRẠNG THÁI]** Đã chốt thiết kế Q434; chưa code/compile/test Unity; không chỉnh `main`, prefab hoặc asset.


### Q435 — Cảnh báo Zimbo chỉ lan trực tiếp từ cá thể tự phát hiện Player, không truyền tiếp (08/11/2026)

**[ĐÃ CHỐT — A]** Người dùng xác nhận nguyên văn: “GDD — Q435 — Cảnh báo phát hiện Player có được truyền tiếp giữa nhiều Zimbo không: A. Chỉ Zimbo trực tiếp phát hiện Player truyền cảnh báo đến các Zimbo gần nó, không truyền tiếp”.

**Quy tắc gameplay:** Khi một Zimbo **tự phát hiện Player theo cơ chế nhận biết hợp lệ** (Q419), cá thể đó có thể gửi trạng thái cảnh báo đến những Zimbo **ở gần trong phạm vi chia sẻ cảnh báo** đã chốt Q420. Những Zimbo nhận cảnh báo có thể điều tra hoặc truy đuổi theo trạng thái thông tin nhận được, nhưng **không được truyền tiếp cảnh báo ấy cho một vòng Zimbo khác chỉ vì vừa được cảnh báo**. Nhờ đó cảnh báo **không tạo chuỗi truyền nhiều tầng** vượt quá phạm vi của cá thể trực tiếp phát hiện. Nếu một cá thể nhận cảnh báo sau đó **tự phát hiện Player**, quyền cảnh báo mới của nó được xét theo chính điều kiện phát hiện trực tiếp, không phải việc lan truyền tiếp từ cảnh báo cũ. Không tự cấp tọa độ Player chính xác hoặc khả năng cảm nhận xuyên tường thông qua mạng cảnh báo.

**[RANH GIỚI]** Q435 chỉ xác định quy tắc **không relay cảnh báo**, không thay đổi Q420 (Zimbo gần nhau nhận trạng thái cảnh báo để cùng điều tra/truy đuổi), Q421 (tránh chen chúc, không lập chiến thuật phức tạp), Q432 (tiếng động chỉ cho vùng nghi ngờ) hay Q434 (tầm nhìn hình nón). Không suy diễn cảnh báo của một cá thể lan tới toàn World.

**[CHƯA CHỐT]** Phạm vi mặc định và thời gian hiệu lực của cảnh báo, dữ liệu cụ thể được gửi cho Zimbo gần đó (trạng thái, vùng nghi ngờ, tọa độ quan sát cuối...), độ trễ, xử lý nhiều cảnh báo đồng thời và cập nhật khi mục tiêu di chuyển. Các thông số được cấu hình khi cần theo quy tắc Inspector/Tooltip tiếng Việt.

**[TRẠNG THÁI]** Đã chốt thiết kế Q435; chưa code/compile/test Unity; không sửa `main`, prefab hay asset.


### Q436 — Zimbo nhận cảnh báo chỉ có vùng nghi ngờ rộng quanh Player, không biết vị trí chính xác (08/11/2026)

**[ĐÃ CHỐT — A]** Người dùng xác nhận nguyên văn: “GDD — Q436 — Zimbo nhận cảnh báo từ đồng loại biết vị trí Player chính xác đến mức nào: A. Nhận vùng nghi ngờ rộng quanh Player để điều tra, không biết vị trí chính xác”.

**Quy tắc gameplay:** Theo Q420, khi Zimbo trực tiếp phát hiện Player và gửi cảnh báo cho các cá thể ở gần, **Zimbo nhận cảnh báo chỉ nhận một khu vực nghi ngờ tương đối rộng quanh vị trí Player đã được báo**. Cá thể nhận cảnh báo **không được biết tọa độ Player chính xác, không tự khóa mục tiêu vào Player và không được tự cập nhật liên tục vị trí Player** khi chưa có dữ liệu nhận biết hợp lệ của chính nó. AI có thể tìm đường đến vùng nghi ngờ, điều tra bằng tầm nhìn và thính giác (Q419), và chỉ chuyển sang truy đuổi/tấn công khi điều kiện phát hiện hoặc thông tin hợp lệ theo hệ AI đã chốt cho phép. Nếu không tìm được, trở về luồng tìm kiếm/bỏ cuộc theo Q418. Nơi Player thực sự đang đứng có thể khác vùng nghi ngờ nếu đã di chuyển sau lúc phát cảnh báo.

**[LIÊN HỆ CÁC QUYẾT ĐỊNH]** Q435: chỉ cá thể **tự phát hiện** Player có quyền phát cảnh báo đến Zimbo gần đó, cá thể **chỉ nhận tin không truyền tiếp**. Q432: tiếng động cũng chỉ tạo vùng nghi ngờ rộng; Q427: bị Player tấn công từ xa khi chưa phát hiện cũng chỉ biết vùng nghi ngờ. Q434: tầm nhìn vẫn là hình nón phía trước, không bị cảnh báo biến thành nhìn xuyên tường. Cơ chế nhận cảnh báo khác với việc cá thể nhận trực tiếp nhìn thấy Player.

**[CHƯA CHỐT]** Bán kính của vùng nghi ngờ được truyền, cách chọn điểm điều tra, thời lượng và độ trễ cảnh báo, cách xử lý khi người phát cảnh báo liên tục nhìn thấy Player, nhiều cảnh báo đồng thời. Không tự chốt các giá trị, thuật toán hoặc chức năng cập nhật định vị.

**[TRẠNG THÁI]** Đã chốt thiết kế Q436, chưa code/compile/test Unity; không thay `main`, prefab hoặc asset.


### Q437 — Zimbo phát tiếng kêu cảnh báo khi phát hiện Player (08/11/2026)

**[ĐÃ CHỐT — A + GHI CHÚ QUAN TRỌNG]** Người dùng xác nhận nguyên văn: “GDD — Q437 — Khi phát hiện Player, Zimbo có phát ra tiếng kêu cảnh báo không: A. Có, Zimbo phát tiếng kêu cảnh báo Player có thể nghe, cơ chế cảnh báo AI vẫn theo Q420 và Q435”. Ghi chú nguyên văn: “sao hỏi hoài z tôi cần làm unity hỏi ý chính đầy đủ đi”.

**Quy tắc gameplay:** Khi **tự phát hiện Player**, Zimbo phát **âm thanh cảnh báo nghe được đối với Player**. Đây là phản hồi âm thanh trong gameplay; không tự thay cơ chế AI cảnh báo đã chốt: Q420 truyền trạng thái cho Zimbo ở gần, Q435 chỉ cá thể trực tiếp phát hiện Player gửi cảnh báo và không cho cá thể nhận tin truyền tiếp, Q436 người nhận chỉ biết vùng nghi ngờ rộng, không có vị trí Player chính xác. Không đồng nhất tiếng kêu âm thanh với việc tạo chuỗi cảnh báo AI vô hạn. Chưa tự xác nhận asset âm thanh, âm lượng, biến thể tiếng kêu, tần suất phát lặp hay bán kính nghe của Player.

**[CHỈ ĐẠO QUY TRÌNH MỚI NHẤT — ƯU TIÊN UNITY]** Người dùng yêu cầu **không kéo dài chuỗi hỏi GDD vi mô**. Sau Q437, **tạm dừng cấp câu hỏi GDD mới** trừ khi thực sự có khoảng trống thiết kế *cấp hệ thống* gây trở ngại cho việc triển khai; không tự đặt Q438 chỉ để giữ nhịp hỏi. Chuyển trọng tâm sang **triển khai và kiểm thử Unity**, sử dụng những lựa chọn đã chốt, để thông số thời gian/góc/bán kính/xác suất có thể cân chỉnh trong Inspector khi phù hợp. Nếu cần quyết định lớn, gom câu hỏi trọng tâm và tránh trùng lặp; không ép người dùng hoàn thành mọi chi tiết GDD rồi mới được lập trình.

**[ĐỐI CHIẾU CODE MAIN 08/11/2026, CHƯA TEST UNITY]** Unity `6000.0.70f1`; trên `main` hiện có `Assets/_Project/Scripts/Enemies/ZimboEnemyMovement.cs` dùng `NavMeshAgent` + `CharacterController` đi tới Player theo `detectionRange` khoảng cách; chưa có triển khai đầy đủ thị giác hình nón, thính giác theo nguồn, trạng thái lang thang/tìm kiếm/cảnh báo. `ZimboEnemyVisual.cs`, `ZimboEnemyHealth.cs`, prefab `PF_ZimboSmall.prefab` đã hiện diện. **Mã Unity local có thể mới hơn main**, phải đối chiếu khi bàn giao code, không tự ghi đè chức năng đang chạy. Bước phát triển đề xuất: hoàn thiện bộ nhận biết/AI trạng thái Zimbo, sau đó Zimbo Attack + Player HP, chết/hồi sinh, Spawner và World/Chunk theo GDD. Chỉ mới đọc file, **chưa compile, chưa chạy test** và không thay `main`.

**[TRẠNG THÁI]** Q437 đã chốt về thiết kế. Sổ câu hỏi ghi Q437; **mã Q438 được giữ cho câu hỏi lớn mới khi thực sự cần**, không đặt ngay sau Q437. Không sửa source, scene hoặc prefab.


## BỔ SUNG KIỂM THỬ UNITY M03/3 — Q421/Q423 VÀ VA CHẠM PLAYER (15/11/2026)

**[XÁC NHẬN UNITY TỪ NGƯỜI DÙNG — KHÔNG PHẢI MÃ MỚI]** Người dùng kiểm thử và báo nguyên văn: “Tránh chen chúc: Ổn, Zimbo tránh nhau được”, “Tìm đường vòng: Đi vòng hợp lệ”. Người dùng làm rõ Zimbo đã có Collider nên không bị chồng lên nhau, **Collider Zimbo còn chặn được đường di chuyển của Player và người dùng muốn giữ đặc tính này**. Đây là yêu cầu giữ tương tác va chạm vật lý, không loại bỏ collision để làm đường đi thông thoáng. Hệ AI hiện tại NavMeshAgent tính đường, CharacterController thực hiện di chuyển đã đạt nghiệm thu chức năng M03/3 trong tình huống được thử. Không tự gán tính năng bao vây chiến thuật hoặc năng lực tránh chen chúc quy mô lớn chưa được test.

**[QUYẾT ĐỊNH KỸ THUẬT — KHÔNG CẦN CODE THÊM]** Người dùng xác nhận “tôi nghĩ sẽ không cần code thêm bên trên”, tức **không yêu cầu sử dụng script `ZimboEnemyCrowdSteering.cs`** được AI đề xuất/gửi trong chat trước. Script đó không được coi là đã cài đặt/kiểm thử/thành phần bắt buộc của dự án; tiếp tục dùng collision + NavMesh sẵn có. Nếu đã thử gắn bản đề xuất và không muốn dùng, tháo component đó trước khi commit. Không tạo/commit script bổ sung chỉ để trùng cơ chế collider.

**[PHẠM VI VÀ PHỤ THUỘC]** Nghiệm thu Q421 về tránh chồng lấn và Q423 về đường vòng. Q423 vẫn còn nhánh **phá vật cản phá được khi hết đường**, chỉ triển khai sau khi M08 có hệ thống HP/sát thương công trình/vật cản; không đánh dấu nhánh phá vật cản đã test. Sau M03/3 chuyển sang M04 — Zimbo Attack/Combat. Không đổi các quyết định Q421/Q423 về thiết kế AI và không phát sinh Q438 mới.


## BỔ SUNG HÀNH VI AI — BÁM ĐÀN KHI MẤT TẦM NHÌN VÀ CHỐNG LẶP ICON (15/11/2026)

**[YÊU CẦU GAMEPLAY MỚI TỪ NGƯỜI DÙNG]** Khi một Zimbo vừa hiển thị dấu '?' hoặc '!' rồi nhanh chóng chuyển trạng thái phát hiện/mất dấu/phát hiện lại, **không được liên tục phát lại icon**. Phải có thời gian chống tái kích hoạt chỉnh trong Unity Inspector cho mỗi biểu tượng. Cần tránh hiện dấu '?' quá nhanh ngay sau dấu '!' nếu Player chỉ khuất tầm nhìn trong khoảng ngắn. Chỉ ảnh hưởng visual thông báo, **không được làm chậm hoặc ngăn tầm nhìn, AI truy đuổi, cảnh báo, tương tác Collider hay damage**.

**[YÊU CẦU AI BẦY ĐÀN]** Khi nhiều Zimbo đã nhận tín hiệu/nhìn thấy Player và cùng đuổi theo, một cá thể bị mất tầm nhìn riêng (kể cả do bị đồng loại che) **không được lập tức đi đường tìm kiếm vô lý trong lúc đồng loại gần nó còn trực tiếp thấy Player và đang đuổi**. Cá thể được phép dựa trên **vị trí/hành vi của đồng loại trực tiếp quan sát thấy Player** để tiếp tục di chuyển theo đàn; cần giới hạn phạm vi, thời gian nhớ và thời gian chờ khi mất liên kết có thể chỉnh Inspector. Khi cả đàn mất dấu hoặc Leader không còn hợp lệ quá thời gian chờ, AI quay về điều tra/tìm kiếm theo thiết kế hiện có. Va chạm vật lý vẫn phải giữ: Collider Zimbo ngăn chồng lấn, và Zimbo có thể chặn lối Player (người dùng muốn giữ).

**[RÀNG BUỘC GDD Q435/Q436 GIỮ NGUYÊN]** Chỉ cá thể **trực tiếp** phát hiện Player mới phát cảnh báo, **không truyền tiếp**. Cá thể chỉ nhận tin vẫn không biết tọa độ chính xác của Player; khi bám đàn dùng Transform đồng loại đang trực tiếp phát hiện/đang dẫn, **không đọc tọa độ Player từ Leader để đặt làm đích**. Một Zimbo chỉ bám đàn không được đặt CanSeePlayer=true hoặc hiện dấu '!' như tự nhìn thấy Player. Có thể tùy chọn bỏ qua Collider đồng loại **trong kiểm tra Raycast nhìn** để tránh che khuất không cần thiết, nhưng **không được tắt va chạm vật lý của Collider**.

**[TRẠNG THÁI]** Đã gửi đề xuất code đầy đủ trong chat cho `ZimboAwarenessIndicator.cs` và `ZimboEnemyMovement.cs`, chưa có xác nhận đã áp dụng, biên dịch hay kiểm thử Unity, **không sửa gameplay trên nhánh main**. Không coi đây là thay đổi đã nghiệm thu cho M03/2.


## PLAYER NHẬN DAMAGE — KNOCKBACK MƯỢT VÀ NHÁY TRẮNG SPRITE (15/11/2026)

**[YÊU CẦU MỚI]** Chủ dự án chấp nhận sửa lỗi Sprite Enemy Attack nhấp nháy do Idle/Walk ghi đè, cho phép tạo commit gameplay cho lỗi đó. Tiếp theo muốn **Player mỗi khi thực sự nhận sát thương (HP giảm) có Knockback và hiệu ứng nháy trắng**. Vùng va chạm vật lý Player phải giữ; không đổi behavior Weapon Recoil, Health HUD (đã có flash riêng) hay Death. Knockback phải giảm tốc về 0 mượt, có giá trị Inspector điều chỉnh khoảng cách, thời gian, đường cong/độ mạnh giảm tốc; flash có số lần nháy, thời gian và độ đậm chỉnh Inspector, ưu tiên trắng thực trên Sprite thay vì tint trắng vốn không làm mất màu texture. Không tự coi việc hồi HP hoặc thay MaxHP là nhận damage. Đòn fatal phải ưu tiên death. Hướng bật lùi khi trúng Zimbo dự kiến ra xa kẻ đang đánh; nếu nguồn khác không xác định được cần xử lý fallback rõ ràng, không suy diễn có data nguồn damage trong Health hiện tại.

**[QUY TẮC GIỮ NGUYÊN]** Sprite Animation vẫn chỉ lưu trong Visual Data; shader/overlay phản hồi màu khi bị đánh không tạo thêm mảng animation riêng. Tách animation Enemy Attack đã nghiệm thu khỏi hệ thống phản ứng damage của Player, không tự gộp commit cũ nếu user đã cho phép commit trước.

**[CẦN TEST THỰC TẾ]** Có thể cần tinh chỉnh Inspector và hiệu ứng khi số lượng Zimbo đông; không coi code mới đã nghiệm thu.
