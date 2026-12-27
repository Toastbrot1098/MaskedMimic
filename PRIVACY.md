# Privacy and safety notes

MaskedMimic is a hobby project. This file explains what the optional voice features do, because they touch the microphone and start a local program.

## What runs by default
Nothing voice-related. In the Thunderstore release, `Voice > Enabled` is `false` and `Voice > RecordMyVoice` is `No`. The mod then only changes how masked enemies look and behave.

## Voice recording (opt-in)
- Only if a player sets `RecordMyVoice` to `Yes` (or answers the popup with "Yes").
- The mod listens to the game's own microphone pipeline (Dissonance) and keeps short clips only while the player is actually speaking and not muted.
- Clips are sent over the game's existing multiplayer connection to the **host only**. Nothing is sent to any server on the internet.
- The host's computer stores the clips in a local folder and uses them to build a voice model. At most 240 seconds per player and game session are sent (configurable).
- A player can switch it off at any time in the config. Deleting the host's `voices` folder removes the stored clips.

## Local AI server (optional, separate download, not part of the Thunderstore package)
- If `Voice > Enabled` is `true` and `Voice > ServerPath` points to the AI server folder, the host's game starts that server as a local process (`python -m server.main`) on `127.0.0.1` and stops it when the game ends.
- The server runs speech recognition, a small language model (via a locally installed Ollama) and a voice cloning model. All of it runs on the host's own PC. The only network access is the one-time download of model files.
- The source code of the plugin and the server is in this repository.

## Other things worth knowing
- The mod does not read or write files outside its own config, the AI server folder and its log files.
- The mod does not collect telemetry.