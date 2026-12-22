using UnityEngine;
using UnityEngine.SceneManagement;

public class DeatchScreenButtons : MonoBehaviour
{

	#region Variables
	public GameObject ContinueScreen;
	public GameObject GameOverScreen;
	public GameObject PauseScreen;

	public PlayerMovement player;
	public AudioManager theAM;

	// "Watch an ad" buttons of this scene (found by their GetCoins click event): hidden when no ad can be shown.
	UnityEngine.UI.Button[] adButtons;
	// The free continue by ad is once per run (ADS_RDY.md); the scene reloads on restart, so this resets.
	bool continuedByAd;
	float nextAdButtonCheck;

	#endregion

	#region Unity Methods    

	void Start()
    {
		// Whole scene: the buttons are not necessarily under this object.
		adButtons = System.Array.FindAll(FindObjectsByType<UnityEngine.UI.Button>(FindObjectsInactive.Include, FindObjectsSortMode.None), HasGetCoinsEvent);
		RefreshAdButtons();
    }

    void Update()
    {
		// An ad may finish loading while the death screen is open: recheck twice a second, cheap.
		if (Time.unscaledTime < nextAdButtonCheck) return;
		nextAdButtonCheck = Time.unscaledTime + 0.5f;
		RefreshAdButtons();
    }

	bool HasGetCoinsEvent(UnityEngine.UI.Button button)
	{
		for (int i = 0; i < button.onClick.GetPersistentEventCount(); i++)
			if (button.onClick.GetPersistentMethodName(i) == nameof(GetCoins)) return true;
		return false;
	}

	void RefreshAdButtons()
	{
		if (adButtons == null) return;
		bool show = ContinueScreen != null && ContinueScreen.activeSelf ? CanContinueByAd : AdsService.RewardedReady && AdRules.CanOfferCoinReward;
		foreach (var button in adButtons) if (button.gameObject.activeSelf != show) button.gameObject.SetActive(show);
	}

	// Online has no continue (it would be an advantage in the race), and AdsService already says no while in a room.
	bool CanContinueByAd => !continuedByAd && !OnlineSession.InRoom && AdsService.RewardedReady;

	#endregion

	public void ContinueGame()
	{
		if(GameManager.coinsCollect >= 100)
		{
			GameManager.coinsCollect -= 100;
			Revive();
		}
		else
		{
			ContinueScreen.SetActive(true);
		}
	}

	void Revive()
	{
		GameOverScreen.SetActive(false);
		GameManager.dead = false;
		GameManager.canMove = true;
		GameManager._canMove = true;
		player.ResetPlayer();
		theAM.StopMusic();
		theAM.gameMusic.Play();
		AdsService.GameplayStart();
	}

	public void CloseContinueScreen()
	{
		ContinueScreen.SetActive(false);
	}

	public void RestartGame()
	{
		string scene = SceneManager.GetActiveScene().name;
		AdsService.BetweenRuns(() => SceneManager.LoadScene(scene));
	}

	/// <summary>
	/// Rewarded ad. On the "not enough coins to continue" panel it continues the run for free (once per run, solo only);
	/// elsewhere it gives AdRules.CoinsPerReward coins, added to the run's counter so HazardHit's save keeps them.
	/// </summary>
	public void GetCoins()
	{
		if (ContinueScreen != null && ContinueScreen.activeSelf)
		{
			if (!CanContinueByAd) return;
			AdsService.ShowRewarded(() => { continuedByAd = true; ContinueScreen.SetActive(false); Revive(); }, RefreshAdButtons);
			return;
		}
		if (!AdsService.RewardedReady || !AdRules.CanOfferCoinReward) return;
		AdsService.ShowRewarded(() =>
		{
			AdRules.CoinRewardGiven();
			GameManager.AddRewardCoins(AdRules.CoinsPerReward);
			RefreshAdButtons();
		}, RefreshAdButtons);
	}

	public void MainMenu()
	{
		OnlineSession.LeaveIfAny();
		SceneManager.LoadScene(GameManager._menuScene);

		Time.timeScale = 1f;
	}

	public void PauseGame()
	{

		if(Time.timeScale == 1f)
		{
			PauseScreen.SetActive(true);

			Time.timeScale = 0f;
		}
		else
		{
			Resume();
		}
		
	}
	public void Resume()
	{
		PauseScreen.SetActive(false);

		Time.timeScale = 1f;
	}
}
