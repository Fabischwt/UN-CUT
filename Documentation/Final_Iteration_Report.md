# UN//CUT – Abschlussbericht zur Iteration

> Dieser Bericht beschreibt die ursprüngliche Iteration. Der spätere Stand ist im Abschnitt „Visual Overhaul“ am Ende dokumentiert.

## Umgesetzt

- Scene2 wurde im geöffneten Unity-Editor bearbeitet und gespeichert. Das Labor enthält zusätzliche Tastaturtasten, Akten, eine Schreibtischlampe, Probenröhrchen sowie Nadeln und Fäden an der Wand. Die vorhandenen Materialien und Stationen bleiben erhalten.
- Unter `Labor HUD` liegt eine im Edit-Modus deaktivierte Smartphone-Vorlage mit Rahmen, Sperrbildschirm, Homescreen, vier Apps und sieben Buttons. `UncutLab` referenziert sie; beim Öffnen wird eine aktive Instanz im Stationsfenster angezeigt.
- Nachrichten und Anrufliste können geprüft werden; Galerie und Fallakte zeigen den vorhandenen Videovorschaubild- bzw. Ermittlungszustand. Die Seiten blenden beim Wechsel ein. Der Sperrbildschirm zeigt die feste Fallzeit 17:51 und das aktuelle Rechnerdatum.
- Neu ist ein Kommunikationsweg ohne Videospur: Nach dem ersten Anruf Nachricht und Anrufliste prüfen, das Protokoll an der Wand sichern, im Labor vergleichen, Mayas Rückruf annehmen und Protokoll mit Rückruf verbinden. Der Abschluss nennt nur die tatsächlich verwendeten Quellen.
- Der bisherige Videoweg bleibt möglich: Videomoment sichern, Nachricht lesen, Protokoll sichern, Video und Protokoll verbinden, Dokumente vergleichen, Rückruf annehmen und Zeitlinie mit Rückruf verbinden. Nachricht vor Videomoment ist ebenfalls möglich.
- Benachrichtigungen werden während geöffneter Stationsfenster ausgeblendet, um die Bedienelemente nicht teilweise zu überdecken. Das Auftrags- und Statusfeld bleibt sichtbar.

## Gegenüber Iteration 04

Das Smartphone war zuvor eine einzelne Nachrichtenansicht; es besitzt jetzt eine gespeicherte Hierarchie und mehrere bedienbare Seiten. Die Beweiswand erlaubt neben dem bisherigen Videoweg eine alternative Kombination. Das Labor hat zusätzliche Details, bleibt aber eine einfache, stilisierte Umgebung.

## Prüfungen

- Unity kompilierte die Skripte. Nach den abschließenden Prüfungen meldete die Unity-Konsole keine Fehler.
- Beide oben beschriebenen Wege wurden im Play-Modus über Unity-Button-Events und Karten-Pointer-Events bis zur belegten Veröffentlichung durchlaufen. Der abweichende Text des Kommunikationsabschlusses wurde geprüft.
- Die Reihenfolge Nachricht vor Video und das Freischalten der Zeitlinie wurden geprüft. Ein programmatisches Drag-and-Drop wurde nach einem zunächst fehlgeschlagenen Versuch direkt im selben Frame erfolgreich über das EventSystem ausgelöst.
- Nachrichten, Anrufe, Galerie und Fallakte wurden geöffnet; das Galerie-Vorschaubild war vorhanden. Ein Neustart des Falls wurde ausgeführt.
- Außerhalb des Play-Modus waren die referenzierte, deaktivierte Smartphone-Vorlage mit sieben Buttons und die Gruppe mit 52 Labordetails vorhanden; Scene2 war gespeichert und nicht ungesichert verändert.
- Die Screenshots stammen aus der Unity-Game-View mit 1920 × 1080. Die Bedienung wurde programmatisch ausgelöst, nicht als vollständiger manueller Maus-, Tastatur- oder Touchtest.

## Verbleibende Einschränkungen

Das Ergebnis ist keine vollständig produzierte oder präsentationsreife Definitive Edition. Das Labor verwendet weiterhin einfache Geometrie und vorhandene Materialien; realistische Schatten, hochwertige Texturen und neue eigenständig produzierte Modelle fehlen. Das Board hat weiterhin textbasierte Karten und statische Verbindungslinien, aber keine vergrößerbaren Fotos oder frei formulierbaren Hypothesen.

Das Smartphone bietet keine vollständigen Chatverläufe, frei wählbare Antworten oder echten Anruf auf dem Gerät. Die Galerie zeigt ein vorhandenes Vorschaubild statt einer Sammlung gesicherter Bilder. Benachrichtigungen und Töne nutzen die bestehende Falllogik; eine neue verzögerte Nachricht mit eigener Vibration wurde nicht implementiert. Die Wege unterscheiden sich in ihren freizuschaltenden Quellen und Verbindungen, teilen sich aber Protokollvergleich und Rückruf. Weitere Auflösungen, Audioqualität und das klassische Archiv wurden nicht umfassend geprüft. Fallzustände werden nicht dauerhaft gespeichert.

Nach einer Skript-Neukompilierung während des Play-Modus musste der Play-Modus neu gestartet werden, damit die zur Laufzeit erzeugten UI-Listener wieder verbunden waren.

## Screenshots

- [Labor](Screenshots/Final_Iteration/01_Labor.png)
- [Smartphone-Sperrbildschirm](Screenshots/Final_Iteration/02_Smartphone_Sperre.png)
- [Smartphone-Homescreen](Screenshots/Final_Iteration/03_Smartphone_Homescreen.png)
- [Ermittlungsboard](Screenshots/Final_Iteration/04_Ermittlungsboard.png)
- [Fallabschluss](Screenshots/Final_Iteration/05_Fallabschluss.png)
- [Videoanalyse](Screenshots/Final_Iteration/06_Videoanalyse.png)
- [Nachrichten-App](Screenshots/Final_Iteration/07_Nachrichten.png)
- [Benachrichtigung](Screenshots/Final_Iteration/08_Benachrichtigung.png) – die Aufnahme wurde während der Benachrichtigungsanimation angefordert; ein Einzelbild belegt den genauen Animationszeitpunkt nicht.

Vor den Änderungen wurde eine Kopie der Szene, Skripte, Editor-Skripte und Labormaterialien im Sitzungsspeicher unter `files/uncut-before-final` angelegt.

## Visual Overhaul

Scene2 enthält nun importierte, texturierte CC0-Modelle von Poly Haven, darunter Schreibtisch, Laptop, Lampe, Mikroskop, Ordner und Klemmbretter. Wand und Boden wurden texturiert, das Licht farblich angepasst und fünf eigene Stationsicons ins HUD eingebunden. Quellen und Lizenz stehen in [CREDITS.txt](../Assets/Art/PolyHaven/CREDITS.txt). Die Unity-Asset-Generierung bot keine Modelle an.

Der Vergleich der tatsächlichen Game-View zeigt gegenüber [vorher](Screenshots/Visual_Overhaul/01_Vorher.png) in der [Nachher-Aufnahme](Screenshots/Visual_Overhaul/02_Nachher.png) detailliertere Möbel und Oberflächen sowie Icons statt reiner Textbuttons. Die Szene wirkt jedoch weiterhin teilweise wie ein Blockout: Telefon und Smartphone im Raum, Teile der Beweiswand und einige Raumobjekte bleiben einfach; Licht, Schatten, räumliche Tiefe und Stationsfenster erreichen noch nicht den angestrebten professionellen Noir-Look. Der gewünschte vollständige Qualitätssprung ist daher nicht erreicht.

Nach den Änderungen wurden beide Ermittlungswege im Play-Modus mittels Button- und Pointer-Events bis zum belegten Abschluss geprüft; ein vollständiger manueller Eingabetest wurde nicht durchgeführt. Raycasts trafen die fünf Stationen. Die Unity-Konsole meldete keine Fehler. Außerhalb des Play-Modus waren die zwölf Modellinstanzen und fünf Stationscollider in der gespeicherten Scene2 vorhanden.
