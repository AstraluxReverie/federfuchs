# Unity 6 · native Lesehöhle

- `Unity/Assets/Federfuchs/Art/reference-layout-correction.glb`: gezielt eingebundenes Raummodell (Kaminglas portabel alpha-geblendet).
- `Unity/Assets/Federfuchs/Editor` / `Runtime`: lokale Szene, Touch/Maus, Collider-Proxys, Feuer, Licht und Plattenspieler. In Unity nicht ausgeführt.
- `Unity/Assets/Federfuchs/Reference`: eigene synthetisierte Testloops; keine fremden Aufnahmen oder Hörbuchdaten.
- `rebuild_v1`: Blender-Quellen für die Möbel und den Raum, lokaler Prüfcode, Konfigurations- und Auditdateien. `assets/writing-desk-study.glb` bleibt getrennt.
- [Einrichtung](UNITY-LINUX.md) · [Arbeitsroute](../WORKROUTE.md) · [Bilder](../docs/stand/) · [Materialherkunft](../federfuchs-rebuild/visual-nook/material-bank/manifest.json)

## Lokal reproduzieren

Die vorberechneten Teppich-/Fenstertexturen liegen in `rebuild_v1/output/`. Im Repo-Stamm `cd native-lesehoehle/rebuild_v1` und `blender -b --python-exit-code 1 -P build_room.py -- --quick --export` ausführen. `python portable_individual_glass.py output/reference-layout-correction.glb` übersetzt das Blender-Kaminglas nur im portablen Export. `blender -b output/reference-layout-correction.blend -t 2 --python-exit-code 1 -P audit_layout_sightline.py` und `python verify_layout.py` prüfen die Modellnachweise. `.blend`-Arbeitsdateien, Rohdaten und private Dienste liegen nicht im Branch.


Der Branch enthält das geprüfte Raummodell komprimiert als `.glb.gz`. Vor dem Öffnen von Unity aus dem Repo-Stamm `python native-lesehoehle/materialize_model.py` ausführen. Das Skript erzeugt die GLB lokal und prüft die SHA-256-Prüfsumme; es überschreibt keine andere vorhandene Datei.
