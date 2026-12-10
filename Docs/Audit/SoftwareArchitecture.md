# Softwarearchitektur des untersuchten Arbeitsstands

**Stand 10.12.2026 · Scene1 · Unity 6000.3.25f1 · lokale Änderungen auf cs:27.** Der aktive Einstieg ist `Uncut.UncutGame` in [Assets/UNCUT/Scripts/UncutGame.cs](../../Assets/UNCUT/Scripts/UncutGame.cs). Die gleichnamige Klasse unter `Assets/Scripts` gehört zum älteren uGUI-Pfad. Ihre Zeilen und Verantwortlichkeiten sind getrennt ausgewiesen.

## Komponenten und Abhängigkeiten

```mermaid
flowchart LR
  Mouse[Maus / Input System] --> I[UncutInteractionSystem]
  I -->|Physics.Raycast und Collider| T[UncutInteractable]
  I -->|InteractWithEnvironment| G[Uncut.UncutGame]
  G -->|TryGetTab| I
  UI[UIDocument / Clickable / Pointer-Callbacks] --> G
  G -->|Templates klonen, UI aktualisieren| UI
  G --> S[UncutGameState]
  G --> D[Cases / CaseData]
  G --> E[UncutReportEvaluator]
  G --> ENV[UncutEnvironment / Renderer / Stationsanker]
  G --> AV[VideoPlayer / RenderTexture / UncutSynth]
  G --> A[OllamaDialogueAdapter]
  A --> C[OllamaClient]
  C --> O[Lokaler Ollama-Dienst]
```

| Verantwortung | Tatsächliche Umsetzung |
|---|---|
| Eingabe und Auswahl | [UncutInteractionSystem.cs](../../Assets/UNCUT/Scripts/Interaction/UncutInteractionSystem.cs) prüft in `Update` Maus, Kamerareferenz, UI-Picking, Maske und 3D-Treffer. `UncutInteractable` hält die Stationskennung. Der Controller ruft für fünf Tabs die statische Zuordnung im Eingabesystem zurück auf. Das Smartphone hat einen Sonderpfad. |
| Zustand | [UncutGameState.cs](../../Assets/UNCUT/Scripts/Core/UncutGameState.cs) hält Aktionen, Belege, Recherche, Verbindungen, Timeline, Zeit, Feed und Ergebnis. Die Listen sind mutierbar. Der Controller reicht sie über Properties durch. Auswahl, aktueller Bildschirm, offenes Fenster, Videomarkierung, UI-Timer sowie Anfragestatus liegen zusätzlich in den Partials. PlayerPrefs speichern u. a. Audio- und Uhrpräferenzen. Ein Wiederaufnehmen des Ermittlungsstands ist im aktiven Einstieg nicht belegt. |
| Fallinhalt und Regeln | `Cases.Get` und vier C#-Fabriken in `UncutData.cs`, `UncutDataCases34.cs` und `UncutDataPhase2.cs` bauen die Fälle. Belege, Suchtreffer, Ereignisse und Behauptungen sind überwiegend Datenstrukturen. Delegates, ID-Konventionen und Sonderregeln binden sie an C#. [UncutReportEvaluator.cs](../../Assets/UNCUT/Scripts/Reporting/UncutReportEvaluator.cs) bündelt die Auswertung ohne Netzwerk- oder UI-Aufruf. |
| UI und Präsentation | [UncutGame.Views.cs](../../Assets/UNCUT/Scripts/UncutGame.Views.cs) erzeugt und bindet Panels, Nachrichten, Dock und Bericht. [UncutGame.Flow.cs](../../Assets/UNCUT/Scripts/UncutGame.Flow.cs) mischt Aktwechsel mit Aufgabenliste, Titelkarten und Benachrichtigungen. [UncutGame.Phase2.cs](../../Assets/UNCUT/Scripts/UncutGame.Phase2.cs) ergänzt Videorahmen, Interviews, Bildvergleich, Echtzeituhr und Netzansicht. Kommunikation erfolgt durch direkte Methoden, Unity-Lebenszyklus, UI-Callbacks und Scheduler. Es gibt keinen zentralen Ereignisbus. |
| Raum und Medien | `UncutEnvironment` projiziert Renderer-Bounds und aktualisiert das Monitor-Material per MaterialPropertyBlock. `RoomView.Spots` hält projizierte oder vorbelegte Rechtecke. Der alte Painter2D-Raum hat noch Zeichenlogik, sein Konstruktor registriert sie nicht. `VideoPlayer` spielt eine URL aus StreamingAssets in eine RenderTexture. Prepare-, Frame- und End-Ereignisse steuern Standbild und UI. |
| KI | [OllamaDialogueAdapter.cs](../../Assets/UNCUT/Scripts/AI/OllamaDialogueAdapter.cs) übernimmt Prompt, Validierung, Anfrage-ID und Timeout. [OllamaClient.cs](../../Assets/Scripts/OllamaClient.cs) übernimmt HTTP, JSON, Zeitmessung und Callback. Der externe Dienst ist nur für generierte Dialoge erforderlich. |

## Initialisierung und Spielzustände

```mermaid
flowchart TD
  A[Scene1 lädt serialisierte Referenzen] --> B[UncutGame.Awake]
  B --> C[UIDocument, Prefs, Fonts, Töne, VideoPlayer]
  C --> D[OnEnable / BuildRoot]
  D --> E[LoadCase c1 / ResetGame]
  E --> F[Einführung und Fallauswahl]
  F -->|Fall wechseln| E
  F -->|StartGame| G[Redaktion und Akt 1]
```

```mermaid
flowchart LR
  A[Akt 1 / viraler Clip] -->|erste gültige Videospur| B[Akt 2 / Recherche]
  B -->|bezahlte Recherche| C[Belege, Feed und Spielzeit]
  C --> B
  B -->|2 Recherchen und 1 Verbindung oder Minute 38 / manuell| D[Akt 3]
  B -->|Aktionen aufgebraucht| D
  A -->|Frist erreicht| D
  B -->|Frist erreicht| D
  D --> E[Behauptungen und Belege auswählen]
  E -->|Publish report| F[Auswertung und Reaktionen]
  D -->|Publish delay vor Frist| F
  F -->|Finish| G[Abschlussansicht]
```

`StationUnlocked`, `ReadyForReport`, `CheckActProgress`, `SetTab` und `SpendTime` bilden zusammen die Zustandssteuerung. Zu Beginn gelten drei Rechercheaktionen und der Beleg `viral`. Eine Recherche kostet üblicherweise zwölf Spielminuten. Drei bestätigte Verbindungen in Folge senken den Preis. Falsche Verbindungen oder eine falsch geprüfte Timeline kosten fünf Minuten, ein falscher Markierversuch kann zwei kosten. Die vier Fälle definieren Ereignisse bei Minute 18, 33 und 48. Die optionale Echtzeituhr addiert alle sieben Sekunden eine Spielminute. Die Timeline ist optional. Der Auswerter gewichtet Genauigkeit mit 55 %, Fairness mit 30 % und Tempo mit 15 %. Fehlende Entlastung und falsche Behauptungen begrenzen die Genauigkeit. Diese Gewichte sind implementierte Spielregeln.

## Laufzeit-KI und deterministische Orchestrierung

```mermaid
flowchart TD
  Q[Freitext oder bezahlter Tipp] --> R{Routing in C#}
  R -->|erkannter Lösungswunsch im Freitext| H[Fester Hinweis auf Tippfunktion]
  R -->|Freitext| P[Entdeckter Stand, Frage und Verlauf]
  R -->|Tipp| T[KimTip wählt autoritativen Hinweis]
  T --> P
  P --> A[Adapter baut deutschen Prompt und vergibt ID]
  A --> C[OllamaClient / POST api/generate]
  C --> V{Aktuelle Anfrage und gültiger Text?}
  V -->|ja| U[Kim-Nachricht / ggf. zwei Minuten Tippkosten]
  V -->|Fehler oder Timeout| F[Feste Fehlermeldung ohne Kosten]
  V -->|veraltet| X[Antwort verwerfen]
```

- **Kontext.** `KimContextSnapshot` liefert Fall, Akt, Station, Aktionen, Zeit und Fortschrittszahlen. `BuildDiscoveredContext` ergänzt Titel und Zusammenfassungen entdeckter Belege sowie abgeschlossene Recherchen. `BuildConversationHistory` nimmt die jüngsten acht Beiträge von „Du“ und „Kim“, je maximal 240 Zeichen. Freitext ist auf 320 Zeichen begrenzt. Der bestätigte Faktenblock wächst mit der Zahl der Entdeckungen.
- **Generierung.** Scene1 konfiguriert `qwen3:4b-instruct` an `http://localhost:11434/api/generate`, `stream=false`, `num_predict=80`, `keep_alive="10m"`. Coroutine und UnityWebRequest warten asynchron. JSON transportiert eine Textantwort. Es gibt weder ein fachliches Ausgabeschema noch einen nachgewiesenen Antwortcache. Die Modell-Warmhaltezeit ersetzt keinen Cache.
- **Validierung.** `ValidateResponse` verwirft leere Texte, Steuerzeichen, spitze Klammern, mehr als 40 Wörter oder 600 Zeichen. Faktenrichtigkeit, Übereinstimmung mit dem bezahlten Tipp und Spoiler werden damit nicht geprüft. Der Prompt bittet um 15–35 Wörter. Die Freitext-Umleitung verwendet Wortmuster. Eine akzeptierte Antwort darf Text anzeigen und den von C# festgelegten Tipp-Preis auslösen. Sie kann keine Beleg-ID erzeugen oder einen Akt freischalten.
- **Zeit und Ausfall.** Der serialisierte Timeout in Scene1 beträgt 150 Sekunden, `ResponseTimeout` begrenzt ihn effektiv auf 60. HTTP wartet bis 120 Sekunden. Nach UI-Timeout oder Abbruch kann die HTTP-Anfrage noch laufen. IDs und Sitzungsgeneration schützen vor verspäteter Zustellung. Bei Fehler erscheint die feste Verbindungsnachricht. Ein spielbarer Offline-Ersatz für den bezahlten Tipp ist nicht belegt.
- **Herkunft der Inhalte.** Dynamisch sind die freie Kim-Antwort und die Formulierung des bezahlten Tipps. `KimTime`, `KimReview`, Aufgabenhilfe, Interviews, Story, Enden und die absichtlich falsche „KI-Einschätzung“ samt Korrektur in `AfterEvidenceChanged` sind programmiert. Pseudozufall variiert u. a. Netzwerkdarstellung und Synthese. Eine Zufallsauswahl vorformulierter Kim-Antworten wurde im geprüften Dialogpfad nicht gefunden. Sloyd-GLB sind Entwicklungsassets. Die Herkunft aller Bilder, Videos und Texte wurde nicht verifiziert.
- **Livebeleg.** Das lokale Modellverzeichnis enthielt `qwen3:4b-instruct` und `qwen3:4b`. Ein unabhängiger POST mit fiktiver Fallfrage und den Spielparametern lieferte eine deutsche Antwort zum Umschlag, `done_reason=stop`, 37 Ausgabetokens, serverseitig 25,12 Sekunden. Dies war eine einzelne Messung mit verkürztem Prüf-Prompt. UI-Zustellung und typische Reaktionszeit bleiben offen.

Die Aufgabenteilung ist erkennbar: C# entscheidet, das Modell formuliert. Der Nutzen liegt besonders in freien Rückfragen zum eigenen Ermittlungsstand. Ob die Antworten den Spielern tatsächlich helfen, ist ungetestet. Ein zusätzlicher LangGraph-Dienst würde im aktuellen Ein-Anfrage-Ablauf Betrieb und Fehlersuche erweitern. Ein erster sinnvoller Schritt wäre, die vorhandenen Übergänge und Fehlerfälle innerhalb von C# explizit und testbar zu machen.

## Größe, Kopplung und Erweiterbarkeit

33 projektspezifische C#-Dateien umfassen **11.570 physische Zeilen** einschließlich Kommentaren und Leerzeilen. Davon entfallen 6.569 auf 16 Dateien des Scene1-Bereichs einschließlich OllamaClient, 3.681 auf elf ältere bzw. Demo-Dateien, 367 auf zwei Editorwerkzeuge und 953 auf vier Testdateien. Paketcache, generierter Code und SloydUnityBridge sind ausgeschlossen. Zeilenzahlen messen Umfang, keine Laufzeitkosten.

Roslyn-Deklarationsspannen ergeben für **eine** aktive Partialklasse `Uncut.UncutGame` **3.584 Zeilen**. Die vier Dateien haben zusammen 3.854 Zeilen einschließlich Hilfstypen und Dateikopf. Die größte ist `UncutGame.Views.cs` mit 1.712 Zeilen. Die gleichnamige ältere Klasse belegt separat 2.248 Deklarationszeilen über vier Partials. Die größten Methoden sind `BuildC3` (283), `BuildC4` (278), `BuildC2` (237) und `BuildC1` (225), überwiegend Inhaltsdefinitionen. Für Verhaltensänderungen sind `RenderEnding` (110), `RenderPublishTab` (108), `RenderBoardTab` (88) und `BuildMarkLayer` (84) besonders relevant.

| Erweiterung | Heute erforderliche Änderungen |
|---|---|
| Neuer Fall | C#-Factory, Registrierung, Texte, Verweise, Ereignisse, Ausgänge, Funktionen für Schlagzeile/Bewertung sowie passende Bilder und Clips. Für vorhandene Stationen ist keine neue Szene erforderlich. |
| Figur oder KI-Gespräch | Falltexte, Sprecher-/Avatar-Kennungen und Darstellung anpassen. Für einen zweiten generativen Charakter zusätzlich Kim-spezifisches Routing, Prompt, Filter für Gesprächshistorie und UI ändern. |
| Beleg oder Rechercheergebnis | Eintrag im Fall, Quellenaktion oder Videospur, ggf. Gruppe, Verbindungen, Zeitlinienereignisse und zulässige Berichtsbelege abstimmen. Bilder sind optional. Eine neue Recherchemechanik benötigt neue Logik. |
| Interaktives Objekt | Für eine weitere Instanz derselben Station sind Prefab, Collider, Layer, Kennung und Szenenplatzierung wiederverwendbar. Für eine neue Stationsart zusätzlich Enum, Tab-Zuordnung, Raumanker, Dock, Freigaben, Darstellung und Tests erweitern. |
| Video | Datei in StreamingAssets, `VideoFile`, Dauer, Version, Freigabebeleg, Zeitfenster und ggf. normalisierte Bildregionen anlegen. Bildinhalt, Dauer und Koordinaten müssen zusammenpassen. |
| Weiterer Akt | Regeln in Flow, UI-Texte, Checklisten, Stationssperren, Titelkarten und Übergänge abstimmen. Die drei Akte und fünf Arbeitsschritte sind an mehreren Stellen festgelegt. |

Die Datenformen sind zwischen vier Fällen wiederverwendbar. Eine inhaltliche Erweiterung ohne C#-Änderung ist für diese Fälle derzeit nicht vorgesehen. Der [Architekturprompt](../../Assets/UNCUT/Documentation/ArchitecturePrompt.md) beschreibt eine Zielrichtung, die Trennung von Ablauf, Zustand und Präsentation ist im Arbeitsstand nur teilweise erreicht.
