# 📋 Release History & Build Versioning (`CHANGELOG.md`)

<p align="center">
  <a href="README.md"><b>← [EN] English Home</b></a> &nbsp;•&nbsp;
  <a href="README.vi.md"><b>← [VI] Trang Chủ Tiếng Việt</b></a> &nbsp;•&nbsp;
  <a href="https://github.com/Heagon/pvz-hybrid-remake-android/releases"><b>📦 All GitHub Releases</b></a>
</p>

---

## 🏷️ Build Naming & Traceability Policy · Quy Tắc Đánh Số Bản Build

Every Android APK published from this repository follows a strict, immutable build versioning scheme so users can immediately tell newer builds from older ones, inspect exact fixes, and roll back if needed:

- **APK Filename Format:** `<GameName>-<GameVersion>-<Lang>-B.<major>.<minor>.apk`
  - Example: `PvZ-Hybrid-Remake-0.33-EN-VI-B.0.6.apk`
- **GitHub Release Tag:** `v<GameVersion>-B.<major>.<minor>` (e.g., `v0.33-B.0.6`)
- **Immutable Releases (No Overwriting):** Every new build increments `B.<major>.<minor>` and receives its own dedicated GitHub Release with full changelog, git commit reference, and SHA-256 checksum. Older releases are **never overwritten** (`--clobber` prohibited).

> [!NOTE]
> Builds **`B.0.1` – `B.0.5`** were originally published to a rolling `v0.33` tag before this immutable-release policy took effect; their exact git commits, sizes, SHA-256 hashes, and changelogs are preserved as dedicated Releases for full traceability, while downloadable APK archiving begins permanently with **`B.0.6`** and all subsequent builds (`B.0.7+`).

---

## 📦 Complete `v0.33` Build Timeline (Newest First)

| Build | GitHub Release | Commit | Date (`ICT`) | APK File | Exact Size | SHA-256 | Status |
| :---: | :--- | :---: | :--- | :--- | :---: | :--- | :---: |
| **`B.0.6`** | [`v0.33-B.0.6`](https://github.com/Heagon/pvz-hybrid-remake-android/releases/tag/v0.33-B.0.6) | `a030203` | `2026-11-28` | [`PvZ-Hybrid-Remake-0.33-EN-VI-B.0.6.apk`](https://github.com/Heagon/pvz-hybrid-remake-android/releases/download/v0.33-B.0.6/PvZ-Hybrid-Remake-0.33-EN-VI-B.0.6.apk) | `271,190,484` B (`258.63 MiB`) | `e6fdbef1b7cad8a41de22e039101a5715745f6f87be69457976427be1d783dc5` | **Latest** |
| **`B.0.5`** | [`v0.33-B.0.5`](https://github.com/Heagon/pvz-hybrid-remake-android/releases/tag/v0.33-B.0.5) | `de37451` | `2026-11-28` | `PvZ-Hybrid-Remake-0.33-EN-VI-B.0.5.apk` *(superseded)* | `269,999,592` B (`257.49 MiB`) | `394f49e1ec24943e2af79377f21b83672e0314607f386a813dece959b57e7655` | Historical |
| **`B.0.4`** | [`v0.33-B.0.4`](https://github.com/Heagon/pvz-hybrid-remake-android/releases/tag/v0.33-B.0.4) | `c08102e` | `2026-11-28` | `PvZ-Hybrid-Remake-0.33-EN-VI-B.0.4.apk` *(superseded)* | `269,987,303` B (`257.48 MiB`) | `a052d5f58d5f0de986128d9ee784144ff48c98354de903536971d1b7ed96f320` | Historical |
| **`B.0.3`** | [`v0.33-B.0.3`](https://github.com/Heagon/pvz-hybrid-remake-android/releases/tag/v0.33-B.0.3) | `81c713a` | `2026-11-28` | `PvZ-Hybrid-Remake-0.33-EN-VI-B.0.3.apk` *(superseded)* | `266,692,863` B (`254.34 MiB`) | `c034e2d01b9232f303e1feb6f604fc6950a1dd5ba6cd5caf7941f6dc2427fccf` | Historical |
| **`B.0.2`** | [`v0.33-B.0.2`](https://github.com/Heagon/pvz-hybrid-remake-android/releases/tag/v0.33-B.0.2) | `966654c` | `2026-11-28` | `PvZ-Hybrid-Remake-0.33-EN-VI-B.0.2.apk` *(superseded)* | `265,790,358` B (`253.48 MiB`) | `de8fed26572209f0bd73f1be38bd7e67b4e01dbe185ccd85a2a56e7324f33de3` | Historical |
| **`B.0.1`** | [`v0.33-B.0.1`](https://github.com/Heagon/pvz-hybrid-remake-android/releases/tag/v0.33-B.0.1) | `332b56d` | `2026-11-27` | `PvZ-Hybrid-Remake-0.33-EN-VI-B.0.1.apk` *(superseded)* | `414,161,117` B (`394.97 MiB`) | `b1e33d4eb2afffcbbfcfa88457c22c575228955ba41309f9cca245cd4756ab58` | Historical |

---

## 🔍 Per-Build Fix Summary · Chi Tiết Từng Bản Build

### `v0.33-B.0.6` (`2026-11-28` · `a030203`) — Hardware QA Pass (14 Fixes + All 11 Story Notes)
- Fixed Android case-sensitive font error in official `SandboxScreen.tscn` (`SIMHEI.ttf → SIMHEI.TTF`, **`0` `godot:E` errors**).
- Localized all **11 Story Parchment Letters** (`ExperimentalLogNote01`–`10` + `06_2`, total `164 × 2 = 328` WebP textures) with `AwardSettlement` Frame-0 `ImageSprite` swap.
- Added 4 zero-flash IL hooks (**22 total**): `SceneLoadingDefaultView.Timeout`, `SceneLoadingDefaultView._Ready`, `SceneLoading.PublishState`, `SandboxScreen.RefreshState`.
- Translated Daily Challenge metadata/errors, Online Level Preview (`Tags:`, `Uploaded:`), Zen Garden multi-line Sprout sell dialog, Almanac Mechanics sub-page, `Ultimate` (`极限`) HUD suffix, and Progress Recovery dialogs.
- Fixed UI clipping across Almanac side-tabs (`T.Tin`/`Info` & `Skin`), Profile Switcher cloud buttons, Online Level (`Lưu`, `Đến Trang`), Arena (`Thua`/`Loss`), LevelChoose Settings (`Tùy Chỉnh`, `Thường`, `Dạng Lưới [✓]`), Options language row, and hid redundant `ĐK`/`PAD` pill on Main Menu.

### `v0.33-B.0.5` (`2026-11-28` · `de37451`) — Multiplayer Lag/Ping Optimizer + Zero-Flicker Signal Bar
- Added wire-compatible `MultiplayerOptimizer.cs` (`-70%` to `-89.5%` heavy-wave Co-op ping, **100% official v0.33 cross-play**): adaptive `ZombieStateReplicator` (`6.9–11.8 Hz`, batch `40 → 18`), adaptive `CharacterStateReplicator` (`5.0–8.3 Hz`), `CursorReplicator` (`10 Hz`, `8px`, `2.5s`), Host no-echo unreliable forwarding.
- Added zero-flicker `PlayerStatusPanel._UpdateRowData` IL hook + `+136` bare Chinese battle HUD level prefixes (`5,908` extra UI entries).

### `v0.33-B.0.4` (`2026-11-28` · `c08102e`) — 2s Auto-Collect Sun + 35 Chapter Covers + 661 Level Cards
- Added `SunAutoCollector.cs` (auto-collects safe ground sun after `>= 2.0s`, toggleable via `AutoSun:ON` / `Nhặt MT:BẬT`, skips negative/explosive/Brain/remote suns).
- Localized all **35 Chapter Covers** (`153 × 2 = 306` WebP) + all **661/661 Level Cards** (`HeagonLevelPlaque`).
- Completed Multiplayer Lobby/Errors & Star Exchange localization (`DialogBoxTips`/`DialogBoxChoose` source-level + BBCode preservation).

### `v0.33-B.0.3` (`2026-11-28` · `81c713a`) — Per-Hero Grid-Snapped Drag Handles + Compact Main Menu Pill
- Replaced blocking overlay with per-Hero grid-snapped drag handles (multi-Hero, auto-flips below Row 1, **auto-hides when holding seed/shovel/glove** so Seed Bank & Hero upgrades never lock).
- Added compact `VI` / `EN` Main Menu pill + complete Custom Levels, Mod Manager, Help & Daily Challenge UI translations.

### `v0.33-B.0.2` (`2026-11-28` · `966654c`) — APK Size, Preload & CPU Optimization
- Reduced APK size by **`-35.8%`** (`394.97 → 253.48 MiB`) via 1,643 lossless-alpha WebP `.ctex` re-encoding, single shared `878 KB` ZSTD-19 font (`-95.9%`), and DEFLATE L9.
- Added `FastResourceLoader.cs` (`-26.3%` preload wall time) and `SceneTree.NodeAdded` zero-sweep UI registry (`-29.4%` idle menu CPU).

### `v0.33-B.0.1` (`2026-11-27` · `332b56d`) — Initial Bilingual Android Release
- First unified **EN + VI + 中文** Android APK (`com.pvzh.rmk`, Godot 4.7 + .NET 9 ARM64) with `3,955` native `OptimizedTranslation` entries, `PvZ2-VH Bold` Vietnamese Unicode font, and initial Mobile Touch Assist (`D-Pad`, `× CANCEL`, Hammer snap, Sandbox R-Click, `0.42s` double-tap).

---

## 👥 Credits & Official Sources · Bản Quyền & Tác Giả Gốc
- **Original Game (*植物大战僵尸：杂交版重制版* / *PvZ Hybrid Remake*):** https://www.pvzhe.com/ · **潜艇伟伟迷** (https://space.bilibili.com/97213827) · **虚无今天摸鱼 (`xvwugame`)** (https://space.bilibili.com/188860676) · **一只吴铭仕哒** (https://space.bilibili.com/102697920)
- **Full Credits & Trademark Disclaimer:** **[`CREDITS.md`](https://github.com/Heagon/pvz-hybrid-remake-android/blob/main/CREDITS.md)** (*Plants vs. Zombies* © **Electronic Arts Inc. / PopCap Games**, 100% free & non-commercial).
