# Iteration 01 – Stabilisierung

Stand 10.12.2026. Grundlage sind [Weaknesses.md](../Audit/Weaknesses.md) und [Roadmap.md](../Audit/Roadmap.md). Die Codekorrekturen sind umgesetzt und kompiliert. Die Laufzeitabnahme bleibt wegen der ausgefallenen Editoranbindung offen.

## Probleme und Korrekturen

### Smartphone und HUD

In `BuildPhone` war der äußere TemplateContainer das Ziel für dynamische Inhalte und die Klasse `open`. Das eigentliche Smartphone war sein Kind. Feed, Eingabe und Schnellfragen erschienen dadurch außerhalb des Geräts. `BuildPhone` bindet jetzt das benannte Element `phone-panel` aus dem geklonten UXML. Alle dynamischen Inhalte und die Öffnungsklasse gehören damit zum selben Panel.

`SetPhoneOpen` setzt zusätzlich die Sichtbarkeit explizit. Ein geschlossenes Panel ist verborgen und nimmt über seine verborgenen Kinder keine Pointereingaben entgegen. Beim Schließen verliert das Texteingabefeld seinen Fokus. Die vorhandene Translate-Animation, Größen und Gestaltung bleiben die Basis des geöffneten Geräts. Beim Schließen wird das Panel sofort verborgen.

Der gleichartige Fehler in `BuildHud` wurde ebenfalls korrigiert. Die Klasse `shown` wirkt jetzt auf das tatsächliche Element `hud`. Dies betrifft insbesondere die sichtbare Aufgabenliste und den Zugang zu den vorhandenen Fortschrittsregeln.

### Stationsprüfung und Aktwechsel

Der bestehende Play-Mode-Test weist `act` keine Werte mehr per Field-Reflection zu. Er liest die Property über `GetProperty`. Akt 2 entsteht durch `SeekVideo(2)`, eine Auswahl innerhalb der Umschlagregion und `MarkVideoMoment`. Damit wird die bestehende Zeit-/Regionsvalidierung einschließlich des Aktwechsels ausgeführt.

Akt 3 entsteht durch die drei vorhandenen Recherchen Kassenabgleich, Tonspur und Archiv. Für das Archiv wählt der Test den richtigen Bildvergleichstreffer und übernimmt das Ergebnis über UI-Pointerereignisse. Die Aktfreigabe erfolgt durch das aufgebrauchte Recherchebudget.

Der Test enthält weiterhin echte Input-System-Mausklicks auf die Collider aller sechs Stationen. Die Laptopsperre in Akt 1 wird geprüft. Akt 2 öffnet Laptop, Pinnwand und Timeline, Akt 3 öffnet die Schreibmaschine. Zusätzlich werden die Zugehörigkeit des Chat-Composers zum Smartphone und die Sichtbarkeit beim Öffnen und Schließen geprüft.

Die Auswahl des Videorahmens wird im Test als Interaktionszustand gesetzt. Recherchemethoden und UI-Ereignisse werden teilweise direkt aufgerufen. Der Test deckt damit Regeln und Stationsklicks ab. Ein vollständig durch Mausbewegungen bedienter Fall und eine Benutzerabnahme bleiben eigene Nachweise.

### Timeline

`SetTimelineEvent` verwendete die Zahl belegter Slots als freien Index. Bei Lücken konnte dadurch eine andere Karte überschrieben werden. Die Ablage sucht jetzt innerhalb der freigeschalteten Slots einen tatsächlich unbelegten Index für die verdrängte Karte. Beim Umsetzen einer bereits platzierten Karte wird deren bisheriger Slot zuvor freigegeben.

### Ollama und Fehlerbehandlung

`OllamaClient` verfolgt die aktive UnityWebRequest und bietet `CancelPendingRequest` zum Abbruch an. Adapter-Timeout, Sitzungsabbruch und Deaktivierung brechen den Transport ab. Die Prüfung von Anfrage-ID und Sitzungsgeneration bleibt für verspätete Rückmeldungen wirksam. Der Client bricht auch bei eigener Deaktivierung ab. Ein älterer Transportabschluss kann die Referenz einer neueren Anfrage nicht löschen.

Die vorhandene Behandlung von HTTP-Fehlern einschließlich fehlender Modelle, ungültigem JSON, leeren Antworten und technisch ungültigem Text bleibt maßgeblich. Eine fehlgeschlagene Antwort erzeugt eine Verbindungsfehlermeldung und keine Tippkosten. Die bestehenden Timeoutwerte wurden in dieser Iteration nicht neu abgestimmt.

Der Kommunikationsweg bleibt Eingabefeld → SubmitKimChatMessage → SendKimChatMessage → RequestKimMessage → OllamaDialogueAdapter → OllamaClient → HTTP → Validierung → KimSay → Feed → chat-text. Der erfolgreiche Textpfad übernimmt die validierte Modellantwort. Freie Antworten werden nicht durch vorformulierte Antworten ersetzt. Eine tatsächliche Zustellung über diese gesamte Kette konnte nach den Änderungen nicht beobachtet werden.

## Geänderte Dateien

| Datei | Änderung |
|---|---|
| [UncutGame.Views.cs](../../Assets/UNCUT/Scripts/UncutGame.Views.cs) | Bindung an innere HUD-/Smartphoneelemente, Sichtbarkeit und Fokus |
| [UncutGame.cs](../../Assets/UNCUT/Scripts/UncutGame.cs) | Freier Timeline-Slot |
| [OllamaDialogueAdapter.cs](../../Assets/UNCUT/Scripts/AI/OllamaDialogueAdapter.cs) | Transportabbruch bei Timeout, Reset und Deaktivierung |
| [OllamaClient.cs](../../Assets/Scripts/OllamaClient.cs) | Aktive Anfrage verfolgen und abbrechen |
| [UncutStationInteractionPlayModeTests.cs](../../Assets/UNCUT/Tests/PlayMode/UncutStationInteractionPlayModeTests.cs) | Propertyzugriff, regelbasierte Aktwechsel, Smartphone-Prüfungen |

Es wurden keine Szenen, Prefabs, 3D-Modelle oder Auditdokumente bearbeitet. Es wurde kein UVCS-Check-in und keine weitere Projektkopie angelegt. MSBuild hat lokale generierte Dateien aktualisiert.

## Validierung

| Prüfung | Ergebnis |
|---|---|
| Runtime-Kompilierung mit dotnet build Assembly-CSharp.csproj --no-restore | Erfolgreich, null Fehler. Bestehende Warnung CS0649 zu objectiveTarget. |
| Kompilierung des korrigierten Play-Mode-Testprojekts | Erfolgreich, null Warnungen, null Fehler. Zunächst fehlte die generierte project.assets.json. Eine lokale Wiederherstellung mit dotnet restore --ignore-failed-sources ermöglichte den Build. |
| Unity Edit-/Play-Mode-Ausführung nach den Änderungen | Nicht ausgeführt. Die Verbindung zum vorhandenen Editor brach beim Refresh ab. Der Relay meldete anschließend „Unity not detected (no fresh discovery files found)“. Der Unity-Prozess war weiterhin vorhanden. Die Fensteraktivierung lief ebenfalls in ein Timeout. Weitere Bildabfrage zeigte keine verlässlich zuordenbare Unity-Ansicht. |
| Stationen und Phasensperren im laufenden geänderten Spiel | Offen. Der vorhandene Test ist korrigiert und kompiliert, sein aktueller Durchlauf steht aus. |
| Ollama-Spielintegration mit angezeigter generierter Antwort | Offen. Der frühere einzelne HTTP-Nachweis aus Iteration 0 wird nicht als aktueller End-to-End-Nachweis gewertet. |
| Timeout, fehlendes Modell, ungültige Antwort und verspätete Zustellung im Spiel | Codepfade geprüft und Abbruch ergänzt. Aktuelle integrierte Laufzeitprüfung offen. |

Die früheren 40 bestandenen Edit-Mode-Testfälle und der frühere fehlgeschlagene Play-Mode-Test gehören zur Auditbasis. Sie sind keine Testergebnisse dieser geänderten Version.

## Bildbelege

Die vorhandenen Auditaufnahmen zeigen den Ausgangsfehler. [Smartphone](../Audit/Screenshots/04_Smartphone.png), [überdeckter Monitor](../Audit/Screenshots/05_Monitor.png) und [Recherche](../Audit/Screenshots/07_Laptop.png). Für Iteration 1 liegen keine verifizierten Nachher-Aufnahmen vor.

## Projektstatus und verbleibende Abnahme

Die bekannten Bindungsfehler und der falsche Propertyzugriff sind im Code korrigiert. Der kompilierten Fassung fehlt die praktische Abnahme. Insbesondere das Smartphone-Layout in Zielauflösung, alle sechs Colliderklicks, Akt- und Deadline-Sperren sowie die sichtbare Übereinstimmung zwischen Modellantwort und Chattext müssen im wieder erreichbaren Editor geprüft werden.

Für den Ollama-Nachweis muss eine freie Spielerfrage im Smartphone gesendet werden. Zur gleichen Anfrage sind HTTP-Erfolg, Rohantwort, validierte Antwort und angezeigter chat-text zu vergleichen. Bei Modellfehler, Timeout und ungültigem Text muss die UI wieder freigegeben werden. Ein bezahlter Tipp darf nur bei gültiger Antwort einmal kosten. Ein Sitzungswechsel darf keine alte Antwort zustellen.

Die Iteration unterstützt besonders Hochschulanforderung 2 durch die gezielte Reparatur vorhandener Logik, 5 durch den stabileren Ollama-Transport, 6 durch Abbruch- und Sitzungsregeln sowie 7 durch Smartphone- und Stationsbedienung. Die vollständige Erfüllung dieser Anforderungen lässt sich aus einem erfolgreichen Build allein nicht ableiten.

Als nächste Arbeit ist die ausstehende Laufzeitabnahme dieser Stabilisierung vorgesehen. Erst danach sollte die Architekturentkopplung aus der Roadmap begonnen werden.
