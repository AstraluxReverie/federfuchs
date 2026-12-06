# Echtes Waldtal für die Rundfenster-Ansicht (lokal vorbereitet)

Andreas Mischok fotografierte das [Neurathen-Rock-Castle-Panorama](https://polyhaven.com/a/neurathen_rock_castle).
Poly Haven weist es explizit mit [CC0](https://polyhaven.com/license) aus.
`manifest.json` nennt den direkten öffentlichen Download, dessen offiziellen MD5
und den selbst geprüften SHA-256. Die öffentliche Ressource wurde per GET geladen;
kein privates Bild, Login, Schlüssel oder Standort wurde an Poly Haven übertragen.

Wir haben aus dem tonemapped 8K-Panorama einen perspektivisch korrekten
56°-Ausschnitt erzeugt, leicht und kontrolliert kühler/dunkler abgestimmt
und als 720 × 720 WebP mit 62.396 Byte gespeichert. Die visuelle Rundprobe
zeigt echte Baumkronen, Felsen und Felder bis zum Horizont. Im runden
Ausschnitt sind Weggeländer und Gebäude nicht erkennbar. Kein Teil der
Nutzerreferenz wurde verwendet. Das ist keine identische Aussicht: Hier
hat der bewaldete Taleinschnitt markante Felswände, und der Himmel ist
eher gedämpft blau als rosa. Anders als ein 360°-HDRI ist die Datei nur
ein kompakter Farb-Hintergrund für eine begrenzte Blickrichtung.

Erneut erzeugen: `python project-public-panorama.py /pfad/zur/originaldatei.jpg`.
Pillow und NumPy lokal; kein Netz im Erzeugungsskript. Die Datei enthält
kein EXIF oder andere kopierte Quellenmetadaten. Die Lizenz bleibt für den
öffentlichen Ursprung dokumentiert.

Erst bei erlaubter Integration als `image/webp` vom selben geschützten
Worker ausliefern, sRGB, hinter Glas und Sprossen, ohne Schattenwurf
oder Lichtquelle. Nicht für Innenbeleuchtung oder Spielerbewegung nutzen.
Die alte Szene, die Berechtigungen und die Navigation bleiben aktuell
unangetastet. Kein iPhone- oder Live-Test.
