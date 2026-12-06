# Living Library – öffentliche Schnittstellenübergabe

Eigenständiges Hörbuchprojekt, getrennt von der Unity-Lesehöhle. Stand 06.12.2026.

Dieser Branch enthält zunächst nur den neutralen Kapitelvertrag, Sprachbefehlsparser, zugehörige Tests und einen synthetischen Beispieldatensatz. Er ist **kein vollständiger Deployment-Stand**. Das vollständige lokale Übergabepaket Living_Library_GitHub_Uebergabe.zip enthält die Node.js-Anwendung, Offline-Bibliothek, YouTube-Adapter, literarisches Gedächtnis, Authentifizierung, Verschlüsselung, Docker- und Railway-Konfiguration. Der lokale Testbericht dokumentiert 316 bestandene Tests; Cloud, Docker, iPhone und echte KI-Aufrufe sind noch nicht abgenommen.

## Test
`node --test living-library/test-vdef.mjs`

## Unity-Vertrag v1
Stabile bookId und chapterId, title, lokaler relativer audioRef, durationMs und positionMs als sichere Ganzzahlen in Millisekunden. Version 1. Keine zusätzlichen Felder. Beide Anwendungen bleiben unabhängig. Erster späterer Test: Kapitel wählen, spielen, pausieren, App vollständig schließen, neu starten, gespeicherte Position wiederherstellen. Die Beispieldatei verweist auf eine Audiodatei aus dem lokalen Testpaket, die hier noch nicht hochgeladen wurde.

## Datenschutz und nächste Schritte
Keine privaten Erinnerungen, Gespräche, Transkripte, Zugangsdaten oder tatsächlichen Nutzerdaten in diesem öffentlichen Repository. Vollständiges Anwendungspaket in ein getrenntes privates Repository übernehmen; Node-Tests und Docker-Build ausführen, anschließend geschützte Railway-Testumgebung mit dauerhafter Speicherung und HTTPS prüfen. Keine automatische Kopplung an ChatGPT-Gedächtnis. Kein Merge in main oder Unity ohne abgestimmte Freigabe.
