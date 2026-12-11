# Progress & Evidence — LIFE: The Butterfly Effect (Unity V3)

> Last updated: 2026-12-12  
> Verified Unity version: `6000.0.85f2 (b028303d8e7d)` at `D:\unity\Editor\Unity.exe`

## Milestone Status Summary

| Milestone | Overall Status | Notes |
|---|---|---|
| **M0 — Foundation** | **PASS** | Unity 6.0 LTS (`6000.0.85f2`) opens cleanly, `Packages/packages-lock.json` pinned, all 7 assemblies compile with 0 errors, Pure C# Domain tests **15/15 PASS**, Unity EditMode tests **4/4 PASS**, CatalogValidator & ProjectValidator **PASS**. |
| **M1 — First Playable / v0.1** | **BUILD & TESTS PASS / DEVICE QA BLOCKED (`BLOCKER-003`)** | All 8 Editor Generators **PASS**, Standalone Domain **15/15 PASS**, Unity EditMode **4/4 PASS**, Unity PlayMode **2/2 PASS**, real Android IL2CPP ARM64 APK built and verified (**39.60 MB**, SHA-256 `cdfc42dee58abdd092a15a323afa193a533a17245a2deb312e4020b7d63381f1`). Physical Android device install & offline playtest remain `BLOCKED` until a phone is connected or user installs the APK manually. |
| M2 — Life Simulator / v0.3 | READY TO START | Starts after user reviews/tests M1 APK (or approves continuing to M2). |
| M3 — Butterfly & Living NPC / v0.4 | NOT RUN | Core Butterfly Engine & Living NPC Utility AI already implemented and verified; 1000-life benchmark & expanded depth planned in M3. |
| M4–M6 — City, Polish, Offline 1.0 | NOT RUN | Sequential after M3. |
| M7–M10 — Online Multiplayer | NOT STARTED | Explicitly deferred until M6 Offline 1.0 gate passes and user approves. |

---

## M0 Foundation Checklist — **PASS**

| Check | Status | Evidence / Details |
|---|---|---|
| Environment preflight inspection | **PASS** | [docs/evidence/M0/preflight.txt](evidence/M0/preflight.txt) — Unity `6000.0.85f2` + `AndroidPlayer` (`SDK=True, NDK=True, OpenJDK=True`) + License verified. |
| Git repo + `.gitignore` + docs + ADRs + PowerShell scripts + GameCI workflows | **PASS** | Tracked on `main`; portable workspace-local Temp & GradleHome handling. |
| Unity 6.0 LTS `ProjectVersion.txt`, `manifest.json`, `packages-lock.json` | **PASS** | Resolved and locked by Unity `6000.0.85f2`. |
| 7 Assembly Definitions (`noEngineReferences: true` for Domain/Application/Infrastructure) | **PASS** | Compiled cleanly in both `csc.exe` and Unity 6 Bee/Roslyn (0 errors). |
| Pure C# Domain + Catalog + Persistence + A* + 50-Life Stress Tests | **PASS** | **15/15 PASS** ([docs/evidence/M0/domain-tests.xml](evidence/M0/domain-tests.xml)). |
| Unity EditMode Test Suite (`LifeDomainEditModeTests`) | **PASS** | **4/4 PASS** ([docs/evidence/M0/editmode.xml](evidence/M0/editmode.xml)). |

---

## M1 First Playable Checklist

| Check | Status | Evidence / Details |
|---|---|---|
| M1 Vietnamese Catalog (7 locations, 3 NPCs, 8 activities, 12 events incl. Butterfly chain) | **PASS** | Validated by both Python & Unity `Life.Editor.CatalogValidator.Run` (0 errors). |
| 23 Original Prototype Art PNGs + SHA-256 `asset-manifest.json` | **PASS** | Imported by `Life.Editor.AssetPipeline.ImportAll` at 64 PPU (`SpriteImportMode.Single`, `status: "prototype"`). |
| Full Editor Automation Pipeline (8 generators) | **PASS** | `.\scripts\Setup.ps1` exit code `0` — 22 generated assets under `Assets/_Life/Generated/`, 5 scenes in `EditorBuildSettings`, 0 missing scripts. |
| Unity EditMode Tests | **PASS** | **4/4 PASS** ([docs/evidence/M1/editmode.xml](evidence/M1/editmode.xml)). |
| Unity PlayMode Tests | **PASS** | **2/2 PASS** ([docs/evidence/M1/playmode.xml](evidence/M1/playmode.xml)). |
| Android Debug Preview APK (`Builds/Android/LIFE-Android-debug.apk`) + SHA-256 | **PASS** | `.\scripts\Build-Android.ps1 -Mode Debug` exit code `0` — **41,526,216 bytes (39.60 MB)**, SHA-256 `cdfc42dee58abdd092a15a323afa193a533a17245a2deb312e4020b7d63381f1` ([docs/evidence/M1/android-apk-evidence.txt](evidence/M1/android-apk-evidence.txt)). |
| Physical Android Device Install & Offline QA (Airplane mode, launch, play, save, force-stop/reopen) | **BLOCKED** | `BLOCKER-003`: no USB Android device attached (`adb devices` empty). APK is ready for sideloading or `.\scripts\Install-Android.ps1`. |

---

## Exact Next Steps

1. **Device QA (User):** Copy `D:\game 2d\Builds\Android\LIFE-Android-debug.apk` to an Android 8+ (API 26+) ARM64 phone (or connect via USB and run `.\scripts\Install-Android.ps1`), turn on Airplane mode, test: New Life → Move in Neighborhood / Enter Home → Interact NPC/Location → Spend AP → Advance 4 Quarters → Resolve Event → Force-close & Reopen → Continue!
2. **Next Development Milestone:** Begin **M2 — Life Simulator / v0.3** (expand catalog to 70 diverse Vietnamese event templates, full education/career/economy/relationship loops, fast-forward up to 4 quarters stopping on choices, and complete age 6 → 80 biography summary).
