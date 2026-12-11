# Changelog — LIFE: The Butterfly Effect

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
