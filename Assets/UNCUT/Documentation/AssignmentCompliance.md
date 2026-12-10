# University Assignment Compliance

Status checked 2026-12-09. **Implemented** describes source/asset presence; **verified** is limited to the specific build, automated test, or Play Mode checks listed. Do not treat compilation as runtime validation.

| Requirement | Implemented functionality | Evidence / demonstration | Status and remaining limitation |
|---|---|---|---|
| 1. Scalable software architecture | `UncutGame` coordinator, `UncutGameState`, report evaluator, adapter/client split, prefab environment, reusable interaction component | `Docs/Architecture.md`; `Scripts/Core/UncutGameState.cs`; `Scripts/Interaction/` | Partial: many gameplay/UI views remain in large partial `UncutGame` files |
| 2. Structured architecture prompt | Component responsibilities, dependency rules, ownership, extension and testing rules documented | `Assets/UNCUT/Documentation/ArchitecturePrompt.md` | Implemented as documentation; maintain it as the architecture evolves |
| 3. Reduced complexity | Reusable prefabs, named resources, generic station routing; no new framework | `AssetRegistry.md`; `PFB_` prefabs; `UncutInteractionSystem.cs` | Partial: legacy/dormant Painter2D code and dynamically built screens remain |
| 4. Reduced wall of text | Existing task checklist, progress, evidence counts, concise Kim responses and notification UI | `Scripts/UncutGame.Flow.cs`; `Scripts/UncutGame.Views.cs` | Existing presentation preserved; no comprehensive iconography redesign in this phase |
| 5. Audio, video and image integration | Unity VideoPlayer, imported evidence/poster imagery, existing audio/synth feedback, monitor texture target | `Scripts/UncutGame.cs`; `Scripts/UncutEnvironment.cs`; case resources | Existing paths retained; individual media paths and sound settings still need manual Play Mode coverage |
| 6. Improved visual presentation | Perspective 3D Scene1, editable prefabs, URP renderer, hover outline and contextual interaction prompt | `Assets/Scenes/Scene1.unity`; `Environment/`; `USS_Uncut.uss` | Scene rendered in prior Play Mode check; latest interaction prompt and physical collider behavior not yet visually verified |
| 7. Generic LLM-generated content with Ollama | Existing asynchronous local Ollama integration; discovered-state context, bounded conversation, technical response checks, request timing diagnostics | `Scripts/AI/OllamaDialogueAdapter.cs`; `Assets/Scripts/OllamaClient.cs`; Kim chat UI | Preserved; no live Ollama response or latency benchmark was run for this change |
| 8. Deterministic orchestration | C# selects paid hint, validates progression, applies costs, and ignores stale requests; AI returns dialogue only | `Scripts/UncutGame.cs`; `Scripts/Core/UncutGameState.cs`; `Scripts/AI/OllamaDialogueAdapter.cs` | Implemented in code; preserve with regression tests |
| 9. Improved game experience and gameplay loop | Physical station raycast routing, hover prompt, existing progress checklist, transitions, notifications, and audio feedback | `Scripts/Interaction/`; `Scripts/UncutGame.Flow.cs`; `Scripts/UncutGame.Views.cs` | Code/build verified; monitor, laptop, board, timeline, typewriter, phone clicks require Play Mode demonstration |
| 10. Version control and repository-based delivery | Existing Unity Version Control project metadata and GUID-preserving Unity asset renames; no automatic commit | `.plastic/`; Unity AssetDatabase renames | No changeset/check-in created; user requested no automatic commit |

## Known asset limitations

- The investigation board and typewriter have clearly named editable placeholder prefabs because no suitable matching imported models were found. Other temporary primitive room/decor assets are marked `PLACEHOLDER_`.
- Third-party imported source model hierarchies and their metadata are preserved; standardized project-owned wrappers are used instead.
- The Asset Registry records imported 3D sources, project-owned prefabs, materials, UI resources, scene associations, and missing model mappings.

## Verification record

- `dotnet build Assembly-CSharp.csproj --no-restore`: successful before and after the interaction implementation; Unity project build is the authoritative compile check.
- Unity EditMode suite: previous run passed 30 tests before the recent interaction work. Newly added routing cases require rerun before claiming a current pass.
- Play Mode: prior check confirmed Scene1 rendered 3D geometry with the UI overlay. No current end-to-end physical-raycast station interaction check is claimed.
- Live Ollama response, audio settings, multiple aspect ratios, and all investigation/report flows still require manual verification.
