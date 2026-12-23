# MaskedMimic

Lethal-Company-Mod (BepInEx): Masked-Gegner, die wie echte Spieler auftreten, deren Stimme lokal klonen und sich zunächst wie Mitspieler verhalten. Alle Modelle (Ollama, STT, TTS) laufen lokal und nur beim Host.

Status: Schritt 5a (Verhalten). Mimics verhalten sich wie Spieler (folgen Gruppen, erkunden, gehen zu Einzelnen), fliegen durch Anstarren/Schlagen/Wegrennen/Alleinsein auf, jagen dann oder tarnen sich neu. Leitern folgen.

## Bauen
1. `LocalPaths.props.example` nach `LocalPaths.props` kopieren und Pfade anpassen.
2. `dotnet build src/MaskedMimic -c Release`
3. Die DLL wird automatisch ins Dev-Profil (`ProfileRoot`) kopiert.




