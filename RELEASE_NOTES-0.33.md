# Plants vs. Zombies: Hybrid Remake `v0.33` — Optimized Bilingual Android APK (`EN` + `VI`) + Per-Hero Touch Assist

Optimized Android bilingual release of **Plants vs. Zombies: Hybrid Remake v0.33** (*植物大战僵尸：杂交版重制版* by **潜艇伟伟迷** & the PvZ Hybrid Remake team), running natively on **Godot 4.7 + .NET 9 ARM64** under package ID **`com.pvzh.rmk`** (`versionCode 3300`).

---

## Latest Update — Per-Hero Grid-Snapped Controls & Full Localization Polish (Verified on TECNO LG8n + Nubia Neo 2)

- **Redesigned Per-Hero Drag Handles (Multi-Hero, Strict Grid Snap, Zero Seed-Bank Conflict):**
  - **Zero clutter on all 723 normal stages** — movement handles appear ONLY on the **19 `CanMowerMove` stages** (all 15 Shooting Mode levels, Challenge `2-3`/`22-2`, Hybrid Park `1-4`, Apple Trial) and **2 `DragMoveComponent` plants** (*Super Wall-nut Man*, *Robot*).
  - **One compact `36×36` 4-way arrow handle per movable Hero** (`MouseFilter.Ignore` pure visual + global `TowerDefenseControlNew._Input` router) — supports **moving multiple Heroes independently / multi-touch**, snaps **strictly into valid grid cells** (physically impossible to float off-grid), and **auto-flips below the Hero's feet on Row 1** so it never overlaps the Seed Bank.
  - **100% Planting & Upgrade Compatibility:** Handles **auto-hide immediately** when holding any Seed Card, Hero Upgrade (`PlantCover`), Pumpkin, Shovel, or Glove, and Hook #10 suppresses native `TowerDefenseMowerManager.ProcessMowerInput` so tapping a Hero to upgrade or plant around it works on the first tap without locking or disabling the Seed Bank.
- **Ultra-Compact Language Pill:** Shrunk Main Menu switcher to a sleek **`VI` / `EN`** badge (`42×28`) in the top-right corner.
- **Completed 4 Remaining Localization Areas (+319 entries, +22 textures):**
  - **Custom Levels (`Tự Tạo`):** All 22 LevelEditor / Arena / Sandbox / Mod Levels / Win Quiz plaques, Play Guide manual, and Arena Grand Prize badge localized cleanly (`118 × 2 = 236` WebP textures total).
  - **Mod Management (`Quản Lý Mod`):** Full EN/VI translation of `DialogModManagement` & `XWModToolsPanel` (added `Tree`, `TabBar`, `PopupMenu`, and `Window` support in `LocaleManager.cs`).
  - **Help (`Trợ Giúp`):** Fixed `Help.cs` runtime texture swap so localized `HelpMobile.webp` displays cleanly with updated Per-Hero Touch Assist instructions.
  - **Daily Challenge (`Thử Thách Hằng Ngày`):** Localized `Calendar.cs` month headers (`Thg 11 / 2026` / `Nov 2026`), plus fixed Options `"UI Ngang"` checkbox fit and transitional loading screen text.

---

## Performance & Size Optimizations (Verified on Hardware)

| Metric | Unoptimized `v0.33` | Optimized `v0.33` | Gain |
| :--- | :---: | :---: | :---: |
| **APK Size** | `394.97 MiB` (`414.2 MB`) | **`254.34 MiB`** (`266.7 MB`) | **`-140.63 MiB` (`-35.6%`)** |
| **Game Preload (`fullWallMs`)** | `36.67 s` | **`27.02 s`** (Helio G99) / **`23.27 s`** (Unisoc T820) | **`-26.3%` – `-36.5%`** |
| **Character Scenes (`characterSceneMs`)** | `29.15 s` | **`19.84 s`** (G99) / **`17.27 s`** (T820) | **`-31.9%` – `-40.8%`** |
| **Main Menu Idle CPU (`top`)** | `62.5 – 63.0%` | **`44.4 – 46.0%`** (G99) / **`25.9 – 29.0%`** (T820) | **`-29.4%`** |
| **Fonts (`7 .fontdata` + raw TTF)** | `20.60 MiB` | **`0.84 MiB`** (1 shared ZSTD-19) | **`-95.9%`** (`0` missing glyphs) |
| **1,643 Lossless `VP8L` `.ctex`** | `146.82 MiB` | **`36.88 MiB`** (`alpha_quality=100`) | **`-109.94 MiB` (`-74.9%`)** |
| **109 Raw ETC2 `.ctex` (DEFLATE L9)** | `28.48 MiB` | **`15.45 MiB`** | **`-13.03 MiB` (`-45.8%`)** |
| **Runtime Integrity** | `0` errors | **`0` `godot:E` errors** (`cacheHits=651 / cacheMisses=0`) | **100% parity** |

---

## Download & Checksum

| File | Exact Size | SHA-256 |
| :--- | :---: | :--- |
| `PvZ-Hybrid-Remake-0.33-EN-VI.apk` | `266,692,863` B (`254.34 MiB`) | `c034e2d01b9232f303e1feb6f604fc6950a1dd5ba6cd5caf7941f6dc2427fccf` |

- **Package ID:** `com.pvzh.rmk` · **Version:** `0.33.0.0` (`versionCode: 3300`)
- **Signing Certificate SHA-256:** `0240760843400889e49e0030ea741eace8e6e97d64b47c560d609438943339f2` (`[v2, v3]`)
- Installs cleanly side-by-side with the official Chinese APK (`xvwugame.PlantsVsZombies`) and *PvZ Hybrid Classic* (`com.pvzh.cls`). Update over the previous `v0.33` APK without uninstalling to keep 100% of your save data.

---

## Tóm Tắt Nhanh (`[VI]`)
1. Tải 1 tệp duy nhất **`PvZ-Hybrid-Remake-0.33-EN-VI.apk`** (`254.34 MiB`, yêu cầu `Android 8.0+ arm64-v8a`), cài đè trực tiếp không cần gỡ bản cũ để giữ nguyên 100% save.
2. **Nút kéo thả riêng trên đầu từng Hero:** chỉ hiện ở 19 màn Hero/Bắn Súng & 2 cây di chuyển được, kéo được **nhiều Hero độc lập**, tự động **khớp đúng ô lưới** (không bao giờ lơ lửng), tự lật xuống dưới chân ở Hàng 1 để tránh bảng thẻ, và **tự ẩn khi cầm thẻ** giúp nâng cấp Hero & trồng cây trơn tru 100%.
3. **Việt hóa + Tiếng Anh đầy đủ 100%** cả 4 khu vực Màn Tự Tạo, Quản Lý Mod, Trợ Giúp Mobile và Lịch Thử Thách Hằng Ngày (`Thg 11 / 2026`), kèm nút đổi ngôn ngữ **`VI` / `EN`** siêu gọn ở góc trên phải.
