# PingPong3D — PLAYROOM

![Unity 6](https://img.shields.io/badge/Unity_6-6000.6.6f1-222831?logo=unity&logoColor=white)
![C Sharp](https://img.shields.io/badge/Language-C%23-6846C7)
![URP](https://img.shields.io/badge/Rendering-URP-007D91)
![Windows x64](https://img.shields.io/badge/Build-Windows_x64-1263B5)

**ENSAM Casablanca · Unity and C# academic project**

[Controls](#6-gameplay-and-controls) · [Physics](#8-physics-system) · [Architecture](#10-software-architecture) · [Installation](#13-installation-and-execution) · [Validation](#14-testing-and-validation) · [Licensing](#17-credits-and-licensing)

> [!IMPORTANT]
> **This repository is a source edition.** A fresh clone requires 415 separately authorized files, including Unity metadata, to reproduce the complete playable game. Follow the [assembly instructions](#13-installation-and-execution) before opening Unity. Section 14 distinguishes the earlier private Windows build from temporary Unity tests and the team’s manual checks.

## 1. Project overview

PingPong3D is an interactive 3D table tennis game developed with Unity 6 and C# at ENSAM Casablanca. Two players can share a keyboard, or one player can challenge a computer opponent. Each match takes place in PLAYROOM, a neon-lit gaming lounge.

A single return illustrates how the project works. The moving racket changes the ball's direction and spin, the referee checks where it lands, and the scoreboard updates when the rally ends. The computer uses the same flight model to estimate where the next shot will arrive.

## 2. Project objectives

| Objective | Implementation |
|---|---|
| Build a complete game loop | Connect mode selection, player setup, play, pause and results in a single Unity scene. |
| Model realistic motion | Combine rigid-body contacts, gravity, bounce and spin with limits that keep rallies playable. |
| Apply object-oriented design | Separate the rules of a rally and a match from Unity components, rendering and input. |
| Design a fair computer opponent | Give the AI finite reaction time, imperfect prediction and a movement speed limit. |
| Build interactive interfaces | Make the score, next server, match point and audio controls accessible during play. |

## 3. Main features

| Area | What players can do |
|---|---|
| Local competition | Play against a second person on the same keyboard or choose Easy, Medium or Hard AI. |
| Player identity | Enter custom names that carry through to the scoreboard and results. |
| Match flow | Start with a countdown, pause, resume, restart or play a rematch. |
| Scoring | Follow live scores, service indicators and match point under the standard 11-point singles scoring system. |
| Presentation | Watch animated characters and rackets in the PLAYROOM lounge, with a winner announcement and final score for victory or defeat. |
| Sound | Play any of five songs or restore the original soundtrack. One music source prevents overlapping tracks. Adjust master, music and effects levels independently. |
| Celebration | See the winner’s name above an animated gold trophy and a burst of confetti. |

**Repository version.** This README describes GitHub’s `main` branch at [916c11f](https://github.com/benabdelmalekmanal/PingPong3D/commit/916c11fbb57befaf1fb9c893cbf82a74d132b1a1). [Pull request #5](https://github.com/benabdelmalekmanal/PingPong3D/pull/5) merged the unified audio system from `hanaa-branch` (`996136b`) into `main`.

## 4. 3D environment

The table is the visual center of the room. Cyan edge lighting separates the dark playing surface from the floor, while blue and red rackets identify the two sides. The overhead lights, net and reflective materials give the ball a visible frame of reference as it crosses the table.

A billiard table, arcade machines, television and seated spectators extend the scene beyond the playing area. Neon PLAYROOM lettering, dark wall panels and contrasting materials carry the lounge design through the background. The full composition depends on the separately installed models, characters and textures.

## 5. Technologies used

| Technology | Role |
|---|---|
| Unity 6 · `6000.6.6f1` | Scene composition, component lifecycle, physics simulation and Windows builds |
| C# | Gameplay components, rules, events and prediction algorithms |
| Universal Render Pipeline (URP) | Lighting, materials, renderer settings and volume effects |
| Unity Input System | Keyboard movement and serve actions |
| Rigidbody and colliders | Ball flight, table rebounds and racket contact |
| TextMesh Pro | Name entry, player labels, scores and result text |
| Animator | Character rig access for synchronized player and spectator motion |
| AudioSource | Background music and event-driven effects |
| Git and GitHub | Version history, source distribution and review |

Package versions are recorded in [manifest.json](Packages/manifest.json) and [packages-lock.json](Packages/packages-lock.json).

## 6. Gameplay and controls

Select **Change mode** in the main menu. For solo play, select **Change difficulty**. Choose **Play**, enter the required names and press **START MATCH**. After the countdown, check the service indicator.

| Action | Key | When to use it |
|---|---|---|
| Move Player 1 · Blue | <kbd>W</kbd> / <kbd>S</kbd> | Move along the blue end of the table. |
| Move Player 2 · Red | <kbd>↑</kbd> / <kbd>↓</kbd> | Control the red racket in local two-player mode. |
| Serve | <kbd>Space</kbd> | Start a human player's service. The computer serves automatically. |
| Music Settings | <kbd>M</kbd> | Open or close the music panel from the main menu, during play or while paused. |
| Back / Pause | <kbd>Esc</kbd> | Back out of the track list or settings first. During play, press Esc with settings closed to pause. |

**Playing tip:** Move into the incoming ball's path early. Racket motion at contact affects the return, so a moving racket can produce a different shot from a stationary one.

## 7. Game rules

The game implements the official singles scoring convention for one game and uses a simplified, computer-controlled service action.

- **Winning:** Reach at least 11 points with a lead of two. A score of 11–9 ends the game. At 11–10, play continues.
- **Service rotation:** The server changes every two points until 10–10. From deuce onward, service changes after every point.
- **Valid serve:** The ball must bounce on the server's half first and the receiver's half second. A net touch on an otherwise valid serve produces a let. The serve is replayed without a point.
- **Valid return:** Allow the incoming ball to land on your side, then return it onto the opponent's half before a second bounce.
- **Faults:** The referee checks wrong-side bounces, incomplete serves, obstruction, double bounces and missed returns. A floor contact, out-of-bounds ball or stopped ball ends the rally according to the last valid landing.

Each rally has a number. The scoring logic rejects an already scored rally, preventing repeated collision reports from adding extra points.

## 8. Physics system

[PingPongBall.cs](Assets/PingPongGameplay/PingPongBall.cs) coordinates the ball's Rigidbody, table halves, net, floor and racket colliders. The ball uses **Continuous Dynamic** collision detection during rallies to reduce missed contacts at high speed. The controller temporarily switches to discrete detection while resetting the ball and restores the rally mode for play.

Table contact redirects the ball upward. At the racket, the blade face, relative motion and brushing direction influence the outgoing velocity and angular velocity. Spin then changes the flight between impacts.

### Magnus force

The game uses a tuned cross-product model with a mass-dependent force cap.

$$
\mathbf{F}_{M} = \mathrm{ClampMagnitude}\left(k\,(\boldsymbol{\omega}\times\mathbf{v}),\;m\,a_{\max}\right)
$$

| Symbol | Meaning |
|---|---|
| $k$ | Tuned Magnus coefficient, set to `0.0000035` |
| $\boldsymbol{\omega}$ | Ball angular velocity in radians per second |
| $\mathbf{v}$ | Ball linear velocity in world space |
| $m$ | Rigidbody mass |
| $a_{\max}$ | Maximum Magnus acceleration, set to `1.25` Unity units per second squared |

The cross product gives a force perpendicular to the spin axis and direction of travel. Reversing the spin reverses the deflection. Zero spin produces zero Magnus force. The cap limits curvature on high-spin shots, and the AI uses the same force divided by mass to estimate acceleration.

## 9. Artificial intelligence

[AIPaddle.cs](Assets/PingPongGameplay/AIPaddle.cs) detects an incoming shot and predicts where the ball will cross the racket's contact plane. It advances a simulated trajectory using gravity, spin damping, Magnus acceleration and table bounce. After a reaction delay, it updates the prediction periodically and moves toward the estimated lane.

| Difficulty | Speed limit (units/s) | Reaction delay | Base prediction error (units) |
|---|---:|---:|---:|
| Easy | 1.30 | 320 ms | 0.120 |
| Medium | 1.90 | 170 ms | 0.043 |
| Hard | 2.25 | 85 ms | 0.016 |

The error value scales a random lateral offset that grows with incoming ball speed. Hard reacts sooner and aims more accurately, but still has to travel to the interception point. Between attacks, the computer can recover toward the center of the table.

## 10. Software architecture

The [gameplay directory](Assets/PingPongGameplay/) contains 17 C# scripts. The diagram follows the flow of a match. Arrows indicate calls, data requests or event notifications, as labeled. Dashed arrows show how the two settings panels share music controls and receive updates.

```mermaid
flowchart TD
    Flow[GameFlow] -->|configure mode and level| AI[AIPaddle]
    Paddle[PlayerPaddle] -->|request computer movement| AI
    AI -->|read flight and estimate acceleration| Ball[PingPongBall]
    AI -->|queue computer serve| Serve[ServeController]
    Serve -->|queue serve or reset| Ball
    Ball -->|read racket motion| Paddle
    Ball -->|report contacts| Ref[Referee]
    Ref -->|evaluate rally| Rally[RallyRules]
    Ref -->|PointAwarded| Score[MatchScore]
    Score -->|apply point| Rules[MatchRules]
    Score -->|next server or stop| Serve
    Score -->|Changed| HUD[MatchScoreHud]
    Score -->|Changed| Flow
    HUD -->|look up names| Flow
    Flow -->|screen music and countdown| Audio[AudioManager]
    Flow -->|open settings| Settings[AudioSettingsHud]
    Settings -->|adjust levels| Audio
    Settings -.->|initialize and toggle| Music[MusicSettings]
    Music -.->|playback and music volume| Audio
    Audio -.->|SettingsChanged| Music
    Audio -.->|SettingsChanged| Settings
    Flow -->|create and bind| Celebration[VictoryCelebration]
    Score -->|Changed| Celebration
```

| Script | Responsibility |
|---|---|
| `PlayerPaddle.cs` | Reads human or AI movement, constrains the racket to its lane and supplies contact motion. |
| `PingPongBall.cs` | Launches and resets the ball, applies spin forces and reports physical contacts. |
| `Referee.cs` | Maps scene colliders to table sides, checks end lines and forwards rally decisions. |
| `RallyRules.cs` | Tracks the server, last hitter, landing sequence, lets and point reasons within one rally. |
| `MatchRules.cs` | Calculates the score, service rotation, match point and winner. Rejects duplicate points. |
| `MatchScore.cs` | Receives point events, updates match rules, schedules the next server and notifies listeners. |
| `ServeController.cs` | Coordinates keyboard and computer serves, cancels queued input and relays match resets. |
| `AIPaddle.cs` | Predicts incoming shots, selects serve targets and limits movement by difficulty. |
| `GameFlow.cs` | Coordinates menus, names, countdown, play, pause and results. |
| `MatchScoreHud.cs` | Displays names, scores, server, match point and the final winner. |
| `AudioManager.cs` | Manages a single music source, fades between tracks, plays effects, saves preferences and raises `SettingsChanged`. |
| `AudioSettingsHud.cs` | Initializes the music panel and keeps the audio sliders and music toggle synchronized with `AudioManager`. |
| [MusicSettings.cs](Assets/PingPongGameplay/MusicSettings.cs) | Loads clips from `Resources/Music`, builds the track list and playback controls, and displays the current track. It delegates playback to `AudioManager`. |
| [VictoryCelebration.cs](Assets/PingPongGameplay/VictoryCelebration.cs) | Draws the trophy and confetti in the results canvas using `MaskableGraphic` and a `ParticleSystem`. Uses unscaled time and guards against duplicate celebrations. |
| `PingPongCharacter.cs` | Coordinates the player rig, hand position and racket grip. |
| `SofaSpectator.cs` | Animates seated spectators in the lounge. |
| `InspectorReferences.cs` | Checks required Inspector references during component initialization. |

## 11. User interface

| Screen | Player interaction |
|---|---|
| Main menu | Choose mode and difficulty, read **How to Play**, open **Settings** or quit. |
| Player setup | Enter one or two names of up to 20 characters. Blank or whitespace-only names disable the start action. The AI appears as **Computer**. |
| Introduction | Follow the animated **3 → 2 → 1 → GO!** countdown and audio cues. |
| Scoreboard | Track player names, scores, server and match point while the rally continues. |
| Audio settings | Toggle music and adjust master, music and effects levels. The manager stores preferences using `PlayerPrefs`. |
| Pause menu | Resume, restart the match, adjust settings, return to the main menu or quit. |
| Results | See the animated trophy, confetti and final score. `GameFlow` inserts the winning player's name into **CONGRATULATIONS, THE WINNER IS …!** Choose a rematch or **New Match** to return to player setup. |

### Music Settings

Open **Select Track** and choose **Right Now**, **Hello** (Anya May cover), **I Follow Rivers** (The Magician remix), **Hall of Fame** (instrumental) or **See You Again** (instrumental). Press **Play** to start the selection. **Now Playing** shows the active track. Use **Previous**, **Next**, **Pause**, **Resume** and **Stop** to control playback. Closing the panel leaves playback running.

Both settings panels use one music source managed by `AudioManager`. Changing either music slider updates the other through `SettingsChanged`. The percentage slider maps to the same 0–1 value as the audio settings slider. Master volume, fades and temporary volume reductions apply to the selected song. Effects retain their own level.

**Stop** disables music and **Play** enables it again. To restore the game's soundtrack, open the track list and choose **Original Music**. This clears the song override and resumes the music assigned to the current screen. Results always use their own music when enabled.

## 12. Project structure

Selected paths in the public checkout. Unity metadata and individual art files are abbreviated.

```text
PingPong3D/
├── Assets/
│   ├── PingPongScene.unity
│   ├── InputSystem_Actions.inputactions
│   ├── PingPongGameplay/
│   │   ├── Music/
│   │   ├── PingPongBall.prefab
│   │   ├── Player1_Paddle.prefab
│   │   ├── Player2_Paddle.prefab
│   │   └── … 17 C# scripts, audio clips and gameplay assets
│   ├── Resources/Music/  (five selectable MP3 files)
│   ├── PingPong3D/
│   ├── PingPongFuturiste/
│   ├── PingPongGamingLounge/
│   ├── PingPongPoolMaterials/
│   ├── PingPongRoomLighting/
│   ├── PingPongRoomMaterials/
│   └── Settings/
├── Packages/
│   ├── manifest.json
│   └── packages-lock.json
├── ProjectSettings/
│   ├── EditorBuildSettings.asset
│   └── ProjectVersion.txt
├── .gitignore
├── assemble.py
├── authorized-files.json
├── README.md
└── THIRD_PARTY_NOTICES.md
```

## 13. Installation and execution

> [!WARNING]
> Keep the public checkout closed in Unity. Assemble a **new private project** before importing it. A matching hash confirms file identity only. It does not establish permission to use or redistribute an asset.

### Prerequisites

- Unity Hub with **Unity 6000.6.6f1** and Windows build support for the tested target.
- Git, PowerShell and **Python 3.12**.
- An authorized project directory containing the exact files listed in [authorized-files.json](authorized-files.json), under their original `Assets` paths.

### Assemble the project

1. Read [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md). Obtain the matching files from your own licensed project or an authorized provider. Obtain Mixamo rights through Adobe and permission for table models, textures and imagery from their rights holders. Use the matching Unity installation for TextMesh Pro Essentials. Preserve all required `.meta` files.
2. Check the manifest before proceeding. Generic downloads can have different GUIDs, hashes or import settings. **No public source for the exact complete asset set has been established.**
3. Clone the repository and run the assembler from the checkout. Replace the two example paths. The first directory must contain `Assets`. The destination must be new, private and outside both input directories.

```powershell
git clone https://github.com/benabdelmalekmanal/PingPong3D.git
Set-Location PingPong3D
python -B assemble.py "D:\LicensedProject" "D:\PrivatePlayroom"
```

4. [assemble.py](assemble.py) verifies each external file against its SHA-256 before copying. If it reports a missing or different file, locate the authorized matching version and retry. The script copies `Assets`, `Packages` and `ProjectSettings` into the destination and restores the external files there.
5. In Unity Hub, open the **assembled destination**. Allow Package Manager to restore dependencies, open [Assets/PingPongScene.unity](Assets/PingPongScene.unity) and press **Play**.
6. For a Windows x64 build, enable only `Assets/PingPongScene.unity` in the build profile. Keep the generated data folder and DLLs with the executable. Copy `THIRD_PARTY_NOTICES.md` from the checkout beside the executable.

Keep the assembled project and binaries private until all applicable distribution rights have been cleared.

## 14. Testing and validation

**Final status.** The team completed manual playtesting and reported that all tested features worked as expected. The earlier automated checks and their limitations are documented separately below.

### Earlier publication audit — complete private project

The following results come from the publication audit of the **privately assembled project** using Unity 6000.6.6f1. The public checkout alone cannot reproduce these tests.

| Completed check | Recorded result |
|---|---|
| Scene validation | 2,247 components inspected, 370 dependencies reported and **0 broken scene component references** |
| Build configuration | `Assets/PingPongScene.unity` was the only enabled scene |
| Clean Windows x64 build | **Succeeded with 0 errors and 1 warning** |
| Windows startup | Executable launched and initialized physics and input |
| Scoring regression | Duplicate scoring rejected. Deuce and the two-point winning margin passed. |
| Player setup | Blank names rejected and custom names verified in both modes |
| Gameplay regression | Both countdowns, music clip assignment, pause and resume passed in a separate instrumented Windows player with exit code **0** |

**Validation limits.** An Editor Play Mode attempt stalled after a Unity Search indexing exception. The automated gameplay checks ran in the instrumented Windows player. The private test harness is outside this repository. TextMesh Pro reported a missing ellipsis glyph, so long labels may truncate. A static scan also flagged references in the default volume profile, renderer debug settings and default TMP sprite setting for further review.

### Later checks — temporary Unity 6000.6.5f1 copies

| Test and log | Recorded result |
|---|---|
| Standalone music panel · `PingMusicCheck6/play.log` | **PASS MUSIC PLAY MODE**. The test checked mouse and keyboard access, looping 2D playback, next and previous tracks, the saved selection, volume at 73% after closing, stop and game pause/resume. It also exercised the music pause and resume buttons. |
| Celebration · `HanaaVictoryCheck01/victory.log` | **PASS VICTORY Player1** and **PASS VICTORY Player2**. Each case checked the winner and 250 particles. Repeated score notifications did not restart the animation. Hiding the panel cleared the particles and reopening it did not replay the burst. |
| Full audio import · `HanaaFullAudio01/import.log` | **Blocked before testing**. Unity reported a read-only project folder or disk and exited with code 1. |

The automated music check covered the earlier standalone player. The celebration test checked the winner and particle behavior, leaving the on-screen name and visual presentation for manual review. These temporary runs did not produce a new Windows build result.

### Final manual validation by the team

The team confirmed the following behavior during manual playtests of the integrated features.

| Feature | What the team observed |
|---|---|
| Song selection | All five songs listed in [Music Settings](#music-settings) could be selected and played. |
| Playback controls | **Play**, **Pause**, **Resume**, **Stop**, **Previous** and **Next** all worked as expected. |
| Volume synchronization | Adjusting the music volume in either panel updated the other panel to the equivalent level. |
| Unified playback | The game soundtrack and selected songs used the same playback controls. The team heard no overlapping tracks. |
| Original soundtrack | Choosing **Original Music** restored the soundtrack for the current screen. |
| Victory celebration | The gold trophy animated, confetti appeared and the results screen displayed the winning player’s name for the match. |
| Match play | The team completed extended rallies against all three AI levels and a local two-player game. |
| Controls and presentation | Keyboard input, character movement and racket alignment worked as expected. The team also checked visual consistency. |
| Audio transitions and persistence | Music transitions and sound effect balance worked as expected. Saved audio settings were retained after relaunch. |

### Resolved issues and remaining limitations

**Resolved in playtesting.** The unified player eliminated overlapping music during the team’s tests. Both panels stayed synchronized, and switching back to the original soundtrack worked. The team also confirmed the winner’s name and celebration on screen.

**Test environment.** The earlier Unity Search stall and read-only import error affected specific test runs. The team completed manual validation, but there is no recorded rerun confirming that those two environments were repaired. The Windows build result above applies only to the earlier private project.

**Open technical findings.** The earlier TextMesh Pro ellipsis warning and static reference flags have no documented follow-up. Long labels may still truncate. Reproducing the full game still requires the separately authorized files listed in [section 13](#13-installation-and-execution).

## 15. Screenshots

No screenshots cleared for redistribution are included in this source edition. With authorized assets installed, open the main scene and use **Game** view to inspect the lounge, player setup, live scoreboard and results screen.

## 16. Academic context

Developed at **ENSAM Casablanca** as a Unity and C# academic project, PLAYROOM brings together object-oriented programming, real-time simulation, AI and interface design. For a code review, trace one point from `PingPongBall` through `Referee` and `RallyRules` to `MatchScore`. The split between rally and match logic makes it possible to examine a disputed bounce separately from the score and service rotation.

## 17. Credits and licensing

**Five selectable recordings.** The MP3 files in [Resources/Music](Assets/Resources/Music/) are separate from the original game soundtrack. Their filenames identify Akon (*Right Now*), Anya May’s cover of Adele’s *Hello*, The Magician’s remix of Lykke Li’s *I Follow Rivers*, and instrumental versions of The Script’s *Hall of Fame* and Wiz Khalifa and Charlie Puth’s *See You Again*. Redistribution rights for these recordings have **not been established**. The *Chillhouse* license below applies only to that track. Verify permissions before sharing the MP3s or builds containing them.

**Music — [Chillhouse by Frank Schroeter](https://commons.wikimedia.org/wiki/File:Chillhouse_by_Frank_Schroeter.ogg) (2023)**, originally from Filmmusic.io via Wikimedia Commons, licensed under [Creative Commons Attribution 4.0 International](https://creativecommons.org/licenses/by/4.0/). The game uses a stereo PCM loop adapted from approximately 15.072 to 135.072 seconds, with an 80 ms end blend. Retain the credit, source, license and modification notice with copies and builds. No endorsement is implied.

Project documentation identifies the other ten music and countdown clips and seven effects and lounge clips as original synthesized audio. See [third-party notices](THIRD_PARTY_NOTICES.md) for Unity packages, TextMesh Pro, the Liberation Sans OFL notice, Mixamo characters and external model and texture requirements. This repository grants no rights to separately supplied assets.

> [!CAUTION]
> **Historical exposure.** This academic snapshot excludes restricted raw assets and Oculus/Wit.ai samples. Earlier commits still contain imported assets with unresolved redistribution rights and sample client tokens of unverified ownership and validity. Removing them from the current tree does not erase them from history. Do not reuse those tokens or redistribute historical assets without permission.

## 18. Conclusion

PLAYROOM connects physical ball motion to a rule-driven match, a predictive opponent and a live interface. Its key design choice is to share the flight model between the ball and the AI while keeping rally decisions separate from match scoring.

Future work could add a fully redistributable environment for fresh clones, automated tests for longer rallies, controller support and a replay view that illustrates how spin changes a shot.

[Back to top](#pingpong3d--playroom)
