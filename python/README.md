# airglove-client

Python binding of the AirGlove client: receives 26 OpenXR hand joints per hand from the Spine app and sends finger
haptics. The wheel bundles the native library for linux-x64/arm64, windows-x64/arm64 and macOS. Requires Spine 3.0.0
or later (OSC protocol 3).

```bash
pip install "airglove-client @ git+https://github.com/whats-lab/AirGlove-Client.git@v1.0.0#subdirectory=python"
pip install "airglove-client[viz] @ git+https://github.com/whats-lab/AirGlove-Client.git@v1.0.0#subdirectory=python"   # + viser viewer
```

```python
from airglove_client import Client, Side

with Client(pair=1) as client:                     # UDP 4040, Spine on 4042
    frame = client.hand(Side.RIGHT)                # HandFrame or None
    if frame is not None and frame.age_s < 0.2:
        print(frame.positions[10], frame.orientations[10])   # index tip: metres, quaternion xyzw
    client.set_haptics(Side.RIGHT, [0, 2, 0, 0, 0])
```

API reference: [docs/api.md](https://github.com/whats-lab/AirGlove-Client/blob/master/docs/api.md#python).
Hand data conventions: [docs/hand_data.md](https://github.com/whats-lab/AirGlove-Client/blob/master/docs/hand_data.md).
Examples: [examples/python](https://github.com/whats-lab/AirGlove-Client/tree/master/examples/python).
