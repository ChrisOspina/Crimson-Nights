using UnityEngine;

[CreateAssetMenu(menuName = "Crimson Nights/Player/Dodge Data", fileName = "Dodge")]
public class DodgeData : ScriptableObject
{
	[Header("Dash")]
	[Tooltip("Metres covered by one dodge")]
	public float Distance = 4f;
	[Tooltip("Seconds the dash lasts")]
	public float Duration = 0.2f;
	[Tooltip("Seconds from the start of one dodge until the next is allowed")]
	public float Cooldown = 0.6f;
	[Tooltip("Seconds from the start of the dodge during which damage is ignored")]
	public float InvulnerableTime = 0.25f;

	[Header("Perfect Dodge")]
	[Tooltip("A strike landing within this many seconds of starting a dodge counts as a perfect dodge")]
	public float PerfectWindow = 0.2f;
	[Tooltip("Time.timeScale during the slow motion")]
	public float SlowMotionScale = 0.3f;
	[Tooltip("Real-time seconds of slow motion")]
	public float SlowMotionDuration = 0.5f;
	[Tooltip("How long the attacker is staggered after being perfect-dodged")]
	public float AttackerStaggerTime = 1.2f;
	[Tooltip("Seconds after a perfect dodge during which the player deals bonus damage")]
	public float CounterWindow = 1.5f;
	public float CounterDamageMultiplier = 2f;

	[Header("Blood Step relic (the Countess's)")]
	[Tooltip("The relic that turns these on; nothing below applies until the player owns it")]
	public RelicData BloodStep;
	[Tooltip("Dodge distance is multiplied by this")]
	public float BloodStepDistanceMultiplier = 1.3f;
	[Tooltip("A perfect dodge bursts in blood: everything within this many metres is hit")]
	public float BloodStepRadius = 3.5f;
	public float BloodStepDamage = 25f;
	[Tooltip("Enough to break a wind-up (a hook's worth)")]
	public float BloodStepStagger = 30f;
	public float BloodStepKnockback = 4f;
	public LayerMask BloodStepMask = 1 << 9;
	[Tooltip("Effect at the player as the burst goes off (the blood death burst)")]
	public GameObject BloodStepFX;

	[Header("Audio (optional)")]
	public AudioClip DodgeClip;
	public AudioClip PerfectDodgeClip;
}
