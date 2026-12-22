# Stage 11 plan: Phase A (A1-A9) and Phase B (B1-B3)

Read-only analysis. Nothing here was run in Unity. "Evidence" = seen in code/meta/textures. "Hypothesis" = confirm with the numeric check first.
Paths are relative to `Assets/_Project/`. Runtime code in `Scripts/`, builders in `Scripts/Editor/`.

## Key findings
1. **All five animation FBXs have a broken avatar (A6, very likely part of A1, A5 and A9).** Each clip has `avatarSetup: 1` (CreateFromThisModel). The FBXs have no skin, so Unity took an animation pose as the T-pose. In the `humanDescription.skeleton` of `Anim/Running.fbx.meta`, `LeftLeg` = (.285,.011,-.004,-.959), about 33 deg of knee bend, `Hips` is tilted about 14 deg, and `LeftFoot` = (.081,-.883,-.383,.258). In `Characters/Kid_Timmy.fbx.meta`, a real T-pose, `LeftLeg` is about identity. `SittingIdle` uses a different wrong reference. Mapping (52 bones) is correct in all files, so the mapping is not the problem. Bone prefix (`mixamorig6`) and lengths of the clips equal Kid_Timmy, so its avatar can be copied.
2. **CharacterController skin width is 0.08** (`Game.unity` line 1373) and `ApplyMovement` puts the capsule bottom at local y=0: the character hovers about 8 cm.
3. **The Jump clip is frames 0-78** (about 2.6 s at 30 fps; the fps is inferred). Physics air time is 0.57-0.77 s, so mostly the wind-up plays in the air. The `Jump` trigger can also stay queued.
4. **Adult_Brian is bald** (his "hair" material serves only eyelashes; the scalp is plain skin). Teen_Bryce has tattoos on arms, hands and torso. **Hazard_Suit (Ch33)** has light skin, brown hair, navy suit, shirt and tie, with separate meshes: the ideal adult hero and shadow. Its face texture is near-identical to Bryce's.
5. The School/Office/City/Suburb kits are replaced in Phase C. Fix them cheaply; put the effort in shared code.

## Order and commits
A6 -> A1 -> A5 -> A2 -> A3 -> A4 -> A7 -> A8 -> A9 -> B0 (NightMode refactor, no behaviour change) -> B1 -> B2 -> B3 -> gate (7 nights + Windows build).
After A8, rerun the A1/A5/A6 checks, because the models change.

First add `Scripts/Editor/Stage11Checks.cs` (static methods for the bridge `call`, results through `Debug.Log("[CHECK] ...")`):
`LoadNight(string i)`, `Feet()`, `Legs()`, `JumpTrace()`, `CamTrace(string seconds)`, `Approach(string prefabName)`, `Coplanar()`, `Bike()`, `Seeds(string n)`.
Traces add a small sampling MonoBehaviour (editor assembly, or guarded by `#if UNITY_EDITOR`). `Feet` uses `SkinnedMeshRenderer.BakeMesh` and takes the lowest world vertex minus a ground raycast.

---
# PHASE A

## A6 Run animation (do first)
- **Cause:** finding 1.
- **Confirm:** `Legs()` for 3 s of running (Night 3): max sideways |ankle - hip| / height, and max foot yaw against the body. Expect large values before and a clear drop after.
- **Fix:** new `Scripts/Editor/Stage11AnimBuilder.cs`, `[MenuItem("AwakeningAccident/Stage 11/Build Animations")]`:
  - `static AnimationClip ImportClip(string file, bool loop, bool bakeY, float first = -1, float last = -1)`
  - `avatarSetup = CopyFromOther`, `sourceAvatar` = avatar sub-asset of `Kid_Timmy.fbx`. Keep `takeName`, so the clip fileID stays valid.
  - For Locomotion set `state.iKOnFeet = true`.
  - Edit `PlayerLocomotion.controller` **in place**. Do not delete it (Phase4Builder does), or scene GUID references break.
- **Rule for new Mixamo clips:** download for Timmy without skin and import through this method. If a clip comes from another rig, use the avatar of that same rig, imported in T-pose.
- **Done:** ankle offset < 0.10 x height, foot yaw < 25 deg on every hero model, plus one back and one side screenshot. No "Copied Avatar" import warnings.
- **Risk:** copy rejected -> download the clip with skin and build its avatar from the T-pose model.

## A1 Floating
- **Cause:** finding 2, plus wrong hip height from the wrong avatars; also `ApplyCharacter` scales the model but never aligns `bounds.min.y` to 0.
- **Confirm:** `Feet()`: gap of player root to ground (expect about 0.08) and sole to ground, per night, standing and moving.
- **Fix** in `NightManager.ApplyMovement`:
  ```csharp
  const float Skin = 0.02f;
  player.skinWidth = Skin; player.minMoveDistance = 0f;
  player.center = new Vector3(0, h / 2f + Skin, 0);   // capsule rests one skin width up, so the root is on the ground
  ```
  Add `NightProfile.footOffset` (metres, default 0), applied to the character's local y, only for a measured remainder per model.
- **Done:** standing |sole gap| <= 0.02 m in all 7 nights; walking/running, the lowest foot is within 0.03 m at contact.
- **Risk:** small skin can snag. If so use 0.03 and the same formula.

## A5 Jump
- **Cause (evidence):**
  - Wind-up plays in the air (finding 3).
  - `lockRootHeightY = true` bakes the clip's own rise into the pose, on top of the physics rise.
  - Exit needs `exitTime .25` (about 0.65 s) but a 0.6 m jump lands after 0.57 s. Jumping again while still in the Jump state leaves the trigger set (`canTransitionToSelf = false`), and a ghost jump plays later.
  - On the bike the trigger is never consumed (`IfNot Riding`).
- **Confirm:** `JumpTrace()`: per frame root y, state, normalizedTime, trigger. Cases: single, 3 in a row, walking, running.
- **Fix:**
  - Clip: find takeoff and landing frames numerically (lowest foot height over the clip) and trim `firstFrame/lastFrame` to them. Import with `bakeY = false`.
  - Controller: remove the `Jump` trigger. Add bool `Airborne` and float `JumpTime`. Jump state uses **Motion Time = JumpTime**. Locomotion -> Jump when Airborne and not Riding (0.05 s, no exit time). Jump -> Locomotion when not Airborne (0.12 s, no exit time). No Any State transition.
  - `ThirdPersonController`:
    ```csharp
    const float CoyoteTime = 0.1f, JumpBuffer = 0.12f;
    // takeoff: airborne = true; jumpV0 = v
    // walking off an edge: airborne = true after 0.12 s without ground; JumpTime starts at 0.5
    // JumpTime = clamp((jumpV0 - verticalVelocity) / (2 * jumpV0), 0, 0.95)
    // airborne = false when cc.isGrounded && verticalVelocity <= 0
    // CollisionFlags.Above -> verticalVelocity = min(v, 0)
    ```
- **Done:** 1 key press = exactly 1 Jump state entry, entry within 2 frames of takeoff, exit within 0.15 s of landing, 10 rapid presses leave no Jump state while grounded. Sole within 0.05 m of the root at takeoff.
- **Risk:** the pose shifts with Y not baked -> try "based upon Feet" (`heightFromFeet`).

## A2 Colliders match what is visible
- **Cause (evidence):** `LevelBuilder.AddWall` puts a 3 m high full-cell box on every blocked cell. Bike cells are 6x6 m around a thin barrier.
- **Important:** simply shrinking the colliders lets the player walk through blocked cells and skip hazards, which breaks what `Validate` proves. So the closing geometry must be **visible**.
- **Fix:** `TileKit` gets:
  ```csharp
  public enum BlockStyle { Solid, TreeNiche, EdgeBarrier }
  public BlockStyle blockStyle = BlockStyle.Solid;
  public GameObject[] edgePrefabs;   // hedge pieces or barriers
  public float trunkRadius = 0.3f;
  ```
  - `Solid` (school, office, city, suburb): model fills the cell. Box = cell footprint and **visible** height (minimum 1.4 m so it can't be jumped).
  - `TreeNiche` (park): the tree gets a trunk capsule. The first floor-side edge (fixed order) stays open; every other edge gets a visible bush hedge with a matching box, just inside the cell. The cell becomes a dead-end niche: you can touch the trunk, not pass. A blocked cell with no floor neighbour needs only the tree. Border-ring cells never open.
  - `EdgeBarrier` (bike): one visible barrier along each floor/blocked edge, box = its bounds. Nothing in the middle.
  - Helpers: `static void SpawnEdge(Transform root, TileKit kit, Vector3 cellPos, Vector2Int dir, System.Random rng)`, `static void AddBox(GameObject go, Bounds localBounds, int layer)`, `static void AddTrunk(GameObject go, float radius, float height, int layer)`.
  - Safety walls stay only at the **outer** side of the border ring, where they can't be felt.
  - Use a separate per-cell RNG (as `FillCell` does), so current layouts stay the same.
  - New layer `LevelProps` for trunks, hedges and barriers. `LevelWalls` = buildings, walls, ceiling, safety walls.
  - Kits are set by `Scripts/Editor/Stage11LevelBuilder.cs`, "Build Level Kits".
- **Confirm/Done:** `Approach(prefab)` drives the player at a model: stop distance from the visible surface <= player radius + 0.1 m (before: > 0.5 m). A flood fill with the real capsule finds no reachable point outside floor cells and niches, and no route past a hazard.
- **Risk:** gaps at corners -> edges span the full cell length and overlap at corners.

## A3 Camera jumps near bushes
- **Cause:** the camera mask (257 = Default + LevelWalls) hits the A2 boxes above half-metre bushes; distance snaps inward in one frame.
- **Fix:** camera mask = Default + LevelWalls, **not** LevelProps. Put the player on built-in layer `Ignore Raycast`, so the cast can't hit its own capsule. In `ThirdPersonCamera` keep the instant pull-in for real walls, and pull out slowly only after 0.15 s without a hit.
- **Confirm/Done:** `CamTrace(30)` along hedges and trees: max change of `currentDistance` per frame < 0.05 m. Against a building: camera point never inside a collider (`Physics.CheckSphere` 0.05).
- **Risk:** the camera may pass through a tree crown. If it looks bad, hide the renderers of a prop within 0.5 m of the camera.

## A4 Zoom while jumping indoors
- **Cause (evidence + arithmetic):** the target sits at 0.9 x 1.65 = 1.49 m. At pitch 12 deg and 3.2 m distance the camera is about 0.67 m higher: 2.15 m standing, about 3.15 m at the top of a 1 m jump. The ceiling is at 3.0 m and the cast radius is 0.25 m.
- **Fix:** `ThirdPersonCamera` keeps `pivotY` = height of the **last ground** + target offset. Grounded: SmoothDamp 0.12 s (also smooths stairs and car roofs). Airborne: hold; if the player falls below that ground, follow down.
  `public void SetGround(float y, bool grounded)` is called by the controller; `SnapBehind` resets it.
- **Done:** `CamTrace` during 5 jumps, Nights 3 and 4: `currentDistance` changes < 0.02 m.

## A7 Wall flicker, Night 3
- **Cause (evidence in `Phase6Builder.Room`):** four full-length 0.2 m thick walls overlap at the corners. The end cap of one lies in the same plane as the outer face of the next.
- **Confirm:** `Coplanar()` lists overlapping same-facing coplanar rectangles; expect the 0.2 m corner strips.
- **Fix:** faces 1 and 3 get length `cell - 2 x thickness`. Same helper for `Cubicle` and `FencedTree`: `static void FourFaces(Transform root, string model, float cell, float height, float thickness)` in `Stage11LevelBuilder`. Overwrite the prefabs at the same path.
- **Done:** `Coplanar()` = 0 and no flicker in two screenshots from 1 cm apart. Rule for later nights: no overlapping coplanar faces; offset by 1 cm.
- If flicker stays: check shadow acne (light bias) next.

## A8 One person
**Options, in order:**
1. **Recommended.** Built by `Scripts/Editor/Stage11HeroBuilder.cs` into `Prefabs/Hero/`:

| Prefab | Model | Used in | Work |
|---|---|---|---|
| `Hero_Kid` | Kid_Timmy | 1, 2 | shift skin to the adult tone, auburn hair to the same brown, cap to navy |
| `Hero_Casual` | Teen_Bryce | 3, 4 before the suit, 6 | remove tattoos and logo, brown hair, new shirt colour per night |
| `Hero_Suit` | Hazard_Suit (Ch33) | 4 after the suit, 5, 7, **and the shadow** | as is |

2. If Timmy looks too cartoonish next to the others: `Hero_Casual` scaled down, head bone x1.3 (set in LateUpdate by a small `BodyProportions` component). Also the fallback for the Night 1 baby.
3. If the retouched Bryce looks bad: `Hero_Suit` for all ages 18+, with the suit recoloured.
4. Only then fetch another Mixamo character.

- **Textures:** a Python/PIL script (available in device_bash) writes **new** files into `Art/Mixamo/Characters/Hero_Textures/`; originals untouched. Tattoos: only inside the skin UV islands (torso top-left, hands middle-right, arms bottom-right), replace with a wide median of the surrounding skin; mask out the head island. Shirt: a greyscale copy as a separate material on the `Ch42_Shirt` renderer, tinted per night. Check the normal map for tattoo relief.
- **Hair:** enable alpha clip on hair and eyelash materials (`_AlphaClip`, `_ALPHATEST_ON`, cutoff 0.4). `RemapMaterials` never does.
- Ch33's shirt and body appear to be only partly modelled under the jacket. Do not hide the jacket.
- **Hazards:** `Hazard_Passerby` and `Hazard_CartWorker` use the hero's new body. Switch them to Adult_Brian.
- `NightProfile`: `Material shirtMaterial` (empty = default).
- **Done:** one editor screenshot of all ages in a row at real heights; no tattoos in close-ups of arms and hands.

## A9 Bike pose
- **Cause:** `SittingIdle` is a chair pose with a broken avatar, and nothing ties hands, feet or hips to the bike.
- **Fix:**
  - Layer IK Pass on (`layers[0].iKPass = true`; assign the layers array back).
  - Bike prefab gets empty points `Seat`, `GripL/R`, `PedalL/R` (pedals under a `Crank` pivot).
  - New `Scripts/HeroIK.cs` on the Animator object:
    ```csharp
    public enum HeroPose { None, Ride, HeadGrab }
    public class HeroIK : MonoBehaviour {
        [SerializeField] float headHalfWidth = 0.09f;   // x height
        public void Ride(BikeRig bike);
        public void GrabHead(float seconds);            // blends weight 0 -> 1
        public void Clear();
        void OnAnimatorIK(int layer);
    }
    public class BikeRig : MonoBehaviour { public Transform seat, gripL, gripR, pedalL, pedalR, crank; }
    ```
  - Ride: `bodyPosition` over the seat, 12-15 deg forward lean, hands to grips, feet to pedals, knee hints forward, elbow hints down/out.
  - `BikeWheels` also turns the crank and reads `NightManager.Instance.PlayerSpeed`.
- **Done:** `Bike()`: hips over seat <= 0.05 m, hands to grips and feet to pedals <= 0.04 m through a full pedal turn, plus one side screenshot.
- **Risk:** arms too short -> move the handlebar in the prefab, not the IK.

---
# PHASE B

## B0 NightMode: the one extension point
`NightProfile.modePrefab` (empty = `WalkMode`). `NightManager` always has a mode, so it never branches on the night. Each night adds one `NightMode` subclass and its prefab.

```csharp
public abstract class NightMode : MonoBehaviour
{
    protected NightManager Nm; protected NightProfile Night; protected LevelInfo Level;
    public void Bind(NightManager nm, NightProfile night);

    // level: default = tileKit + LevelGenerator, else levelPrefab
    public virtual LevelInfo BuildLevel(Transform parent);
    public virtual void OnLevelReady(LevelInfo level) { Level = level; }  // add controller, chasers, UI

    // input. default = ThirdPersonController / ThirdPersonCamera
    public virtual bool MoveOn { get; set; }
    public virtual bool LookOn { get; set; }
    public virtual float Speed => Nm.Controller.CurrentSpeed;
    public virtual bool OwnsCamera => false;      // true: ThirdPersonCamera off, the mode moves the camera

    // flow
    public virtual IEnumerator Opening() { yield break; }     // after eyes open, before input
    public virtual void OnStarted() { }
    public virtual bool NoDeath => Night.noDeath;
    public virtual IEnumerator DeathPose(DeathCause cause);   // default: fall
    public virtual void OnRespawn() { }                       // reset chasers, keep or clear items
    public virtual bool CanComplete => true;
    public virtual void OnGoalBlocked() { }                   // e.g. "2 of 3 items"
    public virtual IEnumerator EndPose();                     // default: head grab
}
public sealed class WalkMode : NightMode { }
```

**NightManager changes**
- `SetPlayerInput(move, look)` -> `mode.MoveOn = move; mode.LookOn = look;` and locks the cursor when move is on (moved out of the controller's `OnEnable`). `IsInputOn`, `IsLookOn`, `PlayerSpeed` read the mode.
- `ThirdPersonController.InputEnabled` replaces switching the component off. With input off it still applies gravity and slows to a stop, so nobody freezes in mid-air. It returns early if `cc.enabled` is false. `Footsteps` checks `InputEnabled`.
- `LoadNight` order: remove old mode and level (`SetActive(false)` **before** `Destroy`, so old colliders vanish at once) -> create and `Bind` mode -> look, character, movement, camera -> `BuildLevel` -> place player + `Physics.SyncTransforms()` -> `OnLevelReady` -> shadow -> intro -> `Opening` -> input on -> `OnStarted`.
- If `OwnsCamera`: `cam.enabled = false` and skip `WakeZoom`. Re-enable at each `LoadNight`.
- Destroy the mode before `EndingSequence.Play`, so it can't fight for the camera.
- `public Animator SetCharacter(GameObject prefab, float height)` (Night 4 suit swap). Shared spawn code moves to `static class CharacterFactory { public static GameObject Spawn(GameObject prefab, Transform parent, float height, RuntimeAnimatorController ctrl, out Animator anim); }`, also for the shadow and later soldiers and guests.

**How the rest works with it**
- **Pause:** `PauseMenu` stays as it is. It saves and restores the two flags. All modes use scaled time only. Modes read keys only when `MoveOn`.
- **Restart / Continue:** both reload the scene and call `LoadNight(i)`, so mode state is rebuilt and the same seed gives the same level. Progress inside a night is not saved.
- **Respawn:** see B1; the mode only implements `OnRespawn`.
- **CompleteNight:** returns `bool`, false if busy or `!mode.CanComplete`.
- **GoalTrigger:** sets `used` only if `CompleteNight()` returned true (today it burns the goal while busy). Also check in `OnTriggerStay`; call `OnGoalBlocked` only on enter.

| Night | Class | Overrides |
|---|---|---|
| 1 | `CrawlMode` | OnLevelReady (spider, clown), OnRespawn |
| 2 | `RunnerMode` | BuildLevel, MoveOn, Speed, OwnsCamera, OnRespawn |
| 3 | `WalkMode` | new kit only |
| 4, 5, 6 | `CollectMode` (small subclasses if needed) | CanComplete, OnGoalBlocked; Night 6: BuildLevel + `noDeath` |
| 7 | `DriveMode` | BuildLevel, MoveOn, OwnsCamera, Opening (skippable scenes), OnRespawn, EndPose |

For riding and driving, the `Player` object keeps moving and the vehicle is a child, so triggers with tag `Player` still work.
Generators: `static XLevel Generate(int seed, XParams p, out int attempts)`, params on the mode prefab, one line in `Stage11Checks.Seeds`.

- **Done:** 7 nights behave as before; Pause, Resume, Restart and Continue work in Nights 1, 2 and 7; F9 still works; the ending plays.
- **Risk:** biggest refactor in the plan. Keep it a separate commit with no new behaviour. `AccidentSequence` uses `SetPlayerInput`, `Player`, `PlayerCamera`, `Transition`, `CreateShadowCopy`: keep those names.

## B1 Death and return
```csharp
public enum DeathCause { Hit, Hole, Caught, Crash }
public bool Kill(DeathCause cause = DeathCause.Hit);   // false if busy, NoDeath, or < 1 s after a respawn
public void Respawn() => Kill();                       // old callers keep working
```
Sequence (about 2.2 s, scaled time): `busy = true`, input off -> `mode.DeathPose` 0.8 s -> fade to black 0.5 -> place player, clear pose, `mode.OnRespawn()`, `shadow.ResetTo()` -> hold 0.2 -> fade in 0.6 -> input on, `busy = false`.
- `TransitionEffect`: `public IEnumerator Fade(Color color, float from, float to, float seconds)`.
- Default `DeathPose`: Hit/Caught/Crash tilt `Visual` 85 deg around the feet with ease-in. It needs no clip and works for the baby and the bike. Hole: nothing extra, gravity drops him. If a Mixamo fall clip is added later, play a `Death` state instead. Reset `Visual` rotation on respawn.
- `KillZone` gets `public DeathCause cause`. If `NoDeath` and he falls out of the world, just place him at the start.
- Safety KillZone 6 m under every generated level.
- Empty AudioClip slots on NightManager: `deathSound`, `fallSound`.

**Holes**
- `Tile { Blocked, Floor, Hole }`, `GeneratorParams.holes = 0`, `LevelData.holes`.
- Placement, after hazards: pick cells next to a path cell, never on the path, a patrol, start, goal or next to the start. Fewer placed than asked -> reject the attempt.
- `Bfs` walks only on `Floor`, so `Validate` proves the level is finishable **without** touching a hole. With `holes = 0` make no RNG calls: current seeds stay identical.
- `LevelBuilder`: with holes, build the ground as row strips that skip hole cells; add dark pit walls and floor 3 m down, a visible rim, and a KillZone at y = -1.2. Without holes keep the single slab.
- **Done:** two hazards touched in the same frame = 1 death; duration 2-3 s; Pause during fall and during fade resumes correctly; Restart during death works; hole death works; 200 seeds with 2 holes each: all valid. Turn holes on in Night 1 only for the test; final counts belong to Phase C.
- **Risk:** the pause panel must draw above the fade (check canvas sort order).

## B2 End of night
- **Cause of the dead pause:** `TransitionEffect.FlashIn` waits `beepSeconds - flashSeconds` = 2.2 s while input is off.
- **Flow:** goal -> `busy`, input off -> **at the same time** `mode.EndPose()` and `FlashIn()`. Arms start on frame 1, hands on the head at 0.35 s, white starts at 0.7 s, full at 1.05 s, hold 0.3 s, next night loads.
- `FlashIn(float delay = 0.7f, float flash = 0.35f, float hold = 0.3f)`; the beep is made to that length. New empty slot `headPainClip` (empty = current beep).
- `HeroIK.GrabHead(0.35f)`: hands to the head bone +/- `headHalfWidth x height`, elbows out, body leaning about 15 deg forward. IK is the main solution, not a clip, because it works while walking, riding and driving. In the air, gravity lands him.
- `transition.Covered` (Night 7) skips pose and flash, as now.
- **Done:** hands within 0.05 m of the target at 0.4 s, first white frame <= 0.8 s after the trigger, no idle frames; screenshot at 0.5 s for the kid, an adult and the bike.

## B3 The shadow
**Model:** `Hero_Suit` for all nights, height 1.8. New `NightManager.shadowPrefab`. `CreateShadowCopy(parent)` keeps its signature and uses it.

**LevelInfo**
```csharp
[System.Serializable] public struct CoverSpot {
    public Vector3 center;    // solid block: a point just inside it. tree: trunk centre
    public float radius;      // 0 = solid block, > 0 = trunk
    public Vector3 peekDir;   // zero = left or right of the player's line. up = peeks over a wall
    public float arc;         // position along the route
}
public List<CoverSpot> cover = new();
public float ArcAt(Vector3 p); public Vector3 PointAt(float arc); public float RouteLength { get; }
```
`ArcAt` and `PointAt` move here from `ShadowFigure`; chasers can use them too. `LevelBuilder` fills `cover`: trunks near the route, and block corners next to it. Modes with their own level add their own spots. Phase B uses the kits as they are.

**ShadowFigure (rewrite in place, no collider)**
- States: `Waiting -> Peeking -> Watching -> Hiding -> Waiting`.
- *Waiting*: choose the spot closest to `playerArc + shadowDistance`, not the last one, at least `hideDistance` ahead. None -> stay hidden, retry every 0.5 s. After 0.5-1.5 s (seeded RNG) go on.
- *Peeking*: slide out 0.45 m in 0.5 s. Hidden point: solid = centre (inside the block); trunk = opposite side from the player, updated while he moves.
- *Watching*: hide if looked at for `lookSeconds` = 1 (within 12 deg of the camera centre and a clear line), if the player is closer than `hideDistance` = min(4, 0.6 x shadowDistance), if he passed it, or after 8 s.
- *Hiding*: back in 0.25 s, then a new spot.
- API: `Init(LevelInfo level, Transform player, Camera cam, float distance, float clarity, int seed)`, `Show()`, `ResetTo()`, `HoldAt(Vector3 pos, Quaternion rot)`, `Release()`. `HoldAt` serves the bar toast (4), the far follower (5) and the dark living room (6).

**Clarity**: `[Range(0,1)] public float shadowClarity` in `NightProfile`: 0, .15, .3, .45, .6, .8, 1.
`ShadowSelf.shader` gets `_Clarity`, `_BaseMap`, `_Cutoff`; one material copy per source material, keeping its texture:

| | 0 | 1 |
|---|---|---|
| Edge fade: `smoothstep(0, lerp(0.9, 0.05, c), NdotV)` | soft, smoky | sharp |
| Vertex wobble along normals | 4 cm | 0 |
| Alpha | 0.7 | 1 |
| Colour: `lerp(black, texture x 0.4 desaturated + simple light, smoothstep(0.4, 1, c))` | black | dark, face readable |

Use `ZWrite On`, otherwise the inner meshes (eyes, shirt) show through. Hair uses alpha clip. Still no fog. `_BaseColor.a` stays the fade.
- **Done:** one strip of 7 close-ups, blurry to a clear face. Debug log over a full Night 1 and Night 4: at least 3 different spots, hides after about 1 s of looking and when close, no collider on the object, never inside the player's path. Update `DebugMenu` and `AccidentSequence` if needed; Night 7 shows clarity 1.
- **Risk:** too few spots -> also use the hedge ends. `shadowDistance` = 5 in Night 6 is short: `hideDistance` becomes 3.

## Gate before Phase C
1. All 7 nights to the credits, no debug keys; 0 Console errors.
2. Pause, Restart Night and Continue in each night.
3. `Seeds(200)` for each generated night.
4. Windows build. Old Phase builders must not be rerun: they overwrite profiles, kits and prefabs.
5. Report assets no longer referenced: at least YoungMan_Remy.

## Watch list
- Unverified: 30 fps for the clips, how much of the floating comes from the avatars, how Timmy looks next to Ch33, how the retouched skin looks.
- `runInBackground` is 0. Turn it on for tests (approved in the spec).
- Empty audio slots so far: `deathSound`, `fallSound`, `headPainClip`.
