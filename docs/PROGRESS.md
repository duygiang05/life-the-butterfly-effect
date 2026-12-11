# Progress & Evidence — LIFE: The Butterfly Effect (Unity V3)

> Last updated: 2026-12-12  
> Verified Unity version: `6000.0.85f2 (b028303d8e7d)` at `D:\unity\Editor\Unity.exe`  
> Verified Android device: **ZTE Blade V50 Design (`ZTE 8050`, Android 13)**

## Milestone Status Summary

| Milestone | Overall Status | Notes |
|---|---|---|
| **M0 — Foundation** | **PASS** | Unity 6.0 LTS (`6000.0.85f2`) opens cleanly, `Packages/packages-lock.json` pinned, all 7 assemblies compile with 0 errors, Pure C# Domain **15/15 PASS**, Unity EditMode **4/4 PASS**. |
| **M1 — First Playable / v0.1** | **INSTALLED & RUNNING ON REAL ANDROID DEVICE** | All 8 Editor Generators **PASS**, Standalone Domain **15/15 PASS**, Unity EditMode **4/4 PASS**, Unity PlayMode **2/2 PASS**, real Android IL2CPP ARM64 APK (**56.80 MB**, SHA-256 `dee08cc8af8f11fca81b2ba74363d00c7a9452164a596367b020a5145eeaf8b8`) installed via ADB and running cleanly on **ZTE Blade V50 Design (Android 13)** with full Vietnamese Inter TMP font verified by real screenshot ([device-mainmenu.png](evidence/M1/device-mainmenu.png)). Ready for user offline playthrough feedback & M2 kickoff. |
| M2 — Life Simulator / v0.3 | READY TO START | 70 event templates, full education/career/economy/relationship loops, fast-forward, full-life age 6 → 80 summary. |
| M3 — Butterfly & Living NPC / v0.4 | NOT RUN | Sequential after M2. |
| M4–M6 — City, Polish, Offline 1.0 | NOT RUN | Sequential after M3. |
| M7–M10 — Online Multiplayer | NOT STARTED | Deferred until M6 Offline 1.0 gate passes and user approves. |

---

## M1 Verification Summary

| Check | Status | Evidence / Details |
|---|---|---|
| M1 Vietnamese Catalog (7 locations, 3 NPCs, 8 activities, 12 events incl. Butterfly chain) | **PASS** | Python + Unity `CatalogValidator.Run` (0 errors). |
| 23 Original Prototype Art PNGs + SIL OFL Inter Vietnamese Font + TMP Essential Resources | **PASS** | `AssetPipeline.ImportAll` + `UIBuilder.Run` + `ProjectValidator.Run` (0 errors). |
| Standalone Pure C# Domain & 50-Life Stress Suite | **PASS** | **15/15 PASS** ([domain-tests.xml](evidence/M1/domain-tests.xml)). |
| Unity EditMode & PlayMode Tests | **PASS** | EditMode **4/4 PASS** ([editmode.xml](evidence/M1/editmode.xml)) • PlayMode **2/2 PASS** ([playmode.xml](evidence/M1/playmode.xml)). |
| Android IL2CPP ARM64 Preview APK | **PASS** | `Builds/Android/LIFE-Android-debug.apk` (**56.80 MB**, SHA-256 `dee08cc8af8f11fca81b2ba74363d00c7a9452164a596367b020a5145eeaf8b8`). |
| Real Device ADB Install & Launch (`ZTE Blade V50 Design`, Android 13) | **PASS** | [android-apk-evidence.txt](evidence/M1/android-apk-evidence.txt) • Real screenshot: [device-mainmenu.png](evidence/M1/device-mainmenu.png). |
| Human Offline Playtest (Airplane mode, 4 quarters, save/reopen) | **READY FOR USER** | Installed directly on user's ZTE Blade V50 Design. |
