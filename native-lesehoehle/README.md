# Unity 6 · native Lesehöhle

**Abschluss-Checkpoint, keine veröffentlichte App.** Der Branch enthält Raum-GLB, lokale Testmusik, Unity-Quellcode, Prüfskripte und Geometrievertrag. Frühere Entwurfsbilder sind [separat dokumentiert](../docs/entwurf/). Ältere Blender-Ansichten sind keine Unity-Aufnahmen.

1. Im Repository-Stamm: `python3 native-lesehoehle/materialize_model.py --current` (Prüfsumme, kein Überschreiben).
2. Optional prüfen: `python3 native-lesehoehle/tools/preflight_native.py`. Die Geometrieanalyse `tools/check_native_clearance.py` benötigt NumPy und SciPy.
3. Unity `6000.0.81f1`, URP `17.0.4`, glTFast `6.10.3`. Öffne `native-lesehoehle/Unity` und wähle `Federfuchs > Create Reference-First Reading Room` mit aktiver URP-Pipeline. Für echte Editor-Aufnahmen `native-lesehoehle/run-native-capture.sh /absoluter/Pfad/zu/Unity`. Der native Export erzeugt kein signiertes iPhone-Paket.
4. In Play Mode und auf echtem Gerät erst noch prüfen. Für iOS-Installation sind Xcode und Signierung nötig. Der Renderer-Einstieg ist lokal; kein privates Postfach, kein Vero-Chat und keine Cloud-Veröffentlichung werden durch diesen Commit aktiviert.

Der öffentliche Stand enthält keinen privaten Vero-Avatar; eine berechtigte lokale Kopie kann als `Assets/Federfuchs/Art/Veronimus-Standing.glb` eingebunden werden. Geheimtür und angrenzende Schreibstube fehlen in der nativen Szene; im [Geometrievertrag](tools/canonical_opening_contract.json) stehen die Originalmaße. Das alte Raumarchiv bleibt erhalten.

Materialherkunft: [Texturen](../federfuchs-rebuild/visual-nook/material-bank/manifest.json) und [Fenstermotiv](../federfuchs-rebuild/visual-nook/reference-v2/window-view-assets/README.md). [Arbeitsroute](../WORKROUTE.md)
