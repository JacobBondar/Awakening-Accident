# Shared API after Phase B (for the night developers)

## Adding a night
`NightProfile.modePrefab` = prefab with one `NightMode` subclass (empty = `WalkMode`). Other new profile fields: `objective` (stored only, no HUD yet), `ambient` (alpha 0 = scene default), `noDeath`, `shadowClarity` 0..1, `shadowDistance` (preferred metres, 0 = no shadow), `generator.holes`.
Rules: scaled time only (`deltaTime`, `WaitForSeconds`); read keys only when `MoveOn`; build under the given parent.

```csharp
abstract class NightMode : MonoBehaviour {
  protected NightManager Nm; NightProfile Night; LevelInfo Level;
  virtual void Bind(NightManager nm, NightProfile night);         // call base
  virtual LevelInfo BuildLevel(Transform parent);                 // default tileKit+generator (seed+1 retries) or levelPrefab
  virtual void OnLevelReady(LevelInfo level);                     // call base; player is already placed
  virtual bool MoveOn, LookOn {get;set;}                          // default ThirdPersonController / ThirdPersonCamera
  virtual float Speed; virtual bool OwnsCamera => false;          // true: ThirdPersonCamera disabled, no wake zoom
  virtual IEnumerator Opening(); virtual void OnStarted();
  virtual bool NoDeath; virtual IEnumerator DeathPose(DeathCause cause); virtual void OnRespawn();
  virtual bool CanComplete => true; virtual void OnGoalBlocked(); // blocked fires on entering the goal
  virtual IEnumerator BeforeEnd();                                // input off, before head grab + flash
  virtual IEnumerator EndPose();                                  // runs in parallel with the flash
}
```
Order in LoadNight: Bind, look, character, movement, camera, BuildLevel, place player, OnLevelReady, shadow, intro, Opening, input on, OnStarted.
A mode with OwnsCamera must override DeathPose(Hole) (default uses ThirdPersonCamera.watchOnly) and move the camera itself.

## NightManager (NightManager.Instance)
```csharp
static int? TestSeed; int Seed; int CurrentNight; NightProfile Profile; NightMode Mode; LevelInfo Level; bool Busy; bool Riding;
Transform Player; ThirdPersonController Controller; ThirdPersonCamera PlayerCamera; float PlayerSpeed; ShadowFigure Shadow; // may be null
bool Kill(DeathCause cause = Hit);      // Hit, Hole, Caught, Crash. false if busy, noDeath, or < 1 s after a respawn
bool CompleteNight();                   // false if busy or !CanComplete
void SetPlayerInput(bool on); void SetPlayerInput(bool move, bool look); bool IsInputOn, IsLookOn;
void SetBody(float height, float radius, float cameraHeight);     // capsule + camera target
Animator SetCharacter(GameObject prefab, float height, Material shirt = null);  // swap body any time; removes a vehicle
IEnumerator TipOver(float degrees, float seconds);                // tilts Visual, reset on respawn
GameObject CreateShadowCopy(Transform parent);                    // static figure with ShadowSkin
TransitionEffect Transition; IntroSequence Intro; Light Sun; Volume GlobalVolume; Transform LevelRoot;
static int DeathState, AgonyState;      // PlayerLocomotion states, no transitions: CrossFade in, respawn resets
```
Falling 12 m below the spawn point always counts as Kill(Hole). `KillZone.cause` + trigger collider = death on touch.
Controller: `InputEnabled` (gravity goes on when false), `ResetMotion()`, `Animator`, `CurrentSpeed`, `Airborne`.
Transition: `Fade(color, from, to, seconds)`, `FlashIn(delay .7, seconds .35, hold .3)`, `Cover`, `Clear`, `Covered`.
`CharacterFactory.Spawn(prefab, parent, height, controller, out Animator anim)` for NPCs.

## LevelInfo
```csharp
Transform spawnPoint; List<Vector3> route; List<CoverSpot> cover; bool crowded;  // crowded: shadow peeks from closer
float ArcAt(Vector3 p); Vector3 PointAt(float arc); float RouteLength;
void AddTrunk(Vector3 center, float radius); void AddCorner(Vector3 corner, Vector3 faceA, Vector3 faceB);
void AddBox(Bounds b); void AddOver(Vector3 edge, Vector3 towardPlayer, float height); // peeks over a low wall
```
Fill `route` BEFORE adding cover (arc is computed on add). No route is allowed (arc 0, chosen by distance and sight only).
Cover needs a real collider that blocks sight, otherwise the spot is never used. Trees without a crown collider: `TreeCrown`.
`LevelBuilder.AddFallZone(root, localCenter, size)`.

## ShadowFigure (Nm.Shadow)
```csharp
enum State { Waiting, Peeking, Watching, Hiding, Held }  State Now; int Peeks;
float lookSeconds = 1, lookAngle = 12, hideDistance, peekSeconds, hideSeconds, maxWatch;   // tune in OnLevelReady? NO: shadow is created after it; use Opening/OnStarted
void HoldAt(Vector3 pos, Quaternion rot); void Release(); void ResetTo(); void Show();
```
No collider. Always Hero_Suit, 1.8 m. HoldAt fades in and stays until Release (ResetTo after a death does not cancel it).
`ShadowSkin.Dress(Material shadow, float clarity)`, `ShadowSkin.Alpha`.

## HeroIK (on the hero's Animator object, always present)
```csharp
void Ride(BikeRig rig, float characterHeight); void GrabHead(float seconds); void ReleaseHead(); void Clear();
```
GrabHead is hand IK for seated/riding poses. Walking uses the Agony clip.

## Clips imported (Art/Mixamo/Anim, Timmy avatar)
Crawling, Driving, Drinking, Dancing, Clapping (loop), Agony, FallingDown, Salute (once). Get one with `Stage11AnimBuilder.Clip("Name")` (editor).

## Test helpers (bridge `call`)
`Stage11Flow.`: `Watch s`, `Now`, `Click button`, `AutoWalk realSeconds` (plays with keys, grid nights + straight roads, avoids Hazard), `RestartAll`, `KillTwice`, `Holes "night n"`, `AtHole dist`, `Seeds n`, `Seed n`, `EndPose`, `Shadow "s [shot]"`, `ShadowZoom name`, `Clarity name`, `Hold`, `Release`, `Dump`.
Esc in the bridge: after opening Pause send `keys W 0.05` before the next `keys Escape 0.05` (key release waits for game time).
Builder: menu `AwakeningAccident/Stage 11/Build Shared Systems` (re-runnable; it resets shadowClarity to the plan values).
