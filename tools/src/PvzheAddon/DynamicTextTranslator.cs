using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace PvzheAddon
{
    /// <summary>
    /// Handles all 83+ dynamic/interpolated C# Chinese UI strings (costs, cooldowns, pages,
    /// daily challenges, arena rewards, quiz bets, sandbox stats, zen garden timers, FPS, etc.)
    /// cleanly for both English ("en") and Vietnamese ("vi").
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
            new Rule(@"正在准备加载.*", "Preparing...", "Đang chuẩn bị tải..."),
            new Rule(@"正在加载场景.*", "Loading scene...", "Đang tải màn chơi..."),
            new Rule(@"正在初始化关卡.*", "Initializing level...", "Đang khởi tạo màn chơi..."),
            new Rule(@"正在加载\s*Mod.*", "Loading Mods...", "Đang tải Mod..."),
            new Rule(@"加载中.*", "Loading...", "Đang tải..."),

            // Level cards & battle HUD difficulty suffix (works with or without BBCode wrappers!)
            new Rule(@"关卡([0-9A-Za-z\-]+)", "Level $1", "Màn $1"),
            new Rule(@"^关卡(.+)$", "Level $1", "Màn $1"),
            new Rule(@"^(.*?)[\s·]*(?:难度|Difficulty|Độ khó)[:：]\s*正常$", "$1 · Normal", "$1 · Độ khó: Thường"),
            new Rule(@"^(.*?)[\s·]*(?:难度|Difficulty|Độ khó)[:：]\s*简单$", "$1 · Easy", "$1 · Độ khó: Dễ"),
            new Rule(@"^(.*?)[\s·]*(?:难度|Difficulty|Độ khó)[:：]\s*困难$", "$1 · Hard", "$1 · Độ khó: Khó"),
            new Rule(@"^(.*?)[\s·]*(?:难度|Difficulty|Độ khó)[:：]\s*休闲$", "$1 · Casual", "$1 · Độ khó: Thư giãn"),
            new Rule(@"^(.*?)[\s·]*(?:难度|Difficulty|Độ khó)[:：]\s*极难$", "$1 · Extreme", "$1 · Độ khó: Cực khó"),
            new Rule(@"^(.*?)[\s·]*(?:难度|Difficulty|Độ khó)[:：]\s*噩梦$", "$1 · Nightmare", "$1 · Độ khó: Ác mộng"),

            // MainMenu & Options
            new Rule(@"^当前版本[:：](.+)$", "Version: $1", "Phiên bản: $1"),
            new Rule(@"^最新版本[:：](.+?)\(点此跳转更新\)$", "Latest: $1 (Tap to update)", "Mới nhất: $1 (Chạm để cập nhật)"),
            new Rule(@"^动画帧率[:：](\d+)（当前(\d+)）$", "Anim FPS: $1 (Now $2)", "FPS hoạt ảnh: $1 (Hiện $2)"),
            new Rule(@"^动画帧率[:：](.+)$", "Anim FPS: $1", "FPS hoạt ảnh: $1"),
            new Rule(@"^果冻弹性强度[:：](.+)$", "Jelly Bounce: $1", "Độ nảy thạch: $1"),

            // Pagination (Shop, OnlineLevel, DailyChallenge)
            new Rule(@"^第\s*(\d+)\s*页[，,]\s*共\s*(\d+)\s*页$", "Page $1 / $2", "Trang $1 / $2"),
            new Rule(@"^第\s*(\d+)/(\d+)\s*页\s*·\s*(.+)$", "Page $1/$2 · $3", "Trang $1/$2 · $3"),
            new Rule(@"^第\s*(\d+)/(\d+)\s*页$", "Page $1 / $2", "Trang $1 / $2"),

            // Daily Challenge
            new Rule(@"^当天还需要通过\[color=red\](\d+)\[/color\]关$", "Clear [color=red]$1[/color] more level(s) today", "Cần vượt thêm [color=red]$1[/color] màn hôm nay"),
            new Rule(@"^本月已完成挑战\[color=red\](\d+)\[/color\]天$", "Completed [color=red]$1[/color] day(s) this month", "Đã hoàn thành [color=red]$1[/color] ngày tháng này"),
            new Rule(@"^(\d+)/(\d+)月奖励$", "$1/$2 Rewards", "Quà tháng $2/$1"),
            new Rule(@"^累计完成(\d+)天挑战获得$", "Clear $1 challenge days", "Hoàn thành $1 ngày thử thách"),
            new Rule(@"^无法开始下载关卡（(.+)）$", "Download failed ($1)", "Không thể tải màn ($1)"),
            new Rule(@"^获取关卡失败（HTTP (\d+)）$", "Failed to fetch level (HTTP $1)", "Lấy màn thất bại (HTTP $1)"),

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
            new Rule(@"^简介[:：](.*)$", "Info: $1", "Mô tả: $1"),
            new Rule(@"^作者[:：](.*)$", "Author: $1", "Tác giả: $1"),
            new Rule(@"^赞\n(\d+)$", "Like\n$1", "Thích\n$1"),
            new Rule(@"^踩\n(\d+)$", "Dislike\n$1", "Chê\n$1"),
            new Rule(@"^当前波[:：](\d+)$", "Wave: $1", "Đợt: $1"),
            new Rule(@"^编辑第(\d+)行$", "Edit Lane $1", "Sửa hàng $1"),
            new Rule(@"^你已获得(.+?)的皮肤:(.+?),为你转化为(\d+)金币$",
                     "Already own $1 skin: $2 — converted to $3 Coins",
                     "Đã có trang phục $2 của $1 — quy đổi thành $3 Xu"),
            new Rule(@"^你已获得(.+?),为你转化为(\d+)在线水晶$",
                     "Already own $1 — converted to $2 Online Crystals",
                     "Đã sở hữu $1 — quy đổi thành $2 Pha Lê"),
            new Rule(@"^(.+?)，您一共完成(\d+)个关卡\n(.*)$",
                     "$1, you cleared $2 level(s)\n$3",
                     "$1, bạn đã vượt tổng cộng $2 màn\n$3"),

            // Sandbox
            new Rule(@"^显示\s*(\d+)\s*/\s*(\d+)\s*张角色卡$", "Showing $1 / $2 cards", "Hiển thị $1 / $2 thẻ"),
            new Rule(@"^(.+?)\s*·\s*红\s*(\d+)\s*/\s*蓝\s*(\d+)\s*·\s*(.+)$", "$1 · Red $2 / Blue $3 · $4", "$1 · Đỏ $2 / Xanh $3 · $4"),
            new Rule(@"^红\s*·\s*(.+)$", "Red · $1", "Đỏ · $1"),
            new Rule(@"^蓝\s*·\s*(.+)$", "Blue · $1", "Xanh · $1"),

            // Zen Garden
            new Rule(@"^出售完成，获得\s*(\d+)\s*金币。$", "Sold for $1 Coins.", "Đã bán, nhận được $1 Xu."),
            new Rule(@"^已为\s*(\d+)\s*株植物浇水。$", "Watered $1 plant(s).", "Đã tưới nước cho $1 cây."),
            new Rule(@"^收取了\s*(\d+)\s*金币。$", "Collected $1 Coins.", "Đã thu thập $1 Xu."),
            new Rule(@"^植物正在休息，还需\s*([0-9.]+)\s*分钟。$", "Plant is resting ($1 min left).", "Cây đang nghỉ ngơi (còn $1 phút)."),
            new Rule(@"^浇水完成（(\d+)/(\d+)），稍等片刻再继续照料。$", "Watered ($1/$2). Wait a moment before next care.", "Đã tưới xong ($1/$2), chờ chút rồi chăm sóc tiếp."),
            new Rule(@"^出售\s+(.+)$", "Sell $1", "Bán $1"),

            // Multiplayer & User Dialog
            new Rule(@"^(.+) 加入了房间$", "$1 joined the room", "$1 đã vào phòng"),
            new Rule(@"^(.+) 离开了房间$", "$1 left the room", "$1 đã rời phòng"),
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
