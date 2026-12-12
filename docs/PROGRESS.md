# Progress & Evidence — LIFE: The Butterfly Effect (Unity V3)

> Last updated: 2026-12-12  
> Verified Unity version: `6000.0.85f2 (b028303d8e7d)` at `D:\unity\Editor\Unity.exe`  
> Verified Android device (M1, M2, v1.0.1, v1.0.2 & v1.1.0): **ZTE Blade V50 Design (`ZTE 8050`, Android 13)**  
> Current Offline Build: **Offline 1.1.0 (`v1.1.0`, `versionCode 6`, 32.31 MB Clean ARM64 IL2CPP APK — 3 City Districts + 5 2.5D Interiors + 360° Free-Roam + SemiBold UI)**

## Milestone Status Summary

| Milestone | Overall Status | Notes |
|---|---|---|
| **M0 — Foundation** | **PASS** | Unity 6.0 LTS (`6000.0.85f2`), `packages-lock.json`, 7 `.asmdef`s (0 errors), Domain `15/15`, EditMode `4/4`. |
| **M1 — First Playable / v0.1** | **PASS** | Built, installed, and verified on **ZTE Blade V50 Design (Android 13)**; save persistence verified across real gameplay. |
| **M2 — Life Simulator / v0.3** | **PASS** | 70 events, 10 NPCs, 4 education paths, 8 career tracks, Fast-Forward (+1 Year), Biography, 4-dir walk animation, 9-slice UI. Upgraded in-place on ZTE 8050 preserving M1 save. |
| **M3 — Butterfly, Living NPC & 1,000-Life Benchmark / v0.4** | **PASS** | **HD 128-PPU Isometric Graphics Overhaul** (52 crisp assets, `512×512` buildings, `512×768` 6-character walk sheets, 8 illustrated Story Card banners, seasonal daylight ambient tint), **Zero Walk-Through Building Collision Fix** (single-source-of-truth 4×4 blocked footprints & center-anchored depth sorting across all 6 buildings incl. Park Gazebo), 6 multi-decade Butterfly Effect chains, and **1,000 Seeded Full-Life Stress Benchmark PASS** (`296,000` quarters, `295,000` events, `255/255` unique templates reached, `7,277` causal links, `0` invariant violations). |
| **M4 — Cozy City, Virtual Shop, Projects & Cozy Audio / v0.6** | **PASS** | **12 Virtual Shop Items** (`PurchaseItem` w/ stat & asset value), **6 Multi-Quarter Personal Projects** (`StartProject` / `WorkOnProject` `prepare -> build -> finish` w/ rewards), **12 Living NPCs** (with lifecycle career/retirement news bulletins), procedural **Cozy Pentatonic Ambient Music Loop** + milestone fanfare SFX, and `[Cửa hàng & Dự án]` UI modal. |
| **M5 — Content Scale (255 Events), Achievements & Branching / v0.9** | **PASS** | **255 handcrafted Vietnamese event templates** matching exact GDD 6.4 distribution (`45 + 40 + 45 + 45 + 25 + 30 + 25`), **16 Meaningful Achievements** (`AchievementCatalog`), **Alternate Timeline Branching** (`CreateBranch` preserving parent timeline untouched), **Illustrated Story Cards** + Journal Causal Origins, and `[Thành tựu & Nhánh]` UI modal. |
| **M6 — Offline 1.0 Release Candidate / v1.0.1** | **PASS (Build, All Tests & Device Verified)** | **Save Export/Import Backup** (`SaveBackupService` with SHA-256 verification & safe import into new slot), **Schema v1→v2 Migration**, **In-App GitHub OTA Updater** (downloads APK in-app, verifies SHA-256, triggers Android native `PackageInstaller` with zero USB cable required for future versions), **First-Time Onboarding Banner**, **Large Text** & **Reduced Motion**, **Player Guide** (`docs/PLAYER_GUIDE.md`), **19/19 Pure C#**, **4/4 EditMode**, **2/2 PlayMode**, and real **v1.0.1 APK (41.60 MB)** installed & verified on **ZTE Blade V50 Design (Android 13)** with 0 errors! |
| **M7–M10 — Online Multiplayer & Live Backend** | **DEFERRED (Per Rule)** | Intentionally NOT started until M6 Offline 1.0 is verified on device and user explicitly approves online expansion (`AGENTS.md` Rule 3). |

---

## Offline 1.0 (`v1.0.0`) Verification Evidence

| Check | Status | Evidence / Details |
|---|---|---|
| Catalog & HD Art Manifest Validation | **PASS** | `python scripts/Validate-Catalog.py` → `7 locations, 12 NPCs, 14 activities, 255 events, 52 art assets` (0 errors). |
| Unity 6 Editor Setup & Integrity Pipeline | **PASS** | `.\scripts\Setup.ps1` → all 8 Editor generators + `CatalogValidator` + `ProjectValidator` (0 missing scripts, 5 scenes wired). |
| Pure C# Domain & Integration Tests | **PASS (19/19)** | `.\scripts\Run-DomainTests.ps1` → 19 passed, 0 failed ([docs/evidence/M6/domain-tests.xml](evidence/M6/domain-tests.xml)). |
| 1,000-Life Headless Stress Benchmark (Ages 6→80) | **PASS** | `296,000` quarters, `295,000` events (`255/255` unique templates reached), `7,277` Butterfly Effect causal edges, `13,317` achievements, `73.99 ms/life`, `0` violations ([docs/evidence/M3/benchmark-1000-lives.txt](evidence/M3/benchmark-1000-lives.txt)). |
| Zero Walk-Through Building Collision Test | **PASS** | Verified in `IsometricGridMap_Connectivity_And_AStar` & `MapConnectivityValidator`: all 6 buildings' exact 4×4 footprints (`96` tiles) strictly blocked, Park Gazebo blocked, all 6 portals BFS-reachable, and building depth-sorting centered at `(OriginX+1.5, OriginY+1.5)` with offset `500`. |
| Unity EditMode & PlayMode Tests | **PASS** | EditMode `4/4` ([docs/evidence/M6/editmode.xml](evidence/M6/editmode.xml)) • PlayMode `2/2` ([docs/evidence/M6/playmode.xml](evidence/M6/playmode.xml)). |
| Android Offline 1.0 (`v1.0.0`, `versionCode 3`) APK | **PASS (Debug Preview)** | `Builds/Android/LIFE-Android-debug.apk` — **41.57 MB** (`43,592,177` bytes), SHA-256 `583fd163542775821644834efe8b126d3b06a230a67503fe8ed9bccd80eec979` ([docs/evidence/M6/android-apk-evidence.txt](evidence/M6/android-apk-evidence.txt)). |
| Physical Device Upgrade (ZTE Blade V50 Design) | **PENDING USB** | Phone was disconnected at build time (`adb devices` empty). Plug USB cable and run `.\scripts\Install-Android.ps1` to upgrade in-place preserving existing save. |
