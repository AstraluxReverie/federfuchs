# Anleitung

## Öffentlichen Vertrag prüfen
Node.js installieren, diesen Branch auschecken, im Repository-Stamm `node --test living-library/test-vdef.mjs` ausführen. Beispieldatensatz: `living-library/unity-fixture/chapter.json`. Die dazugehörige Audio-Datei ist nicht enthalten.

## Unity-Abnahme (geplant)
JSON v1 einlesen, IDs und Millisekunden validieren, lokale autorisierte Audio-Datei zuordnen, abspielen, pausieren, Position speichern, App schließen und neu starten. Abweichung dokumentieren. Unbekannte Felder und ungültige Positionen ablehnen. Keine privaten Speicherinhalte austauschen.

## Hosting (noch nicht ausführbar aus diesem Branch)
Vollständiges Übergabepaket in privates Repository importieren, dessen RAILWAY.md und Docker-Konfiguration prüfen. Kosten vor Start bestätigen. Secrets ausschließlich im Hosting-Dienst setzen. Authentifizierung und persistente Speicherung vor Freigabe prüfen. Keine echten Nutzerdaten für den ersten Test.
