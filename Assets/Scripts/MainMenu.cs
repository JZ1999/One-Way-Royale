using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System.IO;

public class MainMenu : MonoBehaviour
{

	#region Variables
	public string levelToLoad;
	public GameObject selectMode;
	public GameObject onlineUI;
	public GameObject masterUI;
	public GameObject availableRooms;
	public GameObject switchingScreen;
	public Transform charHolder;
	public Transform mainCamera;
	public Transform charSwitchHolder;
	private Vector3 camTarPosition;
	public float cameraSpeed;

	public GameObject[] theChars;
	public int currentChar;

	public GameObject switchPlayButton;
	public GameObject switchUnlockButton;
	public GameObject switchGetCoinsButton;
	public GameObject coinCounter;
	public GameObject coinCounterHolder;
	public GameObject profileButton;
	public GameObject charLockedImage;

	public int coinsCollected;
	public Text coinsText;
	public int characterPrice = 20;

	public GameObject adRewardPanel;
	public Text rewardText;
	private readonly string videoAdZone;
	#endregion

	#region Unity Methods    

	void Start()
    {
		
		camTarPosition = mainCamera.position;

		if (!PlayerPrefs.HasKey("SelectedChar"))
		{
			PlayerPrefs.SetString("SelectedChar", CharacterRoster.Classic);
		}

		if (PlayerPrefs.HasKey("CoinsCollected"))
		{
			coinsCollected = PlayerPrefs.GetInt("CoinsCollected");
		} else
		{
			PlayerPrefs.SetInt("CoinsCollected", 0);
			coinsCollected = 0;
		}

		MainScreen();

		// The scene's "Get Coins" button has no click event wired; the ad reward lives in GetCoins().
		switchGetCoinsButton.GetComponent<Button>().onClick.AddListener(GetCoins);
#if UNITY_ANDROID
		if (LevelPlayNetwork.Configured) PrivacyConsentDialog.AddMenuButton(transform);
#endif
		// Back in the menu after a run (online: the room is already left): interstitial if one is due.
		AdsService.BetweenRuns(null);
	}

    void Update()
    {
		mainCamera.position = Vector3.Lerp(mainCamera.position, camTarPosition, cameraSpeed * Time.deltaTime);

		coinsText.text = "Cost: 20";

#if UNITY_EDITOR

		if(Input.GetKeyDown(KeyCode.L))
		{
			for(int i = 1; i < theChars.Length; i++)
			{
				PlayerPrefs.SetInt(theChars[i].name, 0);
			}

			UnlockedCheck();
		}
#endif
	}

    private void Awake()
    {
		// Before anything reads the save or the list: Start() and the other scenes rely on both.
		CharacterRoster.MigrateSave();
		theChars = CharacterRoster.Offered(theChars);

		int counter = 0;
        foreach(GameObject t in theChars)
        {
			GameObject character = Instantiate(t, charSwitchHolder);
			character.transform.position += Vector3.left * counter;
			counter+=2;
        }
    }

    #endregion

    public void PlayGame()
	{
		SceneManager.LoadScene(levelToLoad);
	}
	public void MainScreen()
    {
		coinCounter.GetComponent<TMPro.TextMeshProUGUI>().text = coinsCollected.ToString();

		coinCounterHolder.SetActive(true);
		profileButton.SetActive(true);

		string charName = PlayerPrefs.GetString("SelectedChar");
		foreach (Transform child in charHolder)
		{
			Destroy(child.gameObject);
		}
		Debug.Log(Path.Combine("PhotonPrefabs", charName));
		Instantiate(CharacterRoster.LoadPrefab(charName), charHolder.transform);
		selectMode.SetActive(true);
		switchingScreen.SetActive(false);

		camTarPosition = new Vector3(charHolder.position.x, charHolder.position.y, 3.1f);
		currentChar = 0;
	}


	public void BackToSelectMode()
    {
		Debug.Log("BackToSelectMode");
		profileButton.SetActive(true);
		onlineUI.SetActive(false);
		selectMode.SetActive(true);
	}
	public void ChooseChar()
	{
		profileButton.SetActive(false);

		selectMode.SetActive(false);
		switchingScreen.SetActive(true);

		camTarPosition = mainCamera.position + new Vector3(0f, charSwitchHolder.position.y);

		UnlockedCheck();
	}

	public void moveLeft()
	{
		if(currentChar > 0)
		{
			camTarPosition -= new Vector3(-2f, 0, 0);

			currentChar--;
		}

		UnlockedCheck();
	}

	public void moveRight()
	{
		if (currentChar < theChars.Length - 1)
		{
			camTarPosition += new Vector3(-2f, 0, 0);

			currentChar++;
		}

		UnlockedCheck();
	}

	public void UnlockedCheck()
	{
		if(PlayerPrefs.HasKey(theChars[currentChar].name))
		{

			if(PlayerPrefs.GetInt(theChars[currentChar].name) == 0)
			{
				switchPlayButton.SetActive(false);

				charLockedImage.SetActive(true);

				if (coinsCollected < characterPrice)
				{
					// Only when an ad can really be shown (never on GitHub Pages / PC): a dead button is worse than none.
					switchGetCoinsButton.SetActive(CoinAdAvailable);
					switchUnlockButton.SetActive(false);
				} else
				{
					//switchUnlockButton.GetComponent<Text>().text = "Unlock";
					switchUnlockButton.SetActive(true);
					switchGetCoinsButton.SetActive(false);
				}
			} else
			{
				switchPlayButton.SetActive(true);

				switchGetCoinsButton.SetActive(false);
				switchUnlockButton.SetActive(false);
				charLockedImage.SetActive(false);
			}
		}else
		{
			PlayerPrefs.SetInt(theChars[currentChar].name, 0);

			UnlockedCheck();
		}
	}

	public void UnlockCharacter()
	{
		coinsCollected -= characterPrice;

		PlayerPrefs.SetInt(theChars[currentChar].name, 1);
		PlayerPrefs.SetInt("CoinsCollected", coinsCollected);

		coinCounter.GetComponent<TMPro.TextMeshProUGUI>().text = coinsCollected.ToString();

		UnlockedCheck();
	}

	public void SelectChar()
	{
		PlayerPrefs.SetString("SelectedChar", theChars[currentChar].name);

		MainScreen();
	}

	static bool CoinAdAvailable => AdsService.RewardedReady && AdRules.CanOfferCoinReward;

	/// <summary>Rewarded ad: +AdRules.CoinsPerReward coins, saved right away (the menu is the only writer here).</summary>
	public void GetCoins()
	{
		if (!CoinAdAvailable) { UnlockedCheck(); return; }
		AdsService.ShowRewarded(() =>
		{
			AdRules.CoinRewardGiven();
			coinsCollected = PlayerPrefs.GetInt("CoinsCollected") + AdRules.CoinsPerReward;
			PlayerPrefs.SetInt("CoinsCollected", coinsCollected);
			PlayerPrefs.Save();
			coinCounter.GetComponent<TMPro.TextMeshProUGUI>().text = coinsCollected.ToString();
			UnlockedCheck();
		}, UnlockedCheck);
	}

	
	public void CloseAdPanel()
	{
		adRewardPanel.SetActive(false);
	}

	public void OnlineUI()
    {
		profileButton.SetActive(false);
		selectMode.SetActive(false);
		// The room list is the whole online entry; RoomsUI is on this same Canvas object.
		GetComponent<RoomsUI>().Open(BackToSelectMode);
	}

	public void SearchRoomUI()
    {
		// Called by buttons of the old online panels, still in the scene but no longer shown.
		OnlineUI();
	}

	public void BackToUIOnline()
	{
		profileButton.SetActive(false);
		onlineUI.SetActive(true);
		availableRooms.SetActive(false);
		masterUI.SetActive(false);
	}
	public void DeletePlayerPrefs()
	{
		PlayerPrefs.DeleteAll();
		SceneManager.LoadScene("MainMenu");
	}
}

