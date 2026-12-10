# UN//CUT Architecture Prompt

## Project context

UN//CUT is a Unity 6.3 investigation game using URP, Unity UI Toolkit, deterministic C# gameplay, video/audio assets, and optional local Ollama dialogue. Extend the existing project; do not rebuild it or allow generated text to control game state.

## Architecture

```text
Scene1
  Environment (editable prefab instances, materials, lights, camera)
    InteractionSystem
      Camera ray -> UncutInteractable + collider -> UncutGame
  UNCUT (UncutGame coordinator + UIDocument + OllamaDialogueAdapter)
      ├── UncutGameState (authoritative mutable session data)
      ├── deterministic case/research/evidence/report rules
      ├── UI Toolkit views (UXML templates + USS + C# data/event binding)
      └── Kim chat -> bounded discovered-state snapshot
            -> OllamaDialogueAdapter -> OllamaClient -> local Ollama
```

## Component responsibilities

- `UncutGame` coordinates player actions, validates current phase/unlocks, applies time costs, updates `UncutGameState`, and chooses deterministic hints and report results.
- `UncutGameState` owns mutable session data. It has no Unity UI, scene, audio, network, or Ollama dependencies.
- `UncutInteractable` declares a physical station; it does not implement gameplay rules.
- `UncutInteractionSystem` performs a camera raycast against the dedicated `UncutInteractable` layer, ignores interactive UI Toolkit controls, and forwards a station request to `UncutGame`.
- `UncutEnvironment` owns scene presentation references and projects station bounds for existing camera zoom and non-interactive UI labels.
- UXML owns reusable layout structure; USS owns styling; C# owns dynamic content and event/data binding. Current conversion is incremental; existing game panels still contain dynamic C# layout.
- `OllamaDialogueAdapter` builds bounded prompts, validates technical plain-text output, serializes requests, and handles timeout/cancellation.
- `OllamaClient` owns the existing asynchronous local HTTP request and reports request/response timing diagnostics.
- Ollama may only return dialogue. It cannot change evidence, research, time, scores, progression, or publication.

## Dependency and data rules

1. Gameplay state and outcomes are deterministic and remain in C#.
2. Case solutions and undiscovered evidence never enter the AI context snapshot.
3. Use only facts already discovered by the player and a bounded recent conversation history.
4. Route paid hint requests through `KimTip`; free text must not bypass paid hint or solution gates.
5. Ignore responses belonging to a reset/disabled session; do not charge a failed request.
6. Scene objects reference prefabs/components through serialized Unity references; do not rename third-party model internals or manipulate `.meta` files directly.
7. Prefer small, testable changes that preserve Scene1, existing case data, UI callbacks, and the report evaluator.

## Extension requirements

- A new station should require a prefab with an appropriate collider and `UncutInteractable` station mapping; the interaction system should remain generic.
- A new reusable static UI layout should be added as UXML and styled in USS, with C# binding only dynamic behavior.
- New AI context must be constructed from the discovered game state, not the full case database.
- Add EditMode tests for deterministic routing and state/rule changes; document manual Play Mode steps for camera, input, video, and UI integration.

## Current implementation boundary

Scene1 includes the 3D environment, serialized station anchors, reusable hotspot/prompt/chat UXML, and a dedicated layer-based raycast interaction system. Station routing and UI hit testing have code coverage; visual correctness and all physical click targets still require Play Mode verification. Some environment art remains explicitly marked as placeholder.
