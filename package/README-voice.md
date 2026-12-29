# MaskedMimic (Voice Build)

Makes the **Masked** enemies behave and look much more like real players. This build additionally includes the optional **local AI voice** features. This is an early version of a bigger project, so expect rough edges and please report bugs.

**Install this mod on all players.** Spawning, behavior and voice are controlled by the host; the visual changes are applied on every client.

Source code (MIT license): https://github.com/Toastbrot1098/MaskedMimic

## Features
- **No mask, no zombie arms** - masked enemies lose their mask (and glowing eyes) and keep their arms down.
- **They copy a real player** - a spawned masked takes the suit and cosmetics of a player (works with MoreCompany cosmetics and MoreSuits) and shows up on the ship monitor with that player's name, so you cannot tell which entry is the real one.
- **Acts like a teammate** - until exposed, the mimic follows groups, explores, walks to lone players, lurks near players and stands around. It stays away from the player it copies and cannot kill by touching.
- **Exposed by behavior** - staring at it for a few seconds, hitting it, running away from it, or being alone with it for too long makes it drop the act. Then it either hunts and kills (default) or, with a chance, flees and disguises itself again as another player.
- **Hidden nametags** - nametags of ALL players are hidden. Optionally shown again while everyone is in orbit.
- **Stable radar dot and body cam** - fixes the wildly spinning direction indicator of masked enemies and gives the mimic's monitor body cam a calm view.
- **Spawns on every moon** - per-round chance (in percent) for a masked to spawn inside and/or outside, on any moon and any interior.
- **Bodies can rise (experimental)** - a dead player's body can rise as a masked copy once no other living player is nearby.
- **Local AI voice (experimental, opt-in)** - the mimic can speak with a locally cloned voice of the copied player. All models run locally on the host's PC; no audio is uploaded anywhere. See below.
- **Host test keys** - the host can spawn a masked in front of them (default F9) and make the nearest mimic speak with the copied player's voice (default F10) during a round.

## Voice - what runs and where data goes
- The voice features are **off by default** (`Voice > Enabled = false`). Recording is **opt-in per player**: a popup asks once, or set `Voice > RecordMyVoice = Yes` / `No`.
- If you opt in, short clips of what you say in voice chat (only while not muted) are sent **to the host of the lobby only**, over the game's own multiplayer/voice-chat connection - the same path normal voice chat uses. It is not sent to other players and not to any third-party server.
- The host forwards the clips to a **local AI server on the host's own PC**. The plugin refuses to talk to any address that is not on the same computer (`127.0.0.1` / `localhost` / `::1`; enforced in code), and the server only listens on `127.0.0.1`. The server stores the clips in a local folder (`voices`), builds a voice model and generates speech. It does not send audio anywhere.
- The AI server is a **separate package** (the `ai-server` folder from the repository). The mod can start and stop it together with the game (`Voice > AutoStartServer`); set `Voice > ServerPath` to the ai-server folder.
- At most **240 seconds** of recording per player per game session (configurable via `Voice > MaxSecondsPerSession`).
- Deleting the host's `ai-server/voices` folder removes all stored clips and voice models.
- The voice model (XTTS-v2) is **non-commercial** and is **not** part of this package - you download it yourself for the AI server and accept its license.

## Config
Everything can be changed in `BepInEx/config/com.lopix.maskedmimic.cfg`. Spawn, mimic, corpse, behavior and voice settings are read from the **host's** config.

| Section | Entry | Default |
|---|---|---|
| Appearance | HideMask, HideZombieArms, StabilizeRadarDot | true |
| Nametags | HideNametags, ShowNametagsInOrbit | true |
| Spawning | ChanceIndoor / ChanceOutdoor (percent per round) | 5 / 0 |
| Spawning | DelayMinSeconds / DelayMaxSeconds after landing | 20 / 180 |
| Mimic | CopyPlayers, Selection (NotNearby / Random), NotNearbyDistance, IncludeDeadPlayers, FixMonitorBodycam | true, NotNearby, 25, true, true |
| Behavior | Enabled, WalkableAreasOnly, activity weights, StareSeconds, FleeSpeed, AloneAttackSeconds, RedisguiseChancePercent, PersonalityAggressive/Shy/Curious, MovementRecording, WeightLurk, LurkDistance, ... | see config file |
| Corpse | CorpseBecomesMasked, Chance (percent), NearbyRadius (m) | true, 25, 20 |
| Voice | Enabled (false), RecordMyVoice (Ask), RecordThreshold, MaxSecondsPerSession (240), AutoStartServer, ServerPath, ServerUrl, Backend (xtts / chatterbox), Language, MimicImperfection, TestKey (F10) | see config file |
| Debug | SpawnKeyEnabled, SpawnKey | true, F9 |

## What this mod does NOT do
- No telemetry, no analytics, no accounts.
- No third-party uploads - voice data stays on your machine and the lobby's host.
- It only uses the game's existing multiplayer connection to keep the mimics in sync and (if you opt in) to send your voice clips to the host.
- It does not read or write files outside its own config file, the AI server folder and log files.
- It does not start other programs beyond the optional local AI server (which you configure yourself).

## Known issues / not yet done
- The behavior system is new and lightly tested. Turn off `Behavior > Enabled` to get plain copying without the custom behavior.
- Ladders are not supported yet; the mimic cannot reach areas that need a ladder.
- Modded cosmetics/suits other than MoreCompany and MoreSuits are not copied yet.
- The corpse feature has had very little testing.
- The AI voice features are experimental and need the separate AI server set up. Voice cloning quality depends on the recorded clips.

Feedback and bug reports are welcome.