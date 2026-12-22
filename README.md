# MaskedMimic

Lethal-Company-Mod (BepInEx): Masked-Gegner, die wie echte Spieler auftreten, deren Stimme lokal klonen und sich zunächst wie Mitspieler verhalten. Alle Modelle (Ollama, STT, TTS) laufen lokal und nur beim Host.

Status: Schritt 2b (in Arbeit). Masked ohne Maske/Arme, Namensschilder versteckt, Spawn-Chancen, F9-Debug-Spawn, Leichen-Mimic, Radar-Fix; neu: Mimic kopiert einen echten Spieler (Anzug, MoreCompany-Cosmetics, Eintrag im Schiffscomputer).

## Bauen
1. `LocalPaths.props.example` nach `LocalPaths.props` kopieren und Pfade anpassen.
2. `dotnet build src/MaskedMimic -c Release`
3. Die DLL wird automatisch ins Dev-Profil (`ProfileRoot`) kopiert.



