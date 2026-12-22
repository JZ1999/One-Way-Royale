#if OWR_LAG_PROBE
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Measures the round trip between the two players: 200 messages during the countdown, result in the log.
/// Only in builds made with "-defines OWR_LAG_PROBE"; it is never in a published one.
/// </summary>
public sealed class LagProbe : MonoBehaviour
{
    const int Samples = 200;
    const float EverySeconds = 0.05f;

    readonly Dictionary<int, float> sentAt = new Dictionary<int, float>();
    readonly List<float> trips = new List<float>();
    OnlineSession session;
    float nextAt;
    bool wasLinked;

    [RuntimeInitializeOnLoadMethod]
    static void Install() => DontDestroyOnLoad(new GameObject("Lag Probe", typeof(LagProbe)));

    void Update()
    {
        if (!OnlineSession.InRoom) { wasLinked = false; return; }
        if (session == null)
        {
            session = OnlineSession.Get();
            session.PongReceived += OnPong;
        }
        if (session.IsLinked && !wasLinked) { sentAt.Clear(); trips.Clear(); }
        wasLinked = session.IsLinked;
        if (!wasLinked || sentAt.Count >= Samples || Time.realtimeSinceStartup < nextAt) return;

        nextAt = Time.realtimeSinceStartup + EverySeconds;
        int number = sentAt.Count;
        sentAt[number] = Time.realtimeSinceStartup;
        session.Send(new MatchPacket { Type = MatchMessage.Ping, Number = number });
    }

    void OnPong(int number)
    {
        if (!sentAt.TryGetValue(number, out float sent)) return;
        trips.Add((Time.realtimeSinceStartup - sent) * 1000);
        if (trips.Count < Samples) return;
        List<float> sorted = trips.OrderBy(t => t).ToList();
        Debug.Log($"[Lag] {Samples} round trips ms: median {sorted[Samples / 2]:0} p95 {sorted[Samples * 95 / 100]:0} max {sorted[Samples - 1]:0}");
    }
}
#endif
