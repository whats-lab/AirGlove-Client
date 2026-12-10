using WhatsLab.AirGloveClient;

int port = args.Length > 0 ? int.Parse(args[0]) : 4040;
int spinePort = args.Length > 1 ? int.Parse(args[1]) : 4042;
int pair = args.Length > 2 ? int.Parse(args[2]) : AirGloveClient.DefaultPair;
int seconds = args.Length > 3 ? int.Parse(args[3]) : 0;

using var client = new AirGloveClient(listenPort: port, spinePort: spinePort, pair: pair);
Console.WriteLine($"airglove client {AirGloveClient.Version} listening on UDP {port}, pair {client.Pair}");
var frame = new HandFrame();
int tip = Array.IndexOf(AirGloveClient.JointNames, "IndexTip") * 8;
var end = DateTime.UtcNow.AddSeconds(seconds);
while (seconds == 0 || DateTime.UtcNow < end)
{
    if (!client.TryGetSpineProtocol(out int version, out double spineAge) || spineAge > 2.0)
        Console.WriteLine("spine: no heartbeat reply");
    else if (version != AirGloveClient.SpineProtocol)
        Console.WriteLine($"spine: protocol {version}, this client speaks {AirGloveClient.SpineProtocol}");
    if (client.TryGetDeviceStatus(out bool left, out bool right))
        Console.WriteLine($"glove connected: left={left} right={right}");
    foreach (HandSide side in new[] { HandSide.Left, HandSide.Right })
    {
        if (!client.TryGetHand(side, frame) || frame.AgeSeconds > 0.2)
        {
            Console.WriteLine($"{side,-5}: no data");
            continue;
        }
        Console.WriteLine($"{side,-5}: seq={frame.Sequence} age={frame.AgeSeconds * 1000:0}ms " +
                          $"index_tip=({frame.Joints[tip + 4]:+0.000;-0.000}, {frame.Joints[tip + 5]:+0.000;-0.000}, {frame.Joints[tip + 6]:+0.000;-0.000}) m");
    }
    foreach (var alarm in client.PollAlarms())
        Console.WriteLine($"alarm: {alarm.Code} ({alarm.Side?.ToString() ?? "-"})");
    Thread.Sleep(500);
}
