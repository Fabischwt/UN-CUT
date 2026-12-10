# UN//CUT – Entwicklungsdokumentation

## Grundlage und Grenzen

Diese Dokumentation verwendet vorhandene Berichte und unveränderte Kopien tatsächlicher Unity-Spielmodus-Aufnahmen. Vier bildlich belegte Entwicklungsstände sind dokumentiert, jeweils mit zwei lesbaren PNGs in 1920 × 1080. Die Bilder wurden nicht aus alten Versionen rekonstruiert. Die Originaldateien bleiben erhalten.

Das Projektverzeichnis ist kein Git-Repository. Eigenständig eindeutig zuordenbare Projektstände oder Bildpaare für Iteration 01, 02 und eine als Iteration 05 bezeichnete Version wurden bei der bisherigen Bestandsaufnahme nicht belegt. Der spätere Stand „Final Iteration“ wird daher nicht als Iteration 05 ausgegeben. Unity Version Control konnte nicht anhand überprüfbarer Changesets ausgewertet werden. Fehlende Stände sind nicht gleichbedeutend mit dem Nachweis, dass sie nie existiert haben.

Die folgenden Ziele beschreiben den belegten Entwicklungsschritt, nicht den Nachweis, dass sämtliche ursprünglich gewünschten Eigenschaften erreicht wurden. Die früheren Berichte enthalten detailliertere Angaben und Einschränkungen.

## Iteration 03 – Kriminallabor

- **Ziel:** Die bisherige Videoanalyse in einen begehbaren Ermittlungsraum einbetten.
- **Tatsächlich umgesetzt:** Scene2 mit Telefon, Computer, Smartphone, Beweiswand und Laborstation; Hinweise zum nächsten Schritt, Übergänge und synthetische Töne. Die klassischen Fälle blieben über ein Archiv erreichbar.
- **Visuell:** Stilisiertes Labor aus einfachen 3D-Objekten. Gegenüber dem im Bericht beschriebenen Vorgänger startet das Spiel im Raum statt unmittelbar in der Videoanalyse.
- **Grenzen:** Weitgehend linear, kein dauerhaft gespeicherter Fallzustand und keine automatische KI-Videoanalyse. Umfangreichere frühere Funktionen bleiben im klassischen Archiv.
- **Aufnahmen:** [Gesamtansicht](Iteration_03/01_Overview.png) und [Videoanalyse](Iteration_03/02_Gameplay.png), kopiert aus `Documentation/Screenshots/Iteration_03/01_Labor.png` bzw. `02_Computer.png`. Quelle: [Iterationsbericht](../Iteration_03.md). Ein separater ausführbarer Projektstand wurde für diese Dokumentation nicht wiederhergestellt.

## Iteration 04 – Cinematic UI und Beweiswand

- **Ziel:** Einheitlichere Präsentation und nachvollziehbare Ermittlungen an der Wand.
- **Tatsächlich umgesetzt:** Kamerafahrten, animierte Stationsfenster und Aufträge; verschiebbare Karten, Verbindungen und zwei aufeinander aufbauende Erkenntnisse vor der Abschlusswahl. Der Bericht dokumentiert einen vollständigen Videoweg und einen Neustart.
- **Visuell / Unterschied:** Dunklere gemeinsame Farbpalette und zusätzliche Raumakzente; statt der einfachen Übersicht aus Iteration 03 werden Karten verknüpft.
- **Grenzen:** Textbasierte Karten und statische Verbindungslinien; keine dauerhafte Speicherung. Die dokumentierten Interaktionen wurden programmatisch über Unity-EventSystem-Ereignisse ausgelöst, nicht vollständig manuell getestet.
- **Aufnahmen:** [Gesamtansicht](Iteration_04/01_Overview.png) und [Ermittlungsboard](Iteration_04/02_Gameplay.png), kopiert aus `Documentation/Screenshots/Iteration_04/01_Labor_HUD.png` bzw. `05_Ermittlungsboard.png`. Quelle: [Iterationsbericht](../Iteration_04_Report.md). Kein separater Projektstand wurde hierfür wiederhergestellt.

## Final Iteration – Smartphone und alternativer Weg

- **Ziel:** Die vorhandenen Stationen und alternativen Ermittlungswege verbinden.
- **Tatsächlich umgesetzt:** Gespeicherte Smartphone-Vorlage mit Sperrbildschirm, Homescreen und Apps; zusätzlicher Kommunikationsweg ohne Videospur. Der vorhandene Videoweg blieb laut Bericht erhalten.
- **Visuell / Unterschied:** Zusätzliche Labordetails und eine mehrseitige Smartphone-Oberfläche gegenüber Iteration 04; die Umgebung blieb damals einfach.
- **Grenzen:** Der ursprüngliche Bericht nennt unter anderem textbasierte Boardkarten, begrenzte Smartphone-Funktionen und fehlende dauerhafte Spielstände. Beide Wege wurden damals programmatisch getestet, nicht vollständig per Maus oder Touch.
- **Aufnahmen:** [Gesamtansicht](Final_Iteration/01_Overview.png) und [Smartphone-Homescreen](Final_Iteration/02_Gameplay.png), kopiert aus `Documentation/Screenshots/Final_Iteration/01_Labor.png` bzw. `03_Smartphone_Homescreen.png`. Quelle: [Abschlussbericht](../Final_Iteration_Report.md); die Bilder zeigen den ursprünglichen Stand vor dem dort später beschriebenen Visual Overhaul.

## Final Polish – letzter Qualitätsdurchlauf

- **Ziel:** Vorhandene Szene und Oberfläche visuell aufwerten, ohne den Fall grundlegend zu ersetzen.
- **Tatsächlich umgesetzt:** Importierte Modelle und Texturen, angepasste Beleuchtung, Stationsicons und überarbeitete Smartphone-Ansichten. Quellen und Lizenzen der neueren Assets stehen in `Assets/Art/FinalPolish/CREDITS.txt`. Die Unity-Assetgenerierung lieferte keine Modelle; stattdessen wurden verfügbare Assets importiert.
- **Visuell / Unterschied:** Detailliertere Möbel und Oberflächen, Noir-Farbgebung und ausgebauter Nachrichtenverlauf gegenüber dem ursprünglichen Final-Iteration-Stand. Ein professioneller Gesamteindruck ist eine subjektive Bewertung und nicht durch einen Test belegt.
- **Grenzen / Prüfung:** Vor den letzten kleinen Änderungen an Stationshinweisen und Board-Anleitung wurde der Kommunikationsweg mittels Unity-Raycasts und Pointer-Events bis zum belegten Abschluss durchlaufen. Ein erneuter vollständiger Durchlauf beider Wege auf dem letzten Code-Stand und ein vollständiger manueller Eingabetest sind nicht belegt. Der frühere Visual-Overhaul-Bericht dokumentiert beide Wege auf dessen damaligem Stand.
- **Aufnahmen:** [Gesamtansicht](Final_Polish/01_Overview.png) und [Nachrichten](Final_Polish/02_Gameplay.png), kopiert aus `Documentation/Screenshots/Final_Polish/01_Labor.png` bzw. `04_Nachrichten.png`. Es sind vorhandene echte Game-View-Aufnahmen; sie belegen nicht notwendigerweise jede spätere Änderung.

## Abschlussprüfung des aktuellen Projekts

Im geöffneten Unity-Editor war `Assets/Scene2.unity` aktiv, nicht ungespeichert verändert und im Play-Modus mit vorhandenem `UncutLab`. Der Editor meldete keine laufende Kompilierung und die abgefragte Konsole keine Fehler. Nach Beenden des Play-Modus blieb Scene2 nicht geändert und `UncutLab` war auch außerhalb des Play-Modus vorhanden.

Diese Zustands- und Konsolenprüfung ersetzt keinen vollständigen aktuellen Spieltest und bestätigt nicht sämtliche Komponentenreferenzen oder jede Interaktion. Insbesondere sind Navigation, Video- und Kommunikationsweg, Abschluss sowie die letzten UI-Änderungen auf dem endgültigen Stand erneut zu prüfen. Aus den vorhandenen Berichten lassen sich frühere Testergebnisse nicht als aktuelle Regressionstests ausgeben.
