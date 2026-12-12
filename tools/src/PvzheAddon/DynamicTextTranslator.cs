using System;
using System.Text.RegularExpressions;

namespace PvzheAddon
{
    /// <summary>
    /// Handles all dynamic/interpolated C# Chinese UI strings (Calendar months, Daily Challenge,
    /// Mod Manager, Level Editor, Online Levels, Arena, Quiz, Sandbox, Zen Garden, Costs/Cooldowns,
    /// Loading overlays, Multiplayer) cleanly for English ("en") and Vietnamese ("vi").
    /// </summary>
    public static class DynamicTextTranslator
    {
        private readonly struct Rule
        {
            public readonly Regex Pattern;
            public readonly string En;
            public readonly string Vi;
            public Rule(string pattern, string en, string vi)
            {
                Pattern = new Regex(pattern, RegexOptions.Compiled);
                En = en;
                Vi = vi;
            }
        }

        private static readonly Rule[] Rules = new Rule[]
        {
            // InformationPanel
            new Rule(@"\[color=ab5e57\]花费[:：]\s*([^\[]+)\[/color\]", "[color=ab5e57]Cost: $1[/color]", "[color=ab5e57]Giá: $1[/color]"),
            new Rule(@"\[color=ab5e57\]冷却时间[:：]\s*([^\[]+)\[/color\]", "[color=ab5e57]Cooldown: $1s[/color]", "[color=ab5e57]Hồi chiêu: $1s[/color]"),
            new Rule(@"\[color=red\]获取方式\[/color\][:：](.*)", "[color=red]Unlock[/color]: $1", "[color=red]Cách mở[/color]: $1"),
            new Rule(@"花费[:：]\s*([^\[\s]+)", "Cost: $1", "Giá: $1"),
            new Rule(@"冷却时间[:：]\s*([^\[\s]+)", "Cooldown: $1s", "Hồi chiêu: $1s"),

            // Loading & Scene transitions
            new Rule(@"^正在准备加载(.*)$", "Preparing$1", "Đang chuẩn bị tải$1"),
            new Rule(@"^正在加载场景(.*)$", "Loading scene$1", "Đang tải màn chơi$1"),
            new Rule(@"^正在初始化关卡(.*)$", "Initializing level$1", "Đang khởi tạo màn chơi$1"),
            new Rule(@"^正在加载关卡角色资源(.*)$", "Loading unit assets$1", "Đang tải tài nguyên nhân vật$1"),
            new Rule(@"^正在准备战斗资源(.*)$", "Preparing battle assets$1", "Đang chuẩn bị tài nguyên chiến đấu$1"),
            new Rule(@"^正在准备存档关卡(.*)$", "Preparing saved level$1", "Đang chuẩn bị màn đã lưu$1"),
            new Rule(@"^正在读取存档(.*)$", "Reading save data$1", "Đang đọc dữ liệu lưu$1"),
            new Rule(@"^正在进入关卡(.*)$", "Entering level$1", "Đang vào màn chơi$1"),
            new Rule(@"^正在准备沙盒(.*)$", "Preparing sandbox$1", "Đang chuẩn bị sandbox$1"),
            new Rule(@"^正在准备(.*)$", "Preparing$1", "Đang chuẩn bị$1"),
            new Rule(@"^正在加载地图(.*)$", "Loading maps$1", "Đang tải bản đồ$1"),
            new Rule(@"^正在加载战场(.*)$", "Loading battlefield$1", "Đang tải chiến trường$1"),
            new Rule(@"^正在加载角色卡(.*)$", "Loading unit cards$1", "Đang tải thẻ nhân vật$1"),
            new Rule(@"^正在加载关卡(.*)$", "Loading level$1", "Đang tải màn chơi$1"),
            new Rule(@"^正在加载\s*Mod(.*)$", "Loading Mods$1", "Đang tải Mod$1"),
            new Rule(@"^正在加载(.*)$", "Loading$1", "Đang tải$1"),
            new Rule(@"^关卡正在加载中(.*)$", "Level is loading$1", "Đang tải màn chơi$1"),
            new Rule(@"^加载中([\s\.。…]*)$", "Loading$1", "Đang tải$1"),
            new Rule(@"加载中.*", "Loading...", "Đang tải..."),

            // Daily Challenge Calendar months (Calendar.cs: "{year}/{_GetMonthName(month)} ")
            new Rule(@"^(\d+)/十二月$", "Dec $1", "Thg 12 / $1"),
            new Rule(@"^(\d+)/十一月$", "Nov $1", "Thg 11 / $1"),
            new Rule(@"^(\d+)/十月$", "Oct $1", "Thg 10 / $1"),
            new Rule(@"^(\d+)/九月$", "Sep $1", "Thg 9 / $1"),
            new Rule(@"^(\d+)/八月$", "Aug $1", "Thg 8 / $1"),
            new Rule(@"^(\d+)/七月$", "Jul $1", "Thg 7 / $1"),
            new Rule(@"^(\d+)/六月$", "Jun $1", "Thg 6 / $1"),
            new Rule(@"^(\d+)/五月$", "May $1", "Thg 5 / $1"),
            new Rule(@"^(\d+)/四月$", "Apr $1", "Thg 4 / $1"),
            new Rule(@"^(\d+)/三月$", "Mar $1", "Thg 3 / $1"),
            new Rule(@"^(\d+)/二月$", "Feb $1", "Thg 2 / $1"),
            new Rule(@"^(\d+)/一月$", "Jan $1", "Thg 1 / $1"),

            // Daily Challenge
            new Rule(@"^当天还需要通过\[color=red\](\d+)\[/color\]关$", "Clear [color=red]$1[/color] more level(s) today", "Cần vượt thêm [color=red]$1[/color] màn hôm nay"),
            new Rule(@"^本月已完成挑战\[color=red\](\d+)\[/color\]天$", "Cleared [color=red]$1[/color] day(s) this month", "Hoàn thành [color=red]$1[/color] ngày/tháng"),
            new Rule(@"^(\d+)/(\d+)月奖励$", "$1/$2 Rewards", "Quà tháng $2/$1"),
            new Rule(@"^累计完成(\d+)天挑战获得$", "Clear $1 challenge days", "Hoàn thành $1 ngày thử thách"),
            new Rule(@"^难度[:：]\s*挑战$", "Difficulty: Challenge", "Độ khó: Thử thách"),
            new Rule(@"^难度[:：]\s*普通$", "Difficulty: Normal", "Độ khó: Thường"),
            new Rule(@"^难度[:：]\s*休闲$", "Difficulty: Casual", "Độ khó: Thư giãn"),
            new Rule(@"^类型[:：]\s*预选卡$", "Type: Pre-picked", "Loại: Bộ thẻ sẵn"),
            new Rule(@"^类型[:：]\s*自选卡$", "Type: Custom Deck", "Loại: Tự chọn thẻ"),
            new Rule(@"^类型[:：]\s*半自选卡$", "Type: Semi-Custom", "Loại: Bán tự chọn"),
            new Rule(@"^类型[:：]\s*传送带$", "Type: Conveyor", "Loại: Băng chuyền"),
            new Rule(@"^类型[:：]\s*未知$", "Type: Unknown", "Loại: Chưa rõ"),
            new Rule(@"^类型[:：]\s*(.+)$", "Type: $1", "Loại: $1"),
            new Rule(@"^奖励[:：]\s*Coin\s+(\d+)$", "Reward: $1 Coins", "Thưởng: $1 Xu"),
            new Rule(@"^奖励[:：]\s*Crystal\s+(\d+)$", "Reward: $1 Crystals", "Thưởng: $1 Pha Lê"),
            new Rule(@"^奖励[:：]\s*未知$", "Reward: Unknown", "Thưởng: Chưa rõ"),
            new Rule(@"^奖励[:：]\s*(.+)$", "Reward: $1", "Thưởng: $1"),
            new Rule(@"^已选择[:：]\s*(.+)$", "Selected: $1", "Đã chọn: $1"),
            new Rule(@"^无法开始下载关卡（(.+)）$", "Download failed ($1)", "Không thể tải màn ($1)"),
            new Rule(@"^获取关卡失败（HTTP (\d+)）$", "Failed to fetch level (HTTP $1)", "Lấy màn thất bại (HTTP $1)"),

            // Level cards & battle HUD difficulty suffix
            new Rule(@"关卡([0-9A-Za-z\-]+)", "Level $1", "Màn $1"),
            new Rule(@"^关卡(.+)$", "Level $1", "Màn $1"),
            new Rule(@"^(.*?)[\s·]*(?:难度|Difficulty|Độ khó)[:：]\s*正常$", "$1 · Normal", "$1 · Độ khó: Thường"),
            new Rule(@"^(.*?)[\s·]*(?:难度|Difficulty|Độ khó)[:：]\s*简单$", "$1 · Easy", "$1 · Độ khó: Dễ"),
            new Rule(@"^(.*?)[\s·]*(?:难度|Difficulty|Độ khó)[:：]\s*困难$", "$1 · Hard", "$1 · Độ khó: Khó"),
            new Rule(@"^(.*?)[\s·]*(?:难度|Difficulty|Độ khó)[:：]\s*休闲$", "$1 · Casual", "$1 · Độ khó: Thư giãn"),
            new Rule(@"^(.*?)[\s·]*(?:难度|Difficulty|Độ khó)[:：]\s*极难$", "$1 · Extreme", "$1 · Độ khó: Cực khó"),
            new Rule(@"^(.*?)[\s·]*(?:难度|Difficulty|Độ khó)[:：]\s*极限$", "$1 · Ultimate", "$1 · Độ khó: Cực hạn"),
            new Rule(@"^(.*?)[\s·]*(?:难度|Difficulty|Độ khó)[:：]\s*噩梦$", "$1 · Nightmare", "$1 · Độ khó: Ác mộng"),

            // MainMenu & Options
            new Rule(@"^当前版本[:：](.+)$", "Version: $1", "Phiên bản: $1"),
            new Rule(@"^最新版本[:：](.+?)\(点此跳转更新\)$", "Latest: $1 (Tap to update)", "Mới nhất: $1 (Chạm để cập nhật)"),
            new Rule(@"^动画帧率[:：](\d+)（当前(\d+)）$", "Anim FPS: $1 (Now $2)", "FPS hoạt ảnh: $1 (Hiện $2)"),
            new Rule(@"^动画帧率[:：](.+)$", "Anim FPS: $1", "FPS hoạt ảnh: $1"),
            new Rule(@"^果冻弹性强度[:：](.+)$", "Jelly Bounce: $1", "Độ nảy thạch: $1"),

            // Pagination (Shop, OnlineLevel, DailyChallenge, ModEditor)
            new Rule(@"^第\s*(\d+)\s*页[，,]\s*共\s*(\d+)\s*页$", "Page $1 / $2", "Trang $1 / $2"),
            new Rule(@"^第\s*(\d+)\s*/\s*(\d+)\s*页\s*·\s*(.+)$", "Page $1/$2 · $3", "Trang $1/$2 · $3"),
            new Rule(@"^第\s*(\d+)\s*/\s*(\d+)\s*页$", "Page $1 / $2", "Trang $1 / $2"),

            // Survival / IZM2 rounds
            new Rule(@"^(\d+)轮完成$", "$1 Round(s) Cleared", "Đã qua $1 vòng"),

            // Quiz / BetPanel
            new Rule(@"^金币倍数[：:](\d+)倍$", "Coin Multiplier: $1x", "Hệ số xu: x$1"),
            new Rule(@"^(\d+)\s*金币$", "$1 Coins", "$1 Xu"),
            new Rule(@"^(\d+)行\s*[：:]$", "Lane $1:", "Hàng $1:"),
            new Rule(@"^第(\d+)行:不结算$", "Lane $1: Void", "Hàng $1: Không tính"),
            new Rule(@"^第(\d+)行:判断成功 结算:(\d+)金币$", "Lane $1: Correct! +$2 Coins", "Hàng $1: Đoán đúng! +$2 Xu"),
            new Rule(@"^第(\d+)行:判断失败 结算:-(\d+)金币$", "Lane $1: Wrong! -$2 Coins", "Hàng $1: Đoán sai! -$2 Xu"),
            new Rule(@"\[center\]\[font_size=24\]您的金币不足\[/font_size\]\[/center\]\n\[center\]\[font_size=24\]至少需要(\d+)金币\[/font_size\]\[/center\]",
                     "[center][font_size=24]Not Enough Coins[/font_size][/center]\n[center][font_size=24]Need at least $1 Coins[/font_size][/center]",
                     "[center][font_size=24]Không Đủ Xu[/font_size][/center]\n[center][font_size=24]Cần tối thiểu $1 Xu[/font_size][/center]"),
            new Rule(@"\[center\]\[font_size=24\]是否使用(\d+)金币入场\[/font_size\]\[/center\]",
                     "[center][font_size=24]Spend $1 Coins to enter?[/font_size][/center]",
                     "[center][font_size=24]Dùng $1 Xu để vào màn?[/font_size][/center]"),
            new Rule(@"^总结算:\((.+)\)x(\d+)=([^\n]+)\n扣除(\d+)金币$",
                     "Total: ($1)x$2=$3\nDeducted $4 Coins",
                     "Tổng kết: ($1)x$2=$3\nTrừ $4 Xu"),
            new Rule(@"^总结算:\((.+)\)x(\d+)=([^\n]+)\n获得(\d+)金币\n返还(\d+)金币$",
                     "Total: ($1)x$2=$3\nWon $4 Coins\nRefunded $5 Coins",
                     "Tổng kết: ($1)x$2=$3\nThắng $4 Xu\nHoàn lại $5 Xu"),
            new Rule(@"^总结算:\((.+)\)x(\d+)=([^\n]+)\n返还(\d+)金币$",
                     "Total: ($1)x$2=$3\nRefunded $4 Coins",
                     "Tổng kết: ($1)x$2=$3\nHoàn lại $4 Xu"),

            // LevelEditor / OnlineLevel / Arena
            new Rule(@"^胜场[:：](\d+)$", "Wins: $1", "Số trận thắng: $1"),
            new Rule(@"^奖池[：:](\d+)金币\+随机皮肤\*(\d+)$", "Prize Pool: $1 Coins + $2 Random Skin(s)", "Quỹ thưởng: $1 Xu + $2 Trang phục"),
            new Rule(@"^奖池[：:](\d+)金币$", "Prize Pool: $1 Coins", "Quỹ thưởng: $1 Xu"),
            new Rule(@"^关卡ID[:：](.+)$", "Level ID: $1", "ID màn: $1"),
            new Rule(@"^游玩次数[:：](.+)$", "Plays: $1", "Lượt chơi: $1"),
            new Rule(@"^通关率[:：](.+)$", "Clear Rate: $1", "Tỉ lệ thắng: $1"),
            new Rule(@"^上传日期[:：]\s*(.+)$", "Uploaded: $1", "Ngày đăng: $1"),
            new Rule(@"^标签[:：]\s*\[color=#00ff00\]官方推荐\[/color\](.*)$", "Tags: [color=#00ff00]Featured[/color]$1", "Thẻ: [color=#00ff00]Đề xuất[/color]$1"),
            new Rule(@"^标签[:：]\s*无$", "Tags: None", "Thẻ: Không"),
            new Rule(@"^标签[:：]\s*(.*)$", "Tags: $1", "Thẻ: $1"),
            new Rule(@"^简介[:：](.*)$", "Info: $1", "Mô tả: $1"),
            new Rule(@"^作者[:：](.*)$", "Author: $1", "Tác giả: $1"),
            new Rule(@"^赞\n(\d+)$", "Like\n$1", "Thích\n$1"),
            new Rule(@"^踩\n(\d+)$", "Dislike\n$1", "Chê\n$1"),
            new Rule(@"^当前波[:：](\d+)$", "Wave: $1", "Đợt: $1"),
            new Rule(@"^编辑第(\d+)行$", "Edit Lane $1", "Sửa hàng $1"),
            new Rule(@"^当前(.+)$", "Current: $1", "Hiện tại: $1"),
            new Rule(@"^你已获得(.+?)的皮肤:(.+?),为你转化为(\d+)金币$",
                     "Already own $1 skin: $2 — converted to $3 Coins",
                     "Đã có trang phục $2 của $1 — quy đổi thành $3 Xu"),
            new Rule(@"^你已获得(.+?),为你转化为(\d+)金币$",
                     "Already own $1. Received $2 coins instead.",
                     "Đã có $1. Nhận $2 xu thay thế."),
            new Rule(@"^你已获得(.+?),为你转化为(\d+)在线水晶$",
                     "Already own $1 — converted to $2 Online Crystals",
                     "Đã sở hữu $1 — quy đổi thành $2 Pha Lê"),
            new Rule(@"^(.+?)，您一共完成(\d+)个关卡\n([\s\S]*)$",
                     "$1, you cleared $2 level(s)\n$3",
                     "$1, bạn đã vượt tổng cộng $2 màn\n$3"),

            // Almanac Mechanics
            new Rule(@"^机制—伤害类型$", "Mechanics — Damage Types", "Cơ chế — Loại Sát Thương"),
            new Rule(@"^机制—护甲与防御$", "Mechanics — Armor & Defense", "Cơ chế — Giáp & Phòng Thủ"),
            new Rule(@"^机制—状态效果$", "Mechanics — Status Effects", "Cơ chế — Hiệu Ứng Trạng Thái"),
            new Rule(@"^机制—地形与种植$", "Mechanics — Terrain & Planting", "Cơ chế — Địa Hình & Trồng Cây"),
            new Rule(@"^机制—关卡规则$", "Mechanics — Level Rules", "Cơ chế — Luật Màn Chơi"),
            new Rule(@"^机制—其他机制$", "Mechanics — Other Mechanics", "Cơ chế — Cơ Chế Khác"),
            new Rule(@"^机制—(.+)$", "Mechanics — $1", "Cơ chế — $1"),
            new Rule(@"^普通伤害\s*·\s*命中演示$", "Normal Damage · Hit Demo", "Sát Thương Thường · Minh Họa"),
            new Rule(@"^火焰伤害\s*·\s*命中演示$", "Fire Damage · Hit Demo", "Sát Thương Lửa · Minh Họa"),
            new Rule(@"^(.+?)\s*·\s*命中演示$", "$1 · Hit Demo", "$1 · Minh Họa"),

            // Sandbox
            new Rule(@"^显示\s*(\d+)\s*/\s*(\d+)\s*张角色卡$", "Showing $1 / $2 cards", "Hiển thị $1 / $2 thẻ"),
            new Rule(@"^布阵中\s*·\s*红\s*(\d+)\s*/\s*蓝\s*(\d+)\s*·\s*(.+)$", "Setup · Red $1 / Blue $2 · $3", "Dàn trận · Đỏ $1 / Xanh $2 · $3"),
            new Rule(@"^交战中\s*·\s*红\s*(\d+)\s*/\s*蓝\s*(\d+)\s*·\s*(.+)$", "Battle · Red $1 / Blue $2 · $3", "Đang đấu · Đỏ $1 / Xanh $2 · $3"),
            new Rule(@"^已暂停\s*·\s*红\s*(\d+)\s*/\s*蓝\s*(\d+)\s*·\s*(.+)$", "Paused · Red $1 / Blue $2 · $3", "Tạm dừng · Đỏ $1 / Xanh $2 · $3"),
            new Rule(@"^正在重建\s*·\s*红\s*(\d+)\s*/\s*蓝\s*(\d+)\s*·\s*(.+)$", "Rebuilding · Red $1 / Blue $2 · $3", "Đang tạo lại · Đỏ $1 / Xanh $2 · $3"),
            new Rule(@"^(.+?)\s*·\s*红\s*(\d+)\s*/\s*蓝\s*(\d+)\s*·\s*(.+)$", "$1 · Red $2 / Blue $3 · $4", "$1 · Đỏ $2 / Xanh $3 · $4"),
            new Rule(@"^(.+?)\n红队\s*·\s*第\s*(\d+)\s*行\n生命\s*([0-9.,]+)\s*/\s*([0-9.,]+)$", "$1\nRed Team · Lane $2\nHP $3 / $4", "$1\nĐội Đỏ · Hàng $2\nMáu $3 / $4"),
            new Rule(@"^(.+?)\n蓝队\s*·\s*第\s*(\d+)\s*行\n生命\s*([0-9.,]+)\s*/\s*([0-9.,]+)$", "$1\nBlue Team · Lane $2\nHP $3 / $4", "$1\nĐội Xanh · Hàng $2\nMáu $3 / $4"),
            new Rule(@"^(.+?)\s*·\s*第\s*(\d+)\s*行\n生命\s*([0-9.,]+)\s*/\s*([0-9.,]+)$", "$1 · Lane $2\nHP $3 / $4", "$1 · Hàng $2\nMáu $3 / $4"),
            new Rule(@"^无法放置角色[:：]\s*(.+)$", "Cannot place unit: $1", "Không thể đặt đơn vị: $1"),
            new Rule(@"^操作失败[:：]\s*(.+)$", "Action failed: $1", "Thao tác thất bại: $1"),
            new Rule(@"^沙盒初始化失败[:：]\s*(.+)$", "Sandbox init failed: $1", "Khởi tạo sandbox lỗi: $1"),
            new Rule(@"^开战方案已保存[:：]\s*(.+)$", "Preset saved: $1", "Đã lưu đội hình: $1"),
            new Rule(@"^保存失败[:：]\s*(.+)$", "Save failed: $1", "Lưu thất bại: $1"),
            new Rule(@"^未收录[:：]\s*(.+)$", "Not captured: $1", "Chưa lưu: $1"),
            new Rule(@"^红\s*·\s*(.+)$", "Red · $1", "Đỏ · $1"),
            new Rule(@"^蓝\s*·\s*(.+)$", "Blue · $1", "Xanh · $1"),

            // Mod Management (XWModToolsPanel, XWModManager, XWModInstallChoices, XWModSettings, XWModUpdateListView)
            new Rule(@"^已安装\s*(\d+)\s+当前运行\s*(\d+)\s+下次启用\s*(\d+)$", "Installed $1   Running $2   Next $3", "Đã cài $1   Đang chạy $2   Lần sau $3"),
            new Rule(@"^显示\s*(\d+)/(\d+)$", "Showing $1/$2", "Hiển thị $1/$2"),
            new Rule(@"^待应用\s*(\d+)\s*项$", "$1 pending", "Chờ áp dụng $1 mục"),
            new Rule(@"^有新版本（(\d+)）$", "Updates ($1)", "Bản mới ($1)"),
            new Rule(@"^共\s*(\d+)\s*项更新$", "$1 update(s)", "Tổng $1 bản cập nhật"),
            new Rule(@"^已修改\s*(\d+)\s*项，尚未保存。$", "$1 unsaved change(s).", "Đã sửa $1 mục chưa lưu."),
            new Rule(@"^已修改\s*(\d+)\s*项，尚未保存。\s*(\d+)\s*项需要修正。$", "$1 unsaved change(s), $2 error(s) to fix.", "Đã sửa $1 mục chưa lưu, $2 lỗi cần sửa."),
            new Rule(@"^有\s*(\d+)\s*项修改尚未保存。$", "$1 change(s) have not been saved.", "Có $1 thay đổi chưa được lưu."),
            new Rule(@"^已选\s*(\d+)\s*项，允许\s*(\d+)\s*至\s*(\d+)\s*项$", "Selected $1 (allowed $2–$3)", "Đã chọn $1 mục (cho phép $2–$3)"),
            new Rule(@"^请选择\s*(\d+)\s*至\s*(\d+)\s*项。$", "Select between $1 and $2 items.", "Vui lòng chọn từ $1 đến $2 mục."),
            new Rule(@"^(.+?)\s*·\s*配置$", "$1 · Settings", "$1 · Cài Đặt"),
            new Rule(@"^安装版本[:：](.+?)\s+运行版本[:：](.+)$", "Installed: $1   Running: $2", "Bản cài: $1   Đang chạy: $2"),
            new Rule(@"^运行内容[:：](.+)$", "Content: $1", "Nội dung chạy: $1"),
            new Rule(@"^安装目录[:：](.+)$", "Install Folder: $1", "Thư mục cài: $1"),
            new Rule(@"^运行环境[:：](.+)$", "Runtime: $1", "Môi trường chạy: $1"),
            new Rule(@"^安全模式[:：](.+)$", "Safe Mode: $1", "Chế độ An Toàn: $1"),
            new Rule(@"^当前运行环境 SHA256[:：](.+)$", "Active Runtime SHA256: $1", "SHA256 môi trường chạy: $1"),
            new Rule(@"^下次启动计划 SHA256[:：](.+)$", "Next Launch Plan SHA256: $1", "SHA256 kế hoạch lần tới: $1"),
            new Rule(@"^当前实际顺序[:：](.+)$", "Active Order: $1", "Thứ tự đang chạy: $1"),
            new Rule(@"^有效加载顺序[:：](.+)$", "Effective Load Order: $1", "Thứ tự nạp hiệu lực: $1"),
            new Rule(@"^安装 SHA256[:：](.+)$", "Package SHA256: $1", "SHA256 gói cài: $1"),
            new Rule(@"^运行 SHA256[:：](.+)$", "Running SHA256: $1", "SHA256 đang chạy: $1"),
            new Rule(@"^实际模式[:：](.+)$", "Mode: $1", "Chế độ chạy: $1"),
            new Rule(@"^安装包[:：](.+)$", "Package: $1", "Gói cài: $1"),
            new Rule(@"^安装版本[:：](.+)$", "Installed Version: $1", "Phiên bản cài: $1"),
            new Rule(@"^运行版本[:：](.+)$", "Running Version: $1", "Phiên bản chạy: $1"),
            new Rule(@"^版本[:：](.+)$", "Version: $1", "Phiên bản: $1"),
            new Rule(@"^来源[:：](.+)$", "Source: $1", "Nguồn: $1"),
            new Rule(@"^一并启用[:：](.+)$", "Also enable: $1", "Bật kèm: $1"),
            new Rule(@"^一并停用[:：](.+)$", "Also disable: $1", "Tắt kèm: $1"),
            new Rule(@"^关联 Mod[:：](.+)$", "Related Mod: $1", "Mod liên quan: $1"),
            new Rule(@"^默认值[:：](.+)$", "Default: $1", "Mặc định: $1"),
            new Rule(@"^恢复此项默认值[:：](.+)$", "Reset to default: $1", "Khôi phục mặc định: $1"),
            new Rule(@"^启用条件[:：](.+)$", "Requires: $1", "Điều kiện bật: $1"),
            new Rule(@"^显示条件[:：](.+)$", "Shown when: $1", "Điều kiện hiện: $1"),
            new Rule(@"^上次操作未成功[:：](.+)$", "Last action failed: $1", "Thao tác trước thất bại: $1"),
            new Rule(@"^问题[:：](.+)$", "Error: $1", "Lỗi: $1"),
            new Rule(@"^提醒[:：](.+)$", "Notice: $1", "Lưu ý: $1"),
            new Rule(@"^说明[:：](.+)$", "Info: $1", "Ghi chú: $1"),
            new Rule(@"^最近失败[:：](.+)$", "Last Failure: $1", "Lỗi gần nhất: $1"),
            new Rule(@"^配置待生效[:：](.+)$", "Pending settings: $1", "Cài đặt chờ áp dụng: $1"),
            new Rule(@"^无法保存[:：](.+)$", "Failed to save: $1", "Không thể lưu: $1"),
            new Rule(@"^本次安全模式[:：](.+)$", "Safe Mode active: $1", "Đang ở Chế độ An Toàn: $1"),
            new Rule(@"^将删除安装包[:：](.+?)\n\nMod 玩家进度会保留。确认继续？$", "Delete package: $1?\n\nYour Mod progress will be preserved.", "Xóa gói cài: $1?\n\nTiến độ chơi Mod của bạn vẫn được giữ nguyên."),
            new Rule(@"^将启用以下 Mod[:：]\n([\s\S]+)$", "Will enable the following Mods:\n$1", "Sẽ bật các Mod sau:\n$1"),
            new Rule(@"^将停用以下 Mod[:：]\n([\s\S]+)$", "Will disable the following Mods:\n$1", "Sẽ tắt các Mod sau:\n$1"),
            new Rule(@"^(.+?) 已安装并启用。$", "$1 installed and enabled.", "Đã cài và bật $1."),
            new Rule(@"^(.+?) 已安装并保持停用，可稍后启用。$", "$1 installed (disabled). Enable it anytime.", "Đã cài $1 (đang tắt). Bạn có thể bật lại sau."),
            new Rule(@"^Mod 已安装并设为启用，重启游戏后生效[:：](.+)$", "Mod installed & enabled (restart to apply): $1", "Đã cài & bật Mod (khởi động lại để áp dụng): $1"),
            new Rule(@"^Mod 已安装，运行状态变更在重启游戏后生效[:：](.+)$", "Mod installed (restart to apply): $1", "Đã cài Mod (khởi động lại để áp dụng): $1"),
            new Rule(@"^已删除 Mod[:：](.+)$", "Deleted Mod: $1", "Đã xóa Mod: $1"),
            new Rule(@"^本次启动已加载 (\d+) 个 Mod。$", "Loaded $1 Mod(s) this launch.", "Đã nạp $1 Mod ở lần khởi động này."),
            new Rule(@"^版本\s+(\S+)\s+作者\s+(.+)$", "v$1  ·  by $2", "v$1  ·  Tác giả: $2"),
            new Rule(@"^(\d+)\s*个结果$", "$1 result(s)", "$1 kết quả"),
            new Rule(@"^已安装/发现[:：](\d+)\s+已启用[:：](\d+)\s+问题[:：](\d+)\s+实际运行[:：](.+)$", "Installed: $1   Enabled: $2   Issues: $3   Runtime: $4", "Đã cài: $1   Đã bật: $2   Lỗi: $3   Đang chạy: $4"),
            new Rule(@"^正向资源[:：]\s*(\d+)\s+反向资源[:：]\s*(\d+)\s+断链来源[:：]\s*(\d+)$", "Refs: $1   Backrefs: $2   Broken: $3", "Tham chiếu: $1   Ngược: $2   Đứt: $3"),
            new Rule(@"^覆盖资源[:：]\s*(\d+)\s+覆盖项[:：]\s*(\d+)$", "Overridden Assets: $1   Entries: $2", "Tài nguyên ghi đè: $1   Mục: $2"),
            new Rule(@"^成功[:：]\s*(\d+)\s+失败[:：]\s*(\d+)\s+目标[:：]\s*(.+)$", "OK: $1   Failed: $2   Target: $3", "Thành công: $1   Lỗi: $2   Đích: $3"),
            new Rule(@"^Key[:：]\s*(\d+)\s+缺失[:：]\s*(\d+)\s+(.+)$", "Keys: $1   Missing: $2   $3", "Khóa: $1   Thiếu: $2   $3"),
            new Rule(@"^PVZ Mod 编辑器 - (.+)$", "PVZ Mod Editor - $1", "Trình Tạo Mod PVZ - $1"),
            new Rule(@"^(.+?)\s*·\s*有问题\s*·\s*待重启$", "$1 · Issues · Restart", "$1 · Có lỗi · Chờ khởi động lại"),
            new Rule(@"^(.+?)\s*·\s*有问题$", "$1 · Issues", "$1 · Có lỗi"),
            new Rule(@"^(.+?)\s*·\s*待重启$", "$1 · Restart", "$1 · Chờ khởi động lại"),
            new Rule(@"^(.+?)\s*·\s*正在使用$", "$1 · Active", "$1 · Đang hoạt động"),
            new Rule(@"^(.+?)\s*·\s*已安装，未启用$", "$1 · Disabled", "$1 · Đã cài, chưa bật"),
            new Rule(@"^(.+?)\s*·\s*重启后启用$", "$1 · Enables on Restart", "$1 · Bật sau khởi động lại"),
            new Rule(@"^(.+?)\s*·\s*正在使用，重启后停用$", "$1 · Disables on Restart", "$1 · Tắt sau khởi động lại"),
            new Rule(@"^(.+?)\s*·\s*待删除，重启后移除$", "$1 · Pending Delete", "$1 · Chờ xóa"),
            new Rule(@"^(.+?)\s*·\s*未加载$", "$1 · Not Loaded", "$1 · Chưa nạp"),

            // Zen Garden
            new Rule(@"^出售\s+随机幼苗？\n获得\s*(\d+)\s*金币[，,]地上的金币仍需单独收取。$",
                     "Sell Random Sprout?\nEarn $1 Coins (coins on ground must still be collected).",
                     "Bán Mầm Cây Ngẫu Nhiên?\nNhận $1 Xu (xu trên đất vẫn cần tự nhặt)."),
            new Rule(@"^出售\s+(.+?)？\n获得\s*(\d+)\s*金币[，,]地上的金币仍需单独收取。$",
                     "Sell $1?\nEarn $2 Coins (coins on ground must still be collected).",
                     "Bán $1?\nNhận $2 Xu (xu trên đất vẫn cần tự nhặt)."),
            new Rule(@"^出售\s+随机幼苗？$", "Sell Random Sprout?", "Bán Mầm Cây Ngẫu Nhiên?"),
            new Rule(@"^获得\s*(\d+)\s*金币[，,]地上的金币仍需单独收取。$", "Earn $1 Coins (coins on ground must still be collected).", "Nhận $1 Xu (xu trên đất vẫn cần tự nhặt)."),
            new Rule(@"^出售完成，获得\s*(\d+)\s*金币。$", "Sold for $1 Coins.", "Đã bán, nhận được $1 Xu."),
            new Rule(@"^已为\s*(\d+)\s*株植物浇水。$", "Watered $1 plant(s).", "Đã tưới nước cho $1 cây."),
            new Rule(@"^收取了\s*(\d+)\s*金币。$", "Collected $1 Coins.", "Đã thu thập $1 Xu."),
            new Rule(@"^植物正在休息，还需\s*([0-9.]+)\s*分钟。$", "Plant is resting ($1 min left).", "Cây đang nghỉ ngơi (còn $1 phút)."),
            new Rule(@"^浇水完成（(\d+)/(\d+)），稍等片刻再继续照料。$", "Watered ($1/$2). Wait a moment before next care.", "Đã tưới xong ($1/$2), chờ chút rồi chăm sóc tiếp."),
            new Rule(@"^出售\s+(.+)$", "Sell $1", "Bán $1"),

            // Save & Progress Recovery Errors
            new Rule(@"^恢复备份失败，可重试[:：]\s*(.+)$", "Backup restore failed (retryable): $1", "Khôi phục sao lưu thất bại (thử lại): $1"),
            new Rule(@"^主存档保存失败[:：]\s*(.+)。请稍后重试。$", "Main save failed: $1. Please try again.", "Lưu hồ sơ chính thất bại: $1. Vui lòng thử lại."),
            new Rule(@"^配置存档保存失败[:：]\s*(.+)。请稍后重试。$", "Config save failed: $1. Please try again.", "Lưu cấu hình thất bại: $1. Vui lòng thử lại."),

            // Multiplayer & User Dialog
            new Rule(@"^(.+) 加入了房间$", "$1 joined the room", "$1 đã vào phòng"),
            new Rule(@"^(.+) 离开了房间$", "$1 left the room", "$1 đã rời phòng"),
            new Rule(@"^(.+?)\s*版本不一致\((.+?)\)，已断开$", "$1 version mismatch ($2) — disconnected", "$1 lệch phiên bản ($2), đã ngắt kết nối"),
            new Rule(@"^多人场景切换失败[:：]\s*(.+)$", "Multiplayer scene switch failed: $1", "Chuyển cảnh đấu mạng thất bại: $1"),
            new Rule(@"^Mod 环境尚未就绪[:：]\s*(.+)$", "Mod environment not ready: $1", "Môi trường Mod chưa sẵn sàng: $1"),
            new Rule(@"^Mod 关卡身份或配置类型不一致[:：]\s*(.+)$", "Mod level ID/type mismatch: $1", "Danh tính hoặc loại cấu hình màn Mod không khớp: $1"),
            new Rule(@"^Mod 环境检查失败[:：]\s*(.+)$", "Mod environment check failed: $1", "Kiểm tra môi trường Mod thất bại: $1"),
            new Rule(@"^成员 (.+?) 未进入战斗[:：]\s*(.+)$", "Player $1 failed to join battle: $2", "Thành viên $1 chưa vào trận: $2"),
            new Rule(@"^([■□]+)\s*极好$", "$1 Excellent", "$1 Rất tốt"),
            new Rule(@"^([■□]+)\s*良好$", "$1 Good", "$1 Tốt"),
            new Rule(@"^([■□]+)\s*一般$", "$1 Fair", "$1 Ổn"),
            new Rule(@"^([■□]+)\s*较差$", "$1 Poor", "$1 Yếu"),
            new Rule(@"^([■□]+)\s*极差$", "$1 Bad", "$1 Rất yếu"),
            new Rule(@"^([■□]+)\s*无信号$", "$1 No Signal", "$1 Mất sóng"),
            new Rule(@"\[color=#([^\]]+)\]等待(.+?)选卡\[/color\]", "[color=#$1]Waiting for $2 to pick cards[/color]", "[color=#$1]Đang chờ $2 chọn thẻ[/color]"),
            new Rule(@"\[center\]\[font_size=16\]分享成功！\n分享码:\s*(.+)\n过期时间:\s*(.+)\[/font_size\]\[/center\]",
                     "[center][font_size=16]Shared!\nCode: $1\nExpires: $2[/font_size][/center]",
                     "[center][font_size=16]Chia sẻ thành công!\nMã: $1\nHết hạn: $2[/font_size][/center]"),
            new Rule(@"^未知网络错误\((\d+)\)$", "Unknown network error ($1)", "Lỗi mạng không xác định ($1)"),
            new Rule(@"^请求失败，状态码[:：]\s*(\d+)$", "Request failed (HTTP $1)", "Yêu cầu thất bại (Mã $1)"),

            // CommandManager debug stats
            new Rule(@"^游戏速度[:：](.+)$", "Game Speed: $1", "Tốc độ game: $1"),
            new Rule(@"^植物:\s*(\d+)\s+僵尸:\s*(\d+)\s+总数:\s*(\d+)$", "Plants: $1  Zombies: $2  Total: $3", "Cây: $1  Zombie: $2  Tổng: $3"),
            new Rule(@"^波次:\s*([^\n]+)\n血量:\s*(.+)$", "Wave: $1\nHP: $2", "Đợt: $1\nMáu: $2"),
            new Rule(@"^数组\(\s*大小\s*(\d+)\s*\)$", "Array (size $1)", "Mảng (cỡ $1)"),
            new Rule(@"^(\d+)槽$", "$1 Slots", "$1 Ô thẻ"),
        };

        public static bool ContainsCjk(string s)
        {
            if (string.IsNullOrEmpty(s)) return false;
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c >= '\u4E00' && c <= '\u9FFF') return true;
            }
            return false;
        }

        public static string TryTranslateDynamic(string s, string lang)
        {
            if (string.IsNullOrEmpty(s) || lang == "zh" || !ContainsCjk(s)) return null;
            bool isVi = lang == "vi";
            for (int i = 0; i < Rules.Length; i++)
            {
                var r = Rules[i];
                if (r.Pattern.IsMatch(s))
                {
                    return r.Pattern.Replace(s, isVi ? r.Vi : r.En);
                }
            }
            return null;
        }
    }
}
