# LIFE — The Butterfly Effect (Unity V3)

**Unity-native · Android-first · 2D Isometric · Offline-first · Multiplayer-ready**

Một game mobile mô phỏng cuộc đời có chiều sâu: thế giới 2D Isometric ấm áp, NPC sống độc lập có ký ức và lịch trình, hệ thống nhân quả Hiệu Ứng Cánh Bướm (Butterfly Effect), và kiến trúc Pure C# offline-first.

## Trạng thái hiện tại: **Offline 1.0 (`v1.0.0`)**

- **255 sự kiện tiếng Việt** có chiều sâu nhân-quả (Butterfly Effect), **12 NPC sống**, **14 hoạt động**, **4 hướng học vấn**, **8 nhóm nghề nghiệp**, **12 vật phẩm cửa hàng**, **6 dự án cá nhân nhiều quý**, và **16 thành tựu**.
- **Đồ họa HD 128-PPU** với 52 tài nguyên isometric nguyên bản, hiệu ứng đi bộ 4 hướng, minh họa thẻ sự kiện và ánh sáng 4 mùa.
- **Nhánh thời gian song song** & **Sao lưu / Khôi phục Save SHA-256** an toàn.
- Xem hướng dẫn chơi chi tiết tại [docs/PLAYER_GUIDE.md](docs/PLAYER_GUIDE.md).

## Yêu cầu môi trường (Prerequisites)

- **OS:** Windows 10/11 (64-bit)
- **Unity:** Unity 6 LTS (`6000.0.48f1` hoặc patch 6000.0.x / 6000.3.x LTS tương đương) cài qua [Unity Hub](https://unity.com/download)
  - Modules bắt buộc: **Android Build Support**, **OpenJDK**, **Android SDK & NDK Tools**
  - *Lưu ý dung lượng:* Cần ~15–20 GB trống (khuyến nghị cài Unity Editor vào ổ `D:\Unity\Hub\Editor`).
- **Git:** 2.40+
- **Optional:** Python 3.12 + Pillow (để tái tạo prototype art), Android 8+ (API 26+) ARM64 device với USB Debugging để test APK.

## Kiến trúc dự án

```text
Assets/_Life/
├── Runtime/
│   ├── Domain/           # Pure C# (noEngineReferences: true) — Model, RNG, Simulation, Events, A*
│   ├── Application/      # IGameGateway, LocalGameGateway, Command Handler, Ports
│   ├── Infrastructure/   # SimpleJson, AtomicJsonSaveStore, FileCatalogRepository
│   └── UnityClient/      # Bootstrapper, SceneRouter, Map/Movement, NPC Views, uGUI/TMP HUD
├── Editor/               # Deterministic Unity Editor generators & BuildAutomation
├── Art/                  # Prototype sprites/tiles/portraits/icons + asset-manifest.json
├── Generated/            # Output của Editor generators (Prefabs, Tiles, Scenes, URP)
└── Tests/{EditMode,PlayMode}/
Assets/StreamingAssets/LifeCatalog/  # JSON catalog gameplay (tiếng Việt)
scripts/                  # PowerShell automation (Preflight, Setup, Test, Build, Install)
docs/                     # PROGRESS.md, BLOCKERS.md, DECISIONS.md, evidence/
.github/workflows/        # GitHub Actions (validate, android-build, release)
```

## Lệnh chạy & kiểm thử (Windows PowerShell)

1. **Kiểm tra môi trường:**
   ```powershell
   .\scripts\Preflight.ps1
   ```
2. **Chạy test Pure C# Domain & Catalog (không cần Unity):**
   ```powershell
   .\scripts\Test.ps1 -DomainOnly
   ```
3. **Khởi tạo toàn bộ Scene, Prefab, Tilemap, UI & Validate trong Unity (sau khi cài Unity 6 LTS):**
   ```powershell
   .\scripts\Setup.ps1
   ```
4. **Chạy toàn bộ test (Domain + Unity EditMode + Unity PlayMode):**
   ```powershell
   .\scripts\Test.ps1
   ```
5. **Build Android APK (Debug Preview):**
   ```powershell
   .\scripts\Build-Android.ps1 -Mode Debug
   ```
6. **Cài APK lên điện thoại Android qua ADB:**
   ```powershell
   .\scripts\Install-Android.ps1
   ```

## Lưu trữ cục bộ (Local Save Path)

- Runtime Unity lưu tại `Application.persistentDataPath/life_saves/` (sử dụng `AtomicJsonSaveStore` với ghi nguyên tử qua file tạm + backup `.bak` + SHA-256 checksum cho M0–M1; xem `ADR-002` về lộ trình SQLite).
- Không thu thập dữ liệu cá nhân, không yêu cầu mạng hay đăng nhập trong chế độ Solo Offline.

## Tiến độ & Blockers

Xem chi tiết tại:
- [docs/PROGRESS.md](docs/PROGRESS.md)
- [docs/BLOCKERS.md](docs/BLOCKERS.md)
- [docs/DECISIONS.md](docs/DECISIONS.md)
- [CHANGELOG.md](CHANGELOG.md)
