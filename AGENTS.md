# AGENTS.md — LIFE: The Butterfly Effect (Unity V3)

> Source of truth: [LIFE_Butterfly_Effect_Master_GDD_v3_Unity.md](LIFE_Butterfly_Effect_Master_GDD_v3_Unity.md) & [AGENT_PROMPT_LIFE_V3.md](AGENT_PROMPT_LIFE_V3.md)

## Core Rules

1. **Architecture & Dependencies**
   - Unity 6 LTS, C#, URP 2D, Isometric Tilemap (2:1, 64x32 px), Input System, uGUI + TextMeshPro.
   - `Life.Domain`, `Life.Application`, `Life.Infrastructure` MUST have `noEngineReferences: true` (ZERO `UnityEngine` dependency) and compile cleanly on both Unity 6 and standalone C# compilers (`csc.exe` / .NET).
   - UI/Views NEVER mutate `GameState`, money, or storage directly; ALL state changes go through `IGameGateway.ExecuteAsync(GameCommand)`.
   - Two independent clocks: `lifeTick` (integer quarter; only `AdvanceQuarter` increments age/economy) vs `visualTime` (frame-based movement/animation only).
   - Pure C# PCG32 deterministic PRNG with separate persisted streams (`world`, `npc`, `event`, `cosmetic`). Never use `System.Random`, `UnityEngine.Random`, or `string.GetHashCode()` in simulation.
   - Money is checked `long` (64-bit integer VND) recorded through append-only `MoneyLedgerEntry`. No floating-point currency.

2. **Editor Automation & Assets**
   - Generate scenes, prefabs, tilemaps, and UI via idempotent `Life.Editor.*` scripts.
   - Never delete authored assets or rewrite `.meta` GUIDs.
   - Track all art/audio assets in `Assets/_Life/Art/asset-manifest.json` with SHA-256, license, and status (`prototype` / `reviewed` / `final`).

3. **Verification & Honesty**
   - Never report PASS without real command output/evidence in `docs/evidence/Mx/`.
   - Never fabricate Unity builds, test XML, screenshots, or ADB results.
   - Mark missing prerequisites (e.g., Unity Editor, Android device, GitHub secrets) as `BLOCKED` in `docs/BLOCKERS.md` with exact user instructions.
   - Do not implement online/backend (`server/`, Netcode) before M6 Offline 1.0 gate is passed and user approves.

4. **Security & Scope**
   - Stay inside the workspace. Never install software outside workspace, push to remote, create paid cloud services, or access credentials without explicit user approval.
   - Never commit keystores, `.ulf` licenses, or secrets.

5. **Resume Protocol**
   - Always read `docs/PROGRESS.md`, `docs/BLOCKERS.md`, `docs/DECISIONS.md`, and `git status` / `git diff` before resuming.
