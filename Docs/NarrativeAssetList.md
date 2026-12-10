# Narrative Asset List – Iteration 06

## Herkunft

Bilder: lokale ComfyUI, RTX 4060 Ti, FLUX.2 Klein 9B FP8 (distilled, nicht Base), Qwen 3 8B FP8 mixed, full_encoder_small_decoder. 1280 × 720, Euler, Flux2Scheduler, 4 Schritte, CFG 1, Seeds 2026121001 bis 2026121005. Keine API-Knoten oder Cloud-Ausführung.

Offizielle Modellquelle und Lizenz: https://huggingface.co/black-forest-labs/FLUX.2-klein-9b-fp8 – FLUX Non-Commercial License. Encoder: https://huggingface.co/Comfy-Org/Flux-2-Klein-9B ; Decoder: https://huggingface.co/black-forest-labs/FLUX.2-small-decoder . Die manuell installierten Dateien wurden durch ComfyUI erkannt; alle drei SHA-256-Werte stimmen mit den öffentlichen LFS-Metadaten der genannten Quellen überein (Docs/ModelVerification.json). Eine kommerzielle Nutzung erfordert eine eigenständige Lizenzprüfung.

## Dateien und Prompts

Alle neuen Laufzeitmedien liegen in Assets/UNCUT/Resources/UNCUT/Narrative. Die ursprünglichen PNGs liegen außerdem im lokalen ComfyUI-output. Alle fünf Bilder wurden vor Integration visuell angesehen.

1. intro-1.png, Seed 2026121001: A cinematic close shot of anonymous hands holding a smartphone on a crowded night train, blurred viral video on screen, no legible text, blue shadows and warm amber reflections, neo noir realistic graphic novel, dramatic 35mm film lighting
2. intro-2.png, Seed 2026121002: A young female investigative journalist colleague with short dark wavy hair, amber desk lamp illuminating face, blue-lit independent newsroom at night, serious empathetic expression, cinematic neo noir realistic graphic novel, no text
3. intro-3.png, Seed 2026121003: A dark independent investigative newsroom at night, rain on windows, evidence board and desks, deep blue and warm amber light, cinematic wide angle, realistic graphic novel, no readable text
4. intro-4.png, Seed 2026121004: Close-up of printed photographs, evidence files and magnifying glass on a journalist desk, rain and city lights reflected on glass, cinematic neo noir, blue and amber, realistic graphic novel, no readable text
5. intro-5.png, Seed 2026121005: Lone investigative journalist silhouetted in newsroom looking toward rainy city at dawn, hopeful warm light against deep blue shadows, cinematic neo noir realistic graphic novel, dramatic wide composition, no text

Sprachdateien voice-0.wav bis voice-4.wav: lokal mit vorhandener Windows SAPI-Stimme Microsoft Hedda Desktop, Rate 1, aus den Untertiteln in global.json erzeugt. Keine geklonte Stimme. Nutzungsrechte der Betriebssystemstimme wurden nicht unabhängig juristisch geprüft.

Der vorhandene Workflow C:/Users/fabia/Documents/comfy/UN-CUT-flux2-klein-9b.json wurde dauerhaft auf flux-2-klein-9b-fp8.safetensors umgestellt und per list_workflow_slots überprüft. Die Generierungen verwendeten dieselben expliziten Overridewerte.

Echte Spielaufnahmen: Docs/Iterations/Iteration06Screens. Diese sind per Unity Pipeline capture game_view im laufenden Editor entstanden. AgentScripts/NarrativeReview.cs enthält die gezielten Prüfaufrufe und ist außerhalb Assets; es wird nicht in das Spiel kompiliert.

