# MaskedMimic

Lethal-Company-Mod (BepInEx): Masked-Gegner, die wie echte Spieler auftreten, deren Stimme lokal klonen und sich zunächst wie Mitspieler verhalten. Alle Modelle (Ollama, STT, TTS) laufen lokal und nur beim Host.

Status: Schritt 5a (Verhalten). Mimics verhalten sich wie Spieler (folgen Gruppen, erkunden, gehen zu Einzelnen), fliegen durch Anstarren/Schlagen/Wegrennen/Alleinsein auf, jagen dann oder tarnen sich neu. Leitern folgen.

## Bauen
1. `LocalPaths.props.example` nach `LocalPaths.props` kopieren und Pfade anpassen.
2. `dotnet build src/MaskedMimic -c Release`
3. Die DLL wird automatisch ins Dev-Profil (`ProfileRoot`) kopiert.

## Download / Build it yourself
There is no ready-made download of the voice version. If you want it, you have to build it yourself: install the .NET SDK and Lethal Company, then follow the steps under "Bauen" above (in short: copy `LocalPaths.props.example` to `LocalPaths.props`, adjust the paths, run `dotnet build src/MaskedMimic -c Release`). The host also needs the [AI server](https://github.com/Toastbrot1098/MaskedMimic-AI-Server) and starts it before the game.

## License
The code in this repository is released under the MIT License (see `LICENSE`). Privacy notes about the optional voice features are in `PRIVACY.md`.

The optional AI server uses third-party models and libraries that keep their own licenses and are **not** part of this repository or the Thunderstore package. For example, the XTTS-v2 voice model may only be used for non-commercial purposes; the user downloads it themselves and accepts its license. Check the license of every model you use.

This mod does not contain code from other Lethal Company mods. The game's own classes are patched with Harmony; the game's code is not distributed here.

## Credits
Created by Toastbrot1098 (Lopix). Developed together with Claude (Anthropic) as AI coding assistant.
