# ZIMBO.EXE — LỘ TRÌNH TRIỂN KHAI UNITY V1

> **Ngày lập:** 08/11/2026
> **Trạng thái:** Kế hoạch triển khai, KHÔNG phải danh sách chức năng đã hoàn thành.
> **Nguồn thiết kế:** `ZIMBO_GAME_DESIGN_DOCUMENT.md` trên `ai-context` (đến Q437; các quyết định mới nhất thay thế lịch sử cũ).
> **Nguồn kỹ thuật:** `ZIMBO_PROJECT_CONTEXT.md` trên `ai-context`, code/prefab/scene thật trên `main` và xác nhận mới nhất của người dùng.
> **Quy tắc:** `AI_PROJECT_WORKING_RULES.md`. Tài liệu chỉ thuộc `ai-context`; không merge vào `main`.
> **Lưu ý:** Các mốc trong văn bản này là **đề xuất thứ tự triển khai** dựa trên GDD; chúng không tự sửa GDD, không khẳng định đã code/test.

## ƯU TIÊN GAME CORE ĐÃ YÊU CẦU — 21/11/2026

> **Nguồn:** Yêu cầu trực tiếp của người dùng ngày 21/11/2026 trong cuộc trò chuyện Zimbo.exe. Đây là **thay đổi thứ tự thực hiện trước mắt**, không xóa các mốc M00–M30, không tự sửa các quyết định gameplay đã chốt trong GDD. Vì chưa có metadata xác thực vai trò owner/member ở phiên này, nếu cần công bố đây là thay đổi roadmap **toàn dự án** thì đánh dấu **CHỜ CHỦ DỰ ÁN DUYỆT**; có thể áp dụng thứ tự này cho phiên làm việc hiện tại theo chỉ đạo người dùng.
> **Trạng thái:** ĐÃ XÁC NHẬN YÊU CẦU VỀ PHẠM VI / CHƯA TRIỂN KHAI XONG. Không đánh dấu hoàn thành từ code đã gửi qua chat. Các bước vẫn phải nghiệm thu Unity trước khi người dùng commit gameplay.

**Mục tiêu ưu tiên:** Có một vòng chơi cốt lõi thật: tạo/tiếp tục World → khám phá Chunk → Zimbo spawn, đuổi, đánh và unload/reload an toàn → nhặt/nhận loot, mở hoặc phá box → quản lý Inventory → diệt Zimbo nhận loot/XP, lên Level và chọn nâng cấp → HUD, menu, âm thanh → nhiều Player cùng chơi nhất quán. Sau đó quay lại các hệ V1 chưa triển khai.

**Thứ tự ưu tiên công việc trước mắt (CORE-01 đến CORE-10):**

1. **CORE-01 — Zimbo unload không rơi:** giải quyết ngay lỗi hiện tại khi Chunk mất Collider nhưng Zimbo vẫn chịu Physics. Lưu cá thể, HP/vị trí/trạng thái; mô phỏng AI giản lược theo World Time khi unload (không gây damage hoặc phá công trình); load lại không rơi, không mất, không nhân đôi; Zimbo đuổi Player qua ranh giới Chunk phải đúng. Liên hệ M07/M09 và Q424–Q425.
2. **CORE-02 — Nền tảng Multiplayer:** chuẩn bị kiến trúc thẩm quyền World/Enemy/Item/Save, quản lý đối tượng theo ID ổn định, ownership và mô hình đồng bộ; không tự chốt thư viện mạng, phạm vi người chơi hay kiểu kết nối khi chưa được quyết định. Đây là bước nền sớm, **chưa được coi là Multiplayer hoàn chỉnh**.
3. **CORE-03 — Zimbo Spawner:** spawn ba loại Zimbo theo ngày World, xác suất riêng và giới hạn Inspector, kiểm tra vị trí hợp lệ/đường đi, tích hợp unload và Save; không spawn trùng. Liên hệ M09.
4. **CORE-04 — Item Database, Inventory và Hotbar:** item ID/data thật; stack, chia/gộp/kéo thả/sắp xếp, hotbar 4 ô, sử dụng/trang bị và Save; phù hợp quy tắc GDD. Liên hệ M10.
5. **CORE-05 — Item rải trong World và Box có loot:** vật phẩm rải theo World/Chunk, nhặt/thả đúng phạm vi; container/box có Inventory loot, cho **ấn tương tác mở hoặc phá hủy để lấy đồ**; trạng thái đã mở/phá/đã lấy được lưu qua unload và Save/Load, không tạo loot vô hạn hoặc nhân đôi. Liên hệ M07/M08/M11.
6. **CORE-06 — Zimbo Drops, XP, Level và thẻ nâng cấp:** Zimbo chết rơi vật phẩm và XP; XP thu hút về Player theo GDD, lên Level, giao diện chọn 1/3 nâng cấp, áp dụng hiệu ứng thật, lưu và đồng bộ. Phạm vi các thẻ phải gắn với hệ thống đã hoạt động, không dựng cơ chế giả. Liên hệ M11/M20/M21.
7. **CORE-07 — Gameplay UI:** HUD ngày/giờ World và đạn/nạp đạn, HP, XP/Level và Hotbar; UI Inventory, UI box/loot và giao diện chọn nâng cấp; văn bản bằng TextMeshPro theo quy tắc dự án. Liên hệ M24. UI tối thiểu cần dùng được của từng hệ phải được làm cùng hệ đó, **không trì hoãn tất cả UI đến đây**.
8. **CORE-08 — Menu, tạo và mở World:** Main Menu, New World, tiếp tục/mở World đã lưu, chọn World, lưu/tải, Pause/Exit phù hợp bản Build, dự phòng luồng Multiplayer. Liên hệ M01/M26.
9. **CORE-09 — Âm thanh:** súng, Bat, Zimbo/tiếng báo, chân bước, mở/phá box, nhặt đồ, tăng Level, UI và môi trường; cơ chế điều chỉnh âm lượng phù hợp. Liên hệ M25. Âm báo quan trọng của từng hệ có thể bổ sung khi triển khai hệ đó.
10. **CORE-10 — Multiplayer gameplay hoàn chỉnh + QA Game Core:** hai hoặc nhiều người cùng World, đồng bộ chiến đấu, AI/spawn/unload, item/box, Inventory, XP/nâng cấp, thời gian, quản lý World; kiểm tra join/leave, mất kết nối, Save/Load, không tạo trùng vật phẩm/quái; không tự khẳng định multiplayer có trên main trước khi code và test.

**Tạm hoãn, không hủy khỏi GDD/V1:** hệ đói/khát, tiền/hồi sinh nâng cao, thu thập tài nguyên/tái sinh, Crafting thường/trạm, xây dựng/HouseCell, Blood Moon gameplay, nội dung bổ sung/cân bằng và tối ưu phát hành toàn diện. Không xóa dữ liệu/thiết kế cũ.

**Tình trạng kỹ thuật tại thời điểm nhận yêu cầu:** `main` commit `92fc1b2a55a749cf5e0fc72c359d844a40470e86` đã có Chunk streaming, prefab adjacency và inspector matrix; `ZimboWorldChunkManager.cs` đã có Save bố cục nhưng **M07 chưa hoàn tất Object ID/State**, Zimbo có thể rơi khi Chunk unload; spawner/inventory/loot box/XP/menus/multiplayer chưa được xác nhận có code hoàn chỉnh. Các file Object Persistence từng gửi trong chat **chưa được xác nhận chạy và chưa thấy trên main**, không đánh dấu đã hoàn thành.

**Quy tắc tiếp tục:** Khi người dùng nói “tiếp”, bắt đầu từ CORE-01 (vấn đề Zimbo rơi khi Chunk unload), đối chiếu mã Unity/Save/Enemy trên `main` và thay đổi mới hơn tại local; gửi **nguyên file C# trực tiếp trong chat** và thao tác Unity/test, không gửi link thay code; không commit gameplay hộ user; chỉ chuyển bước sau nghiệm thu và commit của user.

---

## I. Mục tiêu và nguyên tắc khóa mốc

**Mục tiêu:** xây Game V1 hoàn chỉnh, không làm demo thay thế, không làm một phần rồi bỏ, không yêu cầu một tính năng phải chờ tính năng chưa tồn tại. Sau khi mở một mốc, phải hoàn tất phạm vi của mốc đó, bao gồm tích hợp với hệ thống đã có, dữ liệu thực, inspector, UI cần thiết, Save/Load liên quan, trường hợp biên và test Unity, rồi mới chuyển bước.

1. **Một mốc có đầu ra nghiệm thu độc lập.** Nếu một chức năng cần nền tảng khác, nền tảng phải được làm trước hoặc chức năng được gom vào cùng mốc với toàn bộ phụ thuộc của nó; không tạo mock/stub rồi gọi là hoàn thành.
2. **Code thật có thể mở rộng.** Mốc hạ tầng phải có tác dụng hoạt động ngay với các hệ thống hiện hữu, dùng ID/contract ổn định, vòng đời rõ ràng; các phần chưa sử dụng được không được coi là đã tích hợp.
3. **Không tạo lại thứ đã có.** Trước khi sửa phải xem code hiện hành, prefab, asset, ScriptableObject và Editor tool; bảo vệ code local mới hơn GitHub.
4. **Một mốc chỉ xong khi được test.** Không suy từ "đã gửi code", "có trên main", hoặc "không có lỗi đỏ" ra hoàn thành toàn bộ hệ thống.
5. **Không bỏ sót UI, Save và các trường hợp biên.** Mỗi mốc tự hoàn thiện phần giao diện cần để sử dụng tính năng thật; giai đoạn UI cuối chỉ thống nhất/cải thiện trải nghiệm.
6. **Mỗi mốc một checkpoint gameplay** do người dùng tự commit/push sau khi xác nhận, không tự ghi code vào `main`.
7. **Không hỏi GDD vi mô theo chuỗi.** Chỉ hỏi lại một quyết định cấp hệ thống nếu thiếu làm code sai; các thông số cân bằng được chỉnh bằng Inspector theo GDD §77.
8. **GDD là quyền quyết định gameplay.** Nếu có xung đột, rà soát quyết định mới nhất và sửa roadmap trước khi viết code; không lén đổi cơ chế.

## II. Trạng thái đầu vào và việc chưa thực hiện

- **[ĐÃ CÓ TRÊN MAIN / ĐÃ ĐƯỢC NGƯỜI DÙNG XÁC NHẬN HOẠT ĐỘNG PHẦN CỐT LÕI]:** Player movement/aim, vũ khí AK/Pistol/Shotgun/Bat, Projectile/Impact/Grass, Zimbo movement và một phần HP/death, Bat Wave; người dùng ngày 08/11/2026 báo Unity không có lỗi Console và các thao tác chiến đấu kể trên hoạt động bình thường. Không hỏi lại hàng loạt test đã trả lời.
- **[CHƯA CÓ BẰNG CHỨNG HOÀN THÀNH V1]:** nhận biết AI theo Q418–Q437, tấn công đầy đủ của cả ba Zimbo, Player HP/death/hồi sinh, World/Chunk, spawning, Inventory, pickup, loot, XP/nâng cấp, tiền, crafting, HouseCell, World Save toàn diện, UI, audio và PC build.
- **[ĐÃ GỬI CODE TRONG CHAT — CHƯA TEST/CHƯA COMMIT GAMEPLAY]:** `ZimboWorldSaveSystem.cs` và `ZimboWorldTime.cs`. Đây là bản code được gửi để triển khai mốc M01, **không khẳng định hoàn thiện**; chưa có bằng chứng người dùng copy vào Unity hoặc compile. Đặc biệt phải kiểm tra Save nhiều World/slot, an toàn ghi file, vòng đời đối tượng, trạng thái pause và xử lý sự kiện vượt mốc thời gian trước khi nghiệm thu.
- **GitHub `main` được đối chiếu 08/11/2026:** `d7a6cc427a86f0af32f64de695d58f95f1719730` (`Complete Bat Wave Attack and Grass Interaction`). GitHub có thể chưa phản ánh thay đổi local.

## III. Thứ tự mốc thực thi TUYẾN TÍNH

Các mã M00–M30 là lộ trình đầy đủ của V1, giữ nguyên phạm vi và phụ thuộc gốc. **Thứ tự thực thi trước mắt** được ghi riêng tại mục “ƯU TIÊN GAME CORE ĐÃ YÊU CẦU — 21/11/2026” phía trên; trạng thái duyệt toàn dự án được ghi rõ tại đó. Không bỏ qua phụ thuộc thực; không đánh dấu mốc hoàn thành khi mới có code nháp.

### A — NỀN MÓNG VÀ CHIẾN ĐẤU (M00–M06)

**M00 — Tiếp nhận nền tảng cũ.** Dùng các chức năng chiến đấu đã được người dùng xác nhận hoạt động làm baseline; đọc và đối chiếu commit/prefab/serialized Scene có liên quan, ghi các giới hạn chưa xác minh. **Đầu ra:** baseline kỹ thuật; không yêu cầu người dùng làm lại tất cả thao tác test. **Trạng thái:** baseline được xác nhận ở mức chức năng quan sát; chưa chứng minh QA toàn bộ.

**M01 — World identity + Save kernel + World Time.** Triển khai World ID, Seed, World Save có phương án khôi phục lỗi/backup, API đăng ký trạng thái và vòng đời khi đổi Scene/Chunk; đồng hồ World bắt đầu 06:00 ngày 01/01/2050, lịch Gregory/năm nhuận, 15 phút thực/ngày, ngày 05:00–19:00, đêm 19:00–05:00; lịch một đêm Blood Moon 14/15/16 mỗi tháng lưu ổn định. Hệ này **chưa tự tạo spawn hoặc buff Blood Moon**. **Nghiệm thu:** tạo World/lưu/tải/khôi phục, đổi ngày/tháng/năm nhuận, ngừng/chạy thời gian đúng trạng thái Pause đã chốt, sự kiện ngày/đêm và lưu trữ không mất dữ liệu. **Trạng thái 08/11/2026:** Người dùng xác nhận bản WorldSystems và SaveSystem sửa lỗi hoạt động trong Unity. GitHub `main` đã có commit `32714a5` (checkpoint ban đầu) và commit `4961b17` (`Complete M01 - World Save and World Time`, cập nhật SaveSystem). Trạng thái **đã xác nhận hoạt động**, không tự khẳng định kiểm thử tự động, kiểm thử lỗi file/backup hoặc chạy bản PC khi chưa có bằng chứng.

**M02 — Player HP và hợp đồng sát thương/hồi phục.** HP/MaxHP, nhận damage, chặn damage lặp, trạng thái chết, phản hồi Player, API hồi phục/hiệu ứng, kết nối Enemy/World damage mà không phá Bullet/Bat. **Nghiệm thu:** giảm/tăng HP đúng nguồn và biên, không nhận damage sau chết, tích hợp cơ chế gameplay thật; độc lập với giá tiền hồi sinh. Hệ hồi sinh kinh tế thực hiện tại M13.

**M03 — Zimbo nhận biết, tìm kiếm và cảnh báo (Q418–Q437).** Tiếp tục dùng NavMeshAgent tìm đường + CharacterController di chuyển; trạng thái phát hiện bằng hình nón có vật cản, tiếng động/vùng nghi ngờ rộng, điều tra, mất dấu/bỏ cuộc, mục tiêu ưu tiên, cảnh báo đàn **không truyền tiếp**, kêu cảnh báo Player nghe được, phản ứng khi bị bắn mà chưa phát hiện. **Nghiệm thu:** các luồng AI được test trên prefab thực, nhiều Zimbo cùng tồn tại, không biết chính xác vị trí Player nhờ cảnh báo gián tiếp.

**Phân rã tiến độ M03 (15/11/2026):**
- **M03/1 — [NGƯỜI DÙNG XÁC NHẬN HOÀN THÀNH TẠI LOCAL]:** hình nón tầm nhìn, truy đuổi, mất dấu, tìm kiếm và lang thang. Chưa có bằng chứng phần code này đã được đưa lên `main`; không suy ra trạng thái commit từ xác nhận chạy ở local.
- **M03/2 — [ĐÃ ĐƯỢC NGƯỜI DÙNG XÁC NHẬN HOẠT ĐỘNG VÀ PUSH MAIN, COMMIT 8000fda]:** thính giác theo bán kính riêng từng nguồn, không bị vật cản chặn, điều tra vùng nghi ngờ, ưu tiên Player trong suốt thời gian còn truy dấu theo Q433 (bỏ qua tiếng nguồn khác trong Chasing/Searching hoặc điều tra Player), phản ứng Q427, cảnh báo trực tiếp không relay và tiếng kêu Q437. Chỉ gồm ba file: thay `ZimboEnemyMovement.cs`, tạo static `ZimboWorldNoiseSignals.cs`, tạo `ZimboPlayerNoiseEmitter.cs` gắn trên Player root. Không dùng gói ZIP bàn giao cũ đã bị thu hồi.
- **M03/3 — [CHƯA TRIỂN KHAI]:** kiểm chứng Q421 trên nhiều Zimbo cùng truy đuổi: vừa tránh chen chúc/chồng lấn, vừa phân tán tiếp cận Player từ nhiều hướng theo điều kiện thực tế, không tạo chiến thuật bao vây chủ động. Trước hết test local avoidance sẵn có của NavMeshAgent; chỉ thêm steering/separation tối thiểu nếu test chứng minh chưa đạt. Triển khai Q423 theo đúng thứ tự: tìm đường vòng trước; chỉ khi không có đường hợp lệ mới tác động vật cản thực sự phá hủy được, tích hợp hệ HP/phá công trình của M08.
- Q424–Q425 về mô phỏng khi Chunk Unload thuộc tích hợp M09; Q426 không yêu cầu khác biệt AI ngày/đêm; Q428–Q429 về tấn công và phá vật thể phải phối hợp các mốc M04–M08, không đánh dấu hoàn thành chỉ vì M03/2 có thính giác.



**M04 — Zombie_Small chiến đấu đầy đủ.** First/Second Attack từ asset; khóa hướng/đứng yên khi tấn công, thời điểm gây damage và kiểm tra range/hướng, choáng/Knockback ngắt đúng GDD, HP/death/loot hook thực. **Nghiệm thu:** kẻ địch hoạt động từ nhận biết → đánh Player thật → hết HP → death, không gây sát thương sai frame hoặc sau khi chết.

**M05 — Zombie_Big hoàn chỉnh.** Visual/animation, trạng thái AI kế thừa, cách đánh của Big dựa asset và GDD, damage, HP/Knockback/Death và hiệu suất. **Nghiệm thu:** Big hoạt động độc lập và cùng Small, không chỉ là thay Sprite/HP.

**M06 — Zombie_Axe hoàn chỉnh.** Ném rìu, trạng thái có/không rìu, vị trí rìu thật trong World, thu hồi theo quy tắc đã chốt, tấn công, hit logic, HP/death; không biến trạng thái No-Axe thành loại Zimbo thứ tư. **Nghiệm thu:** mọi chuyển trạng thái rìu và chiến đấu chính xác, có thể lưu/khôi phục khi World rời tầm.

- **M03/2 UI phản hồi trạng thái — [NGƯỜI DÙNG XÁC NHẬN HOẠT ĐỘNG 15/11/2026]:** Theo yêu cầu cập nhật, `ZimboAwarenessIndicator.cs` dùng **SpriteRenderer** trên child `FX_ZimboAwareness` do user tạo ở root `PF_ZimboSmall` (không dùng TMP); gán hai Sprite `?` và `!`, xoay icon face camera. `?` cho Investigating/(Searching tùy chọn); `!` khi Chasing trực tiếp nhìn thấy Player; Zimbo chỉ nhận alert hiện ?; ẩn khi lang thang/chết. Bản TMP trước đó **hết hiệu lực**. Script riêng, không sửa AI/Combat; nghiệm thu sau Play Mode.

### B — WORLD VÀ TỒN TẠI DỮ LIỆU (M07–M09)

**M07 — Infinite World + Chunk prefab nguyên khối.** World seed, lưới tọa độ, quy tắc kề Chunk chỉnh trực quan trong Editor, load/unload, NavMesh/collider, đối tượng có ID ổn định, thay đổi World lưu được; không procedural spawn từng decor. **Nghiệm thu:** đi xa/quay lại đúng Chunk và thay đổi đã xảy ra; không trùng vật thể, không đi xuyên vật cản, có kiểm thử tải nhiều lần.

**M08 — World object lifecycle + tương tác/đập phá.** Đối tượng có thể tương tác/khai thác/phá hủy theo phân loại, collider/hit của đạn và Bat, Player/Zimbo gây damage lên đối tượng hợp lệ, đồng bộ với Chunk Save; thông tin/tương tác đúng phạm vi. **Nghiệm thu:** object giữ trạng thái sau unload và Save/Load, combat tác động đúng vật, không phá decor không được phép.

**M09 — Zimbo spawner thường + mô phỏng khi Chunk unload.** Spawn hợp lệ trên World thật, tránh công trình và đè Player, giới hạn số lượng, ba biến thể theo ngày mở khóa xác suất Inspector; Zimbo unload vẫn mô phỏng chuyển động/AI giản lược theo World Time nhưng **không gây damage hay phá công trình**. **Nghiệm thu:** spawn/despawn/đổi ngày/đổi Chunk/lưu/tải đúng, không nhân đôi quái, không mất tiến trình mở loại. Blood Moon spawn bổ sung tại M23 sau khi nền spawn hoàn chỉnh.

### C — ITEM, KINH TẾ VÀ SINH TỒN (M10–M14)

**M10 — Item Database, Inventory và Hotbar 4 ô.** Item ID/data thực, stack/số ô, nâng cấp sức chứa; kéo thả/chia stack/gộp/sắp xếp theo GDD; vũ khí ở Hotbar, chuyển bằng số/con lăn, đổi item đang dùng, world vẫn chạy khi mở Inventory. **Nghiệm thu:** không duplication/loss, tương tác thật với vũ khí và chỉ số, toàn bộ thao tác inventory hoạt động, có lưu/tải.

**M11 — World Pickup, loot và thả đồ.** Pickup chủ động với phím tương tác trong bán kính Player, mỗi lần nhặt một vật gần nhất, thả một/cả Stack, Inventory đầy thì vật ở World; loot vật thể, rơi vật phẩm, expiry theo loại, Chunk unload/Save/Load. **Nghiệm thu:** các đường nhận/thả/nhặt và lưu trạng thái item chuẩn, không cần Inventory giả. XP tự hút được thực hiện tại M20 vì khác pickup thường.

**M12 — Tiền thật và ví tiền.** Zimbo rơi một vật tiền chứa tổng giá trị, Player nhặt chủ động; timeout mặc định 60 giây World kể cả Chunk unload, giá trị ví và giao dịch an toàn; các mức giá/chính sách từ GDD. **Nghiệm thu:** nhận/trừ tiền đúng, chống trừ hai lần, bảo toàn sau Save/Load; đã có API giao dịch thật cho hồi sinh ở M13 và reroll ở M21.

**M13 — Player chết, hồi sinh bằng tiền hoặc reset World.** Drop vật phẩm/vũ khí tại nơi chết, giữ level/XP/nâng cấp khi được hồi sinh, thời hạn 5 giây dùng tiền, spawn vị trí hợp lệ xa nơi chết, bảo toàn công trình/World; hết thời hạn tạo World mới seed mới, reset tiến trình, không tải lại World cũ. **Nghiệm thu:** kiểm thử cả hai nhánh có/không đủ tiền, hết hạn, nhiều lần chết, vị trí spawn, đồ ở nơi chết, xóa Save lượt cũ theo GDD. Không gọi M02 hoàn thành chức năng hồi sinh.

**M14 — Đói/khát, đồ ăn, nước và băng gạc.** Chỉ số sinh tồn tiêu hao theo World Time, giảm HP và tốc độ khi một chỉ số cạn, hiệu ứng tối màn hình; thức ăn/nước có thời gian sử dụng, quy tắc hủy/hoàn item/hotbar/di chuyển, hồi HP có trần khoảng 50% MaxHP; băng gạc hồi tức thì qua Inventory. **Nghiệm thu:** mọi tiêu hao/tác động thật được test với hành động Player và Save/Load.

### D — TÀI NGUYÊN, CRAFTING, XÂY DỰNG (M15–M19)

**M15 — Khai thác, mầm cây và tài nguyên tái sinh.** Cây khai thác cần trồng mầm, mầm có thể nhận từ loot/khai thác, cây tự lớn theo thời gian và chăm sóc tăng tốc; đá/kim loại tái sinh gần vị trí cũ ngẫu nhiên trong quy tắc hợp lệ, qua Chunk unload. **Nghiệm thu:** chuỗi tài nguyên thật khai thác → nhặt → trồng/tái sinh → khai thác lại, trạng thái giữ qua Save/Load.

**M16 — Crafting cơ bản và mở recipe.** Công thức cơ bản biết sẵn, chế tạo tức thì trong Inventory; recipe nâng cao được mở bởi chế tạo item liên hệ, recipe chưa mở ẩn, recipe đã học giữ riêng từng World; notification nhỏ. **Nghiệm thu:** recipe thực có sản phẩm/thay đổi Inventory đúng, không tiêu nguyên liệu khi thiếu/không hợp lệ, lưu đúng unlock.

**M17 — Crafting nâng cao bằng trạm hoàn chỉnh.** Trạm chỉ làm một công việc, nguyên liệu tự chuyển vào ô rồi khóa tới khi hoàn tất, cho rời trạm, tiến độ theo World Time kể cả Chunk unload, pause khi thoát solo; thành phẩm ở trạm phải lấy hết trước việc mới; hủy gần trạm hoàn nguyên liệu, phần tràn rơi đất; tháo/bị đánh phá xử lý nguyên liệu, thành phẩm, trạm theo Q139–Q174. **Nghiệm thu:** hoàn chỉnh mọi trạng thái trạm, tiến độ, icon/progress, tương tác, damage/repair, lưu và tải lại.

**M18 — Đặt, tháo dỡ và sửa công trình.** Placement XZ thật, kiểm tra vị trí/collider, phân loại ngoài/trong/cả hai, HP công trình và sửa bằng nguyên liệu recipe, tháo nhận lại object, cập nhật NavMesh và Chunk Save. **Nghiệm thu:** vật thể đặt được có chức năng thật và vòng đời đầy đủ; Zimbo/Player tương tác đúng; không tạo công trình chỉ trang trí để làm demo.

**M19 — HouseCell hoàn chỉnh.** Ghép lưới 4 cạnh, vách chung/mái/renderer, cửa chính và quy tắc dời cửa khi mở rộng/tháo, cửa phụ/cửa sổ, sân trong ngoài trời, vật thể IndoorOnly/Both, giới hạn tháo theo tính liên thông, che mái và trong suốt vật che camera theo GDD, repair/drop/Save/Load. **Nghiệm thu:** xây/tháo nhiều hình nhà, sân donut, đặt đồ, AI đi quanh và mất/khôi phục nhà không lỗi; mọi mode đã chốt dùng được.

### E — TIẾN TRÌNH, MÔI TRƯỜNG VÀ BLOOD MOON (M20–M23)

**M20 — XP và Level.** XP của từng Zimbo theo loại và ngày World, một vật XP rơi, hút từ từ trong bán kính Player nâng cấp được, lên nhiều level liên tiếp, XP dư, giới hạn level theo GDD. **Nghiệm thu:** đủ luồng nhận XP ở World/Chunk/Save/Load và trong nhiều lần tiêu diệt, không cộng hai lần.

**M21 — Hệ thống thẻ nâng cấp toàn diện.** 3 thẻ lựa chọn, độ hiếm/trọng số, loại thẻ, hiệu ứng thật lên các hệ đã triển khai, lưu mức nâng cấp, giới hạn 50 lần chọn và thẻ vô hạn theo Inspector, reroll miễn phí và mua thêm bằng tiền thật, lượt chờ chọn, thẻ hiếm pickup cộng lượt chọn; xử lý chết/thoát World. **Nghiệm thu:** không còn thẻ placeholder, mọi thẻ V1 được thiết lập có hiệu lực thực, lựa chọn/reroll/save/stack và thông báo đúng.

**M22 — Ánh sáng ngày/đêm và môi trường World.** Dùng đồng hồ M01 điều khiển môi trường thật, trạng thái ngày/đêm và các cơ chế thời tiết/môi trường **chỉ trong phạm vi GDD đã duyệt**; không tự tạo thời tiết chưa chốt. **Nghiệm thu:** đổi trạng thái mượt đúng 05:00/19:00, hoạt động cùng mái HouseCell và Save/Load, không gây lỗi ánh sáng/hiệu năng.

**M23 — Blood Moon đầy đủ.** Mỗi tháng World chính xác một đêm tại ngày 14,15 hoặc16 từ 19:00 đến 05:00; môi trường báo hiệu, notification nhỏ, spawn nền liên tục + các đợt tăng mạnh, buff HP/damage/speed cho toàn bộ Zimbo sống, giữ %HP khi tăng/giảm MaxHP, sáng hết buff nhưng Zimbo vẫn ở lại. **Nghiệm thu:** qua nhiều tháng không lặp/mất sự kiện, Save/Load giữa đêm, Chunk unload, chuyển chỉ số và ngừng spawn chính xác.

### F — HOÀN THIỆN V1 VÀ PHÁT HÀNH PC (M24–M30)

**M24 — Đồng bộ HUD/UI và menu gameplay.** Đồng bộ thiết kế UI đã được cài ở Inventory, Crafting, Upgrade, death, Hotbar; HUD tối giản HP có số, đói/khát chỉ thanh, level thường trực, XP tạm thời, ngày/tháng World, thông báo nhỏ, lỗi/feedback; thao tác keyboard/mouse. **Nghiệm thu:** toàn game không còn UI debug dùng thay giao diện thật, mọi luồng menu sử dụng được.

**M25 — Âm thanh và nhạc.** Âm thanh môi trường ưu tiên, Zimbo/cảnh báo/chiến đấu/loot/crafting/house, nhạc nền nhẹ tùy chọn, chuyển nhạc hồi hộp khi HP thấp vừa chịu damage và fade về bình thường sau thời gian không nhận damage dù HP vẫn thấp; config âm lượng. **Nghiệm thu:** phát đúng trigger, không spam với nhiều Zimbo, mix/âm lượng và Save/Load Settings ổn.

**M26 — Settings, phím, menu World và quản lý lưu.** Menu chính, tạo/tiếp tục World, autosave/manual save, pause, rebinding phím bàn phím (nút chuột mặc định), khôi phục mặc định có xác nhận, audio/display/control settings, tích hợp PC. **Nghiệm thu:** toàn bộ điều hướng và lưu cấu hình chạy thật ngoài Editor; không làm mất dữ liệu World.

**M27 — Nội dung V1 và cân bằng dữ liệu.** Hoàn chỉnh các prefab Chunk, loot tables, item/recipe, thẻ và thông số, độ khó từng ngày, ba Zimbo, vật thể thế giới, nhịp sinh tồn. **Nghiệm thu:** không còn loại dữ liệu/recipe/nâng cấp V1 nào chỉ là placeholder; trải nghiệm có đa dạng và cân bằng tối thiểu đã qua playtest.

**M28 — Save/Load tích hợp toàn diện + QA liên hệ.** Test cùng lúc World Time, Seed, mọi Chunk, Zimbo, các object, Inventory, tiền, loot/expiry, level/XP, thẻ nâng cấp, crafting/trạm, xây HouseCell, Blood Moon, chết/hồi sinh, Settings và chuyển Scene; kiểm tra file lỗi, phiên bản Save và bản dự phòng. **Nghiệm thu:** tiếp tục được đúng World qua nhiều lần tắt/mở, không mất/trùng trạng thái. Đây là **kiểm thử tích hợp**, không phải lần đầu viết Save.

**M29 — Performance, tối ưu và kiểm thử hồi quy.** FPS/GC/CPU/Physics/Pool/NavMesh/collider, load/unload khi đông quái, hiệu ứng Particle, tối ưu cấu hình PC mục tiêu, cân bằng lại nội dung, xử lý lỗi nghiêm trọng. **Nghiệm thu:** số liệu đo trên bản build/thiết bị kiểm thử, không dùng nhận xét chủ quan "mượt" để thay test.

**M30 — PC Build V1 và nghiệm thu phát hành.** Build sạch, kiểm tra ngoài Editor, kiểm tra tất cả vòng chơi từ World mới → sinh tồn lâu dài → chết/hồi sinh/World mới → thoát/tiếp tục; kiểm tra UI/audio/asset/license và lỗi blocking. **Nghiệm thu:** bản PC có thể chơi xuyên suốt với đủ nội dung V1 được duyệt, không chỉ một Scene demo.

## IV. Mối quan hệ phụ thuộc bắt buộc

- M01 (ID, Seed, Clock, Save) → M07 (Chunk), M09 (spawn), M12 (tiền 60 giây), M15 (cây), M17 (crafting), M23 (Blood Moon), M28 (save tích hợp).
- M02 (Player HP) + M03 (nhận biết AI) → M04–M06 (Zimbo attack thực); M04–M06 + M07 → M09 (spawn tất cả biến thể).
- M07 (World) + M08 (object interaction) → M11 (pickup) và M15 (tài nguyên).
- M10 (Inventory) → M11 (pickup), M14 (tiêu hao), M16 (crafting), M18 (placement).
- M10 + M11 + M12 (tiền) + M02 (HP) → M13 (hồi sinh/World reset) đầy đủ.
- M15 → M16 → M17 → M18 → M19 (HouseCell).
- M04–M06 + M11 + M12 → M20 (XP) → M21 (thẻ/rarity/reroll); tác dụng nâng cấp ở M21 có đủ hệ thống đích vì mốc này đặt sau Crafting/HouseCell.
- M01 + M09 + M22 → M23 (Blood Moon); M24–M30 chỉ hoàn thiện trên tất cả hệ thật đã có.

Nếu một mốc phát hiện phụ thuộc chưa xử lý, **không đánh dấu "xong một phần"**. Phải hoàn thiện phụ thuộc đó trước và cập nhật quan hệ mốc, tránh tạo stub demo.

## V. Checklist kiểm thử khóa cổng cho từng mốc

Chỉ chuyển mốc khi tất cả dấu kiểm bên dưới đều có bằng chứng thật:

- [ ] Đã đối chiếu code local mới nhất với code GitHub, asset, prefab, ScriptableObject và Editor liên quan.
- [ ] Logic đầy đủ mọi quyết định GDD thuộc mốc, không bỏ đường xử lý khó.
- [ ] Không lỗi compile/Console chưa giải quyết; không có component, event, timer hoặc damage trùng.
- [ ] Tất cả dữ liệu gameplay và phụ thuộc đều là dữ liệu thật, không demo/stub.
- [ ] Inspector: cấu hình cần thiết có Tooltip tiếng Việt đầy đủ; mã C# gửi **nguyên file** và có chú thích logic tiếng Việt.
- [ ] Đã tích hợp đầy đủ UI/tương tác/âm thanh cần cho chức năng và các hệ hoàn thành trước.
- [ ] Có lưu/tải và khôi phục qua Chunk unload (nếu liên quan), chống mất/nhân đôi dữ liệu.
- [ ] Kiểm thử thành công luồng bình thường, trường hợp biên, nhiều đối tượng, thoát/tải lại và lỗi thông dụng.
- [ ] Kiểm thử hồi quy: các hệ đã hoàn tất trước vẫn chạy đúng.
- [ ] Người dùng xác nhận test Unity; sau đó nhắc người dùng **commit/push code gameplay** trước khi chuyển mốc.

## VI. Mẫu cập nhật tiến độ sau mỗi mốc

```text
Mốc:
Phạm vi GDD:
File mã / Prefab / Editor đã đọc:
File C# nguyên file đã gửi:
Đã áp dụng vào Unity local: CÓ / CHƯA XÁC NHẬN
Compile: ĐẠT / LỖI / CHƯA TEST
Kiểm thử gameplay: ĐẠT / LỖI / CHƯA TEST
Kiểm thử Save/Load: ĐẠT / LỖI / KHÔNG ÁP DỤNG / CHƯA TEST
Commit gameplay trên main (do người dùng thực hiện):
Các lỗi còn mở:
Mốc kế tiếp (chỉ khi mọi cổng đạt):
```

## VII. Nguyên tắc vận hành tài liệu

- Roadmap ghi **thứ tự và tiêu chí thực hiện**, GDD là nguồn quyết định **game muốn gì**, Project Context ghi **đã code/test/commit thật**; không đổi vai trò nguồn.
- Nếu GitHub `main` cũ hơn Unity local, không tự coi code GitHub là mới nhất.
- File roadmap này có thể được cập nhật khi triển khai, nhưng trạng thái **ĐẠT** chỉ theo bằng chứng test và xác nhận thực tế.
- Nếu người dùng nói "tiếp", AI phải tiếp tục **mốc hiện tại đang mở**, đọc nguồn cần thiết và gửi đầu ra triển khai thực; không tự phát chuỗi câu hỏi GDD hoặc yêu cầu test lại phần đã xác nhận.
- Hai file code World Time/Save đã được gửi qua chat **không tự xuất hiện trên main**. Không khẳng định đã commit code Unity, không đưa bản nháp gameplay vào `ai-context`, và không lấy việc commit roadmap để tuyên bố M01 xong.


## Điều chỉnh lộ trình do lựa chọn Online (24/11/2026)

**[ƯU TIÊN MỚI]** Người dùng đổi scope sang Online Dedicated Server (NGO 2.x). Mọi mốc Single-player-only trước đó cần được hiểu là lịch sử/bước tham khảo; không tiếp tục thêm gameplay dựa trên quyền kiểm soát từ Client.

| Giai đoạn | Mục tiêu và điều kiện nghiệm thu |
|---|---|
| ONLINE-00 — Nền kết nối | Cài Netcode for GameObjects 2.x và Unity Transport; chạy **Dedicated Server** riêng; ít nhất một Client kết nối thật; Server tạo NetworkObject Player và quyết định vị trí từ Input client; Client chỉ render. Đây là scene kiểm thử, không phải game hoàn chỉnh. |
| ONLINE-01 — Player hiện hữu | Tách `ZimboPlayerMovement`, input/visual và gameplay state; Player hiện hữu do Server spawn và mô phỏng; NetworkObject có ID, ownership, respawn được quản lý; không cho script local cũ thay đổi state. |
| ONLINE-02 — World + AI | WorldId/Seed và WorldTime do Server quản lý; Chunk server tính theo tập người chơi; Zimbo AI, Dormancy, Spawn chỉ server; Client nhận snapshot và biểu diễn. |
| ONLINE-03 — Combat + Progression | Damage, HP, weapon/ammo, Loot, Inventory, XP, Level, cards, item transactions chỉ do Server quyết định; validate request, chống trùng giao dịch và đồng bộ. |
| ONLINE-04 — Persistence/Auth | Backend xác thực phiên, phân quyền tham gia World, lưu bền vững giao dịch/World, reconnect và kiểm thử độ tin cậy; không để Client có khóa DB. |
| ONLINE-05 — Độ ổn định | Multi-client tests, lag/loss/reconnect, concurrency, cheat-resilience, tải/chunk streaming, build/deploy dedicated server. |

**Giữ nguyên** các mốc gameplay về Zimbo Spawner, Inventory, HouseCell, XP và Blood Moon; chuyển chúng về sau những nền tảng online tương ứng, không bỏ GDD và không tự thêm framework mạng khác. Chưa nghiệm thu phần Online nào cho đến khi người dùng kiểm thử.

## Trạng thái sau phát hành v1.0.0 (13/12/2026)

> **Nguồn:** đối chiếu `main` tại commit `93252a3d` (tag `v1.0.0`). Chi tiết hệ thống xem mục “13/12/2026 — ĐỐI CHIẾU MAIN v1.0.0” trong `ZIMBO_PROJECT_CONTEXT.md`.

- **CORE-01 … CORE-10:** đã có code trên `main` và đã qua playtest nhiều đợt (08–12/12/2026); bản Windows v1.0.0 đã phát hành.
- **Các hệ “tạm hoãn” ngày 21/11:** đói/khát, tiền/hồi sinh, tài nguyên tái sinh, Crafting + Workbench, xây dựng (công trình rời, bẫy, turret, giường, cờ), Blood Moon gameplay — đều đã có code trong v1.0.0.
- **Chưa làm / khác GDD:** HouseCell theo ô (mái/vách, chi phí bậc thang) chưa triển khai; bản Android/iOS chưa làm.

## Trạng thái v1.1.0 và v1.2.0 (14/12/2026)

- **v1.1.0:** chặn người chơi khác phiên bản khi kết nối (MAJOR.MINOR phải khớp), làm lại PvP phía Server, sửa vùng nhìn xuyên vật che, màn che đen khi mất kết nối.
- **v1.2.0:** chế độ Admin / Sáng tạo (lệnh `/`, bảng F2, `/op` `/deop` chỉ Host, `/notarget`), giữ tỉ lệ màn hình và CanvasScaler Expand, lịch sử chat 150 tin có thanh cuộn, bảng thẻ và bảng Admin không khóa di chuyển.
- Chi tiết xem mục “14/12/2026 — CẬP NHẬT TỪ `main`” trong `ZIMBO_PROJECT_CONTEXT.md`.

## LỘ TRÌNH SAU v1.2.0 (lập 14/12/2026)

> **Trạng thái:** Kế hoạch đã trao đổi với chủ dự án, **chưa triển khai**. Thứ tự và nội dung có thể đổi theo phản hồi người chơi. Chưa có kế hoạch 2.0.
> **Nhịp phát hành (một người phát triển):** mỗi **3–4 tuần** một bản cập nhật nội dung/tính năng (tăng **MINOR**: 1.3.0, 1.4.0...); bản vá (tăng **PATCH**: 1.3.1...) phát hành bất cứ lúc nào khi có lỗi cần sửa. Đổi MINOR thì người chơi bản cũ không vào chung World được (kiểm tra MAJOR.MINOR khi kết nối), nên mỗi bản MINOR cần thông báo rõ.
> **Nguyên tắc:** mỗi bản chỉ có một trọng tâm lớn; luôn giữ Save cũ đọc được; cập nhật test và tài liệu ai-context cùng lúc.

### Giai đoạn 0 — Phát hành công khai và lấy phản hồi (ngay sau 1.2.0)
- **itch.io:** đăng bản Windows và Mac đã có, trang game có ảnh/GIF/mô tả từ README, link Discord hoặc form góp ý.
- **Steam:** đăng ký Steamworks (phí Steam Direct), dựng trang Store (ảnh, trailer ngắn, mô tả, tag Survival / Open World / Co-op / Pixel Art), bật **Steam Playtest** để thử miễn phí trước, sau đó cân nhắc **Early Access**. Lịch Steam yêu cầu trang Store công khai một thời gian trước khi phát hành và qua bước duyệt build/trang.
- **Thu phản hồi:** kênh báo lỗi (Discord/itch comments/Steam Discussions), log lỗi kèm phiên bản, ghi lại các lỗi và đề xuất vào bảng theo dõi.
- **Bản vá 1.2.x** trong giai đoạn này nếu người chơi gặp lỗi chặn.

### 1.3.0 — Sửa lỗi và hoàn thiện (khoảng 3–4 tuần sau Giai đoạn 0)
- Sửa tiếp **nhìn xuyên vật che** (`ZimboCameraOcclusion`) theo phản hồi thực tế.
- Gom và sửa các lỗi người chơi báo trong Giai đoạn 0.
- **Thêm công thức còn thiếu:** Rifle Ammo Crate và Shotgun Ammo Crate (vật phẩm đã có trong database nhưng chưa có công thức, chỉ Pistol Ammo Crate có).
- **Tên người chơi trùng nhau:** hiện tên người chơi cũng là hồ sơ lưu túi đồ trên Server, hai người cùng tên vào một World sẽ dùng chung dữ liệu. Chặn hoặc tự đổi tên khi trùng, báo rõ cho người vào sau.
- **Giới hạn người chơi khi chơi LAN:** giới hạn 8 người hiện chỉ áp dụng khi dùng Relay; thêm giới hạn tương tự cho kết nối LAN (từ chối khi phòng đầy và báo lý do).
- Dọn log PvP tạm trong `ZimboOnlinePlayerBuilder`.

### 1.4.0 — Nâng cấp nhà ở (HouseCell, phần 1)
- Sàn nhà, sơn/màu tường cho công trình.
- Đồ dùng trong nhà: **lò nấu** (nấu đồ ăn), **tủ lạnh** (cất đồ ăn).
- Đối chiếu các quyết định HouseCell đã chốt trong GDD (mục BB–EF) trước khi làm; chỉ làm phần phù hợp với hệ công trình rời hiện tại.

### 1.5.0 — Điện và máy móc (HouseCell, phần 2)
- **Hệ thống điện:** nguồn điện **tuabin gió** và **pin mặt trời** (phụ thuộc thời tiết/ngày đêm), dây nối hoặc vùng cấp điện, lưu trữ điện.
- **Máy móc dùng điện:** ví dụ tủ lạnh, đèn, máy chế tạo nâng cao, turret dùng điện (chốt danh sách khi thiết kế).
- Đồng bộ và lưu trạng thái điện theo World (Server quyết định).

### 1.6.0 — Sinh vật mới
- **Loại Zimbo mới** (hành vi khác Small/Big/Axe).
- **Động vật hoang dã:** săn lấy thịt/da, một số loài tấn công người chơi.
- Bảng Loot và công thức mới đi kèm (thịt nấu ở lò từ 1.4.0, đồ làm từ da).

### Sau 1.6.0 — Địa hình 2.5D (hạng mục lớn nhất, làm sau cùng)
- Địa hình có độ cao/dốc thay cho mặt đất phẳng hiện tại (GDD từng chốt địa hình phẳng ở mục DQ, cần chốt lại).
- Ảnh hưởng tới Chunk, NavMesh bake theo Chunk, mô phỏng Zimbo khi Chunk unload, xây dựng, camera và nhìn xuyên vật che; nên chia làm nhiều bản MINOR và có thời gian thử nghiệm riêng.

### Việc treo, chưa xếp lịch
- Bản Android/iOS, hệ tài khoản xác thực, matchmaking/lobby: chưa lên kế hoạch.
