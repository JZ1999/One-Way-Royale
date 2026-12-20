using Photon.Pun;
using Photon.Realtime;

/// <summary>Single place that opens the Photon connection, so every client uses the same version and region.</summary>
public static class OnlineConnection
{
    /// <summary>
    /// Connects if there is no connection yet; does nothing while connecting or connected.
    /// Region: PhotonServerSettings has FixedRegion "us". Do not clear it: with "best region" players of
    /// different countries would land on different servers and never see each other's rooms.
    /// </summary>
    public static void Connect()
    {
        if (PhotonNetwork.NetworkClientState != ClientState.Disconnected
            && PhotonNetwork.NetworkClientState != ClientState.PeerCreated) return;

        // Copy: writing on the ScriptableObject itself would modify the project asset in the Editor.
        AppSettings settings = PhotonNetwork.PhotonServerSettings.AppSettings.CopyTo(new AppSettings());
        settings.AppVersion = OnlineRules.NetworkVersion;
        PhotonNetwork.ConnectUsingSettings(settings, PhotonNetwork.PhotonServerSettings.StartInOfflineMode);
    }
}
