# UN//CUT Architecture

## Current architecture

The modern implementation is under `Assets/UNCUT/Scripts`. `Uncut.UncutGame` remains the Unity-facing `MonoBehaviour` and is split across partial classes:

- `UncutGame.cs` coordinates lifecycle, case selection, time, research, evidence connections, timeline, report evaluation/publishing, and video playback.
- `UncutGame.Views.cs` builds and updates UI Toolkit screens, station views, HUD, phone, report UI, and settings.
- `UncutGame.Flow.cs` handles acts, unlocks, checklist feedback, notifications, and research summaries.
- `UncutGame.Phase2.cs` contains video framing, research mini-games, the network view, Kim error behavior, and the optional real-time clock.
- `UncutData*.cs` contains case/story/evidence data and outcome definitions.
- `Reporting/UncutReportEvaluator.cs` calculates report verdicts and scores from case data and the current report.
- `Core/UncutGameState.cs` now owns mutable state for one gameplay session.
- `AI/OllamaDialogueAdapter.cs` builds bounded discovered-state prompts for Kim and uses the existing `OllamaClient` for asynchronous dialogue. The deterministic hint remains owned by `UncutGame`; Ollama does not change game state.
- `Interaction/UncutInteractable.cs` declares one physical station and its display label.
- `Interaction/UncutInteractionSystem.cs` raycasts against a dedicated physics layer, avoids consuming clicks over interactive UI Toolkit controls, and forwards station interactions to `UncutGame`.

The partial classes share private coordinator members. The split is organizational; it is not a set of independent services. `UncutGame` coordinates state changes and invokes UI, video, audio, messaging, and story effects.

## Extracted GameState responsibilities

`UncutGameState` is a non-`MonoBehaviour` state container. It has no Unity UI Toolkit, scene-object, rendering, audio, or Ollama dependencies. It stores:

- Actions and progress: remaining actions, evidence, research, correct/incorrect connection streaks, and Kim one-time flags.
- Investigation: connected evidence, timeline placements, and whether the timeline is correct.
- Session clock: elapsed minutes, deadline, and whether harm has occurred.
- Reporting: selected claim/evidence pairs and the most recently evaluated report result.
- Story progression: rumor level, story turns, feed items, and current act.
- Video-analysis progress: selected clip version/time and secured clue records.
- Publication: published state, ending key, and the events for the published outcome.
- Kim continuity: whether her error and correction have occurred.

Mutable collections are created by `Reset()` rather than shared between sessions. The constructor also calls `Reset()`, so a new state has deterministic defaults.

The class stores data only. It does not spend actions or time, unlock content, evaluate clues, publish a report, fire story events, or render anything. Those decisions remain in `UncutGame`.

### State intentionally kept in the coordinator

The coordinator retains case configuration (`CaseData C`), the selected screen/station, dialog and phone visibility, selected board cards, proof-picker and timeline-card selection, feedback strings, and UI checklist display flags.

It also retains Unity runtime objects and transient presentation state: `UIDocument`, `VideoPlayer`, `RenderTexture`, `AudioSource`, UI Toolkit elements, notification/typing schedules, animation/timer values, video frame-peek state, rectangle rendering, and audio/realtime preferences. These are not session-domain data and depend on Unity or presentation behavior.

## Dependencies

```text
Unity scene
  -> UncutGame : MonoBehaviour coordinator
       -> UncutGameState : session data and reset defaults
       -> Cases / CaseData : authored scenario configuration
       -> UncutReportEvaluator : deterministic report calculation
       -> OllamaDialogueAdapter -> existing OllamaClient : optional hint wording
       -> UI Toolkit views, VideoPlayer, audio, and flow partials
```

`UncutGameState` depends only on .NET collections and existing domain data types (`Clue`, `FeedItem`, and `ReportResult`). It does not depend on `GameObject`, `MonoBehaviour`, UI Toolkit, or the legacy implementation. `UncutGame` uses forwarding properties so existing partial-class logic reads and writes the state object's single source of truth; the old state fields were removed rather than mirrored.

## Environment and physical interactions

Scene1 contains an editable `Environment` hierarchy with prefab instances for the desk, monitor, laptop, board, timeline notebook, typewriter, phone, decorations, room shell, and lighting. Project-owned wrappers use `PFB_` names; imported FBX/GLB sources and their metadata remain unchanged. The environment's perspective camera uses the project-owned Universal Renderer asset. Board, typewriter, room shell, plant, and wall clock are explicitly named placeholders where no suitable imported model was found.

The six physical interaction targets use `UncutInteractable` with a concrete root `BoxCollider` and the `UncutInteractable` physics layer. `UncutInteractionSystem` is serialized with the Main Camera, the `UncutGame` coordinator, and a layer mask limited to that layer. It forwards monitor/laptop/board/timeline/typewriter clicks through the existing `SetTab` path and smartphone clicks through the existing phone path; station unlocks and gameplay rules remain in `UncutGame`. It skips raycasts over UI Toolkit controls. Projected station labels are visual only and do not intercept clicks. Existing UI dock interactions remain available.

`UI_StationHotspot.uxml` and `UI_EnvironmentPrompt.uxml` provide reusable projected station visuals and hover feedback. The existing Kim composer is `UI_KimChatComposer.uxml`; styling is in `USS_Uncut.uss`. Other static and dynamic gameplay panels have not been comprehensively migrated from C#-generated UI.

The model, prefab, material, and UI mapping is maintained in [AssetRegistry.md](../Assets/UNCUT/Documentation/AssetRegistry.md).

`FeedItem` and `ReportResult` are plain data types in the existing game assembly. Keeping them there avoids changing public type identity or moving unrelated models during this phase.

## Initialization and reset lifecycle

1. Unity constructs `UncutGame`; its `UncutGameState` field is initialized and reset to defaults.
2. `Awake()` resolves the `UIDocument` and prepares Unity runtime assets/services. It reads presentation preferences separately.
3. `OnEnable()` builds the UI, loads the initial case, then calls `ResetGame()`.
4. `ResetGame()` stops video and closes transient UI, calls `gameState.Reset()`, seeds the initial feed from the selected case, resets coordinator-owned UI/phone state, and delegates transient cleanup to `ResetPhase2()` and `ResetFlow()`.
5. `StartGame()` begins the session and coordinates the opening UI/story effects. Runtime actions continue to be orchestrated by `UncutGame`; `UncutGameState` does not advance itself.
6. Case changes load a new `CaseData` before `ResetGame()`, so the new session starts with that case's authored feed and the same deterministic state defaults.

The video player and its paused-frame/render state are separate from `VideoVersion`, `VideoTime`, and `VideoClues`, which represent the current analysis selection and session progress.

## Test boundary

Production scripts remain in the predefined `Assembly-CSharp` assembly. Unity test `.asmdef` assemblies cannot directly reference predefined assemblies. To avoid migrating production scripts and risking Unity assembly/serialization identities, current Edit Mode tests use reflection to invoke the real evaluator, region validator, and state reset methods. This avoids duplicate test implementations but couples those tests to the existing namespace, type names, and assembly name.

The Edit Mode suite covers evaluator scenarios, video-region overlap/boundaries, `UncutGameState` defaults/reset, dialogue prompt/output validation, and physical station-to-existing-tab routing. A Unity Editor validation also confirmed the six scene targets have colliders/interactable components on the expected layer and their camera-center rays hit their matching stations. It does not test actual mouse input in Play Mode, the complete coordinator, asynchronous Ollama timeout/fallback behavior, time-window filtering, oversized rectangles, or UI/video interaction. See [GameplayTesting.md](./GameplayTesting.md) for the current execution status and manual checklist.

## Remaining modularization phases

1. **Investigation rules (candidate next phase):** assess a small extraction for evidence connections, research costs/unlocks, timeline validation, and clock transitions. Keep `UncutGame` responsible for side effects and UI updates. Use the existing tests to define behavior before extracting.
2. **Messaging/story effects:** consider separating authored message delivery and story scheduling only after their interaction with the coordinator is covered by tests. Keep current ordering, typing, notifications, and authored fallbacks unchanged.
3. **Kim/Ollama continuation:** extend the adapter only to other Kim interactions after its async fallback, restart cancellation, and coordinator-only state boundary have been exercised in Unity.
4. **UI boundary:** continue to keep UI Toolkit views separate from domain state, but avoid rewriting the existing views without a specific functional need.

These are proposals, not implemented phases. Do not combine them with Phase 2A changes.
