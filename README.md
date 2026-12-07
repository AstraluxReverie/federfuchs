# Zum träumenden Federfuchs

## 7. Dezember 2026 · Verkaufsraum: öffentlicher Quellstand

Der [separate Verkaufsraum-Quellstand](native-verkaufsraum/README.md) dokumentiert den neuen nativen Fortschritt, von Tresen, Salon und Möbeln bis zu Buch-, Leiter-, Licht- und Vitrinenbedienung. Kein Web-Update, keine installierbare App. Die Unity-/iPhone-Abnahme steht aus. Private Originale und Verbindungen bleiben außerhalb des Repositorys.

Interaktives dreigeschossiges Antiquariat in Buchhaim.

## 6. Dezember 2026: Abschluss-Checkpoint der Unity-Lesehöhle

Dieser Branch sichert den Entwicklungsstand; keine veröffentlichte App und kein Update der spielbaren Website. Die laufende Entwicklung ist pausiert.

- Runder Fensterrahmen mit geschwungenen Streben, wärmeres Holz, Efeu, versetzte Sofalampe und passendere Kollisionsflächen für Sofa, Decke und Tisch.
- Unity-Quellcode: Touch und Pinch im Hoch- und Querformat, bedienbarer Kamin, Leselicht, Sitzen und Lesen sowie fünf auswählbare Platten, Tonarm, Pause/Fortsetzen und Schranktüren. Das sind implementierte, nicht auf einem Gerät bestätigte Funktionen.
- Lokal geprüft: 19 eindeutige Raumanker, 34 texturierte Sofa-/Deckenflächen, sechs eingebettete Teststücke (eins davon Reserve), Wege zu vier Sitzplätzen im Geometriemodell. Sieben Brückentests liefen lokal mit Testdaten. Kein Test mit Veros echtem Chat.
- Offen: Die echte Geheimtür und die angrenzende Schreibstube sind noch nicht in diese Szene übernommen. Der Geometrievertrag hält die Originalmaße fest. Ein aktivierter Unity-Editor, echte URP-Aufnahmen, Play Mode und der iPhone-Test fehlen.
- Veros stehendes Modell ist im privaten Arbeitsstand, nicht im öffentlichen Repository. Der GitHub-Stand lässt sich ohne privaten Avatar vorbereiten. Keine Zugangsdaten, privaten Chats, Erinnerungen oder privaten Builds im Commit.

[Einstieg in den Unity-Ordner](native-lesehoehle/) · [Changelog](CHANGELOG.md) · [Workroute](WORKROUTE.md)

## Projektübergabe – 26.11.2026

Zuletzt im Gespräch dokumentierter Stand: [Version 0.34](https://astraluxreverie.github.io/federfuchs/?v=034). Dieser Stand ist noch erneut technisch zu prüfen.

Bei Chatwechsel zuerst diese README und die aktuellen Quelldateien lesen. Tatsächlichen Repository-Stand prüfen; keine erledigten Aufgaben aus bloßen Gesprächsankündigungen ableiten. Nach jedem größeren Arbeitspaket diese Übergabe aktualisieren: Commit, Versionslink, geprüfte Funktionen, offene Fehler und nächste Schritte.

## Anforderungen und offene Arbeiten

- Drei vollständige Geschosse; Raum-, Tür-, Treppen- und Laufwegprüfung.
- Keine Wendeltreppe. Variante A: Treppe mit integriertem Bücherregal, Goldornamenten, bordeauxrotem Läufer, Büchern, Efeu und Laternen. Freier oberer Austritt zwingend.
- Regal-Binärtransfer und Integration prüfen; Möbelplatzhalter vorbereiten.
- Vollständige Seitentexturen und hochwertige Modelle; fehlerhafte Generatorausgaben nicht unverändert übernehmen.
- Three.js: sichtbare Geometrie und Kollisionsgeometrie getrennt prüfen; Durchgänge und Geschosswechsel testen.
- UI: keine Worttrennung mitten im Wort; Schrift und Rahmen responsiv anpassen.
- Browser- und Darstellungstests ausschließlich durch den Nutzer; technische statische Prüfungen durch den Assistenten; direkte Versionslinks, größere abgeschlossene Updates statt vieler Zwischenversionen.
- Eigenständig Alternativen bei technischen Hindernissen wählen; kein eingeschalteter Nutzer-Laptop vorausgesetzt.

## Wiederverwendbarer Google-Drive-Objektimport (Soll-Workflow)

1. Quelldatei in Google Drive anhand Datei-ID und Name identifizieren; bevorzugt GLB, alternativ glTF mit sämtlichen Texturen und Binärdateien. Keine öffentlichen Drive-Freigaben ohne Zustimmung.
2. Originaldatei binär abrufen, nicht als Text oder Vorschau. Dateigröße, Format und Vollständigkeit prüfen. GLB: Header `glTF`, Version 2 und deklarierte Länge kontrollieren.
3. Bei Bedarf mit Trimesh/geeigneter 3D-Software Geometrie, Maßstab, Orientierung, Ursprung und Materialien korrigieren. Original erhalten. Bei Treppen freie Austrittsfläche und begehbare Kollisionsgeometrie sicherstellen.
4. Geprüftes Modell über binärfähigen GitHub-Transfer in den bestehenden Asset-Ordner übernehmen. Falls Git-Blobs verwendet werden: Base64 korrekt kodieren, Blob/Tree/Commit erzeugen und Branch-Referenz ohne Force aktualisieren. Pfadkonvention vorher im Repository prüfen. Keine Drive-Vorschau-URLs als Laufzeit-Assets verwenden.
5. Objekt in vorhandene Three.js-Ladelogik integrieren, Position, Rotation, Maßstab und Kollision konfigurieren. Ladefehler sichtbar behandeln.
6. Deployment und HTTP-Abruf technisch prüfen; Browser-Abnahme auf Texturen, Perspektiven, Laufwege und Performance ausschließlich durch den Nutzer.
7. Objekt-ID, Drive-Datei-ID, Repository-Pfad, Lizenz/Quelle, Maße, Transformation, Commit und Testergebnis dokumentieren. Keine Zugangsdaten speichern.

Dieser Workflow ist eine technische Vorgabe, noch kein nachgewiesener automatisierter Ende-zu-Ende-Import. Offene Schritte erst nach tatsächlicher Ausführung als erledigt markieren.

## Verifizierter Quellcodebefund

- index.html trägt bereits Version 0.35; Service Worker verwendet Cache v035.
- assets/manifest.json registriert original-regal.glb im Slot ff_shelf_original, freigegeben nach federfuchs-original-v1. Binärdatei und Laufzeitintegration separat prüfen.
- Lokaler GLB-Loader, Inventar-Slots, Möbelplatzhalter, Wandprüfung und Editor-Kollisionen sind vorhanden. Bestehende Funktionen erhalten.
- Browser-Tests und visuelle Abnahme übernimmt ausschließlich der Nutzer. Der Assistent führt statische Prüfungen, Assetvalidierung und Implementierung durch und liefert direkte Versionslinks. Nicht auf Browser-Abnahme warten, um weitere technische Arbeit zu erledigen; keine ungetestete Funktion als visuell bestätigt bezeichnen.
- Offen: tatsächlicher Drive-Binärtransfer, Treppenmodell A, freie Podeste und Durchgänge, robuste Modellintegration, responsive Beschriftungen, technische Release-Prüfung.

## Version 0.36

[Website](https://astraluxreverie.github.io/federfuchs/?v=036). Quellcode-Commit 3224c3675ad58377fa0248efe39189779e89e003: bordeauxrote Treppenläufer mit Messingstangen und Geländerornamenten auf beiden geraden Läufen; responsive einzeilige Schaltflächen, verbreiterter Werkzeugbereich; versionierte GLB-Abrufe und erneuerter Service-Worker-Cache. Bestehende Treppenöffnungen und Navigation unverändert. Browser-Abnahme durch Nutzer ausstehend. Noch offen: integrierte Treppenregale, Efeu, Laternen, tatsächlicher Drive-Transfer, umfassende Kollisionsprüfung. Veröffentlichung über GitHub Pages nicht unabhängig bestätigt.

## Version 0.37 – Eingang

index.html ist jetzt eine eigenständige leichte Startseite; interior.html enthält die vollständige 3D-Welt. Außenumgebung und Garten bleiben im Code, sind ausgeblendet. Mobile initiale Schatten und Antialiasing reduziert. Freigegebene Fassadenvorlage muss noch als assets/facade.webp binär übertragen werden; bis dahin lokale Bildauswahl und direkter Eingang verfügbar. Tür-Hotspot ist relativ zum Bild positioniert. Fassadenabgleich mit tatsächlichen Fenstern/Möbeln, weitere Performance- und Touch-Korrekturen offen. Browser-Abnahme ausschließlich Nutzer.

## Deployment-Diagnose 0.38

main enthält index.html, entrance.html und interior.html. Service Worker trennt Navigationscache nach URL und wird auch aus interior.html mit v038 registriert. Nutzer meldet HTTP 404 für entrance.html; externe Abrufversuche nicht möglich. GitHub Pages Deploymentstatus und Einstellungen sind mit verfügbarem Connector nicht abrufbar. Keine weitere Versionsnummer bis Veröffentlichung geklärt. Fassadenbildtransfer weiterhin offen.

## Eingang und Klangwelt

Nutzer sieht weiterhin alte Live-Version. Veröffentlichung und Fassaden-Binärtransfer bleiben höchste Priorität. Eingang soll Straßenperspektive, fotorealistische Fassade, animierte Tür, Kamerafahrt und direkten Ich-Perspektive-Spawn bieten. Erste synthetische Außenklänge (Rascheln, Schritte, ferne Glockentöne) mit Audio-Opt-in implementiert; keine Originalbuch-Tonaufnahme. Weitere Klanggestaltung: Buchhändler, Papier, Federkiele, Wagen, fantastische Stadtbewohner, dezente Windgeräusche. Mobile Browser benötigen Nutzerinteraktion für Audio. Browser-Abnahme durch Nutzer.

### Weiterentwicklung ohne Live-Abnahme

Commits 6d70e0f und 6f9650c: identische Eingangsseiten, CSS-Türsimulation, Ladeüberblendung, Prefetch erst bei Eintritt, Außenklang blendet aus, lokale Bild-URLs werden freigegeben, reduzierte Bewegung berücksichtigt. Automatische Cache-Löschung entfernt, um wiederholte Downloads zu vermeiden. Beide Inline-JavaScript-Blöcke syntaktisch geprüft. Keine Browser-Abnahme; Fassadenbild fehlt weiterhin, CSS-Tür ist kein echtes 3D-Türmodell. Live-Deployment weiterhin offen.

### Begrenzte Außenansicht

Freigegebene neue Bildkomposition: vollständiges Haus, Buchhaimer Gassen, Himmel und Pflaster. Fester Standort; Wischen, Pfeiltasten und Zentrieren implementiert als begrenztes 2D-Panning mit Zoom, keine echte sphärische Projektion. Bild enthält eingebrannte UI-Symbole und abweichenden Schriftzug; vor finaler Integration bereinigen. Bildtransfer und Live-Abnahme offen. Inline-JS syntaktisch geprüft.

### Grafische Navigation – Nutzerentscheidung

Goldene Pfeile der freigegebenen Panorama-Grafik bleiben sichtbar und erhalten deckungsgleiche transparente Buttons. Buchsymbol öffnet ein Besuchermenü; Zentrierung verfügbar. Tür-Hotspot an neue Komposition angepasst, künstlicher CSS-Türflügel deaktiviert. Zielasset assets/buchhaim-panorama.webp noch nicht übertragen. Bildverschiebung bleibt 2D-Prototyp; echte Panorama-Projektion und Originaltür-Freistellung offen. Syntaxprüfung erfolgreich, keine Browser-Abnahme.


## Verbindlicher Übergabestand – 26.11.2026, Arbeitspause

Maßgeblich ist main, nicht eine frühere Chat-Vorschau. Letzte bestätigte Codeänderungen: 8cb8fdcaeb9795abd8451a4cc4ce931dc6bbc0b0 (index.html), 1b1213b8f8ca74963bbd7fff8ab5e4fc26c3f851 (entrance.html). Beide Eingangsseiten identisch, sichtbare goldfarbene Ersatzbuttons außerhalb der beweglichen Kulisse; JavaScript syntaktisch geprüft. Originalgrafik der Buttons noch nicht integriert. Keine neue Release-Nummer, keine erfolgreiche Live-Abnahme.

### Changelog (Ergänzung)
- 0.36: Treppenläufer, Messingdetails, GLB-Versionierung, responsive UI.
- 0.37: Trennung leichter Eingang / bestehende 3D-Innenwelt.
- 0.38: URL-spezifischer Navigationscache; direkter Eingang mit entry=door; synthetische Klangkulisse; begrenzte Blicksteuerung; Besuchermenü; sichtbare Ersatznavigation.
- Lokale HTML-Prototypen mit eingebetteten Bildern, Türtextur und Symbolausschnitten wurden erstellt, aber nicht ins Repository übertragen. Nutzer meldete fehlende Grafiken, zu kleine Darstellung und funktionslose Symbole. Keine weitere lokale HTML-Vorschau als Release präsentieren.
- Letzte GitHub-Prüfung: assets/facade.webp und assets/buchhaim-panorama.webp liefern beide 404 im Repository. Vercel-Freigabe wiederholt fehlgeschlagen (abgelaufener Link); diesen Weg nicht erneut ohne ausdrücklichen Wunsch verfolgen. GitHub Pages zeigte alte Version bzw. 404; main/root laut Nutzer bereits eingestellt.

### Nächstes Arbeitspaket in Prioritätsreihenfolge
1. Original-Panorama aus dem bisherigen Chat bzw. gesicherten Dateien wiederbeschaffen und binär ins Repository übertragen. Freigegebene Komposition: ganzes Haus, Buchhaimer Gasse, Himmel, Pflaster, warmes Licht, blaues Sofa, goldene Richtungspfeile und Buchsymbol. Schriftzug exakt „Zum träumenden Federfuchs“. Keine beliebige Ersatzgrafik als Original ausgeben. Bilddateien nach Upload erneut abrufen und Format/Größe prüfen.
2. Originalsymbole freistellen und als feste, funktionierende Touch-/Maus-Schaltflächen über der Kulisse platzieren; eingebrannte Symbole aus beweglichem Hintergrund entfernen. Fester Standort, Blick links/rechts/oben/unten, kein Blick nach hinten. Echte zusätzliche Bildinformation bzw. passende Projektion statt bloßem Verschieben eines Einzelbildes. Mobil ausreichend große Darstellung, keine abgeschnittenen Wörter.
3. Originaltür aus Fassadentextur freistellen, korrekte Scharnierbewegung, sichtbarer Innenraum hinter der Tür, passende Beleuchtung, Türgeräusch und Kamerafahrt; Übergang in bestehende Ich-Perspektive des Ladens. Keine künstliche braune Ersatztür. Außen-3D-Code erhalten, aber nicht anzeigen.
4. Klangwelt ausbauen: Papier, Federkiele, Buchhändlerstimmen, Schritte, Wagen, Glocken, fantastische Bewohner, Wind; Audio-Opt-in und Stummschaltung, Überblendung beim Eintritt. Bisherige Synthese ist nur Prototyp.
5. Innenwelt erhalten und vervollständigen: drei Geschosse, Treppe A mit integriertem Regal, Goldornamenten, bordeauxrotem Läufer, Büchern, Efeu, Laternen; freie obere Austritte, funktionierende Türen, Kollisions- und Laufwegprüfung; hochwertige vollständige Texturen, Möbelplatzhalter, Originalregal und Drive-Import. Fenster und sichtbare Möbel mit Fassade abgleichen.
6. Technische Prüfungen: Dateireferenzen, Assetformate, JS-Syntax, Kollisionslogik, Ladefehler, Cache und Deployment. GitHub Pages tatsächlich überprüfen, nicht aus erfolgreichen Commits auf Veröffentlichung schließen. Direkter HTTPS-Versionslink erst nach bestätigter Veröffentlichung; visuelle und Browser-Abnahme ausschließlich Nutzer.
7. README und Changelog nach größeren Arbeitspaketen aktualisieren. Keine Zugangsdaten speichern, keine öffentlichen Drive-Freigaben ohne Zustimmung.

### Arbeitsweise und Wiederaufnahme
Nutzer möchte eigenständige zusammenhängende Umsetzung, alternative Lösungswege bei Hindernissen, keine wiederholten Problembeschreibungen ohne Handlung, keine unnötigen Rückfragen und keine Zwischenprototypen als fertige Ergebnisse. Laptop muss nicht eingeschaltet sein. Warm und ehrlich kommunizieren; keine Behauptung über ausgeführte Arbeit ohne Tool-Ergebnis. Bei Chatwechsel zuerst README und tatsächlichen Repository-Stand lesen. Nicht erneut Vercel-Freigaben oder bereits erfolglose Vorschauwege wiederholen.

### Lokale Referenzen (nur bisherige Sitzung, Persistenz nicht garantiert)
- /mnt/data/facade.webp
- /mnt/data/federfuchs-browser.html
- /mnt/data/federfuchs-aussenwelt-korrigiert.html
- /mnt/data/federfuchs-aussenwelt.html
- Freigegebene Panorama-Bildgeneration: ac50853c-1e5b-40dd-93ca-80f2e95b18f0; isolierte Hausvorlage: fae2a08f-22f5-4fdb-a678-a838d5f0b8a2. IDs sind Wiederauffindehinweise, keine öffentlichen Asset-URLs. Originaldateien im neuen Chat ggf. erneut beschaffen.

## Version 0.39 – Wieder vor der Tür

- Das gesicherte Fassadenmotiv ist wieder als lokales WebP hinterlegt. Die goldenen Pfeile und das Buchsymbol sind separat hinterlegt, damit sie an ihrem Platz bleiben, während sich das Bild bewegt.
- Der Schriftzug lautet „Zum träumenden Federfuchs“. Die vorhandene Fassadenansicht mit Gasse, Pflaster und blauem Sofa bildet die Grundlage; die Reparatur betrifft den Schriftzug und die alten Retuschestellen.
- Die Tür animiert den aus der Fassade gewonnenen Flügel und öffnet anschließend den tatsächlich vorhandenen 3D-Verkaufsraum im Gehmodus. Der kurze Blick hinter den Flügel ist ein statischer Bildausschnitt. Der Eingangslink funktioniert auch ohne JavaScript oder bei einem Bildfehler.
- Der Straßenblick ist gerichtet und auf den Bildausschnitt beschränkt, kein 360°-Panorama. Pfeile, Tastatur, Wischen, Buchmenü, Zentrierung und freiwillige Geräuschkulisse sind getrennt. Das Hochformat nutzt einen größeren, zur Fassade ausgerichteten Ausschnitt.
- Das registrierte Originalregal liegt bereits als vollständiges GLB v2 im Repository. Keine neue Wendeltreppe und keine Änderung am Grundriss oder an der Möblierung.
- Technisch: `node --test tests/eingang.test.mjs`, Syntaxprüfungen, Bildformate und ein abgeglichener Release-Cache v039. Browser- und Sichtabnahme auf dem iPhone bleiben offen.
- Nächste Arbeiten: zusätzliche echte Bildinformation außerhalb des bestehenden Straßenbilds; finaler Fassadenabgleich mit der Innenwelt; Podeste, Durchgänge und geplante Treppe mit integriertem Bücherregal.

## Version 0.40 – Auf dem Pflaster von Buchhaim

- Start auf der Straße vor dem Laden. Der Blick geht aus demselben Standort nach links, rechts, oben und unten; dabei ändert sich nur der Ausschnitt, nicht die Zoomstufe.
- Das Ausgangsmotiv liegt in der Mitte eines breiteren Straßenbildes. Neu sichtbar sind Fassaden und Gasse an beiden Seiten, Abendhimmel oben und nasses Kopfsteinpflaster unten. Die Erweiterungen wurden an die Originalperspektive und das vorhandene Licht angepasst. Es gibt keine Rückansicht.
- Goldene Pfeile, Buchmenü, Wischsteuerung und Tür bleiben erhalten. Die gerichtete Außenansicht ist bildbasiert; erst hinter der Tür beginnt die frei begehbare Three.js-Innenwelt.
- Geprüft: Originalmotiv in der Startansicht, zusätzliche Bildfläche in allen Richtungen ohne Zoom, Bildgrenzen auf verschiedenen Displayformaten, assetbasierter Einstieg und Cache v040. Die Abnahme direkt auf dem iPhone steht aus.

## Version 0.41 – Richtungstasten und freie Sicht

- Auf Touch-Geräten ersetzen zwei beschriftete Vier-Richtungsfelder die runden Sticks im Gehmodus. Links laufen, rechts schauen, ohne Wischen. Kurz tippen ergibt einen kleinen Impuls; Halten bewegt weiter, bis man loslässt. Zum Umsehen kann man weiterhin direkt über die Szene ziehen.
- „UI ausblenden“ versteckt die gesamte Bedienoberfläche einschließlich der Richtungstasten. Ein kurzer Tipp auf die Szene oder Escape bringt sie zurück. Ein Wisch bleibt ein Wisch und blendet die Oberfläche nicht ungewollt ein.
- Desktop-Tastatursteuerung, bestehende Kollisionen und die Straßenansicht bleiben unverändert. Technisch geprüft mit elf automatisierten Tests und Syntaxprüfung. Eigene Sichtabnahme auf dem iPhone steht aus.

## Version 0.42 – Zwei Finger zum Zoomen

- Auch im Gehmodus vergrößern zwei auseinandergezogene Finger die Ansicht; zusammenziehen verkleinert sie. Position und Blickrichtung verändern sich beim Zoomen nicht. Nach einem Pinch wird der verbleibende Finger erst nach einer neuen Berührung als Blickgeste verwendet. Bestehende Übersichtsgesten und Richtungstasten bleiben erhalten.
- Die Gestenlogik ist automatisiert geprüft. Das Bediengefühl auf dem iPhone wird getrennt beurteilt.

### Als Nächstes: Lios erster Tagesablauf

- In Arbeit: Lio als animiertes 3D-Modell, mit Begrüßung und Lesen am Tresen sowie einem abendlichen Schlafplatz bei Louie am Kamin.
- Spätere Ideen, noch nicht umgesetzt: selbstständig zwischen den Regalen und zur Schreibstube gehen und auf gefundene Bücher aufmerksam machen.

## Version 0.43 – Lio zieht ein

- Lio ist ein eigenständiges, texturiertes und animiertes GLB-Modell, keine Sprite-Fläche. Mitternachtsblaue Augen, blaue Ohrenspitzen, Stoff und sichtbare Nähte orientieren sich am Federfuchs-Pet. Seine ersten vier Clips regeln ruhiges Sitzen, Winken, Lesen und Einschlafen.
- Unten am Tresen stehen sein dunkelblaues Samtkissen, das aufgeschlagene Buch und eine Messingleselampe. Er winkt beim ersten Annähern, liest nach einer kurzen Ruhepause und blättert um. Antippen am Tresen lässt ihn erneut winken. Sein Kopf folgt dem Besucher in einem kleinen Winkel.
- In der oberen Lesehöhle ist bei Abend- oder Nachtlicht sein zweiter Platz vor dem Kamin. Dort rollt er sich neben Louie ein. Die Szene wählt passende Plätze; Lio hat noch keine Wegfindung zwischen ihnen.
- Kein Zugriff auf einen echten Arbeitsstatus und keine Übertragung privater Daten. Das freie Erkunden, die Schreibstube und Buchentdeckungen bleiben weitere Ideen.

## Version 0.44 – Gleichmäßigere Gesten

- Vor dem Laden wird die Bildposition einmal pro Animationsframe nachgeführt. Die Bühnengröße wird nur bei Größenänderungen gelesen. Kurze ungewollte Fingerbewegungen beim Antippen werden abgefangen. Richtungstasten und Türanimation bleiben erhalten.
- Im Gehmodus setzt der Zwei-Finger-Zoom ein Ziel für den Bildwinkel. Die Kamera nähert sich ihm gleichmäßig im Renderzyklus an, ohne die Figur zu verschieben. Wischen zum Umsehen ist für Touch auf beiden Achsen umgedreht; Maus und Richtungstasten bleiben unverändert.
- 21 technische Tests prüfen unter anderem Übergänge, Richtungen und Bildgrenzen. Die tatsächliche Flüssigkeit auf dem iPhone wird getrennt beurteilt.

## Version 0.45 – Plüschfell und durchgängiges Wischen

- Lios 3D-Modell wurde näher an das originale Federfuchs-Pet gebracht: breite Wangen, kürzere Pfoten, größere blaue Ohrspitzen, matte mitternachtsblaue Stoffaugen und deutliche Nähte. Die elfenbeinfarbene Stoffoberfläche nutzt zwei aus der Vorlage abgeleitete Faserkarten und feine modellierte Fasern. Es bleibt ein echtes 3D-Modell mit eigenen Konturen und eigenem Licht.
- Die vier Animationen und beide Plätze im Haus bleiben erhalten. Blender-Reimport, Three.js-Lader und alle Webtests sind bestanden.
- Draußen darf der Browser den Wischkontakt vom Bild oder der Tür an die Szene übergeben, ohne dass ein Ereignis des ursprünglichen Elements den Zug nach wenigen Pixeln beendet.

## Version 0.46 – Buchhaim bis an den Bildschirmrand

- Die Straße füllt die verfügbare Browserfläche statt eines gerahmten Fensters. Im Hochformat hat dieselbe Fassade einen eigenen, nach oben und unten erweiterten Ausschnitt; die Hochformat-Grafik übernimmt das gewohnte Mittelmotiv und ergänzt Himmel und Pflaster. Wischen und goldene Pfeile bewegen den Ausschnitt in alle vier Richtungen. Die Browserleisten selbst werden nicht erzwungen ausgeblendet.
- Beim Öffnen erscheint ein hochauflösender, an Fassade und Einrichtung angelehnter 941 × 1672 Bildausblick mit blauem Sofa und warmen Regalen. Die Kamerafahrt richtet sich an der Tür und Fensterhöhe aus und wechselt danach in den bereits bestehenden begehbaren 3D-Laden.
- Der Türblick ist ein Bild, kein fertiger Umbau des Innenraums. Der nächste eigene Abschnitt führt vom Eingang bis zum Tresen. Die übrigen Räume bleiben zunächst unverändert.

## Version 0.47 – Garnnähte und blaue Augen

- Die charakteristischen Nähte am Kopf, an Brust, Ohren, Pfoten und Schwanz sind zusätzlich als sichtbare Garnstiche modelliert. Königsblaue Stoffaugen bleiben im warmen, schwachen Testlicht erkennbar. Der Plüsch und alle vier Animationen aus der vorherigen Fassung bleiben erhalten.
- Der Vorher-nachher-Vergleich wurde mit beiden GLB-Dateien unter demselben gedämpften Licht gerendert. Das neue GLB wurde in Blender und mit dem Three.js-Lader geprüft. Die iPhone-Sichtprüfung ist separat.

## Version 0.48 – Vom Eingang zur Theke

- Erster zusammenhängender begehbarer Innenabschnitt im Erdgeschoss: durchgehende abgenutzte Dielen, Balken und Wandvertäfelung, holzgerahmte Regale mit Büchern, Bibliotheksleiter, Messingleuchten und ein mitternachtsblaues Sofa hinter dem rechten Schaufenster. Die vorhandenen warmen Lampen arbeiten mit kühlerem Fensterlicht.
- Türen und Fenster, Lio und sein Tresen, das freigegebene Originalregal sowie die Treppenöffnungen und übrigen Räume bleiben erhalten. Für Sofa und Leiter sind die Hindernisgrenzen separat erfasst. Der gangbare Weg führt vom Eingang vor der Treppenöffnung nach links zur Theke.
- Das Modell ist echte Geometrie, keine Fototapete. 453 geometrische Wegpunkte, Raummaße, GLB-Import und 28 technische Tests wurden geprüft. Die Renderansichten sind ein Modellcheck, keine iPhone-Aufnahmen. Hier beginnt der Innenausbau, nicht ein fertiges Haus oder eine neue Lesehöhle.

## Version 0.49 – Licht und Auflage für Lio

- Abgestufte blaue Iris mit dunklerem Rand und kleinem warmem Glanzpunkt. Feinere, unregelmäßig verteilte Stofffasern, weiterhin sichtbare Nähte und unveränderte Animationen.
- Unter Pfoten und Schwanz liegt ein weicher, an die Kissenwölbung angepasster Kontaktschatten. Die vorhandene Leselampe erhellt den Tresenbereich schwach; der Schatten wird nicht angezeigt, wenn Lio am Kamin ist. Der Kontakt bleibt auch im Mobilmodus ohne dynamische Schattentextur sichtbar.
- GLB, Lichtvergleich und technisch korrekte Auflage geprüft. Darstellung auf dem iPhone separat.

### 0.50 · Buchhaim links und rechts
Das durchgehende Panorama ergänzt die historische Fassade um einen Torbogen mit kleinem Platz (links) und einen beleuchteten Nachbarladen mit Seitengasse (rechts). Die Straßenansicht bleibt randlos, die Fassade der Ausgangspunkt, die Tür interaktiv. Eine längere horizontale Wischbewegung erschließt die jeweilige Seite; Himmel und Pflaster bleiben vertikal erreichbar. Bei einem Ladefehler springt die passende bisherige Straßenansicht ein.

### 0.51 · Ruhiger gehen, wärmer ankommen
- Der Gehmodus zeigt nur noch Menü, Ausblenden, die beiden Richtungstastenfelder und bei Bedarf eine Aktion. Wischen und Pinch bleiben. Beim Wechsel in die Übersicht wird die vorige Werkzeugeinstellung wiederhergestellt.
- Im Verkaufsraum gibt es örtlich begrenztes kühles Fensterlicht und warmes Lampenlicht. Ein kompakter Oberflächenkanal bringt Laufspuren und weiche Kontaktschatten auf die Dielen, ohne zusätzliche Lichtquellen oder Schattenpässe. Das ist der erste Qualitätsschritt, kein fertig gestalteter Innenraum.
- Die Schreibstube hat eine anklickbare Manuskriptmappe mit der vorhandenen Leseprobe. Die bisherige Veronimus-Spielfigur ist klar als nicht mit dem Vero-Chat verbunden gekennzeichnet.
- Die öffentliche Straßenansicht, bestehende Kollisionen und die geheimen Räume bleiben erhalten. iPhone-Sichtprüfung beim Nutzer.
- [Qualitätsmaßstab und Freigabecheck](docs/qualitaetsstandard.md)

### 0.52 · Gehansicht auf dem iPhone
- Nahe Aktionen liegen im Querformat zwischen, im Hochformat über den Richtungstasten. Die Werkzeugleiste lässt sich darüber scrollen.
- Beim Sitzen verschwinden die Richtungstasten und die Türaktion. „Aufstehen“ bleibt sichtbar. Ausblenden, Wischen und Pinch-Zoom bleiben verfügbar.
- Diese Version enthält keine Änderungen an Materialien, Licht, Bewohnern oder Raumgeometrie. Die iPhone-Sichtprüfung bleibt beim Nutzer.

### 0.53 · Oberfläche ausblenden und wiederfinden
- Beim ersten Ausblenden zeigt ein abklingender Hinweis kurz, wie die Steuerung wieder eingeblendet wird. Danach bleibt die Ansicht vollständig frei.
- Tippen in die Szene und Escape holen die Steuerung zurück. Beim Wiederherstellen kehrt der Tastaturfokus zur ursprünglichen Schaltfläche zurück.
- Nur Bedienung geändert; Modelle, Beleuchtung und Materialien unverändert.

### 0.54 · Begehbare Lesehöhle
- Der Zugang liegt in der Schreibstube im Obergeschoss: Das Bücherregal sitzt auf einem beweglichen Scharnier in einer echten Wandöffnung. In der Nähe über „Geheimregal öffnen“ oder **E** öffnen und zu Fuß durchgehen. Der Badezimmerdurchgang wurde geschlossen.
- Eigenes Bücherregal, Rundfenster mit Bleiruten, Steinverkleidung am Kamin, blaues Sofa mit Blick zum Kamin und ein benutzbarer Lesetisch. Die vorhandenen Lauf-, Lese- und Sitzfunktionen bleiben erhalten.
- Direktstart: `interior.html?v=054&raum=lesehoehle`. Die öffentliche 3D-Szene ist ein eigenständiges Modell, sie liest keinen privaten Kaminabend-Spielstand.

### 0.55 · Ein beweglicher Veronimus in der Lesehöhle
- Die öffentliche Veronimus-Spielfigur wechselt sichtbar zwischen Rundfenster und Leseplatz, öffnet ein modelliertes Buch und winkt beim Antippen zurück. In der Einstellung „Bewegung reduzieren“ bleibt sie lesend stehen.
- Die Spielfigur spielt nur lokale Animationen ab. Sie übernimmt keine Antworten, Texte, Handlungen oder gespeicherten Zustände aus dem privaten Kaminabend.


## Native Lesehöhle · Stand 06.12.2026

Die bisherige [Web-Welt](https://astraluxreverie.github.io/federfuchs/index.html?v=063) bleibt ein eigener Stand. Dieser Entwicklungsbranch ergänzt eine offline gedachte 3D-Lesehöhle für Unity 6 / URP.

- [Aktuelles Raumbild (Blender)](docs/stand/reference-layout-correction.jpg) · [Schreibtisch als Einzelmodell](docs/stand/writing-desk-study.jpg) · [Entwurfsbilder](docs/entwurf/)
- [Changelog](CHANGELOG.md) · [Designideen](DESIGN.md) · [Workroute](WORKROUTE.md)
- [Native Quellen und Anleitung](native-lesehoehle/README.md)

**Prüfstatus:** Geometrie, GLB und statische Wege geprüft. Unity-Playmode und ein signierter Build auf einem echten iPhone stehen noch aus. Blender-Renderings sind keine App-Screenshots. Dieser Stand ersetzt die Live-Webseite nicht.

