# MOD010307 Mobile Game Programming

## Microgame Programming Portfolio

**Student ID: 2420768**  
**Module:** MOD010308 Augmented Reality Development  
**Engine / Version: Unity 6.3**  
**Programming Language: C#**  
**Final Release / Tag:**   v1.0
**Final Commit:**  a8911e17fa3c65205cdf51c25d62c4963ecf7d9e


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
