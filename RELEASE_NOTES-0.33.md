# Plants vs. Zombies: Hybrid Remake `v0.33` — Optimized Bilingual Android APK (`EN` + `VI`) + Mobile Touch Assist

Optimized Android bilingual release of **Plants vs. Zombies: Hybrid Remake v0.33** (*植物大战僵尸：杂交版重制版* by **潜艇伟伟迷** & the PvZ Hybrid Remake team), running natively on **Godot 4.7 + .NET 9 ARM64** under package ID **`com.pvzh.rmk`** (`versionCode 3300`).

---

## Performance & Size Optimization Update (Verified on TECNO LG8n / Helio G99)

| Metric | Previous `v0.33` | Optimized `v0.33` | Gain |
| :--- | :---: | :---: | :---: |
| **APK Size** | `394.97 MiB` (`414.2 MB`) | **`253.48 MiB`** (`265.8 MB`) | **`-141.49 MiB` (`-35.8%`)** |
| **Game Preload (`fullWallMs`)** | `36.67 s` | **`27.02 s`** | **`-9.65 s` (`-26.3%`)** |
| **Character Scenes (`characterSceneMs`)** | `29.15 s` | **`19.84 s`** | **`-9.31 s` (`-31.9%`)** |
| **Main Menu Idle CPU (`top`)** | `62.5 – 63.0%` | **`44.4 – 46.0%`** | **`-29.4%`** |
| **In-Battle CPU (`top`, Level 1-1)** | `48.1 – 59.5%` | **`42.8 – 54.5%`** | **`~-12%`** |
| **Fonts (`7 .fontdata` + raw TTF)** | `20.60 MiB` | **`0.84 MiB`** (1 shared ZSTD-19) | **`-95.9%`** (`0` missing glyphs) |
| **1,643 Lossless `VP8L` `.ctex`** | `146.82 MiB` | **`36.88 MiB`** (`alpha_quality=100`) | **`-109.94 MiB` (`-74.9%`)** |
| **109 Raw ETC2 `.ctex` (DEFLATE L9)** | `28.48 MiB` | **`15.45 MiB`** | **`-13.03 MiB` (`-45.8%`)** |
| **Runtime Integrity** | `0` errors | **`0` `godot:E` errors** (`cacheHits=651 / cacheMisses=0`) | **100% parity** |

- **Engine & Runtime (`PvzheAddon.dll`):** Early dual `Texture2DArray` prefetch on `Loading._Ready()`, ARM64 big.LITTLE contention-tuned multi-core preload (`threads=4`) + throttled UI progress, event-driven `SceneTree.NodeAdded` zero-sweep localization registry, instant `SceneLoading` overlay translation, dirty-flagged zero-layout-per-frame Touch Assist UI, and disabled blocking stdout flush / disk file logging in `project.binary`.
- **Assets & Packaging:** Subsetted (`7,411 → 2,855` glyphs + 28 symbols, 100% EN/VI/ZH coverage) single deduplicated `878 KB` ZSTD-19 `.fontdata` shared across all 7 font slots, lossless-alpha WebP re-encoding of 1,643 oversized `.ctex` textures, pruned duplicates from APK & `assets.sparsepck`, and DEFLATE level 9 compression.

---

## Highlights

- **Single Unified Bilingual APK (`EN` + `VI` + `中文`):** Auto-detects phone locale on first boot (`vi*` → Tiếng Việt, otherwise → English) and switches live anytime from the **Main Menu pill**, **Options dialog**, or **floating `PAD` / `ĐK` bar** with zero restart and 100% save preservation.
- **100% Localization Coverage:**
  - **5,175 strings** translated into natural English and accented Vietnamese (**3,955** native Godot `OptimizedTranslation` entries + **1,220** hardcoded `.tscn`/`.tres`/`.json`/`.cs` UI strings + **83+** dynamic C# runtime formatting patterns).
  - **96 localized UI textures × 2 languages (192 WebP files)** with instant live texture swapping (Main Menu tombstones, signs, Zen Garden watering can, Custom arrow, More Modes, Battle banners, FlagMeter progress, Shop, Trials, Options header, Loading logo, and Touch Assist mobile help guide).
  - **Single deduplicated `878 KB` ZSTD-19 `.fontdata`** shared across all 7 game fonts with full Vietnamese diacritics, CJK support, and enclosed numerals/symbols (`①`–`⑩`, arrows, `★`, `✓`, `═`) — verified **0 missing glyphs**.
- **Built-in Mobile Touch Assist (`PvzheAddon.dll`) for PC-Only Mechanics:**
  - **Auto-Appearing Virtual D-Pad** (`▲ ▼ ◀ ▶` + `NEXT`/`ĐỔI` target cycler + hold-to-repeat) for all **37 `CanMowerMove` levels** (all 15 Shooting Mode levels, Challenge `2-3`, `22-2`, Hybrid Park `1–4`) and `DragMoveComponent` plants (*Super Wall-nut Man*, *Robot*).
  - **Context `× CANCEL` / `× HỦY` (Right-Click) Button** whenever aiming 23+ Cob Cannons / interactive plants or holding a Seed Packet, Shovel, Glove, or Zen Garden tool.
  - **Sandbox `R-Click Pick` Toggle** to select/cycle overlapping units on the same tile.
  - **Whack-a-Zombie Instant Touch-Snap** (`TowerDefenseHammerMode._Input` hook) & widened **`0.42s`** mobile double-tap window.
  - **Draggable `PAD` / `ĐK` Battle Quick Bar** with direct `BattleEventBus` toggles for **Plant HP**, **Zombie HP**, **Cards Top**, **Zoom `+/-`**, **Players** (Multiplayer), **D-Pad Mode (`Auto/On/Off`)**, and **live `EN / VI` switch**.

---

## Download & Checksum

| File | Exact Size | SHA-256 |
| :--- | :---: | :--- |
| `PvZ-Hybrid-Remake-0.33-EN-VI.apk` | `265,790,358` B (`253.48 MiB`) | `de8fed26572209f0bd73f1be38bd7e67b4e01dbe185ccd85a2a56e7324f33de3` |

- **Package ID:** `com.pvzh.rmk` · **Version:** `0.33.0.0` (`versionCode: 3300`)
- **Signing Certificate SHA-256:** `0240760843400889e49e0030ea741eace8e6e97d64b47c560d609438943339f2` (`[v2, v3]`)
- Installs cleanly side-by-side with the official Chinese APK (`xvwugame.PlantsVsZombies`) and *PvZ Hybrid Classic* (`com.pvzh.cls`). Update over the previous `v0.33` APK without uninstalling to keep 100% of your save data.

---

## Tóm Tắt Nhanh (`[VI]`)
1. Tải 1 tệp duy nhất **`PvZ-Hybrid-Remake-0.33-EN-VI.apk`** (`253.48 MiB`, nhẹ hơn `-141.5 MiB` so với bản gốc, yêu cầu `Android 8.0+ arm64-v8a`).
2. Cài đè trực tiếp lên bản `v0.33` cũ không cần gỡ app để giữ nguyên 100% save (cài song song an toàn với bản Trung gốc và Hybrid Classic).
3. Nạp game nhanh hơn `-26.3%`, giảm `-29%` CPU ngoài menu, tự chọn **Tiếng Việt** trên máy đặt Tiếng Việt, hỗ trợ đổi nóng **Tiếng Việt / English / 中文** mọi lúc và tích hợp sẵn **D-Pad ảo + nút `× HỦY` chuột phải + thanh `ĐK`** cho mọi màn chơi kiểu PC.
