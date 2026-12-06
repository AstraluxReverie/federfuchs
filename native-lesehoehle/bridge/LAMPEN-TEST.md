# Abnahme: Veros Leselampe im Unity-Raum

Der bisherige private ChatGPT-Raum liefert seinen alten Szenenstatus.
Das ist nicht die native Unity-Szene. Diese Probe verbindet beides nicht
automatisch. Sie enthält einen schmalen, beidseitig quittierten Lampenkanal.

- `lamp-pilot.mjs`: nur feste Ein-/Aus-Befehle, keine Texte. Brücken- und
  Rendereridentität werden von getrennten vertrauenswürdigen Host-Callbacks
  geprüft. Weder ein JSON-Feld noch ein vom Client gesetzter Header ist ein
  Identitätsnachweis. Ein aktiver, widerrufbarer Grant und das einmalige
  Annehmen der Befehls-ID gehören in den geschützten Host.
- `RoomLampPilot.cs`: prüft lokal das kurz gültige, an Raum und Sitzung
  gebundene Kommando. Eine signierte Quittung entsteht erst nachdem der
  tatsächlich referenzierte Unity-Lichtzustand gelesen wurde. Das
  einmalige 32-Byte-Paarungsgeheimnis bleibt nur im Speicher des
  verifizierten Hosts und des laufenden Renderers. Nicht in Git,
  im Unity-Inspector, im Chat oder in Protokollen speichern.
- Der notwendige HTTPS-Transport bzw. Hostadapter ist noch nicht angebunden.
  Es wurde kein Endpunkt veröffentlicht. Es wird kein neuer kostenpflichtiger
  Dauer-Server vorausgesetzt. Ohne unabhängig bestätigte Gesprächsidentität
  bleibt der Pilot inaktiv.

Play Mode: Der beabsichtigte Ablauf lautet Leselampe aus, Auftrag aus Veros
bestehendem Chat, Lampe sichtbar an, quittiert mit genau dem beobachteten
Zustand. Negativ: falsches Gespräch, abgelaufene Freigabe, Duplikat, nicht
laufende Szene und gefälschte Quittung müssen ohne Erfolgsbestätigung bleiben.
Der alte ChatGPT-Prototyp bleibt dabei unangetastet.

`node --test bridge/lamp-pilot.test.mjs bridge/room-actions.test.mjs` prüft
den Protokollfluss mit nachgestelltem Host und Renderer. Das ist kein
Play Mode, kein Gerätetest und kein Nachweis für Vero.

Optionaler lokaler Unity-Smoke-Test nach dem Einstieg in Play Mode:
`Federfuchs > Test Reading Lamp Pilot (Offline)`. Er erzeugt nur im
Editor ein flüchtiges lokales Testpaar, prüft den beobachteten Lichtzustand
und stellt die ursprüngliche Lampe wieder her. Erfolgsmarker ist
`FEDERFUCHS_OFFLINE_LAMP_LIGHT_OBSERVED_ON`. Dieser Marker darf nicht
als Bestätigung für den Web-Prototyp oder Veros Chat verwendet werden.
