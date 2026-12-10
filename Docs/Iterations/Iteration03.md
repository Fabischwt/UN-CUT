# Iteration 03 – Komplexität reduzieren

Stand 10.12.2026. In Scene1 gehören der Aktwechsel zur auslösenden Aktion, der Veröffentlichungsstatus zum Berichtsergebnis und die Folgen einer Falschbehauptung zum Fallinhalt. Das beseitigt drei Stellen, an denen man vorher mehrere Implementierungen kennen musste, um ein Verhalten zu ändern.

## Vorher und nachher

Die Zahlen zählen konkrete Aufrufe, gespeicherte Werte oder Implementierungen im aktiven Spielpfad. Laufzeit und Speicherverbrauch wurden nicht gemessen.

| Gegenstand | Stand nach Iteration 2 | Stand nach Iteration 3 |
|---|---|---|
| Falsche Aussagen im Bericht | Vier Fallfunktionen und ein JSON-Adapter lieferten den Ausgang. Drei Funktionen prüften bestimmte Aussage-IDs. | Ein Auswerter liest `falseOutcome` und das optionale Merkmal `triggersAccusation`. Die vier betreffenden Aussagen tragen das Merkmal direkt. |
| Veröffentlichung | Vier getrennte Zuweisungen für Ergebnis, Veröffentlichungsstatus, Ausgang und Ereignisliste. | Eine Ergebniszuweisung. Status und Ausgang folgen aus `Result`. Die Schreibmaschine liest die bereits definierten Ereignisse des gewählten Ausgangs. Die Änderung der Gerüchtelage bleibt Teil der Veröffentlichung. |
| Rechercheverlauf | Separater Zugzähler neben der Liste abgeschlossener Recherchen. Uhrereignisse wurden zusätzlich in `recentEvents` gesammelt, geleert und für die Übersicht kopiert. | Die Anzahl abgeschlossener Recherchen bestimmt die nächste Storymeldung. `SpendTime` gibt genau die ausgelösten Ereignisse an die Übersicht weiter. Das Fallbudget wird beim Reset übergeben. |
| Erfolgreiche Recherche vor der Frist | `ConsumeAction` rief den Stationsaufbau zweimal und den Header zweimal direkt auf. Das Abbuchen der Zeit aktualisierte den Header zusätzlich. | Eine Aktualisierung des Headers beim Abbuchen und ein Aufbau der Station für den fertigen Stand. Erreicht die Aktion die Frist, übernimmt die Schreibmaschine die Darstellung. |
| Fortschritt | `RenderHeader` konnte den Akt erhöhen und dadurch erneut `RenderHeader` aufrufen. Ein Sperrflag schützte diesen Aufrufpfad. | Erste gesicherte Spur, Rechercheabschluss und Fristablauf prüfen die automatische Freigabe. Die bewusste Entscheidung für den frühen Bericht hat weiterhin ihre eigene Freigabe. |
| Hinweis auf die nächste Aufgabe | In einem Headerdurchlauf entstanden mindestens drei Aufgabenlisten. Die Checkliste verglich Aufgabenobjekte aus verschiedenen Listen. | Eine Liste liefert Zeilen, aktive Aufgabe und Stationshinweis. Die vorhandene Klasse `next` erreicht jetzt auch die sichtbare aktive Zeile der ausgeklappten Liste. Kim ermittelt die nächste Aufgabe einmal pro entsprechender Frage. |
| Aktionsanzeige und Dialoge | HUD und Laptop bauten ihre Budgetpunkte getrennt. Jeder Headeraufruf ersetzte sämtliche Punkte. Hilfe und Einstellungen bauten denselben Dialograhmen zweimal. | Ein gemeinsamer Aufbau für die Punkte. Bei gleichem Budget bleiben die Elemente im HUD erhalten. Ein Dialograhmen bedient beide Menüs mit ihren bisherigen Titeln, Inhalten und Schließaktionen. |
| Fallwechsel und Monitor | Der Aufrufer kombinierte `LoadCase` und `ResetGame`. Beide bauten das Intro auf. Fünf Aufrufstellen aktualisierten das 3D-Monitorposter, darunter Header und Stationsansicht. | `LoadCase` wählt den Fall, setzt dessen Monitorposter und startet die Sitzung. Der Reset baut das Intro einmal auf. Das Poster wird einmal pro Laden des Falls an die Umgebung übergeben. |

## Entscheidungen zu Fällen, Stationen und Bestand

**Die vier C#-Factories bleiben erhalten.** Ihre Video- und Recherchehinweise hängen von den bereits gesicherten Spuren ab. Auch die Schlagzeilen reagieren auf die gewählten Berichtsaussagen. Eine vollständige Überführung in das aktuelle JSON-Format würde diese Unterschiede verlieren oder eine zusätzliche Regelsprache erfordern. Für die Falschaussage genügt dagegen ein Inhaltsmerkmal. Fall 01 verwendet durchgehend `claim`. In Fall 02 löst `mold`, in Fall 03 `fight` und in Fall 04 `ai` oder `likes` diesen Ausgang aus. Bei den übrigen falschen Aussagen dieser drei Fälle gilt `backfire`. Enthält ein Bericht beide Arten, hat die Anschuldigung Vorrang. Vorhandene JSON-Dateien können das neue Merkmal weglassen.

**Der Coordinator liest Regeln und Zustand über engere Zugriffe.** Belege, Recherchen, Verbindungen und Videospuren sind an seiner Leseschnittstelle Listen ohne Schreibmethoden. Die Timeline-Ansicht liest die Slotbelegung und gibt den Auftrag zum Zurücksetzen an `UncutTimelineRules.Clear`. Die Regel löscht Zuordnungen und Lösungsergebnis gemeinsam. Die Auswahl der nächsten Station verwendet das bereits geprüfte Ziel. Smartphone und Schreibmaschine behalten ihre verschiedenen Zugangsregeln.

**Entfernt wurden private Reste des aktiven Controllers.** Dazu gehören die leere Methode `ApplyTheme`, drei unverdrahtete Zielfelder, der zugehörige Sprung `GoToObjective` und die ungenutzte Tabelle `STATION_ICONS`. Die Suche berücksichtigte Skripte, Tests und serialisierte Assets. Das gleichnamige Zielfeld des älteren uGUI-Pfads ist in Scene2 verdrahtet und bleibt erhalten. Der Umbau verwendet vorhandene Skripte, UXML-Elemente und USS-Klassen. Er umfasst keine Paket-, Szenen-, Prefab-, Medien- oder Metadatenänderungen.

## Geänderte Dateien

| Bereich | Dateien |
|---|---|
| Fallinhalt und Laden | [UncutData.cs](../../Assets/UNCUT/Scripts/UncutData.cs), [UncutDataCases34.cs](../../Assets/UNCUT/Scripts/UncutDataCases34.cs), [UncutCaseFile.cs](../../Assets/UNCUT/Scripts/Data/UncutCaseFile.cs) |
| Spielzustand und Regeln | [UncutGameState.cs](../../Assets/UNCUT/Scripts/Core/UncutGameState.cs), [UncutResearch.cs](../../Assets/UNCUT/Scripts/Gameplay/UncutResearch.cs), [UncutTimelineRules.cs](../../Assets/UNCUT/Scripts/Gameplay/UncutTimelineRules.cs), [UncutReportEvaluator.cs](../../Assets/UNCUT/Scripts/Reporting/UncutReportEvaluator.cs) |
| Szenenkoordination und Oberfläche | [UncutGame.cs](../../Assets/UNCUT/Scripts/UncutGame.cs), [UncutGame.Flow.cs](../../Assets/UNCUT/Scripts/UncutGame.Flow.cs), [UncutGame.Views.cs](../../Assets/UNCUT/Scripts/UncutGame.Views.cs) |
| Tests | [UncutGameLogicTests.cs](../../Assets/UNCUT/Tests/EditMode/UncutGameLogicTests.cs), [UncutGameStateTests.cs](../../Assets/UNCUT/Tests/EditMode/UncutGameStateTests.cs), [UncutCaseArchitectureTests.cs](../../Assets/UNCUT/Tests/EditMode/UncutCaseArchitectureTests.cs), [UncutStationInteractionPlayModeTests.cs](../../Assets/UNCUT/Tests/PlayMode/UncutStationInteractionPlayModeTests.cs) |
| Projektdokumentation | [AGENTS.md](../../AGENTS.md), [Architekturprompt](../ArchitecturePrompt.md), [Hochschulanforderungen](../UniversityRequirements.md) und dieser Bericht |

## Validierung

Unity 6000.3.25f1 verwendet die bestehende Batch-Testumgebung aus Iteration 2. Die zehn geänderten Produktionsskripte und vier Testdateien wurden vor dem Lauf mit dem Arbeitsstand per SHA-256 abgeglichen. Der Vergleichsstand umfasst 43 bestandene Edit-Mode-Fälle und einen bestandenen Play-Mode-Stationstest.

| Prüfung | Ergebnis |
|---|---|
| Unity-Kompilierung | Erfolgreich. Unity hat die geänderten Skripte und beide Test-Assemblies gebaut und geladen. |
| Edit Mode | **48/48 bestanden**, keine übersprungenen Tests. Vier neue Testfälle prüfen den Vorrang einer Anschuldigung bei gemischten Falschmeldungen. Ein weiterer prüft die Ablehnung eines ungültigen JSON-Merkmals. Bestehende Tests prüfen zusätzlich das abgeleitete Berichtsergebnis, das fallabhängige Startbudget und das Zurücksetzen einer gelösten Timeline. |
| Play Mode | **1/1 bestanden** in Scene1. Der Test erreicht Monitor, Laptop, Pinnwand, Timeline, Smartphone und Schreibmaschine mit simulierten Mausklicks auf die 3D-Objekte. Er prüft die Laptopsperre in Akt 1, den Übergang durch die erste Spur, Akt 3 nach ausgeschöpftem Budget und die Sichtbarkeit des Smartphones. Zusätzliche Prüfungen bestätigen die markierte Aufgabe, wiederverwendete HUD-Punkte mit korrektem Budget, den Fallwechsel und die automatische Weiterleitung zum Bericht bei Minute 48. |

Der erste Edit-Mode-Lauf ergab 47/48. Im erweiterten Timeline-Test wurden nach einer Verdrängung zunächst die Slots `archive, clip, note` erwartet und anschließend fälschlich als chronologisch richtig bewertet. Der korrigierte Test prüft diese Belegung als falsch, verschiebt den Clip über die produktive Regel auf Slot 0 und prüft dann die richtige Reihenfolge sowie den Reset. Die Unity-Ergebnisdateien des Abschlusslaufs heißen `Iteration03-Final-EditMode.xml` und `Iteration03-Final-PlayMode.xml` und liegen in der bestehenden Testumgebung.

Die Stationswahl nutzt das produktive Input-System. Der Test setzt den Videorahmen gezielt, startet einzelne Rechercheaktionen über den Coordinator und stößt für den separaten Fristfall die Zeitbuchung direkt an. Er deckt damit gezielt die geänderten Übergänge ab.

## Hochschulanforderung und verbleibende Grenzen

**Hochschulanforderung 2 ist für den aktiven Spielpfad erfüllt.** Ein Rechercheabschluss hat eine fachliche Buchung, eine nachvollziehbare Zeitfolge und eine abschließende Stationsdarstellung. Ein neuer Fall kann die Ausgangsregel als Daten übernehmen. Die sichtbare Änderung an der Checkliste stellt die bereits vorgesehene Markierung der nächsten Aufgabe her.

Technische Schulden bleiben bei den großen Stationsansichten, den technisch veränderbaren Falldefinitionen und der vollständigen Neuerzeugung des sichtbaren Chatverlaufs. Die vier Falltexte mit dynamischen Hinweisen benötigen weiterhin C#. Das Verhalten eines ganzen Falls einschließlich aller Medien, das Smartphone-Layout in Zielauflösung und die sichtbare Zustellung einer echten Ollama-Antwort bleiben eigene Laufzeitabnahmen. Die vorliegenden Änderungen enthalten weder neue Modellfunktionen noch eine neue visuelle Gestaltung.
