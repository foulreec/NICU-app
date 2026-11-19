# Journey Home — Unity foundation

The app now includes **View baby updates** on Overview: multiple baby profiles,
independent feeding and breathing histories, and matching NICU learning content.
It works locally with fictional records and has a configurable Firebase connection.
See [database setup and limitations](Firebase/README.md). Existing game stars and
the dashboard's original developmental-week selection remain separate.

The game also has a 30-space forest board with bridges forward, winding trails
backward, a 1–3 die, and optional Flow Lines and educational crossword breaks.
Open **Play** to play; no scene rebuild is needed. The six
learning worlds are in **Play > Learning**. Matching age/status content can offer
reviewed movement cards; see the forest-board section in [the database guide](Firebase/README.md).

A small portrait UI foundation for a parent-facing NICU app, built with Unity
6000.6.4f1, Unity UI, TextMeshPro, and the installed Input System. The database
integration explicitly references the already installed Newtonsoft JSON package.

The app uses a calm light palette: warm ivory backgrounds, soft white cards,
muted sage controls, teal accents, and dark readable text. The shared colors
live in `Assets/Scripts/UI/ForestTheme.cs` and also cover input fields, selected
tabs/stages, the journey map, and the welcome video's controls. Use
**Journey Home > Appearance > Apply Calm Theme to Saved Scene** to update saved UI colors after editing
the palette. Scene builders also use the same palette.

The saved scene upgrades its layout automatically in Play mode:

- **Overview** shows the selected baby's recorded week, breathing and feeding
  observations, and clear **Learn** / **Play** entry points. **Learning preferences**
  holds the original device-local stage-week setting.
- **View baby updates** separates **Updates**, **History**, **Details**, and
  **Account**. Add/switch babies and edit profiles in Details; sign in through Account.
- **Learn** groups matching database topics into expandable cards and retains the
  developmental-stage information and stage browser.
- **Play** has **Path**, **Puzzles**, **Learning**, and **Journal** sections. Board
  turns open Puzzles; returning to the path never removes learning stars.
- The persistent **Overview / Learn / Play** navigation replaces the former five
  education tabs and repeated dashboard-back buttons. Placeholder destinations stay
  in the scene for future work but are not presented as finished sections.

No scene rebuild or data migration is needed. The upgrade retains scene references,
existing game progress, reflections, Firebase access rules, and baby observations.
`JourneyHome.Editor.ModernLayoutValidation.ValidateExistingScene` checks navigation,
observation/overview updates, the existing six-world flow and puzzles, and visible
touch targets/text at 320, 390, and 430 pixel phone widths in a disposable copy.

## Try it

1. Open `Assets/Scenes/JourneyHome.unity` in Unity.
2. Set the Game view to a portrait aspect ratio (for example, 390 × 844).
3. Press Play. The app opens on **Overview**. Open **Learning preferences** to enter your baby's current
   developmental week (23–52) and save it, or explore without entering a week.
   This is the week used by the care team, not the number of weeks in the NICU.
   Saving selects the matching existing age range; 41–52 uses the 36–40+ asset.
   A successful **Save week and open Play** plays the supplied nine-second Welcome
   Harbor video, then opens the game. **Skip video** opens the game immediately.
   Entering a new week and choosing either app route plays the welcome before
   opening that destination. An unchanged saved week does not replay the video
   when switching modes. Invalid input never starts playback.
4. Choose **Learn** to reach matching topics and stage information. Learn displays the personalized stage,
   encouragement, tip, and optional activity. Scroll if needed.
5. Choose **Learn about this stage** and select any of the six age ranges. Scroll through
   Touch, Hearing, Smell, Seeing, and Movement & Body Awareness.
6. Use **Back to learning**: its stage now matches your selection. **Learn about this
   stage** reopens Development with that selection. Browsing stages does not change your saved baby week.
7. Open **Play > Learning**. Choose a sky
   for how today feels, explore the personalized stage mission, and answer the
   current world's short learning prompt. A helpful answer earns one star and
   unlocks the next world. Each new star plays the supplied Journey Lantern
   celebration once, then returns to the same challenge. **Continue** can dismiss
   the animation early; the game's **Continue the journey** button opens the next
   world when you are ready. Revisit completed worlds freely without replaying
   the celebration or earning duplicate stars.
8. Explore Welcome Harbor, Breathing Peaks, Feeding Forest, Kangaroo Cove,
   Sleep & Grow Galaxy, and Home Bridge. Your little traveler and lantern move
   along the map. Keepsake badges record learning. Optional reflections support
   up to 600 characters and save when leaving the game, pausing, or choosing Save.
9. Return to **Overview** and choose **View baby updates**. Add a fictional baby,
   record independent feeding and breathing updates, and explore matching draft
   content. Add another baby in **Details** to try switching profiles. Firebase account controls
   are in **Account** after following the [database setup](Firebase/README.md).

The app uses one scene and switches panel visibility. It starts on Dashboard
each time. The saved week, learning stars, selected world, emotional weather,
and reflection use device-local PlayerPrefs under `JourneyHome.Journey.v1`.
Returning users see their saved week and continue their game. Week updates are
manual; the app does not automatically calculate age. Both modes can be opened
without a week, in which case education starts with its existing example stage.
Returning to education from Dashboard reapplies the saved week, while browsing
Development still shares the selected stage with Home during the current visit.

The game is a foundation based on the supplied *Journey Home: Game Narrative &
Gameplay Flow* overview. It implements six narrative worlds, a traveler map,
the Journey Lantern, a small learning challenge per world, a stage-based mission,
emotional weather without penalties, keepsakes, and reflection. The challenges
are simple conversation prompts, not full versions of the proposed mini-games.
There are no automatic overnight clinical updates, clinician accounts or nurse
validation, CPR training, or discharge readiness scoring. The separate baby
profile panel records parent-reported observations. Stars represent learning only.
The care team determines clinical care
and discharge readiness. There are no timers, streak penalties, or lost stars.
The prototype's local demo storage is unencrypted and should not be used as a
clinical record. The configurable Firebase connection provides online account
storage for baby profiles and observations; production use requires the separate
review described in the database guide.

## Organization

| Location | Purpose |
| --- | --- |
| `Assets/Scripts/Data/DevelopmentStage.cs` | Reusable stage ScriptableObject, including the five sensory categories |
| `Assets/Scripts/UI/HomeScreenView.cs` | Binds a stage asset to the Home UI |
| `Assets/Scripts/UI/DevelopmentScreenView.cs` | Binds six stage choices and five sensory cards, and updates Home when a stage is selected |
| `Assets/Scripts/UI/InfoCardView.cs` | Reusable card heading and body binding |
| `Assets/Scripts/UI/SafeAreaLayout.cs` | Keeps content and navigation within the device safe area |
| `Assets/Scripts/Managers/AppNavigation.cs` | Handles tab buttons and activates one panel at a time |
| `Assets/Scripts/Managers/JourneySession.cs` | Saves the profile and applies the week to existing development assets |
| `Assets/Scripts/Data/JourneyProgress.cs` | Device-local profile, learning stars, route, weather, and reflection |
| `Assets/Scripts/Data/JourneyWorld.cs` | Six editable-in-code narrative worlds and learning prompts |
| `Assets/Scripts/UI/DashboardScreenView.cs` | Week entry, returning-user summary, and education/game routes |
| `Assets/Scripts/UI/JourneyVideoPlayer.cs` | Shared video playback, aspect fitting, safe-area controls, and cleanup |
| `Assets/Scripts/UI/WelcomeVideoPlayer.cs` | Welcome video and completion routing after week entry |
| `Assets/Scripts/UI/StarCelebrationPlayer.cs` | One-time celebration for each newly earned star |
| `Assets/Resources/JourneyHome/WelcomeHarbor_9s.mp4` | Bundled welcome video; available offline in player builds |
| `Assets/Resources/JourneyHome/JourneyLantern_Celebration.mp4` | Playable version of the supplied GIF, preserving its 720 × 1280 frames and 4.42-second timing |
| `SourceArt/Animations/JourneyLantern_Preview.gif` | Original, unmodified celebration attachment |
| `Assets/Scripts/UI/JourneyScreenView.cs` | Learning missions, world progression, weather, keepsakes, and reflection |
| `Assets/Scripts/UI/JourneyMapGraphic.cs` | Scalable traveler, lantern, pathway, and home illustration |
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

**Journey Home → Update Dashboard and Game** upgrades only the Dashboard,
Journey, and back button in the saved scene and reconnects the existing
educational screens. The checked-in scene already includes this upgrade.
The full foundation rebuild also includes Dashboard and Journey.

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

`JourneyHome.Editor.JourneyDashboardValidation.UpdateAndValidate` upgrades the
saved scene and runs both the dashboard/game checks and educational regressions.
It covers fresh launch, week validation and range boundaries, both dashboard
routes, locked worlds, six learning steps, retries, replay without duplicate
stars, emotional weather without penalties, personalized stage missions,
reflections, storage recovery, and Dashboard/Game layouts at 320/390/430 widths.
It uses a separate test save key so your personal profile is preserved.
Successful output also includes `JOURNEY_DASHBOARD_VALIDATION_PASSED`.

`JourneyHome.Editor.JourneyWelcomeVideoValidation.ValidateExistingScene` runs
the dashboard/game checks and verifies actual video decoding with a graphics
device (omit `-nographics`). It checks valid/invalid saves, duplicate clicks,
advancing video frames, original aspect ratio, natural completion into the game,
Skip, unchanged-week routes, and preservation of game progress. It uses the
isolated validation save key. Successful output includes
`JOURNEY_WELCOME_VIDEO_VALIDATION_PASSED`.
The same entry point also decodes and plays the entire star celebration, checks
that it returns to the current world with the earned star intact, and verifies
that replaying a completed answer does not start another celebration. Successful
output includes `JOURNEY_STAR_ANIMATION_VALIDATION_PASSED`. Dashboard validation
checks celebration triggers, dismissal, and persistence for all six stars.

The welcome is created at runtime, so the existing scene and scene builders
need no additional setup. Replace the video at the same Resources path to change
the intro. Playback errors or 15 seconds without frame progress continue to the
selected destination. Playback pauses while the app is backgrounded. Check video
and audio playback, background/resume, and Skip on target phones before release.

Also preview short/tall phones in the Game view or Device Simulator, check
notches and home-indicator insets, and test touch/scroll behavior on a device
before release.
