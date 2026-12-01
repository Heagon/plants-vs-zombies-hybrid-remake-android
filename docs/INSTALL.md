# 📖 Installation & Troubleshooting · Hướng Dẫn Cài Đặt & Sửa Lỗi

<p align="center">
  <a href="../README.md"><b>← [EN] English Home</b></a> &nbsp;•&nbsp;
  <a href="../README.vi.md"><b>← [VI] Trang Chủ Tiếng Việt</b></a>
</p>

---

## [EN] English

### System Requirements
- **OS:** Android 8.0+ (API 26+)
- **CPU Architecture:** `arm64-v8a` (64-bit ARM)
- **GPU:** Vulkan 1.1+ or OpenGL ES 3.0+ (native Godot 4.7 Mobile renderer)
- **Free Storage:** ~1.0 GB free space
- **RAM:** 4 GB+ recommended

### Installation Steps
1. Choose [EN–VI](../README.md#downloads) for the localized edition or [Chinese](https://github.com/Heagon/plants-vs-zombies-hybrid-remake-android/releases/download/v0.33-B.0.6/PvZ-Hybrid-Remake-0.33-Chinese-B.0.6.apk) for the separate APK with the Android Sandbox font fix.
2. Open the `.apk` file and allow **Install unknown apps** if prompted by Android.
3. For the EN–VI edition, launch **PvZ Hybrid Remake** — it installs under package ID **`com.pvzh.rmk`**, so it can safely coexist side-by-side with the official Chinese APK (`xvwugame.PlantsVsZombies`) and *PvZ Hybrid Classic* (`com.pvzh.cls`).
4. On first launch, the game auto-selects **Tiếng Việt** if your phone language is Vietnamese, or **English** otherwise. You can switch live anytime between **English / Tiếng Việt / 中文** from:
   - The compact **`EN` / `VI`** pill in the top-right corner of the Main Menu,
   - The **Options** dialog (`Language: English | Tiếng Việt | 中文`), or
   - The floating **`PAD` / `ĐK`** Touch Assist quick bar during gameplay.

The Chinese edition uses `xvwugame.PlantsVsZombies`. Back up progress first if you already have a Chinese APK. Android only permits an in-place update when the signatures match.

### Updating Safely (100% Save-Preserving)
- Future updates from this repository use the same package ID (`com.pvzh.rmk`) and the same release signing certificate. Always **install directly over the previous version (Update — never uninstall)** to keep all saves intact.

### FAQ & Troubleshooting
- **Play Protect warning ("Unrecognized developer"):** Normal for community-signed fan localizations. Tap **More details → Install anyway** after verifying the official SHA-256 checksum on the Releases page.
- **How do I move plants in Shooting Mode (`CanMowerMove`) or use Cob Cannons cleanly?** See the full **[Mobile Touch Assist Guide](TOUCH_CONTROLS.md)**.

---

<a id="vi-bản-việt-hóa"></a>
## [VI] Bản Việt Hóa

### Yêu Cầu Cấu Hình
- **Hệ điều hành:** Android 8.0 trở lên (API 26+)
- **Vi xử lý:** `arm64-v8a` (64-bit)
- **Đồ họa:** Hỗ trợ Vulkan 1.1+ hoặc OpenGL ES 3.0+ (engine Godot 4.7 gốc)
- **Bộ nhớ trống:** ~1,0 GB
- **RAM:** Khuyến nghị từ 4 GB trở lên

### Các Bước Cài Đặt
1. Chọn [EN–VI](../README.vi.md#downloads) để dùng Việt hóa hoặc [bản Trung](https://github.com/Heagon/plants-vs-zombies-hybrid-remake-android/releases/download/v0.33-B.0.6/PvZ-Hybrid-Remake-0.33-Chinese-B.0.6.apk) để dùng APK riêng đã sửa lỗi font Sandbox trên Android.
2. Mở tệp `.apk`, cấp quyền **Cài đặt ứng dụng không rõ nguồn gốc** nếu Android hỏi, rồi nhấn **Cài đặt**.
3. Với bản EN–VI, mở **PvZ Hybrid Remake** — bản này dùng mã gói riêng **`com.pvzh.rmk`**, cài song song an toàn với bản Trung gốc (`xvwugame.PlantsVsZombies`) và *PvZ Hybrid Classic* (`com.pvzh.cls`).
4. Ở lần mở đầu tiên, game **tự nhận ngôn ngữ điện thoại** (máy đặt Tiếng Việt sẽ tự vào Tiếng Việt, còn lại vào Tiếng Anh). Bạn có thể đổi nóng bất cứ lúc nào giữa **Tiếng Việt / English / 中文** qua:
   - Nút gọn **`VI` / `EN`** ở góc trên phải Menu Chính,
   - Hộp thoại **Cài Đặt (Options)** (`Ngôn ngữ: English | Tiếng Việt | 中文`), hoặc
   - Thanh công cụ nổi **`ĐK` / `PAD`** ngay trong trận đấu.

Bản Trung dùng mã gói `xvwugame.PlantsVsZombies`. Nếu đang dùng một APK tiếng Trung, hãy sao lưu tiến trình trước. Android chỉ cho cài đè khi chữ ký trùng nhau.

### Cập Nhật Không Mất Save
- Các bản cập nhật sau từ kho này đều dùng chung mã gói `com.pvzh.rmk` và cùng khóa ký phát hành. Chỉ cần **cài đè (Cập nhật)** trực tiếp lên bản cũ — **tuyệt đối không gỡ app** — để giữ nguyên 100% dữ liệu save.

### Hỏi Đáp & Sửa Lỗi
- **Cảnh báo Play Protect ("Nhà phát triển không xác định"):** Đây là thông báo mặc định của Android với APK cộng đồng ngoài CH Play. Hãy đối chiếu mã SHA-256 ở trang Releases rồi chọn **Xem thêm chi tiết → Vẫn cài đặt**.
- **Cách chơi màn Bắn Súng (`WASD`), hủy Pháo Bắp chuột phải, hoặc chọn đè trong Sandbox?** Xem chi tiết tại **[Hướng Dẫn Điều Khiển Cảm Ứng](TOUCH_CONTROLS.md#vi-bản-việt-hóa)**.
