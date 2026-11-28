# Plants vs. Zombies: Hybrid Remake `v0.33` — Optimized Bilingual Android APK (`EN` + `VI`) + Per-Hero Touch Assist

Optimized Android bilingual release of **Plants vs. Zombies: Hybrid Remake v0.33** (*植物大战僵尸：杂交版重制版* by **潜艇伟伟迷** & the PvZ Hybrid Remake team), running natively on **Godot 4.7 + .NET 9 ARM64** under package ID **`com.pvzh.rmk`** (`versionCode 3300`).

---

## Latest Update — 2s Auto-Collect Sun, All 35 Chapter Covers + 661 Level Cards, Complete Multiplayer & Star Exchange (Verified on TECNO LG8n + Nubia Neo 2)

- **Auto-Collect Sun After 2.0s on Ground (`SunAutoCollector.cs`):**
  - Automatically collects dropped Sun once it has rested on the ground for **≥ 2.0 seconds** (paused cleanly when the game is paused).
  - Enabled by default with a persistent **`AutoSun:ON` / `Nhặt MT:BẬT`** toggle button inside the battle **`PAD` / `ĐK`** bar (`user://heagon_autosun.txt`).
  - Safely skips negative/enemy suns (`GetCollectValue() <= 0`), tactical explosive/trigger suns (`Doom`, `Ice`, `Jalapeno`, `Magic`), Brain Sun (already auto-collects), and remote players' suns in Multiplayer (`AccountOwned`), while tracking object-pool reuse via `_leaseVersion`.
- **Localized Baked Level & Chapter Card Art (Zero Chinese Left on Level Select):**
  - **All 35 Chapter Covers** (24 unlocked + 11 locked across Adventure, Challenge, Survival, Puzzle, MiniGames, Shooting, IZM2, Hybrid Park & Star Exchange) rendered as crisp color-themed WebP banners (`153 × 2 = 306` localized WebP textures total) with live EN ↔ VI ↔ 中文 switching.
  - **All 661/661 Level Cards** localized via `heagon_level_cards.json` (`48 KB`) and a 100% opaque runtime plaque (`HeagonLevelPlaque`) cleanly covering baked Chinese card titles while preserving full level art and auto-hiding in `中文` mode.
- **Complete Multiplayer (`Đấu Mạng` / `Online Co-Op`) & Star Exchange (`Đổi Sao Thưởng`) Localization:**
  - Fixed More Modes tombstone (`ONLINE CO-OP` / `ĐẤU MẠNG`), all 34 `MultiPlayerManager` network/sync messages, `PlayerStatusPanel` signal-bar labels, `DialogBoxBattleFail`, and `DialogBoxMultiplayerLobby` (`SelectMode` → `InputIp` `RichTextLabel.GetParsedText()` fix).
  - Translated all 3 Star Exchange chapter banners (`VASEBREAKER` / `ĐẬP BÌNH`, `I, ZOMBIE` / `TÔI LÀ ZOMBIE`, `CLASSIC MINI-GAMES` / `MINI GAME CỔ ĐIỂN`) and fixed `DialogBoxTips` & `DialogBoxChoose` at the source (`tips.text` / `choose.text` + BBCode-preserving unwrap), so popups like `"Not enough Stars"` / `"Bạn không đủ Sao"` render cleanly everywhere without being overwritten by `_PhysicsProcess`.
- **Previous Highlights Kept 100% Intact:**
  - **Per-Hero Grid-Snapped Multi-Hero Drag Handles** (zero clutter on 723 normal stages, auto-flip on Row 1, auto-hide when holding cards/shovel/glove so planting & Hero upgrades work 100% cleanly), ultra-compact **`VI` / `EN`** Main Menu pill, and full Custom Levels / Mod Management / HelpMobile / Daily Challenge Calendar localization.

---

## Performance & Size Optimizations (Verified on Hardware)

| Metric | Unoptimized `v0.33` | Optimized `v0.33` | Gain |
| :--- | :---: | :---: | :---: |
| **APK Size** | `394.97 MiB` (`414.2 MB`) | **`257.48 MiB`** (`270.0 MB`) | **`-137.49 MiB` (`-34.8%`)** |
| **Game Preload (`fullWallMs`)** | `36.67 s` | **`27.50 – 28.24 s`** (Helio G99) / **`23.27 s`** (Unisoc T820) | **`-25%` – `-36.5%`** |
| **Character Scenes (`characterSceneMs`)** | `29.15 s` | **`19.84 – 21.01 s`** (G99) / **`17.27 s`** (T820) | **`-28%` – `-40.8%`** |
| **Main Menu Idle CPU (`top`)** | `62.5 – 63.0%` | **`44.4 – 46.0%`** (G99) / **`25.9 – 29.0%`** (T820) | **`-29.4%`** |
| **Fonts (`7 .fontdata` + raw TTF)** | `20.60 MiB` | **`0.84 MiB`** (1 shared ZSTD-19) | **`-95.9%`** (`0` missing glyphs) |
| **1,643 Lossless `VP8L` `.ctex`** | `146.82 MiB` | **`36.88 MiB`** (`alpha_quality=100`) | **`-109.94 MiB` (`-74.9%`)** |
| **109 Raw ETC2 `.ctex` (DEFLATE L9)** | `28.48 MiB` | **`15.45 MiB`** | **`-13.03 MiB` (`-45.8%`)** |
| **Runtime Integrity** | `0` errors | **`0` `godot:E` errors** (`cacheHits=651 / cacheMisses=0`) | **100% parity** |

---

## Download & Checksum

| File | Exact Size | SHA-256 |
| :--- | :---: | :--- |
| `PvZ-Hybrid-Remake-0.33-EN-VI.apk` | `269,987,303` B (`257.48 MiB`) | `a052d5f58d5f0de986128d9ee784144ff48c98354de903536971d1b7ed96f320` |

- **Package ID:** `com.pvzh.rmk` · **Version:** `0.33.0.0` (`versionCode: 3300`)
- **Signing Certificate SHA-256:** `0240760843400889e49e0030ea741eace8e6e97d64b47c560d609438943339f2` (`[v2, v3]`)
- Installs cleanly side-by-side with the official Chinese APK (`xvwugame.PlantsVsZombies`) and *PvZ Hybrid Classic* (`com.pvzh.cls`). Update over the previous `v0.33` APK without uninstalling to keep 100% of your save data.

---

## Tóm Tắt Nhanh (`[VI]`)
1. Tải 1 tệp duy nhất **`PvZ-Hybrid-Remake-0.33-EN-VI.apk`** (`257.48 MiB`, yêu cầu `Android 8.0+ arm64-v8a`), cài đè trực tiếp không cần gỡ bản cũ để giữ nguyên 100% save.
2. **Tự động nhặt Mặt Trời sau 2 giây rơi xuống đất:** bật sẵn mặc định, có nút **`Nhặt MT:BẬT`** ngay trong thanh **`ĐK`** trong trận để bật/tắt tùy ý; tự bỏ qua mặt trời bẫy/nổ (`Doom`/`Ice`/`Jalapeno`/`Magic`), mặt trời âm điểm và mặt trời của người chơi khác khi Đấu Mạng.
3. **Việt hóa + Tiếng Anh trọn vẹn 35 bìa Chương + toàn bộ 661 thẻ Màn Chơi** (che mờ đục 100% chữ Trung in sẵn trong ảnh thẻ, đổi ngôn ngữ nóng tức thì).
4. **Hoàn thiện 100% Đấu Mạng (`ĐẤU MẠNG`, nhập IP phòng, toàn bộ lỗi đồng bộ & trạng thái kết nối) và Đổi Sao Thưởng** (3 bìa chương + mọi hộp thoại thông báo `DialogBoxTips`/`DialogBoxChoose` như *"Bạn không đủ Sao"*).
