# Journey Home — Unity foundation

A small portrait UI foundation for a parent-facing NICU app, built with Unity
6000.6.4f1, Unity UI, TextMeshPro, and the installed Input System. There are no new
package dependencies.

## Try it

1. Open `Assets/Scenes/JourneyHome.unity` in Unity.
2. Set the Game view to a portrait aspect ratio (for example, 390 × 844).
3. Press Play. Home displays the example stage, encouragement, a tip, and an
   optional activity. Scroll if needed.
4. Open **Development** and select any of the six age ranges. Scroll through
   Touch, Hearing, Smell, Seeing, and Movement & Body Awareness.
5. Return to **Home**: its stage now matches your selection. **Learn about this
   stage** reopens Development with that selection. Connect, Learn, and Calm
   remain placeholders.

The app uses one scene and switches panel visibility. It starts on Home each
time; it does not calculate a baby's age. Stage selection lasts during the
current Play session and is shared between Home and Development. It is not saved
between launches.

## Organization

| Location | Purpose |
| --- | --- |
| `Assets/Scripts/Data/DevelopmentStage.cs` | Reusable stage ScriptableObject, including the five sensory categories |
| `Assets/Scripts/UI/HomeScreenView.cs` | Binds a stage asset to the Home UI |
| `Assets/Scripts/UI/DevelopmentScreenView.cs` | Binds six stage choices and five sensory cards, and updates Home when a stage is selected |
| `Assets/Scripts/UI/InfoCardView.cs` | Reusable card heading and body binding |
| `Assets/Scripts/UI/SafeAreaLayout.cs` | Keeps content and navigation within the device safe area |
| `Assets/Scripts/Managers/AppNavigation.cs` | Handles tab buttons and activates one panel at a time |
| `Assets/Prefabs/UI/` | Linked card, action button, navigation button, and development-stage button prefabs |
| `Assets/ScriptableObjects/DevelopmentStages/` | Six editable stage assets containing sensory summaries and source notes |
| `Assets/Editor/` | Foundation builder and batch smoke validation; excluded from player builds |

The Canvas uses **Scale With Screen Size**, a 390 × 844 reference resolution, and
width matching. Anchors, layout groups, text preferred heights, a Home ScrollRect,
and sliced rounded backgrounds handle different phone sizes. Navigation stays
outside the scroll area at a fixed 56-unit height and does not share the content's
spare height. Its labels stay on one line. Player orientation is portrait.

## Edit or extend

Select a stage asset to edit its sensory descriptions, source note, and Home
copy in the Inspector. The screen reads these assets; the UI script contains no
stage-specific activity content. It reuses five instances of `InfoCard.prefab`.
`DevelopmentStageButton.prefab` is a variant of `ActionButton.prefab`.

The sensory text is a concise draft summary of the six supplied Portneuf Medical
Center handouts (DOC NI00083–NI00088, dated 2022–2023), which credit the SENSE
program. The summaries omit prescribed durations and frequencies and route
positioning, eye protection, and other care decisions through the baby's nurse.
The original Home encouragement/tip/activity copy remains example content.
`Is Placeholder` remains enabled to mark the copy as draft.

These summaries do not assess a baby or replace an individualized care plan.
For source context, see the [USC SENSE program](https://chan.usc.edu/nicu/sense),
which includes infant tolerance assessment and implementation guidance.

Use **Assets → Create → Journey Home → Development Stage** to create another
stage. The Development view's Inspector contains the six stage-to-button
bindings and five category-to-card bindings. Future panels can use the same
card and button prefabs and stage data.

**Journey Home → Create or Rebuild Foundation** recreates the generated scene
and UI prefabs, imports TMP Essentials if needed, and adds JourneyHome as
the first build scene. This replaces edits to those generated scene/prefab files;
it preserves existing stage assets. It leaves the original SampleScene
and template assets available.

**Journey Home → Update Development Screen** updates just the Development panel
in the saved JourneyHome scene and creates the stage button prefab if needed.
It preserves Home, navigation, the other panels, and existing card/button prefabs.
The checked-in scene already includes this update; you can open it and press Play.

## Validation

`JourneyHome.Editor.JourneyHomeFoundationValidation.BuildAndValidate` is a
batch-mode entry point. It builds and reopens the scene, enters Play mode, clicks
all five tabs and the Home learn-more button, verifies all six stage selections,
the five sensory cards for each stage, Home synchronization, and selection across
tab changes. It also checks Home and every Development stage layout and target
sizes at 320, 390, and 430 reference widths. Run it in a disposable project copy
because it rebuilds the foundation. `UpdateDevelopmentAndValidate` instead
updates and checks the Development panel in an existing scene.
Successful output includes `JOURNEY_HOME_VALIDATION_PASSED`.

Also preview short/tall phones in the Game view or Device Simulator, check
notches and home-indicator insets, and test touch/scroll behavior on a device
before release.
