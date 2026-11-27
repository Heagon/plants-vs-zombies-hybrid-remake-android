# Plants vs. Zombies: Hybrid Remake `v0.33` — Bilingual Android APK (`EN` + `VI`) + Mobile Touch Assist

First public Android bilingual release of **Plants vs. Zombies: Hybrid Remake v0.33** (*植物大战僵尸：杂交版重制版* by **潜艇伟伟迷** & the PvZ Hybrid Remake team), running natively on **Godot 4.7 + .NET 9 ARM64** under package ID **`com.pvzh.rmk`** (`versionCode 3300`).

---

## Highlights

- **Single Unified Bilingual APK (`EN` + `VI` + `中文`):** Auto-detects phone locale on first boot (`vi*` → Tiếng Việt, otherwise → English) and switches live anytime from the **Main Menu pill**, **Options dialog**, or **floating `PAD` / `ĐK` bar** with zero restart and 100% save preservation.
- **100% Localization Coverage:**
  - **5,175 strings** translated into natural English and accented Vietnamese (**3,955** native Godot `OptimizedTranslation` entries + **1,220** hardcoded `.tscn`/`.tres`/`.json`/`.cs` UI strings + **83+** dynamic C# runtime formatting patterns).
  - **96 localized UI textures × 2 languages (192 WebP files)** with instant live texture swapping (Main Menu tombstones, signs, Zen Garden watering can, Custom arrow, More Modes, Battle banners, FlagMeter progress, Shop, Trials, Options header, Loading logo, and Touch Assist mobile help guide).
  - **7 patched `RSCC` ZSTD `.fontdata` fonts** with full Vietnamese diacritics + enclosed numerals/symbols (`①`–`⑩`, arrows, `★`, `✓`, `═`) — verified **0 missing glyphs**.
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
| `PvZ-Hybrid-Remake-0.33-EN-VI.apk` | `414,161,117` B (`394.97 MiB`) | `b1e33d4eb2afffcbbfcfa88457c22c575228955ba41309f9cca245cd4756ab58` |

- **Package ID:** `com.pvzh.rmk` · **Version:** `0.33.0.0` (`versionCode: 3300`)
- **Signing Certificate SHA-256:** `0240760843400889e49e0030ea741eace8e6e97d64b47c560d609438943339f2` (`[v2, v3]`)
- Installs cleanly side-by-side with the official Chinese APK (`xvwugame.PlantsVsZombies`) and *PvZ Hybrid Classic* (`com.pvzh.cls`).

---

## Tóm Tắt Nhanh (`[VI]`)
1. Tải 1 tệp duy nhất **`PvZ-Hybrid-Remake-0.33-EN-VI.apk`** (`Android 8.0+ arm64-v8a`, trống ~1 GB).
2. Cài đặt bình thường (cài song song an toàn với bản Trung gốc và Hybrid Classic; khi cập nhật chỉ cần cài đè không gỡ app để giữ nguyên 100% save).
3. Game tự chọn **Tiếng Việt** trên máy đặt Tiếng Việt, hỗ trợ đổi nóng **Tiếng Việt / English / 中文** mọi lúc và tích hợp sẵn **D-Pad ảo + nút `× HỦY` chuột phải + thanh `ĐK`** cho mọi màn chơi kiểu PC.
