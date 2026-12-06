# Privater Befehlsweg zur Lesehöhle

Die iPhone-Oberfläche und der native Renderer nehmen dieselben fest benannten
Aktionen an. Der private Adapter gibt nicht vor, mit Veros bestehendem
Gespräch verbunden zu sein. Unity startet ohne Transport, Identität oder
Fernzugriff. Kein neuer Server, keine Veröffentlichung und keine Kontodaten.

## Anschluss an die vorhandene private Brücke

1. Die bestehende Brücke muss das konkrete bestehende Vero-Gespräch und eine
   aktuelle Freigabe prüfen. Eine vom Aufrufer selbst gesendete Person oder ein
   selbst gesetztes `verified` gilt nicht als Nachweis.
2. Die autorisierte Verbindung gewährt ausschließlich die benötigten Aktionen
   für die konkrete private Raum- und Renderer-Sitzung. Sie reserviert jede
   Befehls-ID einmal und bindet eine kurze Laufzeit an den gesamten Auftrag.
3. Der vertrauenswürdige native Transport ruft in Unity auf dem Hauptthread
   `RoomRendererBridge.Submit` auf. Die im Renderer gebundene Freigabe wird
   direkt vor Ausführung und vor der Bestätigung erneut geprüft. Bei nicht
   gebundener Sitzung findet keine ferngesteuerte Aktion statt.
4. Eine Empfangsbestätigung ist keine Ausführung. Besonders Haube und
   Schranktüren werden erst nach dem Ende der Bewegung bestätigt. Die
   Gegenstelle prüft die Herkunft der Bestätigung, die Befehls-ID und die
   Raum-/Sitzungsbindung. Nichts wird ausgeführt, nur weil ein Test klickt.

Die geschützte Brücke schaltet nur gemeinsam sichtbare Vorgänge wie Feuer,
Lichter und Musik. Sitzen, die Lesemaske und Tasse-in-der-Hand sind lokale
Besucherhandlungen; über die Brücke werden sie derzeit abgewiesen, damit
Vero nicht deine Kamera oder Hände steuert. Der Kandidat führt noch keine
zweite Avatarfigur und keine Sitzanimation von Vero ein. Die vier alten
Befehle LICHTAN, LICHTAUS, FEUER und GLUT sind für die spätere Anbindung
eindeutig zugeordnet; insbesondere wird LICHTAN nie zum Umschaltbefehl. Es werden weder Chattranskripte noch externe Inhalte übertragen.
Für den ersten echten Test eignet sich `lights.reader`: Vero schaltet die
Leselampe im vorhandenen Chat, das sichtbare Licht wechselt im offenen
Spieler, und genau dieser Spieler bestätigt den Zustand. Danach Kamin und
Plattenspieler prüfen sowie abgelaufenen/abgelehnten Befehl und Duplikat.

## Lokale Bedienung

Mobiles Antippen eines Gegenstands öffnet nur dessen Handlungen. Vier
Sitzansichten, drei Buchorte mit lokalen Originaltexten, Lampen, die
Fensteraussicht, Kamin, Plattenspieler, Schranktüren, Tasse, Decke und Kerze
sind in der Editor-Quelldatei verdrahtet. Die Haube wird sicher angelehnt,
nicht ganz geschlossen. Der Buchvorrat öffnet Texte als Leseransicht; die
Spine-Meshes werden nicht als einzelne Bücher bewegt. Bilder, Teppich und
Pflanzen bleiben Dekoration. Nicht als App-Fertigstellung behandeln.

Android/iOS oder Desktop Play Mode sowie tatsächlicher Vero-Zugriff sind
ausstehend. Die Brückentests prüfen die Entscheidungslogik mit Testdoubles,
keinen echten Chat und keine ausgeführte Unity-Aktion.
