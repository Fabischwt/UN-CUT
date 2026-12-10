# UN//CUT – Projektstand am Ende von Iteration 0

**Stichtag 10.12.2026 · Unity 6000.3.25f1 (e1dba0a9aba4) · UVCS-Basis cs:27, Branch `/main/feature_model architecture`, mit lokalen Änderungen.**

UN//CUT ist ein fortgeschrittener spielbarer Prototyp eines Recherche-Spiels. In der Rolle einer Schulredaktion prüft der Spieler einen viralen Beitrag und entscheidet unter Zeitdruck, welche Aussagen sich veröffentlichen lassen. In Fall 01 wurde der Weg von der Fallauswahl über eine selbst gesicherte Videospur bis zur freigeschalteten Recherche im Editor nachvollzogen. Ein vollständiger Durchlauf bis zur Bewertung ist für diesen Stand offen. Der deutlichste beobachtete Fehler betrifft das Smartphone-Layout, das Teile der übrigen Spieloberfläche überdeckt.

## Projekt und Auslieferung

| Bereich | Befund und Beleg |
|---|---|
| Startszene | Nur `Assets/Scenes/Scene1.unity` ist in `ProjectSettings/EditorBuildSettings.asset` aktiviert. Dort liegen `UNCUT` mit UIDocument und Spielsteuerung, `OllamaManager`, `InteractionSystem`, Umgebung, Kamera und EventSystem. |
| Weitere Szenen | `Assets/Scene2.unity` verwendet die ältere uGUI-/Lab-Implementierung. `Assets/Scenes/Scene3.unity` referenziert die neuere Spielklasse, ist aber keine Build-Szene. `Assets/Settings/Scenes/URP2DSceneTemplate.unity` ist eine Vorlage. Laufzeitstatus dieser drei Szenen offen. |
| Rendering und Eingabe | URP 17.3.0 über die Quality-Stufen, im Grafik-Standardfeld steht keine Pipeline. `Assets/Settings/UniversalRP.asset` enthält zwei Renderer. Die Hauptkamera von Scene1 wählt Index 1. Input System 1.20.0, Maus für Stationen und UI, Tastatur u. a. für Start, Hilfe, Zurück und Video. |
| UI | UI Toolkit, elf UXML-Dateien, `USS_Uncut.uss`, Referenzlayout 1440 × 810. Ein erheblicher Teil der Oberfläche entsteht in C#. Die älteren Szenen und Skripte enthalten zusätzlich uGUI. |
| Abhängigkeiten | 56 Einträge im Manifest einschließlich Unity-Modulen, 71 Einträge im Lockfile. Unter anderem glTFast 6.21.0 für GLB, Test Framework 1.6.0, Collab Proxy 2.13.6, AI Assistant 2.22.0-pre.1 sowie Coplay Unity MCP aus Git mit aufgelöstem Hash im Lockfile. Die Laufzeit-KI verwendet einen separaten lokalen Ollama-Dienst. |
| Medienbestand | Unter `Assets` liegen 17 FBX, neun GLB, 17 Prefabs, 63 Materialien, 52 PNG, 40 JPG, 28 EXR und 24 MP4. Das sind Dateibestände einschließlich Altbestand. Der aktive Videopfad verwendet 16 MP4 in `Assets/StreamingAssets/UNCUT`. Weitere acht liegen unter Resources. Keine eigenständigen Audiodateien in der erfassten Assetliste. |
| Versionsverwaltung | Plastic SCM / Unity Version Control ist aktiv. Die Abfrage ergab 28 Changesets (0–27) auf drei Branches. Vor den Auditdateien meldete `cm status --all --machinereadable` 31 MV, 21 CH+MV, 8 CO+MV, 40 AD, 2 CO und 8 CH. Darunter sind Prefab- und Meta-Umbenennungen. Ein Checkout von cs:27 allein bildet den untersuchten Workspace daher nicht ab. |
| Reproduzierbarkeit | In cs:27 sind u. a. Scene1 samt Meta, das Sloyd-Monitor-GLB samt Meta, `Docs/Architecture.md`, `Docs/GameplayTesting.md` und das Paket-Lockfile nachgewiesen. `ignore.conf` deckt u. a. Library, Temp, Logs und IDE-Erzeugnisse ab. Ein Neuaufbau aus dem Repository allein und eine Player-Auslieferung wurden nicht verifiziert. |

## Spielverlauf und Reichweite der Nachweise

Die Fallauswahl enthält **800 Euro**, **Ekel-Alarm**, **Schulhof-Foto** und **Fuchs im Flur**. Der Spieler sammelt Belege, kann Quellen miteinander verbinden und wägt Genauigkeit, Fairness und Tempo gegeneinander ab. Der Quellcode verbindet die Stationen zu einem gemeinsamen Verlauf. Die folgende Tabelle unterscheidet den Nachweis für eine Ansicht vom Nachweis für die zugehörige Mechanik.

| Funktion | Stand am Stichtag |
|---|---|
| Fallauswahl, Einführung, Redaktion | **Implementiert und verifiziert, Fall 01.** Vier Auswahlelemente und Startansicht sichtbar. Ein gezielt an das Startelement gesendetes UI-Ereignis öffnete die Redaktion. Der frühere Desktop-Klick allein lieferte keinen eindeutigen Startnachweis. Fälle 02–04 wurden nicht durchgespielt. |
| Monitor und Beweissicherung | **Implementiert und verifiziert, begrenzter Pfad.** Der vorhandene Play-Mode-Test erreichte die Monitoransicht per 3D-Klick. Im separaten Editorlauf führten Zeitsprung, Rahmen im Fall-01-Clip und „Moment sichern“ zu Akt 2 und zum Laptop. Die Eingaben dieses zweiten Laufs wurden direkt an UI-Elemente zugestellt. Weitere Clipvarianten und Audiowiedergabe offen. |
| Laptop und Recherche | **Teilweise verifiziert.** Die physische Laptopsperre in Akt 1 wurde im Test passiert. In Akt 2 waren vier Rechercheangebote mit Kosten sichtbar. Die Prüfsequenz löste Bildvergleich und Kassenabgleich über UI-Ereignisse aus. Eine unabhängige Prüfung sämtlicher Zwischenwerte, Interviewpfade und Recherchefolgen fehlt. |
| Pinnwand und Beweisakte | **Implementiert, Regelwirkung im Spiel nicht abschließend verifiziert.** `SelectEvidence` bewertet zwei entdeckte Karten gegen erlaubte Paare. Die Akte listet gesammelte Belege. Für den Pinnwand-Aufruf liegt eine Aufnahme vor. Korrekte und falsche Verbindung, Kosten und Rabatt wurden nicht durchgängig beobachtet. |
| Timeline | **Implementiert, Rekonstruktion nicht verifiziert.** Der Stationsaufruf wurde im Prüfablauf ausgelöst. Ab drei verfügbaren Ereignissen erlaubt die Ansicht Ziehen oder Karte-plus-Ziel-Klick. Vorher erscheint eine Sperransicht. Die Aufnahme zum Aufruf beweist keine gelöste Timeline. |
| Smartphone und Kim | **Teilweise implementiert bzw. fehlerhaft dargestellt.** Der Handy-Eintrag lässt sich ansteuern. Eingabe und Schnellfragen erscheinen auch im geschlossenen Zustand quer über dem Raum und dem Monitor. Ein gültiger HTTP-Modellaufruf wurde separat bestätigt. Eine im Smartphone zugestellte generierte Antwort ist offen. |
| Schreibmaschine, Bericht, Abschluss | **Implementiert, im Spiel nicht verifiziert.** Aussagen und Belege wählen, veröffentlichen oder vor Fristablauf aufschieben. `Publish`, `Finish` und `RenderEnding` führen im Code zu Reaktion und Bewertung. Isolierte Auswertungsregeln sind getestet. Für Schreibmaschine, regulär erreichten Abschluss und Neustart liegt kein Laufzeitnachweis vor. |
| Weitere Rückmeldungen | **Teilweise verifiziert.** Stationsleiste, Spurfortschritt und Kim-Benachrichtigung wurden sichtbar. Aufgabenliste, Ausbreitungsnetz, Fristfolgen, Korrekturansicht und optionale Echtzeituhr sind im Code vorhanden. Sichtbarkeit und Verständlichkeit über den ganzen Fall bleiben offen. |

**Spielerlebnis.** Drei Rechercheaktionen bei vier Angeboten erzeugen eine echte Auswahl. Der Bericht kann auch unzureichend belegte Aussagen aufnehmen und wertet die Folgen aus. Die optionale Timeline und die Pinnwand fließen nur mittelbar in das Urteil ein. Aufgabenliste, Dock, Kim und Stationshilfen nennen zum Teil denselben nächsten Schritt. Das hilft beim Einstieg, kann aber eigenständiges Ermitteln verdrängen. Motivation, Schwierigkeit und Wiederspielwert sind Designurteile aus dem untersuchten Ablauf. Eine Spielerbefragung liegt nicht vor.

## Bild, Ton und Text

Die sichtbare Redaktion verbindet einen warm beleuchteten Tisch mit einem kühlen blauen Hintergrund. Monitor und Laptop lassen sich als Arbeitsgeräte erkennen. Das Notizbuch als Timeline braucht eine Beschriftung. Die Schreibmaschine, Pinnwand und Raumhülle sind als Platzhalter-Prefabs benannt. Das Tischtelefon ist Dekoration, das Smartphone hat eine Stationszuordnung. Die großen Stationsfenster bedecken den Raum. `FocusCamera` skaliert und verschiebt eine UI-Ebene, eine räumliche Fahrt der Unity-Kamera folgt daraus nicht.

| Oberfläche | Textumfang und Funktion | Ansatz für eine spätere Iteration |
|---|---|---|
| Einstieg und Aufgaben | Je Fall zwei erste Nachrichten, Vorschau, Schlussnachricht, Erklärung und mehrere Aufgabenzeilen. Plakatausschnitt und Nachrichten geben denselben Anlass aus zwei Perspektiven. | Eine Eingangs-Sprachnachricht mit Transkript erproben. Auftrag und überprüfbare Ausgangsbehauptung lesbar lassen. |
| Monitor und Laptop | Video, Markierhilfe, Versionsnotiz, Spurenliste. Vier Recherchekarten samt Beschreibung und Zeitpreis. Beim Bildvergleich kommen mehrere Metadatensätze hinzu. | Manipulationen in vergleichbaren Standbildern sichtbar machen. Quelle, Datum und Zeitkosten als prüfbare Information erhalten. |
| Smartphone, Interviews, Akte | Fortlaufender Feed, mehrstufige Interviewantworten, Belegtitel und Beschreibungen. Dieselbe Entdeckung kann als Nachricht, Zusammenfassung und Karte erscheinen. | Für eine Quelle Sprachaufnahme oder Porträt testen. Volltext in der Akte behalten und wiederholte Meldungen kürzen. |
| Pinnwand, Timeline, Bericht | Zwei Karten und eine Begründung je Verbindung, ein Satz je Ereignis. Im Bericht erscheinen gewählte Aussagen zusätzlich in Vorschau und Bewertung. | Beweisfotos oder Quellen-Icons am Objekt verankern. Aussagen, Quellenzitate und Bewertungsbegründung sind für die journalistische Entscheidung wesentlich. |

`UncutSynth.OnAudioFilterRead` und `UncutSfx` erzeugen Atmosphäre und Signaltöne prozedural. Videos verwenden die direkte Audioausgabe des VideoPlayers. Hörqualität, Abmischung, Kontrast auf anderen Displays und Verhalten bei anderen Seitenverhältnissen wurden nicht gemessen.

## Vorhandene Bildbelege

- [Fallauswahl im Editor](Screenshots/01_Fallauswahl.jpg) und [Startbild aus der Game View](Screenshots/02_Spielansicht.png)
- [Redaktion mit fehlerhaftem Chat-Overlay](Screenshots/03_Redaktion.png), [Smartphone nach Dock-Aufruf](Screenshots/04_Smartphone.png) und [Monitor mit überdeckter Kopfzeile](Screenshots/05_Monitor.png)
- [Aufnahme nach der Spurensicherung](Screenshots/06_Spur.png) und [freigeschaltete Recherche](Screenshots/07_Laptop.png)
- [Bildvergleich](Screenshots/08_Bildvergleich.png), [Pinnwand-Aufruf](Screenshots/09_Pinnwand.png) und [Timeline-Aufruf](Screenshots/10_Timeline.png). Diese drei Dateien entstanden im automatisierten UI-Ablauf. Eine abschließende Einzelbildprüfung fand vor dem Untersuchungsstopp nicht statt.

## Test- und Messstand

Die vorhandenen Unity-Tests liefen mit dem passenden Editor in einer temporären Kopie von Assets, Packages und ProjectSettings des lokalen Arbeitsstands. **Edit Mode 40/40 bestanden**, davon 11 Adapter-, 27 Spiellogik- und 2 Zustandstests. **Play Mode 0/1 bestanden.** Nach erfolgreichem Monitor-Klick und bestätigter Laptopsperre scheitert der Testhelfer an `Expected field 'act' on Uncut.UncutGame`. Die späteren Stationsassertionen wurden nicht erreicht. Die Kopie wurde für die Testläufe kompiliert. Der zusätzliche `dotnet build 'My project.sln' --no-restore` scheiterte an der fehlenden `project.assets.json` des Editorprojekts (NETSDK1004). Für das Runtime-Projekt wurde CS0649 zu `objectiveTarget` gemeldet.

Im vorhandenen Editorlog standen ein `UserNotInOrganization`-Fehler des Unity-AI-Editor-Diensts und eine Lizenzdienstmeldung. Beide betreffen andere Dienste als den lokalen Ollama-Endpunkt. Ein fehlerfreier Konsolenabschluss, prozentuale Codeabdeckung, FPS, Draw Calls, Speicherprofil, Test auf Zielhardware und vollständiger Player-Build sind nicht belegt.

Weiterführend: [Architektur](SoftwareArchitecture.md) · [Schwachstellen](Weaknesses.md) · [Hochschulanforderungen](UniversityRequirements.md) · [Roadmap](Roadmap.md).
