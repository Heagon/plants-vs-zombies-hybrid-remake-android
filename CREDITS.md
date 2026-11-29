# 👥 Credits & Official Attribution · Đội Ngũ Tác Giả & Bản Quyền · 制作名单与版权致谢

<p align="center">
  <a href="README.md"><b>← [EN] English Home</b></a> &nbsp;•&nbsp;
  <a href="README.vi.md"><b>← [VI] Trang Chủ Tiếng Việt</b></a> &nbsp;•&nbsp;
  <a href="CHANGELOG.md"><b>📋 Build History (`CHANGELOG.md`)</b></a>
</p>

<p align="center">
  <a href="#en-english"><b>Jump to [EN] English</b></a> &nbsp;|&nbsp;
  <a href="#vi-bản-việt-hóa"><b>Jump to [VI] Tiếng Việt</b></a> &nbsp;|&nbsp;
  <a href="#cn-简体中文"><b>Jump to [CN] 简体中文</b></a>
</p>

---

<a id="original-sources"></a>
## Nguồn chính chủ / Original sources / 原作者与来源

- [Trang dự án và đội ngũ Remake / Remake project and its credited team](https://www.pvzhe.com/home)
- [Bản tải gốc từ nhóm Remake / Upstream Remake downloads](https://www.pvzhe.com/downloads)
- [潜艇伟伟迷 · tác giả Hybrid, thiết kế chính / Original creator, lead design](https://space.bilibili.com/97213827)
- [虚无今天摸鱼 (xvwugame) · lập trình / Development](https://space.bilibili.com/188860676)
- [一只吴铭仕哒 · mỹ thuật / Art](https://space.bilibili.com/102697920)
- [Godot Engine · giấy phép / License](https://godotengine.org/license/)
- [Plants vs. Zombies · EA / PopCap](https://www.ea.com/games/plants-vs-zombies)
- [Heagon · bản dịch và đóng gói Android / Android localization and packaging](https://github.com/Heagon)

**Thành phần đóng gói / Bundled components.** Godot Engine is distributed under the MIT license. The remake team is credited for its game work. The exact source and redistribution terms for the community font `PvZ2-VH Bold` have yet to be verified.

### Quyền sử dụng / Rights and permissions / 权利与许可

Đây là bản Việt hóa và Anh hóa Android do cộng đồng thực hiện. Quyền đối với thương hiệu, tài nguyên trò chơi, nội dung do nhóm làm game bổ sung và các thành phần bên thứ ba thuộc các chủ thể tương ứng. Dẫn nguồn và phát hành miễn phí không thay thế quyền phân phối lại tệp APK hoặc tài nguyên. Nếu cần đính chính ghi công hoặc báo vấn đề về quyền, vui lòng [liên hệ qua GitHub Issues](https://github.com/Heagon/plants-vs-zombies-hybrid-remake-android/issues).

This is an unofficial Android fan localization. Game assets, trademarks and third-party materials remain with their respective rights holders. Attribution and free distribution do not grant a redistribution license. Review the upstream permissions and the [EA policy for Plants vs. Zombies mods](https://help.ea.com/en/articles/plants-vs-zombies/mod-policy/) before redistributing game files.

本项目是非官方 Android 本地化。商标、游戏素材及第三方内容的权利归各自权利人。署名和免费发布并不等于获得再分发许可。

---

<a id="en-english"></a>
## [EN] English — Full Credits & Official Sources

This unofficial bilingual Android package is a **100% free, ad-free, non-commercial** fan localization of *Plants vs. Zombies: Hybrid Remake*. The creators listed below are credited for their work on the original game and its remake. The Godot Engine and other third-party components carry their own licenses.

### 1. Original Game & Remake Development Team (*植物大战僵尸：杂交版重制版* / *PvZ Hybrid Remake*)
- **Official Website & Workshop:** https://www.pvzhe.com/ (`pvzhe.com` / `api.pvzhe.com`)
- **Core Creators (as credited in-game on the Main Menu wood sign `制作人员`):**
  - **潜艇伟伟迷 (Qianting Weiweimi)** — Original *PvZ Hybrid* Creator & Lead Game Designer · Official Bilibili: https://space.bilibili.com/97213827
  - **虚无今天摸鱼 (`xvwugame`)** — Lead Programmer & Godot 4.7 Remake Developer · Official Bilibili: https://space.bilibili.com/188860676
  - **一只吴铭仕哒 (`YiZhiWuMingShiDa`)** — Lead Artist & Visual Designer · Official Bilibili: https://space.bilibili.com/102697920
- **Upstream Build Used:** Official Android ARM64 release **v0.33** (`xvwugame.PlantsVsZombies`, Godot 4.7.0 + C# / .NET 9). Please support the original creators directly via their official website and Bilibili channels above!

### 2. Bilingual EN + VI Localization, Optimization & Mobile Touch Assist
- **Maintained by:** **Heagon** (https://github.com/Heagon/plants-vs-zombies-hybrid-remake-android)
  - **100% Bilingual Text Localization (EN + VI):** **3,959 `OptimizedTranslation` entries** compiled natively into Godot 4.7 `Translate.en.translation` & `Translate.vi.translation`, **5,928 runtime UI strings** across `.tscn`/`.tres`/`.json`/`.cs`, **200+ dynamic C# runtime formatting patterns**, and zero-flash IL hooks for `SceneLoading`, `SandboxScreen`, and `PlayerStatusPanel`.
  - **164 Localized UI, Chapter & Story Note Textures × 2 Languages (328 WebP Assets) + All 661/661 Level Cards:** All Main Menu/More Modes tombstones, **all 11 Story Parchment Letters** (`ExperimentalLogNote01`–`10` + `06_2` preserving Dr. Edgar Zomboss's original signature, burnt tear, redaction & zombie scratch-out), **all 35 Chapter Covers**, **all 661 Level Cards & Battle HUD titles**, Shop/Trial/Star/Online panels, Battle banners, and Mobile Touch Guide.
  - **Single Deduplicated Unicode Font (`0` Missing Glyphs):** All 7 `.ttf.import` slots share one `878 KB` ZSTD-19 subsetted `PvZ2-VH Bold` font (`+28` symbols `①`–`⑩`, arrows, `★`, `✓`, `═`) + Android `SandboxScreen.tscn` `SIMHEI.TTF` case-sensitivity fix.
  - **Native C# Addon (`PvzheAddon.dll` + 22 `Mono.Cecil` Hooks/Patches):** Live EN ↔ VI ↔ 中文 switching, **Wire-Compatible Multiplayer Optimizer** (`-70%` to `-89.5%` ping, 100% cross-play with official Chinese v0.33), **Contention-Tuned ARM64 Preload (`FastResourceLoader`)**, **Zero-Sweep Event-Driven UI Registry**, **2s Auto-Collect Sun (`SunAutoCollector`)**, and **Per-Hero Grid-Snapped Mobile Touch Assist**.

### 3. Open-Source Tooling & Legal / Copyright Notice
- **Open-Source Engines & Libraries:** [Godot Engine](https://godotengine.org/) · [.NET 9](https://dotnet.microsoft.com/) · [Mono.Cecil](https://github.com/jbevain/cecil) · [ILSpy](https://github.com/icsharpcode/ILSpy) · [fontTools](https://github.com/fonttools/fonttools) · [Pillow](https://python-pillow.org/) · [Apktool](https://apktool.org/) · [uber-apk-signer](https://github.com/patrickfav/uber-apk-signer) · [Zstandard (`zstd`)](https://github.com/facebook/zstd).
- **Franchise & Mod Copyright Disclaimer:**
  - *Plants vs. Zombies* and all original franchise IP are registered trademarks of **Electronic Arts Inc. (EA) / PopCap Games** (https://www.ea.com/games/plants-vs-zombies).
  - All rights to *Plants vs. Zombies: Hybrid Remake* (*植物大战僵尸：杂交版重制版*) belong to **潜艇伟伟迷**, **虚无今天摸鱼 (`xvwugame`)**, **一只吴铭仕哒**, and the official `pvzhe.com` team.
  - This repository is **100% free, ad-free, and non-commercial** (never sold, never monetized). If any original rights holder requests removal or modification, we will comply immediately.

---

<a id="vi-bản-việt-hóa"></a>
## [VI] Bản Việt Hóa — Ghi Nhận Tác Giả & Bản Quyền Chính Thống

Bản đóng gói song ngữ Android này là dự án cộng đồng **miễn phí 100%, không quảng cáo, phi thương mại** nhằm hỗ trợ người chơi Việt Nam & quốc tế trải nghiệm *Plants vs. Zombies: Hybrid Remake*. Toàn bộ bản quyền game gốc, hình ảnh, âm thanh, lối chơi và bộ máy Godot Remake thuộc về các tác giả chính thống dưới đây.

### 1. Đội Ngũ Tác Giả Game Gốc (*植物大战僵尸：杂交版重制版* / *PvZ Hybrid Remake*)
- **Trang chủ & Kho màn chơi chính thức:** https://www.pvzhe.com/ (`pvzhe.com` / `api.pvzhe.com`)
- **Nhóm tác giả cốt lõi (theo bảng gỗ `制作人员` chính thức trong game):**
  - **潜艇伟伟迷 (Qianting Weiweimi)** — Tác giả sáng lập *PvZ Hybrid* & Thiết kế chính · Kênh Bilibili chính thức: https://space.bilibili.com/97213827
  - **虚无今天摸鱼 (`xvwugame`)** — Lập trình chính & phát triển bản Remake trên Godot 4.7 · Kênh Bilibili chính thức: https://space.bilibili.com/188860676
  - **一只吴铭仕哒 (`YiZhiWuMingShiDa`)** — Họa sĩ chính & Thiết kế mỹ thuật · Kênh Bilibili chính thức: https://space.bilibili.com/102697920
- **Phiên bản nguồn sử dụng:** Bản Android ARM64 chính thức **v0.33** (`xvwugame.PlantsVsZombies`, Godot 4.7.0 + C# / .NET 9). Hãy ủng hộ trực tiếp các tác giả gốc qua trang chủ và kênh Bilibili chính thức ở trên!

### 2. Việt Hóa, Anh Hóa, Tối Ưu & Hỗ Trợ Cảm Ứng Android
- **Thực hiện & duy trì bởi:** **Heagon** (https://github.com/Heagon/plants-vs-zombies-hybrid-remake-android)
  - **Bản địa hóa 100% Song Ngữ VI + EN:** **3.959 mục `OptimizedTranslation`** chuẩn nhị phân Godot 4.7, **5.928 chuỗi giao diện runtime**, **200+ quy tắc chuỗi động C#**, và hook IL chống nháy chữ Trung cho chuyển cảnh (`SceneLoading`), `SandboxScreen` 60 FPS và bảng tín hiệu mạng (`PlayerStatusPanel`).
  - **164 Ảnh Giao Diện, Bìa Chương & Lá Thư Cốt Truyện × 2 Ngôn Ngữ (328 WebP) + Trọn 661/661 Thẻ Màn Chơi:** Toàn bộ bia đá Menu Chính/Thêm Chế Độ, **trọn 11 lá thư cốt truyện** (`ExperimentalLogNote01`–`10` + `06_2` giữ nguyên chữ ký Tiến sĩ Edgar, mép cháy xém, bôi đen bí mật & nét gạch của zombie), **trọn 35 bìa Chương**, **trọn 661 thẻ Màn Chơi & tên màn HUD**, bảng Cửa Hàng/Thử Cây/Đổi Sao/Đấu Mạng và Hướng Dẫn Cảm Ứng Mobile.
  - **Gộp 1 Font Unicode Duy Nhất (`0` Ô Vuông):** Toàn bộ 7 khe `.ttf.import` dùng chung 1 tệp `878 KB` nén ZSTD-19 (`PvZ2-VH Bold` kèm `+28` ký hiệu `①`–`⑩`, mũi tên, `★`, `✓`, `═`) + vá lỗi font hoa/thường `SIMHEI.TTF` trên Sandbox Android.
  - **Mô-đun C# (`PvzheAddon.dll` + 22 Hook/Patch `Mono.Cecil`):** Đổi nóng `VI ↔ EN ↔ 中文`, **Tối Ưu Đấu Mạng giữ nguyên giao thức gốc** (`-70%` đến `-89.5%` ping, chơi chéo 100% bản Trung gốc v0.33), **Nạp đa nhân ARM64 (`FastResourceLoader`)**, **Đăng ký UI không quét cây Scene**, **Tự Nhặt Mặt Trời 2 giây (`SunAutoCollector`)**, và **Nút Kéo Đa Hero Khớp Ô Lưới**.

### 3. Công Cụ Mã Nguồn Mở & Tuyên Bố Bản Quyền
- **Công cụ sử dụng:** [Godot Engine](https://godotengine.org/) · [.NET 9](https://dotnet.microsoft.com/) · [Mono.Cecil](https://github.com/jbevain/cecil) · [ILSpy](https://github.com/icsharpcode/ILSpy) · [fontTools](https://github.com/fonttools/fonttools) · [Pillow](https://python-pillow.org/) · [Apktool](https://apktool.org/) · [uber-apk-signer](https://github.com/patrickfav/uber-apk-signer) · [Zstandard (`zstd`)](https://github.com/facebook/zstd).
- **Tuyên bố bản quyền:**
  - *Plants vs. Zombies* là thương hiệu đã đăng ký của **Electronic Arts Inc. (EA) / PopCap Games** (https://www.ea.com/games/plants-vs-zombies).
  - Mọi quyền đối với *Plants vs. Zombies: Hybrid Remake* (*植物大战僵尸：杂交版重制版*) thuộc về **潜艇伟伟迷**, **虚无今天摸鱼 (`xvwugame`)**, **一只吴铭仕哒** và đội ngũ chính thức `pvzhe.com`.
  - Dự án hoàn toàn **miễn phí 100%, không quảng cáo, phi thương mại** (nghiêm cấm mua bán/kiếm lời). Nếu chủ sở hữu bản quyền gốc có bất kỳ yêu cầu gỡ bỏ hoặc chỉnh sửa nào, dự án sẽ tuân thủ ngay lập tức.

---

<a id="cn-简体中文"></a>
## [CN] 简体中文 — 原版制作名单与版权声明

本仓库发布的双语安卓版本为**100% 免费、无广告、非营利**的社区本地化项目。原版游戏的所有美术、音乐、玩法设计与 Godot 重制版程序版权均归以下原版制作团队所有。

- **官方网站：** https://www.pvzhe.com/ (`pvzhe.com`)
- **原版核心制作人员（以游戏主菜单木牌为准）：**
  - **潜艇伟伟迷**（原作策划与杂交版作者）— B站官方空间：https://space.bilibili.com/97213827
  - **虚无今天摸鱼 (`xvwugame`)**（Godot 重制版主程序开发）— B站官方空间：https://space.bilibili.com/188860676
  - **一只吴铭仕哒**（核心美术设计）— B站官方空间：https://space.bilibili.com/102697920
- **英/越双语本地化、性能优化与安卓触控适配维护：** **Heagon** (https://github.com/Heagon/plants-vs-zombies-hybrid-remake-android)
- **版权声明：** 《植物大战僵尸》（*Plants vs. Zombies*）商标及原作版权归 **Electronic Arts Inc. (EA) / PopCap Games** 所有；《杂交版重制版》版权归上述原版制作组所有。本项目严禁商用倒卖，如原版权方有任何移除或调整要求将立即配合处理。
