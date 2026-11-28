# Plants vs. Zombies: Hybrid Remake `v0.33` — Optimized Bilingual Android APK (`EN` + `VI`) + Per-Hero Touch Assist

Optimized Android bilingual release of **Plants vs. Zombies: Hybrid Remake v0.33** (*植物大战僵尸：杂交版重制版* by **潜艇伟伟迷** & the PvZ Hybrid Remake team), running natively on **Godot 4.7 + .NET 9 ARM64** under package ID **`com.pvzh.rmk`** (`versionCode 3300`).

---

## Latest Update — Wire-Compatible Multiplayer Lag/Ping Optimization (`-69%` to `-89%` Ping, 100% Official v0.33 Cross-Play) + Zero-Flicker Signal Bars & Battle HUD Level Names

- **Wire-Compatible Multiplayer Latency & CPU Optimizer (`MultiplayerOptimizer.cs` — Verified on TECNO LG8n + Nubia Neo 2):**
  - Cuts heavy-wave Co-op ping from **`172 – 271 ms` (peak `533 ms` Red 1-bar)** down to **`18 – 80 ms` (Host) / `40 – 159 ms` (Client) even during 40+ zombie flag waves** — a **`-70%` to `-89.5%` latency reduction** with **zero desync** and **`0` `godot:E` errors**.
  - **100% Cross-Play Compatible with Author's Official Chinese v0.33 (`xvwugame.PlantsVsZombies`)** (`NetProtocol v7`, `0.33.0.0`, no breaking ENet compression): verified live across `VI` ↔ `EN` ↔ `Official Chinese v0.33`.
  - **6 Surgical Networking Optimizations:**
    1. Adaptive `ZombieStateReplicator` pacing (`6.9–11.8 Hz` + `9.1–16.7 Hz` priority vs fixed `20 Hz + 33 Hz`) while clients continue full-framerate `InterpolatePositions()` extrapolation.
    2. Reduced `ZombieStateReplicator.GetBatchKeys` batch size `40 → 18` to prevent 15–20 MTU UDP fragment storms over Wi-Fi.
    3. Adaptive `CharacterStateReplicator` Reliable sync interval (`0.08s → 0.12–0.20s`) to eliminate Reliable-channel Head-of-Line blocking and `Godot.Collections.Dictionary` allocation churn.
    4. `CursorReplicator` pacing (`0.033s → 0.10s`, move threshold `5px → 8px`, idle heartbeat `0.33s → 2.5s`).
    5. Eliminated Host self-echo in `MultiPlayerManager._TryHandleUnreliableEnvelope` (`0` echoed packets in 2-player rooms).
    6. Zero-flicker `PlayerStatusPanel._UpdateRowData` IL hook (`RuntimeBoot.TranslateUiText`) + all **+136 bare Chinese level prefixes** (`5,908` extra UI entries total) so both `PlayerStatusPanel` signal bars and all **661 in-battle bottom-right HUD level titles** render cleanly with zero Chinese flicker.
- **Previous Highlights Kept 100% Intact:**
  - **2s Auto-Collect Sun (`SunAutoCollector.cs`)** with persistent `AutoSun:ON` / `Nhặt MT:BẬT` toggle in `PAD` / `ĐK` (safely skips negative, explosive/trigger, Brain & other players' suns).
  - **All 35 Chapter Covers + All 661/661 Level Cards** localized (`153 × 2 = 306` WebP textures + `HeagonLevelPlaque`), complete **Multiplayer** & **Star Exchange** localization, **Per-Hero Grid-Snapped Multi-Hero Drag Handles** (auto-hides while holding cards/shovel/glove), compact **`VI` / `EN`** Main Menu pill, and full Custom Levels / Mod Management / Daily Challenge localization.

---

## Performance & Size Optimizations (Verified on Hardware)

| Metric | Unoptimized `v0.33` | Optimized `v0.33` | Gain |
| :--- | :---: | :---: | :---: |
| **APK Size** | `394.97 MiB` (`414.2 MB`) | **`257.49 MiB`** (`270.0 MB`) | **`-137.48 MiB` (`-34.8%`)** |
| **Game Preload (`fullWallMs`)** | `36.67 s` | **`27.50 – 28.24 s`** (Helio G99) / **`23.27 s`** (Unisoc T820) | **`-25%` – `-36.5%`** |
| **Character Scenes (`characterSceneMs`)** | `29.15 s` | **`19.84 – 21.01 s`** (G99) / **`17.27 s`** (T820) | **`-28%` – `-40.8%`** |
| **Main Menu Idle CPU (`top`)** | `62.5 – 63.0%` | **`44.4 – 46.0%`** (G99) / **`25.9 – 29.0%`** (T820) | **`-29.4%`** |
| **Online Co-Op Heavy-Wave Ping (2P LAN)** | `172 – 271 ms` (peak **`533 ms`**) | **`18 – 80 ms`** (Host) / **`40 – 159 ms`** (Client, 40+ zom) | **`-70%` – `-89.5%`** |
| **Fonts (`7 .fontdata` + raw TTF)** | `20.60 MiB` | **`0.84 MiB`** (1 shared ZSTD-19) | **`-95.9%`** (`0` missing glyphs) |
| **1,643 Lossless `VP8L` `.ctex`** | `146.82 MiB` | **`36.88 MiB`** (`alpha_quality=100`) | **`-109.94 MiB` (`-74.9%`)** |
| **109 Raw ETC2 `.ctex` (DEFLATE L9)** | `28.48 MiB` | **`15.45 MiB`** | **`-13.03 MiB` (`-45.8%`)** |
| **Runtime Integrity** | `0` errors | **`0` `godot:E` errors** (`cacheHits=651 / cacheMisses=0`) | **100% parity** |

---

## Download & Checksum

| File | Exact Size | SHA-256 |
| :--- | :---: | :--- |
| `PvZ-Hybrid-Remake-0.33-EN-VI.apk` | `269,999,592` B (`257.49 MiB`) | `394f49e1ec24943e2af79377f21b83672e0314607f386a813dece959b57e7655` |

- **Package ID:** `com.pvzh.rmk` · **Version:** `0.33.0.0` (`versionCode: 3300`)
- **Signing Certificate SHA-256:** `0240760843400889e49e0030ea741eace8e6e97d64b47c560d609438943339f2` (`[v2, v3]`)
- Installs cleanly side-by-side with the official Chinese APK (`xvwugame.PlantsVsZombies`) and *PvZ Hybrid Classic* (`com.pvzh.cls`). Update over the previous `v0.33` APK without uninstalling to keep 100% of your save data.

---

## Tóm Tắt Nhanh (`[VI]`)
1. Tải 1 tệp duy nhất **`PvZ-Hybrid-Remake-0.33-EN-VI.apk`** (`257.49 MiB`, yêu cầu `Android 8.0+ arm64-v8a`), cài đè trực tiếp không cần gỡ bản cũ để giữ nguyên 100% save.
2. **Tối ưu Đấu Mạng giảm lag & ping mạnh (`-69%` đến `-89%`):** ping sóng nặng giảm từ **`172 – 271 ms` (đỉnh `533 ms`)** xuống chỉ còn **`18 – 91 ms` (đỉnh 30+ zombie `110 – 164 ms`)** nhờ điều tiết đồng bộ thông minh, giảm phân mảnh gói UDP và chặn Chủ Phòng dội ngược gói con trỏ — vẫn **chơi chéo 100% với bản Trung gốc của tác giả v0.33**.
3. **Bảng tín hiệu không nháy chữ Trung & Việt hóa trọn tên màn góc phải HUD trận đấu** (661/661 màn), cùng trọn bộ tính năng trước đó: **Tự nhặt Mặt Trời sau 2 giây (`Nhặt MT:BẬT`)**, **35 bìa Chương + 661 thẻ Màn**, **Nút kéo đa Hero khớp ô lưới**, trọn **Đấu Mạng** & **Đổi Sao Thưởng**.
