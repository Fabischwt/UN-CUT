# UN//CUT Asset Registry

Inventory checked 2026-12-09. Project-owned environment wrappers and materials use the `PFB_` and `MAT_` prefixes. Scene environment instances use `ENV_`; reusable UI Toolkit templates and styles use `UI_` and `USS_`.

Imported source files under `Assets/Art` are preserved in place. Their source names and importer metadata are intentionally unchanged; the standardized prefab wrapper is the editable project-facing asset. All listed project-owned renames were performed through Unity's `AssetDatabase.RenameAsset`, preserving GUIDs.

## 3D source model inventory

| Original source path | Registry name | Type / source | Prefab association and scene use | Status / missing dependencies |
|---|---|---|---|---|
| `Assets/Art/PolyHaven/metal_office_desk/metal_office_desk_2k.fbx` | `metal_office_desk_2k` | FBX, PolyHaven | `PFB_Desk_MetalOffice` → `ENV_Desk_Main` | Preserved; existing desk source retained |
| `Assets/Art/PolyHaven/classic_laptop/classic_laptop_2k.fbx` | `classic_laptop_2k` | FBX, PolyHaven | `PFB_Laptop_Research` → `ENV_Laptop_Research` | Preserved; interaction collider added to wrapper |
| `Assets/Art/SloydModels/Monitor — angular thin bezel/Monitor — angular thin bezel.glb` | `Monitor — angular thin bezel` | GLB, Sloyd | `PFB_Monitor_Main` → `ENV_Monitor_Main` | Preserved; interaction collider added to wrapper |
| `Assets/Art/FinalPolish/Innerscene/smartphone/smartphone.fbx` | `smartphone` | FBX, FinalPolish | `PFB_Smartphone_Kim` → `ENV_Smartphone_Kim` | Preserved; interaction collider added to wrapper |
| `Assets/Art/FinalPolish/Innerscene/desk_phone/desk_phone.fbx` | `desk_phone` | FBX, FinalPolish | `PFB_Phone_Desk` → `ENV_DeskPhone_Prop` | Preserved; decorative prop |
| `Assets/Art/PolyHaven/desk_lamp_arm_01/desk_lamp_arm_01_2k.fbx` | `desk_lamp_arm_01_2k` | FBX, PolyHaven | `PFB_Lamp_Desk` → `ENV_DeskLamp_Main` | Preserved |
| `Assets/Art/PolyHaven/binder_notebook/binder_notebook_2k.fbx` | `binder_notebook_2k` | FBX, PolyHaven | `PFB_Decoration_Notebook` → `ENV_Notebook_Timeline` | Preserved; used as timeline station |
| `Assets/Art/FinalPolish/PolyHaven/book_encyclopedia_set_01/book_encyclopedia_set_01_2k.fbx` | `book_encyclopedia_set_01_2k` | FBX, FinalPolish / PolyHaven | `PFB_Decoration_Books` → `ENV_Books_Reference` | Preserved |
| `Assets/Art/SloydModels/BookStack — three blank low-poly books/BookStack — three blank low-poly books.glb` | `BookStack — three blank low-poly books` | GLB, Sloyd | `PFB_Decoration_BookStack` → `ENV_BookStack_Reference` | Preserved |
| `Assets/Art/PolyHaven/office_notepads/office_notepads_2k.fbx` | `office_notepads_2k` | FBX, PolyHaven | `PFB_Decoration_OfficeNotepads` → `ENV_OfficeNotepads_Desk` | Preserved |
| `Assets/Art/PolyHaven/stationery_supplies/stationery_supplies_2k.fbx` | `stationery_supplies_2k` | FBX, PolyHaven | `PFB_Decoration_Stationery` → `ENV_Stationery_Desk` | Preserved |
| `Assets/Art/PolyHaven/drawer_cabinet/drawer_cabinet_2k.fbx` | `drawer_cabinet_2k` | FBX, PolyHaven | `PFB_Cabinet_Filing` → `ENV_FileCabinet_Prop` | Preserved |
| `Assets/Art/FinalPolish/PolyHaven/chemistry_set/chemistry_set_2k.fbx` | `chemistry_set_2k` | FBX, FinalPolish / PolyHaven | No current scene prefab | Preserved; not currently used |
| `Assets/Art/FinalPolish/PolyHaven/industrial_wall_lamp/industrial_wall_lamp_2k.fbx` | `industrial_wall_lamp_2k` | FBX, FinalPolish / PolyHaven | No current scene prefab | Preserved; not currently used |
| `Assets/Art/FinalPolish/PolyHaven/vintage_wooden_drawer_01/vintage_wooden_drawer_01_2k.fbx` | `vintage_wooden_drawer_01_2k` | FBX, FinalPolish / PolyHaven | No current scene prefab | Preserved; not currently used |
| `Assets/Art/FinalPolish/PolyHaven/worn_metal_rack/worn_metal_rack_2k.fbx` | `worn_metal_rack_2k` | FBX, FinalPolish / PolyHaven | No current scene prefab | Preserved; not currently used |
| `Assets/Art/PolyHaven/clipboard/clipboard_2k.fbx` | `clipboard_2k` | FBX, PolyHaven | No current scene prefab | Preserved; not currently used |
| `Assets/Art/PolyHaven/industrial_microscope/industrial_microscope_2k.fbx` | `industrial_microscope_2k` | FBX, PolyHaven | No current scene prefab | Preserved; not currently used |
| `Assets/Art/PolyHaven/security_camera_01/security_camera_01_2k.fbx` | `security_camera_01_2k` | FBX, PolyHaven | No current scene prefab | Preserved; not currently used |
| `Assets/Art/SloydModels/CoffeeTable — simplified tabletop and straight legs/CoffeeTable — simplified tabletop and straight legs.glb` | `CoffeeTable — simplified tabletop and straight legs` | GLB, Sloyd | No current scene prefab | Preserved; not used as a substitute for the desk |
| `Assets/Art/SloydModels/GamingMouse — angular mouse and mousepad/GamingMouse — angular mouse and mousepad.glb` | `GamingMouse — angular mouse and mousepad` | GLB, Sloyd | No current scene prefab | Preserved; not currently used |
| `Assets/Art/SloydModels/MechanicalKeyboard — reference keyboard case/MechanicalKeyboard — reference keyboard case.glb` | `MechanicalKeyboard — reference keyboard case` | GLB, Sloyd | No current scene prefab | Preserved; not a typewriter substitute |
| `Assets/Art/SloydModels/PenHolder — grounded cup/PenHolder — grounded cup.glb` | `PenHolder — grounded cup` | GLB, Sloyd | No current scene prefab | Preserved; not currently used |
| `Assets/Art/SloydModels/PictureFrame — holes fixed/PictureFrame — holes fixed.glb` | `PictureFrame — holes fixed` | GLB, Sloyd | No current scene prefab | Preserved; not currently used |
| `Assets/Art/SloydModels/Smartphone — clean single phone body/Smartphone — clean single phone body.glb` | `Smartphone — clean single phone body` | GLB, Sloyd | No current scene prefab | Preserved; current phone wrapper uses the FinalPolish FBX |
| `Assets/Art/SloydModels/TableLamp — clean geometric lamp/TableLamp — clean geometric lamp.glb` | `TableLamp — clean geometric lamp` | GLB, Sloyd | No current scene prefab | Preserved; current desk lamp uses the PolyHaven FBX |

## Project-owned prefab inventory

| Standardized prefab | Category | Scene object | Source / role |
|---|---|---|---|
| `PFB_Desk_MetalOffice` | Furniture | `ENV_Desk_Main` | Retained imported desk model |
| `PFB_Monitor_Main` | Electronics | `ENV_Monitor_Main` | Imported GLB plus display surface; raycast interactable |
| `PFB_Laptop_Research` | Electronics | `ENV_Laptop_Research` | Imported FBX; raycast interactable |
| `PFB_Smartphone_Kim` | Electronics | `ENV_Smartphone_Kim` | Imported FBX; raycast interactable |
| `PFB_Phone_Desk` | Electronics | `ENV_DeskPhone_Prop` | Imported FBX prop |
| `PFB_PLACEHOLDER_InvestigationBoard` | Architecture | `ENV_InvestigationBoard_Placeholder` | Primitive placeholder; raycast interactable |
| `PFB_PLACEHOLDER_Typewriter` | Electronics | `ENV_Typewriter_Placeholder` | Primitive placeholder; raycast interactable |
| `PFB_PLACEHOLDER_RoomShell` | Architecture | `ENV_RoomShell_Placeholder` | Primitive room and window geometry |
| `PFB_Cabinet_Filing` | Furniture | `ENV_FileCabinet_Prop` | Imported cabinet model |
| `PFB_Lamp_Desk` | Decorations | `ENV_DeskLamp_Main` | Imported lamp model |
| `PFB_Decoration_Notebook` | Decorations | `ENV_Notebook_Timeline` | Imported notebook; timeline interaction |
| `PFB_Decoration_Books` | Decorations | `ENV_Books_Reference` | Imported books |
| `PFB_Decoration_BookStack` | Decorations | `ENV_BookStack_Reference` | Imported GLB book stack |
| `PFB_Decoration_OfficeNotepads` | Decorations | `ENV_OfficeNotepads_Desk` | Imported notepads |
| `PFB_Decoration_Stationery` | Decorations | `ENV_Stationery_Desk` | Imported stationery |
| `PFB_PLACEHOLDER_Plant` | Decorations | `ENV_Plant_Placeholder` | Primitive placeholder |
| `PFB_PLACEHOLDER_WallClock` | Decorations | `ENV_WallClock_Placeholder` | Primitive placeholder |

All listed prefab and material wrapper names were changed in Unity through `AssetDatabase.RenameAsset`; prefab instances and component references remain GUID-based. Existing nested FBX/GLB transform names were not renamed.

## Materials and reusable UI assets

| Original asset name | Standardized name | Type | Scene / prefab use |
|---|---|---|---|
| `Environment_Cork.mat` | `MAT_Cork.mat` | Material | Placeholder investigation board |
| `Environment_Floor.mat` | `MAT_Floor.mat` | Material | Placeholder room shell |
| `Environment_MonitorCasing.mat` | `MAT_MonitorCasing.mat` | Material | Monitor wrapper |
| `Environment_Paper.mat` | `MAT_Paper.mat` | Material | Placeholder room and props |
| `Environment_RedString.mat` | `MAT_RedString.mat` | Material | Placeholder investigation board |
| `Environment_Screen.mat` | `MAT_Screen.mat` | Material | Monitor display surface |
| `Environment_Trim.mat` | `MAT_Trim.mat` | Material | Placeholder room shell |
| `Environment_Wall.mat` | `MAT_Wall.mat` | Material | Placeholder room shell |
| `Environment_Window.mat` | `MAT_Window.mat` | Material | Placeholder room shell |
| `Environment_Wood.mat` | `MAT_Wood.mat` | Material | Placeholder room and furniture |
| `EnvironmentUniversalRenderer.asset` | `ENV_UniversalRenderer.asset` | URP Renderer asset | Scene1 camera renderer |
| `KimChatInput.uxml` | `UI_KimChatComposer.uxml` | UXML | Existing smartphone chat composer |
| — | `UI_StationHotspot.uxml` | UXML template | Projected, non-interactive station labels |
| — | `UI_EnvironmentPrompt.uxml` | UXML template | Contextual raycast hover feedback |
| `Uncut.uss` | `USS_Uncut.uss` | USS stylesheet | Main UI Toolkit presentation |

Case posters and textures remain under `Assets/UNCUT/Resources/UNCUT` and the imported source asset directories; they were not renamed. Source textures and materials belonging to third-party model hierarchies are preserved.

## Missing matching models and dependencies

- No suitable imported 3D investigation-board model or typewriter model is present. The scene uses clearly named placeholder prefabs instead; the mechanical keyboard is deliberately not treated as a typewriter.
- The room shell, plant, and wall clock are primitive placeholders pending final art.
- Additional imported models are inventoried above and remain unused where there is no suitable gameplay/environment mapping.
- Unity source references are retained through GUIDs; no source FBX/GLB internal meshes, materials, animation names, or `.meta` files were renamed.
