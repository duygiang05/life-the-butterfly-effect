# Architecture Decision Records (ADR) — LIFE V3

## ADR-001: Unity 6 LTS Target & Pinning Strategy
- **Date:** 2026-12-12
- **Status:** Accepted (Pending exact local install confirmation)
- **Context:** GDD V3 mandates Unity 6 LTS with URP 2D, Isometric Tilemap, Input System, uGUI/TMP, and GameCI Android compatibility. Currently Unity Hub/Editor is not installed locally (see `BLOCKER-001`).
- **Decision:** Target Unity 6 LTS (`6000.0.48f1` initial pin in `ProjectSettings/ProjectVersion.txt`; compatible with GameCI `unityci/editor` and Unity 6.0 LTS). Use `com.unity.ugui: 2.0.0` (which bundles TextMeshPro in Unity 6), `com.unity.render-pipelines.universal: 17.0.3`, `com.unity.2d.tilemap: 1.0.0`, `com.unity.inputsystem: 1.11.2`, and `com.unity.test-framework: 1.4.5`. When the user installs Unity 6 LTS via Unity Hub, lock `packages-lock.json` and update `ProjectVersion.txt` if a newer 6000.0.x / 6000.3.x LTS patch is installed.

## ADR-002: Zero-Dependency Deterministic JSON Parser & Atomic JSON Save Adapter (M0–M1)
- **Date:** 2026-12-12
- **Status:** Accepted
- **Context:** GDD Section 14.1 specifies: *"SQLite plugin selection gate: test clean install on Windows editor and Android IL2CPP ARM64; test read/write after restart; if no compatible dependency available, implement versioned JSON atomic save adapter temporarily and report SQLite as deferred, not done. Do not ship untested native plugin."* Additionally, Unity Editor and Android IL2CPP are not yet installed to smoke-test a native SQLite `.so` plugin.
- **Decision:**
  1. Implement `ISaveStore` port cleanly so storage is swappable without touching `Life.Domain` or `Life.Application`.
  2. Implement a strict, zero-dependency, deterministic JSON parser/serializer (`SimpleJson`) + `AtomicJsonSaveStore` with temp-file + flush + atomic replace + `.bak` known-good backup + checksum verification + optimistic concurrency (`expectedRevision`) + command receipt idempotency.
  3. Defer native SQLite (`SQLiteSaveStore`) until Unity 6 LTS + Android ARM64 IL2CPP device smoke-test is available (tracked in `docs/BLOCKERS.md`).

## ADR-003: Dual-Target C# Compatibility for Pure Domain Verification
- **Date:** 2026-12-12
- **Status:** Accepted
- **Context:** Local machine currently has Windows `.NET Framework csc.exe` (C# 5) and lacks Unity Editor and `.NET SDK`. To guarantee real, honest compilation and test execution right now without waiting for Unity installation, the pure C# layers must compile under both `csc.exe` (C# 5) and Unity 6 (C# 9 / .NET Standard 2.1).
- **Decision:** Write `Life.Domain`, `Life.Application`, and `Life.Infrastructure` in clean C# 5-compatible syntax with `noEngineReferences: true`. Keep `Life.UnityClient` and `Life.Editor` targeting Unity 6 APIs. Maintain `scripts/Run-DomainTests.ps1` alongside Unity EditMode/PlayMode test suites (`Assets/_Life/Tests/`).

## ADR-004: Isometric Grid Motor & 4-Direction A* Pathfinding
- **Date:** 2026-12-12
- **Status:** Accepted
- **Context:** GDD Section 8.2 recommends a consistent grid motor over free-body Rigidbody physics for the isometric 2:1 tilemap slice (`64x32` px, `40x40` logical grid) with deterministic 4-direction A* pathfinding and BFS connectivity verification.
- **Decision:** Implement pure C# `IsometricGridMap`, `AStarPathfinder`, and `MapConnectivityValidator` in `Life.Domain` (so both MapGenerator, PlayMode, and headless domain tests verify connectivity and obstacle avoidance identically). Unity movement controller interpolates smoothly between grid cells on `visualTime` without ever mutating `lifeTick`.

## ADR-005: Programmatic Original Prototype Art Pipeline for M1
- **Date:** 2026-12-12
- **Status:** Accepted
- **Context:** GDD Section 10.2–10.3 permits original programmatic PNG assets for M1 prototype playability, provided they follow the Warm Cozy Isometric palette, exact canvas sizes (64x32 diamond tiles, 64x96 characters, 256x256 portraits, 512x320 story illustrations, 64x64 icons), and are recorded in `Assets/_Life/Art/asset-manifest.json` with `status: "prototype"`.
- **Decision:** Generate original, clean, cohesive prototype PNG assets via `scripts/Generate-PrototypeArt.py` (Python 3.12 + Pillow) and automatically build `Assets/_Life/Art/asset-manifest.json` with SHA-256 hashes. Mark all as `status: "prototype"` (not art-final).
