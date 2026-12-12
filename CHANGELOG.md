# Changelog — LIFE: The Butterfly Effect

## [1.1.1] - 2026-12-12
### Fixed
- **Fixed MainMenu / Creator / HUD touch blocker (`SceneFadeCanvas` hijacking `FindFirstObjectByType<Canvas>()`):** `MainMenuController`, `CharacterCreatorController`, and `GameplayHudController` now always create their own dedicated scene-local `Canvas` with `GraphicRaycaster` instead of accidentally attaching UI into `SceneRouter`'s `SceneFadeCanvas` (which had no `GraphicRaycaster` and lived in `DontDestroyOnLoad`). Also disables `FadeOverlay` when idle (`alpha = 0`).
- **Verified APK `v1.1.1` (`versionCode 7`):** `32.31 MB`, SHA-256 `fba5dc2b7c8181a15e51522f5d7b05aecd5bf098bb35b4efcbfec07c9f45f47e`, upgraded cleanly on ZTE Blade V50 Design preserving existing save.

## [1.1.0] - 2026-12-12
### Major World, 2.5D Depth, 360° Free-Roam & Guided UX Overhaul
- **360° Continuous Free-Roam Movement (`GridMovementController.cs`):** replaced square-by-square grid stepping with smooth floating-point 360° analog joystick/WASD movement, foot-ellipse independent X/Y wall sliding (zero building walk-through), continuous A* Tap-to-Move steering, and automatic district road-gate transitions.
- **3 Connected Outdoor City Districts + 5 Enterable 2.5D Building Interiors (11 Total Scenes):**
  - Outdoor Districts: **Khu Dân Cư Nắng Mới (`Neighborhood`)**, **Khu Học Xá & Tri Thức (`Campus`)**, **Trung Tâm Thương Mại (`Downtown`)** — each populated with cozy buildings, plazas, parks, NPCs, road gates, and a **12-tile lush meadow & forest apron** + viewport-aware camera bounds clamping (`IsometricCameraController.cs`) so ZERO empty background void appears around map edges.
  - Enterable 2.5D Interiors: **Nhà của bạn (`Home`)**, **Lớp học Trường Khu phố (`SchoolInterior`)**, **Phòng đọc Thư viện (`LibraryInterior`)**, **Cửa hàng Tiện lợi (`ShopInterior`)**, **Trung tâm Việc làm (`WorkplaceInterior`)** — each built with tall **2.5D standing NW & NE architectural walls** (`128×256` with wainscoting, sunlit windows & floor sunbeams, classroom chalkboard, tall oak bookshelves, stocked shop shelves, modern office partitions), furniture, NPCs inside, and interactive stations.
- **Painterly 2.5D Graphics Overhaul (74 HD 128-PPU Assets):** removed harsh diamond gridlines from ground tiles for seamless organic meadows, roads, water, and hardwood floors; added richer directional cast shadows on all buildings; added illustrated bird's-eye **City Map (`city_map_bg.png`)**.
- **Bold Vietnamese Typography (`Inter-SemiBold.ttf` 64pt SDFAA 2048×2048), Tactile UI Depth & Guided Player Flow:**
  - Upgraded UI theme (`UiTheme.cs`) with SemiBold Vietnamese font, bold headers, high-contrast dark gold cash readout, and subtle drop shadows.
  - Added **Live Guided Next-Step Flow Banner** showing exact current district/room + actionable next step, pulsing `+1 Quý` button when `AP == 0`, smart `AP == 0` helper bar inside Activity modal, interactive **Visual City Map** modal, and clean spacious 7-button bottom bar.
  - Removed the `Development Build` corner watermark (`32.31 MB` clean ARM64 IL2CPP APK, `versionCode 6`, SHA-256 `3700559dea28069caad15428a9a5b4e7c9e27cc4b0f005509c8ee245b70964bc`).

## [1.0.2] - 2026-12-12
### Fixed (Live Gameplay, Map, Prefab & Ultrawide UI Bug Sweep)
- **Fixed `NpcBase.prefab` missing script warning (`m_Script: {fileID: 0}`):** split `NpcWorldActor.cs`, `AudioService.cs`, and `TransientFxPuff.cs` into dedicated MonoBehaviour files and added Prefab missing-script verification to `ProjectValidator.cs`.
- **Fixed Shop & Workplace North-side doorway occlusion:** repositioned Shop (`12..15, 11..14`, door `14,10`) and Workplace (`24..27, 11..14`, door `26,10`) so all 6 buildings have clear South-East front doorways facing pavements.
- **Fixed NPC mid-quarter teleporting & nameplate height:** NPCs preserve smooth patrols across non-location actions, nameplate lifted to `y = 1.68f`, and older M1/M2 saves automatically sync newly added catalog NPCs (up to 12 Living NPCs) on load.
- **Fixed Android touch-through-UI bug:** replaced `IsPointerOverGameObject` with exact `EventSystem.RaycastAll` at touch coordinates and ignored tap-to-move while joystick is active.
- **Fixed ultrawide Android (`2408×1080`) & `LargeText` UI layout:** separated `ToastBanner` below `OnboardingBanner`, made `StoryCardModal` & `CharacterCreator` fully scrollable, added button text auto-sizing so all 9 bottom-bar buttons and multiline modal buttons never clip.
- **Verified APK `v1.0.2` (`versionCode 5`):** `41.61 MB`, SHA-256 `5546c3da7e7927e14f4862436454495042add01947113e4a5247ac3748c3110c`, installed in-place on ZTE 8050 preserving existing save with 0 logcat errors & 0 missing script warnings.

## [1.0.1] - 2026-12-12
### Added (In-App Direct OTA Updater & ZTE 8050 Device Verification)
- **In-App OTA Update Checker & Direct Android Installer:**
  - Added [AppUpdateService.cs](Assets/_Life/Runtime/UnityClient/Core/AppUpdateService.cs) polling `https://api.github.com/repos/duygiang05/life-the-butterfly-effect/releases/latest` silently in the background (strictly optional — zero blocking in Offline / Airplane mode).
  - Added native Android `PackageInstaller.Session` bridge ([LifeApkInstaller.java](Assets/Plugins/Android/LifeApkInstaller.java), [LifeInstallReceiver.java](Assets/Plugins/Android/LifeInstallReceiver.java)) + build-time [AndroidManifestPatcher.cs](Assets/_Life/Editor/AndroidManifestPatcher.cs) (`INTERNET`, `REQUEST_INSTALL_PACKAGES`, `LifeInstallReceiver`).
  - Downloads new APKs with live progress bar, verifies SHA-256 checksum when present, and opens Android's native system "Update app?" prompt directly — no USB cable needed for future versions!
  - Added in-app Update Modal in `MainMenuController`, manual **"Kiểm tra bản cập nhật mới ngay"** button in Settings, and in-game update toast in `GameplayHudController`.
- **Verified on Real Device (ZTE Blade V50 Design, Android 13):**
  - Built & installed `v1.0.1` (`versionCode 4`, `41.60 MB`, SHA-256 `5caae712060dae4950039a2c5d8f923d230e22fbcb00b9bf777b2eae40d97cb2`) in-place over `v0.3.0` with `0` Unity/AndroidRuntime exceptions.

## [1.0.0-offline-rc] - 2026-12-12
### Added & Fixed (Milestones M3 → M4 → M5 → M6 Offline 1.0 Complete)
- **HD 128-PPU Cozy Isometric Art Overhaul (52 Assets):**
  - Upgraded tiles (`128×64`), 6 detailed buildings (`512×512` with bevels, roofs, windows, shadows, clock tower, solar panels), 6 distinct 4-directional 4-frame character walk sprite sheets (`512×768` = `128×192/frame`: player, Nam, Linh, Cô Lan, family, elder), 8 HD props & home furniture, and **8 Illustrated Story Card Banners** (`512×256` per category + Butterfly Effect).
  - Added `WorldAmbientController` for subtle seasonal daylight tinting across Q1 Xuân / Q2 Hạ / Q3 Thu / Q4 Đông (purely on `visualTime`).
- **Fixed Building Walk-Through Bug ("Hiệu ứng người đi xuyên nhà"):**
  - Unified building footprints and props into `MapBuildingPlacement` / `MapPropPlacement` in `IsometricGridMap` as the single source of truth shared with `SceneGenerator`.
  - Blocked all 6 buildings' exact 4×4 footprints (`96` tiles, including Park Gazebo which was previously unblocked) and all solid props.
  - Anchored building sprites strictly inside their 4×4 diamond (`pivot=(0.5, 0.051)`, `scale=1.0`) and aligned `SortingGroup.sortingOrder` to the exact footprint center `(OriginX+1.5, OriginY+1.5)` with offset `500` matching Player & NPCs.
- **M3 Butterfly Engine & 1,000-Life Benchmark:**
  - Added 6 multi-year / multi-decade Butterfly Effect chains (study help, lost puppy gratitude, open study notes speaker, fair team leadership, lifelong friend anchor, disciplined saving compound harvest, park sapling shade).
  - Executed **1,000 Seeded Full-Life Stress Benchmark** (Ages 6 → 80): `296,000` quarters, `295,000` events (`255/255` unique templates reached), `7,277` Butterfly Effect edges, `13,317` achievements, `73.99 ms/life`, `0` invariant violations.
- **M4 Virtual Shop, Multi-Quarter Projects, 12 Living NPCs & Cozy Audio:**
  - **12 Virtual Shop Items** (`ShopAndProjectsCatalog.cs`) via `PurchaseItem` with checked `long` VND, asset resale value, and stat boosts.
  - **6 Multi-Quarter Personal Projects** (`StartProject` / `WorkOnProject`: 3–4 steps with AP cost, progress tracking, rewards, and achievements).
  - Expanded to **12 Living NPCs** (added Bố Tuấn & Bà Ngọc) with lifecycle career/retirement news bulletins in Journal.
  - Added procedural **Cozy Pentatonic Ambient Music Loop** + milestone chord fanfare in `AudioService` with Music & SFX toggles.
- **M5 Full Offline Content Scale (255 Events), Achievements & Timeline Branching:**
  - Authored **255 unique handcrafted Vietnamese event templates** matching exact GDD 6.4 distribution (`45 + 40 + 45 + 45 + 25 + 30 + 25`).
  - Added **16 Meaningful Achievements** (`AchievementCatalog.cs`) & personal goal selector.
  - Added **Alternate Timeline Branching** (`CreateBranch`) preserving the original timeline untouched.
  - Upgraded `GameplayHudController` with Story Card HD illustrations, Journal causal origins, `[Cửa hàng & Dự án]` modal, and `[Thành tựu & Nhánh]` modal.
- **M6 Offline 1.0 Polish, Backups, Migration & Accessibility:**
  - Added `SaveBackupService` for SHA-256 verified Save Export & safe Import into a new save slot.
  - Added automatic **Schema v1 → v2 migration** preserving existing M1/M2 saves cleanly.
  - Added non-intrusive First-Time Onboarding Banner (skippable & replayable in Settings), **Large Text** accessibility scaling, and `docs/PLAYER_GUIDE.md`.
  - Built real **Android ARM64 IL2CPP APK `v1.0.0` (`versionCode 3`)**: `41.57 MB` (`43,592,177` bytes), SHA-256 `583fd163542775821644834efe8b126d3b06a230a67503fe8ed9bccd80eec979`.

## [0.3.0-m2] - 2026-12-12
### Added (Milestone M2 — Life Simulator v0.3)
- **70 Handcrafted Vietnamese Event Templates** following exact GDD 6.4 distribution (15 Childhood/School, 10 Education/Skills, 12 Career/Projects, 12 Relationships/Family, 8 Finance/Living, 8 Hobby/Community, 5 World/Transitions/Later-Life) with multi-year Butterfly Effect chains.
- **10 Living NPCs** (Mẹ Hạnh, Anh Minh, Nam, Linh, Cô Lan, Thầy Hùng, Khánh, Thảo, Chú Tùng, Chị Mai) with Utility AI, floating nameplates, and ambient strolling animation.
- **Education & Career Systems:** 4 post-high-school education paths (`ChooseEducation` with merit scholarship logic), 8 career tracks (`ApplyForJob` with fit + market demand formula & promotions), **Fast-Forward (+1 Year)** stopping cleanly on choices, and **LifeBiographyBuilder** for Age 6 → 80 summary.
- **4-Directional Character Walk Animation & Visual Polish:** 4×4 directional walk sprite sheets (`SE/SW/NE/NW × 4 frames`), footstep dust puffs, tap-to-move ground target ring, seamless continuous tile-to-tile step interpolation, corner-slide input assist.
- **Map & UI Polish:** Fixed isometric tile-center offset (`+0.25f` Y aligned with Unity `Tilemap`), 320×320 cozy buildings with Vietnamese world signposts, streetlamps, benches, flowerbeds, Home interior furniture (bed, study desk, bookshelf, rug), tailored per-scene camera bounds, 9-slice rounded UI cards & pill buttons, circular virtual joystick, touch-scrollable modals (`ScrollRect`), and visual `StatBar`s.
- **Verified Android APK v0.3.0 (`versionCode 2`):** 40.67 MB, SHA-256 `106da608f2155c803d7d51d06fa81b1ad701d3da2f6b47be61e252c95f3c6d78`, upgraded cleanly in-place on ZTE Blade V50 Design (Android 13) preserving existing M1 save.

## [0.1.0-m1] - 2026-12-12
### Verified & Built
- **M0 Foundation (PASS):** Unity 6.0 LTS (`6000.0.85f2`) pinned with `Packages/packages-lock.json`, 7 `.asmdef` assemblies compiled with 0 errors, Pure C# Domain `15/15 PASS`, Unity EditMode `4/4 PASS`.
- **M1 First Playable Preview APK (BUILD & TESTS PASS):**
  - All 8 Editor Automation scripts passed (`Setup.ps1`), generating URP 2D renderer, 10 isometric tiles, 5 prefabs, and 5 wired scenes (`Bootstrap`, `MainMenu`, `CharacterCreator`, `Neighborhood`, `Home`).
  - Unity PlayMode tests `2/2 PASS`.
  - Built real Android IL2CPP ARM64 Debug Preview APK: `Builds/Android/LIFE-Android-debug.apk` (39.60 MB, SHA-256 `cdfc42dee58abdd092a15a323afa193a533a17245a2deb312e4020b7d63381f1`).

### Added
- **M0 Foundation**:
  - Initialized Unity 6 LTS repository layout (`Assets/_Life/`, `Packages/manifest.json`, `ProjectSettings/ProjectVersion.txt`, `.gitignore`, 7 assembly definitions with `noEngineReferences: true` on Domain/Application/Infrastructure).
  - Pure C# Domain engine: PCG32 deterministic RNG with 4 isolated streams, `GameState`, `PlayerState`, `NpcState`, `WorldState`, `RelationshipEdge`, `MemoryRecord`, `EventOccurrence`, `CausalEdge`, `ScheduledEffect`, `MoneyLedgerEntry`, `CommandReceipt`, `IsometricGridMap`, `AStarPathfinder`, `MapConnectivityValidator`.
  - JSON Catalog Schema v1 parser & strict `CatalogValidator`.
  - Application layer (`IGameGateway`, `LocalGameGateway`, command envelopes, optimistic revision & idempotency receipt protocol).
  - Infrastructure layer (`SimpleJson`, `AtomicJsonSaveStore` with temp-file atomic replace and `.bak` recovery, `FileCatalogRepository`).
  - PowerShell automation scripts (`Preflight.ps1`, `Setup.ps1`, `Test.ps1`, `Run-DomainTests.ps1`, `Build-Android.ps1`, `Install-Android.ps1`).
  - GitHub Actions CI/CD workflows (`validate.yml`, `android-build.yml`, `release.yml`).
- **M1 First Playable Vertical Slice**:
  - Vietnamese M1 gameplay catalog (`Assets/StreamingAssets/LifeCatalog/`): 12 conditional event templates (including multi-quarter butterfly effect chain), 6 activities, 3 living NPCs (Nam, Linh, Cô Lan), and pilot neighborhood config.
  - Full Unity Client runtime (`Bootstrapper`, `SceneRouter`, `GameSessionController`, `GridMovementController`, `IsometricCameraController`, `NpcWorldPresenter`, `InteractionController`, `SafeAreaFitter`, `MainMenuController`, `CharacterCreatorController`, `GameplayHudController`, `StoryCardController`, `JournalPanelController`, `CharacterProfileController`, `RelationshipsPanelController`, `AudioService`).
  - Complete Unity Editor Automation suite (`ProjectSetup`, `AssetPipeline`, `MapGenerator`, `PrefabGenerator`, `UIBuilder`, `SceneGenerator`, `CatalogValidator`, `ProjectValidator`, `BuildAutomation`).
  - Programmatic original Cozy Isometric prototype art (`Assets/_Life/Art/` + `asset-manifest.json`).
  - Comprehensive standalone Pure C# test suite + Unity EditMode & PlayMode NUnit test suites.
