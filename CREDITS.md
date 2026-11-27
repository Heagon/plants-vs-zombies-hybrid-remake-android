# 👥 Credits & Acknowledgements · Đội Ngũ Thực Hiện & Tri Ân

<p align="center">
  <a href="README.md"><b>← [EN] English Home</b></a> &nbsp;•&nbsp;
  <a href="README.vi.md"><b>← [VI] Trang Chủ Tiếng Việt</b></a>
</p>

---

## [EN] English

### 1. Original Game (*Plants vs. Zombies: Hybrid Remake* / 植物大战僵尸：杂交版重制版)
- **Original Mod Creators & Developers:** **潜艇伟伟迷 (Qianting Weiweimi)** and the **PvZ Hybrid Remake Development Team (`xvwugame` / `pvzhe.com`)**.
- **Upstream Build:** Official Android ARM64 release **v0.33** (Godot 4.7.0 + C# / .NET 9).

### 2. Bilingual EN + VI Localization, Font Patching & Mobile Touch Assist
- **Maintained by:** **Heagon** (`https://github.com/Heagon/pvz-hybrid-remake-android`)
  - **100% Bilingual Text Localization:** Translated all **5,175 strings** into natural English and accented Vietnamese — **3,955 `OptimizedTranslation` entries** compiled natively into Godot 4.7 `Translate.en.translation` & `Translate.vi.translation`, **1,220 hardcoded UI strings** across `.tscn`/`.tres`/`.json`/`.cs`, plus **83+ dynamic C# interpolated runtime patterns**.
  - **92 Localized UI Textures × 2 Languages (184 WebP Assets):** Redrawn Main Menu signs, tombstones, battle banners, Shop tabs, Try-Level tabs, Star Exchange, Online Level Exchange, Loading logo, and Touch Assist mobile help guide.
  - **Full Vietnamese Unicode & Symbol Fonts:** Patched all 7 game Godot `RSCC` ZSTD `.fontdata` assets with **PvZ2-VH Bold** augmented with missing enclosed numerals & symbols (`①`–`⑩`, arrows, `★`, `✓`, `═`) — 0 missing glyphs across all 5,175 EN + VI strings.
  - **Native C# Bilingual & Touch Assist Module (`PvzheAddon.dll` + Mono.Cecil Hook Patcher):** Live EN ↔ VI ↔ ZH switching without restart or save loss, auto-appearing Virtual D-Pad for all 37 `CanMowerMove` Shooting/Challenge/Hybrid Park levels and `DragMoveComponent` plants, context-aware `× CANCEL` (Right-Click) button, Sandbox Right-Click unit picker, Whack-a-Zombie instant touch-snap fix, widened `0.42s` mobile double-tap window, and draggable Battle Hotkeys quick bar.

### 3. Open-Source Tooling & Disclaimer
- **Tools & Libraries:** [Godot Engine](https://godotengine.org/) · [.NET 9](https://dotnet.microsoft.com/) · [Mono.Cecil](https://github.com/jbevain/cecil) · [ILSpy](https://github.com/icsharpcode/ILSpy) · [fontTools](https://github.com/fonttools/fonttools) · [Pillow](https://python-pillow.org/) · [Apktool](https://apktool.org/) · [uber-apk-signer](https://github.com/patrickfav/uber-apk-signer) · [Zstandard](https://github.com/facebook/zstd).
- **Disclaimer:** *Plants vs. Zombies* is a registered trademark of **Electronic Arts Inc. (EA) / PopCap Games**. All rights to *Plants vs. Zombies: Hybrid Remake* belong to **潜艇伟伟迷** and the original development team. This project is **100% free, ad-free, and non-commercial**.

---

<a id="vi-bản-việt-hóa"></a>
## [VI] Bản Việt Hóa

### 1. Đội Ngũ Tác Giả Game Gốc (*植物大战僵尸：杂交版重制版* / *PvZ Hybrid Remake*)
- **Tác giả & Đội ngũ phát triển gốc:** **潜艇伟伟迷 (Qianting Weiweimi)** và nhóm phát triển **PvZ Hybrid Remake (`xvwugame` / `pvzhe.com`)**.
- **Phiên bản nguồn:** Bản Android ARM64 chính thức **v0.33** (Godot 4.7.0 + C# / .NET 9).

### 2. Việt Hóa, Anh Hóa, Vá Font & Lớp Hỗ Trợ Cảm Ứng Android
- **Thực hiện & duy trì bởi:** **Heagon** (`https://github.com/Heagon/pvz-hybrid-remake-android`)
  - **Bản địa hóa 100% Song Ngữ VI + EN:** Dịch đầy đủ toàn bộ **5.175 chuỗi văn bản** gồm **3.955 mục `OptimizedTranslation`** biên dịch chuẩn định dạng nhị phân Godot 4.7 (`Translate.en.translation` & `Translate.vi.translation`), **1.220 chuỗi cứng** trong `.tscn`/`.tres`/`.json`/`.cs`, và **83+ mẫu chuỗi động C#**.
  - **92 Ảnh Giao Diện × 2 Ngôn Ngữ (184 Tệp WebP):** Vẽ lại toàn bộ bảng gỗ Menu Chính, bia đá chế độ, banner chiến đấu, thẻ Cửa Hàng, Đấu Thử, Đổi Sao, Chia Sẻ Màn Chơi, Logo tải màn và bảng Hướng Dẫn Mobile.
  - **Vá Font Tiếng Việt Đầy Đủ Dấu & Ký Hiệu:** Nhúng **PvZ2-VH Bold** kèm đủ bộ ký hiệu (`①`–`⑩`, mũi tên, `★`, `✓`, `═`) vào toàn bộ 7 tệp `.fontdata` chuẩn nén ZSTD `RSCC` của Godot 4.7 — **0 ký tự thiếu / 0 ô vuông** trên toàn bộ 5.175 chuỗi.
  - **Mô-đun C# Song Ngữ & Hỗ Trợ Cảm Ứng (`PvzheAddon.dll` + Mono.Cecil):** Đổi nóng Tiếng Việt ↔ Tiếng Anh ↔ Tiếng Trung không cần khởi động lại, D-Pad ảo tự động hiện cho toàn bộ 37 màn `CanMowerMove` & cây di chuyển, nút `× HỦY` (chuột phải) theo ngữ cảnh, nút Chọn Chuột Phải trong Sandbox, sửa trễ búa Đập Chuột Chũi, nới thời gian nhấn đúp `0.42s` và thanh phím tắt nổi `ĐK`.

### 3. Công Cụ Mã Nguồn Mở & Tuyên Bố Phi Lợi Nhuận
- **Công cụ sử dụng:** [Godot Engine](https://godotengine.org/) · [.NET 9](https://dotnet.microsoft.com/) · [Mono.Cecil](https://github.com/jbevain/cecil) · [ILSpy](https://github.com/icsharpcode/ILSpy) · [fontTools](https://github.com/fonttools/fonttools) · [Pillow](https://python-pillow.org/) · [Apktool](https://apktool.org/) · [uber-apk-signer](https://github.com/patrickfav/uber-apk-signer) · [Zstandard](https://github.com/facebook/zstd).
- **Bản quyền:** *Plants vs. Zombies* là thương hiệu của **Electronic Arts Inc. (EA) / PopCap Games**; mọi quyền bản mod *Hybrid Remake* thuộc về **潜艇伟伟迷** và nhóm tác giả gốc. Dự án hoàn toàn **miễn phí 100%, không quảng cáo, phi thương mại**.
