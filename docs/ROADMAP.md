# MaskedMimic - Roadmap

Stand: Version 0.4.1 (Maske/Arme weg, Namensschilder, Radar-Fix, Spawn-Chancen, F9, Leichen-Mimic).
Alle Modelle laufen lokal und nur beim Host. Alle Spieler brauchen die Mod (Anzeige, Mikro-Clips, Emotes).

## Schritt 2b - Aussehen vervollstaendigen (ERLEDIGT, getestet: Kopie von Spieler, Anzug, Cosmetics, Monitor-Eintrag, Bodycam)
- Eintrag im Schiffscomputer mit dem Namen des Originals (Namens-Suffix "2" des Spiels abfangen, Reihenfolge der Liste bei allen Clients gleich halten).
- Anzug/Skin-Kopie: Vanilla-Anzug, MoreSuits, MoreCompany-Cosmetics (JigglePhysics, Furry Tails), danach ein allgemeiner Fallback fuer andere Mods. Per Config abschaltbar.

## Reihenfolge (festgelegt): 2b, dann 5 (Verhalten), danach 3 und 4 (Stimme), dann 6.
Der Python-Server wird vom Plugin automatisch mit dem Spiel gestartet und gestoppt.

## Schritt 3 - Stimmen einsammeln (Client)
- Warn-Popup im Lethal-Company-Stil (einmal pro Profil und wenn ein neuer Spieler beitritt).
- Jeder Client schneidet sein eigenes Mikro lokal mit (Sprachaktivitaet), sendet Clips ueber eigene Netcode-Nachrichten an den Host.
- Host speichert pro Spieler die besten Clips (Qualitaet, Laenge, Rauschen) - nur lokal, loeschbar.

## Schritt 4 - Lokaler KI-Server (Host)
- 4a Benchmark: TTS-Kandidaten auf der RTX 3060 Ti (8 GB) testen - Deutsch, Latenz, VRAM, Klonqualitaet. Whisper auf der CPU.
- 4b Python-Server (FastAPI): /stt (faster-whisper), /chat (Ollama), /tts (Klon-Stimme aus Referenz-Clips), /health.
- 4c Setup-Skript: Modelle laden, Server starten/stoppen. Trennung: Server ohne Spiel testbar.

## Schritt 5 - Verhalten und Tarnung
- Eigene Verhaltenssteuerung statt Vanilla-Masked-KI: wie ein Spieler laufen, folgen, stehen, ruhige Idle-Moves.
- Nur Wege, die Spieler auch gehen koennen (keine Abkuerzungen ueber Waende/Kanten, Off-Mesh-Links pruefen; Leitern separat behandeln).
- Blick/Kopf bei Sonderbewegungen (Leiter etc.) sauber halten; Monitor-Bodycam folgt dem Koerper.
- Tarnung endet, wenn erkannt (Text + Verhalten: schlagen, lange anstarren, wegrennen) oder bei sehr langer Isolation (Config).
- Sprachbefehle von Spielern in Hoerweite ("spring", "geh mit Spieler X", "schreib Maske"), Ollama wandelt Saetze in Aktionen um.
- Gesprochene Antworten: Host erzeugt Audio, verteilt es an alle, 3D-Wiedergabe am Mimic (synchron bei allen).
- Optional: Persoenlichkeitsprofil pro Spieler (Gesagtes, Verhalten) fuers Chat-Modell.

## Schritt 6 - Bewegungen, Emotes, Items
- Bewegungsmuster aufzeichnen und nachspielen (Version 1), spaeter lernend (Version 2).
- Emotes (TooManyEmotes, BetterEmotes inkl. Schild-Emote).
- Items in der Hand, Taschenlampe, Walkie-Talkie.
- Lernmodus (Config): Taktik-Gewichte pro Runde, optional dauerhaft gespeichert.

## Laufend
- Config-Komfort (LethalConfig), Logging, Fehlerhandling wenn der Server nicht laeuft (dann einfache Fallback-Stimme oder nur Verhalten).
- Update-Pakete ueber build-package.ps1, Changelog pflegen.
- Regel: kein Code von Mirage oder Wendigos uebernehmen (Lizenz).