"""Merge comprehensive EN + VI translations for:
- Mod Management (DialogModManagement, XWModToolsPanel, XWModInstallChoices, XWModUpdateListView,
  XWModPlayerManagementState, XWModManager, XWModPackageInstaller, XWModSettingsService, etc.)
- Custom Levels / Level Editor / Online Levels / Sandbox / Arena
- Daily Challenge & Calendar
- Options UI clipping fix ("新界面" -> "UI Mới" in VI) & SceneLoading
into work/overlay/assets/Asset/Translate/heagon_extra_{en,vi}.json.
"""
import json
import os

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OV = os.path.join(ROOT, "work", "overlay", "assets", "Asset", "Translate")
EN_PATH = os.path.join(OV, "heagon_extra_en.json")
VI_PATH = os.path.join(OV, "heagon_extra_vi.json")

# Format: zh -> (en, vi)
NEW_ENTRIES = {
    # === Options clipping fix & SceneLoading ===
    "新界面": ("New UI", "UI Mới"),
    "新UI": ("New UI", "UI Mới"),
    "正在加载场景": ("Loading scene...", "Đang tải màn chơi..."),
    "正在加载场景...": ("Loading scene...", "Đang tải màn chơi..."),
    "正在初始化关卡": ("Initializing level...", "Đang khởi tạo màn chơi..."),
    "正在加载关卡角色资源": ("Loading unit assets...", "Đang tải tài nguyên nhân vật..."),
    "正在准备战斗资源": ("Preparing battle assets...", "Đang chuẩn bị tài nguyên chiến đấu..."),
    "正在准备存档关卡": ("Preparing saved level...", "Đang chuẩn bị màn đã lưu..."),
    "正在读取存档": ("Reading save data...", "Đang đọc dữ liệu lưu..."),
    "正在进入关卡": ("Entering level...", "Đang vào màn chơi..."),
    "正在准备……": ("Preparing...", "Đang chuẩn bị..."),
    "正在加载": ("Loading...", "Đang tải..."),
    "正在加载地图": ("Loading maps...", "Đang tải bản đồ..."),
    "正在加载战场": ("Loading battlefield...", "Đang tải chiến trường..."),
    "正在加载角色卡": ("Loading unit cards...", "Đang tải thẻ nhân vật..."),
    "正在准备沙盒……": ("Preparing sandbox...", "Đang chuẩn bị sandbox..."),
    "关卡正在加载中...": ("Level is loading...", "Đang tải màn chơi..."),
    "加载中": ("Loading...", "Đang tải..."),
    "加载中.": ("Loading...", "Đang tải..."),
    "加载中..": ("Loading...", "Đang tải..."),
    "加载中...": ("Loading...", "Đang tải..."),

    # === UI Clipping Fixes (Profile Switcher, LevelChoose Settings, Daily Award, Online Levels) ===
    "云分享存档": ("Share Cloud", "Gửi Lưu Mây"),
    "云获取存档": ("Load Cloud", "Tải Lưu Mây"),
    "关卡平铺": ("Grid View", "Dạng Lưới"),
    "控制台": ("Settings", "Tùy Chỉnh"),
    "收藏": ("Save", "Lưu"),
    "跳转页数": ("Go to Page", "Đến Trang"),
    "累计完成7天挑战获得": ("Clear 7 challenge days", "Hoàn thành 7 ngày thử thách"),
    "累计完成15天挑战获得": ("Clear 15 challenge days", "Hoàn thành 15 ngày thử thách"),
    "累计完成25天挑战获得": ("Clear 25 challenge days", "Hoàn thành 25 ngày thử thách"),

    # === Daily Challenge Level Picker & Status ===
    "半自选卡": ("Semi-Custom", "Bán tự chọn"),
    "预选卡": ("Pre-picked", "Bộ thẻ sẵn"),
    "自选卡": ("Custom Deck", "Tự chọn thẻ"),
    "关卡数据缺失": ("Level data missing", "Thiếu dữ liệu màn chơi"),
    "奖励：未知": ("Reward: Unknown", "Thưởng: Chưa rõ"),
    "未指定挑战日期": ("No challenge date selected", "Chưa chọn ngày thử thách"),
    "关卡数据尚未加载": ("Level data not loaded yet", "Dữ liệu màn chưa tải xong"),
    "当日暂无可用关卡": ("No levels available for this day", "Không có màn chơi cho ngày này"),
    "当日关卡数据不可用": ("Level data unavailable for this day", "Dữ liệu màn ngày này không khả dụng"),
    "关卡预览资源加载失败": ("Failed to load level preview", "Tải xem trước màn chơi thất bại"),
    "关卡下载地址无效": ("Invalid level download URL", "Liên kết tải màn không hợp lệ"),
    "获取关卡失败，请重新尝试": ("Failed to fetch level. Please try again", "Lấy màn thất bại, vui lòng thử lại"),
    "关卡数据格式错误，请重新尝试": ("Invalid level data format. Please retry", "Sai định dạng dữ liệu màn, vui lòng thử lại"),
    "服务器未返回有效关卡，请重新尝试": ("Server returned no valid level. Please retry", "Máy chủ không trả về màn hợp lệ, hãy thử lại"),
    "关卡奖励数据无效，请重新尝试": ("Invalid level reward data. Please retry", "Dữ liệu thưởng màn không hợp lệ, hãy thử lại"),
    "关卡数据处理失败，请重新尝试": ("Failed to process level data. Please retry", "Xử lý dữ liệu màn lỗi, vui lòng thử lại"),
    "关卡加载完成，正在进入…": ("Level ready, entering...", "Đã tải xong màn, đang vào..."),
    "正在加载关卡…": ("Loading level...", "Đang tải màn chơi..."),

    # === Online Level Preview ===
    "查看该作者的关卡": ("View levels by this author", "Xem màn chơi của tác giả này"),
    "关卡不存在或者被删除": ("Level does not exist or was deleted", "Màn chơi không tồn tại hoặc đã bị xóa"),
    "至少游玩一次才能评价": ("Play at least once before rating", "Hãy chơi ít nhất 1 lần trước khi đánh giá"),

    # === Zen Garden Sprout ===
    "随机幼苗": ("Random Sprout", "Mầm Cây Ngẫu Nhiên"),
    "捡到一盆随机幼苗，已经送到温室。": ("Found a Random Sprout! Sent to your Zen Garden.", "Nhặt được Mầm Cây Ngẫu Nhiên, đã đưa vào Vườn Thiền."),

    # === Almanac Mechanics Sub-Page ===
    "返回目录": ("Back to List", "Về Danh Mục"),
    "机制目录": ("Mechanics Index", "Danh Mục Cơ Chế"),
    "机制图鉴": ("Mechanics Guide", "Sổ Tay Cơ Chế"),
    "请选择机制分类": ("Select a Mechanics Category", "Chọn Danh Mục Cơ Chế"),
    "左侧选择类别，再选择条目观看演示": ("Pick a category on the left, then select an entry to watch its demo", "Chọn danh mục bên trái rồi chọn mục để xem minh họa"),
    "子目录底部的“返回目录”返回大类。\n左下“图鉴索引”返回图鉴首页。": (
        "Tap 'Back to List' at bottom of a sub-list to return.\nTap 'Index' at bottom-left for the Almanac home.",
        "Bấm 'Về Danh Mục' ở cuối danh sách con để quay lại.\nBấm 'Mục Lục' góc dưới trái để về trang chủ Sổ Tay.",
    ),
    "该分类暂未收录内容": ("No entries in this category yet", "Danh mục này chưa có nội dung"),
    "该分类暂未收录条目。": ("This category currently has no recorded entries.", "Danh mục này hiện chưa có mục nào."),
    "伤害类型": ("Damage Types", "Loại Sát Thương"),
    "护甲与防御": ("Armor & Defense", "Giáp & Phòng Thủ"),
    "状态效果": ("Status Effects", "Hiệu Ứng Trạng Thái"),
    "地形与种植": ("Terrain & Planting", "Địa Hình & Trồng Cây"),
    "关卡规则": ("Level Rules", "Luật Màn Chơi"),
    "其他机制": ("Other Mechanics", "Cơ Chế Khác"),
    "普通伤害": ("Normal Damage", "Sát Thương Thường"),
    "火焰伤害": ("Fire Damage", "Sát Thương Lửa"),
    "游戏原有角色、弹道与冻结资源。\n\n示例伤害20，无护甲及额外增减伤；普通命中保留冻结。\n独立演示编排，不调用正式战斗结算。": (
        "Uses standard unit, projectile & freeze assets.\n\nDemo deals 20 damage with no armor or modifiers; normal hits preserve freeze.\nStandalone demo scene (does not run live battle scoring).",
        "Sử dụng nhân vật, đạn và hiệu ứng đóng băng gốc.\n\nSát thương mẫu 20, không giáp hay tăng giảm sát thương; đòn thường giữ nguyên đóng băng.\nCảnh minh họa độc lập, không ảnh hưởng trận đấu thật.",
    ),
    "豌豆经火炬转为火焰弹，命中后演示解冻。\n\n示例伤害20，不代表实际火焰倍率或额外灼烧。\n独立演示编排，不调用正式战斗结算。": (
        "Peas ignite through Torchwood into fireballs and thaw frozen targets on hit.\n\nDemo deals 20 damage (does not reflect actual fire multipliers or splash burn).\nStandalone demo scene (does not run live battle scoring).",
        "Đậu bay qua Đuốc Gỗ hóa đạn lửa, trúng mục tiêu sẽ giải đóng băng.\n\nSát thương mẫu 20, không đại diện hệ số lửa hay thiêu đốt thật.\nCảnh minh họa độc lập, không ảnh hưởng trận đấu thật.",
    ),

    # === Progress Recovery Dialog ===
    "[center]关卡进度已恢复[/center]": ("[center]Level Progress Restored[/center]", "[center]Đã Khôi Phục Tiến Độ Màn[/center]"),
    "关卡进度已恢复": ("Level Progress Restored", "Đã Khôi Phục Tiến Độ Màn"),
    "主存档无法读取，已从备份续档。": ("Main save unreadable — resumed from backup.", "Không đọc được bản lưu chính — đã tiếp tục từ bản sao lưu."),
    "部分内容无法恢复，已跳过或使用当前默认状态。": ("Some items couldn't be restored and were skipped or reset to defaults.", "Một số mục không thể khôi phục nên đã bỏ qua hoặc đặt mặc định."),
    "可以继续游戏，或退出关卡并恢复备份。": ("You can continue playing, or exit the level and restore the backup.", "Bạn có thể tiếp tục chơi, hoặc thoát màn và khôi phục sao lưu."),
    "备份未能建立，原存档暂不会被覆盖。可以继续游戏，或退出并保留原档。": (
        "Backup could not be created; your original save is still untouched. Continue playing or exit to keep it.",
        "Không thể tạo sao lưu; bản lưu gốc vẫn được giữ nguyên. Tiếp tục chơi hoặc thoát để giữ bản gốc.",
    ),
    "退出并恢复": ("Exit & Restore", "Thoát & Khôi Phục"),
    "退出关卡": ("Exit Level", "Thoát Màn"),
    "继续游戏": ("Continue", "Tiếp Tục"),

    # === Sandbox Live Status & Labels ===
    "允许叠放：关": ("Stacking: OFF", "Xếp Chồng: TẮT"),
    "允许叠放：开": ("Stacking: ON", "Xếp Chồng: BẬT"),
    "尚未选择角色": ("No unit selected", "Chưa chọn nhân vật"),
    "布阵就绪：选择角色，再点击草坪放置。": ("Ready: Pick a unit, then tap the lawn to place.", "Sẵn sàng: Chọn nhân vật rồi chạm sân cỏ để đặt."),
    "已按保存的布阵重新开战。": ("Restarted battle from saved layout.", "Đã bắt đầu lại từ đội hình đã lưu."),
    "单步完成，模拟已暂停。": ("Step complete; simulation paused.", "Đã chạy 1 bước, mô phỏng tạm dừng."),
    "无法重建：请确认地图和布阵有效，并等待当前操作完成。": ("Cannot rebuild: check map/layout and wait for current action.", "Không thể tạo lại: kiểm tra bản đồ/đội hình và chờ thao tác xong."),
    "正在恢复布阵……": ("Restoring layout...", "Đang khôi phục đội hình..."),
    "已达到 500 个角色上限。": ("Reached the 500-unit limit.", "Đã đạt giới hạn 500 nhân vật."),
    "该格已有同层角色；底座与植物可正常共存，额外重叠请开启允许叠放。": ("Tile already has a same-layer unit; enable Stacking to overlap.", "Ô này đã có nhân vật cùng lớp; bật Xếp Chồng để đặt chồng."),
    "该角色无法放在此处，请检查场地或所需目标。": ("Cannot place this unit here; check terrain or required base.", "Không thể đặt ở đây; hãy kiểm tra địa hình hoặc cây nền."),
    "已放置红队角色；可继续点击草坪。": ("Placed Red Team unit; tap lawn to place more.", "Đã đặt nhân vật Đội Đỏ; chạm tiếp để đặt thêm."),
    "已放置蓝队角色；可继续点击草坪。": ("Placed Blue Team unit; tap lawn to place more.", "Đã đặt nhân vật Đội Xanh; chạm tiếp để đặt thêm."),
    "交战中：可以继续放置和编辑，点击返回布阵可恢复开战方案。": ("In battle: place/edit live, or tap Return to Setup to reset.", "Đang đấu: vẫn đặt/sửa được, bấm Về Dàn Trận để khôi phục mẫu."),
    "模拟已暂停，可以检查或调整场上角色。": ("Simulation paused; inspect or adjust units on the field.", "Mô phỏng tạm dừng; có thể xem hoặc chỉnh nhân vật trên sân."),
    "当前场面已设为开战方案，重开时恢复完整生命。": ("Current board saved as preset (full HP on restart).", "Đã lưu bàn hiện tại làm mẫu (đầy máu khi chơi lại)."),
    "已删除选中角色。": ("Deleted selected unit.", "Đã xóa nhân vật đang chọn."),
    "实例参数已应用。": ("Unit stats applied.", "Đã áp dụng thông số nhân vật."),
    "炮台会自动向敌对角色发射。": ("Cannon set to auto-fire at enemy units.", "Pháo sẽ tự động bắn vào kẻ địch."),
    "炮台已改为手动瞄准。": ("Cannon set to manual targeting.", "Pháo đã chuyển sang ngắm thủ công."),
    "炮台尚未就绪，请开始模拟或等待装填完成。": ("Cannon not ready; start simulation or wait for reload.", "Pháo chưa sẵn sàng; hãy chạy mô phỏng hoặc chờ nạp đạn."),
    "已指定炮击位置；暂停时开始或单步即可推进发射。": ("Target set; resume or step simulation to fire.", "Đã chọn mục tiêu; bấm Chạy hoặc 1 Bước để bắn."),
    "请先检查并选中一门加农炮。": ("Inspect and select a Cob Cannon first.", "Hãy chọn một Đại Bác Ngô trước."),
    "无法读取方案，文件不存在或超过 1 MB。": ("Cannot load preset: file missing or over 1 MB.", "Không đọc được mẫu: tệp không tồn tại hoặc quá 1 MB."),
    "沙盒为单机模式，请先退出联机房间。": ("Sandbox is single-player only; leave multiplayer room first.", "Sandbox chỉ chơi đơn, vui lòng rời phòng mạng trước."),
    "左键点击草坪指定炮击位置；右键可重新选择炮台。": ("Tap lawn to set strike target; right-click to reselect cannon.", "Chạm sân chọn điểm bắn; chuột phải để chọn lại pháo."),
    "已通过正式伤害流程执行受击测试。": ("Damage test executed via standard combat pipeline.", "Đã chạy thử sát thương theo cơ chế chiến đấu chuẩn."),
    "保存开战布阵方案": ("Save Starting Layout", "Lưu Đội Hình Khởi Đầu"),
    "读取沙盒布阵方案": ("Load Sandbox Layout", "Mở Đội Hình Sandbox"),
    "沙盒布阵方案": ("Sandbox Layout", "Đội Hình Sandbox"),
    "斗蛐蛐": ("Arena Sim", "Đấu Tự Do"),
    "红蓝混编 · 自由干预 · 手动结束": ("Red vs Blue · Live Edit · Manual End", "Đỏ vs Xanh · Sửa Tự Do · Tự Kết Thúc"),
    "从左侧目录选择一张角色卡牌": ("Pick a unit card from the left catalog", "Chọn một thẻ nhân vật từ danh mục bên trái"),
    "选择卡牌，点击草坪连续放置": ("Pick a card, tap lawn to place", "Chọn thẻ rồi chạm sân cỏ để đặt"),
    "左键执行工具 · 右键循环选取重叠角色 · 检查器可按名称切换": ("Tap: Tool · R-Click: Cycle stacked units · Switch via Inspector", "Chạm: Công cụ · Chuột phải: Chọn chồng · Đổi tên ở Trình Kiểm Tra"),

    # === Custom Levels / Online Level / Sandbox / Arena ===
    "作者关卡": ("Creator Levels", "Màn Tác Giả"),
    "正式战场初始化超时。": ("Battlefield initialization timed out.", "Hết thời gian khởi tạo chiến trường."),
    "无法放置角色：": ("Cannot place unit: ", "Không thể đặt đơn vị: "),
    "[center][font_size=24]刷新关卡[/font_size][/center]\n[center][font_size=16]是否花费1000金币刷新关卡？[/font_size][/center]": (
        "[center][font_size=24]Refresh Level[/font_size][/center]\n[center][font_size=16]Spend 1,000 Coins to refresh level?[/font_size][/center]",
        "[center][font_size=24]Làm Mới Màn[/font_size][/center]\n[center][font_size=16]Dùng 1.000 Xu để đổi màn chơi mới?[/font_size][/center]",
    ),
    "[center][font_size=24]您的金币数量不足1000\n无法刷新关卡[/font_size][/center]": (
        "[center][font_size=24]Not enough Coins (1,000)\nto refresh level[/font_size][/center]",
        "[center][font_size=24]Không đủ 1.000 Xu\nđể làm mới màn chơi[/font_size][/center]",
    ),
    "保存的是开战布阵。\n运行中的改动需先点击\n「当前场面设为方案」。": (
        "Saves the starting layout.\nFor live battle edits, tap\n\"Set Current Board as Preset\" first.",
        "Lưu đội hình lúc bắt đầu trận.\nCác chỉnh sửa khi đang chạy cần bấm\n\"Đặt Bàn Hiện Tại Làm Mẫu\" trước.",
    ),
    "右键草坪上的角色以检查实例。\n\n选中后可修改属性、状态和技能。": (
        "Use R-Click Pick & tap a unit to inspect.\n\nSelect a unit to edit stats, states & skills.",
        "Bật Chọn Chuột Phải và chạm đơn vị để xem.\n\nSau khi chọn có thể sửa chỉ số, trạng thái & kỹ năng.",
    ),
    "获取每日挑战列表超时，请稍后重试": (
        "Timed out loading Daily Challenges. Please retry later.",
        "Quá thời gian tải Thử Thách Hằng Ngày, vui lòng thử lại.",
    ),
    "获取每日挑战列表失败，请稍后重试": (
        "Failed to load Daily Challenges. Please retry later.",
        "Không thể tải Thử Thách Hằng Ngày, vui lòng thử lại.",
    ),

    # === Mod Management: Core Player UI (DialogModManagement + XWModToolsPanel) ===
    "Mod 管理": ("Mod Manager", "Quản Lý Mod"),
    "Mod 工具": ("Mod Tools", "Công Cụ Mod"),
    "PVZ Mod 编辑器": ("PVZ Mod Editor", "Trình Tạo Mod PVZ"),
    "PVZ Mod 制作器": ("PVZ Mod Creator", "Trình Tạo Mod PVZ"),
    "正在初始化...": ("Initializing...", "Đang khởi tạo..."),
    "还没有安装 Mod": ("No Mods Installed", "Chưa Cài Đặt Mod Nào"),
    "选择下载好的 .pmod 文件，安装并启用后重启游戏。": (
        "Select a downloaded .pmod file, install & enable it, then restart the game.",
        "Chọn tệp .pmod đã tải về, cài đặt và bật lên rồi khởi động lại game.",
    ),
    "安装 Mod": ("Install Mod", "Cài Đặt Mod"),
    "导入 Mod": ("Import Mod", "Nhập Mod"),
    "如何安装和使用": ("How to Install & Use", "Cách Cài & Dùng Mod"),
    "如何安装和使用 Mod": ("How to Install & Use Mods", "Hướng Dẫn Cài & Dùng Mod"),
    "返回主菜单": ("Main Menu", "Về Menu Chính"),
    "返回管理": ("Back to Manager", "Về Quản Lý"),
    "全部 Mod 关卡": ("All Mod Levels", "Tất Cả Màn Mod"),
    "还没有可玩的 Mod 关卡。安装并启用后，请重启游戏。": (
        "No playable Mod levels yet. Install, enable a Mod, and restart the game.",
        "Chưa có màn chơi Mod nào. Hãy cài, bật Mod và khởi động lại game.",
    ),
    "怎么玩": ("How to Play", "Cách Chơi"),
    "开始游玩": ("Play Now", "Bắt Đầu Chơi"),
    "作者尚未填写介绍。": ("No description provided by the author.", "Tác giả chưa viết mô tả."),
    "作者未提供使用说明，请参考上方简介。": (
        "No instructions provided. Please check the description above.",
        "Tác giả chưa cung cấp hướng dẫn, vui lòng xem mô tả ở trên.",
    ),
    "启用后重启游戏，即可使用此 Mod。": (
        "Enable this Mod and restart the game to use it.",
        "Bật Mod rồi khởi động lại game để sử dụng.",
    ),
    "重启游戏后，应用此 Mod 的更改。": (
        "Restart the game to apply changes for this Mod.",
        "Khởi động lại game để áp dụng thay đổi của Mod này.",
    ),
    "这个 Mod 没有独立关卡入口，请查看作者简介或说明。": (
        "This Mod has no standalone level menu; check the author's description.",
        "Mod này không có mục màn chơi riêng, hãy xem mô tả của tác giả.",
    ),
    "知道了": ("Got it", "Đã Hiểu"),
    "返回": ("Back", "Quay Lại"),
    "启用": ("Enable", "Bật"),
    "停用": ("Disable", "Tắt"),
    "关闭": ("Close", "Đóng"),
    "开启": ("On", "Bật"),
    "配置": ("Settings", "Cài Đặt"),
    "更多": ("More", "Thêm"),
    "刷新": ("Refresh", "Làm Mới"),
    "制作 Mod（F3）": ("Create Mod (F3)", "Tạo Mod (F3)"),
    "查看诊断": ("Diagnostics", "Xem Chẩn Đoán"),
    "加载与恢复": ("Load & Recovery", "Thứ Tự & Khôi Phục"),
    "删除安装包": ("Delete Package", "Xóa Gói Cài"),
    "删除": ("Delete", "Xóa"),
    "取消": ("Cancel", "Hủy"),
    "确认": ("Confirm", "Xác Nhận"),
    "保存": ("Save", "Lưu"),
    "创建": ("Create", "Tạo"),
    "打开": ("Open", "Mở"),
    "导入": ("Import", "Nhập"),
    "清除": ("Clear", "Xóa"),
    "清除筛选": ("Clear Filters", "Xóa Bộ Lọc"),
    "全部": ("All", "Tất Cả"),
    "下次启用": ("Enabled Next", "Bật Lần Sau"),
    "当前运行": ("Running", "Đang Chạy"),
    "待重启": ("Restart Pending", "Chờ Khởi Động Lại"),
    "有问题": ("Issues", "Có Lỗi"),
    "有问题 · 待重启": ("Issues · Restart", "Có Lỗi · Chờ Khởi Động Lại"),
    "搜索名称、作者或 ID…": ("Search name, author, or ID...", "Tìm tên, tác giả hoặc ID..."),
    "没有匹配的 Mod": ("No matching Mods", "Không tìm thấy Mod phù hợp"),
    "查看变更": ("View Changes", "Xem Thay Đổi"),
    "重启并应用": ("Restart & Apply", "Khởi Động Lại & Áp Dụng"),
    "重启并应用已保存的更改": ("Restart and apply saved changes", "Khởi động lại để áp dụng thay đổi đã lưu"),
    "待应用变更": ("Pending Changes", "Thay Đổi Chờ Áp Dụng"),
    "定位 Mod": ("Locate Mod", "Tìm Mod"),
    "定位关联 Mod": ("Locate Related Mod", "Tìm Mod Liên Quan"),
    "导入依赖": ("Import Dependency", "Nhập Mod Phụ Thuộc"),
    "复制依赖 ID": ("Copy Dependency ID", "Chép ID Phụ Thuộc"),
    "加载顺序已调整，重启后生效。": ("Load order changed; applies after restart.", "Đã đổi thứ tự nạp, có hiệu lực sau khi khởi động lại."),
    "加载顺序待调整，重启后生效": ("Load order pending; applies after restart", "Thứ tự nạp chờ áp dụng sau khi khởi động lại"),
    "以上为已保存的更改。存在问题的 Mod 仍需先处理，重启不保证其加载成功。": (
        "Saved changes listed above. Resolve Mod issues first; restarting does not guarantee broken Mods will load.",
        "Trên đây là các thay đổi đã lưu. Mod đang lỗi cần xử lý trước khi khởi động lại.",
    ),
    "正在重启游戏…": ("Restarting game...", "Đang khởi động lại game..."),
    "未能重启": ("Restart Failed", "Không Thể Khởi Động Lại"),

    # === Mod Updates ===
    "检查更新": ("Check Updates", "Kiểm Tra Cập Nhật"),
    "重试检查": ("Retry Check", "Thử Kiểm Tra Lại"),
    "检查中…": ("Checking...", "Đang kiểm tra..."),
    "有新版本": ("Update Available", "Có Bản Mới"),
    "更新列表": ("Updates", "Danh Sách Cập Nhật"),
    "本次启动尚未收到更新通知。": ("No update notices received this session.", "Chưa nhận được thông báo cập nhật nào trong phiên này."),
    "上次检查失败，点击手动重试。": ("Last check failed. Tap to retry.", "Lần kiểm tra trước thất bại, chạm để thử lại."),
    "检查已安装 Mod 的官网版本，不会自动下载或启用 Mod。": (
        "Checks official versions of installed Mods without auto-downloading or enabling.",
        "Kiểm tra phiên bản mới của Mod đã cài (không tự tải hay tự bật).",
    ),
    "主程序": ("Base Game", "Game Gốc"),
    "游戏本体": ("Base Game", "Game Gốc"),
    "收起说明": ("Hide Notes", "Thu Gọn Ghi Chú"),
    "展开说明": ("Show Notes", "Xem Ghi Chú"),
    "打开更新页面": ("Open Update Page", "Mở Trang Cập Nhật"),
    "无法打开更新页面，请稍后重试。": ("Could not open update page. Try again later.", "Không mở được trang cập nhật, vui lòng thử lại sau."),

    # === Mod States & Status Badges ===
    "版本未提供": ("No version", "Chưa có phiên bản"),
    "已安装，未启用": ("Installed, Disabled", "Đã cài, chưa bật"),
    "重启后启用": ("Enables on Restart", "Bật sau khi khởi động lại"),
    "正在使用": ("Active", "Đang hoạt động"),
    "正在使用旧版本，重启后更新": ("Old version active, updates on restart", "Đang chạy bản cũ, cập nhật sau khởi động lại"),
    "正在使用，重启后停用": ("Active, disables on restart", "Đang chạy, tắt sau khởi động lại"),
    "待删除，重启后移除": ("Pending delete on restart", "Chờ xóa sau khi khởi động lại"),
    "安装包异常": ("Invalid Package", "Gói cài bị lỗi"),
    "缺少安装包": ("Missing Package", "Thiếu gói cài"),
    "未加载": ("Not Loaded", "Chưa nạp"),
    "未加载，重启后启用": ("Not loaded, enables on restart", "Chưa nạp, bật sau khởi động lại"),
    "未应用": ("Not Applied", "Chưa áp dụng"),
    "已应用": ("Applied", "Đã áp dụng"),
    "尚未应用": ("Not Applied", "Chưa áp dụng"),
    "应用失败或尚未应用": ("Failed or not applied", "Áp dụng thất bại hoặc chưa áp dụng"),
    "待删除": ("Pending Delete", "Chờ xóa"),
    "待停用": ("Pending Disable", "Chờ tắt"),
    "已加载": ("Loaded", "Đã nạp"),
    "未启用": ("Disabled", "Chưa bật"),
    "加载失败": ("Load Failed", "Nạp thất bại"),
    "回滚受阻": ("Rollback Blocked", "Hoàn tác bị chặn"),
    "重启后删除安装包": ("Deletes package on restart", "Xóa gói cài sau khởi động lại"),
    "下次启动请求启用": ("Queued to enable on next launch", "Sẽ bật ở lần khởi động tới"),
    "重启后停用": ("Disables on restart", "Tắt sau khởi động lại"),
    "已加载旧版本": ("Old Version Loaded", "Đang chạy bản cũ"),
    "重启后使用已安装的新包": ("Uses new package after restart", "Dùng bản mới sau khởi động lại"),
    "配置应用失败，需要重启": ("Config failed, restart required", "Áp dụng cấu hình lỗi, cần khởi động lại"),
    "仅资源": ("Assets Only", "Chỉ tài nguyên"),
    "托管代码与资源": ("Code & Assets", "Mã C# & Tài nguyên"),
    "可选代码失败，已回退为资源模式": ("Optional code failed; fell back to assets", "Mã tùy chọn lỗi, chuyển về chế độ tài nguyên"),
    "安全模式未加载": ("Skipped in Safe Mode", "Chế độ an toàn (không nạp)"),
    "缺少 mod.json": ("Missing mod.json", "Thiếu mod.json"),
    " (缺少 mod.json)": (" (Missing mod.json)", " (Thiếu mod.json)"),
    "安装包缺失或清单无效，请重新导入。": ("Package missing or invalid manifest. Please re-import.", "Thiếu gói cài hoặc manifest hỏng, vui lòng nhập lại."),

    # === Mod Snapshot Notices & Confirmations ===
    "安全模式：本次未加载 Mod，请在“更多 → 加载与恢复”中处理。": (
        "Safe Mode: No Mods loaded. Open More → Load & Recovery to resolve.",
        "Chế độ An Toàn: Chưa nạp Mod nào. Vào Thêm → Thứ Tự & Khôi Phục để xử lý.",
    ),
    "部分 Mod 存在问题，请查看状态和详情。": (
        "Some Mods have issues. Check status and details.",
        "Một số Mod đang có lỗi, hãy xem trạng thái và chi tiết.",
    ),
    "有更改尚未应用，请重启游戏。": (
        "Pending changes require a game restart.",
        "Có thay đổi chưa áp dụng, vui lòng khởi động lại game.",
    ),
    "Mod 运行环境尚未就绪，请查看详情。": (
        "Mod runtime is not ready yet. Check details.",
        "Môi trường chạy Mod chưa sẵn sàng, hãy xem chi tiết.",
    ),
    "请选择 Mod": ("Select a Mod", "Vui Lòng Chọn Mod"),
    "先在列表中选择一个 Mod。": ("Select a Mod from the list first.", "Hãy chọn một Mod trong danh sách trước."),
    "状态未更改": ("No Change", "Trạng Thái Không Đổi"),
    "更改已保存": ("Changes Saved", "Đã Lưu Thay Đổi"),
    "当前没有待应用的更改。": ("No pending changes to apply.", "Hiện không có thay đổi nào chờ áp dụng."),
    "重启后应用，可继续调整其他 Mod。": (
        "Applies after restart. You can keep adjusting other Mods.",
        "Sẽ áp dụng sau khi khởi động lại; bạn có thể chỉnh thêm Mod khác.",
    ),
    "一起启用所需 Mod": ("Enable Required Mods", "Bật Cùng Các Mod Phụ Thuộc"),
    "一起停用关联 Mod": ("Disable Dependent Mods", "Tắt Cùng Các Mod Liên Quan"),
    "确认删除 Mod": ("Confirm Mod Deletion", "Xác Nhận Xóa Mod"),
    "删除失败": ("Delete Failed", "Xóa Thất Bại"),
    "已安排删除": ("Scheduled for Deletion", "Đã Hẹn Xóa"),
    "删除完成": ("Deleted", "Đã Xóa Xong"),
    "安装包未能删除，请查看详情。": ("Could not delete package. Check details.", "Không xóa được gói cài, hãy xem chi tiết."),
    "无法导入": ("Import Unavailable", "Không Thể Nhập"),
    "系统文件选择器未能打开。": ("Could not open the system file picker.", "Không mở được trình chọn tệp của hệ thống."),
    "等待确认": ("Confirmation Pending", "Đang Chờ Xác Nhận"),
    "请先完成或取消当前导入。": ("Finish or cancel the current import first.", "Vui lòng hoàn tất hoặc hủy lần nhập hiện tại trước."),
    "导入失败": ("Import Failed", "Nhập Thất Bại"),
    "安装包未通过检查。": ("Package failed validation.", "Gói cài không vượt qua kiểm tra."),
    "安装未完成，请查看详情。": ("Installation incomplete. Check details.", "Cài đặt chưa hoàn tất, hãy xem chi tiết."),
    "安装完成": ("Installation Complete", "Cài Đặt Hoàn Tất"),
    "同一 ID 存在多个安装包，请按详情中的路径确认。": (
        "Multiple packages share this ID. Check the path in details.",
        "Có nhiều gói cài trùng ID này, hãy kiểm tra đường dẫn trong chi tiết.",
    ),

    # === Mod Install Choices ===
    "安装": ("Install", "Cài Đặt"),
    "重新安装": ("Reinstall", "Cài Lại"),
    "降级": ("Downgrade", "Hạ Cấp"),
    "更新": ("Update", "Cập Nhật"),
    "确认安装 Mod": ("Confirm Mod Install", "Xác Nhận Cài Mod"),
    "确认更新 Mod": ("Confirm Mod Update", "Xác Nhận Cập Nhật Mod"),
    "确认重新安装 Mod": ("Confirm Mod Reinstall", "Xác Nhận Cài Lại Mod"),
    "确认降级 Mod": ("Confirm Mod Downgrade", "Xác Nhận Hạ Cấp Mod"),
    "安装后启用": ("Enable after install", "Bật ngay sau khi cài"),
    "查看详情": ("View Details", "Xem Chi Tiết"),
    "收起详情": ("Hide Details", "Ẩn Chi Tiết"),
    "一并启用": ("Also enable", "Bật kèm"),
    "一并停用": ("Also disable", "Tắt kèm"),
    "将启用此 Mod 及它需要的已安装 Mod。": (
        "Will enable this Mod and its installed dependencies.",
        "Sẽ bật Mod này cùng các Mod phụ thuộc đã cài.",
    ),
    "安装后保持停用，可稍后在管理页启用。": (
        "Will stay disabled after install; enable later in Mod Manager.",
        "Sẽ tắt sau khi cài; có thể bật lại sau trong Quản Lý Mod.",
    ),
    "安装并启用": ("Install & Enable", "Cài & Bật"),
    "更新并启用": ("Update & Enable", "Cập Nhật & Bật"),
    "重新安装并启用": ("Reinstall & Enable", "Cài Lại & Bật"),
    "降级并启用": ("Downgrade & Enable", "Hạ Cấp & Bật"),
    "仅安装": ("Install Only", "Chỉ Cài Đặt"),
    "更新并保持停用": ("Update (Disabled)", "Cập Nhật (Tắt)"),
    "重新安装并保持停用": ("Reinstall (Disabled)", "Cài Lại (Tắt)"),
    "降级并保持停用": ("Downgrade (Disabled)", "Hạ Cấp (Tắt)"),

    # === Mod Load Order, Diagnostics & Recovery ===
    "Mod 诊断": ("Mod Diagnostics", "Chẩn Đoán Mod"),
    "复制诊断": ("Copy Diagnostics", "Sao Chép Chẩn Đoán"),
    "加载顺序与启动恢复": ("Load Order & Boot Recovery", "Thứ Tự Nạp & Khôi Phục"),
    "调整的是优先顺序；依赖必须先加载。内容覆盖以后加载者为准。保存后重启生效。": (
        "Sets load priority (dependencies always load first; later Mods override earlier ones). Applies after restart.",
        "Điều chỉnh thứ tự ưu tiên (Mod phụ thuộc luôn nạp trước; Mod nạp sau sẽ ghi đè). Có hiệu lực sau khởi động lại.",
    ),
    "上移": ("Move Up", "Lên"),
    "下移": ("Move Down", "Xuống"),
    "下次重新尝试": ("Retry Next Launch", "Thử Lại Lần Tới"),
    "恢复上次成功配置": ("Restore Last Good Setup", "Khôi Phục Cấu Hình Tốt Nhất"),
    "备份并清空启用列表": ("Backup & Clear Enabled", "Sao Lưu & Xóa DS Đã Bật"),
    "重置 Mod 启用设置": ("Reset Mod Load List", "Đặt Lại Danh Sách Mod Bật"),
    "将备份当前启用设置，再清空启用列表和加载顺序。安装包、Mod 配置与玩家存档会保留。\n下次重启将不启用任何 Mod，之后可以重新选择。确认继续？": (
        "Backs up current settings, then clears the enabled list & load order. Packages, Mod configs & player saves stay intact.\nNo Mods will load on next restart. Continue?",
        "Sẽ sao lưu rồi xóa danh sách Mod đang bật và thứ tự nạp. Gói cài, cài đặt Mod và save vẫn giữ nguyên.\nLần khởi động tới sẽ không nạp Mod nào. Tiếp tục?",
    ),
    "备份并清空": ("Backup & Clear", "Sao Lưu & Xóa"),
    "启用列表已清空": ("Enabled List Cleared", "Đã Xóa Danh Sách Bật"),
    "恢复失败": ("Recovery Failed", "Khôi Phục Thất Bại"),
    "请重启游戏；本次运行状态保持不变。": ("Please restart the game; current session is unchanged.", "Vui lòng khởi động lại game; phiên hiện tại giữ nguyên."),
    "恢复未完成，请查看诊断。": ("Recovery incomplete. Check diagnostics.", "Khôi phục chưa xong, hãy xem chẩn đoán."),
    "恢复默认顺序": ("Reset Order", "Thứ Tự Mặc Định"),
    "保存顺序": ("Save Order", "Lưu Thứ Tự"),
    "顺序已保存": ("Order Saved", "Đã Lưu Thứ Tự"),
    "请重启游戏后应用加载顺序。": ("Restart the game to apply the new load order.", "Khởi động lại game để áp dụng thứ tự nạp mới."),
    "加载顺序未变化。": ("Load order unchanged.", "Thứ tự nạp không thay đổi."),
    "恢复设置已保存": ("Recovery Saved", "Đã Lưu Khôi Phục"),
    "请重启游戏；本次仍保持安全模式。": ("Restart the game; Safe Mode remains active this session.", "Vui lòng khởi động lại game; phiên này vẫn ở Chế độ An Toàn."),
    "从备份恢复进度": ("Restore Progress Backup", "Khôi Phục Tiến Độ Từ Sao Lưu"),
    "重置 Mod 进度": ("Reset Mod Progress", "Đặt Lại Tiến Độ Mod"),
    "恢复 Mod 进度": ("Restore Mod Progress", "Khôi Phục Tiến Độ Mod"),
    "备份并重置": ("Backup & Reset", "Sao Lưu & Đặt Lại"),
    "恢复": ("Restore", "Khôi Phục"),
    "将先备份原文件，再重置当前账号在此 Mod 中的通关、解锁和收藏。中途战斗存档、其他 Mod 和原版进度保留。": (
        "Backs up first, then resets clears, unlocks & collections for this Mod on your profile. Battle saves, other Mods & base progress stay safe.",
        "Sao lưu trước rồi đặt lại tiến độ vượt màn, mở khóa và sưu tập của Mod này. Save trận dở, Mod khác và bản gốc được giữ nguyên.",
    ),
    "将先保护当前文件，再使用最后有效备份恢复此 Mod 的进度配置。": (
        "Protects current file first, then restores this Mod's progress from the last valid backup.",
        "Bảo vệ tệp hiện tại rồi khôi phục tiến độ Mod này từ bản sao lưu hợp lệ gần nhất.",
    ),
    "账号已改变，请重新选择 Mod 后操作。": ("Profile changed. Reselect the Mod and try again.", "Tài khoản đã đổi, vui lòng chọn lại Mod rồi thao tác."),

    # === Mod Settings UI ===
    "无法打开配置": ("Cannot Open Settings", "Không Mở Được Cài Đặt"),
    "安装包已变化或待删除，请刷新列表后重试。": (
        "Package changed or pending deletion. Refresh the list and retry.",
        "Gói cài đã thay đổi hoặc chờ xóa, hãy làm mới danh sách rồi thử lại.",
    ),
    "安装包待删除，无法修改配置。": ("Package pending deletion; settings locked.", "Gói cài đang chờ xóa, không thể sửa cài đặt."),
    "配置保存在本机，所有游戏账号共用。": (
        "Settings are stored locally and shared across all profiles.",
        "Cài đặt được lưu trên máy và dùng chung cho mọi hồ sơ.",
    ),
    "搜索配置…": ("Search settings...", "Tìm cài đặt..."),
    "只看已修改": ("Modified only", "Chỉ mục đã sửa"),
    "未分组": ("Ungrouped", "Chưa phân nhóm"),
    "没有符合条件的配置项。": ("No matching settings.", "Không có mục cài đặt nào khớp."),
    "没有未保存的修改。": ("No unsaved changes.", "Không có thay đổi chưa lưu."),
    "恢复默认": ("Reset Defaults", "Về Mặc Định"),
    "已恢复默认草稿，保存后生效。": ("Reset to defaults; save to apply.", "Đã đặt lại mặc định, bấm Lưu để áp dụng."),
    "放弃未保存的修改？": ("Discard Unsaved Changes?", "Hủy Thay Đổi Chưa Lưu?"),
    "丢弃修改": ("Discard", "Bỏ Thay Đổi"),
    "继续编辑": ("Keep Editing", "Tiếp Tục Sửa"),
    "配置已保存": ("Settings Saved", "Đã Lưu Cài Đặt"),
    "配置已保存。": ("Settings saved.", "Đã lưu cài đặt."),
    "请重启游戏使配置生效。": ("Restart the game for settings to take effect.", "Khởi động lại game để áp dụng cài đặt."),
    "配置已保存，请重启游戏使配置生效。": ("Settings saved. Restart the game to apply.", "Đã lưu cài đặt, khởi động lại game để áp dụng."),
    "配置已保存，部分设置重启游戏后生效。": ("Settings saved; some require a game restart.", "Đã lưu cài đặt, một số mục cần khởi động lại game."),
    "配置已保存，但 Mod 应用配置时出错，请重启游戏。": ("Settings saved, but applying failed. Please restart the game.", "Đã lưu cài đặt nhưng áp dụng gặp lỗi, hãy khởi động lại game."),
    "影响玩法，联机玩家需要使用一致的配置。": ("Affects gameplay; multiplayer peers must match.", "Ảnh hưởng lối chơi; người chơi đa mạng cần chọn giống nhau."),
    "保存后生效；安装包与运行版本不一致时仍需重启。": ("Applies on save; restart needed if package version changed.", "Áp dụng ngay sau khi lưu; cần khởi động lại nếu khác phiên bản chạy."),
    "保存后，需要重启游戏才能生效。": ("Requires restarting the game after saving.", "Cần khởi động lại game sau khi lưu."),
    "减小": ("Decrease", "Giảm"),
    "增大": ("Increase", "Tăng"),

    # === Mod Tools / Editor Tabs, Trees & Dialogs ===
    "选择一个 Mod 工具开始。": ("Select a Mod tool to begin.", "Chọn một công cụ Mod để bắt đầu."),
    "检查": ("Check", "Kiểm Tra"),
    "发布检查": ("Release Check", "Kiểm Tra Phát Hành"),
    "脚本编译": ("Build Scripts", "Biên Dịch Mã"),
    "引用图": ("Ref Graph", "Sơ Đồ Tham Chiếu"),
    "模板库": ("Templates", "Kho Mẫu"),
    "资源名": ("Resource name", "Tên tài nguyên"),
    "其它": ("Other", "Khác"),
    "差异覆盖": ("Override Diff", "So Sánh Ghi Đè"),
    "测试沙盒": ("Test Sandbox", "Thử Nghiệm Sandbox"),
    "导入向导": ("Import Wizard", "Trình Nhập Tài Nguyên"),
    "多语言": ("Localization", "Đa Ngôn Ngữ"),
    "刷新文本": ("Refresh Text", "Làm Mới Chữ"),
    "保存文本": ("Save Text", "Lưu Chữ"),
    "版本": ("Version", "Phiên Bản"),
    "状态": ("Status", "Trạng Thái"),
    "源资源": ("Source", "Nguồn"),
    "目标资源": ("Target", "Đích"),
    "反向引用": ("Backrefs", "Tham Chiếu Ngược"),
    "覆盖": ("Override", "Ghi Đè"),
    "分类": ("Category", "Phân Loại"),
    "属性": ("Property", "Thuộc Tính"),
    "原版值": ("Vanilla", "Giá Trị Gốc"),
    "Mod 值": ("Mod Value", "Giá Trị Mod"),
    "源文件": ("Source File", "Tệp Nguồn"),
    "目标文件": ("Target File", "Tệp Đích"),
    "简体中文": ("Simplified Chinese", "Tiếng Trung"),
    "英语": ("English", "Tiếng Anh"),
    "断链": ("Broken", "Đứt Liên Kết"),
    "正常": ("Normal", "Thường"),
    "成功": ("Success", "Thành Công"),
    "失败": ("Failed", "Thất Bại"),
    "警告": ("Warning", "Cảnh Báo"),
    "错误": ("Error", "Lỗi"),
    "缺失": ("Missing", "Thiếu"),
    "完整": ("Complete", "Đầy Đủ"),
    "未找到": ("Not Found", "Không Tìm Thấy"),
    "请先打开 Mod 工程。": ("Please open a Mod project first.", "Vui lòng mở một dự án Mod trước."),
    "未发现问题。": ("No issues found.", "Không phát hiện lỗi nào."),
    "未产生诊断。": ("No diagnostics produced.", "Không có chẩn đoán nào."),
    "图片": ("Images", "Hình Ảnh"),
    "音效": ("Audio", "Âm Thanh"),
    "字体": ("Fonts", "Phông Chữ"),
    "场景": ("Scenes", "Cảnh"),
    "脚本": ("Scripts", "Mã Lệnh"),
    "资源": ("Resources", "Tài Nguyên"),
    "节点": ("Nodes", "Nút"),
    "语言": ("Language", "Ngôn Ngữ"),
    "作者": ("Author", "Tác Giả"),
    "描述": ("Description", "Mô Tả"),
    "使用说明": ("Usage Guide", "Hướng Dẫn Dùng"),
    "路径": ("Path", "Đường Dẫn"),
    "工程": ("Project", "Dự Án"),
    "新建 Mod": ("New Mod", "Tạo Mod Mới"),
    "打开 Mod": ("Open Mod", "Mở Mod"),
    "刷新列表": ("Refresh List", "Làm Mới DS"),
    "移除缺失": ("Remove Missing", "Gỡ Mục Thiếu"),
    "最近工程": ("Recent Projects", "Dự Án Gần Đây"),
    "进入工程": ("Open Project", "Vào Dự Án"),
    "还没有最近工程": ("No recent projects yet", "Chưa có dự án gần đây"),
    "未选择工程": ("No project selected", "Chưa chọn dự án"),
    "从左侧新建或打开一个 Mod 工程。": ("Create or open a Mod project from the left.", "Tạo mới hoặc mở một dự án Mod ở bên trái."),
    "选择工程后进入编辑器": ("Select a project to open the editor", "Chọn dự án để mở trình biên tập"),
    "工程文件为 .pvzmodeproject": ("Project file format: .pvzmodeproject", "Định dạng tệp dự án: .pvzmodeproject"),
    "项目设置": ("Project Settings", "Cài Đặt Dự Án"),
    "模组工程": ("Mod Project", "Dự Án Mod"),
    "项目名称": ("Project Name", "Tên Dự Án"),
    "新建 Mod 工程": ("New Mod Project", "Tạo Dự Án Mod Mới"),
    "打开 Mod 工程": ("Open Mod Project", "Mở Dự Án Mod"),
    "选择 Mod 导出位置": ("Select Mod Export Folder", "Chọn Thư Mục Xuất Mod"),
    "文件": ("File", "Tệp"),
    "模组": ("Mod", "Mod"),
    "主要": ("Main", "Chính"),
    "扩展": ("Extensions", "Mở Rộng"),
    "编辑器": ("Editor", "Trình Sửa"),
    "输出": ("Output", "Đầu Ra"),
    "文件系统": ("File System", "Hệ Thống Tệp"),
    "二维场景": ("2D Scene", "Cảnh 2D"),
    "蓝图": ("Blueprint", "Bản Vẽ"),
    "问题": ("Problems", "Vấn Đề"),
    "运行主场景": ("Run Main Scene", "Chạy Cảnh Chính"),
    "当前 2D 场景": ("Current 2D Scene", "Cảnh 2D Hiện Tại"),
    "停止运行": ("Stop", "Dừng Chạy"),
    "暂停运行": ("Pause", "Tạm Dừng"),
    "继续运行": ("Resume", "Tiếp Tục"),
    "加载完成": ("Loaded", "Tải Xong"),
    "Mod 编辑器已加载": ("Mod Editor loaded", "Đã tải Trình Tạo Mod"),
    "Android 上的 Mod 状态修改将在重启游戏后生效": (
        "Mod state changes on Android take effect after restarting the game.",
        "Thay đổi trạng thái Mod trên Android có hiệu lực sau khi khởi động lại game.",
    ),
    "处理中": ("Processing", "Đang Xử Lý"),
    "请稍候...": ("Please wait...", "Vui lòng chờ..."),
    "快速打开": ("Quick Open", "Mở Nhanh"),
    "搜索文件...": ("Search files...", "Tìm tệp..."),
    "关于": ("About", "Giới Thiệu"),
    "删除确认": ("Confirm Delete", "Xác Nhận Xóa"),
    "创建文件夹": ("New Folder", "Tạo Thư Mục"),
    "输入名称": ("Enter name", "Nhập tên"),
    "浏览...": ("Browse...", "Duyệt..."),
    "新建脚本": ("New Script", "Tạo Mã Mới"),
    "新建蓝图": ("New Blueprint", "Tạo Bản Vẽ Mới"),
    "创建资源": ("Create Resource", "Tạo Tài Nguyên"),
    "选择模板后可以预览并创建。": ("Select a template to preview and create.", "Chọn mẫu để xem trước và tạo mới."),
    "运行引用图后显示资源引用、反向引用和断链。": ("Run Ref Graph to inspect references, backrefs & broken links.", "Chạy Sơ Đồ Tham Chiếu để xem liên kết tài nguyên và lỗi đứt gãy."),
    "检查缺资源、无效 UID、脚本编译、蓝图生成、重复 key、依赖和覆盖冲突。": (
        "Checks missing assets, invalid UIDs, C# builds, blueprints, duplicate keys, dependencies & override conflicts.",
        "Kiểm tra thiếu tài nguyên, UID sai, biên dịch C#, bản vẽ, trùng khóa, phụ thuộc và xung đột ghi đè.",
    ),
    "本地资源路径；多个路径用换行或分号分隔": (
        "Local file path(s); separate multiple paths with newline or semicolon",
        "Đường dẫn tệp cục bộ; tách nhiều đường dẫn bằng xuống dòng hoặc dấu chấm phẩy",
    ),
    "导入图片、动画、音频后会自动复制到 Mod 目录并更新 mod.json。": (
        "Imported images, animations & audio are copied into your Mod folder and registered in mod.json.",
        "Ảnh, hoạt ảnh và âm thanh nhập vào sẽ tự sao chép vào thư mục Mod và cập nhật mod.json.",
    ),
    "多语言总表会显示缺失翻译，并保存到 Localization/*.csv。": (
        "Localization table highlights missing translations and saves to Localization/*.csv.",
        "Bảng đa ngôn ngữ hiển thị phần dịch còn thiếu và lưu vào Localization/*.csv.",
    ),
    "选择差异覆盖后显示覆盖项。": ("Open Override Diff to view overridden entries.", "Mở So Sánh Ghi Đè để xem các mục bị ghi đè."),

    # === Multiplayer / Online Lobby / Battle Fail / Network Errors ===
    "创建或加入房间开始联机": ("Create or join a room to play online", "Tạo hoặc tham gia phòng để chơi trực tuyến"),
    "输入房主的IP地址": ("Enter the host's IP address", "Nhập địa chỉ IP của chủ phòng"),
    "正在连接并验证房间…（可取消）": ("Connecting and verifying room… (Cancellable)", "Đang kết nối và xác thực phòng… (Có thể hủy)"),
    "游戏结束\n等待房主操作...": ("Game Over\nWaiting for host...", "Trò chơi kết thúc\nĐang chờ chủ phòng..."),
    "[center]游戏结束\n等待房主操作...[/center]": ("[center]Game Over\nWaiting for host...[/center]", "[center]Trò chơi kết thúc\nĐang chờ chủ phòng...[/center]"),
    "版本不一致，无法连接": ("Version mismatch — cannot connect", "Phiên bản không khớp, không thể kết nối"),
    "关卡选择变化，请重新确认。": ("Level selection changed. Please confirm again.", "Lựa chọn màn chơi đã đổi, vui lòng xác nhận lại."),
    "配置确认已重置，请重新开始。": ("Config confirmation reset. Please start again.", "Xác nhận cấu hình đã đặt lại, vui lòng bắt đầu lại."),
    "已确认的 Mod 关卡配置缺失。": ("Confirmed Mod level config is missing.", "Thiếu cấu hình màn Mod đã xác nhận."),
    "已确认的 Mod 关卡配置类型不一致。": ("Confirmed Mod level config type mismatch.", "Loại cấu hình màn Mod đã xác nhận không khớp."),
    "开战配置与已确认的关卡身份不一致。": ("Match config does not match confirmed level ID.", "Cấu hình vào trận không khớp với màn chơi đã xác nhận."),
    "场景切换未被受理，请退出后重新加入。": ("Scene transition rejected. Please leave and rejoin.", "Chuyển cảnh không được chấp nhận, hãy thoát và vào lại."),
    "Mod 选关身份与配置不一致。": ("Mod level identity does not match config.", "Danh tính màn Mod không khớp với cấu hình."),
    "本次开战已取消，请重新开始确认。": ("Match start cancelled. Please confirm again.", "Đã hủy bắt đầu trận, vui lòng xác nhận lại."),
    "关卡配置不可用。": ("Level configuration is unavailable.", "Cấu hình màn chơi không khả dụng."),
    "成员、关卡配置或 Mod 环境已变化，请重新确认。": ("Members, level config, or Mod setup changed. Please confirm again.", "Thành viên, cấu hình màn hoặc Mod đã thay đổi, vui lòng xác nhận lại."),
    "Mod 环境确认超时，未开始战斗。": ("Mod environment check timed out. Match not started.", "Quá thời gian xác nhận môi trường Mod, chưa bắt đầu trận."),
    "本次开战已取消。": ("Match start cancelled.", "Đã hủy bắt đầu trận đấu."),
    "快照或确认字段无效": ("Invalid snapshot or confirmation data", "Dữ liệu ảnh chụp hoặc xác nhận không hợp lệ"),
    "Mod 配置字段缺失或格式无效。": ("Mod config field missing or invalid.", "Thiếu trường cấu hình Mod hoặc định dạng sai."),
    "Mod 环境正在改变，请重试。": ("Mod environment is changing. Please retry.", "Môi trường Mod đang thay đổi, vui lòng thử lại."),
    "关卡身份缺失或格式无效。": ("Level identity missing or invalid.", "Thiếu hoặc sai định dạng danh tính màn chơi."),
    "关卡身份与实际配置名称不一致。": ("Level identity does not match config name.", "Danh tính màn chơi không khớp với tên cấu hình."),
    "晚加入确认已取消或超时。": ("Late-join confirmation cancelled or timed out.", "Xác nhận vào muộn đã bị hủy hoặc hết thời gian."),
    "联机场景加载超时，会话已结束。": ("Multiplayer scene load timed out. Session ended.", "Quá thời gian tải màn chơi mạng, phiên đã kết thúc."),
    "联机 Mod 环境意外变化，已终止本次会话。": ("Multiplayer Mod setup changed unexpectedly. Session terminated.", "Môi trường Mod thay đổi đột ngột, phiên đấu mạng đã kết thúc."),
    "Mod 环境变化，请重新确认。": ("Mod environment changed. Please confirm again.", "Môi trường Mod đã thay đổi, vui lòng xác nhận lại."),
    "等待开战超时，请由主机重新发起确认。": ("Timed out waiting for match start. Host must re-initiate.", "Quá thời gian chờ bắt đầu trận, chủ phòng cần xác nhận lại."),
    "房间成员变化，请重新确认。": ("Room members changed. Please confirm again.", "Thành viên trong phòng thay đổi, vui lòng xác nhận lại."),
    "成员已断线。": ("A player disconnected.", "Có thành viên đã mất kết nối."),
    "会话或战斗已结束。": ("Session or battle has ended.", "Phiên chơi hoặc trận đấu đã kết thúc."),
    "使用此功能需更新至最新版本": ("Please update to the latest version to use this feature", "Cần cập nhật phiên bản mới nhất để dùng tính năng này"),
    "敬请期待": ("Coming Soon", "Sắp Ra Mắt"),
    "点击查看": ("Tap to view", "Chạm để xem"),

    # === Star Exchange & Online Exchange DialogBoxTips (plain + BBCode-safe) ===
    "您的星星不足": ("Not enough Stars", "Bạn không đủ Sao"),
    "您成功兑换该植物": ("Plant redeemed successfully!", "Đổi cây thành công!"),
    "您已经兑换该植物": ("You have already redeemed this plant", "Bạn đã đổi cây này rồi"),
    "成功兑换": ("Redeemed successfully!", "Đổi thành công!"),
    "您的水晶不足": ("Not enough Crystals", "Bạn không đủ Pha Lê"),
    "是否退出房间？": ("Leave this room?", "Bạn có muốn rời phòng?"),
}

# Add exact multi-line Help dialog string from XWModToolsPanel.OpenPlayerHelp()
HELP_MOB_ZH = (
    "1. 下载作者提供的 .pmod 文件，无需解压。\n"
    "2. 在文件管理器中选择该文件，用本游戏打开；也可使用管理页的安装按钮。\n"
    "3. 确认安装并启用；如果需要其他 Mod，按提示补齐。\n"
    "4. 点击“重启并应用”。重启后选中 Mod，查看“怎么玩”或点击“开始游玩”。\n\n"
    "有些 Mod 会修改已有玩法，没有独立关卡入口；具体用法请查看作者说明。"
)
NEW_ENTRIES[HELP_MOB_ZH] = (
    "1. Download the author's .pmod file (no need to extract).\n"
    "2. Open it with this game from your file manager, or tap 'Install Mod' here.\n"
    "3. Confirm install & enable; add any required dependencies if prompted.\n"
    "4. Tap 'Restart & Apply'. After restart, pick the Mod to read 'How to Play' or tap 'Play Now'.\n\n"
    "Some Mods modify existing gameplay without a separate level menu; check the author's notes.",
    "1. Tải tệp .pmod từ tác giả (không cần giải nén).\n"
    "2. Mở tệp bằng game từ trình quản lý tệp, hoặc bấm nút 'Cài Đặt Mod' tại đây.\n"
    "3. Xác nhận cài và bật; bổ sung các Mod phụ thuộc nếu được nhắc.\n"
    "4. Bấm 'Khởi Động Lại & Áp Dụng'. Sau khi mở lại, chọn Mod để xem 'Cách Chơi' hoặc bấm 'Bắt Đầu Chơi'.\n\n"
    "Một số Mod sửa lối chơi có sẵn và không có mục màn riêng; hãy xem mô tả của tác giả.",
)
HELP_PC_ZH = HELP_MOB_ZH.replace(
    "2. 在文件管理器中选择该文件，用本游戏打开；也可使用管理页的安装按钮。\n",
    "2. 点击“安装 Mod”，选择下载好的文件。\n",
)
NEW_ENTRIES[HELP_PC_ZH] = (
    NEW_ENTRIES[HELP_MOB_ZH][0].replace(
        "2. Open it with this game from your file manager, or tap 'Install Mod' here.\n",
        "2. Tap 'Install Mod' and select the downloaded file.\n",
    ),
    NEW_ENTRIES[HELP_MOB_ZH][1].replace(
        "2. Mở tệp bằng game từ trình quản lý tệp, hoặc bấm nút 'Cài Đặt Mod' tại đây.\n",
        "2. Bấm 'Cài Đặt Mod' và chọn tệp đã tải về.\n",
    ),
)

en_map = json.load(open(EN_PATH, encoding="utf-8"))
vi_map = json.load(open(VI_PATH, encoding="utf-8"))

added = 0
updated = 0
for zh, (en, vi) in NEW_ENTRIES.items():
    if zh not in en_map:
        added += 1
    elif en_map[zh] != en or vi_map.get(zh) != vi:
        updated += 1
    en_map[zh] = en
    vi_map[zh] = vi

# Also shorten Options labels so checkboxes never clip them
fixed_opt = 0
for k, v in list(vi_map.items()):
    if v == "Giao Diện Mới":
        vi_map[k] = "UI Mới"
        fixed_opt += 1
    elif v == "Giao Diện Ngang":
        vi_map[k] = "UI Ngang"
        fixed_opt += 1
if "横板UI" in en_map:
    en_map["横板UI"] = "Wide UI"
    vi_map["横板UI"] = "UI Ngang"

json.dump(en_map, open(EN_PATH, "w", encoding="utf-8"), ensure_ascii=False, indent=2)
json.dump(vi_map, open(VI_PATH, "w", encoding="utf-8"), ensure_ascii=False, indent=2)
print(f"Merged translations: +{added} new, {updated} updated, {fixed_opt} Options label shortened -> total EN={len(en_map)}, VI={len(vi_map)}")
