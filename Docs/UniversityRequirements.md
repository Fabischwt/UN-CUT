# Hochschulanforderungen nach Iteration 3

Die [Auditmatrix](Audit/UniversityRequirements.md) dokumentiert den historischen Ausgangsstand. Diese Fassung berücksichtigt den [Architekturumbau](Iterations/Iteration02.md) und die [Konsolidierung mit Vorher-Nachher-Vergleich](Iterations/Iteration03.md).

| Nr. | Anforderung | Aktueller Stand |
|---|---|---|
| 1 | Skalierbare Architektur entwickeln und als strukturierten Prompt festlegen | **Größtenteils erfüllt.** Spielregeln sind vom Szenen- und UI-Code entkoppelt. JSON-Fälle verwenden denselben Regelpfad. Fallvorlage, Erweiterungsanleitung, Abhängigkeitsregeln und Diagramme sind vorhanden. UI-Bindung und alte Fallfactories bilden verbleibende Grenzen. [Architekturprompt](ArchitecturePrompt.md) |
| 2 | Komplexität reduzieren | **Für den aktiven Spielpfad erfüllt.** Vier Bestandsfälle und JSON verwenden dieselbe Falschmeldungsregel. Ein Berichtsergebnis bestimmt Publikationsstatus und Ausgang. Fortschritt wird bei der Spielaktion geprüft. Die Aufgabenliste versorgt Checkliste und Stationshinweis aus demselben Stand. Dynamische Falltexte und aufwendige Stationsansichten bleiben begründete Grenzen. [Vergleich und Tests](Iterations/Iteration03.md) |
| 3 | Textwände durch geeignete Medien reduzieren | **Teilweise erfüllt.** Der Auditbefund zu Video, Bildvergleich und textlastigen Oberflächen gilt für die Bewertung dieser Iteration fort. |
| 4 | Visuelle Präsentation mit weiteren KI-Werkzeugen verbessern | **Teilweise erfüllt.** Der Auditbefund zu Sloyd-Modellen und Platzhaltern bleibt maßgeblich. Eine visuelle Überarbeitung war hier kein Abnahmeziel. |
| 5 | Sinnvolle generative Inhalte mit Ollama | **Teilweise erfüllt.** Die Filterung des Dialogkontexts hat eine eigene Komponente. Der Laufzeitnachweis der Modellantwort im Smartphone steht aus. |
| 6 | Deterministische Orchestrierung | **Größtenteils erfüllt.** C# besitzt Freigaben, Uhr, Belege und Veröffentlichung. Das Modell verarbeitet begrenzten Kontext und liefert Dialogtext. Tests für die fachliche Trennung ergänzen den bestehenden Adapterpfad. |
| 7 | Spielerlebnis und Kernspielschleife verbessern | **Teilweise erfüllt.** Der vorhandene Spielablauf bleibt Abnahmemaßstab. Eine vollständige Spielerabnahme aller Fälle steht aus. |
| 8 | Repositorybasierte Versionsverwaltung | **Größtenteils erfüllt.** Der auditierte UVCS-Workspace ist Grundlage. Abgabe und Wiederaufbau aus einem freigegebenen Changeset bleiben separat zu belegen. |

## Ergänzung Iteration 06

Die narrative Integration ergänzt Anforderung 3 mit einem animierten, vertonten Hauptintro und bebilderten Fall-/Endsequenzen, Anforderung 4 mit fünf lokal über ComfyUI erzeugten Bildern und Anforderung 7 mit einer journalistischen Rollen- und Motivationsvermittlung. Anforderung 1 profitiert vom gemeinsamen Sequenzspieler. Die Abnahme bleibt teilweise: Video-/Soundeffektspuren, vollständige manuelle Fallabnahme und alle Ergebnisvarianten sind offen. Nachweise und Grenzen: [Iteration06](Iterations/Iteration06.md), [NarrativeDesign](NarrativeDesign.md), [Assetliste](NarrativeAssetList.md).

## Ergänzung Iterationen 07 und 08

- **Architektur und Komplexität (1, 2).** Die Scene1-Ansicht liest die bestehenden Fälle und Ermittlungsregeln über den Coordinator. Die physische Wand und ihr Fokus verwenden vorhandene Beleg-IDs und berechnen keine eigenen Ergebnisse. [Architektur](ArchitecturePrompt.md)
- **Medien und visuelle Präsentation (3, 4).** Das Fallstandbild ist Teil der physischen Belegwand. Ein lokales FLUX-Bild zeigt die Stadt im korrekt ausgerichteten Fenster. Geänderte Platzierung und Beleuchtung halten den Blick bei den Stationen. Die UI-Toolkit-Ansichten bleiben für längere Inhalte relevant. [Raum, Medien und Aufnahmen](Iterations/Iteration07.md)
- **Deterministische Orchestrierung (6).** Stationszugang, Beweisverbindungen und Bericht verwenden weiter ihre Entsprechungen im Ermittlungszustand. Bewegung, Kamera und Darstellung führen keine Ermittlungsbuchungen aus. [Interaktion und Nachweise](Iterations/Iteration08.md)
- **Spielerlebnis (7).** Erkundung in der Ich-Perspektive verbindet die Arbeitsplätze. Die Ermittlungswand bietet direkte Kartenauswahl und sichtbare Verbindungen. Lautstärkeregler trennen die Tonkanäle. Der technische Nachweis im laufenden Fall prüft Veröffentlichung und Aufschub. Eine vollständige manuelle Abnahme aller vier Fälle bleibt ausstehend. [Spielablauf und Grenzen](Iterations/Iteration08.md)
