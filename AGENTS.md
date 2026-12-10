# Replace Stuff

Replace Stuff lets players build over existing things: swap a wall's material in place, upgrade a building where it stands, build over rock, water and fog, and put coolers and vents in walls. This repo is Steven's fork of Uuugggg's mod (Workshop `1372003680`, `alextd/RimWorld-ReplaceStuff`). The original was pulled from the Workshop and stopped at 1.6. First we catch up with the community forks. After that, it's ours to maintain.

**Read `../AGENTS.md` first, every session.** This repo's git root stops here, so some harnesses won't load it on their own. It has the target game version, the core mods this mod must work with, Multiplayer sync rules, framework policy, read-only paths, and move-don't-delete. Those rules apply here. This file only adds what is specific to this mod. If the two conflict, `../AGENTS.md` wins unless Steven says otherwise.

## What makes this mod special?

These are the things we can never compromise on.

### 1. Feels like vanilla, minus the busywork

Players love Replace Stuff because it fixes the annoying parts of building and nothing else. Rooms stay sealed, freezers stay cold, bills and owners carry over, and costs mirror vanilla deconstruct and rebuild. Don't add new resources, research or balance changes.

### 2. Doesn't break the mods that need it

Many mods depend on Replace Stuff or patch it. Keep the public surface they rely on stable: the release packageId, Def names and the classes other mods reference. When a change would break them, say so before making it.

### 3. Plays nice with the core mods

Allow Tool, RimHUD, Smarter Construction and Multiplayer (see `../AGENTS.md`). Smarter Construction also patches building jobs, so test the two together. Replace Stuff changes the map, so every player action goes through Multiplayer sync and randomness uses `Rand`.

### 4. Checked against the real game

Every patch target comes from `decompiler`, every Def field from `rimworldforge`, and every "it works" from a live game via `gabs`. Most of this mod is Harmony patches against vanilla building code, and that code moves between game versions.

## A note from Steven

I like ambitious ideas, simple systems, and software that feels obvious. Do not preserve complexity just because it already exists. Do not introduce machinery because it looks architecturally impressive. Understand the real constraint, then fight for the smallest model that makes the correct behavior unsurprising.

Channel both "measure twice, cut once" and "yagni". Fight scope creep. Try to honor the dev's intent in both a minimal and realistic fashion.

The rest of this document is meant to help you navigate the codebase and make changes effectively. Think of these instructions less as "hard rules", more as "good defaults". The developer's preferences should be able to override anything here.

Of note: Most Replace Stuff contributions will come from T3 Code, often controlled remotely. This means you should be careful about accessing data, killing dev servers, and other things that may damage the T3 Code session or the GABS instance that the contributor is using.

## Terminology

- **you** = the agent reading this file. **Steven** = the developer. **player** = someone playing the mod.
- **toolbox** = `C:\Users\Steven\Desktop\projects\RimWorldModToolbox`. **core mods**, **core files**: see `../AGENTS.md`.
- **upstream** = `alextd/RimWorld-ReplaceStuff`, the original. **origin** = `Steve524/RimWorld-ReplaceStuff`, ours.
- **replace** = change a building's stuff (material) in place. **upgrade** = build a different building over an old one, such as an electric stove over a fueled stove (rules in `Source/NewThing/NewThingFrame.cs`; a campfire is not one). The old one stays until the new one is done.
- **catch-up** = merging the community forks' fixes into origin and getting the mod running on 1.7.

## Upstream and forks

Each one is a git remote here. Upstream's last commit is June 2025 (1.6). Fork counts are commits ahead of upstream, as of 2026-12-09.

| Remote | Ahead | What it has |
|---|---|---|
| `upstream` | 0 | The original, 1.6 |
| `memegoddess` | 53 | Most active. Bug fixes, perf, better mod compat, CI |
| `mbesh` | 8 | 1.7 build fixes, null-def guards |
| `matukaa` | 34 | 1.6 fixes, release workflow |

During catch-up, review each fork's commits and take the real fixes. Skip renames, re-credits and packageId changes. Record what you took and skipped in the PR.

## The ways to hurt yourself

1. **Writing to read-only paths.** The game folder and the player-data folder (see `../AGENTS.md`) hold Steven's real install, mod list and saves.
2. **Building into `Mods`.** The Release config in `Files.csproj` copies the mod to `..\Replace Stuff - Release`, a sibling folder in `Mods`. RimWorld loads it as a second copy. Build only `Source/Replace_Stuff.csproj`, which writes this folder's `1.7/Assemblies/`.
3. **Changing the release packageId.** `About/About-Release.xml` uses `Uuugggg.ReplaceStuff`, and the mods that depend on Replace Stuff point at it. Keep it unless Steven decides otherwise. `About/About.xml` is the dev build (`DEBUuugggg.ReplaceStuff`), so it doesn't collide with the Workshop copy.
4. **Editing kit files.** `.claude/`, `.agents/`, `.codex/`, `.cursor/`, `.muse/`, `.mcp.json` and `opencode.json` are generated by the toolbox kit and git-ignored. Change them in the toolbox, then run `python <toolbox>\kit.py --refresh`.
5. **Deleting instead of moving.** Move old files to `toolbox\backups`, never delete.

## Toolbox

The kit gives this folder three project-only MCP servers and two skills. Open this folder as the project to use them.

| Tool | Use it to |
|---|---|
| `rimworldforge` | Search and inspect real Defs, generate, validate and build, read `Player.log`. Follow the `rimworld-forge` skill. |
| `decompiler` | Read the game's C# (`gameDir` = the RimWorld game folder). Find Harmony targets and real vanilla behavior. |
| `gabs` | Launch RimWorld (`games_start rimworld`) and drive the live game through RimBridgeServer. |
| `/rimworld-team` | The full spec → build → review → QA workflow. |

## Verifying

- Build: `C:\Users\Steven\.dotnet\dotnet.exe build Source\Replace_Stuff.csproj -c Release`. It targets `net10.0`, references the game DLLs (`-p:Game=<folder>` to override), publicizes `Assembly-CSharp` with Krafs.Publicizer, and writes `1.7/Assemblies/` (git-ignored). Close the game first.
- Test: `C:\Users\Steven\.dotnet\dotnet.exe test Tests -c Release`. Runs outside the game against the installed 1.7 DLLs: every Harmony patch target exists, is not an obsolete `*_NewTemp` forwarder, binds its arguments, and every transpiler still changes the real IL. Run it after any game update or patch change. It rebuilds `1.7/Assemblies/`, so close the game first.
- Validate: `rw_validate` can't read a mod folder directly. Run `powershell -NoProfile -ExecutionPolicy Bypass -File <toolbox>\team\snapshot.ps1 -Mod <this folder> -Forge <scratch> -Version 1.7`, then `rw_validate` on `<scratch>`.
- In game: `gabs` → `games_start rimworld`. Try a replace (wood wall → stone), an upgrade (fueled stove → electric stove), a blueprint over rock and one over water, and a cooler in a wall. Report in-game behavior only after a real test with no red errors from this mod in `Player.log`.
- Before changing `supportedVersions`, run `rw_doctor` against the installed game.

## Pull requests

- Never commit, push or make a PR unless Steven asks.
- `origin` is our fork. Never open PRs against `upstream` or another fork unless asked.
- Conventional commit titles, plain language: `fix(replace): doors keep their owners`.
- Body: the problem or goal in a sentence or two, then what you changed. In Verification, list your proof: build, `rw_validate`, and the live `gabs` test with a clean `Player.log`. Say plainly what you could not check. End with the model and harness that did the work.
- Anything a player sees needs in-game screenshots. Motion or timing needs a short video. Upload PR evidence to GitHub; never commit it.
- One request is one PR. Split only when asked.
- When babysitting: call `watch_pull_request` and end your turn. Do not poll or sleep. Verify each bot finding against the source, fix real ones, dismiss false positives with a written reason. Stay quiet when nothing is new; stop when bots are green on the latest commit.

## Where things live

- `About/`: `About.xml` (dev build), `About-Release.xml` (what ships), preview art.
- `LoadFolders.xml`: 1.7 only: `/` plus `1.7/` (the built assembly).
- `Defs/`, `Patches/`, `Languages/`, `Textures/`, `News/`: shared content. No `1.7/Assemblies/` until you build.
- `Source/`: one Harmony mod, one folder per feature (`Replace/`, `NewThing/` for upgrades, `OverMineable/`, `PlaceBridges/`, `CoolersOverWalls/`, `DestroyedRestore/`, `BlueprintReplace/`). Entry point: `Replace_Stuff.cs`.
