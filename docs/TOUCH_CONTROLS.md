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
| **`WASD` / Arrow Keys (`P1Up/Down/Left/Right`)** | **37 levels** with `CanMowerMove` (all 15 **Shooting Mode** stages, Challenge `2-3`, `22-2`, Hybrid Park `1–4`) + **Movable Plants** (`DragMoveComponent`: *Super Wall-nut Man*, *Robot*, etc.) | **Auto-Appearing Virtual D-Pad** (`▲ ▼ ◀ ▶` + `NEXT` target cycler) pops up automatically at bottom-left whenever a movable cell or plant is on the lawn, with smooth hold-to-repeat lane stepping. Can also be forced `On`/`Off` anytime from the `PAD` quick bar. |
| **Right-Click Cancel (`Release`)** | Aiming **23+ Cob Cannons & Interactive Plants** (*Cob Cannon*, *Potato/Pumpkin/Doom/Garlic/Ice Cob*, *Fire Snow Pea*, *Energy Bean*, *Pow-shroom*), holding a **Seed Packet / Shovel / Glove**, or using a **Zen Garden Tool** | **Context-Aware `× CANCEL` Button** appears automatically on the right edge whenever you are aiming a cannon or holding any card/tool — tap once to cancel cleanly without wasting shots or sun. |
| **Tight Double-Click (`0.25s`)** | Interactive double-tap plants (`MousePressComponent`: *Fire Snow Pea*, *Pow-shroom*, *Energy Bean*, *Magnet-shroom DM*, *Snow Ball*, *Soccer Ball*) | Automatically widens the mobile double-tap window from **`0.25s` → `0.42s`** for effortless finger tapping. |
| **Whack-a-Zombie Cursor Lag** | **Hammer Mode** (`TowerDefenseHammerMode`) uses mouse hover coordinates that lag 1 frame behind finger taps on Android | Hooks `TowerDefenseHammerMode._Input` to snap the hammer directly to the exact canvas-converted `InputEventScreenTouch` position on tap-down. |
| **Sandbox Right-Click Unit Picker** | **Sandbox Mode** uses `MouseButton.Right` to select/cycle overlapping units on the same tile | Adds a **`R-Click Pick`** toggle button in Sandbox: turn it ON to make your next screen taps act as Right-Click selection. |
| **Keyboard Battle Hotkeys & Mouse Wheel Zoom** | `ShowPlantHealth`, `ShowZombieHealth`, `PacketUIFront`, `ShowPlayerStatus` (Multiplayer), `RollUp`/`RollDown` camera zoom | Draggable **`PAD` / `ĐK` Pill** expands into a compact quick bar with one-tap toggles for **D-Pad Mode (`Auto/On/Off`)**, **Plant HP**, **Zom HP**, **Cards Top**, **Zoom `+`/`-`**, **Players** (multiplayer), and **live `EN / VI` language switch**. |

---

<a id="vi-bản-việt-hóa"></a>
## [VI] Hướng Dẫn Điều Khiển Cảm Ứng Cho Màn Chơi Kiểu PC

*Plants vs. Zombies: Hybrid Remake* vốn có nhiều màn chơi và cây trồng thiết kế cho chuột + bàn phím PC (như di chuyển bằng `WASD`, hủy bằng chuột phải, phóng to bằng con lăn, chọn đè trong Sandbox). Bản APK này tích hợp sẵn **lớp Hỗ Trợ Cảm Ứng gốc (`PvzheAddon.dll`)** ngay trong engine Godot — chỉ tự hiện khi cần để không che màn hình:

| Cơ Chế Vốn Chỉ Có Trên PC | Xuất Hiện Ở Đâu | Cách Bản APK Giải Quyết Trên Điện Thoại |
| :--- | :--- | :--- |
| **Phím `WASD` / Mũi Tên (`P1Up/Down/Left/Right`)** | **37 màn chơi** có `CanMowerMove` (toàn bộ 15 màn **Chế Độ Bắn Súng**, Thử Thách `2-3`, `22-2`, Công Viên Lai `1–4`) + **Cây di chuyển được** (*Siêu Nhân Hạt Dẻ*, *Robot*...) | **D-Pad Ảo Tự Động Hiện** (`▲ ▼ ◀ ▶` + nút `ĐỔI` chuyển mục tiêu) ở góc dưới trái ngay khi phát hiện ô hoặc cây di chuyển được; hỗ trợ nhấn giữ để lướt hàng liên tục. Có thể ép `Bật`/`Tắt` thủ công trong thanh `ĐK`. |
| **Chuột Phải Để Hủy (`Release`)** | Ngắm bắn **23+ Pháo Bắp & Cây Tương Tác** (*Pháo Bắp*, *Pháo Bí Ngô/Hủy Diệt/Băng/Tỏi*, *Đậu Tuyết Lửa*...), đang cầm **Thẻ Cây / Xẻng / Găng Tay** hoặc **Dụng Cụ Vườn Thiền** | **Nút `× HỦY` Theo Ngữ Cảnh** tự hiện ở cạnh phải mỗi khi bạn đang ngắm pháo hoặc cầm thẻ/dụng cụ — chạm 1 lần để hủy an toàn, không lo lỡ tay bắn nhầm hay trồng nhầm. |
| **Nhấp Đúp Quá Gắt (`0.25s`)** | Các cây kích hoạt bằng nhấn đúp (`MousePressComponent`: *Đậu Tuyết Lửa*, *Nấm Sấm*, *Đậu Năng Lượng*, *Bóng Tuyết*...) | Tự động nới rộng thời gian nhận nhấn đúp trên điện thoại từ **`0.25s` → `0.42s`** để gõ bằng ngón tay nhạy và dễ ăn hơn hẳn. |
| **Lệch Vị Trí Búa Đập Chuột Chũi** | **Chế Độ Đập Búa** (`TowerDefenseHammerMode`) vốn theo tọa độ chuột nên bị trễ 1 khung hình khi chạm tay | Can thiệp trực tiếp `TowerDefenseHammerMode._Input` để búa nhảy tức thì tới đúng tọa độ chạm màn hình (`InputEventScreenTouch`) ngay lúc nhấn xuống. |
| **Chuột Phải Chọn Đơn Vị Chồng Nhau Trong Sandbox** | **Chế Độ Sandbox** dùng `MouseButton.Right` để xoay chọn cây/zombie nằm trùng ô | Thêm nút **`Chọn Chuột Phải`** ở góc dưới phải trong Sandbox: bật lên để mỗi lần chạm màn hình hoạt động như click chuột phải. |
| **Phím Tắt Chiến Đấu & Con Lăn Phóng To** | Hiện máu Cây, hiện máu Zombie, đưa thẻ lên trên, xem người chơi (Đa người chơi), phóng to/thu nhỏ camera | Nút nổi **`ĐK` / `PAD`** (kéo thả tùy ý trên màn hình) mở thanh công cụ nhanh: **D-Pad (`Tự/Bật/Tắt`)**, **Máu Cây**, **Máu Zom**, **Thẻ Trên**, **Zoom `+`/`-`**, **Người Chơi** và **đổi ngôn ngữ `VI / EN` tức thì**. |
