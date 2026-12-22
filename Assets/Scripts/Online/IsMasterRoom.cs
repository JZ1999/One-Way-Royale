using UnityEngine;

/// <summary>Player count of the old waiting panel, still in the menu scene but no longer shown (see RoomBrowserView).</summary>
public class IsMasterRoom : MonoBehaviour
{
    public GameObject UIRoom;
    public TMPro.TextMeshProUGUI textObject;

    void Start()
    {
        UIRoom.SetActive(true);
    }

    void Update()
    {
        if (OnlineSession.InRoom)
            textObject.text = OnlineSession.Get().PlayerNamesInRoom().Count + "/" + OnlineRules.MaxPlayers;
    }
}
