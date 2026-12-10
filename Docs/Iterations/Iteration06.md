# Iteration 06 – Narrative Integration

Stand 10.12.2026. Implementierter Zwischenstand mit dokumentierten offenen Anforderungen; keine pauschale Vollabnahme.

## Umsetzung

- 50-Sekunden-Motion-Comic mit fünf echten lokalen FLUX-Bildern, Untertiteln, deutscher lokaler Narration und UN//CUT-Titel.
- Gemeinsamer Sequenzspieler mit Zoom, Schwenk, Fades, Skip, Wiederholung und Abschlusscallback.
- Vier Fallintros aus den ursprünglichen Falldaten, Übergang zum bestehenden 3D-Büro.
- Endsequenz aus dem tatsächlich berechneten Outcome; Ergebnisregeln unverändert.
- Bestehende Aktkarten und Fristmeldungen bleiben die Gameplay-Ereignisse. Keine zusätzlichen Aktionskosten.

## Änderungen

Neue Skripte: UncutNarrativePlayer.cs, UncutGame.Narrative.cs. Coordinator: StartGame startet das Fallintro, BeginInvestigation enthält den vorherigen Spielstart. OnEnable startet das Hauptintro, Update pausiert Eingabe und Echtzeit während der Folge, OnDisable/Reset brechen sie ab. Publish startet die Outcome-Präsentation. Views ergänzen Wiederholschaltflächen. Test ergänzt UncutNarrativeTests; Stationsregression überspringt die neue Präsentation über denselben Startpfad. Neue Medien und Metadaten unter Resources/UNCUT/Narrative. Keine Szene, Prefabs oder 3D-Modelle ersetzt.

Vorherige Änderungen an Packages und ProjectSettings wurden nicht zurückgesetzt. UVCS bleibt maßgeblich; kein automatischer Checkin.

## Nachweise

- Kompilierung über Unity CLI/Pipeline erfolgreich.
- Edit Mode: 51/51 bestanden, darunter drei neue Tests für Referenzen/Dauer, einmaligen Skip und Abbruch ohne Callback.
- Play Mode: vorhandener Stationstest 1/1 bestanden (24,18 s). Er prüft die Ermittlungsmechanik nach dem Überspringen der Sequenzen.
- Praktisch im Editor: Hauptintro, Fall-01-Einstieg, Büro, Aktkarte und berechneter Aufschub-Ausgang aufgerufen und aufgenommen. Die Review-Hilfe ruft private Coordinatorfunktionen gezielt auf; das ist kein vollständiger manueller Ermittlungsdurchlauf.
- Sechs echte Game-View-Aufnahmen in Iteration06Screens. Titelshot wurde zur Aufnahme gezielt positioniert.

## Grenzen und Restarbeit

Optionale Video- und Soundfelder sind implementiert, aber noch nicht praktisch abgenommen. Akt- und Deadline-Meldungen sind konfigurierbare JSON-Inhalte und pro Sitzung entprellt. Fallintros und Enden verwenden Untertitel ohne Sprache. Die vier Fälle wurden nicht vollständig manuell durchgespielt; sämtliche Outcomevarianten wurden nicht visuell einzeln abgenommen. Automatische Tests decken nicht die Qualität oder Verständlichkeit der Narration ab. SHA-256-Abgleich aller drei Modelldateien mit offiziellen Quellen bestanden; siehe ModelVerification.json. Die Bildstil-Konsistenz ist brauchbar, aber nicht referenzkonditioniert. Diese Grenzen verhindern eine vollständige Abnahme des ursprünglichen Iterationsumfangs.

## Erleben

Scene1 im Editor starten. Das Hauptintro läuft automatisch; Escape überspringt die aktuelle Folge. Danach läuft der Fallauftakt und öffnet das Büro. Im Startbildschirm lassen sich weitere Fälle wählen und das Hauptintro wiederholen. Nach Veröffentlichung erscheint die passende Endsequenz; deren Wiederholung ist im Ergebnisbildschirm erreichbar.

## Ressourcen

Keine neuen Modelle oder Software installiert. Neue PNGs zusammen rund 8 MB, Sprachdateien rund 2 MB; Unity erzeugt zusätzliche Importcaches. Freier Speicher zuletzt rund 10,7 GiB. Keine Bereinigung fremder Dateien durchgeführt.

