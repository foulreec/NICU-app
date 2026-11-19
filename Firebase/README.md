# Journey Home database

The Unity app now has a **View baby updates** button on Overview. It opens profiles,
separate feeding and breathing observations, their history, and matching educational
content. The panel attaches at runtime, including after a scene rebuild.

Without Firebase settings it runs as a device-local demo. Use fictional records only:
`JourneyHome.CareDemo.v1.json` and its backup are unencrypted prototype files in
`Application.persistentDataPath`. An unreadable save is preserved and further local
writes are blocked. Demo records never upload automatically.

## View the data as tables in Unity

Open **Journey Home > Database > View Tables**. The read-only window has tabs for
**Babies**, **Progress updates**, and **NICU content**, with search and full row details.
Scroll horizontally to see additional columns; select a row to inspect or copy values.

Outside Play mode, **Local demo file** shows saved demo profiles alongside the bundled
content drafts. To create records, press Play, open **View baby updates** on Overview,
and add a fictional baby. In Play mode, **Live app session** shows the current app data,
including records already loaded from Firebase if signed in. It updates automatically;
**Refresh** reloads the selected view. The viewer does not make network requests or
save changes. Cloud rows clear when the app signs out or Play mode ends.

## Connect a new Firebase project

1. Create a project in the [Firebase console](https://console.firebase.google.com/).
   Register a web app to obtain its Firebase configuration. This integration uses
   HTTPS from C# on mobile; it does not need the native Firebase Unity SDK or a web build.
2. Under **Authentication > Sign-in method**, enable **Email/Password**.
3. Create **Cloud Firestore**, using the **default database** and production rules.
   Choose its region intentionally before adding records.
4. Publish the contents of [firestore.rules](firestore.rules) in Firestore's Rules
   tab. Do this before entering any real data. Alternatively, install the Firebase
   CLI, sign in, and run `firebase deploy --only firestore --project YOUR_PROJECT_ID`
   from this folder. The included indexes exempt long content text from indexing.
5. In Unity choose **Journey Home > Database > Configure Firebase**. Enter the
   **Project ID** and **Web API Key** from Firebase project settings. Save the asset.
   Its resource path must remain `Assets/Resources/FirebaseConnectionSettings.asset`.
   These identify the app; access is enforced by authentication and rules. Never
   place service-account JSON, private keys, or an Admin SDK credential in the app.
6. Press Play, open **View baby updates > Account**, and choose **Create account**. Open **Details** to add a baby,
   choose a support status, and save an update. Check the documents in the console.
   Sign out and sign in with another account to verify the families stay separate.

Account sessions are online-only. Tokens stay in memory, refresh while the app runs,
and are cleared at sign-out; restarting requires signing in again. Cloud baby data
is held in memory and does not write to the local demo file. Requests report failure
instead of silently queueing changes. Reload online records after a connection error
to resolve a write whose response may have been lost. Observation retries within
the same session use the same ID to prevent duplicate writes.

The implementation uses the [Firebase Authentication REST API](https://firebase.google.com/docs/reference/rest/auth)
and [Firestore REST API](https://firebase.google.com/docs/firestore/use-rest-api), with
UnityWebRequest and the Newtonsoft JSON package already present in the project.

## Records

| Path | Purpose |
| --- | --- |
| Firebase Authentication | Email/password accounts; no passwords are stored in Firestore |
| `babies/{babyId}` | Nickname, developmental week, owner, authorized caregiver IDs |
| `babies/{babyId}/progress/{updateId}` | Track, state, effective time, server-recorded time, author, source |
| `nicuContent/{contentId}` | Versioned educational text, source, age limits, support-state filters, publication flag |

Feeding and breathing are independent observations, not a ranked progression. The
current state is the observation with the latest effective time; ties use recorded
time and ID. New babies begin with unknown states. Corrections append an observation
rather than editing history. A backdated update does not become current simply
because it was entered later. The current UI records observations effective now;
history displays the most recent 12 and retains all observations in storage.

Each profile can belong to multiple caregivers. Initially only its creator has access.
Adding/removing caregivers requires a trusted admin workflow; there is no invitation
screen yet. Client code cannot transfer ownership, change membership, delete history,
or mark a record clinician-confirmed. All submitted updates are parent-reported.
Clinician accounts and verified observations require a separate authenticated workflow.

Educational items match all specified conditions: age range, breathing state, and
feeding state. Empty state arrays mean any status; zero age limits mean no limit.
Unknown age only matches items without age limits. The existing developmental-stage
screen and game retain their original device-local profile and learning stars;
clinical observations never unlock worlds or establish discharge readiness.

## Add NICU content

1. Choose **Journey Home > Database > Export NICU Content Drafts** in Unity. This
   exports the existing sensory-stage information and example conversation prompts
   to `Firebase/content-drafts.json`. All exports have `published: false`.
2. With Node 22+ installed, run `npm ci` in this folder. Validate the export with
   `npm run import:drafts`; this performs no writes.
3. In a trusted admin environment, configure Google Application Default Credentials,
   set `GOOGLE_CLOUD_PROJECT` to your project ID, and run
   `node import-content.mjs content-drafts.json --write`. Imports create new
   documents only and will not overwrite existing reviewed content.
4. Have the NICU content owner review text, source, version, age bounds, and support
   filters. Record reviewer/date metadata in the admin workflow before setting
   `published: true` in the console. Mobile clients cannot publish or read drafts.

Add additional reviewed NICU content using the same document fields. Host large
videos/PDFs in suitable object storage and extend content records with their resource
references; do not put binary media inside Firestore documents. The draft exporter
includes only information currently available in this repository.

## Forest board and database movement cards

The game now includes a 30-space serpentine forest board, golden bridges forward,
lilac winding trails backward, a 1–3 die, Flow Lines, and a small educational
crossword. A puzzle break is offered between turns; solving either puzzle or
choosing **Return to the path** allows the next turn. There are no timers or lost
learning stars. The final clearing celebrates playing, not discharge readiness.
The original six learning worlds and keepsakes remain available in **Play > Learning**.

The selected baby in **View baby updates** supplies the board's age and independent
feeding/breathing context. Matching `nicuContent` is read from the current session:
published Firebase content online, clearly labeled bundled drafts in local demo
mode. The dashboard week is a fallback for the stage tip when no baby is selected.
Neither age nor a support-state change automatically moves the piece, and support
states have no hardcoded better/worse ordering.

To offer a reviewed movement card, add these optional fields to a sourced
`nicuContent/{contentId}` document using the Firebase console:

| Field | Firestore type | Meaning |
| --- | --- | --- |
| `journeySteps` | number (integer) | From `-5` to `5`; omitted or `0` means ordinary educational content |
| `journeyNote` | string | Required for nonzero movement; explain the game event in neutral language |

Use the existing `minimumWeeks`, `maximumWeeks`, `breathingStates`, and
`feedingStates` fields to configure eligibility. All conditions must match the
selected baby. Unknown ages only match unbounded age filters. `published` must be
the boolean `true`, `version` a positive integer, and the document must have an ID.
Drafts and invalid movement settings cannot move the board. Client writes remain
denied by the existing Firestore rules; no new collection or rules deployment is
needed for these optional fields.

The player sees the card title, explanation, and signed number of spaces before
choosing **Follow this journey card**. Applying a card requires an idle board and
a fresh match against the current selected baby; it moves directly, without
chaining into a bridge or trail. Each content ID/version can be used once per walk
(up to 64 cards), including after restarting the app. A new walk clears used cards.
No movement cards are bundled or published automatically: content owners must
choose and review mappings rather than infer clinical regression from a label.

The board is one shared, device-local game save, independent of baby records and
Firebase accounts. Position, turns, selected puzzle, pending break, and used public
content IDs persist alongside the existing stars and reflection. Switching babies
changes the learning context, not the saved board. Puzzle entries restart when the
app exits; the pending break can always be skipped. Clinical records and tokens
are not copied into the game save.

## Validation

Run `JourneyHome.Editor.JourneyBoardValidation.ValidateExistingScene` in Unity batch
mode against a disposable copy to check bridges, backward trails, bounds,
publication/eligibility, duplicate-card prevention, save compatibility, all eight
Flow Lines variants, crossword intersections, existing learning-world behavior,
and phone layouts. Success marker: `JOURNEY_BOARD_VALIDATION_PASSED`.

`npm test` runs eight access-rule and REST scenarios against a local Firestore emulator and
a `demo-` project ID. It needs Node 22+ and Java 21+. Tests cover account isolation,
authorized queries, membership protection, profile validation, immutable attributed
history, publication restrictions, and access by an admin-authorized second caregiver.
No live project or Firebase login is needed for these tests.

Run `JourneyHome.Editor.InfantCareValidation.ValidateExistingScene` in Unity batch
mode against a disposable project copy. It checks the original dashboard/game flow,
profile and history persistence, independent statuses, backdated records, content
matching, invalid-input handling, corrupt-save protection, and mobile UI layouts.
The success marker is `JOURNEY_CARE_DATABASE_VALIDATION_PASSED`.

This is a prototype integration, not a deployed clinical-record system. Before
identifiable infant records are used, the organization must approve the complete
service configuration, access lifecycle, retention/deletion procedures, and applicable
health-data agreements. Those requirements also apply to account authentication.
