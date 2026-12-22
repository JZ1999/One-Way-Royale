using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ValidedDistanceOnline : MonoBehaviour
{
    // Start is called before the first frame update
    public GameManager gameManager;
    [SerializeField]
    private float distance;

    public bool win = false;

    /// <summary>The match has a result (or was cancelled): nothing that happens later can change it.</summary>
    public bool IsOver { get; private set; }

    [Range(100,1500)]
    public float objective;

    void Start()
    {
        distance = gameManager.GetDistance();
    }

    // Update is called once per frame


    /// <summary>The result is shown at once; the menu waits a little so the winner sees the rival fall.</summary>
    public IEnumerator YouWin(GameObject player, string title = OnlineTexts.WinTitle, string body = OnlineTexts.BackToMenu)
    {
        if (IsOver) yield break;
        IsOver = true;
        win = true;
        MatchNotice.Show(title, body);
        // Realtime: the winner must not hang here if the app was paused (timeScale 0).
        yield return new WaitForSecondsRealtime(3);
        Destroy(player.GetComponent<Rigidbody>());
        Destroy(player.GetComponent<Collider>());
        endGame();
    }


    public void YouLose()
    {
        if (!IsOver)
        {
            IsOver = true;
            MatchNotice.Show(OnlineTexts.LoseTitle, OnlineTexts.BackToMenu);
            endGame();
        }
    }

    /// <summary>Both crashed at once (see CrashJudge): the same result on both devices.</summary>
    public void Tie()
    {
        if (IsOver) return;
        IsOver = true;
        MatchNotice.Show(OnlineTexts.TieTitle, OnlineTexts.TieBody);
        endGame();
    }

	/// <summary>Ends the match without a winner.</summary>
	public void Cancel()
	{
		IsOver = true;
	}

	public void endGame()
	{
		StartCoroutine(gameManager.GoToMainMenu());
	}
}
