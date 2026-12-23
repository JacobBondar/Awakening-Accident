# Stage 11 progress

Branch: `stage-11-nights`. Status: done / partial / not done / not tested.

| ID | Task | Status | How it was tested |
|---|---|---|---|
| A1 | Feet touch the ground | done | Play mode, all 7 nights: root gap 8.0 to 0.0 cm; sole standing 6.6-9.2 to within 0.5 cm; run/walk lowest point -0.8 to 0 cm (re-check after A8) |
| A2 | Colliders match what is visible | done | Play mode: walks with the real capsule at every blocked cell side (150-216 per night), gap to the visible surface. Night 1 median 1.04 to 0.04 m, max 0.43; night 2 0.62 to 0.02, max 0.02; nights 3 and 5 max 0.05; night 6 1.56 to 0.14 max; night 4 0.97 to 0.56 max (3 of 156 above 0.5). Flood fill in nights 1, 2, 4, 6: goal reachable, no hazard can be bypassed |
| A3 | Camera jumps near bushes and trees | done | Play mode, W along the route hugging one side, camera distance per frame. Night 2 before: up to 3.97 m in one frame; after, nights 1 and 2 for 30 s: 0.000. Nights 3-4 (walls) 40 s: camera never inside a wall, pull-in only when turning around a corner (up to 1.9 m, before 2.8 m on straight walls) |
| A4 | Camera zoom while jumping indoors | done | Play mode, 5 jumps on the spot in nights 2, 3, 4: camera distance change 0.000 m, 5 of 5 jumps |
| A5 | Jump animation | done | Play mode night 3, per-frame trace: single, 10 presses in a row, walking, running. Before: 5 jumps gave 2 Jump states and 50-95 frames of Jump after landing. After: 1 entry per jump (5/5), entry on takeoff, exit 0.02-0.03 s after landing. Falling off an edge not tested (no edges in the levels yet) |
| A6 | Run animation legs | done | Play mode, run strip from behind and side; foot yaw 179 to 22 deg, ankle offset 0.086 to 0.036 of height (night 3) |
| A7 | Night 3 wall flicker | done | Play mode, search for overlapping same-facing coplanar triangles: night 3 112 m2 to 0, night 5 246 to 0, night 6 1.2 to 0, night 2 4.0 to 0 (nights 1, 4, 7 were 0). Two screenshots with a small camera turn look the same |
| A8 | Same person at every age | done | Editor line-up of all ages at real height with face and hand close-ups (Docs/stage11_hero_ages.png, right: the hazard body). Feet and run checks repeated on the final models in all 7 nights: root gap 0.0 cm, sole standing -0.4 to 0.9 cm, ankle offset max 0.036 of height, foot yaw 24 deg running |
| A9 | Bike sitting pose | done | Play mode night 2, almost two crank turns (688 deg): hips over the seat 0.0 cm sideways, hands to grips max 3.8 cm, ball of the foot to the pedal max 2.1 cm, knees in line; strip from the side, behind and front |
| B0 | NightMode refactor | done | Play mode: nights 1, 2, 3, 7 load and play as before; walk, bike, run+jump, hazard respawn, goal, Pause/Resume/Restart, Night 7 accident, ending and return to the menu |
| B1 | Death and return | done | Play mode nights 1-3: hazard touch = 1 death, input off to input on 2.2 s, second Kill and goal refused during it; Pause and Resume during the fall and during the fade continue the sequence; Restart during death works; hole, falling off the level, and noDeath checked; 200 seeds x 6 nights with 2 holes all valid, no hole on a route |
| B2 | End of night | done | Play mode nights 1, 2, 5: hands on the head 0.2 s (walking) to 0.4 s (bike) after the goal, white starts at 0.75-0.82 s, next night loads at about 1.4 s; strips and Game view shots |
| B3 | The shadow | done | Play mode nights 1-7: strip of all 7 clarities, close-ups of him peeking from trunks (night 1), corners (4, 6) and behind barriers (2); state log over walks: 1-8 peeks per walk, up to 8 different spots, hides about 1-1.5 s after the camera turns to him and when the player is near; no collider, never within 0.4 m of the player |
| B gate | 7 nights and Windows build | done | Keys only, no teleports: an editor auto-walker played New Game state, nights 1-7, accident, hospital, credits, main menu with 0 deaths (nights 1-6 in 11-27 s each). Pause, Resume and Restart Night in all 7 nights; Pause during the intro, the fall, the fade and the head grab; Main Menu and Continue (night 5). Build succeeded: 0 errors, 214 MB, Builds/Windows. The exe was not started |
| S1 | Shared assets and people | done | Editor: 8 of 8 Quaternius people have valid Humanoid avatars; contact sheets of all 14 Npc prefabs in a Mixamo pose, spider, bus, cars, table, tent looked at |
| S2 | Open areas, items, HUD, auto-player | done | Editor: 500 of 500 seeds valid for each of the N1, N3 and N4 sample parameters, checked again from outside the generator. Play mode: the auto-player finished night 4 with real keys (0 deaths). Collectible and CollectMode compile only, first used in night 4 |
| N1 | 1977, the park | done | Editor: 500 of 500 seeds valid (25-33 steps, attempts avg 5, max 30). Play mode, real keys, no teleport, start to goal: 23 full runs over the work, 17 seeds, 0 deaths; final version 7 of 7 (seeds 31-35 and 1977 twice, 33-54 s). Walked into the spider on purpose = death, into a hole = death, back at the start. Spider: longest chase 5.0 s, then searches 2.5 s and gives up. Clown: gap 9 m moving, comes to 1.2-1.4 m when he stands, 0 colliders. Crawling: lowest point of hands 0.4-0.5 cm and knees -0.4 cm. Pause, Pause during death, Restart Night, Main Menu and Continue checked. Goal leads to night 2. 0 errors in the Console |
| N2 | 1983, the bike | done | Editor: 500 of 500 seeds valid (21 rows avg, attempts avg 13.5, max 122). Play mode, real keys, no teleport, start to shed: 9 full runs on 7 seeds (1983 three times, 2001-2003, 3001-3003; the last 1983 run on the final version, 3001-3003 before the lamps were changed), no deaths, 43.8-43.9 s each including the shed, and once more after Continue with Stage11Flow.AutoWalk. No keys at all: caught after 11.7 and 12.3 s (3 hits), back at the start. Shed: door shut with the nearest bully 2.7-3.4 m outside and the player 3.3-3.7 m inside, then head grab, flash, night 3. Lane change with keys D and Left arrow, jump peak 0.98 m. Pause during the opening, the chase (z does not move), the death and the shed; Restart Night, Main Menu and Continue. Brightness 0.21. 0 errors from the game in the Console |
| N3 | 1991, enlistment day | done | Editor: 500 of 500 seeds valid (path 54-84 cells). Play mode, auto-player with real keys, no teleport: seeds 1991 (twice), 7, 42 and 3, from the start to the bus in 26-34 s, 0 deaths; head pain, flash and Night 4 loaded 1.4 s after the goal (seen on seeds 1991, 42). Death by a soldier (4 times) and by a ditch (once), back at the start, recruits reset. Pause while running and during a death freezes the patrols and the clock; Resume, Restart Night, Main Menu and Continue work. Shadow: 4-5 different walls per run, hides at about 4 m, never within 0.4 m. Camera distance: no jump along one run. 0 Console errors |
| N4 | 2002, the wedding | done | Editor: 500 of 500 seeds valid, checked again from outside the generator. Play mode, auto-player with real keys, no teleport: seeds 2002 (twice), 2003 (twice), 2004 (twice) and 2005, all three items and the chuppah, then the head pain, the flash and night 5, 1.4 s after the goal. The chuppah without all items is refused with 'Still missing: ...'. Death by a waiter keeps the items and the suit. Pause, Resume, Restart Night, Main Menu and Continue (both start with 0 items). 0 Console errors. Not tested: death during the bar scene, a Windows build |
| N5 | 2014, the traffic jam | done | Editor: 500 of 500 seeds valid, walking only. Collider against visible height: exact on bonnets and roofs, up to 20 cm off on bumpers and spoilers, more at the ends of the trucks. Play mode, auto-player with real keys, no teleport: seeds 2014-2017, sushi, police, drive-off, flash, night 6 (5.4 s after the goal). Police without sushi: 'Still missing: the sushi'. Death by motorbike and by manhole. Jump with keys onto a boot, a roof and off again; no trap between bumpers. Pause in the drive-off (nothing moves), Restart Night, Continue. About 12 ms a frame in the editor with the auto-player, worst 174 ms. 0 Console errors. Not tested: a Windows build |
| N6 | 2023, the house | done | Editor: 500 of 500 seeds valid (max 9 attempts). Play mode, auto-player with real keys, no teleport: seeds 2023, 7, 101, 102, 103, three memories, both floors by the stairs, couch, head pain, flash, night 7; 49-53 s each. Stairs 5 times up and down: body never goes back or leaves the ground, no camera pull-in over 0.4 m on the steps. Camera inside a wall in 0 frames. Couch refused with a hint before the memories. Kill returns false. Pause while playing and on the couch, Restart Night, Main Menu and Continue. About 13 ms per frame in the editor. 0 errors |
| N7 | The accident | done | Outside Play: 500/500 traffic seeds valid, simulated drive with frozen hands in blackouts 0 crashes, idle always crashes. Play mode, real key events, no teleport: seeds 7, 11, 2024 to the red light; A, D or nothing held in the finale, the hit always comes; whole chain unskipped to credits and main menu; crash returns to the start of the drive; Pause in all 3 scenes, drive, blackout, crash, asleep, face; Restart; Continue. About 11 ms a frame in the drive while filming |
| P | Polish after review | done | a) night 6 couch: head pain after 4.0 s, white at 4.7 s (seed 101). b) camera snaps: see decisions, nights 1, 3, 4, 6 before and after. c) night 2 brightness 0.21 to 0.37. d) screenshot of Pause during the intro without the year |
| F1 | Full playthrough New Game to credits | done | Play mode from MainMenu, Enter on New Game, key events only, no teleport: nights 1-7, hospital, credits, back in the menu after 275 s, save cleared. Nights 1, 7 and the ending at 1x with the vignettes not skipped, nights 2-6 at 2x. One death (night 5, motorbike), returned and finished. 0 errors |
| F2 | Continue from every night, several seeds | done | Nights 1-7, each: started (saves), Esc, Main Menu, Continue, Pause (clock and camera frozen), Resume, Restart Night, all by keys. Night 7 was in the vignettes for this. Seeds finished by the bot, besides the profile seed: N1 4001-4005, N2 4001-4004, N3 4001-4005, N4 4001-4005 (1 death on 4004), N5 4001-4008 (4 deaths at 2x, 0 at 1x), N6 101 and 4001-4008, N7 4001-4004. Editor: 1000 of 1000 seeds valid for each of the 7 nights |
| F1/F2 bot fixes | | | Night 3 seed 4005 and night 6 seed 4004 first failed because of the bot (undecided in front of a patrol; standing in a corner that the grid calls closed). Fixed in Stage11AutoPlayer, both seeds then finished |
| F3 | Windows build | done | Builds/Windows, 199.2 MB, 0 errors, 0 warnings, 23.12.2026 01:15. The exe was started 8 times in a 1280x720 window: the menu for 25 s, and each of the 7 nights from a save for 20 s with a screenshot. No exception, shader message or missing asset in the logs, 56-130 fps. Night 7 was seen only in the vignettes. No keys were pressed in the exe |

## Decisions log
- Testing runs through `Assets/_Project/Editor/AutopilotBridge.cs` (editor only, active only if the git-ignored file `Logs/autopilot/enabled` exists). Unity is driven in the background.
- `MainMenu` was open with unsaved changes at the start. They were only automatic layout/TMP values, so they were not saved.
- A6: The clips had no skin, so Unity used an animation pose as T-pose. All clips now copy the avatar of Kid_Timmy (Stage11AnimBuilder.ImportClip). New clips must be downloaded for Timmy without skin.
- A1: The gap was the 0.08 m CharacterController skin width. Skin is now 0.02 and the capsule is raised by it. With the fixed clips no per-model footOffset was needed, so that field was not added.
- A5: Trigger replaced by Airborne + JumpTime (state motion time follows the physics). Clip trimmed to frames 24-40 (air part), height not baked.
- A2: Park trees have a trunk collider and stand in a niche closed by visible bushes; the bike track has barriers only along the edge; city and suburb buildings use their own mesh as collider; one tall safety wall outside the border ring. The chain-link fence was dropped from the bike track, its texture is opaque.
- A3: Second cause found: the camera SphereCast hit the player's own capsule. Player is now on layer Ignore Raycast. Props (LevelProps) do not move the camera; props between camera and player are hidden. The shoulder offset narrows gradually before corners.
- A4: The camera reads Airborne from ThirdPersonController itself instead of the planned SetGround call (simpler). The pivot code is in the A3 commit, same file.
- A8: Timmy looked like a different, cartoon person, so option 2 of the plan is used for the child too: Bryce scaled down with a bigger head (Hero_Baby 1.7, Hero_Kid 1.4, BodyProportions). Bryce without tattoos and logo for 1991 and 2002, Ch33 for the adult. 2023 uses Ch33 without tie and with a brown cardigan (Hero_Home) so the adult face stays the same from 2014 on. Hazards Passerby and CartWorker use Adult_Brian.
- A9: New BikeRig and HeroIK (Ride only; GrabHead comes with B2). The bike was rebuilt from tubes with the same path (Stage11BikeBuilder), with a turning crank. HeroIK corrects the hips every frame because Animator.bodyPosition is the centre of mass.
- B0: Input off no longer switches the controller off: gravity and landing continue. TestSeed, SetBody, SetCharacter, BeforeEnd, ambient and objective are ready for Phase C (the HUD that shows objective comes with S2).
- B1: FallingDown clip for walking, tip over together with the bike when riding, gravity plus a camera that stays at the rim for holes. noDeath nights only put the player back when he falls out. Holes are 0 in all profiles until Phase C.
- B2: Agony clip while walking, hand IK (HeroIK.GrabHead) on the bike and for seated modes. Until a clip is given in headPainClip the old beep plays, cut to the length of the flash.
- B3: Always Hero_Suit, 1.8 m. LevelInfo.cover (trunk, corner, over a low wall); the side is chosen at runtime with line-of-sight checks, tree crowns included. Low clarity = opaque black body with soft shells around it, because plain transparency looked like an x-ray. Night 7 has no route, so there he only appears in AccidentSequence.
- B3: In closed places (LevelInfo.crowded) the shadow comes closer (hides at 2.8 m), because the corridors never show a farther corner.
- S1: The three Quaternius women were exported again with the leg bones under Hips (Unity refuses the Humanoid otherwise); their colours are set in Stage11AssetsBuilder. The FBX of the bus has no colours and the traffic light lies on its back: the builders of nights 3 and 7 must colour and turn them.
- S2: OpenRule.AnyOneSpotBlocked is stricter than the plan: wherever one danger stands (3x3 cells), there is a way around it, not only at points of interest.
- N1: The baby is our own model and rig (Art/Baby, made by Docs/tools/baby.py with Blender), because Hero_Baby looked like a tiny adult. The Mixamo Crawling clip was measured in Blender and not used: on its own skeleton the hands go about 20 cm below the knees, so it does not sit on flat ground. The crawl, idle, cry and fall clips are made for his proportions, so hands and knees meet the ground.
- N1: Hands on the head at the end = he sits down and cries (state Agony in Baby.controller).
- N1: Slower than the plan (0.85 and 1.45 m/s, spider 0.8 and 1.1), map 12 x 20 cells instead of 12 x 16, 4 holes, 8 points. The spider uses the 4 points nearest to the path; with all of them the player almost never met it.
- N1: A dirt path and lamps show the shortest way, so the level is readable. The proof allows leaving the path anywhere.
- N1: The clown comes to about 1.3 m beside the baby, not 4 m behind: at 4 m he was behind the camera and nobody would see him. He holds a red balloon.
- N1: The parents are Leonard and Martha (Mixamo). The X Bot and Y Bot robots are still in Goal_Dad (night 2) and in the hospital.
- S3: Hits on lane obstacles are computed from their size (LaneObstacle.Overlaps), not with triggers, so nothing is missed at a low frame rate and nobody gets stuck. LaneData.blackout is in seconds.
- S3: The proof asks that every (row, lane) the player can reach has a legal way on, at the top speed. Extra rule: no lane is free for more than 3 rows, so standing still never wins.
- N2: The bullies are on bikes, not on foot (9-11 m/s is too fast for running). Their distance is a number (ChaseGap), not physics: start 6 m, best 9 m, each hit costs 3.5 m, clean riding for 2.5 s starts to win it back, caught at 1.2 m. Three hits in a short time = caught.
- N2: After a hit the bullies jump forward for a moment on screen, the camera moves back and the edges turn red, so the player sees why he is in danger.
- N2: Yellow = jump, red and white or tall = go around.
- N2: Seen from inside the shed: he rides in, the roller door drops, the bullies are left outside.
- N2: Chromatic aberration 0.6 to 0.2 and the blur starts farther (28 m), because at this speed the next rows must be readable.
- N2: Emissive materials lost their glow when Unity saved them, because Phase6Builder.Emissive set the flag None. Now RealtimeEmissive. Fixed for nights 1 and 2; older materials (Streetlamp_Glow, Car_Headlight, Door_Light and others) are still off and get fixed when their night is rebuilt with Emissive.

- N3: The map is 10 x 48 cells of 2 m, not 36: 36 gave a run that looked too short. 6 wall rows, 6 patrols, 3 ditches. The second wall row is the base wall: street before it, assembly area after it.
- N3: SoldierPatrol is its own class and Hazard is unchanged. Kit_Army has no hazardPrefab, EnlistYard places the patrols.
- N3: No timer that can fail the night. The urgency is recruits who run ahead and board, the bus engine shake, blinkers and exhaust, headlights with the horn, and the calls of the sergeant and the driver.
- N3: The recruits who run ahead use a route that crosses no patrol (OpenRule.AllDangersBlocked proves it exists), so following them is safe.
- N3: The hero wears a light blue shirt (Hero_Shirt_Blue), because olive looked like another soldier.
- N3: The cover list has only low walls (Over), so the shadow always looks over them. He stands 22 cm higher than the wall height so that the chest shows.
- N3: The sun is lowered to 30 degrees by EnlistMode and restored when the night is removed. The volume is brighter, with less colour fringing and blur.
- N3: Baked meshes are written into the existing asset (Clear + CombineMeshes). EditorUtility.CopySerialized kept showing the old shape.

- N4: Own generator (WeddingGenerator, 20 x 30 m, cells of 0.5 m), not OpenGenerator, because of the dance floor, the aisle and the bar. So the profile has no tileKit and Stage11AutoPlayer.Seeds skips it: use Stage11Night4Checks.Seeds.
- N4: The proof blocks everything within 1.7 m of a waiter's line, and the items are at least 3.2 m from it.
- N4: Two waiters with trays are deadly, with a faint red circle on the floor. Items and suit are kept after a death.
- N4: The shadow stands at the bar only while the bar is on the screen. If the player did not look for a second, it happens again later.
- N4: A glowing arrow above each item instead of a beam of light, which covered the screen when the camera was inside it.
- N4: WeddingMode lowers the reflections (the blue sky showed in the floor) and turns the sun up, and restores both.
- HUD: the list has a title 'Collected 1 / 3' and boxes [ ] / [x]. All nights with items use it.
- The auto-player keeps its target item until it has it, before it could go back and forth between two.

- N5: Own generator (JamGenerator, 4 lanes, 104 m, cells of 0.5 m). No tileKit: use Stage11Night5Checks.Seeds. Proof: walking only, a way out at most every 8 m along the motorbike gaps, and at least 8 m of the way has to be in them.
- N5: Motorbikes always come from the front, in two of the three gaps. Before each run the arrows at the entrance flash for 2.8 s; on the way the arrows are lit 25 m ahead of the motorbike. The third gap has the manholes.
- N5: JamMode kills at a manhole when the middle of the body is over it. With only the trigger below, running over it at full speed was possible.
- N5: The shadow is JamShadow, 20 m behind (shadowDistance = 0, so no ShadowFigure). It stands between the cars, a little to the side, and goes away when looked at for 1.8 s or when the player comes closer than 14 m.
- N5: Cars use two convex colliders made from the outline of the model. SUVs, vans and trucks are too high to jump on from the road.
- N5: The end is a drive-off seen from the side, without the head grab, because he is in the car.
- N4 camera: the jumps next to a wall happen when the player touches the wall and the auto-player turns the camera at 200 degrees a second. Not changed.
- N6: The house is 14 x 11 m instead of 12 x 10, storeys of 3.2 m, 16 steps, doorways 1.4 m wide and 2.6 m high, so the camera fits. Player radius 0.32.
- N6: The stair ramp is a convex wedge under steps without colliders. The two walking grids meet in the middle of the stairs.
- N6: A new memory cuts off what is left of the previous part of the fight, so the lines match what he found. The line at the son's door is never lost.
- N6: The couch works as soon as he has all three. What was not said yet is said while he sits, with a fixed camera and the shadow next to him.
- N6: The shadow waits in the living room whenever he is near it (HouseShadow), fades when he is closer than 2 m and comes back in another corner. Elsewhere it peeks past the door frames.
- N6: Memories stand still on furniture with a small warm light instead of spinning. Only the lamps of his floor are on.

- N7: The level is one straight road with a crossing. Traffic positions are computed from the distance driven (TrafficRun), so they reset and pause by themselves.
- N7: Traffic is one group, 12 m/s slower than us. The proof counts two car lengths, reaction and the whole blackout. No steering is needed while the eyes are shut.
- N7: The finale runs in BeforeEnd (busy, input off), so it cannot be avoided. He wakes too late and stops in the middle of the crossing, where the other car hits.
- N7: The shadow in the crossing turns into the real hero at the same pose: the darkness lifts from him. It also stands at the roadside three times, and in front of the car in the car park.
- N7: Getting into the car is a cut (he reaches the door, then the headlights go on), because the car model has no doors.
- N7: Vignettes are skipped one by one with Space, Enter or E. Restart and Continue start from the vignettes.
- N7: Wet road reflections are additive light streaks on the asphalt. Only the 9 nearest street lamps are real lights.

- P.b camera: it now looks ahead (0.07-0.2 s of the turn and the walk, plus 6 degrees to each side) and closes in before a wall arrives; the hard clamp stays for the last 10 cm. Pull-in in one frame, before to after: night 4 seed 2002 0.77 to 0.13 m, night 6 seed 2023 1.30 to 0.24 m, spinning next to walls 1.01 to 0.10 m (night 6) and 0.46 to 0.18 m (night 4). Never inside or behind a wall, jump zoom unchanged. Price: in the house it is on average 0.17 m closer. Measured with Stage11Camera (Watch, Spin).

- P.a Night 6: at the couch one line of the fight is left (the divorce if it was not said yet), the camera shows him and the shadow, and the head pain begins 4.0 s after the couch (couchSeconds on Mode_House), white at 4.7 s; before 25-28 s. Lines that were not heard on the way to the couch are dropped.

- P.d The year text is hidden while Pause is open.

- P.c Night 2: warmer and stronger light, brighter ambient, fog and exposure, weaker pink filter (Night2_80s, Night2_80s_Volume and the builder). Mean brightness 0.21 to 0.37.

- F: SmokeTest.cs: only with the switch `-smoketest <seconds> <png>` the exe continues from its save, takes a screenshot and quits. Without it nothing changes.
- F: Editor and exe do not share the save: HKCU\Software\Unity\UnityEditor\DefaultCompany\AwakeningAccident and HKCU\Software\DefaultCompany\AwakeningAccident. The exe had no save before the smoke test and has none now.
- F: Quaternius added to Credits.txt. The team names there are still placeholders.
- F: Every night has a fixed seed in its NightProfile, so every new game has the same levels.
- F: Checks: Stage11Finish (Full, Menus, Drives, Prefs, Exe), Stage11Camera (Watch, Spin), Stage11Night6Checks.Map.

- After review (Jacob asked): the hospital shows the wife (crying) and the son instead of the X Bot and Y Bot parents (Stage11HospitalBuilder, menu Stage 11 > Build Hospital Family; do not run Phase 8 after it). Credits name Jacob Bondar, Shelly Chausovsky and Alon Liberman. Checked in Play mode with Debug: Play Ending. Images/ holds the review pictures of every night.

## Fallbacks used
- N7: Street lamps, signals, buildings, glasses, bottles, neon signs and the bar are built in code from simple shapes.
- N3: Sandbags, duffel bags, tents, truck, crates, barrels, fences, gate, flag, phone booth and road works are built in code from simple shapes.
- B1: no clip for falling off the bike, so the rider and the bike tip over together.
- B2: hand IK for the head grab on the bike.
- N4: Ring, cake, suit, chuppah, gown, veil, bar, tables, speakers and chandeliers are built in code from simple shapes.
- N5: Motorbike, manhole, sushi stand and tray, barriers, scaffold, dumpster, signs and lamps are built in code from simple shapes.
- N6: Baseball glove, photo, bottle, stairs, windows, doors and lamps are built in code from simple shapes. The son is Hero_Casual in a grey shirt, 1.62 m.

## Assets added
- Mixamo, free for use in games (Art/Mixamo/License.txt): clips Agony, FallingDown, Drinking, Salute, Dancing, Clapping; Crawling and Driving are not used
- Materials/Pit_Dark.mat (made in the project)
- Quaternius, CC0 (Art/Quaternius, License.txt in each folder): EasyEnemy (Spider), ModularMen (Suit, Swat, Casual, Casual2, Punk), ModularWomen (Formal, Casual, Soldier, changed as noted in the licence file), PublicTransport (Bus, TrafficLight, Bicycle)
- Kenney, CC0 (Art/Kenney, License.txt in each folder): new pack Cars (21 models); 69 more Furniture, 40 more Nature, 9 more Racing models
- Prefabs/People: Npc_Clown, SoldierM/F, Guest1-4, Bride, Waiter, Police, Wife, Bully1-3 (built from the Quaternius models by Stage11AssetsBuilder), Materials/People_*
- Art/Baby: made in the project (License.txt next to it)
- Art/Mixamo/Anim/Waving.fbx: copy of YBot_Waving.fbx imported as Humanoid
- Prefabs/Park, Materials/Park_*, Spider_*, Baby_*, TileKits/Kit_Park1977, Prefabs/Mode_Crawl
- Prefabs/Lanes, Prefabs/Mode_Runner, TileKits/Lane_Suburb, Materials/Lane_*, Bully_Frame*, Shed_Slat (made in the project; the van is Kenney Cars, the houses Kenney City Suburban, the trees Kenney Nature)
- Prefabs/Enlist, Prefabs/Mode_Enlist, Art/Generated/Night3 (baked meshes), Animation/Npc_Basic.controller, TileKits/Enlist, Kit_Army, Kit_ArmyGate, Kit_ArmyEdge, Kit_EnlistStreet, Kit_EnlistSidewalk, Kit_EnlistStreetEdge, Materials/Army_*, Bus_*, Enlist_Recruit*, Hero_Shirt_Blue (made in the project; the bus is Quaternius, the cars and cone Kenney Cars)
- Prefabs/Wedding, Prefabs/Mode_Wedding, TileKits/Kit_Wedding2002, Materials/Wed_* and Item_*, Animation/Guest*, WaiterWalk, ShadowDrink (made in the project; chairs, stools and plants are Kenney Furniture, the people Quaternius)
- Prefabs/Jam, Prefabs/Mode_Jam, TileKits/Kit_Jam2014, Materials/Jam_*, Animation/Police_Waving (made in the project; the cars are Kenney Cars, the houses Kenney City Commercial, the bus and the people Quaternius)
- Prefabs/Night6, Prefabs/Mode_House, Materials/House_*, Animation/SitIdle (made in the project; the furniture is Kenney Furniture, repainted)
- Prefabs/Drive, Prefabs/Mode_Drive, Materials/Night_* and Vig_*, Settings/Night7_Drive_Volume (made in the project; the cars are Kenney Cars, the furniture Kenney Furniture, the rail Kenney Racing, the people Quaternius)

## Empty audio slots
- Mode_Drive prefab (DriveMode): `carEngine` (loop), `blackoutBreath`, `trafficHorn`, `carHit`; Road_Crossing prefab (RedLight): `brakeScreech`, `horn` (empty = the generated horn), `crashHit`; `sound` on Vignette_Office, Vignette_Bar, Vignette_CarPark. Build Night 7 clears them: assign after the last build
- Mode_Enlist prefab (EnlistMode): `soldierShout`, `busEngine` (3D loop), `busHorn`
- NightManager: `deathSound`, `fallSound`
- NightProfile assets (all 7, Assets/_Project/Nights): `music`, `ambience`
- Player in Game.unity (Footsteps): `clips`
- TransitionEffect: `headPainClip` (empty = the generated beep)
- Mode_Crawl prefab (CrawlMode): `babyCry`, `clownLaugh`
- Spider prefab (SpiderBrain): `steps` (loop), `spotted`, `attack`
- Goal_Parents1977 prefab: AudioSource clip (parents calling, 3D loop)
- Collectible: `pickup`
- Mode_Runner prefab (RunnerMode): `bulliesShout`, `obstacleHit`, `bikeBell`, `laneChangeSound`, `doorSlam`
- Mode_Wedding prefab (WeddingMode): `crowdMurmur` (loop), `glassClink`, `trayCrash`; `pickup` on Wed_Item_Ring, Wed_Item_Cake, Wed_Item_Suit
- Mode_Jam prefab (JamMode): `carHorns` (loop), `policeTalk`, `babyCry`; Jam_Motorbike (JamBike): `horn`, `motorbikePass` (loop); Jam_Police (PoliceCar): `siren` (loop); `pickup` on Jam_SushiStand
- Mode_House prefab (HouseMode): `lines` (one `clip` for every fight line), `memoryPickup`, `floorCreak`, `clockTick` (loop). The builder keeps what is assigned here

## Assets no longer referenced
- Hospital: Prefabs/Art/XBot_Waving, YBot_Waving, Materials/Parent_Old_*
- Art/Mixamo/Characters/YoungMan_Remy.fbx (and textures, materials)
- Art/Mixamo/Characters/Kid_Timmy.fbx as a character (still needed: its avatar is the source for all animation clips)
- Night 1: TileKits/Kit_Park (only its materials and trees are read by the builder), Prefabs/Art/Goal_Parents, Edge_Hedge1-3, Prefabs/Hero/Hero_Baby; Level_Night1 is still in the levelPrefab field but is not used
- Night 2: TileKits/Kit_BikeTrack, Prefabs/Art/Goal_Dad (X Bot), Edge_Barrier*, Prefabs/Placeholders/Hazard_Placeholder_Fast (the red enemy), Level_Night2
- Night 3: TileKits/Kit_School, Prefabs/Art/School_*, Goal_SchoolGate, Hazard_HallMonitor
- Night 4: TileKits/Kit_City, Prefabs/Art/Goal_Friend, Hazard_Passerby, building-a, building-b, building-c, building-d, building-e, building-f, building-g, building-h, building-i, building-j, building-k, building-l, building-m, building-n
- Night 5: TileKits/Kit_Office, Prefabs/Art/Goal_LitDoor, Hazard_CartWorker, Office_Cubicle, Office_Wall, Office_Window
- Night 6: TileKits/Kit_Suburb, Prefabs/Art/Goal_Car, Hazard_Scooter, Suburb_FencedTree, building-type-i to building-type-o
- Night 7: Prefabs/Level_Accident, AccidentSequence (only its MakeHorn is used), Settings/Night7_Accident_Volume, clips Driving and Crawling

## Notes for a resumed run
- Jacob's save before testing: night index 5 (2023). Restore it at the end (`AA_LastNight`=5, `AA_LastYear`=2023).

## Next step
Jacob plays it (editor or Builds/Windows), then pushes `stage-11-nights`. Nothing was pushed. To use the test bridge again create the empty file Logs/autopilot/enabled and let Unity recompile.

For developers: Night 7: Stage11Night7Builder (scene layout in Stage11Night7Sets), checks in Stage11Drive (Seeds, Seed, Play, Pauses, Film, Frames, Now, Skip). Earlier builders: Stage11AssetsBuilder, Stage11SystemsBuilder (Build HUD), Stage11Night1Builder, Stage11Night2Builder, Stage11Night3Builder, Stage11Night4Builder and Stage11Night5Builder (both with Stage11Props), Stage11Night6Builder. Test helpers: Stage11Night6Checks (Seeds, Info, Stairs, Tour, GoTo, GoCouch, Moments, PauseEnd, Views, Shadow, Status), Stage11AutoPlayer (Run, Play, Batch, Meet, Seeds, Brightness; plays lane nights too), Stage11Lanes (SeedStats, Idle, Shots, Moments, Now), Stage11Night1Checks, Stage11Night5Checks (Seeds, Surface, GoTo, WalkTo, Views, Moments, Watch, PauseEnd, LookBack, Status), Stage11Night4Checks (Seeds, GoTo, WalkTo, Views, Moments, CamWatch, Status), Stage11Night3Checks (Views, Moments, State, Feet, Camera), Stage11Flow. Phase 4, 6 and ArtBuilder must not be re-run.
