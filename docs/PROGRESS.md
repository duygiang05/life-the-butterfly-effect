# Progress & Evidence — LIFE: The Butterfly Effect (Unity V3)

> Last updated: 2026-12-12  
> Verified Unity version: `6000.0.85f2 (b028303d8e7d)` at `D:\unity\Editor\Unity.exe`  
> Verified Android device: **ZTE Blade V50 Design (`ZTE 8050`, Android 13)**

## Milestone Status Summary

| Milestone | Overall Status | Notes |
|---|---|---|
| **M0 — Foundation** | **PASS** | Unity 6.0 LTS (`6000.0.85f2`), `packages-lock.json`, 7 `.asmdef`s (0 errors), Domain `15/15`, EditMode `4/4`. |
| **M1 — First Playable / v0.1** | **PASS** | Built, installed, and verified on **ZTE Blade V50 Design (Android 13)**; user played to Age 8 (`Q1/2032`, `1,000,000 ₫`) with save persistence confirmed across upgrade. |
| **M2 — Life Simulator / v0.3** | **PASS (Build, Tests & Device Upgrade Verified)** | **70 handcrafted Vietnamese events**, **10 Living NPCs**, **14 activities**, **4 education paths (with scholarship logic)**, **8 career tracks**, **Fast-Forward (+1 Year)**, **Full-Life Age 6 → 80 Biography**, **4-directional 4-frame walk animation + dust puffs + tap ring**, **map coordinate/footprint/camera fixes**, **9-slice rounded cozy UI + scrollable modals + StatBars**. Standalone Domain `16/16 PASS` (incl. 50 full lives 6→80), Unity EditMode `4/4 PASS`, Unity PlayMode `2/2 PASS`, real APK **40.67 MB** installed over v0.1.0 on ZTE 8050 with save preserved! |
| M3 — Butterfly & Living NPC / v0.4 | READY TO START | Multi-decade Butterfly Engine, 1000-life deterministic stress benchmark, deeper Living NPC goals/market economy. |
| M4–M6 — City, Polish, Offline 1.0 | NOT RUN | Sequential after M3. |
| M7–M10 — Online Multiplayer | NOT STARTED | Deferred until M6 Offline 1.0 gate passes and user approves. |

---

## M2 Verification Checklist

| Check | Status | Evidence / Details |
|---|---|---|
| 70 Diverse Vietnamese Event Templates (GDD 6.4 exact category distribution) | **PASS** | Validated by Python `Validate-Catalog.py` + Unity `CatalogValidator.Run` (`version=0.3.0-m2`, 0 errors). |
| 10 Living NPCs + 14 Activities + 7 Locations | **PASS** | All 10 NPCs simulate independently via Utility AI and render with strolling animation & nameplates. |
| 4 Education Paths (w/ Scholarships) + 8 Career Tracks + Biography Builder | **PASS** | Verified by `M2_Education_Career_And_Biography` + interactive `[Học & Nghề]` modal. |
| 50 Full Seeded Lives Stress Test (Age 6 → 80, 320 quarters each) | **PASS** | 0 deadlocks, 0 negative cash, 0 out-of-bounds stats ([docs/evidence/M2/domain-tests.xml](evidence/M2/domain-tests.xml)). |
| 4-Directional Walk Animation + Isometric Map Alignment Fixes + 9-Slice Cozy UI | **PASS** | 50 textures imported (`4x4` walk sheets sliced `d0_f0..d3_f3`, 9-slice borders `16px`), 5 scenes regenerated with 0 missing scripts. |
| Unity EditMode & PlayMode Tests | **PASS** | EditMode `4/4` ([docs/evidence/M2/editmode.xml](evidence/M2/editmode.xml)) • PlayMode `2/2` ([docs/evidence/M2/playmode.xml](evidence/M2/playmode.xml)). |
| Android M2 v0.3.0 APK Build & In-Place Upgrade on ZTE Blade V50 Design | **PASS** | **40.67 MB** (`106da608...`), upgraded cleanly over v0.1.0 preserving user's real save ([docs/evidence/M2/android-apk-evidence.txt](evidence/M2/android-apk-evidence.txt) • [device-m2-mainmenu.png](evidence/M2/device-m2-mainmenu.png)). |
