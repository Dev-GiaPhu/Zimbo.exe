<div align="center">

<img src="Assets/_Project/Art/Menu/Logo.png" alt="Zimbo.exe" width="560"/>

### 🩸 SURVIVE THE BLOOD MOON 🌕

**Game sinh tồn Sandbox thế giới mở, góc nhìn 2.5D pixel art — ngắm bắn thủ công, lên cấp chọn thẻ, chế tạo, xây căn cứ và cùng bạn bè sống sót trước làn sóng Zimbo.**

<br/>

[![Unity](https://img.shields.io/badge/Unity-6000.0.70f1-000000?style=for-the-badge&logo=unity&logoColor=white)](https://unity.com/)
[![C#](https://img.shields.io/badge/C%23-.NET-512BD4?style=for-the-badge&logo=csharp&logoColor=white)](https://learn.microsoft.com/dotnet/csharp/)
[![URP](https://img.shields.io/badge/URP-17.0.4-222C37?style=for-the-badge&logo=unity&logoColor=white)](https://unity.com/srp/universal-render-pipeline)
[![Netcode](https://img.shields.io/badge/Netcode_for_GameObjects-2.14-2196F3?style=for-the-badge&logo=unity&logoColor=white)](https://docs-multiplayer.unity3d.com/)

[![Platform](https://img.shields.io/badge/Platform-Windows-0078D6?style=for-the-badge&logo=windows&logoColor=white)](#-tải-game)
[![Multiplayer](https://img.shields.io/badge/Co--op-1~8_Players-E45727?style=for-the-badge&logo=steam&logoColor=white)](#-chơi-cùng-bạn-bè)
[![Version](https://img.shields.io/badge/Version-v1.0.0-7CB342?style=for-the-badge)](https://github.com/Dev-GiaPhu/Zimbo.exe/releases)
[![Tests](https://img.shields.io/badge/Tests-350%2B-success?style=for-the-badge&logo=checkmarx&logoColor=white)](#-kiểm-thử)
[![License: CC BY-NC-ND 4.0](https://img.shields.io/badge/License-CC_BY--NC--ND_4.0-EF9421?style=for-the-badge&logo=creativecommons&logoColor=white)](LICENSE)

<br/>

<a href="https://skillicons.dev">
  <img src="https://skillicons.dev/icons?i=unity,cs,dotnet,vscode,git,github&theme=dark" alt="Tech stack"/>
</a>

<br/><br/>

[🎮 Tính năng](#-tính-năng-nổi-bật) •
[🖼️ Hình ảnh](#️-hình-ảnh) •
[⌨️ Điều khiển](#️-điều-khiển) •
[📥 Tải game](#-tải-game) •
[🛠️ Build](#️-build-từ-mã-nguồn) •
[🧱 Kiến trúc](#-kiến-trúc) •
[📜 Bản quyền](#-bản-quyền) •
[👤 Tác giả](#-tác-giả)

</div>

---

## 🧟 Giới thiệu

> **Zimbo.exe** là game sinh tồn Sandbox thế giới mở, nơi người chơi **ngắm bắn thủ công** chống lại Zimbo, **nhận XP và chọn thẻ nâng cấp**, khám phá, Loot, Crafting và xây dựng để **sống sót càng lâu càng tốt** trước nguy hiểm tăng theo ngày và các kỳ **Blood Moon**.

Năm **2050**. Thế giới đã sụp đổ, thành phố bỏ hoang đầy **Zimbo** — những sinh vật biết **nhìn, nghe, báo động đồng loại và lùng sục** người sống sót - HOẶC TẤT CẢ CHỈ LÀ MỘT TRÌNH MÔ PHỎNG Ở TƯƠNG LẠI. Không có màn kết thúc. Chỉ có bạn, đồng đội, và câu hỏi: *bạn trụ được bao nhiêu ngày?*

<table>
<tr>
<td align="center" width="33%">🎯<br/><b>Chiến đấu thủ công</b><br/><sub>Ngắm chuột, 4 vũ khí, Dash, XP & 23 thẻ nâng cấp</sub></td>
<td align="center" width="33%">🌙<br/><b>Sinh tồn dài hạn</b><br/><sub>Đói, khát, ngày đêm, thời tiết, Blood Moon hàng tháng</sub></td>
<td align="center" width="33%">🏗️<br/><b>Khám phá & Xây dựng</b><br/><sub>World vô hạn, Loot, 27 công thức, tường, bẫy, súng tự động</sub></td>
</tr>
</table>

---

## ✨ Tính năng nổi bật

<details open>
<summary><b>🧠 AI Zimbo thông minh</b></summary>

- 👁️ **Tầm nhìn hình nón** bị tường che, cộng **phát hiện 360°** khi đứng quá gần
- 👂 **Nghe tiếng động** theo bán kính riêng: bước chân 3 m · Bat 5 m · Pistol 12 m · AK 18 m · Shotgun 20 m
- 📢 Phát hiện người chơi thì **gào lên và gọi Zimbo lân cận** (11 m) tới hỗ trợ
- 🔍 Mất dấu thì **tìm quanh vị trí thấy người chơi lần cuối**; bị bắn lén thì đi điều tra
- 🐺 **Bám bầy** theo đồng loại đang thấy người chơi · icon **❓ nghi ngờ / ❗ phát hiện**
- 🪓 3 biến thể: **Small** cận chiến · **Big** đập đất tạo sóng xung kích · **Axe** ném rìu rồi đi nhặt lại
- 🧱 Cào phá tường và công trình · vị trí Zimbo **được lưu và khôi phục**

</details>

<details open>
<summary><b>🔫 Chiến đấu</b></summary>

| Vũ khí | Sát thương | Tốc độ | Băng đạn | Tầm | Đặc điểm |
|:--|:--:|:--:|:--:|:--:|:--|
| 🏏 **Bat** | 15 | 1.5/s | — | cung 60° | Sóng cung pixel quét nhiều mục tiêu |
| 🔫 **Pistol** | 20 | 4/s | 12 | 14 m | Ổn định, ít tiếng ồn |
| 🪖 **AK** | 15 | 8/s | 30 | 18 m | Bắn liên thanh |
| 💥 **Shotgun** | 15 × 7 viên | 0.8/s | 2 | 4.5 m | Nạp từng viên + lên đạn |

- ♻️ **Tự nạp đạn** khi hết băng · 🔇 tiếng **bóp cò khô** khi hết sạch đạn
- 💨 **Dash (Shift)** có bóng mờ afterimage · giật lùi và giảm tốc khi cầm súng nặng
- 🔢 **Số sát thương** bay lên + **nháy trắng** khi trúng, đồng bộ online
- 🌿 Đạn xuyên bụi cỏ làm lá bay, hiệu ứng va chạm theo vật liệu

</details>

<details open>
<summary><b>🍖 Sinh tồn & Loot</b></summary>

- ❤️ Máu · 🍗 Đói · 💧 Khát · 🎒 túi càng nặng càng nhanh đói khát
- 💊 10 đồ tiêu hao: đồ hộp, MRE, nước, nước tăng lực, băng gạc, bộ sơ cứu, Adrenaline…
- 📦 Loot từ **phá thùng / mở tủ, rương, container** và đồ đặt trên bàn, kệ — 7 bảng Loot
- 🌳 Chặt cây, đập đá, đống sắt vụn **mọc lại theo thời gian**
- 🪂 **Thả hàng tiếp tế** quân dụng mỗi 12–17 phút, báo trong chat
- 🏧 **Máy bán hàng** tự xuất hiện, bán đạn, đồ ăn, thuốc, vật liệu, cả thẻ nâng cấp
- 💀 Chết: trả 💰100 hồi sinh tại chỗ trong 5 giây, hoặc hồi sinh xa và quay lại nhặt đồ

</details>

<details open>
<summary><b>🛠️ Chế tạo & Xây dựng</b></summary>

- 🧰 **27 công thức** chế bằng tay hoặc ở **Workbench**, mở khóa theo cấp, Shift+click chế tối đa
- 🧱 Tường & cổng gỗ / gia cố, **tự nối đầu**, cổng mở đóng bằng E
- 🪤 **Bẫy chông** · **Bẫy kẹp** có độ bền, giữ E để giương lại
- 🔫 **Auto / Rapid / Heavy Turret** tự bắn trong 10 m, tự nạp đạn từ túi người chơi gần đó
- 🛏️ **Giường**: cả đội cùng ngủ thì **tua nhanh tới sáng** (ngủ được cả khi trời mưa)
- 🚩 **Cột cờ đánh dấu** đặt tên, hiện **mũi tên hướng + khoảng cách** trên màn hình

</details>

<details open>
<summary><b>📈 Tiến trình</b></summary>

- ✨ Viên **XP** tự hút về người chơi · lên cấp có cột sáng và hiệu ứng thẻ lật
- 🃏 Chọn **1 trong 3 thẻ** mỗi lần lên cấp — 23 thẻ: Hollow Points, Kevlar Vest, Quick Step, Burst Step, Extra Rounds, Long Reach, Quick Learner…
- 🔓 Mở khóa: Shotgun cấp 2 · AK cấp 3 · Turret cấp 5 · Heavy Turret cấp 8
- 📅 Zimbo **tăng 8% mỗi ngày** — thế giới luôn khó hơn hôm qua

</details>

<details open>
<summary><b>🌍 Thế giới sống</b></summary>

- 🗺️ **World vô hạn** ghép từ Chunk 16×16 m dựng tay theo **seed**
- ☀️🌙 **Ngày đêm**: 1 ngày = **11 phút** thực, lịch Gregorian bắt đầu **01/01/2050**
- 🌕 **Blood Moon** mỗi tháng một đêm (ngày 14–16): trời đỏ, Zimbo ×2.5, mạnh hơn
- 🌧️ **5 kiểu thời tiết**: quang, mây, mưa, ⛈️ bão sấm chớp, 🌫️ sương mù
- ✨ Đom đóm, bụi bay, bloom, ánh trăng · 🔦 vòng **nhìn xuyên vật che**
- 💾 Nhiều World, **tự lưu** mỗi 2 phút và khi thoát

</details>

<details open>
<summary><b>🌐 Chơi cùng bạn bè</b></summary>

- 👥 **Co-op tối đa 8 người** · Host mở World, bạn bè vào bằng **Join Code** (Unity Relay), tự chuyển LAN nếu lỗi
- 🛡️ **Server-authoritative**: Host quyết định máu, sát thương, vật phẩm, XP, World
- 🧭 Mũi tên chỉ **hướng, tên, khoảng cách** tới đồng đội · 💬 **Chat** + thông báo hệ thống
- 🪪 Tên hiển thị tách biệt **ID người chơi ổn định** — đổi tên không mất đồ · ⚔️ Friendly Fire bật/tắt

</details>

<details open>
<summary><b>🎛️ Giao diện & Âm thanh</b></summary>

- ⌨️ **Đổi phím** trong Settings (phím chính + phím phụ) · 🔊 chỉnh âm lượng nhạc và hiệu ứng
- 💡 Gợi ý ngắn không làm phiền · HUD tối giản
- 🎵 **Nhạc và hiệu ứng âm thanh tự tổng hợp bằng code** · âm 3D theo vị trí

</details>

---

## 🖼️ Hình ảnh

<div align="center">
<img src="Docs/menu_preview.png" alt="Main menu" width="90%"/>
<br/><sub><i>🌕 Menu chính</i></sub>
</div>

<br/>

### 🎮 Gameplay

<table>
<tr>
<td width="50%" align="center"><img src="Docs/base_rain_flag.png" alt="🏕️ Căn cứ với giường, Workbench và cờ đánh dấu giữa đêm mưa"/><br/><sub>🏕️ Các model công cụ, vật dụng và cờ Việt Nam (đánh dấu địa điểm)</sub></td>
<td width="50%" align="center"><img src="Docs/rain_night.png" alt="🌧️ Mưa đêm, tủ y tế và container chờ khám phá"/><br/><sub>🌧️ Mưa và cơ chế tránh bị che khuất nhân vật</sub></td>
</tr>
<tr>
<td width="50%" align="center"><img src="Docs/inventory_nearby.png" alt="🎒 Túi đồ, danh sách đồ ở gần"/><br/><sub>🎒 Túi đồ, danh sách đồ ở gần và số sát thương khi đánh Zimbo</sub></td>
<td width="50%" align="center"><img src="Docs/night_pickup.png" alt="🌙 Ban đêm, nhặt gỗ với gợi ý phím tương tác"/><br/><sub>🌙 Item thả trên mặt đất</sub></td>
</tr>
<tr>
<td width="50%" align="center"><img src="Docs/crafting.png" alt="🛠️ Bảng chế tạo với công thức mở khóa theo cấp"/><br/><sub>🛠️ Bảng chế tạo với công thức mở khóa theo cấp</sub></td>
<td width="50%" align="center"><img src="Docs/hud_stats.png" alt="❤️ HUD: máu, khát, đói và tiền"/><br/><sub>❤️ HUD: máu, khát, đói và tiền</sub></td>
</tr>
<tr>
<td width="50%" align="center"><img src="Docs/chop_tree.png" alt="🪓 Chặt cây lấy gỗ"/><br/><sub>🪓 Hiệu ứng hạt khi chặt gỗ</sub></td>
<td width="50%" align="center"><img src="Docs/bat_swing.png" alt="🏏 Vung gậy Bat phá bụi cây"/><br/><sub>🏏 Hiệu ứng lá cây khi đạn bay qua bụi cỏ</sub></td>
</tr>
</table>

### 🧭 Menu & hệ thống

<table>
<tr>
<td width="50%" align="center"><img src="Docs/select_world.png" alt="🗺️ Chọn, tạo và xóa World"/><br/><sub>🗺️ Chọn, tạo và xóa World</sub></td>
<td width="50%" align="center"><img src="Docs/multiplayer_join.png" alt="👥 Vào World của bạn bè bằng Join Code"/><br/><sub>👥 Vào World của bạn bè bằng Join Code</sub></td>
</tr>
<tr>
<td width="50%" align="center"><img src="Docs/controls_rebind.png" alt="⌨️ Đổi phím chính và phím phụ"/><br/><sub>⌨️ Đổi phím chính và phím phụ</sub></td>
<td width="50%" align="center"><img src="Docs/loading_world.png" alt="⏳ Mở World cho bạn bè"/><br/><sub>⏳ Giao diện đang tải thế giới</sub></td>
</tr>
</table>

---

## ⌨️ Điều khiển

| Phím | Hành động | Phím | Hành động |
|:--:|:--|:--:|:--|
| `W A S D` | Di chuyển | `🖱️ Chuột` | Ngắm |
| `🖱️ Trái` | Bắn / vung gậy | `Shift` | Dash |
| `R` | Nạp đạn / xoay công trình | `E` | Tương tác |
| `Tab` | Túi đồ | `1`–`4` / cuộn | Chọn Hotbar |
| `Q` / `Ctrl+Q` | Thả đồ / thả cả chồng | `C` | Chế tạo |
| `B` | Chế độ xây | `U` | Thẻ nâng cấp |
| `Enter` | Chat | `Esc` | Menu tạm dừng |

> 💡 Mọi phím đều đổi được trong **Settings → Controls**.

---

## 📥 Tải game

1. Vào trang [**Releases**](https://github.com/Dev-GiaPhu/Zimbo.exe/releases) và tải bản Windows mới nhất.
2. Giải nén, chạy `Zimbo.exe`.
3. **Play** để chơi một mình, hoặc **Play With Friends** để mở World và gửi Join Code cho bạn bè.

---

## 🛠️ Build từ mã nguồn

**Yêu cầu:** Unity Hub + **Unity 6000.0.70f1** (kèm Windows Build Support).

```bash
git clone https://github.com/Dev-GiaPhu/Zimbo.exe.git
```

1. Mở thư mục dự án bằng Unity Hub (đúng phiên bản 6000.0.70f1).
2. Mở scene `Assets/_Project/Scenes/ZimboMainMenu.unity` rồi nhấn ▶️ **Play**.
3. Build: **File → Build Profiles → Windows → Build**.

> 🌐 Chơi online qua Join Code cần project đã liên kết **Unity Cloud** (Relay). Không có Relay, game tự mở World ở chế độ LAN.

---

## 🧱 Kiến trúc

<table>
<tr><td>

**Tech stack**

| |
|:--|:--|
| 🎮 Engine | Unity 6000.0.70f1 |
| 🎨 Render | URP 17.0.4 · Post-processing |
| 🌐 Mạng | Netcode for GameObjects 2.14 · Unity Transport · Relay |
| 🧭 AI | AI Navigation 2.0.16 (NavMesh) |
| 🕹️ Input | Input System 1.19 |
| 🧪 Test | Unity Test Framework 1.6 |

</td><td>

**Cấu trúc mã nguồn**

```
Assets/_Project/
├── Scripts/
│   ├── Player/      # Di chuyển, Dash, vũ khí, máu
│   ├── Enemies/     # AI Zimbo, giác quan, tấn công
│   ├── Network/     # Host/Client, đồng bộ, Store
│   ├── World/       # Chunk, Save, thời gian, thời tiết
│   ├── Inventory/   # Vật phẩm, Loot, công thức
│   ├── UI/          # Menu, HUD, chat, đổi phím
│   └── Feedback/    # Âm thanh, VFX, camera
├── Data/            # ScriptableObject: Item, Loot, Enemy
├── Prefabs/         # Player, Zimbo, Chunk, công trình
└── Scenes/          # ZimboMainMenu, ZimboOnlineWorld
```

</td></tr>
</table>

**Dữ liệu cấu hình bằng ScriptableObject:** 41 vật phẩm · 27 công thức · 12 công trình · 7 bảng Loot · 4 vũ khí · 3 loại Zimbo. Mọi thông số cân bằng chỉnh được trong Inspector.

---

## 🧪 Kiểm thử

- ✅ **350+ ca kiểm thử tự động** (EditMode & PlayMode) trong `Assets/Tests`
- 📋 Bộ Test Case thủ công cho gameplay, multiplayer, UI

---

## 📜 Bản quyền

<div align="center">

[![CC BY-NC-ND 4.0](https://licensebuttons.net/l/by-nc-nd/4.0/88x31.png)](https://creativecommons.org/licenses/by-nc-nd/4.0/)

**© 2026 Nguyễn Gia Phú (Dev-GiaPhu)** · Phát hành theo giấy phép **[CC BY-NC-ND 4.0](LICENSE)**

</div>

Zimbo.exe **miễn phí** và **công khai mã nguồn** để học tập, nghiên cứu.

| | Quyền sử dụng |
|:--:|:--|
| ✅ | Được tải về, chơi, đọc và chạy thử mã nguồn để **học tập, nghiên cứu** |
| ✅ | Được chia sẻ **bản gốc không chỉnh sửa**, kèm ghi rõ tác giả và link repo |
| ❌ | Không được dùng cho **mục đích thương mại** (bán, kiếm tiền, quảng cáo…) |
| ❌ | Không được **phân phối bản đã chỉnh sửa** hoặc sản phẩm phái sinh (đổi tên, reskin, đăng lại…) |
| ❌ | Không được nhận là sản phẩm của mình hoặc xóa thông tin tác giả |

> ⚠️ Các tài nguyên bên thứ ba đi kèm (asset pack, font, âm thanh, package Unity) thuộc giấy phép gốc của chúng, không nằm trong giấy phép này.
> Muốn sử dụng ngoài phạm vi trên, vui lòng liên hệ tác giả qua [Facebook](https://www.facebook.com/JemNaNa).

---

## 👤 Tác giả

<div align="center">

<a href="https://github.com/Dev-GiaPhu">
  <img src="https://github.com/Dev-GiaPhu.png" width="110" style="border-radius:50%" alt="Dev-GiaPhu"/>
</a>

### Nguyễn Gia Phú

[![GitHub](https://img.shields.io/badge/GitHub-Dev--GiaPhu-181717?style=for-the-badge&logo=github&logoColor=white)](https://github.com/Dev-GiaPhu)

<sub>🎓 FPT Polytechnic</sub>

</div>

---

<div align="center">

**⭐ Nếu thấy hay, hãy để lại một Star cho dự án! ⭐**

<sub>Make games with love ❤️ and passion 🔥</sub>

</div>
