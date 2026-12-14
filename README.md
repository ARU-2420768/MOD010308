# MOD010307 Mobile Game Programming

## Microgame Programming Portfolio

**Student ID: 2420768**  
**Module:** MOD010308 Augmented Reality Development  
**Engine / Version: Unity 6.3**  
**Programming Language: C#**  
**Final Release / Tag:**   v1.0
**Final Commit:**  a8911e17fa3c65205cdf51c25d62c4963ecf7d9e


A markerless Augmented Reality (AR) puzzle game built in **Unity** using **AR Foundation** (`ARSession`, `ARPlaneManager`, `ARRaycastManager`, `ARAnchorManager`—backed by **ARCore** on Android or **ARKit** on iOS depending on the target build configuration), featuring 12 puzzles across **SystemCalibration**, **SignalRelay**, and **GridReconstruction**, world-anchored interactions, and pass-and-play turn flow.

---

## Feature List (Demonstration Order)

1. **AR Session & Surface Placement (`TapToPlace.cs`)** — Detects real-world planes (`ARPlaneManager`), raycasts taps (`ARRaycastManager`), creates world anchors (`ARAnchorManager`), and locks placement (`_isModelSet = true`) so accidental taps or drags do not shift `GameSpace` mid-game.
2. **Spatial & Safety Cues (`areaBoundary`, `OffscreenTargetArrow`, `BackwardMovementWarning`)** — Guides player orientation around the play zone, points toward off-screen targets, and warns when stepping backward into potential room hazards.
3. **System Calibration & Colour Tapping (`TapToChangeColour.cs`)** — Cycles cube colour states during calibration/puzzle steps when permitted by the active state, pairing visual patterns with colours to support colour-blind accessibility.
4. **Signal Relay Sequence Mode (`SimonManager.cs`)** — Plays back target patterns, locks/unlocks player input cleanly across phases, and validates sequential player responses.
5. **Grid Reconstruction & Cube Swapping (`AnchoredCubeSwapper.cs`, `PatternShift`)** — Lets players drag and swap cubes across world-anchored slots, validates target grid completion (`MatchesTargetGrid()` / `GameManager.CheckWin()`), and prevents already-solved or trivial one-move starts via `IsSolvedLayout` and fallback scrambling.
6. **Pass-and-Play Turn Hand-Off (`StartPassAndPlayHandOff`, `ScrambleForSecondPlayer`, `PlayerManager.cs`)** — Supports taking turns around a shared spatial board and scrambling states for the second player.
7. **Level Reset & Non-Blocking UI (`RestartLevel()`, `ARRaycastTouchManager.cs`)** — Resets active puzzle state cleanly via 3D raycast or UI controls while keeping non-interactive screen text from blocking pointer raycasts.
8. **Timer Manager (`TimerManager.cs`)** — Manages game countdown to apply player pressure, game time added when completing a game successfully.
9. **Wall Bars** - If you hit the bars when passing between players there is a time penalty, also adds a haptic feedback.
10. **(`WallManager.cs`)** — Descoped - wall started to collapse when players complete puzzles.

---

## Covering the Four Learning Outcomes (`LO1`–`LO4`)

### LO1 (20%) — AR Principles
* **Markerless vs. Marker-Based Tracking:** Uses markerless surface/plane detection and world anchors rather than fixed fiducial/image markers so players can place `GameSpace` on real room surfaces without printing or aligning physical markers.
* **6DoF Pose, VIO/SLAM & Anchors:** Estimates 6DoF pose (3D translation and rotation) by fusing high-rate **IMU** motion data (accelerometer/gyroscope) with camera visual tracking (**VIO/SLAM**). `ARAnchor` instances keep placed slots and cubes aligned as the tracking map refines while the player walks around the room.
* **SDK & Provider Setup:** Built against Unity **AR Foundation** interfaces (`ARPlaneManager`, `ARRaycastManager`, `ARAnchorManager`), with **ARCore** (Android) active according to the configured XR Plug-in Management profile.

### LO2 (20%) — AR Opportunities & Challenges
* **Opportunities Beyond a Flat Screen:** Placing a physical board in room space, dragging cubes across anchored slots, handing the device over in pass-and-play, navigating around `areaBoundary` with `OffscreenTargetArrow`, and reacting to `WallManager` / `TimerManager` turn AR into a spatial experience rather than a static 2D menu.
* **Challenges & Trade-Offs:**
  * *Surface, lighting & drift:* Low-texture surfaces, poor lighting, or rapid camera movement can delay plane detection or introduce minor pose drift.
  * *Placement locking (`_isModelSet = true`):* Prevents accidental mid-game board shifts from taps or cube drags, at the cost of requiring a reset/re-placement rather than free on-the-fly moving while playing.
  * *Shuffle edge cases:* Small grids can randomly land on a solved or one-move-solved layout; `IsSolvedLayout` with fallback scrambling prevents trivial starts.
* **Planned Extensions & Credible Next Steps:**
  * *Environment occlusion:* Masking virtual cubes and walls behind real obstacles to improve depth perception and physical safety.
  * *Persistent or shared anchors:* Retaining calibrated boards or turn/session states across sessions or devices.
  * *Accessibility & room-scaling next steps:* Expanding colour-blind pattern support alongside adaptive play-area/grid scaling for tighter spaces; potential **haptic and audio feedback** were considered for accessibility and state reinforcement, but **descoped** from the current build.

### LO3 (35%) — Implementation & Code Organisation
* **Core Scripts & Responsibilities:**
  * `TapToPlace.cs` — Plane raycasting, anchor creation, and `_isModelSet` placement lock.
  * `AnchoredCubeSwapper.cs` — World-anchored slot dragging/swapping, `StartPassAndPlayHandOff`, `ScrambleForSecondPlayer`, and `IsSolvedLayout` checks.
  * `SimonManager.cs` & `TapToChangeColour.cs` — Sequence playback, input checks, and colour state cycling (with pattern differentiation for colour blindness).
  * `GameManager.cs`, `PlayerManager.cs`, `WallManager.cs`, `TimerManager.cs` — Win checking (`MatchesTargetGrid()`), player turn/phase state, walls, and timers.
  * `ARRaycastTouchManager.cs` — Touch/raycast interaction handling and `RestartLevel()` reset flow.
* **Code Structure & Testing:** Modular scripts separate surface placement, puzzle mechanics, turn/win state, and spatial cues so individual puzzles or reset paths can be inspected and extended independently. Device testing focused on placement stability, pass-and-play hand-offs, `PatternShift` win/swap checks, `IsSolvedLayout` shuffle behaviour, non-blocking UI raycasts, and `RestartLevel()`.

### LO4 (25%) — User-Centred Design & Playtest Decisions
* **Onboarding, Readability, Accessibility & Comfort:** Designed for players to locate a suitable surface, place `GameSpace`, read instructions/prompts without raycast interference, distinguish colour states using patterns for colour blindness, and move safely around the play zone (`areaBoundary`, `OffscreenTargetArrow`, `BackwardMovementWarning`) while managing room space, viewing angles, and device hold duration.
* **Changes After Playtest, Descoped Features & Feedback Not Adopted:**
  * *Adopted fixes & accessibility:* Locked placement after anchoring (`_isModelSet = true`), separated non-interactive UI text from raycast blocking, guarded against trivial/solved shuffles (`IsSolvedLayout`), fixed `PatternShift` swap/win validation, wired `RestartLevel()`, and paired patterns with colours for colour-blind accessibility.
  * *Descoped / feedback not adopted:* **Haptic and audio feedback** for accessibility/feedback were **descoped** to keep scope focused and reliable; heavy extensions (environment occlusion and persistent/shared anchors) or broad layout overhauls outside the core prototype scope were deferred as future work where locking/resetting and spatial cues already addressed immediate risks.

---

## Demonstration Notes, Gaps & Fallback

* **Items to Explain During Demo (Gaps / Nuances):**
  * Why `_isModelSet = true` locks placement and how `RestartLevel()`, `areaBoundary`, and `OffscreenTargetArrow` support recovery and orientation.
  * How `IsSolvedLayout` and fallback scrambling prevent solved/one-move starts and how `PatternShift` and raycast blocking were fixed.
  * How patterns support colour-blind accessibility, why **haptic and audio feedback** were **descoped**, and how AI tools were used during development and reviewed in code/on device.
  * Descoped - as not ready in time for demonstration - Use `RestartLevel()`, re-place in a better-lit/textured spot, or switch to a prepared second device if available.
  * Explain what is happening in tracking/pose terms (lighting, surface texture, tracking state, or hardware behaviour).
 
* 

# AI Use Declaration

---

## 1. Overview of AI Use
Artificial Intelligence (AI) tools were used as a development and study aid during the creation of this prototype and preparation for the demonstration/submission. All architectural decisions, Unity scene/Inspector configuration, testing, debugging, and final verification were carried out by me, and I take full responsibility for the submitted work.

---

## 2. Where and How AI Was Used

Visual / UI Assets

- **AI-Generated Directional Arrow (Assets\Sprites\AI_Arrow):** An AI image-generation tool was used to generate the 2D directional arrow graphic used as a UI sprite for the off-screen target indicator (OffscreenTargetArrow).

- **Human Oversight:** Imported into Unity, configured as a Sprite (2D and UI) asset, assigned to the Canvas HUD Image, and calibrated in-scene (angleOffset, screen-edge padding, and target tracking toward Wall).


### Code Support & Refactoring
- **Purpose:** Assisting with Unity C# scripting, gameplay state handling, spatial/interaction helpers, and code organisation across `Assets\Scripts` (such as `GameManager.cs`, `PlayerManager.cs`, `AnchoredCubeSwapper.cs`, `ARRaycastTouchManager.cs`, `TapToPlace.cs`, `PuzzleCube.cs`, and supporting enums/feedback classes).
- **Human Oversight:** All scripts were integrated into the Unity project, inspected, tuned with project-specific parameters, and tested in the editor/on target hardware.

### Formative Feedback Review & Demo Preparation
- **Purpose:** Reviewing Week 10 formative feedback against Learning Outcomes (LO1–LO4) to structure talking points, identify gaps in `MUST` / `SHOULD` criteria, and plan pre-submission checks.
- **Human Oversight:** All claims about placement, scale, readability, safety, tracking limitations, and design rationale were checked against the actual prototype behaviour and my own design choices.

### Utility / Tooling Scripts
- **Purpose:** Generating helper scripts/documentation (such as collating Unity `.cs` files for review and drafting this declaration).
- **Human Oversight:** Reviewed before use to ensure no unintended files or sensitive data were included.

---

## 3. What Was Not Generated Autonomously by AI
- Game concept, puzzle modes (*System Calibration*, *Signal Relay*, *Grid Reconstruction*), and level/scriptable object design (`PuzzleDefinition`).
- Physical space setup, AR plane/anchor testing, pass-and-play turn flow, and live demonstration execution.
- Final verification that the tagged repository commit and build match the demonstrated version.

---

## 4. Academic Integrity & Verification Note
- AI outputs were treated as suggestions/drafts rather than authoritative ground truth.
- Any potential edge cases, unused helper methods, or scene reference dependencies were reviewed during testing so the submitted build reflects a working, verifiable prototype.
