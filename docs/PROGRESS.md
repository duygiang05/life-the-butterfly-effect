# Progress & Evidence — LIFE: The Butterfly Effect (Unity V3)

> Last updated: 2026-12-12  
> Target Unity version: `6000.0.48f1` (Unity 6 LTS — pending local install; see [BLOCKERS.md](BLOCKERS.md))

## Milestone Status Summary

| Milestone | Overall Status | Notes |
|---|---|---|
| **M0 — Foundation** | **PARTIAL / BLOCKED (Unity install)** | Pure C# Domain, Application, Infrastructure, Catalog Validator, 15/15 standalone C# tests, PowerShell automation, CI workflows, and Unity project layout are **PASS**. Unity Editor open/compile & Unity Test Framework are **BLOCKED** by `BLOCKER-001` (Unity Hub/Editor not installed). |
| **M1 — First Playable / v0.1** | **CODE COMPLETE / BLOCKED (APK & Device)** | Full M1 gameplay catalog (12 events, 8 activities, 3 living NPCs, 7 locations), 23 original Cozy Isometric prototype PNG assets + SHA-256 manifest, UnityClient runtime (Bootstrap, MainMenu, CharacterCreator, Neighborhood, Home, Isometric Grid Motor, A*, Camera, NPCs, uGUI/TMP HUD), 9 Editor Automation scripts, and EditMode/PlayMode test suites are implemented. Unity asset/scene generation (`Setup.ps1`), PlayMode tests, APK build (`Build-Android.ps1`), and Android Device QA are **BLOCKED** by `BLOCKER-001` & `BLOCKER-003`. |
| M2 — Life Simulator / v0.3 | NOT RUN | Starts after M1 APK gate passes. |
| M3 — Butterfly & Living NPC / v0.4 | NOT RUN | Core Butterfly Engine & Living NPC Utility AI already implemented and tested in Domain; 1000-life benchmark & expanded rules planned in M3. |
| M4–M6 — City, Polish, Offline 1.0 | NOT RUN | Sequential after M3. |
| M7–M10 — Online Multiplayer | NOT STARTED | Explicitly deferred until M6 Offline 1.0 gate passes and user approves. |

---

## M0 Foundation Checklist

| Check | Status | Evidence / Details |
|---|---|---|
| Environment preflight inspection | **PASS** | [docs/evidence/M0/preflight.txt](evidence/M0/preflight.txt) — Windows 11, Git 2.50.0, Python 3.12.6 + Pillow 13.0.0, ADB 37.0.3, `csc.exe` 4.x available; Unity Hub/Editor missing (`BLOCKER-001`). |
| Git repo + Unity `.gitignore` + docs (`AGENTS.md`, `PROGRESS.md`, `BLOCKERS.md`, `DECISIONS.md`, `README.md`, `CHANGELOG.md`) | **PASS** | Initialized on `main` branch; no secrets/builds tracked. |
| Unity 6 LTS `Packages/manifest.json` & `ProjectSettings/ProjectVersion.txt` | **PASS** | Pinned `6000.0.48f1`, URP 2D (`17.0.3`), Tilemap, InputSystem (`1.11.2`), uGUI/TMP (`2.0.0`), Test Framework (`1.4.5`). `packages-lock.json` will be generated on first Unity open. |
| Assembly Definitions (`.asmdef`) with `noEngineReferences: true` for Domain/Application/Infrastructure | **PASS** | 7 `.asmdef` files created under `Assets/_Life/`. Verified zero `UnityEngine` dependency via real `csc.exe` compilation. |
| PowerShell scripts (`Preflight.ps1`, `Setup.ps1`, `Test.ps1`, `Run-DomainTests.ps1`, `Build-Android.ps1`, `Install-Android.ps1`) | **PASS** | Portable relative paths, strict exit codes. |
| GitHub Actions workflows (`validate.yml`, `android-build.yml`, `release.yml`) | **PASS** | Secret-safe PR rules, pinned GameCI `unity-test-runner@v4` & `unity-builder@v6.0.0`; CI execution `BLOCKED` by `BLOCKER-004`. |
| Pure C# Domain compile + Deterministic PCG32 + Catalog Validator + Persistence + 15/15 tests | **PASS** | `.\scripts\Test.ps1 -DomainOnly` — 16 C# files compiled (0 errors), **15 passed, 0 failed** ([docs/evidence/M0/domain-tests.xml](evidence/M0/domain-tests.xml)). |
| Unity Editor clean open & compile | **BLOCKED** | Blocked by `BLOCKER-001` (Unity 6 LTS not installed). |
| Unity EditMode Test Runner execution | **BLOCKED** | Blocked by `BLOCKER-001`. Test file ready at `Assets/_Life/Tests/EditMode/LifeDomainEditModeTests.cs`. |

---

## M1 First Playable Checklist

| Check | Status | Evidence / Details |
|---|---|---|
| M1 Vietnamese JSON Catalog (7 locations, 3 living NPCs, 8 activities, 12 events incl. Butterfly chain) | **PASS** | Validated by both `python scripts/Validate-Catalog.py` and C# `CatalogValidator` (0 errors). |
| Butterfly Effect chain (help Nam -> memory -> +2Q scheduled effect -> follow-up event + CausalEdge) | **PASS** | Verified by real test `ButterflyEffect_Memory_DelayedEffect_CausalLink`. |
| Living NPC independent of scene (Nam, Linh, Cô Lan Utility AI updates across 4 quarters) | **PASS** | Verified by real test `LivingNpc_IndependentOfScene`. |
| Money Ledger (checked int64 VND) + Idempotent Command Receipts + Save/Load Mid-Event + `.bak` Recovery | **PASS** | Verified by `CreateLife_And_MoneyLedger_Invariant`, `SaveLoad_MidPendingEvent_ExactHash`, `IdempotentCommand_Replay_And_Mismatch`, `CorruptSave_AutomaticBackupRecovery`. |
| 40x40 Isometric Neighborhood & 12x12 Home BFS connectivity + 4-dir A* pathfinding | **PASS** | Verified by `IsometricGridMap_Connectivity_And_AStar`. |
| 50 Seeded Full-Life Stress Simulation (Age 6 -> 80, 320 quarters each) | **PASS** | Verified by `StressSimulation_50SeededLives_NoInvariantViolation` (0 invariant violations). |
| Original Prototype Art (23 PNGs: tiles, 6 buildings, 4 characters, tree, marker, icon) + SHA-256 manifest | **PASS** | `python scripts/Generate-PrototypeArt.py` & `python scripts/Validate-Catalog.py` (23/23 checksums verified; `status: "prototype"`). |
| Unity Client Runtime (Bootstrapper, SceneRouter, GridMovement, Camera, NpcWorldPresenter, MainMenu, CharacterCreator, GameplayHud) | **IMPLEMENTED / UNCOMPILED IN UNITY** | Source written; awaiting Unity 6 LTS compile (`BLOCKER-001`). |
| 9 Unity Editor Generators (`ProjectSetup`, `AssetPipeline`, `MapGenerator`, `PrefabGenerator`, `UIBuilder`, `SceneGenerator`, `CatalogValidator`, `ProjectValidator`, `BuildAutomation`) | **IMPLEMENTED / BLOCKED** | Ready to execute via `.\scripts\Setup.ps1` once `BLOCKER-001` is resolved. |
| Unity PlayMode Tests (`LifeSlicePlayModeTests.cs`) | **BLOCKED** | Blocked by `BLOCKER-001`. |
| Android Debug Preview APK (`Builds/Android/LIFE-Android-debug.apk`) + SHA-256 | **BLOCKED** | Blocked by `BLOCKER-001` (Unity 6 LTS + Android Build Support required). |
| Physical Android Device Install & Offline QA (Airplane mode, launch, play, save, force-stop/reopen) | **BLOCKED** | Blocked by `BLOCKER-001` & `BLOCKER-003` (no APK & no USB device connected). |

---

## Exact Handoff / Next Steps After User Resolves BLOCKER-001

Once Unity Hub + Unity 6 LTS (with Android Build Support, OpenJDK, Android SDK & NDK Tools, installed on `D:\Unity\Hub\Editor`) is installed and activated:

```powershell
# 1. Verify Unity & Android modules detected
.\scripts\Preflight.ps1

# 2. Generate URP 2D settings, tile assets, prefabs, all 5 M1 scenes, and validate project
.\scripts\Setup.ps1

# 3. Run full test suite (Pure C# Domain + Unity EditMode + Unity PlayMode)
.\scripts\Test.ps1

# 4. Build real Android Preview APK + SHA-256 checksum
.\scripts\Build-Android.ps1 -Mode Debug

# 5. (Optional, with authorized Android device connected via USB)
.\scripts\Install-Android.ps1
```
