# WhatsLab.AirGloveClient

C# (.NET) binding of the AirGlove client: receives 26 OpenXR hand joints per hand from the Spine app and sends finger
haptics. The package targets `netstandard2.0` and bundles the native library for linux-x64/arm64, win-x64/arm64 and
macOS (`runtimes/<rid>/native`), which .NET Core 3.1 / .NET 5 and later load automatically. Requires Spine 3.0.0 or
later (OSC protocol 3).

The package is attached to each GitHub release (`WhatsLab.AirGloveClient.<version>.nupkg`), not published on nuget.org.
Put it in a folder and add that folder as a package source:

```bash
dotnet nuget add source /path/to/folder --name airglove
dotnet add package WhatsLab.AirGloveClient --version 1.0.0
```

```csharp
using WhatsLab.AirGloveClient;

using var client = new AirGloveClient(pair: 1);    // UDP 4040, Spine on 4042
var frame = new HandFrame();
if (client.TryGetHand(HandSide.Right, frame) && frame.AgeSeconds < 0.2)
{
    int tip = 10 * 8;                               // index tip: [qx qy qz qw px py pz radius]
    Console.WriteLine($"{frame.Joints[tip + 4]} {frame.Joints[tip + 5]} {frame.Joints[tip + 6]}");
}
client.SetHaptics(HandSide.Right, new[] { 0, 2, 0, 0, 0 });
```

API reference: [docs/api.md](https://github.com/whats-lab/AirGlove-Client/blob/master/docs/api.md#c-net).
Hand data conventions: [docs/hand_data.md](https://github.com/whats-lab/AirGlove-Client/blob/master/docs/hand_data.md).
Example: [examples/csharp](https://github.com/whats-lab/AirGlove-Client/tree/master/examples/csharp).
