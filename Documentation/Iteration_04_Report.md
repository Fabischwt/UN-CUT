# UN//CUT – Iteration 04

## Änderungen

Scene2 behält den bestehenden Fall und die Stationen. Das Labor hat zusätzliche Archiv- und Lichtakzente; HUD und Stationen verwenden eine dunklere, gemeinsame Farbpalette mit stationsspezifischen Akzenten. Kamera und Bildwinkel fahren beim Öffnen näher an die Station und beim Schließen zurück. Stationsfenster blenden sich mit einer kurzen Verschiebung ein; Auftragsmeldungen erscheinen animiert. Die vorhandenen synthetischen Töne und der Tonschalter bleiben erhalten.

Gegenüber Iteration 03 ist die Beweiswand nicht mehr nur eine Übersicht mit sofortiger Antwortwahl: Sie besitzt verschiebbare Karten, Verbindungslinien und zwei aufeinander aufbauende Erkenntnisse. Die Entscheidung zwischen den bestehenden Abschlüssen erscheint erst nach der Deduktion. Ein Neustart setzt auch die Beweiswand und den geladenen Videoframe zurück.

## Ablauf und Bedienung

1. Anruf annehmen, Video starten, auf 00:02 springen und den Moment sichern.
2. Mayas Nachricht bestätigen und das Protokoll an der Beweiswand aufnehmen.
3. Video und Protokoll durch Ziehen einer Karte auf die andere oder durch zwei aufeinanderfolgende Klicks verbinden. Dadurch entsteht die Zeitlinie.
4. Im Labor die Dokumente vergleichen und den Rückruf annehmen.
5. Zeitlinie und Mayas Rückruf verbinden. Erst danach kann eine Veröffentlichung gewählt werden.

Eine falsche Kombination wird zurückgewiesen. Karten können auch frei verschoben werden; ihre Positionen und Verbindungen bleiben beim Wechsel zwischen Stationen innerhalb des laufenden Spiels erhalten. Mayas Rückruf ist eine Aussage über den Anlass, kein Nachweis des Umschlaginhalts.

## Tatsächlich geprüft

- Unity-Kompilierung und vollständige Fallsequenz im Spielmodus, einschließlich Videovorbereitung, Sprung zu 00:02, Spur, Nachricht, Laborvergleich, Rückruf, beiden Verbindungen, belegtem Abschluss und Neustart.
- Kartenklicks und Drag-and-Drop über Unity-EventSystem-Ereignisse; falsche Kombination, gesperrter Abschluss, Verschieben und Wiederöffnen des Boards.
- Nach Neustart ist das Video gestoppt; ein Sprung vor dem Anruf wird abgewiesen. Kamera-Zoom von 48 auf 39 Grad wurde geprüft.
- Unity meldete nach dem abschließenden Durchlauf keine Konsolenfehler. Alle sieben Aufnahmen sind lesbare PNG-Dateien mit 1920 × 1080 Pixeln.

Die Interaktionen wurden programmatisch im laufenden Editor ausgelöst, nicht als manueller Maus-, Tastatur- oder Touchtest.

## Grenzen

- Das Ergebnis ist weiterhin ein stilisierter Prototyp, kein vollständig produziertes Indie-Spiel: Modelle, Typografie und Oberflächen sind einfach. Die Karten sind textbasiert; es gibt keine zusätzlichen Fotos, Texturen oder eigens produzierten Assets.
- Die Verbindungslinien sind statisch, und es gibt keine neuen Glow- oder Postprocessing-Effekte. Das Schließen der Stationsoberfläche erfolgt unmittelbar; die Kamera fährt anschließend zurück.
- Der Fallfortschritt wird nicht dauerhaft gespeichert. Andere Auflösungen und Seitenverhältnisse, Bedienung per Tastatur/Touch, Audioqualität und das klassische Archiv wurden nicht umfassend getestet.
- Die Aufnahmen zeigen echte Zustände des Spielmodus. Ein eindeutig mitten in der Animation aufgenommenes Übergangsbild ließ sich nicht zuverlässig erzeugen; die Telefonaufnahme zeigt die geöffnete Station, nicht den zeitlichen Ablauf der Kamerafahrt.

## Screenshots

- [Labor und HUD](Screenshots/Iteration_04/01_Labor_HUD.png)
- [Telefonstation](Screenshots/Iteration_04/02_Telefon_Uebergang.png)
- [Videoanalyse](Screenshots/Iteration_04/03_Videoanalyse.png)
- [Smartphone und Nachricht](Screenshots/Iteration_04/04_Smartphone.png)
- [Ermittlungsboard mit Verbindungen](Screenshots/Iteration_04/05_Ermittlungsboard.png)
- [Laborstation](Screenshots/Iteration_04/06_Laborstation.png)
- [Telefon nach Kamerafahrt](Screenshots/Iteration_04/07_Kamerafahrt.png)
