# Changelog — LIFE: The Butterfly Effect

## [0.1.0-m1-dev] - 2026-12-12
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
