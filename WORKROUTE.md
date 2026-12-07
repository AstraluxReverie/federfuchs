# Workroute

## Aktueller Verkaufsraum · 7. Dezember

1. Vollständigen, privaten Arbeitsstand getrennt in Unity 6 / URP importieren; der öffentliche Auszug ist nicht ausführbar.
2. Acht tatsächliche Unity-Ansichten bei Tag und Abend aufnehmen und mit dem Entwurf abgleichen. Fenster, Grundriss und Salonübergang bleiben unverändert.
3. Türen, Buchrückgabe, Regalleiter, Laufwege, Schrankfächer und Beleuchtung im Play Mode abnehmen. Körper- und Handkontakte der Bewohner separat qualifizieren.
4. Signierten iPhone-Teststand prüfen: Touch in beiden Ausrichtungen, tatsächliche Framerate, Ladezeit und Offline-Kernfunktionen.
5. Erst nach echter Abnahme einen spielbaren Stand freigeben. Kein Web-Ersatz, keine privaten Dateien im Repository.

**Früherer Lesehöhlen-Checkpoint vom 6. Dezember (Archiv).**

1. Erst das aktualisierte Raum-GLB lokal entpacken und Datenprüfung laufen lassen. Statische Modellprüfungen sind keine Abnahme.
2. In einem aktivierten Unity 6.0.81f1 die Szene importieren und echte URP-Ansichten in beiden Ausrichtungen und nach hinten erzeugen.
3. Geheimregal, Öffnung und angrenzende Schreibstube anhand des [Geometrievertrags](native-lesehoehle/tools/canonical_opening_contract.json) zusammen einbauen; geschlossene Tür, Schwenkbereich und Durchgang beidseitig testen.
4. Tür, Laufwege, Sofa, Kamin, Plattenspieler, Buch und Tasse im Play Mode und auf dem iPhone prüfen. Privaten Avatar und geschützte Brücke separat und ohne Chatdaten anbinden.
5. Erst nach echter Abnahme einen App-Stand freigeben. Kein Web-Ersatz, keine Änderung an Pages.

### Bisherige Arbeitsroute (Archiv)

1. **Referenzstand sichern:** freigegebene Bilder in `docs/entwurf/`, aktuelle Geometrie und Maßangaben daneben, kein Überschreiben des stabilen Web-Standes.
2. **Blender in Metern:** Möbel, Geometrie, Augenhöhe, Boden- und Möbelkontakt, Fensteröffnung und echte Kaminsicht prüfen. Aktuelle Bilder in `docs/stand/` als Blender-Renderings kennzeichnen.
3. **Portables Modell:** lokale Texturen in GLB bündeln. Statik und Drehpunkte getrennt halten. `rebuild_v1/verify_layout.py` für die prüfbare geometrische Route; `audit_layout_sightline.py` für die tatsächlichen Sichtlinien im Blender-Modell.
4. **Unity 6 / URP:** glTFast 6.10.3, aktive URP-Pipeline, Menü `Federfuchs > Create Reference-First Reading Room`. Compile und Playmode; Pause/Fortsetzen, Maßstab, realer Griff, Kollision, Kamin- und Plattenspieleraktionen prüfen. Aktuell offen.
5. **iPhone:** lokal signieren, auf echtem Gerät testen: Touch, Pinch, Drehen, Ladezeit, längere Laufzeit, offline und Wiederaufnahme. Buildnummer, iPhone-Modell und Beobachtung notieren. Aktuell offen.
6. **Spielbare Abnahme vor Freigabe.** Separate Meilensteine für visuelle Referenz, Unity-Echtzeit, iPhone und Vero-Brücke. Ein Stand schaltet den anderen nicht automatisch frei.

