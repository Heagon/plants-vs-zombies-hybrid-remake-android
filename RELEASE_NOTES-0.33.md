# Plants vs. Zombies: Hybrid Remake `v0.33` (`B.0.6`) — Optimized Bilingual Android APK (`EN` + `VI`)

Optimized Android bilingual release (**Build `B.0.6`**) of **Plants vs. Zombies: Hybrid Remake v0.33** (*植物大战僵尸：杂交版重制版* by **潜艇伟伟迷** & the PvZ Hybrid Remake team), running natively on **Godot 4.7 + .NET 9 ARM64** under package ID **`com.pvzh.rmk`** (`versionCode 3300`).

> Full build lineage (`B.0.1` → `B.0.6`) & rollback archive: **[`CHANGELOG.md`](https://github.com/Heagon/pvz-hybrid-remake-android/blob/main/CHANGELOG.md)** · **[All Releases](https://github.com/Heagon/pvz-hybrid-remake-android/releases)**

---

## Latest Update — Full Hardware QA Pass (14 Runtime, Localization & UI Layout Fixes + All 11 Story Parchment Letters)

Audited every screen end-to-end on physical Android hardware (**TECNO LG8n**, VI + EN, **`0` `godot:E` errors**):
1. **Official Sandbox Android Crash/Error Fix (`SandboxScreen.tscn`):** Fixed Android case-sensitive font path (`res://Asset/Font/SIMHEI.ttf` → `SIMHEI.TTF`), eliminating `No loader found for resource` / `Parse Error` `godot:E` errors when opening Sandbox.
2. **All 11 Story Parchment Letters Localized (`164 × 2 = 328` WebP Textures):** Rebuilt `ExperimentalLogNote01`–`10` + `06_2` in both **EN** and **VI**, preserving the authentic parchment grain, burnt jagged bottom on Note `05`, ink scribble redaction on `06_2`, hand-drawn underline on `09`, clumsy zombie handwriting & crossed-out `~~Zombie~~` on `10`, and Dr. Edgar Zomboss's real cursive signature (`AwardSettlement` `ImageSprite` swaps live on Frame 0).
3. **Zero-Flash Loading & 60 FPS Sandbox Translation (4 New IL Hooks — 22 Total):**
   - Hooked `SceneLoadingDefaultView.Timeout`, `SceneLoadingDefaultView._Ready`, and `SceneLoading.PublishState` so loading dots (`Loading . . .` / `Đang tải . . .`) and all 12 scene status texts never flash Chinese.
   - Hooked `SandboxScreen.RefreshState` + `LocaleManager.OnSandboxRefreshState` + 25+ Sandbox status/state rules so live Sandbox UI (`Setup/Battle/Paused/Rebuilding`, `Stacking: OFF/ON`, Inspector HP/Team, status bar) renders 100% cleanly in VI & EN at 60 FPS.
4. **Complete Remaining Screen Localization & Clipping Fixes:**
   - **Daily Challenge:** Translated Difficulty (`Challenge`/`Normal`/`Casual`), Deck Type (`Pre-picked`/`Custom`/`Semi-Custom`/`Conveyor`), Rewards (`Coins`/`Crystals`), Selected status & 13 error strings; fixed Calendar wrap scrollbar (`Hoàn thành X ngày/tháng`) and Row 1 Monthly Award overlap (`Hoàn thành 7 ngày thử thách`).
   - **Online Level Preview, Zen Garden, Almanac Mechanics, Ultimate HUD & Progress Recovery:** Translated `Tags:`, `Uploaded:`, Zen Garden multi-line `Random Sprout` sell confirmation, full Almanac Mechanics directory + hit demos, `Ultimate` (`Cực hạn`) battle HUD suffix, and all Progress Recovery / save-failure dialogs.
   - **UI Clipping & Layout Polish:** Fixed Almanac narrow side-tabs (`T.Tin`/`Info` & `Skin` — zero mid-word wrap), Profile Switcher cloud buttons (`Gửi Lưu Mây`/`Tải Lưu Mây`), Online Level `Lưu`/`Save` & `Đến Trang`, Arena `Thua`/`Loss` (clear of checkboxes), LevelChoose Settings (`Tùy Chỉnh`, `Thường`, `Dạng Lưới [✓]`), Options language row padding, and hid redundant `ĐK`/`PAD` pill on Main Menu.

## Prior Highlights — Wire-Compatible Multiplayer Optimization (`-70%` to `-89.5%` Ping, 100% Official v0.33 Cross-Play)

- **Wire-Compatible Multiplayer Latency & CPU Optimizer (`MultiplayerOptimizer.cs` — Verified on TECNO LG8n + Nubia Neo 2):**
  - Cuts heavy-wave Co-op ping from **`172 – 271 ms` (peak `533 ms` Red 1-bar)** down to **`18 – 80 ms` (Host) / `40 – 159 ms` (Client) even during 40+ zombie flag waves** — a **`-70%` to `-89.5%` latency reduction** with **zero desync** and **`0` `godot:E` errors**.
  - **100% Cross-Play Compatible with Author's Official Chinese v0.33 (`xvwugame.PlantsVsZombies`)** (`NetProtocol v7`, `0.33.0.0`, no breaking ENet compression): verified live across `VI` ↔ `EN` ↔ `Official Chinese v0.33`.
  - Adaptive `ZombieStateReplicator` pacing (`6.9–11.8 Hz`, batch `40 → 18`), adaptive `CharacterStateReplicator` Reliable pacing (`0.08s → 0.12–0.20s`), `CursorReplicator` pacing (`10 Hz`, `8px` deadzone, `2.5s` keepalive), Host no-echo unreliable forwarding, zero-flicker `PlayerStatusPanel._UpdateRowData` hook, **2s Auto-Collect Sun (`SunAutoCollector.cs`)**, **35 Chapter Covers + 661/661 Level Cards & HUD titles**, and **Per-Hero Grid-Snapped Multi-Hero Drag Handles**.

---

## Performance & Size Optimizations (Verified on Hardware)

| Metric | Unoptimized `v0.33` | Optimized `v0.33` | Gain |
| :--- | :---: | :---: | :---: |
| **APK Size** | `394.97 MiB` (`414.2 MB`) | **`258.63 MiB`** (`271.2 MB`) | **`-136.34 MiB` (`-34.5%`)** |
| **Game Preload (`fullWallMs`)** | `36.67 s` | **`27.50 – 28.24 s`** (Helio G99) / **`23.27 s`** (Unisoc T820) | **`-25%` – `-36.5%`** |
| **Character Scenes (`characterSceneMs`)** | `29.15 s` | **`19.84 – 21.01 s`** (G99) / **`17.27 s`** (T820) | **`-28%` – `-40.8%`** |
| **Main Menu Idle CPU (`top`)** | `62.5 – 63.0%` | **`44.4 – 46.0%`** (G99) / **`25.9 – 29.0%`** (T820) | **`-29.4%`** |
| **Online Co-Op Heavy-Wave Ping (2P LAN)** | `172 – 271 ms` (peak **`533 ms`**) | **`18 – 80 ms`** (Host) / **`40 – 159 ms`** (Client, 40+ zom) | **`-70%` – `-89.5%`** |
| **Fonts (`7 .fontdata` + raw TTF)** | `20.60 MiB` | **`0.84 MiB`** (1 shared ZSTD-19) | **`-95.9%`** (`0` missing glyphs) |
| **1,643 Lossless `VP8L` `.ctex`** | `146.82 MiB` | **`36.88 MiB`** (`alpha_quality=100`) | **`-109.94 MiB` (`-74.9%`)** |
| **109 Raw ETC2 `.ctex` (DEFLATE L9)** | `28.48 MiB` | **`15.45 MiB`** | **`-13.03 MiB` (`-45.8%`)** |
| **Runtime Integrity** | `0` errors | **`0` `godot:E` errors** (incl. Sandbox, `cacheHits=651 / cacheMisses=0`) | **100% parity** |

---

## Download & Checksum

| File | Exact Size | SHA-256 |
| :--- | :---: | :--- |
| `PvZ-Hybrid-Remake-0.33-EN-VI-B.0.6.apk` | `271,190,484` B (`258.63 MiB`) | `e6fdbef1b7cad8a41de22e039101a5715745f6f87be69457976427be1d783dc5` |
| [`PvZ-Hybrid-Remake-0.33-Chinese-B.0.6.apk`](https://github.com/Heagon/plants-vs-zombies-hybrid-remake-android/releases/download/v0.33-B.0.6/PvZ-Hybrid-Remake-0.33-Chinese-B.0.6.apk) | `414,928,977` B (`395.71 MiB`) | `3f6dcd4f60544b3fd75d3e05a8c9e2fc5327f5f0129b5983c7f2b1254ec57653` |

The separate Chinese APK retains the original app ID and includes the Android Sandbox font fix. The package and certificate details below refer to the EN–VI edition.

- **Build ID:** `B.0.6` · **Package ID:** `com.pvzh.rmk` · **Version:** `0.33.0.0` (`versionCode: 3300`)
- **Signing Certificate SHA-256:** `0240760843400889e49e0030ea741eace8e6e97d64b47c560d609438943339f2` (`[v2, v3]`)
- Installs cleanly side-by-side with the official Chinese APK (`xvwugame.PlantsVsZombies`) and *PvZ Hybrid Classic* (`com.pvzh.cls`). Update over any previous `v0.33` build without uninstalling to keep 100% of your save data.

---

## Tóm Tắt Nhanh (`[VI]`)
1. Tải 1 tệp duy nhất **`PvZ-Hybrid-Remake-0.33-EN-VI-B.0.6.apk`** (`258.63 MiB`, yêu cầu `Android 8.0+ arm64-v8a`), cài đè trực tiếp không cần gỡ bản cũ để giữ nguyên 100% save.
2. **Tổng kiểm tra thực chiến trên TECNO LG8n & khắc phục trọn 14 lỗi dịch/giao diện/runtime (`0` lỗi `godot:E`):** sửa lỗi thiếu font chữ hoa/thường `SIMHEI.TTF` trên Sandbox Android, **Việt/Anh hóa toàn bộ 11 lá thư cốt truyện** (`ExperimentalLogNote01`–`10` + `06_2` giữ nguyên mép cháy xém, bôi đen bí mật & chữ ký gốc Tiến sĩ Edgar), xóa hoàn toàn nháy chữ Trung lúc chuyển cảnh & trong Sandbox 60 FPS, dịch đủ Thử Thách Hằng Ngày, Xem Trước Màn Trực Tuyến, Bán Mầm Vườn Thiền, Sổ Tay Cơ Chế, Khôi Phục Save, và căn gọn hết các nút bị cắt chữ (`T.Tin`/`Skin`, `Thua`/`Loss`, `Gửi/Tải Lưu Mây`, `Dạng Lưới`, `Lưu`, `Đến Trang`).
3. **Giữ trọn mọi nâng cấp trước:** tối ưu Đấu Mạng giảm `-70%` đến `-89.5%` ping (chơi chéo 100% với bản Trung gốc v0.33), Tự nhặt Mặt Trời 2 giây (`Nhặt MT:BẬT`), trọn 35 bìa Chương + 661 thẻ Màn & tên màn HUD, và nút kéo đa Hero khớp ô lưới.

---

## Credits & Official Attribution · Ghi Nhận Tác Giả & Bản Quyền
- **Original Game (*植物大战僵尸：杂交版重制版* / *PvZ Hybrid Remake v0.33*):**
  - Official Website: https://www.pvzhe.com/
  - **潜艇伟伟迷 (Qianting Weiweimi)** — Original Creator & Designer: https://space.bilibili.com/97213827
  - **虚无今天摸鱼 (`xvwugame`)** — Godot 4.7 Remake Lead Programmer: https://space.bilibili.com/188860676
  - **一只吴铭仕哒** — Lead Artist: https://space.bilibili.com/102697920
- **Bilingual EN/VI Localization, Optimization & Android Touch Assist:** **Heagon** (https://github.com/Heagon/pvz-hybrid-remake-android)
- **Full Credits, Open-Source Libraries & Copyright Notice:** **[`CREDITS.md`](https://github.com/Heagon/pvz-hybrid-remake-android/blob/main/CREDITS.md)**
- *Plants vs. Zombies* is a registered trademark of **Electronic Arts Inc. (EA) / PopCap Games** (https://www.ea.com/games/plants-vs-zombies). 100% free, ad-free, non-commercial community localization.
