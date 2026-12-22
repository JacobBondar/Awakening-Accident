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
| N1 | 1977, the park | not done | |
| N2 | 1983, the bike | not done | |
| N3 | 1991, enlistment day | not done | |
| N4 | 2002, the wedding | not done | |
| N5 | 2014, the traffic jam | not done | |
| N6 | 2023, the house | not done | |
| N7 | The accident | not done | |
| F1 | Full playthrough New Game to credits | not done | |
| F2 | Continue from every night, several seeds | not done | |
| F3 | Windows build | not done | |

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

## Fallbacks used
- B1: no clip for falling off the bike, so the rider and the bike tip over together.
- B2: hand IK for the head grab on the bike.

## Assets added
- Mixamo clips (Art/Mixamo/Anim): Agony, FallingDown (used); Crawling, Driving, Drinking, Salute, Dancing, Clapping (imported for Phase C)
- Materials/Pit_Dark.mat (made in the project)
- Quaternius, CC0 (Art/Quaternius, License.txt in each folder): EasyEnemy (Spider), ModularMen (Suit, Swat, Casual, Casual2, Punk), ModularWomen (Formal, Casual, Soldier, changed as noted in the licence file), PublicTransport (Bus, TrafficLight, Bicycle)
- Kenney, CC0 (Art/Kenney, License.txt in each folder): new pack Cars (21 models); 69 more Furniture, 40 more Nature, 9 more Racing models
- Prefabs/People: Npc_Clown, SoldierM/F, Guest1-4, Bride, Waiter, Police, Wife, Bully1-3 (built from the Quaternius models by Stage11AssetsBuilder), Materials/People_*

## Empty audio slots
- NightManager: `deathSound`, `fallSound`
- TransitionEffect: `headPainClip` (empty = the generated beep)

## Assets no longer referenced
- Art/Mixamo/Characters/YoungMan_Remy.fbx (and textures, materials)
- Art/Mixamo/Characters/Kid_Timmy.fbx as a character (still needed: its avatar is the source for all animation clips)

## Notes for a resumed run
- Jacob's save before testing: night index 5 (2023). Restore it at the end (`AA_LastNight`=5, `AA_LastYear`=2023).

## Next step
Phase C. New builder: Stage11SystemsBuilder (menu Stage 11 > Build Shared Systems, re-runnable). New test helpers: Scripts/Editor/Stage11Flow.cs (AutoWalk plays the grid nights with real key presses). Holes are ready but set to 0 in all profiles. `objective` in NightProfile is stored but not shown until the HUD exists. Phase 4, 6 and ArtBuilder must not be re-run.
