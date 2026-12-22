using System;
using System.Collections.Generic;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

/// <summary>
/// The live connection between the two players, on top of Netcode for GameObjects: messages that always arrive and in
/// order, a clock both share, and the news of losing the other end. Each device decides its own crashes, so nothing
/// is synchronized object by object. The room (<see cref="RoomService"/>) is who starts and stops the connection.
/// </summary>
public sealed class MatchLink
{
    const string Channel = "owr";
    // Silence before giving the other end for lost. A phone that comes back from another app before this goes on playing.
    public const int SilenceLimitMs = 10000;
    // Per try and tries: a browser on a busy PC can take over a second just for the secure handshake with Relay, and a
    // try that times out starts it again, so short tries never connect (seen in the list test at 100 % CPU).
    const int ConnectTryMs = 2500, ConnectTries = 6;
    const int MaxWaiting = 64;

    readonly NetworkManager network;
    readonly Queue<MatchPacket> waiting = new Queue<MatchPacket>();
    Action<MatchPacket> listener;
    ulong rival;

    /// <summary>The other end is gone. True = our own connection failed for sure; false = the caller has to find out.</summary>
    public event Action<bool> Dropped;
    /// <summary>Guest only: the host says to load the match scene.</summary>
    public event Action StartReceived;
    /// <summary>The rival answered this ping (see LagProbe).</summary>
    public event Action<int> PongReceived;

    /// <summary>The rival is at the other end right now.</summary>
    public bool IsConnected { get; private set; }

    public MatchLink()
    {
        // Built inactive: NetworkManager reads its configuration as soon as it wakes up.
        var holder = new GameObject("Network");
        holder.SetActive(false);
        var transport = holder.AddComponent<UnityTransport>();
        // Browsers reach Relay only through secure WebSockets; Relay lets both kinds play together.
        transport.UseWebSockets = Application.platform == RuntimePlatform.WebGLPlayer;
        transport.DisconnectTimeoutMS = SilenceLimitMs;
        transport.ConnectTimeoutMS = ConnectTryMs;
        transport.MaxConnectAttempts = ConnectTries;

        network = holder.AddComponent<NetworkManager>();
        network.NetworkConfig = new NetworkConfig
        {
            NetworkTransport = transport,
            ProtocolVersion = OnlineRules.NetworkVersion,
            // The game sends its own "Start": the race scene has no network objects, and the menu must not reload on joining.
            EnableSceneManagement = false,
        };
        holder.SetActive(true);   // NetworkManager keeps itself alive between scenes

        network.OnConnectionEvent += OnConnectionEvent;
        network.OnTransportFailure += () => Drop(true);
        network.OnServerStopped += _ => Drop(false);
        network.OnClientStopped += _ => Drop(false);
        network.OnServerStarted += Listen;
        network.OnClientStarted += Listen;
    }

    /// <summary>Seconds, the same on both devices give or take a few hundredths.</summary>
    // The guest's LocalTime runs ahead by the trip and ServerTime behind by the same: the middle is the host's present.
    public double Clock => (network.LocalTime.Time + network.ServerTime.Time) / 2;

    /// <summary>Who gets the messages of the match. Those that arrived while the scene was loading are delivered now.</summary>
    public void SetListener(Action<MatchPacket> onMessage)
    {
        listener = onMessage;
        while (listener != null && waiting.Count > 0) listener(waiting.Dequeue());
    }

    /// <summary>Does nothing without a rival: the race may go on for a moment after they left.</summary>
    public void Send(MatchPacket packet)
    {
        if (!IsConnected || !network.IsListening) return;
        using FastBufferWriter writer = packet.Write();
        network.CustomMessagingManager.SendNamedMessage(Channel, rival, writer);
    }

    /// <summary>Hangs up now. The rival is told in the next frame.</summary>
    public void Close()
    {
        IsConnected = false;   // first: closing on purpose is not a drop
        listener = null;
        waiting.Clear();
        if (network != null && network.IsListening) network.Shutdown();
    }

    void Listen() => network.CustomMessagingManager.RegisterNamedMessageHandler(Channel, OnMessage);

    void OnMessage(ulong sender, FastBufferReader reader)
    {
        if (!IsConnected || sender != rival) return;
        if (!MatchPacket.TryRead(reader, out MatchPacket packet))
        {
            Debug.LogWarning("[Online] Unknown message ignored");
            return;
        }
        if (packet.Type == MatchMessage.Ping)
        {
            packet.Type = MatchMessage.Pong;
            Send(packet);
        }
        else if (packet.Type == MatchMessage.Pong) PongReceived?.Invoke(packet.Number);
        else if (packet.Type == MatchMessage.Start) StartReceived?.Invoke();
        else if (listener != null) listener(packet);
        else if (waiting.Count < MaxWaiting) waiting.Enqueue(packet);
    }

    void OnConnectionEvent(NetworkManager _, ConnectionEventData data)
    {
        if (data.EventType == ConnectionEvent.ClientConnected)
        {
            bool isMe = data.ClientId == network.LocalClientId;
            if (network.IsHost && !isMe) Connect(data.ClientId);
            else if (!network.IsHost && isMe) Connect(NetworkManager.ServerClientId);
        }
        else if (data.EventType == ConnectionEvent.ClientDisconnected && (!network.IsHost || data.ClientId == rival)) Drop(false);
    }

    void Connect(ulong other)
    {
        if (IsConnected) return;
        rival = other;
        waiting.Clear();
        IsConnected = true;
    }

    void Drop(bool ownFault)
    {
        if (!IsConnected) return;
        IsConnected = false;
        Dropped?.Invoke(ownFault);
    }
}
