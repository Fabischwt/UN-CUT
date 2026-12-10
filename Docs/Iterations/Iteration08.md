# Iteration 08 – Ermitteln im Büro

## Weg durch den Fall

Die Fallauswahl und die Erzählsequenzen führen wie zuvor in Scene1. Im Raum steuern `WASD` und Maus die Erkundung. Die Kamera sitzt auf 1,65 m Höhe. `CharacterController`, Möbel-Collider und Raumgrenzen halten die Spielfigur innerhalb des Büros. Erkundung löst keine Zeitbuchung und keine Rechercheaktion aus. Bei aktivierter Echtzeituhr gelten weiterhin deren eigene Regeln.

Richte den Blick auf eine Station in Reichweite. Der kleine Zielpunkt ändert bei einem Treffer Farbe und Größe. Der eingeblendete Texthinweis zeigt die Aktion über `E` und erklärt eine fehlende Freigabe. Beim Stationswechsel blendet er sich aus. Die Kamera fährt kurz zum Arbeitsplatz. `Esc` schließt den Stationsfokus und stellt die vorherige Blickposition wieder her, sofern die Frist nicht zur Berichtsstation verpflichtet. Während Fokus, Dialog oder Erzählsequenz sperrt der Spielzustand freie Bewegung. Im freien Raum gibt `Esc` den Mauszeiger für HUD und Einstellungen frei. Ein Klick in die freie Raumansicht aktiviert die Maussteuerung wieder. Mit `H` öffnest du die Hilfe und mit `N` das Verbreitungsnetz. Die kompakte Aufgabenanzeige zeigt das nächste Ziel und lässt sich erweitern. Der angezeigte Schritt dient zur Orientierung. Den Arbeitsplatz öffnest du durch Interaktion am Objekt.

| Arbeitsplatz | Aufgabe | Spielaufnahme |
|---|---|---|
| Videomonitor | Clip sichten, Bildstelle markieren und Beleg sichern | [05-monitor.png](Iteration0708Screens/05-monitor.png) |
| Laptop | Quellen wählen und Recherchen durchführen | [06-laptop.png](Iteration0708Screens/06-laptop.png) |
| Smartphone | Nachrichten und Kims Hinweise lesen | [07-phone.png](Iteration0708Screens/07-phone.png) |
| Ermittlungswand | Gefundene Belege prüfen und Verbindungen aufbauen | [Brettübersicht](Iteration0708Screens/08-board.png) · [Gesicherte Verbindungen](Iteration0708Screens/09-board-connections.png) |
| Chronik am Rechercheplatz | Ereignisse einordnen und die Reihenfolge prüfen | [Chronik](Iteration0708Screens/11-timeline.png) |
| Schreibmaschine | Aussagen den Belegen zuordnen und über die Veröffentlichung entscheiden | [Bericht](Iteration0708Screens/10-report.png) · [Ausgang](Iteration0708Screens/12-ending.png) |

Video, Laptop, Smartphone, Chronik und Bericht verwenden zum Lesen und Bedienen ihre jeweiligen Ansichten. Der Zugang und die Kamera verankern sie an den Arbeitsplätzen. Die Laptop-Recherche kennzeichnet offene, bereits geprüfte und gesperrte Quellen. Der Bericht weist auf ausgewählte Aussagen ohne Beleg hin, bevor du veröffentlichst. Das HUD aktualisiert den Aufgabenstand, sobald du Aussagen änderst, Belege zuordnest oder die geprüfte Chronik umstellst. Das Smartphone öffnet sich am rechten Rand. Der Handy-Knopf im HUD zeigt ungelesene Nachrichten an und öffnet direkt den Chat. Popups warten beim Stationsfokus bis zur Rückkehr in den freien Raum, damit sie am Arbeitsplatz keine Bedienelemente verdecken.

## Beweise an der Wand

Die Wand zeigt die gefundenen Belege in einem geordneten Raster. Auf der Karte zum viralen Clip sitzt das Standbild des Falls. Stecknadeln markieren die Anker der Fäden. Wiederholte UI-Aktualisierungen fügen keine doppelten Karten hinzu. Ein Fallwechsel baut die Wand aus den Belegen des neuen Falls auf.

Wähle im Brettfokus eine Karte direkt mit der Maus. Der Collider für die gesamte Brettstation liegt in Scene1 hinter den Kartencollidern. So trifft der Strahl die Karte, während außerhalb des Brettfokus die Fläche weiterhin als Station erreichbar bleibt. Die schwächere Abdunklung lässt Karten und rote Fäden hervortreten. Die Karte wird hervorgehoben und rechts erscheint die Belegbeschreibung. Die zweite Karte setzt die Hypothese zur Prüfung. Unterstützte Verbindungen erscheinen als rote Fäden und in der Liste der gesicherten Zusammenhänge. Eine nicht gestützte Hypothese meldet die vorhandene Rückmeldung mit den geltenden Zeitkosten. Die Kartenansicht meldet lediglich ihre Beleg-ID an den Coordinator. `UncutEvidenceRules` bewertet die Verbindung, der Sitzungszustand hält das Ergebnis.

## Nachweise und Grenzen

Die Edit-Mode-Suite bestand mit **51 von 51 Tests**. Die Play-Mode-Suite bestand mit **3 von 3 Tests** in 38,02 Sekunden. Sie prüft Erkundung mit Tastatur und Maus, den sichtbaren Interaktionshinweis vor und nach dem Stationszugang über `E`, gesperrte und freigegebene Arbeitsplätze, Kamerarückkehr, Budgeterhalt, Kartenauswahl durch echte Mausklicks, Ausschluss unentdeckter Belege, keine doppelten Karten beim Aktualisieren und den Neuaufbau des Bretts beim Fallwechsel. Ein Eingabetest prüft außerdem, dass ein Klick auf die reine Budgetanzeige keine Station öffnet und den zuvor freigegebenen Mauszeiger nicht einfängt. Ein Klick in die freie Raumansicht aktiviert die Maussteuerung wieder. Eine physische Station bleibt in Reichweite über `E` erreichbar. Die Brettprüfung verwendet das virale Video und Mayas Nachricht aus dem Sekretariat als fachlich gültiges Paar.

Die Unity Pipeline führte im laufenden Fall 01 den Weg über Videomarkierung, Recherche, geprüfte Verbindungen, Timeline, Bericht und Veröffentlichung aus. Der belegte Bericht erreichte `evidence`. Die zweite Prüfung veröffentlichte vorerst nichts und erreichte `delay`. Diese gezielten Aufrufe nutzten die produktiven Aktionen, gaben Bedienungsschritte wie das Ziehen des Videorahmens jedoch vor. Ein kompletter manueller Durchlauf aller Fälle wurde hierbei nicht erbracht.

Die Game-View-Aufnahmen zeigen die Präsentation im laufenden Spiel. Der Bericht ist mit 1920 × 1080 aufgenommen. Die übrigen elf Ansichten haben 1280 × 720 Pixel. Die erste Sichtprüfung deckte zu große Kartenschrift auf. Das Raster wurde daraufhin auf vier Spalten vergrößert und die Schrift verkleinert. Die verlinkten Aufnahmen zeigen das korrigierte Brett vor und nach dem Aufbau von Verbindungen. Die Verbindungsaufnahme zeigt sechs entdeckte Karten und drei bestätigte Fäden.

Ein gesondertes Spielvideo liegt bislang nicht vor. Die reproduzierbaren Pipeline-Aufrufe und die Spielaufnahmen dokumentieren die tatsächlich geprüften Zustände. Die Messbedingungen und Bildrate sind im [Raumprotokoll](Iteration07.md) dokumentiert.




