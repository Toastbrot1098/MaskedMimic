# Privacy and safety notes

MaskedMimic is a hobby project. This file explains exactly what the **optional voice features** do, because they touch the microphone and start a local program. The Thunderstore package of MaskedMimic (version 0.9.2 and later) does **not contain any of this code**; it exists only in this repository for people who build the mod themselves.

## What runs by default
Nothing voice-related. In a self-built "voice" version, `Voice > Enabled` is `false` and (in release defaults) `Voice > RecordMyVoice` is `No` unless the player changes it.

## Where voice data goes (complete list)
1. **Player's PC -> host (over the game's multiplayer connection).** If a player opts in (`RecordMyVoice = Yes`, or answers the popup with "Yes"), short clips of what they say in voice chat (only while not muted) are sent to the **host of the lobby** using the same multiplayer connection the game itself uses for voice chat. Depending on how the lobby is connected, this traffic can travel over the internet (for example via Steam), exactly like the game's normal voice chat. It is sent to the host only, not to other players and not to any third-party server.
2. **Host's game -> AI server on the host's own PC.** The host's game forwards the clips to a local AI server. The plugin **refuses to talk to any address that is not on the same computer** (`127.0.0.1`, `localhost` or `::1`; checked in code), and the AI server itself only listens on `127.0.0.1`.
3. **AI server.** The host starts it by hand before the game; the mod never starts a program. It stores the clips in a local folder (`voices`), builds a voice model from them and generates speech. It does not send audio anywhere.

## What does use the internet
- Model files (speech recognition, voice cloning, a voice for the fallback speaker) are downloaded once from their public hosting (e.g. Hugging Face) when the AI server is set up or first started. No voice data is uploaded during that.
- Normal multiplayer traffic of the game, including the clips described in point 1 if a player opted in.

## Player control
- Recording is opt-in per player. It can be switched off at any time in the config; at most 240 seconds per player and game session are sent (configurable).
- Deleting the host's `ai-server/voices` folder removes all stored clips and voice models.

## What the mod does not do
- No telemetry, no analytics, no accounts.
- No file access outside its own config, the AI server folder and log files.