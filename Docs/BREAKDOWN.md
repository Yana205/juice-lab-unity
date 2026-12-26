# The reward moment, frame by frame

What plays when, in milliseconds. This is the default timing in `Assets/JuiceLab/Settings/RewardSequence.asset`;
change the numbers there and the reward changes, with no code. One frame at 60 fps is 16.7 ms.

The moment has two parts. **Arrive** starts when the order is filled and ends with the chest waiting.
**Open** starts at the player's tap. Times count from the start of each part.

## Arrive (the chest appears and waits)

| Start | Length | Step | What the player sees | Layer switch |
| ---: | ---: | --- | --- | --- |
| 0 | 250 | `Dim` | The board dims so the chest owns the screen | `dimOn` |
| 0 | 380 | `ChestDrop` | The chest falls in from above, stretched tall | `squashOn` (the stretch) |
| 380 | 240 | `ChestLand` | It lands: squash and spring back, a puff of dust, a thud, a small shake | `squashOn`, `dustOn`, `shakeOn`, `soundOn` |
| 420 | 500 | `GodRays` | Rays of light fade in behind it and turn slowly | `raysOn` |
| 800 | until the tap | `Anticipation` | It rattles every 1.1 s: "tap me" | `anticipationOn` |
| 900 | until the tap | `TapPrompt` | "Tap to open" breathes under the chest | always |

The tap is accepted from 620 ms, when the chest has landed. Arrive is 920 ms long before the wait.

## Open (from the tap)

| Start | Length | Step | What the player sees | Layer switch |
| ---: | ---: | --- | --- | --- |
| 0 | 60 | `HitStop` | The game freezes for 4 frames, so the open hits harder | `hitStopOn` |
| 60 | 260 | `LidOpen` | The lid flies up and tips back; the chest stretches and settles | `squashOn` (the stretch) |
| 60 | 160 | `Flash` | A white flash that fades | `flashOn` |
| 60 | 380 | `ScreenShake` | The camera shakes, hard then soft | `shakeOn` |
| 100 | 520 | `CoinBurst` | 14 coins jump out and scatter around the chest | `coinsOn` |
| 100 | 600 | `Sparkles` | Sparkles and small coins burst out (particles) | `sparklesOn` |
| 430 | 750 | `PrizeReveal` | The prize rises out of the chest and dissolves in with a glowing edge | `dissolveOn` (off: it fades in) |
| 620 | 520 | `CoinsFly` | The coins arc to the wallet, one every 45 ms; each landing ticks and bumps the wallet | `coinsOn`, `coinArcOn` |
| 1140 | 900 | `CounterTick` | The wallet number counts up, fast then slow; light crosses the wallet coin | `counterTickOn` (off: it jumps), `shineOn` |
| 1250 | 450 | `PrizeShine` | A band of light sweeps across the prize | `shineOn` |
| 2600 | 480 | `Dismiss` | Chest, prize, rays and dim fade out; the next order is up | always |

Open is 3080 ms long. With the default 14 coins the last coin lands at 620 + 13 x 45 + 520 = 1725 ms, and the
counter stops at 2040 ms, so the player has about half a second to read the result before it leaves.

## Why these numbers

- **Anticipation before, payoff after.** The chest drops and waits; nothing is given until the player acts. The tap is the player's, the burst is the answer.
- **The hit stop is short.** 60 ms is long enough to feel and too short to notice as a pause. It comes first, so the freeze frame is the closed chest and everything after it reads as release.
- **Lid, flash and shake start together** at 60 ms: one hit, three senses (shape, light, motion). The sound starts with them.
- **Coins leave the chest before the prize shows** (100 ms against 430 ms), so the eye follows one thing at a time: burst, then prize, then coins to the wallet.
- **The counter starts when the first coin lands** (620 + 520 = 1140 ms), not when coins leave, so the number moves because coins arrived.
- **The moment is under 4 seconds** from tap to board. A reward a player sees a hundred times must not hold them; a test fails if Open grows past 4000 ms.

## The same moment with each preset

| | Flat | Subtle | Casual mobile | Over the top |
| --- | --- | --- | --- | --- |
| Squash and stretch | off | small | medium | large |
| Screen shake | off | off | 0.16 units | 0.38 units |
| Hit stop | off | off | on | on |
| Flash | off | off | 70% | 100% |
| God rays | off | faint, 10 rays | medium, 12 rays | bright, 16 rays |
| Coins to the wallet | none, the number jumps | 8 | 14 | 24 |
| Sparkles | none | 8 | 22 | 48 |
| Prize reveal | appears | dissolve, thin edge | dissolve | dissolve, wide hot edge |

The timing is the same in all four: presets change how much, the Reward Sequence changes when.
Flat, Subtle, Casual mobile and Over the top are the same four names as in the web twin, and the shared steps use the same times where the two moments match (60 ms hit stop, 260 ms lid, 160 ms flash, 380 ms shake, 520 ms scatter, 750 ms dissolve, 480 ms outro).

## Changing the timing

1. Select `Assets/JuiceLab/Settings/RewardSequence.asset`.
2. Each row is a step: its part (Arrive or Open), when it starts, how long it takes.
3. Press Play and **Juice Lab ▸ Feel Tuner ▸ Replay reward**. The asset is read again at the start of every reward, so there is nothing to reload.
4. If a timing cannot work (coins fly before they burst, a step still plays when Dismiss starts), the test `TheSequenceAsset_HasNoProblems` says which step and why.
