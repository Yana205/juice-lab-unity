# Architecture

How the code is split, which part may use which, and the rules that keep it easy to touch.
The same house rules as Match Hatch, so someone who knows one project finds their way in the other.

## The modules

Each box is a folder with its own assembly definition. An arrow means "uses". Arrows only point down:
a module never uses one above it, and `ArchitectureTests` fails the build if one does.

```mermaid
flowchart TD
    App["App<br/>GameManager: runs the scene"]
    UI["UI<br/>CoinsSign, OrderSign, TapSign,<br/>ReplayButton, PerfSign"]
    Reward["Reward<br/>RewardDirector, ChestView,<br/>PrizeView, Payout"]
    Board["Board<br/>BoardView, ItemView, DragInput"]
    Audio["Audio<br/>AudioManager, SynthClips"]
    Vfx["Vfx<br/>Particles, DissolveSprite,<br/>ShineSweep, GodRays, UiShine"]
    Feel["Feel<br/>ScreenShake, HitStop, Squash"]
    Data["Data<br/>FeelSettings, FeelPreset, RewardSequence,<br/>ArtTheme, PerfBudget, GameRules"]
    Common["Common<br/>Tween, Pool, SafeArea,<br/>CameraFit, SortOrder"]
    Core["Core (plain C#, no Unity)<br/>MergeBoard, GameSession, RewardTimeline,<br/>Easing, JuiceMath, ParticleBudget"]

    App --> UI
    App --> Reward
    App --> Board
    App --> Audio
    Reward --> Audio
    Reward --> Vfx
    Reward --> Feel
    UI --> Vfx
    UI --> Feel
    Board --> Feel
    Feel --> Data
    Vfx --> Data
    Audio --> Data
    Feel --> Common
    Vfx --> Common
    Data --> Core
    Common --> Core
```

Arrows that follow from others are left out (everything can use Common, Data and Core).
`Editor` (the tools and the scene builder) and `Tests` sit outside this picture: they may use everything, and nothing uses them.

| Module | What it is for | May use |
| --- | --- | --- |
| `Core` | The rules and the maths. Plain C#, compiled with no reference to UnityEngine. | nothing |
| `Common` | Small helpers every module needs: tweens, a pool, the safe area, the camera fit, the draw order. | Core |
| `Data` | The ScriptableObjects. Every tunable number lives here. | Core |
| `Feel` | Juice that is not tied to one object: shake, hit stop, squash and stretch. | Core, Common, Data |
| `Vfx` | Particles and the scripts that drive the shaders. | Core, Common, Data |
| `Audio` | Sounds made in code, and the manager that plays them. | Core, Common, Data |
| `Board` | The merge board on screen, and the finger. | up to Feel |
| `Reward` | The reward moment: the director and the things it moves. | up to Audio |
| `UI` | The signs and buttons on the HUD. | up to Vfx |
| `App` | `GameManager`. The only script that knows all the others. | everything |

## The rules

1. **Rules live in Core, in plain C#.** `MergeBoard` and `GameSession` decide what a drag does; `RewardTimeline` decides which step is due. No `UnityEngine`, no frame, no scene. That is why they can be tested in milliseconds and why the same seed always gives the same game.
2. **Views never decide.** `BoardView` and `ChestView` only show what they are told. `GameManager` asks Core what happened and passes the answer on.
3. **One-way dependencies.** A module uses only modules below it (the table above). Each has its own asmdef, so a wrong `using` does not compile, and a test checks the list.
4. **No magic numbers in MonoBehaviours.** "How much" is in `FeelSettings` (and its presets). "When" is in `RewardSequence`. Board and economy numbers are in `GameRules`. The budget is in `PerfBudget`. Where things stand is in the scene. A few layout constants that are not tuning (a cell's picture fills 94% of its cell) are named constants at the top of the one script that uses them.
5. **One switch per layer.** Every layer of juice has a bool ending in `On` in `FeelValues`, and it owns the values under it. The Feel Tuner builds its toggle row from that rule, so a new layer needs one new field and nothing else.
6. **Materials are shared, never copied.** Shader values that differ per object go through a `MaterialPropertyBlock` (sprites) or through the mesh (UI Images, which cannot take a property block). No script calls `renderer.material`.
7. **Nothing is created during play.** Items and flying coins come from a `Pool`. Each particle effect is one system that is told where to emit. The only allocation in the reward is the sequence being read at its start.
8. **One owner per value.** `CameraFit` owns the camera's position (the shake only writes an offset). `HitStop` owns `Time.timeScale` (the tuner's slider goes through it). `SortOrder` owns what is drawn in front of what.
9. **The scene is built by code.** `SceneBuilder` makes the art, materials, prefabs, data assets and the scene. Data assets an artist tunes are created once and never overwritten by a rebuild.
10. **Names say what, then what kind.** `CoinsSign`, `ReplayButton`, `OrderBarFill`. An object and its main script share a name. Three sections in the Hierarchy: `--- LOGIC ---`, `--- CAMERA ---`, `--- SCREEN ---`. `NamingTests` fails on a name that breaks this and says what to change.
11. **Changes made in Play are kept only on Save.** Unity keeps ScriptableObject edits made in Play, which is easy to do by accident. `FeelSnapshot` remembers the Feel Settings when Play starts and puts them back when it stops, unless Save was pressed.
12. **Comments say why.** Every class starts with what it is for in plain words. Shaders explain each step. No long dashes anywhere (a test checks that too).

## How one reward plays, end to end

```mermaid
sequenceDiagram
    participant P as Player
    participant GM as GameManager (App)
    participant S as GameSession (Core)
    participant RD as RewardDirector (Reward)
    participant T as RewardTimeline (Core)
    participant V as Views, effects, sound

    P->>GM: drags an item onto its twin
    GM->>S: Move(from, to)
    S-->>GM: Merged, Delivered, OrderCompleted
    GM->>V: merge pop, item flies to the order
    GM->>RD: Play()
    RD->>T: built from the RewardSequence asset
    loop every frame, Arrive part
        RD->>T: Due(last, now)
        T-->>RD: steps that start now
        RD->>V: one call per step (drop, land, rays, rattle)
    end
    P->>GM: taps
    GM->>RD: Tap()
    RD-->>GM: Opened
    GM->>S: ClaimReward() pays the coins
    loop every frame, Open part
        RD->>T: Due(last, now)
        RD->>V: hit stop, lid, flash, shake, coins, prize, counter
    end
    RD-->>GM: Finished
    GM->>V: next order on the sign
```

The rules pay at the tap; the number on the wallet catches up afterwards, with the coins. Juice never changes what the player earned: a test plays the reward with every preset and checks the same coins are paid.

## Where to change what

| I want to | Change | Code needed |
| --- | --- | --- |
| Retime the reward | `Settings/RewardSequence.asset` | none |
| Make a layer stronger, weaker, on or off | Feel Tuner, or `Settings/FeelSettings.asset` | none |
| Add a preset | Feel Tuner, "Save as new preset" | none |
| Swap the art | `Settings/ArtTheme.asset` | none |
| Replace a sound | Clips on `AudioManager` in the scene | none |
| Change orders, coins, board size | `Settings/GameRules.asset` | none |
| Change the budget | `Settings/PerfBudget.asset` | none |
| Add a new step to the reward | `RewardStepKind` (Core), one `case` in `RewardDirector.Run`, one line in the asset | a few lines |
| Add a new layer of juice | one bool ending in `On` plus its values in `FeelValues`, read where the effect plays | a few lines |
| Add a new rule to the board | `Core/`, with a test | yes |
