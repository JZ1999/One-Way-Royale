using UnityEngine;

public class PlayerMovement : MonoBehaviour
{

	#region Variables
	public Camera camera;
	public Rigidbody rb;
	public float jumpForce;
	public Transform modelHolder;
	public LayerMask whatIsGround;
	private bool onGround;
	public Animator anim;
	public Player playerData;

	private Vector3 startPosition;
	private Quaternion startRotation;

	public float invincibleTime;
	private float invincibleTimer;

	[Range(1, 10)]
	public float mudDebuffSpeed;

	//online vars
	public ValidedDistanceOnline validedDistanceOnline;

	//Generador Scripts
	public CoinGeneration coinGeneration;
	public HazardGenerator hazardGenerator;

	//Api Script
	public ApiService api = new ApiService();

	public AudioManager theAM;
	public GameObject coinEffect;

	public UIBarManager BarOnlineManager;
	#endregion

	public float timeForUsePowerUpSaved;
	public float timeForUsePowerUp;

	public GameSetupController gameSetup;

	public bool IsGrounded => onGround;

	/// <summary>Crashed. GameManager.dead only speaks of this device's player; a rival that loses gets a Rigidbody to tumble.</summary>
	public bool HasFallen => playerData.isMe ? GameManager.dead : modelHolder.GetComponentInChildren<Rigidbody>() != null;

	#region Unity Methods    

	void Start()
    {
		startPosition = transform.position;
		startRotation = transform.rotation;
		timeForUsePowerUp = timeForUsePowerUpSaved;

		// In multiplayer, GameSetupController.CreatePlayer() sets isMe for the local player.
		// No GameSetupController exists in single-player, so it must be set here instead.
		if (gameSetup == null)
		{
			playerData.isMe = true;
		}
	}

    void Update()
    {
		onGround = Physics.OverlapSphere(modelHolder.position, 0.2f, whatIsGround).Length > 0;

#if UNITY_EDITOR
		if (BarOnlineManager != null && Input.GetMouseButton(1))
		{
			timeForUsePowerUp -= Time.deltaTime;
			if(timeForUsePowerUp <= 0)
			{
				string Power = BarOnlineManager.UsedPowerUp();
				GameManager.ApplyDebuff(Power);
				timeForUsePowerUp = timeForUsePowerUpSaved;
			}
        }
        else
        {
			timeForUsePowerUp = timeForUsePowerUpSaved;
		}
#endif

		

		//control invincibility
		if(invincibleTimer > 0)
		{
			invincibleTimer -= Time.deltaTime;
		}

		anim.SetBool("walking", GameManager.canMove);
		anim.SetBool("jumping", !onGround);
	}

	/// <summary>Our runner hits an obstacle: the run ends here.</summary>
	public void Crash()
	{
		// Online the result waits for the rival's answer: both may have crashed at once (a tie).
		if (gameSetup != null) gameSetup.OnOwnCrash();
		GameManager.HazardHit();
#if !UNITY_EDITOR
		if (gameSetup == null)
		{
			api.RegisterScore();
		}
#endif

		rb.constraints = RigidbodyConstraints.None;

		float rand_x = Random.Range(GameManager.gameSpeed / 2, -GameManager.gameSpeed / 2);
		rb.linearVelocity = new Vector3(rand_x, 2.5f, -GameManager.gameSpeed / 2f);

		theAM.sfxHit.Play();
	}

	private void OnTriggerEnter(Collider other)
	{
		if(invincibleTimer <= 0 && playerData.isMe)
		{
			if (other.CompareTag("Hazards"))
			{
				Crash();
			}
			else if (other.CompareTag("Coins"))
			{
				GameManager.AddCoin();
				if (BarOnlineManager)
				{
					BarOnlineManager.FillBar(0.2f);
				}
				Destroy(other.gameObject);
				theAM.sfxCoin.Play();
				Instantiate(coinEffect, gameObject.transform.position, gameObject.transform.rotation);
			}
			else if (other.CompareTag("Mud"))
			{
				GameManager.gameSpeed /= mudDebuffSpeed;
				GameManager._gameSpeed /= mudDebuffSpeed;
				GameManager.gameSpeedStore /= mudDebuffSpeed;
				coinGeneration.UpdateTimeRespawn(mudDebuffSpeed, false);
				hazardGenerator.UpdateTimeRespawn(mudDebuffSpeed, false);
			}
		}
			
	}

	private void OnTriggerExit(Collider other)
	{
		if (invincibleTimer <= 0 && playerData.isMe)
		{
			if (other.CompareTag("Mud"))
			{
				GameManager.gameSpeed *= mudDebuffSpeed;
				GameManager._gameSpeed *= mudDebuffSpeed;
				GameManager.gameSpeedStore *= mudDebuffSpeed;
				coinGeneration.UpdateTimeRespawn(mudDebuffSpeed, true);
				hazardGenerator.UpdateTimeRespawn(mudDebuffSpeed, true);
			}
		}
	}

	public void RaiseDebuff()
    {
		string Power = BarOnlineManager.UsedPowerUp();
		GameManager.ApplyDebuff(Power);
	}

    public void ResetPlayer()
	{
		rb.constraints = RigidbodyConstraints.FreezeRotation;
		transform.rotation = startRotation;
		transform.position = startPosition;

		invincibleTimer = invincibleTime;
	}

	public void setJumpOffline()
	{
			rb.linearVelocity = new Vector3(0, jumpForce, 0);
			theAM.sfxJump.Play();
	}

	public void setJump()
    {
		if (GameManager.canMove && onGround)
		{
			setJumpOffline();

			if (gameSetup != null) gameSetup.SendJump();
		}
	}
	#endregion
}
