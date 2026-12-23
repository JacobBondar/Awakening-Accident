# Stage 12 progress: the opening cinematic

Branch: `stage-12-opening`, from `main` at aab6a81 (same as origin/main, clean tree). Status: done / partial / not done / not tested.

| ID | Task | Status | How it was tested |
|---|---|---|---|
| 1 | Skeleton: New Game flag, clock, scenes, skip, Pause, hand-over | done (placeholder scenes) | Play mode, real key events, from the main menu (`Stage12Checks`): watched to the end twice, 58 s at 1x. In each of the 6 scenes: first key shows the prompt, Esc freezes clock, camera, lids and caption, Resume with Enter does not skip, second key (Space, Enter, E) goes to 1977, keys during the year do nothing. Prompt expiry, Esc and Space in one frame, Restart Night, Main Menu, Continue (saves of 1977 and 2002), Play in Game.unity (no opening), Debug item. Night 1 state (volume, fog, sun, ambient, reflections, camera, lids, flash, audio, player) after watch, 6 skips, Restart and Continue is the same as a direct start. Sounds tested with temporary beeps: timing, loops, Pause, caption hides, skip silences. 0 errors from the game. Not tested: a Windows build, main menu keys with a gamepad or mouse |
| 2 | Office, bar and parked car | done | Play mode: stills and a strip every 0.4 s of 0-30 s looked at, fixed over 5 rounds; watched once at 1x with a shot every second. No hole in the sets, no face, hair, neck or shadow of him. Pause: hand bones stay on the same position (bar, car). `Matrix` again: 54 checks, 0 failed, Night 1 the same after every way out. Builder run many times in a row, twice without changes. Worst frame 153 ms, while the eyes are shut or at the start. No Night 7 prefab, material or mesh changed (git status). Not tested: a Windows build |
| 3 | Road and crash | done | Play mode: a strip every 0.5 s of the road and every 0.1 s of the crash looked at, one full run at 1x (58.0 s), 0 errors. Outside Play, `Stage12Checks.Clear` steps through the whole drive, eyes shut too: no car touches ours or another one, nearest ahead 1.9 m (the taxi, on purpose), beside 1.3 m, rail 0.6 m, nobody in the crossing at the hit. Pause with open eyes, in a blink and in the crash: camera, hands and clock frozen. `Matrix`: 54 checks, 0 failed. Frame times in the editor: average 8-13 ms per scene; worst 104 ms at 22.1 s, when the car park is switched on, with the eyes shut. Not tested: a Windows build |
| 4 | Dark, captions, "1977" | done | Play mode, `Stage12Checks.Handover`: the pixels of every frame from the last caption to Night 1, watched and skipped from the office, the car, the crash and the dark: 46-270 frames each, no lit pixel outside the text before the eyes open. The brightness of Night 1 opening follows the direct start. Captions hide when their clip is assigned and come back without it (`Sounds`, 9 checks) |
| 5 | Polish: blur, sway, light, timing | done | Play mode: the whole film from the menu at 1x, twice, with a shot every 0.5 s, all looked at, the second time after the last change. 58.6 s to the year, about 62 s until the eyes open in 1977. Brightness of the last 0.6 s before the hit, every 0.03 s: 44 rising without a drop to 228, then 0. After the last change: `Matrix` 54 checks, `Handover` 5 ways, `Sounds` 9 checks, `Clear`: 0 failed, 0 errors. Frame times: average 7-12 ms per scene, worst 30 ms (was 104). Not tested: a Windows build |
| 6 | Final checks and build | done | Play mode, real keys, after the last change to the film: watched from the menu (58.5 s to the year, 7-11 ms a frame, worst 28 ms); `Matrix` 0 failed (skip, Pause and Resume in all 6 scenes, prompt expiry, Restart Night, Main Menu, Continue with 1977 and 2002 saves), Night 1 state the same as a direct start every time. Night 1 played to its goal by the auto-player after a watched and after a skipped opening, with Pause. Night 7 played once unskipped to the hospital, 0 deaths; its shots look the same as the Stage 11 shots; the old cue loop against `RunCues`: 0 differences in 710 steps; no Night 7 asset, NightProfile or ProjectSettings changed. Windows build: 0 errors, 0 warnings, 196.3 MB. The exe pressed New Game by itself and played the whole opening: 103-147 fps, screenshots right, 0 errors in its log. Video: 1920x1080, 30 fps, 66.6 s, frames looked at |

## Decisions log
- Testing runs through `Assets/_Project/Editor/AutopilotBridge.cs`, as in Stage 11 (switched on by the git-ignored file `Logs/autopilot/enabled`). Unity is driven in the background.
- `OpeningSequence` (prefab `Prefabs/Opening/Opening`) has one clock in scaled time. Every scene (`OpeningScene`) is a pure function of time, so Pause and skip are simple. `NightManager.Start` plays it only when `GameSession.TakeOpening()` says so (set by New Game, cleared by every other load).
- The save of Night 1 is written when the opening starts, not after it: New Game cleared the save, and leaving through Main Menu must leave Continue working.
- The prompt waits 3 s. After that a key shows it again. Keys in the first 0.6 s are ignored (the Enter of New Game).
- The background monitor beep is off during the opening and comes back with Night 1.
- The year text is active in the scene from the start, so `IntroSequence.HideYear()` hides it during the opening.
- Three drinks have three separate sound fields (`drink`, `drink2`, `drink3`, the same for `glassDown`); the same clip can go in all three. The horn stays silent when it is empty (no generated horn).
- `VignetteSet`: the cue loop moved into a static `RunCues`, same code, so the opening uses it too.

- Office, bar and car park are copies of the Night 7 vignettes (unpacked by the builder) with more detail: `Stage12OpeningSets`, shapes in `Stage12OpeningProps`, meshes in `Opening_Meshes.asset`, own materials `Open_*`. Night 7 assets are only read.
- First person: `VignetteActor` + `FirstPersonBody` (head scaled away, hair off, no shadows). The hands looked right up close, so they stay in the picture: on the desk, on the glass, on the wheel. The body is switched off when he gets up, after it left the picture.
- The car has its own interior (`Cabin` in the builder, `OpeningCabin`: wheel, engine shake, gauges, wipers), because the Kenney car is a closed shell. The mirrors are black, nothing is reflected.
- `RainGlass.shader`: drops on the windows that the wipers really clear. It runs on the opening's clock, so Pause freezes it.
- The bar has 3 drinks; the empties appear while his eyes are shut. Blur 0.04, 0.36, 0.85 and sway 0.3, 1.3, 3 degrees.
- The headlights light a wall with a sign: DRIVE HOME SAFELY. The radio shows 23:18 (the office clock shows 21:47).
- The blur is a simpler lens than in the hospital ending: that one was too strong at low values.

- After review: the hand holds the glass from outside, the driver sits closer so the hands are really on the wheel and the sleeves show, thin side mirrors with a drawn dark reflection (nothing is really reflected), darker wall so the sign can be read.
- The road is made of the Night 7 pieces (linked prefabs, not copies): 5 segments, the same crossing, 4 more behind it. The crossing is unpacked without `RedLight`, the figure's place and its light, so nobody stands there. `Car_Other` comes from -X at 26 m/s as in Night 7.
- `OpeningDrive`: path, traffic, lamps, rain and the other car as functions of time. The car turns its nose less than it really moves and the camera rides with it, so the swerves don't make the viewer sick.
- Eyes shut on the road: 0.6 s, 1.0 s, 1.6 s, and then until the horn. He wakes over the line, then behind a slow taxi in the left lane, then next to the right rail.
- Crash: eyes open 0.35 s after the horn, brakes at 0.75, wheel jerks right at 1.1, looks left at 1.5, hit at 2.5 s, black in the same frame. No white flash.
- The rain on the windows is lighter while driving (own materials), so the lines and lights can be read.

- Dark: screams, sirens, 1.7 s of real silence, the baby, half a second of black, 1977. The sounds fade out over the last 0.7 s, so nothing is cut off by the year.

- Eyelids: own soft and curved lids on the opening's canvas (`EyeLids.shader`), only here. The ones of `IntroSequence` stay open meanwhile and close in the same frame the film ends, so Night 7 blinks and the start of Night 1 are as before. The same shader draws the glare of the headlights at the crash.
- The glass has a frosted, cut upper half, and the hand no longer goes through it.
- Our headlights get weaker close to a car or the rail, so the taxi reads as a taxi. It brakes in front of us.
- All sets are shown for one frame each behind closed eyes before the film starts; that removed the hitch at the car park.
- The head breathes slowly (4.6 s, 3.5 mm, 0.2 degrees), so quiet moments are not frozen.

- Office, 7.7-10 s: a weak fill light and +0.75 exposure while he stands up, so the empty room can be read.
- `SmokeTest.cs`: with the switch `-openingtest <folder>` the exe presses New Game, takes screenshots of the opening and quits; it leaves no save if there was none. Without the switch nothing changes.
- The video is recorded by `Stage12Checks.Record` with a custom bit rate (80 Mbps limit). With the preset High the picture broke into blocks at the crash. `Recordings/Opening.mp4` is git-ignored. Video time = opening time + up to 0.1 s.

- The Windows build makes Unity rewrite `_SrcBlend` of the glass materials (also `Vig_Glass` of Night 7) and old unused colours of `Hero_Shirt_Grey` and `Lane_LampGlow`. These changes are not wanted and were put back with `git checkout -- Assets/_Project/Materials`; expect them after every build. Night 7 in the new exe was compared with the screenshot of the Stage 11 exe at the same moment.

## Fallbacks used
- The car interior, desk items, bottles and glasses are built in code from simple shapes.

## Assets added
- Prefabs/Opening, Materials/Open_*, Shaders/RainGlass.shader (made in the project; furniture and cars are the Kenney models that were already there). Nothing was downloaded.

## Empty audio slots
On `Prefabs/Opening/Opening` (OpeningSequence, `sounds`), seconds from the start of the opening. The builder keeps clips that are assigned.

| Slot | At | Until | Sound |
|---|---|---|---|
| `officeHum` | 0.0 | 10.0 | loop, office at night |
| `chairMove` | 7.7 | | gets up |
| `barCrowd` | 10.0 | 22.0 | loop |
| `drink` | 12.5 | | first drink |
| `glassDown` | 14.15 | | |
| `drink2` | 16.5 | | |
| `glassDown2` | 18.05 | | |
| `drink3` | 20.2 | | |
| `glassDown3` | 21.6 | | |
| `rain` | 22.0 | 47.5 | loop, heard from inside a car |
| `sigh` | 23.5 | | |
| `engineStart` | 26.4 | | |
| `engineLoop` | 27.5 | 47.5 | loop |
| `horn` | 45.0 | | a car horn, in the dark, before his eyes open |
| `tireScreech` | 45.85 | | |
| `crash` | 47.5 | | the picture turns black in the same frame |
| `screams` | 49.4 | | caption until assigned |
| `sirens` | 51.4 | | caption until assigned; silence from about 53.6 |
| `babyCry` | 55.3 | 58.6 | caption until assigned; fades out before 1977 |

## Not tested
- Real sound clips (only temporary beeps), mouse or gamepad in the menus, Pause and skip inside the exe (checked in the editor), another computer or a full-screen window of the exe.

## Notes for a resumed run
- Jacob's editor save is restored: `AA_LastNight`=5, `AA_LastYear`=2023. The exe had no save and has none.
- To use the test bridge again create the empty file `Logs/autopilot/enabled` and let Unity recompile.
- The prefab is built with the menu Stage 12 > Build Opening. It gets new internal ids each time, so its diffs are large. For quick work: `Stage12Checks.FastPlay on` (put it back with off), `Stills`, `Probe`, `Bones`. Checks: Film, Watch, Matrix, Playable, Sounds, Handover, Night7, OldCues, Snapshot, Record, Exe.

## Next step
Jacob watches `Recordings/Opening.mp4`, then pushes `stage-12-opening`. Nothing was pushed.
