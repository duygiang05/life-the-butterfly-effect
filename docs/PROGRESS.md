# Progress & Evidence — LIFE: The Butterfly Effect (Unity V3)

> Last updated: 2026-12-12  
> Verified Unity version: `6000.0.85f2 (b028303d8e7d)` at `D:\unity\Editor\Unity.exe`

## Milestone Status Summary

| Milestone | Overall Status | Notes |
|---|---|---|
| **M0 — Foundation** | **PASS** | Unity 6.0 LTS (`6000.0.85f2`) opens cleanly, `Packages/packages-lock.json` pinned, all 7 assemblies compile with 0 errors, Pure C# Domain tests **15/15 PASS**, Unity EditMode tests **4/4 PASS**, CatalogValidator & ProjectValidator **PASS**. |
| **M1 — First Playable / v0.1** | **IN PROGRESS (APK & Device BLOCKED by BLOCKER-001b/003)** | All 8 Editor Generators **PASS** (URP 2D, 23 prototype sprites, 10 Isometric Tiles, 5 Prefabs, 5 Scenes registered in BuildSettings with 0 missing scripts). Standalone Domain **15/15 PASS**, Unity EditMode **4/4 PASS**, Unity PlayMode **2/2 PASS**. Android APK build is blocked only by unextracted OpenJDK/SDK/NDK zips (`BLOCKER-001b`); Device QA blocked by `BLOCKER-003`. |
| M2 — Life Simulator / v0.3 | NOT RUN | Starts after M1 APK gate passes. |
| M3 — Butterfly & Living NPC / v0.4 | NOT RUN | Core Butterfly Engine & Living NPC Utility AI already verified in Domain; 1000-life benchmark & expanded depth planned in M3. |
| M4–M6 — City, Polish, Offline 1.0 | NOT RUN | Sequential after M3. |
| M7–M10 — Online Multiplayer | NOT STARTED | Deferred until M6 Offline 1.0 gate passes and user approves. |

---

## M0 Foundation Checklist — **PASS**

| Check | Status | Evidence / Details |
|---|---|---|
| Environment preflight inspection | **PASS** | [docs/evidence/M0/preflight.txt](evidence/M0/preflight.txt) — Unity `6000.0.85f2` + `AndroidPlayer` + License verified. |
| Git repo + `.gitignore` + docs + ADRs + PowerShell scripts + GameCI workflows | **PASS** | Tracked on `main`; portable workspace-local Temp handling. |
| Unity 6.0 LTS `ProjectVersion.txt`, `manifest.json`, `packages-lock.json` | **PASS** | Resolved and locked by Unity `6000.0.85f2`. |
| 7 Assembly Definitions (`noEngineReferences: true` for Domain/Application/Infrastructure) | **PASS** | Compiled cleanly in both `csc.exe` and Unity 6 Bee/Roslyn (0 errors). |
| Pure C# Domain + Catalog + Persistence + A* + 50-Life Stress Tests | **PASS** | `.\scripts\Test.ps1` — **15/15 PASS** ([docs/evidence/M0/domain-tests.xml](evidence/M0/domain-tests.xml)). |
| Unity EditMode Test Suite (`LifeDomainEditModeTests`) | **PASS** | `.\scripts\Test.ps1` — **4/4 PASS** ([docs/evidence/M0/editmode.xml](evidence/M0/editmode.xml)). |

---

## M1 First Playable Checklist

| Check | Status | Evidence / Details |
|---|---|---|
| M1 Vietnamese Catalog (7 locations, 3 NPCs, 8 activities, 12 events incl. Butterfly chain) | **PASS** | Validated by both Python & Unity `Life.Editor.CatalogValidator.Run` (0 errors). |
| 23 Original Prototype Art PNGs + SHA-256 `asset-manifest.json` | **PASS** | Imported by `Life.Editor.AssetPipeline.ImportAll` at 64 PPU (`SpriteImportMode.Single`). |
| Full Editor Automation Pipeline (`ProjectSetup`, `AssetPipeline`, `MapGenerator`, `PrefabGenerator`, `UIBuilder`, `SceneGenerator`, `CatalogValidator`, `ProjectValidator`) | **PASS** | `.\scripts\Setup.ps1` exit code `0` — 22 generated assets under `Assets/_Life/Generated/`, 5 scenes in `EditorBuildSettings`, 0 missing scripts. |
| Unity EditMode Tests | **PASS** | **4/4 PASS** ([docs/evidence/M1/editmode.xml](evidence/M1/editmode.xml)). |
| Unity PlayMode Tests (`GridMovement_DoesNotAlterLifeTick_AndRespectsObstacles`, `Bootstrapper_SaveAndReloadMidEvent_PreservesState`) | **PASS** | **2/2 PASS** ([docs/evidence/M1/playmode.xml](evidence/M1/playmode.xml)). |
| Android Debug Preview APK (`Builds/Android/LIFE-Android-debug.apk`) + SHA-256 | **BLOCKED** | Blocked by `BLOCKER-001b` (Unity Android PostProcessor requires `OpenJDK`, `SDK`, `NDK` under `D:\unity\Editor\Data\PlaybackEngines\AndroidPlayer\`). |
| Physical Android Device Install & Offline QA | **BLOCKED** | Blocked by `BLOCKER-001b` & `BLOCKER-003` (no USB device attached). |

---

## Exact Next Step

1. Resolve `BLOCKER-001b` by unpacking the already-downloaded `OpenJDK`, `NDK`, and `SDK` archives from `D:\Unity Hub\` into `D:\unity\Editor\Data\PlaybackEngines\AndroidPlayer\` (requires user confirmation since it writes outside workspace).
2. Run `.\scripts\Build-Android.ps1 -Mode Debug` to generate and SHA-256 verify `Builds/Android/LIFE-Android-debug.apk`.
3. Optionally connect an Android phone via USB and run `.\scripts\Install-Android.ps1` for offline device QA.
