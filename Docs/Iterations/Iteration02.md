# Iteration 02 – Skalierbare Softwarearchitektur

Stand 10.12.2026. Scene1 delegiert zentrale Spielregeln an eigenständige Komponenten. Neue Ermittlungsfälle mit den vorhandenen Stationen lassen sich über JSON und Medien zur Fallauswahl hinzufügen. Die vier vorhandenen Fälle verwenden weiterhin ihre bisherigen Texte, Bedingungen und Medien.

## Ausgangslage und Entscheidung

Im Audit bündelte `UncutGame` in seinen Partials Zustandsänderungen, Spielablauf und Präsentation. Ein neuer Fall erforderte eine weitere C#-Factory mit Falltexten, Referenzen und Funktionen. Iteration 1 reparierte unter anderem die Smartphone-Bindung, einen Timeline-Fehler, den regelbasierten Stationsprüfungspfad und den Abbruch von Ollama-Anfragen. Damals blieb die Abnahme wegen der Editoranbindung offen. [Architekturaudit](../Audit/SoftwareArchitecture.md) · [Iteration 01](Iteration01.md)

Die neue Struktur führt beide Inhaltsquellen auf `CaseData` zusammen. Die bestehenden Factories erhalten dabei ihre fallabhängigen Delegates für Hinweise, Überschriften und Ausgänge. Neue JSON-Fälle verwenden deklarative Werte für diese Bereiche. Die UI steuert weiterhin die Unity-spezifische Aufrufreihenfolge und stellt die Ergebnisse der Regeln dar. Der Ansatz braucht weder ein neues Laufzeitframework noch eine Änderung der Szenenverdrahtung.

## Komponenten und Abhängigkeiten

| Zuständigkeit | Geänderte oder neue Dateien |
|---|---|
| Aktwechsel, Stationsfreigabe, Uhr, Frist und Fallbudget | [UncutProgression.cs](../../Assets/UNCUT/Scripts/Core/UncutProgression.cs) wertet den vorhandenen Sitzungszustand aus und schreibt Zeitfolgen zurück. `UncutGame.Flow.cs` plant passend dazu die Titelkarten und füllt die Aufgabenliste. |
| Video und Beweise | [UncutVideoInvestigation.cs](../../Assets/UNCUT/Scripts/Gameplay/UncutVideoInvestigation.cs) prüft Zeitpunkt und Region und liefert den Markierungsstatus. [UncutEvidenceRules.cs](../../Assets/UNCUT/Scripts/Gameplay/UncutEvidenceRules.cs) verbucht Spuren und wertet Kartenpaare samt Serien aus. |
| Recherche und Timeline | [UncutResearch.cs](../../Assets/UNCUT/Scripts/Gameplay/UncutResearch.cs) prüft Verfügbarkeit, gibt neue Belege zurück und verbucht die Aktionen. [UncutTimelineRules.cs](../../Assets/UNCUT/Scripts/Gameplay/UncutTimelineRules.cs) platziert Karten und prüft die Teilreihenfolge der freigeschalteten Ereignisse. Die Slotkorrektur aus Iteration 1 liegt jetzt in dieser Komponente. |
| Bericht und Veröffentlichung | [UncutReportEvaluator.cs](../../Assets/UNCUT/Scripts/Reporting/UncutReportEvaluator.cs) bündelt Berechnung und Publikationsfolgen. Der Coordinator zeigt Feed, Auswertung und Rückmeldung. |
| Daten | [UncutCaseCatalog.cs](../../Assets/UNCUT/Scripts/Data/UncutCaseCatalog.cs) lädt die Bestandsfälle und gültige JSON-Dateien. [UncutCaseFile.cs](../../Assets/UNCUT/Scripts/Data/UncutCaseFile.cs) validiert und bindet Figuren, Belege, Medienverweise, Recherche, Timeline, Ziele und Progression. `UncutData.cs` und `UncutDataPhase2.cs` liefern die serialisierbaren Inhaltsformen. |
| Interaktion, UI und Initialisierung | `UncutInteractable.cs` definiert die Stations-ID an einer Stelle. `UncutInteractionSystem.cs` verwendet dieselbe Zuordnung und rechnet die Y-Koordinate für das UI-Picking um. `UncutGame.cs`, `UncutGame.Flow.cs`, `UncutGame.Phase2.cs` und `UncutGame.Views.cs` binden Katalog und Regeln an den vorhandenen Einstieg und die Stationsoberflächen. |
| KI | [KimDialogueContext.cs](../../Assets/UNCUT/Scripts/AI/KimDialogueContext.cs) übernimmt die bestehende Auswahl entdeckter Fakten, die Begrenzung des Verlaufs und die Erkennung von Tippanfragen. Ollama-Transport und Antwortvalidierung liegen weiterhin bei den vorhandenen Klassen. |
| Tests | `OllamaDialogueAdapterTests.cs`, `UncutGameLogicTests.cs` und `UncutGameStateTests.cs` adressieren die tatsächlich zuständigen Komponenten. [UncutCaseArchitectureTests.cs](../../Assets/UNCUT/Tests/EditMode/UncutCaseArchitectureTests.cs) prüft den Datenpfad bis zum Bericht, einen ungültigen Referenzfall und eine Timeline mit Lücke. [UncutStationInteractionPlayModeTests.cs](../../Assets/UNCUT/Tests/PlayMode/UncutStationInteractionPlayModeTests.cs) wartet bei verdeckter Station begrenzt auf eine freie Klickfläche und benennt die UI-Elemente bei anhaltender Überdeckung. |

Zu den neuen Unity-Dateien und Ordnern gehören eigene Meta-Dateien. Die Architekturregeln sind im [Architekturprompt](../ArchitecturePrompt.md) und in [AGENTS.md](../../AGENTS.md) festgehalten. Die [aktuelle Hochschuleinschätzung](../UniversityRequirements.md) liegt separat von der [Auditmatrix](../Audit/UniversityRequirements.md).

## Einen Fall ergänzen

Kopiere [CaseTemplate.json](../Examples/CaseTemplate.json) in `Assets/UNCUT/Resources/UNCUT/Cases`. Vergib eine neue Fall-ID und ersetze Figuren, Belege, Videozeitfenster, Recherchen, Timeline und Berichtsfolgen. Füge die zugehörigen Medien hinzu und prüfe, ob die Fallauswahl die Datei übernimmt. Der Architekturprompt beschreibt die Pflichtfelder, die eingebauten Startkonventionen und die optionale Interview- bzw. Bildvergleichskonfiguration. Ausgehend von der Vorlage erfordern kompatible Fälle keine Änderungen an C#, Szene oder Prefabs.

## Validierung

Der erste Edit-Mode-Lauf fand einen Importfehler der normierten Bildregion. Das Schema liest die vier Koordinaten jetzt als gewöhnliche Zahlen und erzeugt daraus ein Unity-Rechteck. Beim ersten Play-Mode-Lauf blockierte die UI-Trefferprüfung am Laptop sämtliche getesteten Colliderpunkte. Die Prüfung rechnet die Bildschirmposition jetzt in die von UI Toolkit verwendete Orientierung um. [Unity 6.3 zur Koordinatenumrechnung](https://docs.unity.com/en-us/engine/6000.3/manual/uitoolkits/uielements/uie-support-for-runtime-ui/uie-render-runtime-ui/uie-faq-event-and-input-system)

Die bereits vorhandene temporäre Unity-Prüfumgebung wurde mit `Assets`, `Packages` und `ProjectSettings` des aktuellen Arbeitsstands abgeglichen. Der erste Abgleich umfasste 808 Quelldateien. Die betroffenen Dateien und die Fallvorlage wurden vor dem Korrekturlauf erneut synchronisiert. Die Tests liefen im Batchmodus mit Unity 6000.3.25f1.

| Prüfung | Ergebnis |
|---|---|
| Unity-Kompilierung | Erfolgreich. Die Test-Assemblies wurden für die Läufe geladen. |
| Edit Mode | **43/43 bestanden.** Die bisherigen Fälle für KI-Kontext, Bericht, Markierungsregion, Stationszuordnung, UI-Ressourcen und Zustand liefen zusammen mit den drei neuen Architekturtests. |
| Play Mode | **1/1 bestanden.** Scene1 lud und der Test erreichte Monitor, Laptop, Pinnwand, Timeline, Smartphone und Schreibmaschine mit Input-System-Mausklicks auf die 3D-Stationen. Er prüfte die Laptopsperre in Akt 1, erzeugte Akt 2 und 3 über bestehende Regeln und bestätigte Smartphone-Hierarchie und Sichtbarkeit. Für Videorahmen und Teile der Recherche nutzt der Test gezielte Aufrufe, für die Stationswahl die produktive Trefferprüfung. |

## Verbleibende Grenzen und Hochschulanforderung

**Anforderung 1 ist größtenteils erfüllt.** Implementierte Regelgrenzen, ein datenbasierter Erweiterungsweg und ein strukturierter Prompt sind vorhanden. Der Coordinator bleibt für den Aufbau aller Stations-Views, einige UI-Zustände und die Reihenfolge der Rückmeldungen zuständig. `CaseData` und einige Zustandslisten sind technisch veränderbar. Die vier Bestandsfälle verwenden weiterhin C#-Factories. Die JSON-Definition erlaubt vorhandene Stationen, drei Akte und die gemeinsamen Systemrollen. Layout bei größeren Fällen, Medienpassung und vollständige Spielbarkeit eines neu verfassten Falls brauchen Editorprüfung.

Der Play-Mode-Lauf schließt den automatisierten Stationsnachweis aus Iteration 1. Offen bleiben die visuelle Abnahme des Smartphone-Layouts in Zielauflösung, die sichtbare Zustellung einer echten Ollama-Modellantwort und die integrierten Ollama-Fehlerfälle. Der Test der Fallvorlage belegt den geladenen Daten- und Regelpfad. Fallauswahl und vollständiger Spielverlauf mit einem neu verfassten JSON-Fall sowie der manuelle Durchlauf aller Bestandsfälle stehen als eigenständige Laufzeitprüfungen aus.
