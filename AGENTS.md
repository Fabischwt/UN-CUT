# UN//CUT – Hinweise für Änderungen

- Verwende Scene1 und den Controller `Uncut.UncutGame` unter `Assets/UNCUT/Scripts` als aktiven Spielpfad. `Assets/Scripts` enthält ältere Komponenten und den aktiven `OllamaClient`.
- Folge der [Architekturspezifikation](Docs/ArchitecturePrompt.md). Halte Fachregeln in Core, Gameplay und Reporting. Übergib Fall und Sitzung explizit. Steuere UI, Audio und Animation im Coordinator.
- Führe Spielfortschritt über `UncutGameState` und die vorhandenen Freigaben. C# kontrolliert Belege, Regeln und Kosten. Prüfe automatische Aktwechsel bei den auslösenden Spieleraktionen und beim Fristablauf. Renderfunktionen zeigen den erreichten Stand an. Verwende Ollama für Dialogtext aus dem entdeckten Ermittlungsstand.
- Verwende für neue Fälle mit vorhandenen Mechaniken das [JSON-Schema](Docs/Examples/CaseTemplate.json) und stabile inhaltliche IDs. Prüfe Referenzen und Medien.
- Bewahre Szenenverdrahtung, Prefabs, 3D-Modelle und Unity-GUIDs. Gib neuen Asset-Dateien eigene Meta-Dateien. Arbeite mit dem bestehenden UVCS-Stand und berücksichtige ausstehende Änderungen.
- Prüfe betroffene Regeln im Edit Mode und benutzbare Spielpfade im Play Mode. Dokumentiere erreichte Nachweise sowie technische Grenzen in der jeweiligen Iteration. Der Auditordner ist die historische Baseline.
