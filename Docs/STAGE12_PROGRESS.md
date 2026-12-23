# Stage 12 progress: the opening cinematic

Branch: `stage-12-opening`, from `main` at aab6a81 (same as origin/main, clean tree). Status: done / partial / not done / not tested.

| ID | Task | Status | How it was tested |
|---|---|---|---|
| 1 | Skeleton: New Game flag, clock, scenes, skip, Pause, hand-over | done (placeholder scenes) | Play mode, real key events, from the main menu (`Stage12Checks`): watched to the end twice, 58 s at 1x. In each of the 6 scenes: first key shows the prompt, Esc freezes clock, camera, lids and caption, Resume with Enter does not skip, second key (Space, Enter, E) goes to 1977, keys during the year do nothing. Prompt expiry, Esc and Space in one frame, Restart Night, Main Menu, Continue (saves of 1977 and 2002), Play in Game.unity (no opening), Debug item. Night 1 state (volume, fog, sun, ambient, reflections, camera, lids, flash, audio, player) after watch, 6 skips, Restart and Continue is the same as a direct start. Sounds tested with temporary beeps: timing, loops, Pause, caption hides, skip silences. 0 errors from the game. Not tested: a Windows build, main menu keys with a gamepad or mouse |
| 2 | Office, bar and parked car | not done | |
| 3 | Road and crash | not done | |
| 4 | Dark, captions, "1977" | not done | |
| 5 | Polish: blur, sway, light, timing | not done | |
| 6 | Final checks and build | not done | |

## Decisions log
- Testing runs through `Assets/_Project/Editor/AutopilotBridge.cs`, as in Stage 11 (switched on by the git-ignored file `Logs/autopilot/enabled`). Unity is driven in the background.
- `OpeningSequence` (prefab `Prefabs/Opening/Opening`) has one clock in scaled time. Every scene (`OpeningScene`) is a pure function of time, so Pause and skip are simple. `NightManager.Start` plays it only when `GameSession.TakeOpening()` says so (set by New Game, cleared by every other load).
- The save of Night 1 is written when the opening starts, not after it: New Game cleared the save, and leaving through Main Menu must leave Continue working.
- The prompt waits 3 s. After that a key shows it again. Keys in the first 0.6 s are ignored (the Enter of New Game).
- The background monitor beep is off during the opening and comes back with Night 1.
- The year text is active in the scene from the start, so `IntroSequence.HideYear()` hides it during the opening.
- Three drinks have three separate sound fields (`drink`, `drink2`, `drink3`, the same for `glassDown`); the same clip can go in all three. The horn stays silent when it is empty (no generated horn).
- `VignetteSet`: the cue loop moved into a static `RunCues`, same code, so the opening uses it too.

## Fallbacks used

## Assets added

## Empty audio slots
On `Prefabs/Opening/Opening` (OpeningSequence, `sounds`), seconds from the start of the opening. The builder keeps clips that are assigned.
- Loops: `officeHum` 0-10, `barCrowd` 10-22, `rain` 22-47.6, `engineLoop` 27.5-47.6
- Office: `chairMove` 7.5. Bar: `drink` 11.8, `glassDown` 14, `drink2` 15.8, `glassDown2` 17.8, `drink3` 19.6, `glassDown3` 21.2
- Car: `sigh` 23.5, `engineStart` 26.5. Crash: `horn` 45, `tireScreech` 45.9, `crash` 47.6
- Dark: `screams` 49.6, `sirens` 51.6, `babyCry` 54.8 (their captions disappear when the clip is assigned)

## Notes for a resumed run
- Jacob's save before testing: `AA_LastNight`=5, `AA_LastYear`=2023 (editor). Restore it at the end with `call Stage11Finish.Save 5 2023`, delete `Logs/autopilot/enabled`, then `call Stage11Finish.Reload`.

## Next step
Task 2: replace the placeholders of scenes 1 to 3 in `Stage12OpeningBuilder` (menu Stage 12 > Build Opening). Checks: `Stage12Checks` Film, Watch, Matrix, Sounds, Snapshot, Seek, Now.
