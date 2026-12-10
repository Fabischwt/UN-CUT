# UN//CUT – Verbindlicher Architekturprompt

## Auftrag

Arbeite am bestehenden Ermittlungs-Spiel in Unity. Erhalte die Spielregeln und den Standardpfad über Scene1. Ergänze einen Fall mit den vorhandenen Datenformen und Medien, wenn seine Mechaniken bereits existieren. Ziehe eine Regel aus dem UI-Controller heraus, sobald fachliche Entscheidungen und Darstellung in derselben Änderung betroffen sind. Benenne jede Änderung am Spielverhalten ausdrücklich und belege sie mit einem passenden Test.

## Aufbau und Zuständigkeiten

| Bereich und Pfad unter Assets/UNCUT/Scripts | Zuständigkeit |
|---|---|
| `Core/` | `UncutGameState` besitzt den veränderlichen Fallzustand. `UncutProgression` berechnet Stationsfreigaben, Aktwechsel, Zeit und Fristereignisse. `UncutGame.Awake` und `OnEnable` richten die Szene ein und öffnen den Startfall. |
| `Data/` sowie `UncutData*.cs` | `UncutCaseCatalog` stellt dem Coordinator die Fallauswahl bereit. `UncutCaseFile` bindet JSON-Listen, löst IDs auf und validiert Referenzen. `CaseData` ist die gemeinsame Form für Bestandsfälle und JSON-Fälle. |
| `Gameplay/` | Videoanalyse bewertet Zeitfenster und Markierungen. Recherche verbucht Aktionen und Belege. Beweisregeln verwalten Verbindungen. Timeline-Regeln verwalten Slotbelegung und Auswertung. Die Komponenten erhalten Fall und Sitzung als Parameter. |
| `Reporting/` | `UncutReportEvaluator` bewertet Bericht, Fairness, Tempo und Ergebnis. Die Veröffentlichung schreibt die Konsequenzen in den Sitzungszustand. |
| `Interaction/` | `UncutInteractionSystem` pickt UI und führt Raycasts aus. `UncutInteractable` kennzeichnet die im Inspector konfigurierte Station und bildet die Kennung ab. `UncutFirstPerson` besitzt Kamerabewegung, Stationsfokus und Cursor. Der Coordinator prüft die aktuelle Szene, den UI-Kontext und die Phasenerlaubnis über `UncutProgression`. |
| `Interaction/UncutPhysicalEvidenceBoard.cs`, `UncutGame.BoardView.cs` | Die 3D-Wand und ihr Detailbereich zeigen die entdeckten Belege, die aktuelle Kartenauswahl und die bestehenden Verbindungen. Ein Treffer auf `UncutEvidenceCardTarget` übergibt die Beleg-ID an den Coordinator. Die Bewertung bleibt in `UncutEvidenceRules`. |
| `UncutGame*.cs`, `UncutEnvironment.cs`, `UncutAudio.cs` | Scene1-Adapter für Eingaben, UXML/USS, Audio, Video, Kameraansicht und Rückmeldungen. Der Coordinator übersetzt Spieleraktionen in fachliche Aufrufe und deren Ergebnisse in Darstellung. |
| `AI/` und `Assets/Scripts/OllamaClient.cs` | `KimDialogueContext` filtert Fakten, Verlauf und Tippabsichten. Der Adapter baut den Prompt und prüft Antwort und Anfrage-ID. Der Client führt die lokale HTTP-Anfrage aus. |
| `Assets/UNCUT/Tests/` | Edit Mode prüft Regeln, Daten und Inhaltsreferenzen. Play Mode prüft Übergänge, Eingaben, Szenenverdrahtung und Stationsansichten. |

```mermaid
flowchart LR
    Scene[Scene1 / Unity-Lebenszyklus] --> Game[UncutGame / Coordinator]
    Input[Raumstation / Belegkarte / UI] --> Game
    Game --> Catalog[UncutCaseCatalog]
    JSON[Resources / UNCUT / Cases] --> Catalog
    Factories[C#-Bestandsfälle] --> Catalog
    Catalog --> Data[CaseData]
    Game --> Rules[Progression / Video / Recherche / Beweise / Timeline / Bericht]
    Rules --> Data
    Rules --> State[UncutGameState]
    Game --> State
    Game --> UI[UI Toolkit / Video / Audio / Feedback]
    Game --> Board[Physische Belegwand]
    Game --> Camera[Erkundung und Stationsfokus]
    Game --> Context[KimDialogueContext]
    Context --> Adapter[OllamaDialogueAdapter]
    Adapter --> Client[OllamaClient]
    Client --> Ollama[Lokales Modell]
    Adapter -->|Asynchrones Dialogergebnis| Game
```

```mermaid
sequenceDiagram
    participant U as Station oder UI
    participant G as UncutGame
    participant R as Spielregeln
    participant S as UncutGameState
    U->>G: Aktion auswählen
    G->>R: Aktion, CaseData und Sitzungszustand übergeben
    R->>S: Erlaubte Änderung anwenden
    R-->>G: Ergebnis, Belege oder Ereignisse zurückgeben
    G->>G: Zeitkosten und Folgeereignisse koordinieren
    G-->>U: Darstellung und Feedback aktualisieren
```

## Abhängigkeits- und Zustandsregeln

1. Halte Sitzungsdaten pro Spielinstanz in `UncutGameState`. Der Katalog stellt Inhaltsdefinitionen bereit, die nach dem Laden als schreibgeschützt behandelt werden. Veröffentlichung und Ausgang leiten sich aus `Result` ab. Verwende für die Reihenfolge der Recherchemeldungen die abgeschlossenen Recherchen. Speichere UI-Auswahl, Fokus oder Animationszustand in der Präsentation.
2. Spielregeln dürfen Fall- und Zustandsdaten sowie projektspezifische Werttypen verwenden. Vermeide Abhängigkeiten auf `MonoBehaviour`, Szenensuche, UI Toolkit, Modelltransport und Audio. Nutze fachliche Ergebnisse wie `ClueStatus` und `TimelineResult` für die Kommunikation mit dem Coordinator.
3. Der Coordinator bleibt für Unity-Lebenszyklus und Aufrufreihenfolge zuständig. Prüfe automatische Aktwechsel beim Sichern einer Spur, bei abgeschlossener Recherche und beim Fristablauf. `RenderHeader` liest den erreichten Akt. `SpendTime` gibt die ausgelösten Uhrereignisse direkt an die Rechercheübersicht zurück. Bewahre Reihenfolge und Kosten bestehender Aktionen. `LoadCase` startet den Fall mit seinem Recherchebudget über `ResetGame`.
4. Übermittle Ollama entdeckte Belege, abgeschlossene Recherchen und einen begrenzten Chatverlauf. C# bestimmt Freigaben, Kosten, Belege und die Berichtsauswertung. Modelltext darf im Feed erscheinen. Prüfe Sitzungszugehörigkeit, Ausfall und Abbruch. Semantische Qualität erfordert eigene Tests.
5. Belasse serialisierte Szenenkomponenten, ihre Felder und GUIDs beim Verschieben interner Regeln. Bewahre die Unity-Metadaten bei jeder Asset-Umbenennung.
6. Benenne C#-Typen und Methoden in PascalCase. Nutze stabile, fallinterne IDs wie `archive` und getrennte sichtbare Namen. Bewahre die UXML-, USS- und Prefab-Konventionen. Verweise in JSON verwenden exakte IDs.
7. Teste eine neue Fachregel zunächst ohne Szenenstart. Für Eingabepfade nutze Unity Play Mode und echte Stationsfreigaben. Behandle einen Kompiliererfolg, einen bestandenen Edit-Mode-Test und beobachtetes Gameplay jeweils als eigenen Nachweis.

## Neuen Ermittlungsfall hinzufügen

1. Kopiere die [JSON-Fallvorlage](Examples/CaseTemplate.json) nach `Assets/UNCUT/Resources/UNCUT/Cases/<fall-id>.json`. Setze `schemaVersion: 1` sowie eine eindeutige `id`, `chip` und `label`. Der Katalog übernimmt gültige Dateien automatisch in die Fallauswahl. Der Standardstartfall bleibt Fall 01. `next` ist optional und verweist auf eine Katalog-ID.
2. Definiere die Figuren in `characters`. `introCharacter`, `who` in Nachrichten und Recherche sowie `person` im Interview referenzieren Figuren-IDs. Pro Figur stehen ein sichtbarer Name und ein Avatar-Schlüssel bereit. Gemeinsame Systemrollen wie Kim und die redaktionellen Standardmeldungen gehören weiterhin zum Spiel.
3. Lege Bilder in `Assets/UNCUT/Resources/UNCUT` und MP4-Dateien in `Assets/StreamingAssets/UNCUT` ab. Verwende bei Bildern den Resources-Pfad ohne Dateiendung. Gib in `videoFiles` den Dateinamen mit Endung und die tatsächliche Dauer an. `viral` ist die Startversion und `full` die vollständige Fassung. Der Beleg `viral` ist von Beginn an in der Akte.
4. Pflege `evidenceItems`, `groups`, `clueItems` und `checklistOrder`. Eine Startspur im viralen Clip ermöglicht Akt 2. Zeiten sind Sekunden. Bildregionen sind auf 0 bis 1 normiert und verwenden eine von oben nach unten laufende Y-Koordinate. Setze bei einer räumlichen Markierung `useRegion: true`.
5. Verknüpfe Recherchen über `gives` mit Beleg-IDs. Optional sind `reverse` für einen Bildvergleich und `interviewItems` für Gespräche. Referenziere die zugehörige Recherche-ID und definiere die richtigen Optionen. Verbindungen verwenden je zwei Belege. Timeline-Ereignisse nennen jeweils Beleg und Reihenfolge.
6. Setze `progression.researchActions`, `researchForEarlyReport` und `connectionsForEarlyReport`. Der bestehende Ablauf verwendet weiterhin die erste Spur für Akt 2, ein ausgeschöpftes Budget oder die Frist für den automatischen Akt 3 sowie Minute 38 als weitere manuelle Freigabe. `clockEvents` braucht genau ein Fristereignis bei Minute 48.
7. Ergänze `text`, Hinweise, `claims`, `exculpatoryPairs`, den `twist` und die erreichbaren `outcomeItems`. `text.upcoming` enthält Kims drei Zeithinweise für die Abschnitte vor Minute 18, vor Minute 33 und bis zum Redaktionsschluss. Pflicht sind `delay`, `evidence`, `cautious`, `rushed` und der über `falseOutcome` gewählte Ausgang `claim` oder `backfire`. Für einzelne falsche Behauptungen kann `triggersAccusation` den Ausgang `claim` auslösen. Dazu muss ein `claim`-Ausgang vorhanden sein. Er hat bei gemischten Falschbehauptungen Vorrang. Fehlt das optionale Feld, gilt `falseOutcome`. Hinterlege für jede Behauptung die erlaubten Belege. Ein Korrekturpfad ist optional.
8. Prüfe die Unity-Konsole auf Meldungen mit `[UNCUT Cases]`. Öffne den Fall in der Fallauswahl. Prüfe alle Medien, eine gültige Spur, Recherche, die Berichtsfertigkeit und die Veröffentlichung. Die Vorlage im Docs-Ordner dient den Edit-Mode-Tests und verwendet die vorhandenen Umschlag-Medien. Sie wird erst durch Kopieren in den Resources-Ordner zur Laufzeit angeboten.

## Aktuelle Architekturgrenzen

Die vier Bestandsfälle verwenden weiterhin C#-Factories mit zustandsabhängigen Hinweisen und Überschriften. Das JSON-Schema nutzt statische Hinweise und Überschriften. Beide Inhaltsquellen beschreiben Falschbehauptungen mit denselben Feldern und verwenden dieselbe Berichtsregel. Erweiterungen innerhalb der vorhandenen Interaktionen sind datengesteuert. Weitere Mechaniken, Aktarten, KI-Rollen und Formatvarianten brauchen C#- und gegebenenfalls UI-Arbeit.

Der Coordinator bindet weiterhin sämtliche Stations-Views, hält einige UI-Zustände in Partials und koordiniert mehrere Renderaufrufe. Die Definitionen sind per C# technisch veränderbar. Szenen, Prefabs und serialisierte Stationstypen stammen aus dem bestehenden Spiel. Die Datenprüfung erkennt Referenz- und Strukturfehler. Medienpassung, faire Lösbarkeit und der komplette Spielweg müssen im Editor geprüft werden.


