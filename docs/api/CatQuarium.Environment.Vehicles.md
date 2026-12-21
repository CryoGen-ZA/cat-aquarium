# CatQuarium.Environment.Vehicles

[API index](README.md)

## ArcadeWheel

```csharp
public class ArcadeWheel : MonoBehaviour
```

Source: [ArcadeWheel.cs](../../Assets/CatQuarium/Scripts/Environment/Vehicles/ArcadeWheel.cs)

A raycast wheel, ported from Delivery Mayhem. Its object is a fixed anchor on the body at the axle; steering is applied in maths, and only the visuals turn.

**Properties**

```csharp
public bool Steers { get; }
```

```csharp
public bool Powered { get; }
```

```csharp
public Transform SteerPivot { get; }
```

```csharp
public Transform Mesh { get; }
```

```csharp
public float SteerAngle { get; set; }
```

Current steer angle in radians, positive to the right.

```csharp
public float Offset { get; set; }
```

Height of the wheel's centre relative to the anchor, set by the suspension.

```csharp
public bool IsGrounded { get; }
```

```csharp
public Vector3 GroundPoint { get; }
```

```csharp
public Vector3 GroundNormal { get; }
```

```csharp
public Vector3 Forward { get; }
```

```csharp
public Vector3 Right { get; }
```

```csharp
public Vector3 Up { get; }
```

**Methods**

```csharp
public void Probe(float rayLength, int mask)
```

Looks for the ground below the anchor.

## Bicycle

```csharp
public class Bicycle : NetworkBehaviour, IInteractable
```

Source: [Bicycle.cs](../../Assets/CatQuarium/Scripts/Environment/Vehicles/Bicycle.cs)

A networked bicycle with two seats, after Delivery Mayhem's NetworkMotorbike. Whoever drives owns it and simulates it; the host does when nobody drives. Others see a kinematic body moved by its NetworkTransform. The host decides who sits where.

**Properties**

```csharp
public BicycleSO Config { get; }
```

```csharp
public bool HasDriver { get; }
```

```csharp
public bool IsFull { get; }
```

```csharp
public bool HasParcel { get; }
```

A parcel sits on the passenger seat.

```csharp
public Transform ParcelSeat { get; }
```

Where a loaded parcel sits: on the passenger seat.

```csharp
public bool IsEmpty { get; }
```

**Methods**

```csharp
public override void OnStartServer()
```

```csharp
public override void OnStartClient()
```

```csharp
public override void OnStopNetwork()
```

```csharp
public string GetPrompt(PlayerInteractor who)
```

```csharp
public void Interact(PlayerInteractor who)
```

```csharp
public void Mount(NetworkObject rider)
```

Seats a player in front if that is free, otherwise behind. Host only.

```csharp
public bool TryLoad()
```

Takes the passenger seat for a parcel, if nobody is on it. Host only.

```csharp
public void ClearLoad()
```

Frees the passenger seat of a parcel. Host only.

```csharp
public void Dismount(NetworkObject rider)
```

Frees a player's seat. The host takes over a bicycle its driver leaves. Host only.

**Network calls**

```csharp
[ServerRpc]
private void ServerReport(Vector3 linear, Vector3 angular, float steer, Channel channel = Channel.Unreliable)
```

```csharp
[ObserversRpc]
private void ObserversSteer(float steer, Channel channel = Channel.Unreliable)
```

```csharp
[TargetRpc]
private void TargetHandOver(NetworkConnection driver, Vector3 linear, Vector3 angular)
```

## BicycleMotor

```csharp
public class BicycleMotor : MonoBehaviour
```

Source: [BicycleMotor.cs](../../Assets/CatQuarium/Scripts/Environment/Vehicles/BicycleMotor.cs)

Semi-arcade raycast vehicle simulation, ported from Delivery Mayhem's motorbike. `Bicycle` calls `Simulate` each physics step on the machine in control; elsewhere only the wheels are animated.

**Properties**

```csharp
public BicycleSO Config { get; }
```

```csharp
public Rigidbody Body { get; }
```

```csharp
public float Wheelbase { get; }
```

```csharp
public bool IsSimulatedLocally { get; set; }
```

False where the body is moved by the network rather than simulated.

```csharp
public float SteerAngle { get; }
```

Steer angle of the front wheel in radians, positive to the right.

**Methods**

```csharp
public void SetRemoteSteer(float radians)
```

The steer angle received from whoever is driving.

```csharp
public static float MaxSteer(BicycleSO bike, float speed, float wheelbase)
```

The front wheel angle limit at a speed, in radians: v² · tan δ / wheelbase stays within the grip.

```csharp
public static float DriveScale(BicycleSO bike, float speed, float throttle, bool sprint, float boost = 1f)
```

Share of the drive force left at a forward speed: full until close to the limit in the direction pedalled. `boost` scales the forward limits.

```csharp
public static float HillBoost(BicycleSO bike, Vector3 groundNormal, Vector3 direction)
```

Extra acceleration for pedalling towards `direction` uphill; zero on the flat and downhill.

```csharp
public static Vector3 TargetUp(Vector3 groundNormal, Vector3 forward)
```

The up direction a bicycle is righted towards: level from side to side, but pitched with the ground.

```csharp
public void Simulate(float throttle, float steer, float brake, bool sprint, float deltaTime, float boost = 1f)
```

Runs one physics step.

- `throttle`: -1 (backwards) to 1.
- `steer`: -1 (left) to 1.
- `brake`: 0 to 1. Slows to a standstill without ever reversing.
- `boost`: Scales the pedal force and forward speed limits.

## BicycleSO

```csharp
public class BicycleSO : ScriptableObject
```

Source: [BicycleSO.cs](../../Assets/CatQuarium/Scripts/Environment/Vehicles/BicycleSO.cs)

Tuning for bicycles: how they drive, stay upright, lean and are filmed.

**Properties**

```csharp
public float TopSpeed { get; }
```

```csharp
public float SprintSpeed { get; }
```

```csharp
public float ReverseSpeed { get; }
```

```csharp
public float PedalForce { get; }
```

```csharp
public float HillAssist { get; }
```

```csharp
public float BrakeDeceleration { get; }
```

```csharp
public float Drag { get; }
```

```csharp
public float ParkingBrake { get; }
```

```csharp
public float TurnSpeed { get; }
```

```csharp
public float MaxTurnDegrees { get; }
```

```csharp
public float CornerGrip { get; }
```

```csharp
public float MinTurnDegrees { get; }
```

```csharp
public float Mass { get; }
```

```csharp
public float SpringStrength { get; }
```

```csharp
public float CompressionDamping { get; }
```

```csharp
public float ReboundDamping { get; }
```

```csharp
public float WheelRadius { get; }
```

```csharp
public float RayLength { get; }
```

```csharp
public float UprightFrequency { get; }
```

```csharp
public float UprightDamping { get; }
```

```csharp
public Vector3 AirborneCentreOfMass { get; }
```

```csharp
public float MaxLeanAngle { get; }
```

```csharp
public float LeanSmoothTime { get; }
```

```csharp
public float MaxLeanRate { get; }
```

```csharp
public float RecoverSmoothTime { get; }
```

```csharp
public float MaxRecoverRate { get; }
```

```csharp
public float MinLeanSpeed { get; }
```

```csharp
public float FullLeanSpeed { get; }
```

```csharp
public float CameraDistance { get; }
```

```csharp
public float CameraHeight { get; }
```

```csharp
public float CameraTilt { get; }
```

```csharp
public float PassengerCameraDistance { get; }
```

```csharp
public float PassengerCameraHeight { get; }
```

```csharp
public Vector2 PassengerPitchLimits { get; }
```

```csharp
public float MaxWadeDepth { get; }
```

## BicycleStand

```csharp
public partial class BicycleStand : MonoBehaviour, IInteractable
```

Source: [BicycleStand.cs](../../Assets/CatQuarium/Scripts/Environment/Vehicles/BicycleStand.cs)

Where bicycles come from. The host keeps one per player, and brings the empty ones back when asked.

**Properties**

```csharp
public static BicycleStand Instance { get; }
```

The scene's stand, if it has one.

**Methods**

```csharp
public string GetPrompt(PlayerInteractor who)
```

```csharp
public void Interact(PlayerInteractor who)
```

```csharp
public void Add()
```

Puts out another bicycle. Host only.

```csharp
public void RemoveOne()
```

Takes one empty bicycle away, preferring one standing here. Host only.

```csharp
public void Recall()
```

Brings every empty bicycle that is elsewhere back here. Host only.

```csharp
public static int PlaceAt(Vector3 position, IReadOnlyList<Vector3> places)
```

The place a position stands in, or -1.

```csharp
public static int FreePlace(IReadOnlyList<Vector3> places, IReadOnlyList<Vector3> bicycles)
```

The first place with no bicycle standing in it, or -1 if all are taken.

```csharp
public static int ChooseToRemove(IReadOnlyList<bool> empty, IReadOnlyList<bool> home)
```

An empty bicycle that is home, else any empty one, else -1: one being ridden is never removed.

## BikeLean

```csharp
public class BikeLean : MonoBehaviour
```

Source: [BikeLean.cs](../../Assets/CatQuarium/Scripts/Environment/Vehicles/BikeLean.cs)

Visual-only lean into corners, ported from Delivery Mayhem. The physics body stays upright; only the visuals under leanPivot roll, from the front wheel angle and speed, so every machine computes the same lean.

## BikeSeat

```csharp
public enum BikeSeat
```

Source: [BikeSeat.cs](../../Assets/CatQuarium/Scripts/Environment/Vehicles/BikeSeat.cs)

A place on a bicycle.

**Values**

```csharp
Driver
```

```csharp
Passenger
```

## NoRidingZone

```csharp
public class NoRidingZone : MonoBehaviour
```

Source: [NoRidingZone.cs](../../Assets/CatQuarium/Scripts/Environment/Vehicles/NoRidingZone.cs)

A rectangle of ground that bicycles cannot be ridden into.

**Methods**

```csharp
public bool Blocks(Vector3 from, Vector3 to)
```

Whether moving between two points goes further into the zone. Moving out of it is always allowed.

## ObservedVelocity

```csharp
public class ObservedVelocity
```

Source: [ObservedVelocity.cs](../../Assets/CatQuarium/Scripts/Environment/Vehicles/ObservedVelocity.cs)

Velocity measured from recent positions, ported from Delivery Mayhem. A single frame's movement is unreliable on a networked object, which may only move on network ticks.

**Constructors**

```csharp
public ObservedVelocity(float window)
```

- `window`: Seconds to average over.

**Methods**

```csharp
public void Reset()
```

Forgets past positions, so a teleport does not read as speed.

```csharp
public Vector3 Sample(Vector3 position, float time)
```

Records a position and returns the average velocity across the window.

## PlayerRider

```csharp
public class PlayerRider : NetworkBehaviour, IInteractable
```

Source: [PlayerRider.cs](../../Assets/CatQuarium/Scripts/Environment/Vehicles/PlayerRider.cs)

A player on a bicycle: getting on and off, the controls, and the camera. The host decides who sits where.

**Properties**

```csharp
public Bicycle Mounted { get; }
```

```csharp
public float BikeBoost { get; }
```

How much faster a bicycle goes with this player driving.

**Methods**

```csharp
public override void OnStartServer()
```

```csharp
public override void OnStartClient()
```

```csharp
public override void OnStopServer()
```

```csharp
public void ReadControls(out float throttle, out float steer, out float brakeAmount, out bool hard)
```

What the driver is asking of the bicycle.

```csharp
public string GetPrompt(PlayerInteractor who)
```

```csharp
public void Interact(PlayerInteractor who)
```

```csharp
public void Gain(Bicycle bicycle, BikeSeat seat)
```

Called by a bicycle this player now sits on, on every machine.

```csharp
public void Lose(Bicycle bicycle)
```

Called by a bicycle this player has left, on every machine.

**Network calls**

```csharp
[ServerRpc]
public void RequestMount(Bicycle bicycle)
```

Asks the host to put this player on a bicycle.

```csharp
[ServerRpc]
public void RequestRecall()
```

Asks the host to bring the empty bicycles back to the stand.

```csharp
[ServerRpc]
private void RequestDismount()
```

## VehicleFollowCamera

```csharp
public class VehicleFollowCamera : MonoBehaviour
```

Source: [VehicleFollowCamera.cs](../../Assets/CatQuarium/Scripts/Environment/Vehicles/VehicleFollowCamera.cs)

A chase camera, ported from Delivery Mayhem: trails a vehicle, or orbits it for a passenger looking around.

**Properties**

```csharp
public bool Orbit { get; set; }
```

Whether to orbit at `Yaw` and `Pitch` instead of trailing.

```csharp
public float Yaw { get; set; }
```

```csharp
public float Pitch { get; set; }
```

**Methods**

```csharp
public void Follow(Transform target, BicycleSO config)
```

Starts following, or stops when the target is null.
