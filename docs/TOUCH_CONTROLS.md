# 🎮 Mobile Touch Assist Guide · Hướng Dẫn Điều Khiển Cảm Ứng

<p align="center">
  <a href="../README.md"><b>← [EN] English Home</b></a> &nbsp;•&nbsp;
  <a href="../README.vi.md"><b>← [VI] Trang Chủ Tiếng Việt</b></a>
</p>

---

## [EN] Why Touch Assist Exists & How Every PC-Only Mechanic Works on Mobile

*Plants vs. Zombies: Hybrid Remake* was designed primarily around PC keyboard + mouse controls, leaving several levels, plants, and tools difficult or impossible to play on touchscreen-only phones. This Android build injects a native **Godot 4.7 Touch Assist layer (`PvzheAddon.dll`)** that automatically activates context-aware controls only when you need them:

| PC-Only Mechanic in Official v0.33 | Where It Occurs | How Touch Assist Solves It on Android |
| :--- | :--- | :--- |
| **`WASD` / Arrow Keys (`P1Up/Down/Left/Right`)** | Only the **19 `CanMowerMove` stages** (all 15 **Shooting Mode** stages, Challenge `2-3`, `22-2`, Hybrid Park `1-4`, Apple Trial) + **2 Movable Plants** (*Super Wall-nut Man*, *Robot*) | **Per-Hero Grid-Snapped Drag Handle** (`36×36` 4-way arrow badge) appears right above each movable Hero's head (auto-flips below feet on Row 1 to stay clear of the Seed Bank), supports **multiple Heroes / multi-touch**, snaps **strictly into valid grid cells** (never floats off-grid), and **auto-hides immediately when holding any Seed Card, Upgrade (`PlantCover`), Pumpkin, Shovel, or Glove** so planting & upgrading work 100% cleanly. Optional compact D-Pad toggle in the `PAD` bar on Hero stages; zero movement UI on all 723 normal stages. |
| **Right-Click Cancel (`Release`)** | Aiming **23+ Cob Cannons & Interactive Plants** (*Cob Cannon*, *Potato/Pumpkin/Doom/Garlic/Ice Cob*, *Fire Snow Pea*, *Energy Bean*, *Pow-shroom*), holding a **Seed Packet / Shovel / Glove**, or using a **Zen Garden Tool** | **Context-Aware `× CANCEL` Button** appears automatically on the right edge whenever you are aiming a cannon or holding any card/tool — tap once to cancel cleanly without wasting shots or sun. |
| **Tight Double-Click (`0.25s`)** | Interactive double-tap plants (`MousePressComponent`: *Fire Snow Pea*, *Pow-shroom*, *Energy Bean*, *Magnet-shroom DM*, *Snow Ball*, *Soccer Ball*) | Automatically widens the mobile double-tap window from **`0.25s` → `0.42s`** for effortless finger tapping. |
| **Whack-a-Zombie Cursor Lag** | **Hammer Mode** (`TowerDefenseHammerMode`) uses mouse hover coordinates that lag 1 frame behind finger taps on Android | Hooks `TowerDefenseHammerMode._Input` to snap the hammer directly to the exact canvas-converted `InputEventScreenTouch` position on tap-down. |
| **Sandbox Right-Click Unit Picker** | **Sandbox Mode** uses `MouseButton.Right` to select/cycle overlapping units on the same tile | Adds a **`R-Click Pick`** toggle button in Sandbox: turn it ON to make your next screen taps act as Right-Click selection. |
| **Keyboard Battle Hotkeys, Auto-Sun & Mouse Wheel Zoom** | `ShowPlantHealth`, `ShowZombieHealth`, `PacketUIFront`, `ShowPlayerStatus` (Multiplayer), `RollUp`/`RollDown` camera zoom, Sun collection | Draggable **`PAD` / `ĐK` Pill** expands into a compact quick bar with one-tap toggles for **2s Auto-Collect Sun (`AutoSun:ON`, ON by default — automatically collects grounded Sun after 2.0s while safely skipping explosive/negative/remote-player suns)**, **D-Pad Mode** (Hero stages), **Plant HP**, **Zom HP**, **Cards Top**, **Zoom `+`/`-`**, **Players** (multiplayer), and **live `EN / VI` language switch**. |

---

<a id="vi-bản-việt-hóa"></a>
## [VI] Hướng Dẫn Điều Khiển Cảm Ứng Cho Màn Chơi Kiểu PC

*Plants vs. Zombies: Hybrid Remake* vốn có nhiều màn chơi và cây trồng thiết kế cho chuột + bàn phím PC (như di chuyển bằng `WASD`, hủy bằng chuột phải, phóng to bằng con lăn, chọn đè trong Sandbox). Bản APK này tích hợp sẵn **lớp Hỗ Trợ Cảm Ứng gốc (`PvzheAddon.dll`)** ngay trong engine Godot — chỉ tự hiện khi cần để không che màn hình:

| Cơ Chế Vốn Chỉ Có Trên PC | Xuất Hiện Ở Đâu | Cách Bản APK Giải Quyết Trên Điện Thoại |
| :--- | :--- | :--- |
| **Phím `WASD` / Mũi Tên (`P1Up/Down/Left/Right`)** | Chỉ **19 màn chơi** có `CanMowerMove` (toàn bộ 15 màn **Chế Độ Bắn Súng**, Thử Thách `2-3`, `22-2`, Công Viên Lai `1-4`, Thử Táo) + **2 cây di chuyển được** (*Siêu Nhân Hạt Dẻ*, *Robot*) | **Nút Kéo Khớp Ô Lưới Riêng Trên Đầu Từng Hero** (`36×36`, tự lật xuống dưới chân ở Hàng 1 để tránh đè bảng thẻ), hỗ trợ kéo độc lập **nhiều Hero / đa chạm**, **bắt dính chặt vào ô lưới hợp lệ** (không bao giờ lơ lửng) và **tự ẩn tức thì khi đang cầm Thẻ Cây, Thẻ Nâng Cấp (`PlantCover`), Bí Ngô, Xẻng hoặc Găng Tay** để trồng/nâng cấp không xung đột. Không hiện thừa trên 723 màn thường; có nút bật thêm D-Pad trong thanh `ĐK` ở màn Hero. |
| **Chuột Phải Để Hủy (`Release`)** | Ngắm bắn **23+ Pháo Bắp & Cây Tương Tác** (*Pháo Bắp*, *Pháo Bí Ngô/Hủy Diệt/Băng/Tỏi*, *Đậu Tuyết Lửa*...), đang cầm **Thẻ Cây / Xẻng / Găng Tay** hoặc **Dụng Cụ Vườn Thiền** | **Nút `× HỦY` Theo Ngữ Cảnh** tự hiện ở cạnh phải mỗi khi bạn đang ngắm pháo hoặc cầm thẻ/dụng cụ — chạm 1 lần để hủy an toàn, không lo lỡ tay bắn nhầm hay trồng nhầm. |
| **Nhấp Đúp Quá Gắt (`0.25s`)** | Các cây kích hoạt bằng nhấn đúp (`MousePressComponent`: *Đậu Tuyết Lửa*, *Nấm Sấm*, *Đậu Năng Lượng*, *Bóng Tuyết*...) | Tự động nới rộng thời gian nhận nhấn đúp trên điện thoại từ **`0.25s` → `0.42s`** để gõ bằng ngón tay nhạy và dễ ăn hơn hẳn. |
| **Lệch Vị Trí Búa Đập Chuột Chũi** | **Chế Độ Đập Búa** (`TowerDefenseHammerMode`) vốn theo tọa độ chuột nên bị trễ 1 khung hình khi chạm tay | Can thiệp trực tiếp `TowerDefenseHammerMode._Input` để búa nhảy tức thì tới đúng tọa độ chạm màn hình (`InputEventScreenTouch`) ngay lúc nhấn xuống. |
| **Chuột Phải Chọn Đơn Vị Chồng Nhau Trong Sandbox** | **Chế Độ Sandbox** dùng `MouseButton.Right` để xoay chọn cây/zombie nằm trùng ô | Thêm nút **`Chọn Chuột Phải`** ở góc dưới phải trong Sandbox: bật lên để mỗi lần chạm màn hình hoạt động như click chuột phải. |
| **Phím Tắt Chiến Đấu, Tự Nhặt Mặt Trời & Con Lăn Phóng To** | Hiện máu Cây, hiện máu Zombie, đưa thẻ lên trên, xem người chơi (Đấu Mạng), phóng to/thu nhỏ camera, thu thập Mặt Trời | Nút nổi **`ĐK` / `PAD`** (kéo thả tùy ý trên màn hình) mở thanh công cụ nhanh: **Tự Nhặt Mặt Trời sau 2 giây (`Nhặt MT:BẬT`, bật mặc định — tự tránh mặt trời nổ/âm điểm/của đồng đội)**, **D-Pad** (màn Hero), **Máu Cây**, **Máu Zom**, **Thẻ Trên**, **Zoom `+`/`-`**, **Người Chơi** và **đổi ngôn ngữ `VI / EN` tức thì**. |
