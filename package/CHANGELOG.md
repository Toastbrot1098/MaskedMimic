# Changelog

## 0.9.3
- Voice build: the mod no longer starts the AI server. Start it before the game; the host only looks for it locally.
- Voice build only (not the Thunderstore package): includes the optional local AI voice features; the plugin only sends audio to a loopback address.
- Fixed: Lurking mimics no longer twitch; a loading AI server is no longer started a second time.
- Fixed: Corpse-becomes-masked now initializes the behavior system and sends network messages, consistent with normal mimic behavior.
- Improved: MimicBrain dictionary cleanup when players disconnect or die, preventing memory leaks during frequent disguise changes.
- Fixed: MimicNetwork.Apply() and Send() made internal for consistent usage across mimic types.
- Fixed: Removed duplicate Send() method in MimicNetwork.cs.
- Improved: Added error handling and fallback mechanism to MimicBrain.GoToEntrance() for more robust teleportation.
- Improved: Performance optimization - Targets() method now uses caching (0.5s cache duration) for better performance with large player groups.
- New: Personality profiles for mimics (Aggressive, Shy, Curious, Balanced) - mimics now behave differently based on randomly selected profile, increasing realism.
- New: Movement pattern recording (roadmap step 6, v1) - the mod records how the copied player moves (idle ratio, average speed) and adapts the mimic's behavior to it (e.g. a lazy player produces a lazier mimic). Configurable via "MovementRecording".
- New: Lurk behavior (roadmap step 6) - the mimic can now loiter near the nearest player instead of following or exploring: it keeps a configurable distance, never runs, and shifts its position subtly, adapting to the copied player's movement style (lazier players get a calmer lurk). Configurable via "WeightLurk" and "LurkDistance".
- Fixed: State distribution bug in MimicBrain.ChooseState - the Lurk weight was missing from the total, making the Idle state unreachable when the Lurk weight was >= the Idle weight.
- Build verified: 0 warnings, 0 errors.

## 0.9.2
- This package contains no voice, microphone or AI code. The experimental local AI voice project stays in the source repository only.
- No functional changes to the masked enemy features compared to 0.6.0.

## 0.6.0
- New behavior system: mimics act like a teammate (follow groups, explore, approach lone players), get exposed by staring, hitting, fleeing players or being alone with one player, then hunt or flee and disguise again.
- Mimics only use the normal walkable nav mesh by default and cannot kill by touching while disguised.

## 0.5.2
- Monitor body cam is calmer and no longer clips into the ground.

## 0.5.0 / 0.5.1
- Spawned masked copy a real player (suit, MoreCompany cosmetics) and are listed on the ship monitor under that player's name.
- Selection of the copied player is configurable; dead players can be copied too.
- Monitor body cam of the mimic entry looks from head height.

## 0.4.1
- Fixed the wildly spinning direction indicator of masked enemies on the ship radar.

## 0.4.0
- Dead players' bodies can rise as a masked once no other living player is nearby (configurable chance and distance).

## 0.3.0
- Per-round spawn chances for masked enemies, inside and outside, on every moon.
- Host test key (default F9) to spawn a masked next to yourself.

## 0.2.0
- Masked enemies lose their mask and zombie arms.
- Nametags of all players are hidden (optionally shown again in orbit).

## 0.1.0
- Project skeleton.