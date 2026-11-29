# PvZ Hybrid Remake Android APK – Song ngữ Anh–Việt

Unofficial Plants vs. Zombies: Hybrid Remake Android APK with English and Vietnamese in one build.

[Download APK](#downloads) · [Install guide](docs/INSTALL.md) · [Tiếng Việt](README.vi.md) · [Credits & original sources](CREDITS.md#original-sources)

<p align="center">
  <img src="assets/hero-en.svg" width="880" alt="Plants vs. Zombies: Hybrid Remake — Android Bilingual Edition">
</p>

<p align="center">
  <a href="https://github.com/Heagon/plants-vs-zombies-hybrid-remake-android/releases/tag/v0.33-B.0.6"><img src="https://img.shields.io/badge/Release-v0.33--B.0.6-238636?style=flat-square&logo=android&logoColor=white" alt="Release v0.33-B.0.6"></a>
  <a href="docs/INSTALL.md"><img src="https://img.shields.io/badge/Android-8.0%2B_(arm64)-1f6feb?style=flat-square" alt="Android 8.0+ arm64"></a>
  <a href="docs/TOUCH_CONTROLS.md"><img src="https://img.shields.io/badge/Touch_Assist-D--Pad_%26_R--Click-8957e5?style=flat-square" alt="Touch Assist Built-in"></a>
  <a href="CREDITS.md"><img src="https://img.shields.io/badge/Package_ID-com.pvzh.rmk-2ea043?style=flat-square" alt="Package com.pvzh.rmk"></a>
</p>

<p align="center">
  <a href="README.vi.md"><img src="assets/lang-vi.svg" height="38" alt="[VI] Bản Việt Hóa"></a>&nbsp;&nbsp;
  <a href="README.md"><img src="assets/lang-en-active.svg" height="38" alt="[EN] English (Active)"></a>
</p>

<p align="center">
  <sub>🌐 <b>Đổi ngôn ngữ trang:</b> Bấm <b><a href="README.vi.md">[VI] Bản Việt Hóa</a></b> để xem hướng dẫn Tiếng Việt</sub>
</p>

<p align="center">
  <a href="#downloads"><b>📥 Download APK</b></a> &nbsp;•&nbsp;
  <a href="#performance"><b>⚡ Optimization Benchmarks</b></a> &nbsp;•&nbsp;
  <a href="#touch-assist"><b>🎮 Mobile Touch Assist</b></a> &nbsp;•&nbsp;
  <a href="#highlights"><b>✨ Highlights</b></a> &nbsp;•&nbsp;
  <a href="#screenshots"><b>📸 Screenshots</b></a> &nbsp;•&nbsp;
  <a href="#guides"><b>📚 Guides</b></a> &nbsp;•&nbsp;
  <a href="#credits"><b>👥 Credits</b></a>
</p>

---

<a id="downloads"></a>
## 📥 Single Unified Bilingual APK — `v0.33-B.0.6` (Latest)

> [!TIP]
> **One APK — Instant Live Language Switching (`EN` ↔ `VI` ↔ `中文`):** No need to download separate APKs per language. On first launch, the game auto-detects your phone's language (`Tiếng Việt` on Vietnamese phones, `English` otherwise) and lets you switch live anytime from the **Main Menu pill**, **Options dialog**, or **in-battle `PAD` bar** with **zero restart and 100% save preservation**.

Full release details, checksums & per-build history: **[GitHub Release `v0.33-B.0.6`](https://github.com/Heagon/plants-vs-zombies-hybrid-remake-android/releases/tag/v0.33-B.0.6)** · **[All Builds (`CHANGELOG.md`)](CHANGELOG.md)**

| Package | Size | Summary | Direct Download |
| :--- | :---: | :--- | :---: |
| **`PvZ-Hybrid-Remake-0.33-EN-VI-B.0.6.apk`** | `258.63 MiB` (`271.2 MB`) | Optimized **Godot 4.7 + .NET 9 ARM64** build (**`-34.5%` smaller**, **`-26.3%` faster preload**, **`-29%` lower menu CPU**, **`-70%` to `-89.5%` lower Co-op battle ping** with **100% official v0.33 cross-play**, plus Android **`SandboxScreen.tscn` `SIMHEI.TTF` fix**) with complete **English + Vietnamese** localization (**3,959 `OptimizedTranslation` + 5,928 extra UI entries**, **164 × 2 localized WebP textures** incl. all **11 Story Parchment Letters** & **35 Chapter Covers**, **661/661 localized Level Cards & HUD titles**, zero-flash **Loading** & **60 FPS Sandbox**, full **Multiplayer** & **Star Exchange**, **single deduplicated `878 KB` ZSTD-19 Unicode font**) and built-in **Mobile Touch Assist + 2s Auto-Collect Sun** | <a href="https://github.com/Heagon/plants-vs-zombies-hybrid-remake-android/releases/download/v0.33-B.0.6/PvZ-Hybrid-Remake-0.33-EN-VI-B.0.6.apk"><img src="assets/btn-dl-en-stable.svg" height="30" alt="Download APK"></a> |

<details>
<summary><b>🔐 APK Verification &amp; SHA-256 Checksum</b></summary>

- **Package Name:** `com.pvzh.rmk` · **Version:** `0.33.0.0` (`versionCode: 3300`) · **Build:** `B.0.6`
- **Signing Certificate SHA-256:** `0240760843400889e49e0030ea741eace8e6e97d64b47c560d609438943339f2` (`[v2, v3]`)

| File | Exact Bytes | SHA-256 |
| :--- | :---: | :--- |
| `PvZ-Hybrid-Remake-0.33-EN-VI-B.0.6.apk` | `271,190,484` | `e6fdbef1b7cad8a41de22e039101a5715745f6f87be69457976427be1d783dc5` |

</details>

---

<a id="performance"></a>
## ⚡ Performance &amp; Size Optimizations (Verified on Hardware)

Measured directly on physical ARM64 hardware (**TECNO LG8n / MediaTek Helio G99**, Android 12, Vulkan 1.1.177) with **100% gameplay, animation, localization & save parity** (`0` `godot:E` errors, `SpriteCacheBinding cacheHits=651 / cacheMisses=0`):

| Metric | Unoptimized `v0.33` | Optimized `v0.33` | Improvement |
| :--- | :---: | :---: | :---: |
| **APK File Size** | `394.97 MiB` (`414.2 MB`) | **`258.63 MiB`** (`271.2 MB`) | **`-136.34 MiB` (`-34.5%`)** |
| **Game Preload (`fullWallMs`)** | `36.67 s` | **`27.02 s`** (G99) / **`23.27 s`** (T820) | **`-26.3%` – `-36.5%`** |
| **Character Scenes (`characterSceneMs`, 663 roots)** | `29.15 s` | **`19.84 s`** | **`-9.31 s` (`-31.9%`)** |
| **Main Menu Idle CPU (`top`)** | `62.5 – 63.0%` | **`44.4 – 46.0%`** | **`-29.4%`** |
| **In-Battle CPU (`top`, Level 1-1)** | `48.1 – 59.5%` (avg `55.5%`) | **`42.8 – 54.5%`** | **`~-12%`** |
| **Online Co-Op Heavy-Wave Ping (LAN, 2P)** | `172 – 271 ms` (peak **`533 ms`**) | **`18 – 80 ms`** (Host) / **`40 – 159 ms`** (Client, 40+ zom) | **`-70%` – `-89.5%`** |
| **Embedded Fonts (7 `.fontdata` + raw TTF)** | `20.60 MiB` | **`0.84 MiB`** (1 shared ZSTD-19) | **`-95.9%`** (`0` missing glyphs) |
| **1,643 Oversized `VP8L` `.ctex` Textures** | `146.82 MiB` | **`36.88 MiB`** (`alpha_quality=100`) | **`-109.94 MiB` (`-74.9%`)** |
| **109 Raw ETC2 `.ctex` Textures (DEFLATE L9)** | `28.48 MiB` | **`15.45 MiB`** | **`-13.03 MiB` (`-45.8%`)** |

**What powers the gains:**
- **Wire-Compatible Multiplayer Optimizer (`MultiplayerOptimizer.cs`, 100% Cross-Play with Official Chinese v0.33):** Adaptive `ZombieStateReplicator` pacing (`6.9–11.8 Hz` + batch `40 → 18` to eliminate UDP MTU fragmentation storms while keeping smooth client `InterpolatePositions`), adaptive `CharacterStateReplicator` Reliable pacing (`5.0–8.3 Hz`) to reduce Head-of-Line blocking, `CursorReplicator` pacing (`10 Hz`, `8px` deadzone, `2.5s` keepalive), and Host no-echo unreliable forwarding (`0` echoed packets in 2-player rooms). Verified cross-play across `VI` ↔ `EN` ↔ **Official Chinese v0.33** (`xvwugame.PlantsVsZombies`).
- **Contention-Tuned ARM64 Multi-Core Preload (`FastResourceLoader.cs`):** Early `Loading._Ready()` parallel prefetch of both Visual (`96 MiB`) & Pose (`64 MiB`) `Texture2DArray`s + big.LITTLE-tuned `threads=4` loading for heavy categories and throttled progress publishing (`80 ms` interval).
- **Zero-Sweep Event-Driven UI Runtime (`LocaleManager.cs` & `TouchAssistController.cs`):** Replaced recursive SceneTree sweeps with a flat `SceneTree.NodeAdded` registry, zero per-frame closure allocations, dirty-flagged overlay layout (`0` layout calls/frame during battle), and per-battle cached `CanMowerMove()` detection.
- **Asset & Config Tuning:** Subsetted & deduplicated single `878 KB` ZSTD-19 font shared across all 7 `.ttf.import` slots, lossless-alpha WebP re-encoding of 1,643 `VP8L` `.ctex` files, DEFLATE level 9 APK compression, and disabled blocking `flush_stdout_on_print` / disk `enable_file_logging` in `project.binary`.

---

<a id="touch-assist"></a>
## 🎮 Mobile Touch Assist — Solving Every PC-Only Mechanic

Many modes and plants in *PvZ Hybrid Remake v0.33* rely on PC keyboard (`WASD`), right-click cancel, mouse-wheel zoom, or tight desktop double-clicks. This APK embeds a native **Godot 4.7 C# Touch Assist layer (`PvzheAddon.dll`)** that only appears when needed:

| PC-Only Mechanic | Affected Modes / Plants | Built-in Android Solution |
| :--- | :--- | :--- |
| **Hero / `WASD` Movement** | Only the **19 `CanMowerMove` stages** (all 15 **Shooting Mode** levels, Challenge `2-3`, `22-2`, Hybrid Park `1-4`, Apple Trial) + **2 movable plants** (*Super Wall-nut Man*, *Robot*) | **Per-Hero Grid-Snapped Drag Handle** floats above each Hero's head (auto-flips below feet on Row 1 to stay clear of Seed Bank), supports **multiple Heroes / multi-touch**, strictly snaps into valid grid cells (**zero floating**), and **auto-hides immediately when holding any card/shovel/glove** so upgrades & planting work 100% cleanly! Zero clutter on all 723 normal stages; optional compact D-Pad toggle in `PAD` bar on Hero stages. |
| **Right-Click Cancel (`Release`)** | Aiming **23+ Cob Cannons & interactive plants**, holding any **Seed Packet / Shovel / Glove**, or using **Zen Garden tools** | **Context `× CANCEL` Button** pops up automatically on the right edge whenever you aim or hold a card/tool — tap once to cancel cleanly. |
| **Tight Double-Click (`0.25s`)** | *Fire Snow Pea*, *Pow-shroom*, *Energy Bean*, *Magnet-shroom DM*, *Snow Ball*, *Soccer Ball* | Widens mobile double-tap window automatically from **`0.25s` → `0.42s`**. |
| **Whack-a-Zombie Cursor Lag** | **Hammer Mode** (`TowerDefenseHammerMode`) | Hooks `_Input` to snap the hammer directly to exact `InputEventScreenTouch` coordinates on tap-down. |
| **Sandbox Right-Click Pick** | Selecting/cycling overlapping units in **Sandbox Mode** | Dedicated **`R-Click Pick`** toggle button converts taps into right-click unit selection. |
| **Battle Hotkeys, Auto-Sun & Zoom** | Plant HP, Zombie HP, Cards on Top, Multiplayer Players, Camera Zoom, Dropped Sun collection | Draggable **`PAD` / `ĐK`** floating pill expands into a compact quick bar with direct `BattleEventBus` toggles, built-in **2-Second Auto-Collect Sun (`AutoSun:ON` / `Nhặt MT:BẬT`, ON by default — skips explosive/negative/other-player suns)** + live `EN / VI` language switch. |

Read the complete controls breakdown in **[`docs/TOUCH_CONTROLS.md`](docs/TOUCH_CONTROLS.md)**.

---

<a id="highlights"></a>
## ✨ Technical Highlights

- **Native Godot 4.7 + .NET 9 ARM64 Runtime:** Runs natively on Vulkan / OpenGL ES without emulators (`com.pvzh.rmk`, safe side-by-side install alongside official Chinese APK `xvwugame.PlantsVsZombies` and *PvZ Hybrid Classic* `com.pvzh.cls`).
- **100% Bilingual Text Coverage (EN + VI):**
  - **3,959 `OptimizedTranslation` entries** compiled natively into Godot 4.7 `Translate.en.translation` and `Translate.vi.translation` preserving exact `hash_table`/`bucket_table` lookup hashes (`0` leftover CJK, `0` BBCode or placeholder mismatches).
  - **5,928 runtime UI strings** extracted across `.tscn`/`.tres`/`.json`/`.cs` + **200+ dynamic C# runtime formatting rules** + **zero-flash IL hooks on `SceneLoading`, `SandboxScreen`, and `PlayerStatusPanel`** + **source-level `DialogBoxTips`/`DialogBoxChoose` & BBCode-preserving translation** covering **Multiplayer Lobby & Errors**, **Star Exchange**, **Mod Management**, **Custom/Online/Arena/Sandbox/Quiz**, **Daily Challenge Calendar & Level Picker**, **Almanac Mechanics**, **Progress Recovery**, **Zen Garden**, and **Scene Loading**.
- **164 Localized UI, Chapter & Story Note Textures × 2 Languages (328 WebP Assets) + All 661 Level Cards:** Live-swappable Main Menu tombstones, More Modes (`ONLINE CO-OP` / `ĐẤU MẠNG`, `STAR EXCHANGE` / `ĐỔI SAO`), **all 11 Story Parchment Letters** (`ExperimentalLogNote01`–`10` + `06_2` with authentic burnt bottom tear, black-ink redaction, underline, zombie scratch-out & Dr. Edgar Zomboss's real signature), **all 35 Chapter Covers**, **all 661 Level Cards**, Custom Levels plaques, Battle banners, Shop/Trial tabs, and Touch Assist mobile help guide (`HelpMobile` + `HelpPC`).
- **Single Deduplicated Vietnamese & Symbol Unicode Font (`0` Missing Glyphs):** All 7 game `.ttf.import` slots share a single **`878 KB` ZSTD-19** subsetted `.fontdata` (`PvZ2-VH Bold` augmented with enclosed numerals & symbols `①`–`⑩`, arrows, `★`, `✓`, `═`) — shrinking embedded fonts by **`-95.9%`** while verified **`0` missing glyphs** across all EN + VI + ZH strings.

---

<a id="screenshots"></a>
## 📸 Real Android Device Screenshots (`arm64-v8a`)

Captured directly on physical Android hardware across **`[EN] English`** and **`[VI] Tiếng Việt`**:

| Title & Loading (`[EN]`) | Main Menu & Live Lang Switch (`[EN]`) |
| :---: | :---: |
| <img src="screenshots/en_01_title.png" width="420" alt="English Title Screen"> | <img src="screenshots/en_02_main_menu.png" width="420" alt="English Main Menu"> |
| **Options & Built-in Language Row (`[EN]`)** | **Plants Almanac — Full Grid & Stats (`[EN]`)** |
| <img src="screenshots/en_03_options.png" width="420" alt="English Options"> | <img src="screenshots/en_04_almanac.png" width="420" alt="English Almanac"> |
| **Shooting Mode — Auto Virtual D-Pad (`[EN]`)** | **Battle HUD — Touch Assist & `× CANCEL` (`[EN]`)** |
| <img src="screenshots/en_05_shooting_dpad.png" width="420" alt="English Shooting D-Pad"> | <img src="screenshots/en_06_battle_assist.png" width="420" alt="English Battle Assist"> |

<details>
<summary><b>🇻🇳 Preview `[VI]` Bản Việt Hóa Screenshots (6 Screens Side-by-Side)</b></summary>
<br>

| Màn Hình Khởi Động (`[VI]`) | Menu Chính (`[VI]`) |
| :---: | :---: |
| <img src="screenshots/vi_01_title.png" width="410" alt="VI Title"> | <img src="screenshots/vi_02_main_menu.png" width="410" alt="VI Main Menu"> |
| **Menu Cài Đặt & Đổi Ngôn Ngữ (`[VI]`)** | **Sổ Tay Cây Trồng Đầy Đủ Dấu (`[VI]`)** |
| <img src="screenshots/vi_03_options.png" width="410" alt="VI Options"> | <img src="screenshots/vi_04_almanac.png" width="410" alt="VI Almanac"> |
| **Chế Độ Bắn Súng — D-Pad Tự Động (`[VI]`)** | **Chiến Đấu — Thanh `ĐK` & Nút `× HỦY` (`[VI]`)** |
| <img src="screenshots/vi_05_shooting_dpad.png" width="410" alt="VI Shooting D-Pad"> | <img src="screenshots/vi_06_battle_assist.png" width="410" alt="VI Battle Assist"> |

> 👉 Switch to **[`[VI]` Bản Việt Hóa (`README.vi.md`)](README.vi.md)** for full Vietnamese documentation.

</details>

---

<a id="guides"></a>
## 📚 Guides & Open-Source Tooling

| Document | Description |
| :--- | :--- |
| 📖 **[Installation & Troubleshooting (`docs/INSTALL.md`)](docs/INSTALL.md)** | Requirements, side-by-side install, Play Protect notice, and save-safe updates. |
| 📋 **[Build History & Versioning (`CHANGELOG.md`)](CHANGELOG.md)** | Full `B.0.1` → `B.0.6` fix history, commit lineage, SHA-256 hashes & rollback links. |
| 🎮 **[Mobile Touch Assist Guide (`docs/TOUCH_CONTROLS.md`)](docs/TOUCH_CONTROLS.md)** | Complete guide to Virtual D-Pad, Right-Click Cancel, Sandbox Pick, Hammer snap fix & Battle Hotkeys. |
| 🛠️ **[Open-Source Build Pipeline (`tools/README.md`)](tools/README.md)** | Full C# addon (`PvzheAddon`), `Mono.Cecil` patcher, Python translation compiler, font patcher, texture generator, and APK packer. |
| 👥 **[Credits & Acknowledgements (`CREDITS.md`)](CREDITS.md)** | Attribution for original mod creators and open-source tools. |

---

<a id="credits"></a>
## 👥 Credits, Official Sources &amp; Copyright Disclaimer

- **Original Game (*植物大战僵尸：杂交版重制版* / *PvZ Hybrid Remake v0.33*):**
  - **Official Website:** https://www.pvzhe.com/
  - **潜艇伟伟迷 (Qianting Weiweimi)** (Original Creator & Designer): https://space.bilibili.com/97213827
  - **虚无今天摸鱼 (`xvwugame`)** (Godot 4.7 Remake Lead Programmer): https://space.bilibili.com/188860676
  - **一只吴铭仕哒** (Lead Artist): https://space.bilibili.com/102697920
- **Bilingual EN/VI Localization, Font Patching, Textures, Optimization & Mobile Touch Assist:** **Heagon** ([GitHub](https://github.com/Heagon/plants-vs-zombies-hybrid-remake-android)).
- **Full Credits & Open-Source Attribution:** **[`CREDITS.md`](https://github.com/Heagon/plants-vs-zombies-hybrid-remake-android/blob/main/CREDITS.md)**
- *Plants vs. Zombies* is a registered trademark of **Electronic Arts Inc. (EA) / PopCap Games** (https://www.ea.com/games/plants-vs-zombies). This project is a **100% free, ad-free, non-commercial** fan localization. Never pay third parties for this APK.
