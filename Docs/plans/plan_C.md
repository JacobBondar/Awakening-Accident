# Stage 11 plan: Phase C, Nights 1-7

Read-only plan; nothing here was run. It builds on `plan_AB.md` (NightMode, `Kill`, `HeroIK`, `ShadowFigure`, `LevelInfo.cover`).
Sources: spec section 7, the Plot document, `/home/claude/assets/README.md`, and a bpy inspection of the Quaternius files.
All numbers are starting values: the developer tunes them, then logs the change.

## Decisions made for Jacob (copy to the decisions log)
- No new Mixamo clips are in Downloads, so **every night is planned without any**. Crawling is IK, like the bike and the head grab. A real clip can replace it later.
- Night 4 has a mild danger, two waiters with trays, because the spec asks to test death in every night. Collected items are kept after death.
- Night 5: the shadow follows 25 m **behind**. Night 7: the car brakes for the red light, the shadow stands in the crossing, and a car hits from the side.
- Night 7 crash before the red light returns to the start of the drive, not to the opening scenes.
- Not included from the Plot document: the drunk drive (N3), breaking the glass (N4), the light chase (N7). The first and last are out of scope in the spec.

---
# 0. Shared systems (build first, stages S1-S3)

## Additions to plan_AB
- `NightMode.BeforeEnd()` : `public virtual IEnumerator BeforeEnd() { yield break; }`. Runs after the goal with input off, **before** head grab and flash. Used by N2 (door closes), N5 (police drive-off), N6 (sits on the couch). In other nights it is empty, so B2 stays immediate.
- `NightManager.Seed`: `night.seed`, or `public static int? TestSeed` in tests. Never edit the profile asset to test seeds. If a seed fails after `maxAttempts`, log an error and try seed+1 (max 10).
- `NightManager.SetBody(float height, float radius, float cameraHeight)` for baby, bike and car.
- `NightProfile`: `Color ambient` (flat ambient light, alpha 0 = leave as is), `string objective`.
- Controller: when grounded use `verticalVelocity = -(2 + speed)`, so he sticks to stairs.

## Classes
```csharp
// ---- grids ----
public class WalkGrid { public bool[,] walk; public Vector3 origin; public float cell;
    public Vector3 World(Vector2Int c); public Vector2Int Cell(Vector3 p); }
public static class GridPath {
    public static List<Vector2Int> Bfs(bool[,] walk, Vector2Int a, Vector2Int b, HashSet<Vector2Int> blocked = null);
    public static HashSet<Vector2Int> Reachable(bool[,] walk, Vector2Int from); }
// LevelInfo gets: public List<WalkGrid> grids; public List<(Vector3 a, Vector3 b)> links;  (runtime only; links = stairs)

// ---- open areas: nights 1, 3, 4 ----
[Serializable] public class OpenParams { public int width, length; public float obstacleRate;
    public int pois, minPoiDistance, holes, patrols, wallRows, minPath, maxAttempts = 500; }
public class OpenData { public bool[,] walk; public Vector2Int start, goal;
    public List<Vector2Int> pois, holes, route; public List<List<Vector2Int>> patrols; public List<WallRun> walls; }
public static class OpenGenerator { public static OpenData Generate(int seed, OpenParams p, OpenRule rule, out int attempts); }
public static class OpenLevelBuilder { public static LevelInfo Build(OpenData d, TileKit kit, int seed, Transform parent); }

// ---- lanes: nights 2, 7 ----
public enum LaneCell { Free, Low, Blocked }              // Low = can be jumped
[Serializable] public class LaneParams { public int rows; public float minGap, maxGap, speed, laneChange, reaction, blackout; public bool allowLow; }
public class LaneData { public List<float> z; public List<LaneCell[]> rows; public List<int> safeLane; public List<bool> blackoutBefore; }
public static class LaneGenerator { public static LaneData Generate(int seed, LaneParams p, out int attempts); }
public class LaneMover : MonoBehaviour {                 // on the player, uses CharacterController
    public enum Steer { Lanes, Free }
    public float speed, laneWidth, laneChangeSeconds, jumpHeight, steerSpeed, drift; public bool InputOn;
    public void ResetTo(Vector3 pos); public void SlowFor(float factor, float seconds); public void AutoDrive(float targetZ, float targetSpeed); }
public class FollowCam : MonoBehaviour { public Vector3 offset; public float xFollow, shake; public void Snap(); }

// ---- items: nights 4, 5, 6 ----
public class Collectible : MonoBehaviour { public string id, label; public AudioClip pickup; }   // trigger, bob and spin
public abstract class CollectMode : NightMode { protected HashSet<string> got; public override bool CanComplete => got.Count >= needed;
    public virtual void OnCollected(Collectible c); public override void OnGoalBlocked(); }       // blocked: HUD names what is missing

// ---- UI and people ----
public class HudUI : MonoBehaviour { public static HudUI Instance; public void Objective(string t, float seconds = 5);
    public void Items(IEnumerable<(string label, bool done)> list); public void Subtitle(string t, float seconds); public void Clear(); }
```
- **Proof used by OpenGenerator:** BFS over walkable cells only (obstacles and holes are walls). (1) Goal and every POI reachable. (2) Unreachable floor pockets are filled with obstacles. (3) `route.Count >= minPath`. (4) `OpenRule`: `AllDangersBlocked` = goal and POIs still reachable when every patrol cell counts as a wall (N3, N4); `AnyOnePoiBlocked` = goal reachable for each POI blocked with radius 2 (N1). So no danger can ever close the way.
- **Proof used by LaneGenerator:** states (row, lane), all lanes free at the start. A move is legal if `|lane change| x laneChange + reaction + (blackout if there is one) <= gap / speed`. `Low` is allowed only when the gap also covers a full jump and landing. Accept only if **every reachable state can go on** to the last row, so the player can never be trapped by an earlier choice. For moving traffic, use relative speed.
- Obstacle prefabs own their colliders (plan_AB A2 rule). The open field needs no hedges inside, because skipping is impossible: dangers do not gate the route.
- HUD canvas: `Stage11SystemsBuilder` adds it to `Game.unity`, sorting order **5**, under the eyelids (10), ending (100) and pause (200). `LoadNight` calls `Clear()`.
- **People:** `Stage11AssetsBuilder` imports the Quaternius files as Humanoid and makes prefabs in `Prefabs/People/`: `Npc_Clown`, `Npc_SoldierM/F`, `Npc_Guest1-4`, `Npc_Bride`, `Npc_Waiter`, `Npc_Police`, `Npc_Wife`, `Npc_Bully1-3`. Bones are named `UpperArm.L` etc., so set the bone map in code (`HumanDescription`) if auto-mapping fails; check `avatar.isValid && isHuman`. Fallback: Adult_Brian, Hazard_Martha and Hazard_Ty recoloured. The men and women sets have no licence problem, but copy each `License.txt`.
- Placement: `CharacterFactory.Spawn` with Idle, Waving or SittingIdle and a seeded start time.

## Test tools (editor only)
- `Stage11AutoPlayer.Run(string "night seed")`: sends real key events, like the bridge does. **No teleports.**
  - Grid nights: BFS on `LevelInfo.grids` to the nearest `Collectible`, then to the `GoalTrigger`; turns the camera toward the next point, holds W, uses Shift; waits or detours when a danger is within 3 m of the path.
  - Lane nights: presses A/D/Space to follow `safeLane`.
  - Prints `[AUTO] night n seed s DONE t=.. deaths=.. stuck=..`. No progress for 10 s = FAIL with position.
- `Stage11Checks.SeedStats("n 500")`: valid count, attempts average/max, path length. Target 500/500.
- `Stage11Checks.Brightness()`: mean luminance of the camera image. Readable = 0.12-0.75; N7 driving may be darker on the verge, not on the road.
- Standard script per night (index = night - 1):
```
open Assets/_Project/Scenes/Game.unity
play
wait 15
call Stage11Checks.LoadNight <i>
wait 8
call Stage11Checks.Brightness
shot n<k>_start
call Stage11AutoPlayer.Run <i> <seed>
wait 90
shot n<k>_end
state
stop
```
  Run it with 3 seeds. Then once each: death (stand in the danger), Pause during play / death / `BeforeEnd`, Restart Night, and Continue from MainMenu.

**Behaviour that is the same everywhere:** Pause freezes everything (scaled time only). Restart and Continue rebuild the night from the same seed with nothing collected. After a death, chasers reset and the player stands at the start.

### Stages
- **S1** Assets and people. Done: contact sheet, all avatars valid, licences copied.
- **S2** GridPath, OpenGenerator, OpenLevelBuilder, Collectible, HUD, auto-player for grids. Done: 500/500 seeds with N1, N3 and N4 params.
- **S3** LaneGenerator, LaneMover, FollowCam. Build it together with Night 2.

---
# Night 1, 1977: the park
**Classes**
- `CrawlMode : NightMode`: `spiderPrefab`, `clownPrefab`, `OpenParams`. Sets body 0.45 m high, radius 0.2, camera height 0.5.
- `HeroPose.Crawl` in `HeroIK`: body pitched about 80 deg, hips at thigh length above the ground, hands and knees step in diagonal pairs driven by distance moved. Lengths come from the bones.
- `BodyProportions` (from A8): head x1.35, arms and legs x0.85.
- `SpiderBrain`: `Idle -> Travel -> GoToLastSeen -> Search -> Travel`. `sight = 7`, `angle = 110`, `travelSpeed = 1.0`, `chaseSpeed = 1.9`, `searchSeconds = 2.5`, `maxChase = 5`, `cooldown = 4`. A clear line is needed. Moves on BFS paths. Contact -> `Kill(Hit)`.
- `ClownFollower`: walks the player's own trail (a point every 0.5 m), so it never needs pathfinding. Gap shrinks 10 -> 4 m while the player stands still and grows back while he moves. Closer than 3.5 m it fades and returns further back. No collider.

**Generator:** OpenParams 16 x 12 cells of 2 m, obstacles 0.22 (trees, bushes, a few benches), 6 POIs at trees/bushes, 3 holes, `minPath` 20, rule `AnyOnePoiBlocked`. No spider POI within 3 cells of the start. The baby's fast crawl (2.2) beats the spider's chase (1.9).

**Prefabs:** existing Kenney trees and bushes with trunk/box colliders; hedge border; spider = Quaternius, scaled to about 0.9 m; clown = Punk/Suit recoloured, with a sphere nose; a stroller from primitives at the start. Goal: parents (`Goal_Parents` as is).
**Shadow:** tree trunks, clarity 0. **Death:** Hit, Hole.
**HUD:** "Find your parents".
**Audio slots:** `spiderSteps`, `spiderSpotted`, `clownLaugh`, `parentsCall`.
**Profile:** height 0.75, move 1.5, sprint 2.2, jump 0, camera 2.4, fog 0.02, light 0.8, warm brown kept.

**Stages:** N1a crawl pose, level, goal. N1b spider, clown, holes, shadow.
**Done:** auto-player 3/3 seeds; the spider loses the baby when he breaks the line of sight; clown gap logged when still and moving; side screenshot of crawling, hands and knees within 4 cm of the ground.
**Risk:** the IK crawl looks stiff -> add body sway; if still bad, author a clip in Blender.

---
# Night 2, 1983: the bike
**Classes**
- `RunnerMode : NightMode`: `LaneParams`, `bullyPrefabs`, `OwnsCamera = true`, `Speed => mover.speed`.
- `BullyPack`: three riders at the same gap behind. Starts at 9 m; recovers 0.4 m/s up to 9; every hit takes 3.5 m; at 1.2 m -> `Kill(Caught)`. They change lanes with a delay.
- `LaneObstacle`: trigger. On hit: knocked aside, `mover.SlowFor(0.55, 0.8)`, gap shrinks. No solid colliders on the track, so he can never get stuck.
- `ShedGoal.CloseDoor()`.

**Controls:** A/D or arrows = one lane, Space = jump. Look input is ignored.
**Generator:** LaneParams: 400 m track, speed 9 rising to 11 (prove with 11), rows every 14-22 m, `laneChange` 0.28 s, `reaction` 0.45 s, `allowLow`. No row in the first 30 m or the last 25 m. Never three `Blocked`.
**Prefabs:** track = asphalt with painted lanes; Low = barrier 0.5 m; Blocked = tall barrier, crates, parked cart; Kenney fences and trees at the sides; large roadside blocks for the shadow; shed = Kenney building or primitives with a sliding door. Bullies = Ty and the Quaternius men at 1.55 m on tinted copies of the bike with `HeroIK.Ride`.
**End:** trigger at the shed -> `BeforeEnd`: `AutoDrive` inside, door drops in 0.6 s, bullies brake outside. Then B2.
**Shadow:** behind the roadside blocks, distance 35, `lookSeconds` 0.4, `hideDistance` 8, clarity 0.15.
**Death:** Caught. **HUD:** "A / D - change lane, Space - jump", then "Get to the shed!".
**Audio slots:** `bulliesShout`, `obstacleHit`, `bikeBell`, `doorSlam`.
**Profile:** height 1.35, jump 0.9, FOV 65, camera 4.5 behind and 2.2 up, fog 0.018, light 0.75, purple kept. The old red hazard is no longer referenced.

**Stages:** N2a shared lanes, bike, camera (with S3). N2b bullies, shed, shadow.
**Done:** auto-player finishes 3/3 seeds with 0 hits; with no input he is caught; lane change 0.25-0.32 s; door shut before a bully is within 2 m.
**Risk:** speed feels dull -> FOV +5 and more roadside objects before raising the speed.

---
# Night 3, 1991: enlistment day
**Classes:** `WalkMode` with a small `EnlistMode : NightMode` that only overrides `BuildLevel`. `Hazard` gets an optional point list for soldier patrols (a/b still works).
**Generator:** OpenParams 10 x 36 cells of 2 m (long and narrow), start and goal at opposite ends, 4 wall rows with 1-2 gaps each, 4 patrols, 2 holes, rule `AllDangersBlocked`, `minPath` 38. Cells 0-11 use the street kit, a gate wall, then the army kit.
**Prefabs:**
- Street: Kenney houses at the sides, parked cars, bins, fences.
- Army area: tents (nature/racing kits), sandbag walls 1.45 m high and duffel bags (primitives), crates, flagpole, fence border.
- Soldiers: Swat and Soldier in olive; two walk as a pair, others stand.
- Goal: Quaternius Bus scaled to about 9 m, olive and white, door open, light on.
**Hero:** `Hero_Casual`.
**Shadow:** looks **over** walls: `peekDir = up`, feet 0.6 m under the ground when hidden, 0 when peeking, so head and shoulders show. Clarity 0.3.
**Death:** Hit (soldier: "Watch where you're going!" as subtitle), Hole (ditch).
**HUD:** "Catch the bus to the induction centre".
**Audio slots:** `soldierShout`, `busEngine`, `busHorn`.
**Profile:** open sky (no ceiling), move 4, sprint 6.5, jump 1.0, light 1.0 morning sun, fog 0.012, teal kept but lighter.

**Stages:** N3a level and bus. N3b soldiers, shadow, dressing.
**Done:** auto-player 3/3; nothing from Kit_School is referenced; the shadow shows only from the chest up (screenshot); no camera pull-in at sandbag walls.
**Risk:** too empty -> decorate the border, not the path.

---
# Night 4, 2002: the wedding
**Classes:** `WeddingMode : CollectMode`: needs `ring`, `cake`, `suit`. `OnCollected("suit")` -> `Nm.SetCharacter(Hero_Suit, 1.78)`. Waiters use `Hazard` with a point list.
**Generator:** OpenParams 14 x 10 cells of 2 m. Fixed: entrance at one end, chuppah at the other, free dance floor in the middle; the seed picks the bar side. Tables 1 cell each, about 12 groups of guests, 3 item POIs at least 5 cells apart and not beside the start, 2 waiter patrols, rule `AllDangersBlocked` for all three items **and** the goal.
**Prefabs:**
- Hall: walls 4 m high, Kenney tables with cloths, chairs, bar and stools, lamps, plants, speakers; warm lights (max 6 real lights, the rest emissive).
- Chuppah: four posts, white cloth, flowers. Cake: three cylinders. Ring: torus-like ring of small spheres in an open box. Suit: jacket shape on a coat rack.
- Items glow and turn slowly. Guests idle, sit or wave.
**Goal:** bride (`Npc_Bride`, white, veil from a quad) under the chuppah. Not complete -> subtitle "Still missing: the ring, the cake".
**Shadow:** cover = columns, bar end, speakers. Once per night, on the first time the player gets within 9 m of the bar: `HoldAt` behind the bar with a raised glass (one-hand IK) for 4 s, then hide. Clarity 0.45.
**Death:** Hit (waiter). Items and suit are kept.
**HUD:** checklist "Ring / Cake / Suit" with check marks, always visible.
**Audio slots:** `itemPickup`, `trayCrash`, `crowdMurmur`, `glassClink`.
**Profile:** move 4.2, sprint 6, indoor camera 3.2 with max pitch 35, light 0.9, fog 0.008, amber kept.

**Stages:** N4a hall, items, HUD, goal. N4b guests, waiters, suit, bar scene.
**Done:** goal does nothing with 0-2 items; auto-player 3/3; suit survives a death; Restart clears it.
**Risk:** suit swap in mid-stride -> copy the `Speed` value to the new Animator.

---
# Night 5, 2014: the traffic jam
**Classes**
- `TrafficMode : CollectMode`: needs `sushi`.
- `TrafficGenerator` / `TrafficData`: lanes x slots, car type per slot, manholes, sushi cell, bike lanes.
- `MotorbikeRunner`: drives along one gap between lanes at 9 m/s, headlight and horn from 25 m away, pause 3-6 s (seeded) between runs. Contact -> `Kill(Hit)`.
- `PoliceEnd.DriveOff()`.

**Generator:** 4 car lanes (3.2 m) with 1.5 m gaps between, 16 slots of 6.5 m, about 78% filled. Sushi stand on a pavement at 35-60% of the way, police at the far end, 3 manholes, 2 of the 3 gaps have motorbikes.
**Proof, on a 0.5 m grid with the player's radius added to cars and manholes:**
1. start -> sushi -> police reachable by walking only; jumping is never needed.
2. Refuges (space between bumpers or an empty slot) at most 8 m apart along every motorbike gap: 25 m warning / 9 m/s = 2.8 s, in which he walks 10 m.
**Prefabs:** Kenney car kit, about 4.3 m long. Low cars get two boxes, bonnet (about 0.75 m) and roof (about 1.35 m), so he can jump up with 0.95 m; vans and trucks one box. Buildings at the sides, pavements, traffic lights. Motorbike: primitives with a seated rider. Manhole: B1 hole, round rim, cone beside it. Sushi: tray, at a small stand.
**End:** `BeforeEnd` (about 3 s): player hidden, police car leaves with blinking red/blue lights through a cleared lane, camera watches. Then B2 (head grab is skipped, because he is in the car).
**Shadow:** 25 m behind on the route (`shadowDistance = -25`: skip the "passed him" test), between cars, never closer. Clarity 0.6.
**Death:** Hit, Hole. Sushi is kept. **HUD:** "Get the sushi", then "The baby is coming! Reach the police". Checklist with one item.
**Audio slots:** `motorbikePass`, `carHorns`, `policeSiren`, `policeTalk`, `babyCry` (end).
**Profile:** move 3.8, sprint 5.8, jump 0.95, light 1.0, fog 0.008, blue kept.

**Stages:** N5a street, cars, sushi. N5b motorbikes, manholes, police, shadow.
**Done:** auto-player 3/3; standing on a bonnet and roof with feet within 3 cm; a refuge always reached in time in 20 simulated runs.
**Risk:** getting stuck between cars -> widen the gap, never shrink the capsule.

---
# Night 6, 2023: the house
**Classes**
- `HouseMode : CollectMode`: `noDeath`, needs `glove`, `photo`, `bottle`.
- `HouseGenerator` / `HouseData`: memory rooms, furniture list per room.
- `FightLines`: list of `{ string speaker, text; float seconds; AudioClip clip }`, one part per memory plus a few quiet lines for walking. The clip slots are empty; text shows meanwhile.

**The shell is fixed, the contents are generated.** 12 x 10 m, two floors, 2.8 m each, rooms at least 3.5 m wide, doorways 1.2 m, no doors.
- Ground: hall, living room, kitchen, dining room, study. Upstairs: landing, bedroom, bathroom, son's room next to the stairs, storage room.
- **Stairs:** 14 visible steps (rise 0.2, run 0.3, width 1.4) **without** colliders, over one smooth ramp box (about 34 deg, below the 45 limit). Open stairwell, railing collider at the sides. `jumpHeight = 0`.
- **Camera:** distance 2.2, shoulder 0.3, max pitch 30. Floors and walls on `LevelWalls`, furniture on `LevelProps`. The A4 height smoothing covers the climb.

**Generator:** three different memory rooms, never the living room, at least one on each floor, so he always passes his son's door. Furniture: each room has 4-8 wall places; the seed picks pieces from that room's list. Items stand on or beside furniture.
**Proof:** a 0.25 m grid per floor with the player's radius (0.35) added; the stairs link the floors. BFS from the front door must reach the middle of every room, the pickup point of every memory, and the couch.
**Prefabs:** shell by `Stage11Night6Builder`; Kenney furniture; glove, photo frame and bottle from primitives. Son: `Hero_Casual` tinted, sitting on his bed with his back to the door. First pass by his door -> line "He heard everything."
**Goal:** the couch trigger works after three memories. `BeforeEnd`: he sits on the couch (SittingIdle) 1.5 s.
**Shadow:** stands in the dark living room (`HoldAt`); fades when closer than 2 m and returns in the other corner. Also peeks past door frames. Clarity 0.8.
**HUD:** "Memories 0 / 3" and subtitles. After three: "Lie down on the couch".
**Audio slots:** one per fight line, `memoryPickup`, `floorCreak`, `clockTick`.
**Profile:** move 2.8, sprint 3.8, FOV 65, fog 0, sun low, warm lamps in rooms, dark living room lit by a blue window, ambient about 0.25 grey. Sharp image kept.

**Stages:** N6a shell, stairs, camera. N6b generator, memories, lines. N6c shadow, son, lights.
**Done:** 5 trips up and down the stairs: root height monotonic, no `Airborne`, camera height step < 0.03 m per frame, camera never inside a wall; `Kill` returns false; auto-player 3/3 seeds using the stairs link; 500/500 seeds.
**Risk:** camera in small rooms -> larger rooms first, then distance 1.8.

---
# Night 7: the accident
**Classes**
- `DriveMode : NightMode`: `OwnsCamera`, `LaneMover` with `Steer.Free`, player model hidden inside the car.
- `Vignette`: `Transform camFrom, camTo; float seconds; string subtitle; AudioClip clip`. `VignettePlayer.Play(Vignette[])`: Space, Enter or E skips the current one. Esc stays Pause.
- `Blackouts`: eyelids through a new `IntroSequence.SetEyes(float closed)`.
- `CrashSequence`: the end part of `AccidentSequence` (white, stop music, flatline) as its own class. `AccidentSequence` and `Level_Accident` stay in the project, unreferenced.

**Opening** (`Opening()`, sets built 200 m to the side; camera is placed in `OnLevelReady`, so the eyes open on scene 1):
1. Office, 12 s: he sits at a messy desk. "One more hour. Then home."
2. Bar, 12 s: the glass, SittingIdle. "Just one drink."
3. Car park, 10 s: he walks to the car. "Stop. Don't get in." Fade to the road.

**Drive:** three lanes in one direction, 20 m/s, about 45 s. A/D steers freely at 5 m/s. Slow side drift of 0.6 m/s that changes direction.
**Generator:** LaneParams on **relative** speed: all traffic moves at 10 m/s as one rigid group, so relative speed is 10 and the row order never changes. Rows every 20-28 m (relative), 1-2 cars per row, no `Low`, `reaction` 0.5, `laneChange` = lane width / (5 - 0.6), `blackout` 0.4-0.7 s in about a third of the gaps. The proof includes the blackout time, so there is always a passable gap. The last 80 m before the light are empty.
**Crash into traffic:** `Kill(Crash)` -> back to the start of the drive, traffic reset to its start positions.

**The red light:**
1. 80 m before: `NoDeath = true`, steering fades out, the car brakes by itself.
2. Last long blackout. The eyes open: red light, and the shadow in the crossing, clarity 1, lit by the headlights. 1.5 s.
3. The side car's position is calculated from the time left, so it **always** arrives. Horn, shake, hit.
4. `CrashSequence`: white 0.15 s, black, flatline 2 s, `Nm.CompleteNight()`. The screen is already covered, so no second flash. Then `EndingSequence` as it is.

**Prefabs:** road, rails, lamps and rain copied from `Level_Accident`; Kenney cars; Quaternius TrafficLight with an emissive lamp; two headlight spots; office and bar from furniture. Dark sky: camera background = fog colour, restored in `OnDestroy` as `AccidentSequence` does.
**HUD:** "A / D - steer", then nothing.
**Audio slots:** `officeAmbience`, `barAmbience`, `carEngine`, `blackoutBreath`, `trafficHorn`, `crashHit`. The generated horn stays as the default.
**Profile:** fog 0.018 (was 0.04), light 0.12, ambient dark blue, so cars are visible at least 60 m ahead.
**Restart / Continue:** start again from the opening scenes, which can be skipped.

**Stages:** N7a drive, traffic, blackouts. N7b red light, crash, ending. N7c opening scenes.
**Done:** auto-player reaches the light on 3/3 seeds without a crash; steering hard left, hard right or not at all in the last 80 m still ends in the crash; the ending and credits play and the save is cleared; each scene skips; Pause works in scenes, blackout and crash.
**Risk:** mode and ending fight for the camera -> the mode is destroyed before `EndingSequence.Play` (plan_AB B0).

---
# Order and overall risks
S1 -> S2 -> N1 -> S3 + N2 -> N3 -> N4 -> N5 -> N6 -> N7 -> finish (spec section 9).
Every night has `Scripts/Editor/Stage11NightNBuilder.cs`, menu `AwakeningAccident/Stage 11/Build Night N`. It is safe to rerun and touches only its own night's profile, kit and prefabs.

| Risk | Answer |
|---|---|
| Quaternius bodies next to realistic Mixamo ones | Hero and shadow stay Mixamo; keep others at a distance or lit from behind |
| Quaternius avatars not valid | Bone map in code, then recoloured Mixamo models |
| Too many real lights | Max 6 per night, no shadows on the small ones |
| Auto-player passes but the night is not fun | Manager plays each night once by hand through `keys` and checks the screenshots |
| Running out of effort | Cut order: N7c to still pictures, clown fade, bar scene, son's room line. Never cut proof, goal or death |
