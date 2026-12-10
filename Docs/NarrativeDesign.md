# Narrative Design – Iteration 06

UN//CUT ist eine unabhängige Redaktion. Der Spieler recherchiert als investigative Journalistin oder investigativer Journalist. Kim ist die bereits bestehende KI-Kollegin; ihre Einschätzungen sind keine Belege. Öffentliche Aufmerksamkeit und Redaktionsschluss stehen gegen die Pflicht, Behauptungen zu prüfen. Die vier vorhandenen Fallfactories und alle Regeln bleiben maßgeblich.

## Ablauf

Das Hauptintro besteht aus fünf lokal erzeugten Illustrationen: virale Verbreitung im Nachtzug, Folgen eines Vorwurfs auf dem Recherchetisch, Titel im Redaktionsraum, Kim und Verantwortung vor dem Stadtpanorama. Gesamtdauer 50 Sekunden. Deutsche lokale SAPI-Narration, Untertitel, langsamer Zoom, horizontale Bewegung und Bildüberblendungen begleiten die Folge. Die neue Bildschicht liegt über dem bestehenden 3D-Spiel. Sie ersetzt keine Modelle.

Der Start führt nach dem Hauptintro in das Fallintro und anschließend in das bestehende Büro. Die Fallauswahl bleibt im bestehenden Startbildschirm verfügbar. Jeder Fall erhält drei Shots mit seiner öffentlichen Behauptung, Kims ursprünglichem Auftakt und der ursprünglichen Videoaufgabe. Alle Texte kommen aus CaseData; keine Auflösung wird ergänzt. Fall 01: Umschlag/800 Euro; Fall 02: bestehender Mensa-Fall; Fall 03: Schulhofbild; Fall 04: Fuchsclip. Die ersten beiden Bilder sind redaktionelle Rahmung, der dritte Shot verwendet das bereits bestehende Fallposter.

Veröffentlichungen spielen Titel, Untertitel und Konsequenztext des tatsächlich gewählten Outcome. Auswertungsregeln bleiben in Reporting. Die bestehenden Aktkarten und Uhrmeldungen bleiben die nicht zusätzlich blockierende Ereignisebene während der Recherche. Es gibt keine zweite Fortschrittsverwaltung.

## Architektur und Bedienung

UncutNarrativePlayer verwaltet ausschließlich Darstellung und Abschlusscallback. NarrativeSequence und NarrativeShot sind serialisierbare Inhaltsdaten. global.json ist die editierbare Hauptsequenz. Der Coordinator adaptiert CaseData und Outcome in dasselbe Sequenzformat. Neue Bilder und Texte benötigen keinen weiteren Fallcontroller.

Escape oder die Skip-Schaltfläche beendet die aktuelle Folge. Stop(false) verwirft den Callback bei Deaktivierung und Reset. Skip löst ihn höchstens einmal aus. Während einer Folge verarbeitet Update keine Spieleingaben und keine Echtzeitbuchung. Die UI-Schicht blockiert Pointer auf das Spiel. Intro-Wiederholung ist im Startbildschirm verfügbar, Ergebniswiederholung im vorhandenen Ergebnisbildschirm.

## Grenzen

Die Datenform unterstützt Bilder, lokale Sprachclips, Untertitel, Dauer und Zoom. Optionale Videodateien aus StreamingAssets und Soundeffekte aus Resources werden unterstützt; dieser optionale Pfad wurde nicht praktisch abgenommen. Pan und Fade sind pro Shot konfigurierbar. Die Fall- und Endsequenzen werden aus CaseData/Outcome abgeleitet. Eine JSON-Datei unter Narrative/<sequence-id> kann sie ohne Änderung des Coordinators ersetzen. Es gibt keine neue Charakter-Referenzbearbeitung; Kim erscheint nur in einer Illustration. Die fünf Bilder unterscheiden sich in der Stärke des Comicstils. Generierte Schrift ist dekoratives Bildrauschen und wird nicht als Beleg verwendet.

Vorhandene prozedurale Musik und Raumatmosphäre bleiben aktiv; neue Atmosphärenaufnahmen wurden nicht erzeugt. Die Hauptintro-Narration stammt aus Microsoft Hedda Desktop. Fallintros und Enden haben Untertitel, aber keine Sprachdateien. Ein vollständiger manueller Durchlauf aller vier Fälle ist nicht Teil der erreichten Nachweise.

