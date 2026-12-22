using System;
using Unity.Collections;
using Unity.Netcode;

/// <summary>Everything the two players say to each other during a match. The numbers travel: never reorder them.</summary>
public enum MatchMessage : byte
{
    Start = 1,      // host: load the match scene
    Ready = 2,      // my scene is loaded; name and character to show
    Countdown = 3,  // host: the race starts at this moment of the shared clock
    Jump = 4,
    Hazard = 5,     // an obstacle appeared in my lane (index in HazardGenerator.hazards)
    Lag = 6,        // a LAG zone appeared in my lane
    Power = 7,      // I used a power on you
    Lost = 8,       // I crashed at this moment of the shared clock
    Ping = 9,       // connection measurements: Number comes back in a Pong
    Pong = 10,
    Survived = 11,  // your crash was not a tie: I was still running after the margin (see CrashJudge)
}

/// <summary>Powers one player throws at the other. The game's own names for them are "mud", "coin" and "object".</summary>
public enum MatchPower { Mud = 0, Coin = 1, Object = 2 }

/// <summary>One message, with only the fields its type uses.</summary>
public struct MatchPacket
{
    public MatchMessage Type;
    public int Number;        // Hazard, Power, Ping, Pong
    public double Time;       // Countdown, Lost
    public string Name;       // Ready
    public string Character;  // Ready

    const int MaxBytes = 160;
    const int MaxCharacterLength = 40;

    public FastBufferWriter Write()
    {
        var writer = new FastBufferWriter(MaxBytes, Allocator.Temp);
        writer.WriteValueSafe((byte)Type);
        switch (Type)
        {
            case MatchMessage.Hazard:
            case MatchMessage.Power:
            case MatchMessage.Ping:
            case MatchMessage.Pong:
                writer.WriteValueSafe(Number);
                break;
            case MatchMessage.Countdown:
            case MatchMessage.Lost:
                writer.WriteValueSafe(Time);
                break;
            case MatchMessage.Ready:
                writer.WriteValueSafe(Fit(Name));
                writer.WriteValueSafe(Fit(Character));
                break;
        }
        return writer;
    }

    /// <summary>False when it is not one of our messages: the other end may be a modified or damaged client.</summary>
    public static bool TryRead(FastBufferReader reader, out MatchPacket packet)
    {
        packet = default;
        try
        {
            reader.ReadValueSafe(out byte type);
            if (!Enum.IsDefined(typeof(MatchMessage), type)) return false;
            packet.Type = (MatchMessage)type;
            switch (packet.Type)
            {
                case MatchMessage.Hazard:
                case MatchMessage.Power:
                case MatchMessage.Ping:
                case MatchMessage.Pong:
                    reader.ReadValueSafe(out packet.Number);
                    break;
                case MatchMessage.Countdown:
                case MatchMessage.Lost:
                    reader.ReadValueSafe(out packet.Time);
                    break;
                case MatchMessage.Ready:
                    reader.ReadValueSafe(out FixedString64Bytes name);
                    reader.ReadValueSafe(out FixedString64Bytes character);
                    packet.Name = PlayerNames.ForDisplay(name.ToString());
                    packet.Character = CleanCharacter(character.ToString());
                    break;
            }
            return true;
        }
        catch (Exception e) when (e is OverflowException || e is ArgumentException || e is IndexOutOfRangeException)
        {
            return false;   // shorter than its type says
        }
    }

    static FixedString64Bytes Fit(string text)
    {
        var fit = new FixedString64Bytes();
        fit.CopyFromTruncated(text ?? "");
        return fit;
    }

    /// <summary>It ends up in a Resources path: only plain ids get through ("" = unknown, the caller uses its default).</summary>
    static string CleanCharacter(string id)
    {
        if (id.Length == 0 || id.Length > MaxCharacterLength) return "";
        foreach (char c in id)
            if (!(c >= 'a' && c <= 'z' || c >= 'A' && c <= 'Z' || c >= '0' && c <= '9' || c == '_')) return "";
        return id;
    }
}
