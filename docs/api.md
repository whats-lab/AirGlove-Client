# API reference

All bindings wrap the same native library (`airglove_client` 1.0.0, C ABI 1). Joint layout, axes, engine conversions
and haptics semantics: [hand_data.md](hand_data.md).

Common behaviour:

- A client binds `listen_address:listen_port` (default `127.0.0.1:4040`), sends to Spine at
  `spine_address:spine_port` (default `127.0.0.1:4042`) and accepts Spine datagrams from `spine_address` on any source
  port. Every second it sends a heartbeat and a device-status request for its pair (`/pair/N/...`).
- Only one process can bind a port; to split pairs across processes, give each pair its own port in Spine. Inside one
  process, clients created with the same listen address and port share
  one socket; each needs its own pair. A second client with a pair already in use on that port, or with a different
  Spine address or port, is refused.
- Every read returns the sample's age in seconds. Nothing is returned until the first sample arrives.
- `seq` is the client's count of frames received for that hand; `sender_time_us` is the client's receive time (Unix
  epoch µs). Spine sends neither.

## Python

`pip install "airglove-client @ git+https://github.com/whats-lab/AirGlove-Client.git@v1.0.0#subdirectory=python"`
(`airglove-client[viz] @ …` adds the browser viewer dependency `viser`). Python ≥ 3.9, numpy.

```python
from airglove_client import Client, Side

with Client(pair=1) as client:
    frame = client.hand(Side.RIGHT)
    if frame is not None and frame.age_s < 0.2:
        print(frame.positions[10])               # index_tip, metres, wrist-relative
    client.set_haptics(Side.RIGHT, [0, 2, 0, 0, 0])
```

### `Client(listen_address="127.0.0.1", listen_port=4040, spine_address="127.0.0.1", spine_port=4042, pair=1)`

Raises `AirGloveError` when the port is taken by another process, the pair or Spine endpoint conflicts with another
client on the same port, or an argument is invalid; `TypeError` when `pair` is not an int. `listen_port=0` binds an
OS-chosen port. Use as a context manager or call `close()`.

| Method / property | Returns |
|---|---|
| `hand(side)` | `HandFrame` or `None` |
| `wrist(side)` | `WristFrame` or `None` |
| `device_status()` | `DeviceStatus` or `None` |
| `spine_protocol()` | `(version, age_s)` from Spine's last heartbeat reply, or `None`; `version` is `SPINE_PROTOCOL` (3) |
| `spine_alive_age()` | seconds since Spine's last heartbeat reply, or `None`; with per-pair ports Spine replies only on the pair's port |
| `set_haptics(side, strengths)` | `None`; exactly 5 values (thumb .. pinky), each 0–3, else `ValueError` |
| `request_haptics(side)` | `None`; asks Spine for the glove's current strengths |
| `haptics(side)` | `(strengths_tuple, age_s)` from the last reply to `request_haptics`, or `None` |
| `haptics_result(side)` | `(success, age_s)` for the last `set_haptics`, or `None` |
| `alarms()` | list of `Alarm` received since the last call |
| `set_pair(n)`, `pair` | change / read the pair (≥ 1); forgets the old pair's data |
| `stats()` | `{"datagrams", "malformed", "dropped_seq"}`; `dropped_seq` is always 0 |
| `close()` | release the client |
| `Client.version()` | native library version string |
| `set_stale_threshold(s)` | no effect (kept for compatibility) |

Native failures raise `AirGloveError` (a `RuntimeError`).

| Type | Fields |
|---|---|
| `HandFrame` | `orientations (26, 4)` xyzw, `positions (26, 3)` m, `radii (26,)` m, `valid (26,)` bool, `seq`, `sender_time_us`, `age_s` |
| `WristFrame` | `orientation (4,)`: raw back-of-hand IMU quaternion `[y, x, z, -w]`, not a world pose; `seq`, `sender_time_us`, `age_s` |
| `DeviceStatus` | `left_connected`, `right_connected`, `age_s` |
| `Alarm` | `code` (`RESTART`, `ATLAS_DEVICE_ERROR`), `side` (`Side`) |
| `Side` | `LEFT = 0`, `RIGHT = 1` |

Constants: `JOINT_COUNT` (26), `JOINT_NAMES`, `FINGER_COUNT` (5), `FINGER_NAMES`, `SPINE_PROTOCOL` (3),
`DEFAULT_PAIR` (1). Set `AIRGLOVE_CLIENT_LIBRARY` to load another build of the native library.

`airglove_client.viz`: `MetaHand(side, path=None)` skins the Meta OpenXR hand mesh (`bones(orientations, positions)`,
`skin(orientations, positions)`); `matrix_to_wxyz(R)`.

Examples: `examples/python/print_hands.py`, `haptics.py`, `view_hands.py` (needs `[viz]`).

## C / C++

Header `include/airglove_client.h`; libraries in `native/<platform>/` (`libairglove_client.so`,
`airglove_client.dll` + `.lib`, `libairglove_client.dylib`) and on each release.

Return codes: `AGC_FRESH` (1) data returned, `AGC_NONE` (0) nothing received yet, `AGC_OK` (0) command sent,
`AGC_ERROR` (−1) failure — read `agc_last_error()` (per thread). Output pointers may be `NULL` unless noted.

| Function | |
|---|---|
| `agc_create(listen_address, listen_port, spine_address, spine_port)` | pair 1. `NULL` address = `127.0.0.1`, `listen_port` 0 = OS-chosen, `spine_port` 0 = 4042. Returns `NULL` on failure |
| `agc_create_pair(…, pair)` | same, with the pair |
| `agc_destroy(client)` | |
| `agc_get_hand(client, side, joints, capacity, joint_valid, seq, sender_time_us, age_s)` | `joints`: 208 floats (26 × `qx qy qz qw px py pz radius`), `capacity` ≥ `AGC_HAND_FLOATS`; `joint_valid`: 26 bytes |
| `agc_get_wrist(client, side, orientation_xyzw, seq, sender_time_us, age_s)` | raw dorsum IMU quaternion `[y, x, z, -w]` |
| `agc_get_device_status(client, left_connected, right_connected, age_s)` | |
| `agc_get_spine_alive(client, age_s)` | |
| `agc_get_spine_protocol(client, version, age_s)` | `version` = `AGC_SPINE_PROTOCOL` (3) |
| `agc_set_haptics(client, side, strengths, count)` | `count` must be 5; values clamped to 0–3 |
| `agc_request_haptics(client, side)` | |
| `agc_get_haptics(client, side, strengths, capacity, age_s)` | `strengths` required, `capacity` ≥ 5 |
| `agc_get_haptics_result(client, side, success, age_s)` | |
| `agc_poll_alarm(client, code, code_capacity, side)` | one alarm per call, `AGC_NONE` when empty |
| `agc_set_pair(client, pair)` | `AGC_ERROR` when `pair` < 1 or taken on this port |
| `agc_get_stats(client, datagrams, malformed, dropped_seq)` | |
| `agc_abi_version()`, `agc_version()`, `agc_last_error()` | |
| `agc_set_stale_threshold(client, seconds)` | no effect |

Constants: `AGC_LEFT` 0, `AGC_RIGHT` 1, `AGC_JOINT_COUNT` 26, `AGC_JOINT_FLOATS` 8, `AGC_HAND_FLOATS` 208,
`AGC_FINGER_COUNT` 5, `AGC_ABI_VERSION` 1, `AGC_SPINE_PROTOCOL` 3, `AGC_DEFAULT_PAIR` 1.

## Unity

Package `com.whatslab.airgloveclient` (Unity 2021.3+): Package Manager → *Add package from git URL* →
`https://github.com/whats-lab/AirGlove-Client.git?path=/unity/com.whatslab.airgloveclient`. Plugins for Windows
x64/ARM64, Linux x64/ARM64, macOS. Namespace `WhatsLab.AirGloveClient`.

### `AirGloveClient(listenAddress = "127.0.0.1", listenPort = 4040, spineAddress = "127.0.0.1", spinePort = 4042, pair = 1)`

`IDisposable`. Failures throw `AirGloveClientException`.

| Member | |
|---|---|
| `bool TryGetHand(HandSide side, HandFrame frame)` | fills `frame`; data in OpenXR axes |
| `bool TryGetWrist(HandSide side, float[] orientationXyzw, out double ageSeconds)` | raw dorsum IMU quaternion |
| `bool TryGetDeviceStatus(out bool leftConnected, out bool rightConnected)` | |
| `bool TryGetSpineProtocol(out int version, out double ageSeconds)` | |
| `void SetHaptics(HandSide side, IReadOnlyList<int> strengths)` | 5 values, else `ArgumentException` |
| `bool TryGetHapticsResult(HandSide side, out bool success)` | |
| `IEnumerable<Alarm> PollAlarms()` | `Alarm.Code`, `Alarm.Side` |
| `void SetPair(int pair)`, `int Pair` | |
| `static string Version` | |
| `JointCount`, `FingerCount`, `SpineProtocol`, `DefaultPair`, `JointNames`, `JointParents` | constants |

`HandFrame`: `Joints` (208 floats), `Valid` (26), `Sequence`, `SenderTimeUs`, `AgeSeconds`. `HandSide`: `Left`,
`Right`.

`OpenXRToUnity.Position(x, y, z)`, `Rotation(qx, qy, qz, qw)`, `JointPose(joints, joint)` convert to Unity space.

### XR Hands

With `com.unity.xr.hands` 1.4.0+ installed, `WhatsLab.AirGloveClient.XRHands.AirGloveHandSubsystem` (id `AirGloveClient-Hands`) feeds `XRHandSubsystem`.
Add `AirGloveHandsBootstrap` to a GameObject (fields `listenAddress`, `listenPort`, `spineAddress`, `spinePort`,
`leftRoot`, `rightRoot`), or set the static `AirGloveHandProvider` fields (`ListenAddress`, `ListenPort`,
`SpineAddress`, `SpinePort`, `Pair`, `StaleSeconds`, `LeftRoot`, `RightRoot`) before starting the subsystem.
`AirGloveHandProvider.Client` exposes the running `AirGloveClient` for haptics. Hands are placed at the root poses,
since the glove does not measure wrist position.

## Unreal Engine 5

Copy `unreal/AirGloveClient` into the project's `Plugins/`. Platforms: Win64, Linux, LinuxArm64, Mac. Requires the
Live Link plugin (enabled by the plugin).

Project Settings → Plugins → AirGloveClient (`UAirGloveClientSettings`): `bAutoStart`, `ListenAddress`,
`ListenPort`, `SpineAddress`, `SpinePort`, `Pair`, `StaleSeconds`, `bLiveLink`, `LiveLinkConvention`
(`OpenXR` or `MirroredY` for the imported Meta hand FBX), `LeftSubjectName`, `RightSubjectName`.

`UAirGloveClientSubsystem` (engine subsystem, Blueprint-callable):

| Function | |
|---|---|
| `Start()`, `Stop()`, `IsRunning()` | starts automatically when `bAutoStart` |
| `GetHandPose(Side)` | `FAirGloveClientHandPose`: `Joints` (26 `FTransform`, Unreal axes, cm), `Radii` (cm), `Valid`, `Sequence`, `AgeSeconds`, `bTracked` |
| `GetWristOrientation(Side, Orientation, AgeSeconds)` | raw dorsum IMU quaternion, unconverted |
| `GetDeviceStatus(bLeftConnected, bRightConnected)` | |
| `GetSpineProtocol(Version, AgeSeconds)` | |
| `SetHaptics(Side, Strengths)` | 5 values |
| `GetHapticsResult(Side, bSuccess)` | |
| `SetPair(NewPair)`, `GetPair()` | |
| `OnAlarm` | C++ delegate `(const FString& Code, int32 Side)` |

Live Link: one subject per hand (`LeftSubjectName`, `RightSubjectName`). `UAirGloveClientHandAnimInstance` (`Side`,
`SubjectName`) and the remap asset `UAirGloveClientRemap` (`BonePrefix`, default `XRHand_`) drive a skeletal mesh.

Helpers in namespace `AirGloveClient`: `JointNames()`, `JointParents()`, `ToUnrealPosition`, `ToUnrealRotation`;
enums `EAirGloveClientSide`, `EAirGloveClientJoint`.

## IsaacCapture

IsaacCapture builds its AirGlove plugin with `-DBUILD_PLUGIN_AIRGLOVE=ON`, which fetches this repository; see
IsaacCapture `docs/source/device/airglove.rst`. `examples/isaaccapture/xr_hand_viewer.py` renders IsaacCapture's OpenXR hands as the Meta hand mesh in viser.
