# Workroute

1. **Referenzstand sichern:** freigegebene Bilder in `docs/entwurf/`, aktuelle Geometrie und Maßangaben daneben, kein Überschreiben des stabilen Web-Standes.
2. **Blender in Metern:** Möbel, Geometrie, Augenhöhe, Boden- und Möbelkontakt, Fensteröffnung und echte Kaminsicht prüfen. Aktuelle Bilder in `docs/stand/` als Blender-Renderings kennzeichnen.
3. **Portables Modell:** lokale Texturen in GLB bündeln. Statik und Drehpunkte getrennt halten. `rebuild_v1/verify_layout.py` für die prüfbare geometrische Route; `audit_layout_sightline.py` für die tatsächlichen Sichtlinien im Blender-Modell.
4. **Unity 6 / URP:** glTFast 6.10.3, aktive URP-Pipeline, Menü `Federfuchs > Create Reference-First Reading Room`. Compile und Playmode; Pause/Fortsetzen, Maßstab, realer Griff, Kollision, Kamin- und Plattenspieleraktionen prüfen. Aktuell offen.
5. **iPhone:** lokal signieren, auf echtem Gerät testen: Touch, Pinch, Drehen, Ladezeit, längere Laufzeit, offline und Wiederaufnahme. Buildnummer, iPhone-Modell und Beobachtung notieren. Aktuell offen.
6. **Spielbare Abnahme vor Freigabe.** Separate Meilensteine für visuelle Referenz, Unity-Echtzeit, iPhone und Vero-Brücke. Ein Stand schaltet den anderen nicht automatisch frei.

