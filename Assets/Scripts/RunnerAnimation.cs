using UnityEngine;

/// <summary>
/// Moves the legs, hands and body of a character by code: idle, run, jump and fall. One script for every skin,
/// because all of them are built from the same five parts (see docs/store/graphics/src/ready_gamer_skins.py).
/// By code and not with clips: the stride follows the speed of the race, and a new skin needs no setup.
/// It only reads the state of the <see cref="PlayerMovement"/> above it (own runner or online rival);
/// without one (menu, character list) the character stays idle.
/// </summary>
public class RunnerAnimation : MonoBehaviour
{
	public enum State { Idle, Run, Jump, Fallen }

	const float StridesPerSecond = 2.1f;     // at the starting speed of the race
	const float MaxStrideFactor = 1.7f;      // faster than this the legs only flicker
	const float StartSpeed = 10f;            // GameManager.gameSpeed at the start of a race
	const float BlendSeconds = 0.09f;
	const float LegFollow = 0.7f;            // share of the bounce the legs follow: less opens a gap at the hip

	[Tooltip("Pivot of each part = hip or shoulder.")]
	public Transform body, legLeft, legRight, handLeft, handRight;

	PlayerMovement owner;
	State state;
	float stateTime, stride;
	Pose current;
	Vector3 bodyRest, legLeftRest, legRightRest, handLeftRest, handRightRest;
	bool ready;

	/// <summary>Angles in degrees around the side axis (positive = forward) and height in model units (0.1 = 1 voxel).</summary>
	public struct Pose
	{
		public float bodyY, bodyLean, bodyTwist, bodyRoll, legLeft, legRight, legLeftUp, legRightUp, handLeft, handRight, handsOut;

		public static Pose Lerp(Pose a, Pose b, float t) => new Pose
		{
			bodyY = Mathf.Lerp(a.bodyY, b.bodyY, t), bodyLean = Mathf.Lerp(a.bodyLean, b.bodyLean, t), bodyTwist = Mathf.Lerp(a.bodyTwist, b.bodyTwist, t), bodyRoll = Mathf.Lerp(a.bodyRoll, b.bodyRoll, t),
			legLeft = Mathf.Lerp(a.legLeft, b.legLeft, t), legRight = Mathf.Lerp(a.legRight, b.legRight, t),
			legLeftUp = Mathf.Lerp(a.legLeftUp, b.legLeftUp, t), legRightUp = Mathf.Lerp(a.legRightUp, b.legRightUp, t),
			handLeft = Mathf.Lerp(a.handLeft, b.handLeft, t), handRight = Mathf.Lerp(a.handRight, b.handRight, t), handsOut = Mathf.Lerp(a.handsOut, b.handsOut, t),
		};
	}

	void Start()
	{
		SaveRest();
		owner = GetComponentInParent<PlayerMovement>();
		// The old clips tilt the whole character (and the name over it) from side to side; with real steps that is noise.
		if (owner != null && owner.anim != null) owner.anim.enabled = false;
		// Not everybody in step, or the character list looks like a parade.
		stateTime = Random.value * 2f;
	}

	void LateUpdate()
	{
		State now = ReadState();
		if (now != state) { state = now; stateTime = 0f; }
		stateTime += Time.deltaTime;
		stride += Time.deltaTime * StridesPerSecond * Mathf.Clamp(GameManager.gameSpeed / StartSpeed, 0.6f, MaxStrideFactor);
		current = Pose.Lerp(current, Evaluate(state, state == State.Run ? stride : stateTime), Time.deltaTime / BlendSeconds);
		Apply(current);
	}

	State ReadState()
	{
		if (owner == null) return State.Idle;
		if (owner.HasFallen) return State.Fallen;
		if (!owner.IsGrounded) return State.Jump;
		return GameManager.canMove ? State.Run : State.Idle;
	}

	/// <summary>Pose of a moment. <paramref name="t"/> = strides for Run, seconds in the state for the others.</summary>
	public static Pose Evaluate(State state, float t)
	{
		switch (state)
		{
			case State.Run:
			{
				float swing = Mathf.Sin(t * 2f * Mathf.PI), pass = Mathf.Cos(t * 2f * Mathf.PI);
				return new Pose
				{
					// Exaggerated on purpose: the race camera is far away and small steps look like standing still.
					// Two bounces per stride: highest with the legs open, like a cartoon run.
					bodyY = 0.22f * Mathf.Abs(swing), bodyLean = 10f, bodyTwist = 12f * swing, bodyRoll = 6f * pass,
					legLeft = 62f * swing, legRight = -62f * swing,
					// The foot that travels forward is lifted, the other one pushes the floor.
					legLeftUp = 0.16f * Mathf.Max(0f, pass), legRightUp = 0.16f * Mathf.Max(0f, -pass),
					handLeft = -75f * swing, handRight = 75f * swing,
				};
			}
			case State.Jump:
				return new Pose { bodyY = 0.05f, bodyLean = -5f, legLeft = 48f, legRight = -38f, legLeftUp = 0.1f, handLeft = 120f, handRight = 120f, handsOut = 22f };
			case State.Fallen:
			{
				float shake = Mathf.Sin(t * 28f) * Mathf.Exp(-t * 2.2f);   // flails, then stays still
				return new Pose { bodyLean = -14f, legLeft = 62f + 14f * shake, legRight = 30f - 14f * shake, handLeft = 145f + 25f * shake, handRight = 145f - 25f * shake, handsOut = 38f };
			}
			default:
			{
				float breath = Mathf.Sin(t * 2.6f);
				return new Pose { bodyY = 0.03f + 0.03f * breath, bodyTwist = 2.5f * Mathf.Sin(t * 1.3f), handLeft = 8f + 7f * breath, handRight = 8f - 7f * breath, handsOut = 5f + 3f * breath };
			}
		}
	}

	/// <summary>Places the five parts. Public so the Editor can draw the review sheets with the real poses.</summary>
	public void Apply(Pose p)
	{
		SaveRest();
		Vector3 up = Vector3.up * p.bodyY;
		// The characters look at +Z: leaning forward is a positive turn around X, swinging a hanging limb forward a negative one.
		Quaternion torso = Quaternion.Euler(p.bodyLean, p.bodyTwist, p.bodyRoll);
		body.localPosition = bodyRest + up; body.localRotation = torso;
		legLeft.localPosition = legLeftRest + up * LegFollow + Vector3.up * p.legLeftUp; legLeft.localRotation = Quaternion.Euler(-p.legLeft, 0f, 0f);
		legRight.localPosition = legRightRest + up * LegFollow + Vector3.up * p.legRightUp; legRight.localRotation = Quaternion.Euler(-p.legRight, 0f, 0f);
		// Hands follow the torso, or a lean would leave them floating behind.
		PlaceHand(handLeft, handLeftRest, torso, up, p.handLeft, p.handsOut);
		PlaceHand(handRight, handRightRest, torso, up, p.handRight, p.handsOut);
	}

	void PlaceHand(Transform hand, Vector3 rest, Quaternion torso, Vector3 up, float angle, float outward)
	{
		hand.localPosition = bodyRest + up + torso * (rest - bodyRest);
		hand.localRotation = torso * Quaternion.Euler(0f, 0f, Mathf.Sign(rest.x) * outward) * Quaternion.Euler(-angle, 0f, 0f);
	}

	void SaveRest()
	{
		if (ready) return;
		ready = true;
		bodyRest = body.localPosition; legLeftRest = legLeft.localPosition; legRightRest = legRight.localPosition;
		handLeftRest = handLeft.localPosition; handRightRest = handRight.localPosition;
	}
}
