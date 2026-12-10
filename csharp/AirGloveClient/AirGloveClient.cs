using System;
using System.Collections.Generic;
using System.Text;

namespace WhatsLab.AirGloveClient
{
    public enum HandSide
    {
        Left = 0,
        Right = 1,
    }

    public sealed class AirGloveClientException : Exception
    {
        public AirGloveClientException(string message) : base(message) { }
    }

    public sealed class HandFrame
    {
        public readonly float[] Joints = new float[AirGloveClientNative.HandFloats];
        public readonly bool[] Valid = new bool[AirGloveClientNative.JointCount];
        public int Sequence;
        public long SenderTimeUs;
        public double AgeSeconds;
    }

    public readonly struct Alarm
    {
        public readonly string Code;
        public readonly HandSide? Side;
        public Alarm(string code, HandSide? side) { Code = code; Side = side; }
    }

    public readonly struct ClientStats
    {
        public readonly ulong Datagrams;
        public readonly ulong Malformed;
        public readonly ulong DroppedSeq;
        public ClientStats(ulong datagrams, ulong malformed, ulong droppedSeq) { Datagrams = datagrams; Malformed = malformed; DroppedSeq = droppedSeq; }
    }

    public sealed class AirGloveClient : IDisposable
    {
        public const int JointCount = AirGloveClientNative.JointCount;
        public const int FingerCount = AirGloveClientNative.FingerCount;
        public const int SpineProtocol = AirGloveClientNative.SpineProtocol;
        public const int DefaultPair = AirGloveClientNative.DefaultPair;

        public static readonly string[] JointNames =
        {
            "Palm", "Wrist",
            "ThumbMetacarpal", "ThumbProximal", "ThumbDistal", "ThumbTip",
            "IndexMetacarpal", "IndexProximal", "IndexIntermediate", "IndexDistal", "IndexTip",
            "MiddleMetacarpal", "MiddleProximal", "MiddleIntermediate", "MiddleDistal", "MiddleTip",
            "RingMetacarpal", "RingProximal", "RingIntermediate", "RingDistal", "RingTip",
            "LittleMetacarpal", "LittleProximal", "LittleIntermediate", "LittleDistal", "LittleTip",
        };

        public static readonly int[] JointParents =
        {
            1, -1, 1, 2, 3, 4, 1, 6, 7, 8, 9, 1, 11, 12, 13, 14, 1, 16, 17, 18, 19, 1, 21, 22, 23, 24,
        };

        private IntPtr _handle;
        private readonly byte[] _valid = new byte[AirGloveClientNative.JointCount];

        public AirGloveClient(string listenAddress = "127.0.0.1", int listenPort = 4040, string spineAddress = "127.0.0.1", int spinePort = 4042, int pair = DefaultPair)
        {
            int abi = AirGloveClientNative.agc_abi_version();
            if (abi != AirGloveClientNative.AbiVersion)
                throw new AirGloveClientException($"airglove_client ABI {abi}, this wrapper expects {AirGloveClientNative.AbiVersion}");
            _handle = AirGloveClientNative.agc_create_pair(listenAddress, listenPort, spineAddress, spinePort, pair);
            if (_handle == IntPtr.Zero)
                throw new AirGloveClientException(AirGloveClientNative.Str(AirGloveClientNative.agc_last_error()));
            Pair = pair;
        }

        public static string Version => AirGloveClientNative.Str(AirGloveClientNative.agc_version());

        public bool TryGetHand(HandSide side, HandFrame frame)
        {
            int rc = AirGloveClientNative.agc_get_hand(_handle, (int)side, frame.Joints, frame.Joints.Length, _valid,
                out frame.Sequence, out frame.SenderTimeUs, out frame.AgeSeconds);
            if (rc < 0) throw Error();
            if (rc != AirGloveClientNative.Fresh) return false;
            for (int j = 0; j < _valid.Length; j++) frame.Valid[j] = _valid[j] != 0;
            return true;
        }

        public bool TryGetWrist(HandSide side, float[] orientationXyzw, out double ageSeconds)
        {
            int rc = AirGloveClientNative.agc_get_wrist(_handle, (int)side, orientationXyzw, out _, out _, out ageSeconds);
            if (rc < 0) throw Error();
            return rc == AirGloveClientNative.Fresh;
        }

        public bool TryGetDeviceStatus(out bool leftConnected, out bool rightConnected)
        {
            int rc = AirGloveClientNative.agc_get_device_status(_handle, out int l, out int r, out _);
            if (rc < 0) throw Error();
            leftConnected = l != 0;
            rightConnected = r != 0;
            return rc == AirGloveClientNative.Fresh;
        }

        public bool TryGetSpineAlive(out double ageSeconds)
        {
            int rc = AirGloveClientNative.agc_get_spine_alive(_handle, out ageSeconds);
            if (rc < 0) throw Error();
            return rc == AirGloveClientNative.Fresh;
        }

        public bool TryGetSpineProtocol(out int version, out double ageSeconds)
        {
            int rc = AirGloveClientNative.agc_get_spine_protocol(_handle, out version, out ageSeconds);
            if (rc < 0) throw Error();
            return rc == AirGloveClientNative.Fresh;
        }

        public void SetHaptics(HandSide side, IReadOnlyList<int> strengths)
        {
            if (strengths == null || strengths.Count != FingerCount)
                throw new ArgumentException($"SetHaptics needs {FingerCount} strengths (thumb .. pinky)", nameof(strengths));
            var values = new int[FingerCount];
            for (int i = 0; i < values.Length; i++) values[i] = strengths[i];
            if (AirGloveClientNative.agc_set_haptics(_handle, (int)side, values, values.Length) < 0) throw Error();
        }

        public void RequestHaptics(HandSide side)
        {
            if (AirGloveClientNative.agc_request_haptics(_handle, (int)side) < 0) throw Error();
        }

        public bool TryGetHaptics(HandSide side, int[] strengths, out double ageSeconds)
        {
            if (strengths == null || strengths.Length < FingerCount)
                throw new ArgumentException($"TryGetHaptics needs room for {FingerCount} strengths", nameof(strengths));
            int rc = AirGloveClientNative.agc_get_haptics(_handle, (int)side, strengths, strengths.Length, out ageSeconds);
            if (rc < 0) throw Error();
            return rc == AirGloveClientNative.Fresh;
        }

        public bool TryGetHapticsResult(HandSide side, out bool success)
        {
            int rc = AirGloveClientNative.agc_get_haptics_result(_handle, (int)side, out int ok, out _);
            if (rc < 0) throw Error();
            success = ok != 0;
            return rc == AirGloveClientNative.Fresh;
        }

        public IEnumerable<Alarm> PollAlarms()
        {
            var code = new byte[64];
            while (AirGloveClientNative.agc_poll_alarm(_handle, code, code.Length, out int side) == AirGloveClientNative.Fresh)
            {
                int n = Array.IndexOf(code, (byte)0);
                yield return new Alarm(Encoding.ASCII.GetString(code, 0, n < 0 ? code.Length : n), side < 0 ? null : (HandSide?)side);
            }
        }

        public int Pair { get; private set; } = DefaultPair;

        public void SetPair(int pair)
        {
            if (AirGloveClientNative.agc_set_pair(_handle, pair) < 0) throw Error();
            Pair = pair;
        }

        [Obsolete("No effect since airglove_client 0.4.0")]
        public void SetStaleThreshold(double seconds) => AirGloveClientNative.agc_set_stale_threshold(_handle, seconds);

        public ClientStats Stats
        {
            get
            {
                AirGloveClientNative.agc_get_stats(_handle, out ulong datagrams, out ulong malformed, out ulong droppedSeq);
                return new ClientStats(datagrams, malformed, droppedSeq);
            }
        }

        private static AirGloveClientException Error() => new AirGloveClientException(AirGloveClientNative.Str(AirGloveClientNative.agc_last_error()));

        public void Dispose()
        {
            if (_handle != IntPtr.Zero)
            {
                AirGloveClientNative.agc_destroy(_handle);
                _handle = IntPtr.Zero;
            }
        }
    }
}
