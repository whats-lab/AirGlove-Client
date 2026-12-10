# AirGlove Client

Receives AirGlove hand tracking from the Spine app (26 OpenXR hand joints per hand) and sends finger haptics.
Bindings for Python, C/C++ and C# (.NET).

```
AirGlove gloves ── Spine ──(UDP, localhost)── airglove_client ── Python · C/C++ · C#
```

## Install

| Target | Install |
|---|---|
| Python ≥ 3.9 | `pip install "airglove-client @ git+https://github.com/whats-lab/AirGlove-Client.git@v1.0.0#subdirectory=python"` |
| C / C++ | `include/airglove_client.h` + `native/<platform>/` (also attached to each [release](https://github.com/whats-lab/AirGlove-Client/releases)) |
| C# (.NET Core 3.1 / .NET 5+) | `WhatsLab.AirGloveClient.1.0.0.nupkg` from the [release](https://github.com/whats-lab/AirGlove-Client/releases) → [csharp/README.md](csharp/README.md) |

Native platforms: linux-x64, linux-arm64, windows-x64, windows-arm64, macos-universal. The Python wheel and the NuGet
package include all of them.

The full API of every binding is in [docs/api.md](docs/api.md).

## Quick start

```python
from airglove_client import Client, Side

with Client() as client:                           # listens on UDP 4040, Spine on 4042, pair 1
    frame = client.hand(Side.RIGHT)                # None until the first frame
    if frame is not None and frame.age_s < 0.2:
        print(frame.positions[10])                 # index tip, metres, relative to the wrist
    client.set_haptics(Side.RIGHT, [0, 2, 0, 0, 0])
```

```c
agc_client* client = agc_create("127.0.0.1", 4040, "127.0.0.1", 4042);   /* NULL on failure, see agc_last_error() */
float joints[AGC_HAND_FLOATS];
double age;
if (agc_get_hand(client, AGC_RIGHT, joints, AGC_HAND_FLOATS, NULL, NULL, NULL, &age) == AGC_FRESH && age < 0.2) {
    /* joint j: joints[j*8 + 0..3] = qx qy qz qw, [4..6] = px py pz (m), [7] = radius (m) */
}
int strengths[5] = {0, 2, 0, 0, 0};
agc_set_haptics(client, AGC_RIGHT, strengths, 5);
agc_destroy(client);
```

```csharp
using var client = new AirGloveClient();          // WhatsLab.AirGloveClient; UDP 4040, Spine on 4042, pair 1
var frame = new HandFrame();
if (client.TryGetHand(HandSide.Right, frame) && frame.AgeSeconds < 0.2)
    Console.WriteLine(frame.Joints[10 * 8 + 4]);   // index tip x, metres
client.SetHaptics(HandSide.Right, new[] { 0, 2, 0, 0, 0 });
```

## Requirements

- Spine with hand output enabled, on the same machine, speaking OSC protocol 3 (message-number header and `/pair/N`
  addresses, Spine 3.0.0 and later). Earlier Spine builds do not work with this client, and clients before 1.0.0 do not
  work with Spine 3.0.0. `spine_protocol()` / `agc_get_spine_protocol` report `3` once Spine answers the heartbeat.
- Spine sends to UDP `127.0.0.1:4040` and receives on `4042`. Its ports can be changed with `--osc-port N` /
  `--osc-client-port N` (or `SPINE_OSC_PORT` / `SPINE_OSC_CLIENT_PORT`); give the client the same ports
  (`listen_port`, `spine_port`).
- Spine 3.0.0 can also send each pair to its own port (settings tab "OSC output", `--osc-pair-ports 2=4044,3=4045` or
  `SPINE_OSC_PAIR_PORTS`). Pairs without an entry go to 4040.

## Ports and pairs

- One port is bound by one process. A second process on the same port fails with a bind error.
- A client receives one Spine pair (`/pair/N`, default 1). Pass `pair=N` at creation or call `set_pair(N)`.
- Several pairs in one process: create one client per pair with the same ports; they share one socket. The same pair
  twice on one port, or different Spine ports on one listen port, is refused.
- One process per pair: give each pair its own port in Spine (`2=4044`) and create that process's client with the
  same port and pair (`Client(pair=2, listen_port=4044)`).
- The client sends its heartbeat per pair (`/pair/N/heartbeat/get`), so each pair's haptics stop on their own when its
  process stops. With per-pair ports Spine answers the heartbeat only on that pair's port: if Spine is running but
  `spine_alive_age()` stays `None`, the client's `listen_port` does not match the port Spine uses for that pair.

## Data

- Joints are in OpenXR `XrHandJointEXT` order and axes, relative to the wrist (the wrist joint is the identity),
  metres. Place the hand in your scene with your own wrist pose. Joint table and engine axis conversions: [docs/hand_data.md](docs/hand_data.md).
- The wrist value (`wrist()`, `agc_get_wrist`, …) is the raw back-of-hand IMU quaternion `[y, x, z, -w]`, not a wrist
  pose.
- Spine sends no sequence number or timestamp. `seq` counts frames received by the client and `sender_time_us` is the
  client's receive time.
- Haptics: 5 values (thumb .. pinky), 0 off to 3 strong. The glove vibrates until zeros are sent, or until Spine has
  missed that pair's heartbeat for 3 s.

## Examples

`examples/python`: `print_hands.py`, `haptics.py`, `view_hands.py` (browser 3D view, `pip install "airglove-client[viz] @ …"`).
`examples/csharp/PrintHands`: prints joints, device status and alarms (`dotnet run -- [port] [spine_port] [pair]`; uses
the package from `dist/`).
`examples/isaaccapture/xr_hand_viewer.py`: IsaacCapture hands in the Python viewer.

## License

Source and documentation: Apache-2.0 ([LICENSE](LICENSE)). Prebuilt `airglove_client` binaries:
[LICENSE-BINARY.md](LICENSE-BINARY.md). The Meta OpenXR hand model under `python/airglove_client/viz/assets` is
derived from the Meta XR SDK hand (Oculus SDK License, see its NOTICE).

Copyright © 2026 WHATs LAB Corp. (주식회사 왓츠랩)
