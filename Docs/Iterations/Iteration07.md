# Iteration 07 – Das Büro als begehbarer Raum

## Raumaufteilung und Bildsprache

Scene1 bleibt die Einstiegsszene. Die Arbeitsplätze verteilen sich auf drei Tische desselben vorhandenen Bürotischmodells. Links stehen Videomonitor, Schreibtischlampe und Kims Smartphone. Gegenüber liegen Laptop und Chronik. An der rechten Wand hat die Schreibmaschine einen eigenen Veröffentlichungsplatz. Der Mittelgang bleibt frei und führt zur Ermittlungswand und zum Fenster. Der Aktenschrank und die Pflanze stehen seitlich. Die überzähligen Dekorationen und die alten Platzhalterbelege sind in Scene1 deaktiviert. Die zugrunde liegenden Modelle und Prefabs bleiben im Projekt.

Die niedrigere Decke und die geschlossene Vorderwand fassen den Raum ein. Eine Szenenüberschreibung schließt den Spalt neben dem Fensterrahmen. Das kühlere Fülllicht liegt tiefer, damit es den Arbeitsbereich gleichmäßiger beleuchtet. Dunkle, gedeckte Wand- und Bodenmaterialien, weiches Hauptlicht, kühles Fülllicht und die warme Schreibtischlampe trennen Orientierung und Atmosphäre. Die Szene verwendet weiterhin URP. Explizite Streuungen oder Bloom-Effekte sind für den Fensterblick nicht nötig. Das Display im bestehenden Monitor-Prefab sitzt 26 cm höher und zeigt zum Sitzplatz. Sein Material zeigt das vorhandene Fallposter mit einem dezenten Leuchten. Die schwebende Kim-Grafik und die alte Handy-LED sind aus der Erkundungsansicht ausgeblendet. Kim bleibt über das physische Smartphone und Benachrichtigungen präsent.

## Fenster und Herkunft des Stadtbilds

Die Stadtansicht sitzt auf `Office City Backdrop`, einer eigenen senkrechten Mesh-Fläche an der Rückwand. Die UVs sind auf den Fensterausschnitt zugeschnitten. Das Unlit-Material `MAT_0708_City` weist das Bild ausschließlich dieser Fläche zu. Die alte Fensterfläche ist für das Rendering deaktiviert und die Decke verwendet ein Wandmaterial. Die Ausrichtung wurde in einer Aufnahme des laufenden Spiels kontrolliert. Der Hintergrund ist eine statische Ansicht, ohne simulierte Stadt oder Regen.

`city-0708.png` (1.091.090 Byte) wurde lokal in ComfyUI mit FLUX.2 Klein 9B FP8 erzeugt. Die Modellvariante ist das bereits für Iteration 06 verwendete Klein-Modell ohne Base-Variante. Einstellungen waren 1280 × 720, Euler, Flux2Scheduler, 4 Schritte, CFG 1, Seed `2026121007`. Die Job-Ausgabe hieß `UNCUT_City_0708_00001_.png`. Der verwendete Prompt war:

> A quiet believable European city skyline seen from an upper floor office at blue hour at night, distant buildings with a few warm amber lit windows, deep blue sky, cinematic realistic neo noir, restrained colors, no people, no room interior, no foreground furniture, no text, panoramic unobstructed view, architectural photography

Der Import liegt in `Assets/UNCUT/Resources/UNCUT/Narrative/city-0708.png`. Projektexemplar und ComfyUI-Ausgabe haben denselben SHA-256-Wert `380cca1381551c7c05bce22819cd1605ea1a8779ee57b9187d462b708e3e37b2`. Zur Modelllizenz siehe die [Modellkarte von Black Forest Labs](https://huggingface.co/black-forest-labs/FLUX.2-klein-9b-fp8).

## Ton

Der prozedurale Raumton hatte hörbare Anteile aus Braunrauschen, einem 50-Hz-Brummen und einem regelmäßig wiederkehrenden hohen Tick. Die Mischung reduziert den Rauschanteil von 0,32 auf 0,025 pro Sample der Synthese. Brummen und Dauer-Tick entfallen. Die zurückhaltende Musik, Aktionsgeräusche und Erzählstimme verwenden getrennte Pegel. Die Einstellungen speichern Gesamtlautstärke, Atmosphäre/Musik, Sprache und Interaktion getrennt. Es wurden keine zusätzlichen Audio- oder Modellpakete heruntergeladen. Ein persönlicher Hörtest, ob die ursprünglich gemeldete Störung damit vollständig verschwunden ist, bleibt offen.

Die `.meta`-Dateien zu Fensterfläche, Stadtbild und neuen Materialien sind vorhanden. Ihre GUIDs wurden unter `Assets` jeweils genau einmal gefunden.

## Spielaufnahmen und Messung

Die Unity Pipeline hat die Ansichten direkt aus dem laufenden Game View aufgezeichnet. Die Kamera wurde für vergleichbare Ansichten gezielt positioniert.

| Ansicht | Aufnahme |
|---|---|
| Büro, Blick vom Eingang | [01-office.png](Iteration0708Screens/01-office.png) |
| Büro, Gegenrichtung | [02-alternative.png](Iteration0708Screens/02-alternative.png) |
| Fenster und Nachtstadt | [03-window.png](Iteration0708Screens/03-window.png) |
| Erkundung aus Augenhöhe | [04-exploration.png](Iteration0708Screens/04-exploration.png) |

Die Aufnahmen sind 1280 × 720 Pixel groß. Das ist die Ausgabegröße der Aufnahmen. Sie belegt keine Laufzeitmessung bei dieser Renderauflösung. Im Editor-Game-View mit 1920 × 1080 und unlimitierter Bildrate wurden im unbewegten Büro 3.953 Frames in 5,02 Sekunden gezählt. Das ergibt rund **788 FPS**. Die ungefähr alle 20 ms abgefragte Framezeit lag im 95. Perzentil der Stichprobe bei **1,56 ms**. Die fünf Sekunden messen eine feste Ansicht in dieser Editor-Sitzung. Sie ersetzen weder eine Messung bei Bewegung und Stationswechsel noch einen Benchmark im Standalone-Build.

Die [Arbeitsplätze, Belegwand und der Bericht](Iteration08.md) ergänzen die Bildserie auf zwölf Aufnahmen.

## Im Editor erleben

Öffne `Assets/Scenes/Scene1.unity` und starte den Play Mode. Nach Haupt- und Fallintro öffnet sich das Büro. Mit `Esc` kannst du die aktuelle Erzählsequenz überspringen. Laufe den Mittelgang entlang und wende dich nach links zum Fenster. Der [Interaktionspfad](Iteration08.md) beschreibt den Einstieg in die Arbeitsplätze und das Beweisbrett.






