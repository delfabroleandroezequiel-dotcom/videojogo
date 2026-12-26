using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using Metroidvania.Items;
using Metroidvania.Save;
using Metroidvania.Shared;
using Metroidvania.UI;
using Metroidvania.World;

namespace Metroidvania.Player;

public partial class Player : CharacterBody2D
{
	[Export] public float Speed = 200f;
	// Ground feel: seconds to go from still to Speed, from Speed to still, and from Speed one way to
	// still when the stick points the other way (the turn then accelerates again). 0 = instant.
	// Faster or slower gaits use the same rates. Steering in the air stays instant.
	[Export] public float GroundAccelTime = 0.08f;
	[Export] public float GroundBrakeTime = 0.1f;
	[Export] public float GroundTurnTime = 0.06f;
	// Seconds an air attack takes to eat Speed's worth of the jump's momentum. 0 = stops dead.
	[Export] public float AirAttackBrakeTime = 0.35f;
	// A turn started at this fraction of Speed or more kicks up dust, at most once per cooldown.
	[Export] public float TurnDustSpeedRatio = 0.9f;
	[Export] public float TurnDustCooldown = 0.25f;
	// Off: horizontal velocity only updates from input while grounded — a jump commits to whatever
	// velocity.X was the instant you left the floor, no steering mid-air. On (default) keeps the
	// current behavior (direction always drives velocity.X, grounded or not).
	[Export] public bool AirControl = true;
	[Export] public float JumpVelocity = -400f;
	// Debug invincibility toggled with F5 (see _PhysicsProcess); LevelBootstrap re-applies it per map.
	public static bool DebugGodMode;
	[Export] public float Gravity = 900f;
	// Heavier fall: gravity is scaled up once the jump starts coming down, so the rise keeps its
	// height but the drop lands "like lead" instead of a symmetric floaty arc. 1 = old behavior.
	[Export] public float FallGravityMultiplier = 1.7f;
	// Terminal fall speed, so long drops stay readable instead of accelerating forever.
	[Export] public float MaxFallSpeed = 560f;
	// Letting go of jump while still rising scales the upward speed by this (short hops on a tap).
	// 1 = no jump cut.
	[Export] public float JumpCutMultiplier = 0.5f;
	// Touching down at or above this fall speed reads as a heavy landing: camera shake + a short
	// planted beat where horizontal input is ignored. Short hops stay below it.
	[Export] public float HeavyLandingSpeed = 420f;
	[Export] public float HeavyLandingShake = 3f;
	[Export] public float HeavyLandingShakeDuration = 0.12f;
	[Export] public float HeavyLandingLag = 0.1f;
	[Export] public float AttackHitboxDelay = 0.15f;
	[Export] public float AttackDuration = 0.27f;
	[Export] public float AttackHitboxReach = 50.6f;
	// Was -12 (well above the player's own body center) — shorter enemies (rats, slimes) whose
	// collision center sits much lower than the player's often ended up entirely below the
	// hitbox, reading as "the attack lands above the enemy." Closer to center is more forgiving
	// both ways instead of consistently biased upward.
	[Export] public float AttackHitboxYOffset = -4f;

	// The combo's third hit (the thrust) actually lands 3 separate hits, not one — the hitbox
	// re-activates 3 times, each landing its own hit-stop freeze pulse, so it reads as a
	// "thunk-thunk-thunk" flurry rather than a single stab. Each pulse briefly runs at normal
	// speed BEFORE freezing: Area2D overlap detection happens during _physics_process, and
	// dropping TimeScale immediately would starve that step of simulated delta, so the hit could
	// silently fail to register before the freeze even ends. The freeze timers explicitly ignore
	// Engine.TimeScale — otherwise a timer measuring the freeze's own duration would itself get
	// slowed down by the freeze it's producing.
	[Export] public float HitStopDetectWindow = 0.02f;
	[Export] public float HitStopFreezeScale = 0.02f;
	[Export] public float HitStopFreezeDuration = 0.07f;
	[Export] public float HitStopGapDuration = 0.03f;
	// Every other landed hit gets its own hit-stop too, scaled by the move's poise damage (heavier
	// move = longer freeze, from LightHitStopDuration up to HeavyHitStopDuration); breaking an
	// enemy's poise, a parry and taking a hit each get their own, longer beat.
	[Export] public float LightHitStopDuration = 0.045f;
	[Export] public float HeavyHitStopDuration = 0.11f;
	[Export] public float PoiseBreakHitStopDuration = 0.16f;
	[Export] public float ParryHitStopDuration = 0.12f;
	// Hollow Knight-style: taking a real hit freezes long enough to sting (was 0.09).
	[Export] public float DamageTakenHitStopDuration = 0.2f;
	[Export] public float DamageTakenShake = 4f;
	[Export] public float DamageTakenShakeDuration = 0.25f;
	// A heavy blow (the Capataz's fists, GolpePesado): a longer freeze, a quick zoom punch in and a
	// louder impact on top of the normal one (user, 2026-12-21: "que se note que nos golpeó fuerte").
	// 2026-12-21 second pass: 0.3 s / 1.15x got lost under the normal hit's freeze and shake.
	[Export] public float GolpeFuerteFreeze = 0.4f;
	[Export] public float GolpeFuerteZoom = 1.25f;
	[Export] public float GolpeFuerteZoomEntrada = 0.05f;
	[Export] public float GolpeFuerteZoomSalida = 0.45f;
	[Export] public float GolpeFuerteVolumenDb = 6f;
	// Low thud layered under the impact (no heavy-punch sample yet: the wall-crash stone thud).
	[Export] public string GolpeFuerteGraveCategory = "Footsteps/Stone";
	[Export] public string GolpeFuerteGraveKey = "Stone Chain Land";
	[Export] public float GolpeFuerteGraveVolumenDb = 4f;
	// Pale afterimages while flying from a knockback (see the knockback branch of _PhysicsProcess).
	// White, not the dash's neon blue, so it doesn't read as the player's own magic.
	[Export] public float KnockbackGhostMinSpeed = 450f;
	[Export] public float KnockbackGhostInterval = 0.03f;
	[Export] public float KnockbackGhostLifetime = 0.25f;
	[Export] public float KnockbackGhostAlpha = 0.45f;
	[Export] public float KnockbackGhostIntensity = 1.1f;
	[Export] public Color KnockbackGhostColor = new(0.85f, 0.85f, 0.9f, 1f);
	// The post-hit i-frames blink the sprite so it's always readable that you can't be hit again.
	[Export] public float HitBlinkInterval = 0.08f;
	[Export] public float HitBlinkAlpha = 0.25f;
	// Body contact with an enemy (the creatures that still have it): a light hit.
	[Export] public float ContactInvulnerability = 0.3f;
	[Export] public float ContactHitStopDuration = 0.05f;
	[Export] public float ContactShake = 1.5f;
	// Soft body separation: overlapping an enemy drifts the player sideways out of it (horizontal
	// only — no standing on heads, no getting wedged). Off while rolling/dashing (they pass through)
	// and during post-hit i-frames. Against a wall, the enemy gets nudged instead.
	[Export] public float BodyPushSpeed = 100f;
	// Every sword hit dealt: a micro shake scaled by the move's weight (same weight as its hit-stop).
	[Export] public float HitDealtShake = 1.6f;
	[Export] public float HitDealtShakeDuration = 0.09f;
	// Spark amount/size per combo hit; the finisher and kills go bigger.
	[Export] public float HitSparkIntensity = 1f;
	[Export] public float FinisherSparkIntensity = 1.7f;
	// The blow that kills: a longer freeze, a heavy shake and a big burst, then a short slow-motion
	// tail before time snaps back.
	[Export] public float KillHitStopDuration = 0.2f;
	[Export] public float KillShake = 6f;
	[Export] public float KillShakeDuration = 0.3f;
	[Export] public float KillSparkIntensity = 2.6f;
	[Export] public float KillSlowMoScale = 0.3f;
	[Export] public float KillSlowMoDuration = 0.22f;
	// Poise damage per move against enemies (see Enemy.MaxPoise), keyed by the attack animation out
	// when the hit lands; multi-pulse combo hits deal it per pulse. Unlisted moves deal
	// DefaultPoiseDamage; the down-attack pound deals PoundPoiseDamage.
	[Export] public Godot.Collections.Dictionary<string, float> PoiseDamageByAttack = new()
	{
		{ "attack1", 10f },
		{ "attack2", 7f },
		{ "attack3", 7f },
		{ "attack4", 6f },
		{ "air_attack1", 8f },
		{ "air_attack2", 8f },
		{ "air_attack3", 12f },
		{ "run_attack", 15f },
		{ "charged_attack", 35f },
		{ "crouch_attack", 10f },
		{ "ladder_attack", 8f },
		{ "run_thrust", 18f },
		{ "air_thrust", 15f },
	};
	[Export] public float DefaultPoiseDamage = 10f;
	[Export] public float PoundPoiseDamage = 20f;
	// Landing a horizontal hit nudges the player back a few pixels (Hollow Knight's recoil), so a
	// string of hits keeps its own spacing instead of walking into the enemy.
	[Export] public float HitRecoilSpeed = 150f;
	[Export] public float HitRecoilDuration = 0.08f;
	[Export] public float AttackAnimDuration = 0.62f;
	[Export] public float ComboResetWindow = 0.7f;
	// DS1 doesn't publish per-weapon stamina costs anywhere accessible (unlike DS3, where the
	// community datamined exact numbers). 15% is the midpoint of DS3's straight sword R1 cost
	// (~19.5 stamina out of a 91-160 bar depending on Endurance, i.e. ~12-21%) — the closest real
	// reference available, used deliberately as a stand-in since no DS1-specific figure exists.
	[Export] public int AttackStaminaCost = 15;
	[Export] public float CrouchWeaponTrailYOffset = 30f;
	[Export] public float HealAnimDuration = 0.8f;
	// Frame of the "heal" clip where the health lands (8 = the red flash right after the swallow in
	// MainChar_DrinkHealthPotion). A hit before it wastes the drink; after it, the heal already counted.
	[Export] public int HealApplyFrame = 8;
	[Export] public float DashSpeed = 560f;
	[Export] public float DashDuration = 0.26f;
	[Export] public float DashIframeDuration = 0.28f;
	[Export] public float DashCooldown = 0.5f;
	// Neon afterimages left behind while dashing (see RunDashGhosts). Colours match the sword trails.
	[Export] public float DashGhostInterval = 0.035f;
	[Export] public float DashGhostLifetime = 0.22f;
	[Export] public float DashGhostAlpha = 0.85f;
	[Export] public float DashGhostIntensity = 1.8f;
	[Export] public Color DashGhostColor = new(0.15f, 0.65f, 1f, 1f);
	[Export] public Color DashGhostFireColor = new(1f, 0.55f, 0.2f, 1f);
	// Same afterimages, much fainter, while rising from a jump (see RunJumpGhosts). Same colours.
	[Export] public float JumpGhostInterval = 0.05f;
	[Export] public float JumpGhostLifetime = 0.16f;
	[Export] public float JumpGhostAlpha = 0.3f;
	[Export] public float JumpGhostIntensity = 1.1f;
	// Ground dust puffs ("jump_dust" on a ground takeoff, "land_dust" on touchdown); null = none.
	// Frames are expected with the dust's bottom edge at the frame's bottom (see SpawnDust).
	[Export] public SpriteFrames DustFrames;
	// Crouch beat on the floor before a ground jump lifts off (plays "jump_squat" when the sheet
	// has it; 0 or no clip = instant jump).
	[Export] public float JumpSquatDuration = 0.07f;
	// 25% of a 100 MaxStamina bar — matches Dark Souls 1's actual roll cost (community-measured: a
	// full bar gets you about 4 rolls, i.e. ~25% each).
	[Export] public int DashStaminaCost = 25;
	// Slower than Dash but travels almost as far (~105px vs Dash's ~146px) and ground-only, with
	// the same i-frame window as Dash. RollDuration also has to leave the "roll" clip (7 frames at
	// speed 12) enough time to actually read as a roll instead of getting cut after a frame or two.
	[Export] public float RollSpeed = 300f;
	[Export] public float RollDuration = 0.35f;
	[Export] public float RollIframeDuration = 0.28f;
	// Rolling through an enemy: how much longer the roll may carry on to clear it, and the i-frame
	// slice re-granted each frame while still overlapping (see StartRoll).
	[Export] public float RollPassThroughMaxExtra = 0.3f;
	[Export] public float RollPassThroughIframeTopUp = 0.1f;
	// Backstab: attacking an enemy with Enemy.Backstabbable from behind (it faces away, close,
	// both grounded) plays the ExecuteDirect execution instead of the combo. BackstabRange is the
	// max centre-to-centre distance; the player snaps to BackstabStandOff behind it for the stab.
	[Export] public Texture2D BackstabSheet;
	[Export] public int BackstabFrameWidth = 192;
	[Export] public float BackstabFps = 16f;
	[Export] public int BackstabStabFrame = 6;
	[Export] public float BackstabRange = 60f;
	[Export] public float BackstabMaxHeightDiff = 24f;
	[Export] public float BackstabStandOff = 30f;
	[Export] public float BackstabDamageMultiplier = 5f;
	// Execution weight (backstab and riposte): the camera pushes in for the whole clip, and the
	// blade going in lands a long freeze, a white pop, heavy sparks and a big shake; a kill then
	// trails into slow motion. All heavier than an ordinary killing blow on purpose.
	[Export] public float ExecutionZoomMultiplier = 1.2f;
	[Export] public float ExecutionHitStopDuration = 0.26f;
	[Export] public float ExecutionFlashAlpha = 0.35f;
	[Export] public float ExecutionFlashDuration = 0.14f;
	[Export] public float ExecutionShake = 8f;
	[Export] public float ExecutionShakeDuration = 0.35f;
	[Export] public float ExecutionSparkIntensity = 3.2f;
	[Export] public float ExecutionSlowMoScale = 0.25f;
	[Export] public float ExecutionSlowMoDuration = 0.45f;
	// Riposte: the same execution on an enemy stunned by parries (see Enemy.ParriesToStun), from
	// any side, with the ExecuteGround downward stab. Damage/range/fps shared with the backstab.
	[Export] public Texture2D RiposteSheet;
	[Export] public int RiposteStabFrame = 5;
	// How close an enemy must be for a parried melee hit to be credited to it (see ReportMeleeParry).
	[Export] public float ParryStunAttributionRange = 110f;
	// A boss is credited with a parry from this many times further (long weapons, big bodies).
	[Export] public float BossParryAttributionScale = 2.5f;
	[Export] public float RollCooldown = 0.35f;
	[Export] public int RollStaminaCost = 10;
	[Export] public float RunThrustSpeed = 420f;
	[Export] public float RunThrustDuration = 0.3f;
	[Export] public float RunThrustHitboxDelay = 0.05f;
	[Export] public float RunThrustCooldown = 0.6f;
	// A heavier committed attack than a normal swing — scaled up from AttackStaminaCost the same way
	// DS1's heavy/strong attacks cost noticeably more stamina than a light attack, not a documented
	// DS1 number itself.
	[Export] public int RunThrustStaminaCost = 23;
	[Export] public Vector2 RunThrustHitboxSize = new(105f, 44.1f);
	[Export] public float RunThrustSecondHitGap = 0.06f;
	// Brightness of the lunge's neon shockwave (see RunThrustEffects).
	[Export] public float RunThrustNeonIntensity = 1.5f;
	[Export] public float CrouchSpeedMultiplier = 0.5f;
	// Playback speed of getting down into the crouch (the sheet's own pace is slow for a key press).
	[Export] public float CrouchDownSpeed = 2.5f;
	[Export] public float ParryWindowDuration = 0.3f;
	// Lockout after a parry window that caught nothing (see UpdateBlock).
	[Export] public float ParryMissRecovery = 0.35f;
	[Export] public float ParryBubbleFadeIn = 0.08f;
	[Export] public float ParryBubbleHold = 0.15f;
	[Export] public float ParryBubbleFadeOut = 0.3f;
	// Two-tier parry (Nine Sols-style): the first PerfectParryWindow of the window is a perfect parry
	// — bigger freeze, shake and clash, more shadow essence, and it counts PerfectParryStunWeight
	// toward the attacker's stun. The rest of the window still deflects, but lets
	// ImperfectParryChipFraction of the hit through as chip damage (never lethal).
	[Export] public float PerfectParryWindow = 0.08f;
	[Export] public float ImperfectParryChipFraction = 0.25f;
	[Export] public int PerfectParryStunWeight = 2;
	[Export] public float PerfectParryHitStopDuration = 0.2f;
	[Export] public float PerfectParryShake = 4f;
	[Export] public float PerfectParryShakeDuration = 0.2f;
	// Fast flurries: a landed parry keeps the window open at least this long, so the next hit of a
	// string can be caught by the press that follows; a press this early before the parry is
	// available again (end of an attack/roll) is kept and opens the window as soon as it is.
	[Export] public float ParryChainExtension = 0.12f;
	// Guard poses: a press within ParryPoseChainWindow of the previous one moves on to the next pose
	// (block_start/idle_block, then the _2 and _3 clips) so spammed parries don't repeat one stance;
	// a fresh press after a pause starts again from the first pose. Measured from when the previous
	// window opened, so it has to outlast ParryWindowDuration + ParryMissRecovery (0.65s) for missed
	// presses to rotate too, not only chained parries.
	[Export] public int ParryPoseCount = 3;
	[Export] public float ParryPoseChainWindow = 1.2f;
	[Export] public float ParryInputBuffer = 0.12f;
	// Shadow essence: the shadow spells' mana. Only parries fill it; shadow spells spend it.
	[Export] public float MaxShadowEssence = 100f;
	// Testing aid: the essence bar stays full and shadow spells cost nothing. Turn off for real play.
	[Export] public bool InfiniteShadowEssence = true;
	// The shadow essence bar under the status bars. Hidden for now (user, 2026-12-11): the essence is
	// infinite and the bar was noise; the logic keeps running underneath.
	[Export] public bool ShowShadowEssenceBar = false;
	[Export] public float ParryEssenceGain = 12f;
	[Export] public float PerfectParryEssenceGain = 30f;
	// Stamina given back by a landed parry (melee or projectile).
	[Export] public int ParryStaminaGain = 25;
	[Export] public int PerfectParryStaminaGain = 40;
	[Export] public float ShadowCloneEssenceCost = 35f;
	[Export] public float ShadowSummonEssenceCost = 50f;
	// Shadow marks (stacked on enemies by every shadow hit, see Enemy.AddShadowMark) are cashed in
	// by the next sword hit: extra damage per mark, and a freeze/shake/ink burst that grows with it.
	[Export] public float DetonationDamagePerMark = 1.2f;
	[Export] public float DetonationHitStopBase = 0.08f;
	[Export] public float DetonationHitStopPerMark = 0.05f;
	[Export] public float DetonationShakePerMark = 2.5f;
	// Calling on the shadow drains the world of colour for a moment (ShadowCastVeil.gdshader).
	[Export] public float ShadowVeilStrength = 0.65f;
	[Export] public float ShadowVeilIn = 0.06f;
	[Export] public float ShadowVeilHold = 0.12f;
	[Export] public float ShadowVeilOut = 0.4f;
	[Export] public SpriteFrames FireSpriteFrames;
	// Fire imbue look that keeps the same character: when set, entering fire swaps only the
	// sprite's material (e.g. a palette with a burning blade) and FireSpriteFrames is ignored.
	[Export] public Material FireMaterial;
	// Identity layer over the bought sheet (see CharacterFlair): cape, element-coloured eye glow and
	// element aura, placed with the per-frame neck/eye table measured on the sheet.
	[Export] public string BodyPointsPath = "res://resources/sprites/MainCharBodyPoints.json";
	[Export] public bool CapeEnabled = true;
	[Export] public bool EyeGlowEnabled = true;
	[Export] public bool ElementAuraEnabled = true;
	[Export] public Color CapeColor = new(0.141f, 0.149f, 0.18f);
	[Export] public Color CapeShadeColor = new(0.086f, 0.09f, 0.11f);
	[Export] public Color CapeOutlineColor = new(0.04f, 0.04f, 0.05f);
	// Poison/ice looks are built from FireMaterial at runtime with the blade's three swapped
	// colours (its last three palette entries) replaced by these, brightest first.
	[Export] public Color[] PoisonBladeColors = { new(0.914f, 1f, 0.69f), new(0.561f, 0.878f, 0.29f), new(0.243f, 0.541f, 0.173f) };
	[Export] public Color[] IceBladeColors = { new(0.95f, 0.99f, 1f), new(0.62f, 0.9f, 1f), new(0.29f, 0.56f, 0.82f) };
	// Neon tint of trails/afterimages per element (normal and fire use DashGhostColor/DashGhostFireColor).
	[Export] public Color PoisonElementTint = new(0.45f, 1f, 0.35f, 1f);
	[Export] public Color IceElementTint = new(0.62f, 0.93f, 1f, 1f);
	[Export] public Color LightningElementTint = new(1f, 0.9f, 0.2f, 1f);
	[Export] public Color[] LightningBladeColors = { new(1f, 1f, 0.85f), new(1f, 0.9f, 0.3f), new(0.85f, 0.6f, 0.1f) };
	// Fire/ice/lightning trails throw this many times more sparks than normal (see PrepareTrailSparks).
	[Export] public float ElementSparkMultiplier = 2.5f;
	// Lightning imbue: seconds between the little bolts crackling off a running trail.
	[Export] public float LightningBoltInterval = 0.045f;
	[Export] public float TransformationInDuration = 1.5f;
	[Export] public float TransformationOutDuration = 0.9f;
	[Export] public int BaseMaxStamina = 200;
	[Export] public float ChargedAttackDuration = 1f;
	[Export] public Vector2 ChargedAttackHitboxSize = new(90f, 50f);
	[Export] public float ChargedAttackReach = 60f;
	// The charged draw is the heaviest blow in the kit: it hits ChargedDamageMultiplier times harder,
	// and on contact the world stops (long freeze, heavy shake, a white screen flash, the biggest
	// burst), the target is launched away (non-boss, non-heavy), and the player is driven back.
	[Export] public float ChargedDamageMultiplier = 2.5f;
	[Export] public float ChargedHitStopDuration = 0.32f;
	[Export] public float ChargedShake = 9f;
	[Export] public float ChargedShakeDuration = 0.45f;
	[Export] public float ChargedSparkIntensity = 3.2f;
	[Export] public float ChargedScreenFlashAlpha = 0.35f;
	[Export] public float ChargedScreenFlashDuration = 0.12f;
	[Export] public Vector2 ChargedLaunchVelocity = new(520f, -240f);
	[Export] public float ChargedLaunchDuration = 0.28f;
	[Export] public float ChargedRecoilDuration = 0.2f;
	// Sō Ryū Sen (Kenshin's twin dragon flash): when the charged draw hits nothing, a wider spin
	// (attack2) follows SoRyuSenDelay later. Set by hand until the skill tree grants it.
	[Export] public bool SoRyuSenEnabled = true;
	[Export] public float SoRyuSenDelay = 0.08f;
	[Export] public Vector2 SoRyuSenHitboxSize = new(110f, 56f);
	[Export] public float SoRyuSenReach = 40f;
	// Blink tint shown once the charge is full (the only charge feedback).
	[Export] public Color ChargedReadyBlinkColor = new(1f, 0.25f, 0.25f, 1f);
	// Sword-tip path for the charged attack's neon trail, in the "charged_attack" sprite frame's
	// own pixel space (top-left origin). Measured per sprite sheet, so each skin scene sets its
	// own; empty = no trail.
	[Export] public Vector2[] ChargedTrailPath = System.Array.Empty<Vector2>();
	// How long the trail takes to draw along ChargedTrailPath — should match the frames where the
	// blade actually sweeps in the sheet.
	[Export] public float ChargedTrailDrawTime = 0.14f;
	// Same idea for the air combo (air_attack1..3): blade-tip paths in each clip's frame-pixel
	// space, plus when the swing starts and how long it takes. Empty path = falls back to the
	// matching ground hit's procedural trail.
	[Export] public Vector2[] AirAttack1TrailPath = System.Array.Empty<Vector2>();
	[Export] public Vector2[] AirAttack2TrailPath = System.Array.Empty<Vector2>();
	[Export] public Vector2[] AirAttack3TrailPath = System.Array.Empty<Vector2>();
	// x = delay before drawing, y = draw time (seconds), per air hit.
	[Export] public Vector2 AirAttack1TrailTiming = new(0f, 0.1f);
	[Export] public Vector2 AirAttack2TrailTiming = new(0f, 0.18f);
	[Export] public Vector2 AirAttack3TrailTiming = new(0.08f, 0.16f);
	// Same for the ground combo's third hit ("attack3" clip); timing counted from the attack's start.
	// Empty path = the procedural thrust trail.
	[Export] public Vector2[] Attack3TrailPath = System.Array.Empty<Vector2>();
	[Export] public Vector2 Attack3TrailTiming = new(0.1f, 0.08f);
	// The combo's 4th hit (rising slash, "attack4" clip) — measured on the MainCharacter pack.
	[Export] public Vector2[] Attack4TrailPath = { new(118, 58), new(123, 44), new(124, 28), new(110, 10), new(90, 2), new(74, 4) };
	[Export] public Vector2 Attack4TrailTiming = new(0.16f, 0.09f);
	// Down-attack (pound) trails, measured on the MainCharacter pack: the blade point the falling
	// line follows (in the "down_attack_loop" frame's pixel space), and the slam crescent drawn on
	// touchdown ("down_attack_landing" clip, path + delay/draw time).
	[Export] public Vector2 PoundTrailBladePixel = new(68f, 62f);
	[Export] public Vector2[] PoundLandingTrailPath = { new(100, 46), new(118, 52), new(132, 68), new(134, 82), new(120, 92), new(98, 95) };
	[Export] public Vector2 PoundLandingTrailTiming = new(0f, 0.06f);
	// How long the slam pose holds after bouncing off an enemy before normal air animations resume.
	[Export] public float PoundBounceSlamHold = 0.14f;
	// Opening the ground combo while moving faster than this fraction of Speed uses "run_attack"
	// (when the sheet has it) instead of attack1, with its own blade-tip trail.
	[Export] public float RunAttackSpeedThreshold = 0.3f;
	// Default measured on the MainCharacter pack's MainChar_RunAttack sheet (kept here rather than
	// in Player.tscn to avoid another on-disk scene edit while the editor has it open).
	[Export] public Vector2[] RunAttackTrailPath = { new(72, 14), new(98, 38), new(126, 54), new(143, 63), new(126, 70), new(96, 72), new(72, 67) };
	[Export] public Vector2 RunAttackTrailTiming = new(0.17f, 0.08f);
	// attack3's thrust shakes the sprite back and forth while the blade is out (reads as a burst
	// of stabs over its 3 damage pulses). Starts when the hitbox opens.
	[Export] public float ThrustVibrationAmplitude = 2.5f;
	[Export] public float ThrustVibrationDuration = 0.18f;
	[Export] public float ThrustVibrationInterval = 0.03f;
	// Attacking from a ladder ("ladder_attack" clip): when the hitbox opens (to match the sheet's
	// swing frame) and the blade-tip trail path/timing for that swing.
	[Export] public float LadderAttackHitDelay = 0.15f;
	[Export] public Vector2[] LadderAttackTrailPath = System.Array.Empty<Vector2>();
	[Export] public Vector2 LadderAttackTrailTiming = new(0.15f, 0.1f);
	// Same for the crouch attack ("crouch_attack" clip). Timing x is counted from when the hitbox
	// opens (AttackHitboxDelay into the attack). Empty path = the old pivot-traced arc.
	[Export] public Vector2[] CrouchTrailPath = System.Array.Empty<Vector2>();
	[Export] public Vector2 CrouchTrailTiming = new(0f, 0.08f);
	[Export] public float PoundSpeed = 500f;
	[Export] public float PoundBounceVelocity = -420f;
	[Export] public Vector2 PoundHitboxSize = new(50f, 70f);
	[Export] public float PoundHitboxReach = 40f;
	[Export] public Vector2 UpAttackHitboxSize = new(46f, 90f);
	[Export] public float UpAttackHitboxReach = 40f;
	[Export] public float UpAttackCooldown = 0.4f;
	// The up attack reuses air_attack1's trail path scaled out from this point (the body's centre,
	// in that clip's frame pixels) so the streak reaches as far as the up hitbox does.
	[Export] public Vector2 UpAttackTrailPivot = new(92f, 60f);
	[Export] public float UpAttackTrailReachScale = 1.35f;
	// Animation-only for now — no effect/projectile is spawned yet, this just gets the two existing
	// "spell"/"spell2" clips playable; actual spell effects get attached to these slots later.
	// Duration matches each clip's frame_count / speed (see FireWarriorSpriteFrames.tres).
	[Export] public float SpellAnimDuration = 0.9f;
	// Spell 1 = shadow clone (see CastSpell / ShadowClone).
	// Clon básico tier, 0-3: the clone swings 1, 2, 3 or the whole combo (attack1..attack4). Set by
	// hand until the skill tree grants the upgrades.
	[Export(PropertyHint.Range, "0,3")] public int ShadowCloneLevel;
	// Casting the Clon básico hops the player back (MainChar_BackDash, facing kept) while the clone
	// takes their spot and swings — buys distance in the same motion. Slides for
	// BackDashMoveDuration; the rest of the clip is the recovery.
	[Export] public Texture2D BackDashSheet;
	[Export] public float BackDashFps = 24f;
	[Export] public float BackDashSpeed = 360f;
	[Export] public float BackDashMoveDuration = 0.25f;
	[Export] public int ShadowCloneStaminaCost = 20;
	[Export] public float ShadowCloneCooldown = 1.2f;
	[Export] public float ShadowCloneSpawnDelay = 0.3f;
	[Export] public float ShadowCloneOffsetX = 34f;
	[Export] public float ShadowCloneAlpha = 0.8f;
	[Export] public float ShadowCloneIntensity = 1.6f;
	[Export] public float ShadowCloneFadeIn = 0.08f;
	[Export] public float ShadowCloneFadeOut = 0.2f;
	// The four shadow clones share spell 1 (Q casts the selected one, C cycles; see CastSpell and
	// CycleShadowSpell) and its stamina cost/cooldown. Levels are set by hand until the skill tree.
	// Clon señuelo (DS1 lure skull): thrown on an arc; enemies within ShadowDecoyLureRadius walk to it
	// for ShadowDecoyDuration. +1 bursts at the end, +2 a bigger, harder burst.
	[Export(PropertyHint.Range, "0,2")] public int ShadowDecoyLevel;
	[Export] public Vector2 ShadowDecoyThrowVelocity = new(260f, -260f);
	[Export] public float ShadowDecoyDuration = 4f;
	[Export] public float ShadowDecoyLureRadius = 280f;
	[Export] public float ShadowDecoyBurstRadius = 70f;
	[Export] public float ShadowDecoyBurstDamageMultiplier = 1.5f;
	[Export] public float ShadowDecoyBigBurstRadius = 120f;
	[Export] public float ShadowDecoyBigBurstDamageMultiplier = 2.5f;
	// Clon eco: appears with the player and copies them live, ShadowEchoDelay seconds behind, for
	// ShadowEchoDuration (ShadowEchoLongDuration from +1). +2 echoes parries too (a hit on the player
	// within ShadowEchoParryRadius of an echo replaying a parry is parried); +3 adds a second echo at
	// twice the delay.
	[Export(PropertyHint.Range, "0,3")] public int ShadowEchoLevel;
	[Export] public float ShadowEchoDelay = 0.35f;
	[Export] public float ShadowEchoDuration = 4f;
	[Export] public float ShadowEchoLongDuration = 8f;
	[Export] public float ShadowEchoParryRadius = 110f;
	// Clon manipulable: steered for ShadowPuppetDuration (ShadowPuppetLongDuration from +1, which also
	// unlocks its combo). +2 is meant to parry (not built yet); +3 bursts when it ends.
	[Export(PropertyHint.Range, "0,3")] public int ShadowPuppetLevel;
	[Export] public float ShadowPuppetDuration = 5f;
	// Sombra berserker: the steered shadow at full fury. Faster than the body, hits
	// BerserkerDamageMultiplier times harder with a heavy freeze/shake, stacks BerserkerMarksPerHit
	// marks, never flinches. Its life is the shadow essence: it burns BerserkerEssenceDrainPerSecond
	// and each point of damage it takes costs BerserkerEssencePerDamage. When the essence runs out it
	// shatters and the body eats BerserkerBacklashMultiplier times the blow that broke it.
	[Export] public float BerserkerDuration = 10f;
	[Export] public float BerserkerSpeedMultiplier = 1.3f;
	[Export] public float BerserkerDamageMultiplier = 3f;
	[Export] public int BerserkerMarksPerHit = 2;
	[Export] public float BerserkerEssenceDrainPerSecond = 6f;
	[Export] public float BerserkerEssencePerDamage = 1.5f;
	[Export] public float BerserkerBacklashMultiplier = 2f;
	[Export] public float BerserkerHitStopDuration = 0.2f;
	[Export] public float BerserkerShake = 6f;
	[Export] public Color BerserkerColor = new(1f, 0.1f, 0.15f, 1f);
	// Robo de sombra: a yellow chain finds the nearest enemy in sight (favouring the one in front),
	// tears its shadow out — the enemy stands hollow, stunned — and the player steers that shadow,
	// with that enemy's own look and attack. Costs StealEssenceCost once; while steering it drains
	// StealLifeDrainPerSecond of max health per second (never below 1 HP — at 1 it throws you back).
	// Bosses can be hooked (marked) but their shadow can't be taken.
	// Coraza de sombra: wrapped in ink for CarapaceDuration. Its next CarapaceHits hits land at
	// CarapaceDamageFraction, with no knockback, and mark whoever struck; when it breaks or runs out it
	// bursts and detonates the marks on everyone who hit it. Expensive on purpose.
	[Export] public float CarapaceEssenceCost = 70f;
	[Export] public float CarapaceDuration = 4f;
	[Export] public int CarapaceHits = 3;
	[Export] public float CarapaceDamageFraction = 0.5f;
	// The trade: wearing it, the player's own blows land softer (scales AttackPower while it lasts).
	[Export] public float CarapaceDamageDealtMultiplier = 0.75f;
	[Export] public float StealEssenceCost = 40f;
	[Export] public float StealRange = 300f;
	[Export] public float StealLifeDrainPerSecond = 0.03f;
	[Export] public float StealMaxDuration = 8f;
	[Export] public float StealDamageMultiplier = 1.5f;
	[Export] public Color StealColor = new(1f, 0.85f, 0.1f, 1f);
	[Export] public float ShadowPuppetLongDuration = 9f;
	[Export] public float ShadowPuppetBurstRadius = 90f;
	[Export] public float ShadowPuppetBurstDamageMultiplier = 2f;
	// Clon embestida: shoots forward ShadowRushDistance at ShadowRushSpeed, cutting everything it
	// passes (stops on walls). +1 = Meteoros de Pegaso: it stops on the first enemy it touches and
	// lands ShadowRushMeteorHits hits of AttackPower × ShadowRushMeteorDamageMultiplier on it.
	[Export(PropertyHint.Range, "0,1")] public int ShadowRushLevel;
	[Export] public float ShadowRushSpeed = 620f;
	[Export] public float ShadowRushDistance = 260f;
	[Export] public int ShadowRushMeteorHits = 10;
	[Export] public float ShadowRushMeteorDuration = 0.6f;
	[Export] public float ShadowRushMeteorDamageMultiplier = 0.3f;
	[Export] public float ShadowRushMeteorRange = 70f;
	// Clon centinela: planted where cast for ShadowSentinelDuration; the first hit that would land on
	// the player within ShadowSentinelGuardRadius of it is parried by it instead, then it counters
	// the nearest enemy within ShadowSentinelCounterRange with one swing.
	[Export] public float ShadowSentinelDuration = 6f;
	[Export] public float ShadowSentinelGuardRadius = 110f;
	[Export] public float ShadowSentinelCounterRange = 160f;
	// Tornado spell (key 1, "spell_tornado"): a procedural Tornado that travels forward, hitting every
	// enemy inside it each tick for AttackPower × TornadoDamageMultiplier (it never moves them).
	[Export] public int TornadoStaminaCost = 30;
	[Export] public float TornadoCooldown = 3f;
	[Export] public float TornadoCastDelay = 0.35f;
	[Export] public float TornadoOffsetX = 40f;
	[Export] public float TornadoDamageMultiplier = 0.5f;
	// Variant tuning (see SpawnTornadoVariant). Double: second tornado this far beyond the first.
	[Export] public float DoubleTornadoGap = 70f;
	// Mini: three small airborne tornadoes fanned out at these angles (degrees, negative = upward),
	// launched from this height above the player's centre.
	[Export] public float[] MiniTornadoAngles = { -35f, -12f, 10f };
	[Export] public float MiniTornadoScale = 0.4f;
	[Export] public float MiniTornadoDamageMultiplier = 0.5f;
	[Export] public float MiniTornadoLifetime = 2f;
	[Export] public float MiniTornadoLaunchHeight = 10f;
	// Growing: starts this small and grows with each enemy it touches (see Tornado.GrowPerEnemy).
	[Export] public float GrowingTornadoStartScale = 0.4f;
	// Wind shield (key 7): a tornado wrapped around the player — fully invulnerable (no damage,
	// knockback or poison) and no sword while it lasts; it also grazes whatever touches it.
	[Export] public float WindShieldDuration = 2f;
	[Export] public int WindShieldStaminaCost = 40;
	[Export] public float WindShieldCooldown = 8f;
	[Export] public float WindShieldDamageMultiplier = 0.25f;
	// Hurricane super (key 8): a screen-wide tornado ticking fast over everything on screen
	// (bosses included). Needs this fraction of a full stamina bar and spends all of it.
	[Export] public float HurricaneDuration = 2.2f;
	[Export] public float HurricaneTickInterval = 0.1f;
	[Export] public float HurricaneDamageMultiplier = 0.35f;
	[Export] public float HurricaneCooldown = 30f;
	[Export] public float HurricaneStaminaFraction = 1f;
	// Poison spit (key 2, "spell_poison"): the spiders' lobbed poison glob, thrown forward — hits for
	// AttackPower on impact, poisons the enemy, and leaves a puddle that poisons enemies walking in.
	[Export] public PackedScene PoisonSpitScene = GD.Load<PackedScene>("res://scenes/world/Rehusables/PoisonSpit.tscn");
	[Export] public int PoisonSpitStaminaCost = 15;
	[Export] public float PoisonSpitCooldown = 0.8f;
	[Export] public float PoisonSpitCastDelay = 0.25f;
	[Export] public Vector2 PoisonSpitVelocity = new(320f, -170f);
	[Export] public float PoisonSpitSpawnYOffset = -8f;
	[Export] public int PoisonSpitTickDamage = 4;
	// Fireball (key 3, "spell_fireball"): a procedural Fireball fired straight ahead that bursts on
	// impact, burning everything in its blast for AttackPower × FireballDamageMultiplier.
	[Export] public int FireballStaminaCost = 20;
	[Export] public float FireballCooldown = 0.9f;
	[Export] public float FireballCastDelay = 0.25f;
	[Export] public float FireballDamageMultiplier = 1.4f;
	[Export] public float FireballSpawnYOffset = -12f;
	// Bastón summons: 4 cycles the selected slot, 5 summons it (costs 1 use + stamina) and hands
	// control to the shadow while the player stands still and vulnerable, 6 discards the selected
	// slot (asks which). See ShadowSummon for what ends the control.
	// Off since 2026-11-04 (user removed enemy summons and the uses gained from kills): no keys, no HUD.
	// Code parked so it can come back; turn this on together with Enemy.DropsShadowEssence.
	[Export] public bool BastonSummonsEnabled = false;
	[Export] public int ShadowSummonStaminaCost = 10;
	[Export] public float ShadowSummonCooldown = 0.6f;
	[Export] public float ShadowSummonDamageMultiplier = 1f;
	[Export] public float ShadowSummonReach = 50f;
	// How many swings one summon gets before it vanishes (the upgrade path: 1 → 2).
	[Export] public int ShadowSummonHits = 2;
	[Export] public float ShadowSummonDuration = 10f;
	[Export] public float ShadowSummonMoveSpeed = 110f;
	// Pulse on the player's body while a summon is being steered (it's standing there exposed).
	[Export] public Color SummonVulnerableTint = new(1f, 0.45f, 0.45f, 1f);
	[Export] public float SummonVulnerablePulseSpeed = 6f;
	[Export] public float ShadowSummonIntensity = 1.6f;
	[Export] public Color ShadowSummonColor = new(0.55f, 0.35f, 1f, 1f);
	// Flying sword (see ThrowFlyingSword): release moment into the throw clip, how far it flies
	// before boomeranging back, and the height (from the player's centre) it travels/is caught at.
	[Export] public int FlyingSwordStaminaCost = 15;
	[Export] public float FlyingSwordReleaseDelay = 0.2f;
	[Export] public float FlyingSwordRange = 240f;
	[Export] public float FlyingSwordHeight = -14f;
	[Export] public float FlyingSwordDamageMultiplier = 0.8f;
	[Export] public float LookUpOffset = -80f;
	[Export] public float LookDownOffset = 60f;
	[Export] public float LookSmoothSpeed = 4f;
	[Export] public float BaseCameraOffsetY = -60f;
	// A soft light around the player in dark maps only (SceneDarkness), Hollow Knight-style, so the
	// character reads against the cave backdrops without lighting the room.
	[Export] public bool AuraEnabled = true;
	[Export] public Color AuraColor = new(0.8f, 0.88f, 1f, 1f);
	[Export] public float AuraEnergy = 0.9f;
	[Export] public float AuraTextureScale = 2.4f;
	// Mine and cave: a smaller, softer aura that leaves the backdrop black (anything drawn behind
	// AuraBackdropZ). A map belongs here when its path starts with one of these.
	[Export] public string[] SmallAuraMaps =
	{
		"res://scenes/world/Mapas/Cueva1/",
		"res://scenes/world/Mapas/MinaNueva/",
		"res://scenes/world/Mapas/AntesalaArana",
		"res://scenes/world/Mapas/SpiderBossArena",
		"res://scenes/world/Mapas/HabitacionRecompensaSpider",
	};
	[Export] public float SmallAuraEnergy = 0.55f;
	[Export] public float SmallAuraTextureScale = 2.2f;
	[Export] public int AuraBackdropZ = -4;
	// Bottom HUD rows (clone picker, Bastón slots, quick bar) fade to this alpha while the player is
	// behind them, since low floors sit right under them.
	[Export] public float HudBehindAlpha = 0.3f;
	[Export] public float HudFadeSpeed = 8f;
	public float ProfileCameraOffsetY { get; set; }
	// Ground kept visible under the player's feet when the camera framing would hide them.
	[Export] public float PlayerBottomMargin = 24f;
	public float ProfileZoom { get; set; } = 1.78f;

	// Read-only combat state for enemy AI to react to (see EnemyCombatCoordinator) — an enemy
	// that can tell whether the player is blocking, mid-swing, or dashing can make an actual
	// tactical choice instead of just swinging whenever it's in range.
	public bool IsBlocking => _isBlocking;
	// A parry window just closed on nothing: the lockout (ParryMissRecovery) enemies punish.
	public bool IsParryRecovering => _parryRecoveryTimer > 0f;
	public bool IsAttacking => _attacking;
	public bool IsDashing => _isDashing;
	// Diving with the pound (down attack): Las Lavas' PisoAgrietado only breaks under this.
	public bool IsPounding => _isPounding;
	// Snared (a bear trap clamped on the feet): no walking, jumping, dashing or rolling until it runs
	// out — turning, attacking and parrying still work, so the answer is to fight from the spot.
	public bool IsSnared => _snareTimer > 0f;
	public void Snare(float duration)
	{
		_snareTimer = Mathf.Max(_snareTimer, duration);
		_dashBufferTimer = 0f;
		_rollBufferTimer = 0f;
	}
	// Wrapped up (the arena spider's cocoon): snared AND no attack, parry or flask; the attack
	// button is read by whoever trapped him instead (mash to break free). ReleaseSnare frees him.
	public bool Atrapado { get; set; }
	public void ReleaseSnare() => _snareTimer = 0f;
	public bool IsRolling => _isRolling;
	// Drinking the heal flask (read by enemies that punish healing, e.g. MushroomBoss).
	public bool IsHealing => _healing;
	public bool IsFacingRight => _facingRight;
	// Sigilo = crouched on the ground: enemies with their back to him don't notice him
	// (Enemy.SneakingBehindUnseen).
	public bool IsSneaking => _crouching && IsOnFloor();
	[Export] public float BossZoomDistance = 500f;
	[Export] public float BossZoomInMultiplier = 0.75f;
	[Export] public float ZoomSmoothSpeed = 3f;
	// Keep a boss that goes high above the player in frame (camera shifts up + pulls back).
	[Export] public float BossFramingThreshold = 120f;
	[Export] public float BossFramingMargin = 90f;
	[Export] public float BossFramingMinZoom = 0.8f;
	// How long the boss bar stays up (at zero) after the boss dies before fading out.
	[Export] public float BossBarCloseDelay = 1.2f;
	private float _bossFramingOffsetY;
	[Export] public float HeadLookUpAngle = -25f;
	[Export] public float WeaponRestAngle = -20f;
	[Export] public float WeaponSwingStartAngle = -70f;
	[Export] public float WeaponSwingEndAngle = 60f;
	// How far from WeaponPivot's origin the traced blade tip sits. A screen-captured playtest
	// showed 62 reading as a detached blob (that was also before the width got fixed) — 52 with
	// today's much thinner line reads as a longer, further-out arc without that problem.
	[Export] public float SwordArcTrailRadius = 52f;
	// Minimum tip movement (px) before a new trail point is recorded — see RunSwordArcTrail's
	// hit-stop comment for why this matters.
	[Export] public float MinSwordArcPointSpacing = 1.5f;
	// attack2's own quick circular spin trail (see RunSwordSpinTrail) — shorter and a much
	// wider sweep than attack1's arc, on purpose, so it reads as its own move.
	[Export] public float SwordSpinDuration = 0.2f;
	[Export] public float SwordSpinDegrees = 280f;
	// Its own radius (bigger than SwordArcTrailRadius) instead of sharing attack1's — this arc
	// is meant to read as a bit more generous/dramatic than attack1's, not the same size.
	[Export] public float SwordSpinRadius = 56f;
	// attack3's own forward-piercing thrust trail (see RunSwordThrustTrail).
	[Export] public float SwordThrustReach = 70f;
	[Export] public float SwordThrustExtendDuration = 0.08f;
	[Export] public float SwordThrustHoldDuration = 0.1f;
	// Crouch attack's own trail (see RunCrouchArcTrail): unlike attack2's invented circle, this
	// actually swings _weaponPivot through this shallow angle range and traces THAT real motion,
	// same idea as attack1 — just a smaller, lower arc matching a quick crouched horizontal cut.
	// A video capture showed 42 leaving a visible gap between the character and the whole arc
	// (the arc only ever draws its 42-unit-out edge, never anything closer), reading as a
	// detached floating blob instead of a cut coming off the blade — much smaller fixes that.
	[Export] public float CrouchArcRadius = 24f;
	[Export] public float CrouchSwingStartAngle = -20f;
	[Export] public float CrouchSwingEndAngle = 55f;
	[Export] public float CrouchArcDuration = 0.16f;
	[Export] public float KnockbackDuration = 0.35f;
	// Pop straight up on every hit taken (regardless of the attack's own direction) so it reads as
	// a Hollow Knight-style launch-and-arc instead of a flat horizontal shove — gravity takes over
	// from here once applied, same as any other airborne velocity.
	[Export] public float KnockbackUpwardVelocity = 260f;
	[Export] public float FallDeathY = 700f;
	[Export] public float MaxAirborneTime = 15f;
	[Export] public float SprintSpeedMultiplier = 1.6f;
	[Export] public float WalkSwingAmplitudeDeg = 18f;
	[Export] public float RunSwingAmplitudeDeg = 30f;
	[Export] public float WalkCycleSpeed = 8f;
	// The run clip plays in proportion to the actual run speed (1x at Speed), never slower than this.
	[Export] public float RunAnimMinScale = 0.5f;
	// Frames of "run" / "run_torch" where a foot lands: the step sounds there, and sprinting also
	// kicks up a small puff ("step_dust") this far ahead of the body's centre.
	[Export] public int[] RunStepFrames = { 2, 7 };
	[Export] public float StepDustForward = 6f;
	[Export] public float JumpLegAngleDeg = -15f;
	[Export] public float JumpArmAngleDeg = 20f;
	[Export] public float ClimbSpeed = 130f;
	[Export] public float SwimSpeed = 100f;
	// How far the player's origin rests above the water surface once floating — negative dips
	// the origin below the surface line instead, submerging more of the body. -22 leaves roughly
	// the top ~10px of the 64px-tall collision box (head/neck area) above water.
	[Export] public float SwimFloatOffset = -22f;
	[Export] public float SwimFloatCorrectionSpeed = 250f;
	[Export] public float ClimbHorizontalSpeedMultiplier = 0.6f;
	[Export] public float LadderJumpLockoutDuration = 0.25f;
	// Gripping a ZonaTrepable (a climbable boss body): free 4-way climbing over its surface.
	[Export] public float GripClimbSpeed = 120f;
	// Stamina per second just to hang on, and while moving over the surface.
	[Export] public float GripStaminaPerSecond = 6f;
	[Export] public float GripMoveStaminaPerSecond = 12f;
	// After letting go (jump, out of stamina, hit) no re-grab for this long.
	[Export] public float GripLockoutDuration = 0.35f;
	// Cap on the surface's own velocity handed to the player on release (a swinging arm flings).
	[Export] public float GripMaxFlingSpeed = 700f;
	[Export] public float InputBufferWindow = 0.15f;
	// Jump pressed this long before touching down still jumps on landing.
	[Export] public float JumpBufferWindow = 0.12f;
	// Grace after walking off a ledge where the ground jump still works; past it, falling counts as
	// having spent the ground jump (only a double jump is left, if unlocked).
	[Export] public float CoyoteTime = 0.1f;
	// Roll's own buffer, long enough to outlast RollCooldown, so pressing roll at the end of a roll
	// (or just before landing) chains instead of getting swallowed.
	[Export] public float RollBufferWindow = 0.35f;

	[Export] public float WallClimbSpeed = 110f;
	[Export] public float WallSlideSpeed = 60f;
	[Export] public float WallJumpVelocityX = 260f;
	[Export] public float WallJumpVelocityY = -380f;
	[Export] public float WallJumpLockoutDuration = 0.2f;
	[Export] public float LedgeGrabOffsetX = 16f;
	[Export] public float LedgeSurfaceProbeHeight = 70f;
	[Export] public float LedgeHangDropY = 26f;
	[Export] public float LedgeClimbForwardX = 26f;
	[Export] public float LedgeClimbDuration = 0.35f;
	// With a dedicated "ledge_climb" clip the body only travels up during these frames of it
	// (the sheet hangs/pulls in place first, then tucks over the edge); the climb ends when the
	// clip does, so LedgeClimbDuration only applies to sheets without that clip.
	[Export] public int LedgeClimbMoveStartFrame;
	[Export] public int LedgeClimbMoveEndFrame = 1;
	// Nudges only the sprite toward the wall while hanging (eased back out as the climb moves up),
	// for sheets whose hang pose sits back from the frame centre — the body itself stays
	// LedgeGrabOffsetX away so its collider never overlaps the wall.
	[Export] public float LedgeHangVisualShiftX;
	[Export] public float LedgeGrabLockoutDuration = 0.3f;
	// What the player has to hold for a ledge to catch them: grabbing every edge brushed in the air
	// felt like the character hanging on its own. HoldUp = only while holding up; TowardWallOrUp =
	// up, or pushing into the wall (Blasphemous-style); Automatic = any edge (the old behaviour).
	public enum LedgeGrabInputMode { HoldUp, TowardWallOrUp, Automatic }
	[Export] public LedgeGrabInputMode LedgeGrabInput = LedgeGrabInputMode.HoldUp;
	[Export] public float LedgeAutoClimbDelay = 0.15f;
	[Export] public float DropThroughDuration = 0.3f;
	[Export] public float DropThroughLedgeLockoutDuration = 0.5f;

	private Hitbox _hitbox;
	private Stats _stats;
	private PlayerAbilities _abilities;
	private HealFlask _healFlask;
	private Label _healChargesLabel;
	private Label _goldLabel;
	private Node2D _visual;
	private Node2D _head;
	private Node2D _weaponPivot;
	private AnimatedSprite2D _weaponTrail;
	private AnimatedSprite2D _crystalEffect;
	private Material _weaponTrailBaseMaterial;
	private float _weaponTrailBaseX;
	private float _weaponTrailBaseY;
	private Line2D _swordArcGlow;
	private Line2D _swordArcCore;
	private GpuParticles2D _swordArcSparks;
	private readonly List<Vector2> _swordArcPoints = new();
	private int _swordArcRunId;
	private float _swordArcBaseCoreWidth;
	private float _swordArcBaseGlowWidth;
	private RectangleShape2D _hitboxShape;
	private Vector2 _hitboxBaseSize;
	private Node2D _legLeft;
	private Node2D _legRight;
	private Node2D _armLeft;
	private Node2D _armRight;
	private float _walkPhase;
	private int _lastRunFrame = -1;
	private bool _wasAirborne;
	private float _peakFallSpeed;
	private bool _hitBlinking;
	private float _landingLagTimer;
	// Horizontal speed from input alone, eased by UpdateMoveSpeedX. Kept apart from Velocity so hit
	// recoil and body pushes don't feed back into it.
	private float _moveSpeedX;
	private float _lastVelocityX;
	private float _turnDustTimer;
	// This frame's walk input after every lock (attack, heal, landing lag...), and whether a full-speed
	// turn is still skidding the old way. Both pick the run_start / run_end / run_turn clips.
	private float _moveDirection;
	private bool _turnSkidding;
	// True from a jump's launch until it starts falling (or gets cut) — only real jumps can be cut,
	// not knockback/bounce/up-attack impulses.
	private bool _jumpRising;
	private CollisionShape2D _standCollision;
	private CollisionShape2D _crouchCollision;
	private Camera2D _camera;
	private Vector2 _lookOffset;
	private float _shakeTimer;
	private float _shakeDuration;
	private float _shakeStrength;
	private AnimatedSprite2D _sprite;
	private BossHealthBar _bossHealthBar;
	// Second bar under the boss's, for a boss fought with a companion (IJefeConCompanero: the
	// Capataz's dog). Built on first use from the same BarraVidaJefe scene, so Player.tscn is untouched.
	private BossHealthBar _companionHealthBar;
	private Node2D _trackedBoss;
	private Enemy _trackedBossEnemy;
	private bool _bossEncounterActive;
	private PointLight2D _debugFlashlight;
	private PointLight2D _torchLight;
	private PointLight2D _swordFireLight;
	private bool _torchEquipped;
	private bool _equipTorchKeyReleased = true;
	private const int ComboHitCount = 4;

	// Combo length is unlocked hit by hit (Maestro de Espadas: ComboFinisher = 3rd, ComboFourth =
	// 4th), and capped to the attackN clips the sheet actually has.
	private int EffectiveComboHitCount
	{
		get
		{
			int available = 1;
			while (available < ComboHitCount && _sprite.SpriteFrames.HasAnimation($"attack{available + 1}"))
				available++;
			// Two hits are always there; ComboFinisher adds the 3rd, ComboFourth the 4th on top of it.
			int unlocked = 2;
			if (_abilities.Has(PlayerAbilities.ComboFinisher))
			{
				unlocked = 3;
				if (_abilities.Has(PlayerAbilities.ComboFourth))
					unlocked = 4;
			}
			return Mathf.Max(1, Mathf.Min(available, unlocked));
		}
	}

	private bool _facingRight = true;
	private bool _attacking;
	private bool _healing;
	private int _healRunId;
	private int _comboStep;
	// Separate counter for the airborne combo (air_attack1..3) so a jump doesn't eat the ground
	// combo's progress; reset on touchdown.
	private int _airComboStep;
	private int _jumpGhostRunId;
	private float _jumpSquatTimer;
	private bool _isLadderAttacking;
	private float _comboResetTimer;
	// Tail of a normal swing (Attack / RunSingleAttack), after the hitbox closes: a roll or dash may
	// cut it short (CancelAttackRecovery). Windup and active frames stay committed.
	private bool _attackRecovering;
	private bool _inNormalSwing;
	// Bumped on every such swing and on a cancel, so a cut-short swing's tail doesn't end the next one.
	private int _attackRunId;
	private string _currentAttackAnimation = "attack1";
	private int _jumpCount;
	private bool _isDoubleJumping;
	private bool _infiniteJumpDebug;
	private bool _isDashing;
	private bool _canDash = true;
	private bool _crouching;
	private float _dashDirection;
	private bool _isRolling;
	private bool _canRoll = true;
	private float _rollDirection;
	private bool _isBackstabbing;
	private const string BackstabAnimation = "execute_direct";
	private const string DefaultBackstabSheetPath = "res://assets/external/Chars/MainCharacter(FullPack)/MainCharacter(FullPack-v3)/MainChar_ExecuteDirect.png";
	private const string RiposteAnimation = "execute_ground";
	private const string BackDashAnimation = "back_dash";
	private const string DefaultBackDashSheetPath = "res://assets/external/Chars/MainCharacter(FullPack)/MainCharacter(FullPack-v3)/MainChar_BackDash.png";
	private bool _isBackDashing;
	private bool _backDashMoving;
	private float _backDashDirection;
	private const string DefaultRiposteSheetPath = "res://assets/external/Chars/MainCharacter(FullPack)/MainCharacter(FullPack-v3)/MainChar_ExecuteGround.png";
	private int _dodgeIframeRunId;
	private bool _dodgeIframesActive;
	private bool _isRunThrusting;
	private bool _canRunThrust = true;
	private float _runThrustDirection;
	private bool _canUpAttack = true;
	private bool _isShooting;
	// Which flying sword clip the shooting state plays (start / loop / catch phases).
	private string _shootAnimation;
	private bool _swordOut;
	private bool _isCastingSpell;
	// Engine time (seconds) when spell 1 can be cast again — a timestamp, so it keeps counting down
	// through states whose physics branch returns early (ledge hang, pound...).
	private double _shadowCloneReadyAt;
	private double _tornadoReadyAt;
	private TornadoVariant _tornadoVariant;
	private bool _windShieldActive;
	private double _windShieldReadyAt;
	private double _hurricaneReadyAt;
	private Metroidvania.UI.TornadoVariantsHud _tornadoHud;
	private double _poisonSpitReadyAt;
	private double _fireballReadyAt;
	private double _summonReadyAt;
	private string _selectedSummon;
	// Non-null while the player is steering a summon (their own body stands still).
	private ShadowSummon _controlledSummon;
	private ShadowPuppet _controlledPuppet;
	private BerserkerVeil _berserkerVeil;
	private bool _stolenShadowActive;
	private int _carapaceHitsLeft;
	private float _carapaceTimer;
	private ShadowCarapace _carapace;
	private ShadowInk _carapaceInk;
	private readonly HashSet<Metroidvania.World.Enemy> _carapaceStrikers = new();
	// AttackPower taken off while the carapace is on — an offset, not a stored value, so stat changes
	// made meanwhile (levels, gear) survive the restore.
	private int _carapacePowerPenalty;
	private float _stealDrainAccumulator;
	private int _berserkerLastHit;
	private enum ShadowSpell { Basic, Decoy, Echo, Puppet, Rush, Sentinel, Berserker, Steal, Carapace }
	private static readonly string[] ShadowSpellNameKeys = { "UI_CLONE_BASIC", "UI_CLONE_DECOY", "UI_CLONE_ECHO", "UI_CLONE_PUPPET", "UI_CLONE_RUSH", "UI_CLONE_SENTINEL", "UI_CLONE_BERSERKER", "UI_CLONE_ROBO", "UI_CLONE_CORAZA" };
	// The clones the picker offers (C cycles through these, in this order); the rest stay in code
	// but are hidden from the player.
	private static readonly ShadowSpell[] OfferedShadowSpells = { ShadowSpell.Berserker, ShadowSpell.Carapace, ShadowSpell.Puppet };
	// The unlock each offered spell needs, besides the bracelet (PlayerAbilities.Spell).
	private static string ShadowSpellAbility(ShadowSpell spell) => spell switch
	{
		ShadowSpell.Carapace => PlayerAbilities.SombraCoraza,
		ShadowSpell.Berserker => PlayerAbilities.SombraBerserker,
		ShadowSpell.Puppet => PlayerAbilities.SombraMarioneta,
		_ => "",
	};

	// The offered spells this player has actually found.
	private ShadowSpell[] AvailableShadowSpells() =>
		System.Array.FindAll(OfferedShadowSpells, spell => _abilities.Has(ShadowSpellAbility(spell)));

	private bool HasAnyShadowSpell() => AvailableShadowSpells().Length > 0;
	private ShadowSpell _shadowSpell = OfferedShadowSpells[0];
	private Metroidvania.UI.TornadoVariantsHud _shadowSpellHud;
	// Clon eco's source: the player's recent frames, one per physics frame, long enough for the
	// longest echo delay.
	private readonly List<EchoFrame> _echoHistory = new();
	private Metroidvania.UI.ShadowSlotsHud _summonHud;
	private QuickSlotHud _quickSlotHud;
	private PointLight2D _aura;
	private GoldHud _goldHud;
	private EcosHud _ecosHud;
	// What the Ecos stat levels currently add to _stats (see ApplyStatLevels), so a re-apply only
	// adds the difference on top of equipment bonuses.
	private int _levelHealthBonus;
	private int _levelStaminaBonus;
	private int _levelAttackBonus;
	// Last spot the player stood on the floor: where a death drops its Ecos (a pit or a fall would
	// leave them out of reach).
	private Vector2? _lastFloorPosition;
	private bool _isCastingSpell2;
	private bool _isBlocking;
	private float _parryRecoveryTimer;
	private bool _parryLanded;
	private float _parryWindowTimer;
	private float _parryOpenedFor;
	private float _parryBufferTimer;
	private int _parryPose;
	private float _sinceParryOpened = float.MaxValue;
	private float _shadowEssence;
	private ShadowEssenceBar _essenceBar;
	public float ShadowEssence => _shadowEssence;
	private ulong _blockedHitFrame = ulong.MaxValue;
	private AnimatedSprite2D _parryFlash;
	private Sprite2D _parryBubble;
	private Tween _parryBubbleTween;
	private SpriteFrames _normalSpriteFrames;
	private Material _normalMaterial;
	private bool _isFireImbued;
	private bool _isTransforming;
	private bool _quickUseKeyReleased = true;
	// The attack element comes from a resin (UseConsumable → StartImbue) and lasts _imbueTimeLeft
	// seconds. Each one recolors the blade (palette material) and every neon effect
	// (ElementTint/ElementGhostColor); _isFireImbued stays true only for fire (torch/sword-fire
	// light/fire sprite trails).
	private float _imbueTimeLeft;
	private DamageElement _currentElement = DamageElement.Normal;
	public DamageElement CurrentElement => _currentElement;
	private ShaderMaterial _poisonMaterial;
	private ShaderMaterial _iceMaterial;
	private ShaderMaterial _lightningMaterial;
	private ParticleProcessMaterial _baseSparkProcess;
	private ParticleProcessMaterial _fireSparkProcess;
	private ParticleProcessMaterial _iceSparkProcess;
	private ParticleProcessMaterial _lightningSparkProcess;
	private float _baseSparkLifetime;
	private float _lightningBoltTimer;
	private bool _isCharging;
	private bool _isPounding;
	private bool _poundHitLanded;
	private float _knockbackTimer;
	private bool _hurtAirborne;

	// Knocked down: a big enough blow throws the player on their back (Air: flying or sliding), they
	// hit the floor (Down) and get up (GettingUp). Small hits keep the plain "hurt" flinch.
	private enum KnockdownPhase { None, Air, Down, GettingUp }
	private KnockdownPhase _knockdown;
	private float _knockdownDownTimer;
	[ExportGroup("Derribo")]
	[Export] public bool KnockdownEnabled = true;
	// Knockback force (or flat Shove speed while airborne) from which a hit knocks down.
	[Export] public float KnockdownMinForce = 480f;
	// Nothing can hurt or shove the player from the blow until this long after they're up.
	[Export] public bool KnockdownInvulnerable = true;
	[Export] public float KnockdownWakeInvulnerability = 0.25f;
	// Horizontal braking once the knockback itself is spent, in the air and sliding on the floor.
	[Export] public float KnockdownBrake = 2200f;
	// Least time on the floor before getting up, and when a roll can already cut it short.
	[Export] public float KnockdownFloorTime = 0.3f;
	[Export] public float KnockdownRollDelay = 0.12f;
	[Export] public float KnockdownLandShake = 3f;
	[ExportGroup("")]
	// Standing still at or below this fraction of health uses the wounded idle.
	[Export(PropertyHint.Range, "0,1")] public float WoundedHealthFraction = 0.25f;
	private float _hitRecoilTimer;
	private float _hitRecoilDirection;
	private int _hitStopDepth;
	private bool _inComboMultiHit;
	private bool _isUpAttacking;
	private float _snareTimer;
	private Vector2 _knockbackVelocity;
	private bool _isDead;
	private float _airborneTimer;
	private Ladder _ladder;
	private bool _isClimbing;
	private float _ladderGrabLockout;
	private Water _water;
	private bool _isSwimming;
	private Rope _ropeInZone;
	private Rope _rope;
	private bool _isSwinging;

	// RopeSwing.png keeps the raised fist on this exact pixel in all its frames.
	private static readonly Vector2 RopeFistPixel = new(100f, 31f);
	// Frames 0..8 take the legs from trailing behind to thrown forward; the rest are the way back.
	private const int RopeSwingLastFrame = 8;
	// How far up from the tip the fist holds: about arm's length, so the body stays where it was.
	[Export] public float RopeGripFromEnd = 40f;
	// How much of the rope's own tilt the body follows. 0 = always upright, 1 = in line with it.
	[Export(PropertyHint.Range, "0,1,0.05")] public float RopeBodyTilt = 0.7f;
	private bool _ropePosed;
	// The rope just jumped off of — refusing to re-grab specifically this one (rather than just
	// waiting out a timer) means it doesn't matter how slow the release velocity happens to be at
	// that point in the swing; you're only blocked from THIS rope, and only until you've actually
	// left its grab zone once, so aiming for a neighboring rope is never held up by it.
	private Rope _lastReleasedRope;
	private HangRope _hangRopeInZone;
	private bool _isHanging;
	// Dropped off with down: not re-grabbed until the player has left its zone once (same idea as
	// _lastReleasedRope), since falling clear of a tall grab zone can outlast any short lockout.
	private HangRope _droppedHangRope;
	// ZonaTrepable grip: zones currently overlapped, the one held, and the grip point in its local
	// space (re-projected every frame so the moving surface carries the player).
	private readonly List<ZonaTrepable> _climbZones = new();
	private ZonaTrepable _gripZone;
	private Vector2 _gripLocal;
	private Vector2 _gripSurfaceVelocity;
	private float _gripLockout;
	private float _gripStaminaDebt;
	public bool IsGripping => _gripZone != null;
	public ZonaTrepable GripZone => _gripZone;
	private bool _isWallClimbing;
	private float _wallJumpLockout;
	private ShapeCast2D _ledgeWallCheck;
	private bool _isLedgeHanging;
	private bool _isLedgeClimbing;
	private float _ledgeClimbTimer;
	private float _ledgeGrabLockout;
	private float _ledgeHangTimer;
	private Vector2 _ledgeClimbStartPosition;
	private Vector2 _ledgeClimbEndPosition;
	private float _ledgeSurfaceY;
	private float _standHalfHeight;
	private float _attackBufferTimer;
	private float _dashBufferTimer;
	private float _rollBufferTimer;
	private float _jumpBufferTimer;
	private float _coyoteTimer;

	public override void _Ready()
	{
		if (GameConfig.Instance is not null)
		{
			GameConfig.Instance.HudHiddenChanged += RefreshHudVisibility;
			RefreshHudVisibility();
		}
		_hitbox = GetNode<Hitbox>("AttackHitbox");
		_hitboxShape = GetNode<CollisionShape2D>("AttackHitbox/CollisionShape2D").Shape as RectangleShape2D;
		_hitboxBaseSize = _hitboxShape.Size;
		_stats = GetNode<Stats>("Stats");
		// The player's own stamina pool (Stats.MaxStamina's 100 default is shared with everything else);
		// Endurance levels are added on top of it in ApplyStatLevels.
		if (BaseMaxStamina != _stats.MaxStamina)
			_stats.ApplyBonus(0, BaseMaxStamina - _stats.MaxStamina, 0, 0);
		_abilities = GetNode<PlayerAbilities>("Abilities");
		_healFlask = GetNode<HealFlask>("HealFlask");
		_visual = GetNode<Node2D>("Visual");
		_head = GetNode<Node2D>("Visual/Head");
		_weaponPivot = GetNode<Node2D>("Visual/WeaponPivot");
		_weaponTrail = GetNode<AnimatedSprite2D>("Visual/WeaponTrail");
		_weaponTrailBaseMaterial = _weaponTrail.Material;
		_weaponTrail.AnimationFinished += () =>
		{
			_weaponTrail.Visible = false;
			_weaponTrail.Material = _weaponTrailBaseMaterial;
		};
		_swordArcGlow = GetNode<Line2D>("Visual/SwordArcGlow");
		_swordArcCore = GetNode<Line2D>("Visual/SwordArcCore");
		_swordArcSparks = GetNode<GpuParticles2D>("Visual/SwordArcSparks");
		BuildElementSparkProcesses();
		var swordArcWidthTaper = new Curve();
		swordArcWidthTaper.AddPoint(new Vector2(0f, 0.2f));
		swordArcWidthTaper.AddPoint(new Vector2(1f, 1f));
		_swordArcGlow.WidthCurve = swordArcWidthTaper;
		_swordArcCore.WidthCurve = swordArcWidthTaper;
		_swordArcBaseCoreWidth = _swordArcCore.Width;
		_swordArcBaseGlowWidth = _swordArcGlow.Width;
		_weaponTrailBaseX = _weaponTrail.Position.X;
		_weaponTrailBaseY = _weaponTrail.Position.Y;
		_crystalEffect = GetNode<AnimatedSprite2D>("Visual/CrystalEffect");
		// "fall" loops for the whole descent, so AnimationFinished fires once per loop — only
		// the one-shot "break" should actually hide the node when it finishes.
		_crystalEffect.AnimationFinished += () =>
		{
			if (_crystalEffect.Animation == "break")
				_crystalEffect.Visible = false;
		};
		_parryFlash = GetNode<AnimatedSprite2D>("Visual/ParryFlash");
		_parryFlash.AnimationFinished += () => _parryFlash.Visible = false;
		_parryBubble = GetNode<Sprite2D>("Visual/ParryBubble");
		_legLeft = GetNode<Node2D>("Visual/LegLeft");
		_legRight = GetNode<Node2D>("Visual/LegRight");
		_armLeft = GetNode<Node2D>("Visual/ArmLeft");
		_armRight = GetNode<Node2D>("Visual/ArmRight");
		_standCollision = GetNode<CollisionShape2D>("CollisionShape2D");
		_crouchCollision = GetNode<CollisionShape2D>("CrouchCollisionShape2D");
		_ledgeWallCheck = GetNode<ShapeCast2D>("LedgeWallCheck");
		_standHalfHeight = ((RectangleShape2D)_standCollision.Shape).Size.Y / 2f;
		AddChild(new Metroidvania.World.ContactShadow { Width = ((RectangleShape2D)_standCollision.Shape).Size.X * 1.3f, FeetOffset = _standHalfHeight });
		_camera = GetNode<Camera2D>("Camera2D");
		_sprite = GetNode<AnimatedSprite2D>("Visual/CharacterSprite");
		// Clips set their own pace after Play; this keeps the sprint's from leaking into one that doesn't
		// (death, a cutscene pose...).
		_sprite.AnimationChanged += () => _sprite.SpeedScale = 1f;
		_sprite.AnimationChanged += OnClipChangedSword;
		_sprite.FrameChanged += OnClipFrameSword;
		var bodyPoints = CharacterFlair.LoadPoints(BodyPointsPath);
		if (bodyPoints.Count > 0)
		{
			var flair = new CharacterFlair
			{
				Name = "CharacterFlair",
				CapeEnabled = CapeEnabled,
				EyeGlowEnabled = EyeGlowEnabled,
				AuraEnabled = ElementAuraEnabled,
				CapeColor = CapeColor,
				CapeShadeColor = CapeShadeColor,
				CapeOutlineColor = CapeOutlineColor,
			};
			flair.Setup(_sprite, _visual, this, bodyPoints, () => _currentElement, ElementGhostColor);
			AddChild(flair);
		}
		_debugFlashlight = GetNode<PointLight2D>("DebugFlashlight");
		if (!OS.HasFeature("debug"))
		{
			_debugFlashlight.QueueFree();
			_debugFlashlight = null;
		}
		_torchLight = GetNode<PointLight2D>("Visual/TorchLight");
		_swordFireLight = GetNode<PointLight2D>("Visual/SwordFireLight");
		_normalSpriteFrames = _sprite.SpriteFrames;
		BackstabSheet ??= GD.Load<Texture2D>(DefaultBackstabSheetPath);
		RiposteSheet ??= GD.Load<Texture2D>(DefaultRiposteSheetPath);
		BackDashSheet ??= GD.Load<Texture2D>(DefaultBackDashSheetPath);
		foreach (SpriteFrames frames in new[] { _normalSpriteFrames, FireSpriteFrames })
		{
			AddSheetAnimation(frames, BackstabAnimation, BackstabSheet, BackstabFps);
			AddSheetAnimation(frames, RiposteAnimation, RiposteSheet, BackstabFps);
			AddSheetAnimation(frames, BackDashAnimation, BackDashSheet, BackDashFps);
		}
		_normalMaterial = _sprite.Material;
		_poisonMaterial = BuildBladeVariant(PoisonBladeColors, 0.22f);
		_iceMaterial = BuildBladeVariant(IceBladeColors, 0.08f);
		_lightningMaterial = BuildBladeVariant(LightningBladeColors, 0.35f);
		_stats.Died += OnDied;
		WakeByFire();
		_stats.IncomingHitInterceptor = TryBlockIncomingHit;
		ApplyStatLevels();

		if (SaveManager.Instance.SessionCurrentHealth.HasValue)
			_stats.SetCurrentHealth(SaveManager.Instance.SessionCurrentHealth.Value);
		if (SaveManager.Instance.SessionHealCharges.HasValue)
			_healFlask.SetCurrentCharges(SaveManager.Instance.SessionHealCharges.Value);

		_stats.HealthChanged += (current, max) => SaveManager.Instance.SessionCurrentHealth = current;
		_healFlask.ChargesChanged += (current, max) => SaveManager.Instance.SessionHealCharges = current;

		// A resin still running from the previous map carries on with what's left of it.
		if (SaveManager.Instance.SessionElement is { } sessionElement && sessionElement != DamageElement.Normal
			&& SaveManager.Instance.SessionImbueTimeLeft > 0f)
		{
			_currentElement = sessionElement;
			_imbueTimeLeft = SaveManager.Instance.SessionImbueTimeLeft;
			// Restoring straight into the post-transform state, not replaying SetElement's
			// transform-in animation — that's only meant to play once, when the resin is used,
			// not every time a scene loads.
			ApplyElementLook(_currentElement);
			_isFireImbued = _currentElement == DamageElement.Fire;
		}
		if (SaveManager.Instance.SessionTorchEquipped.HasValue)
			_torchEquipped = SaveManager.Instance.SessionTorchEquipped.Value;
		_shadowEssence = InfiniteShadowEssence ? MaxShadowEssence
			: Mathf.Clamp(SaveManager.Instance.SessionShadowEssence ?? 0f, 0f, MaxShadowEssence);

		HudBar healthBar = GetNode<HudBar>("HUD/VBox/HealthBar");
		HudBar staminaBar = GetNode<HudBar>("HUD/VBox/StaminaBar");
		_bossHealthBar = GetNode<BossHealthBar>("HUD/BossHealthBar");
		_healChargesLabel = GetNode<Label>("HUD/VBox/HealChargesLabel");
		_goldLabel = GetNode<Label>("HUD/VBox/GoldLabel");
		_stats.HealthChanged += (current, max) => healthBar.SetRatio((float)current / max);
		_stats.StaminaChanged += (current, max) => staminaBar.SetRatio((float)current / max);

		// Jekyria-styled health/stamina (emblem orb + ornate rails) at the top of the HUD; the plain
		// bars stay in the scene, hidden, so nothing else that references them breaks.
		var statusBars = new JekyriaStatusBars { Name = "JekyriaStatusBars" };
		Node hudBox = GetNode("HUD/VBox");
		hudBox.AddChild(statusBars);
		hudBox.MoveChild(statusBars, 0);
		healthBar.Visible = false;
		staminaBar.Visible = false;
		_stats.HealthChanged += (current, max) =>
		{
			statusBars.SetMaxHealth(max);
			statusBars.SetHealthRatio((float)current / max);
		};
		statusBars.SetMaxHealth(_stats.MaxHealth);
		_stats.StaminaChanged += (current, max) => statusBars.SetStaminaRatio((float)current / max);
		statusBars.SetHealthRatio((float)_stats.CurrentHealth / _stats.MaxHealth);
		statusBars.SetStaminaRatio((float)_stats.CurrentStamina / _stats.MaxStamina);
		// Shown once a relic wakes the shadow (the silver bracelet, MinaN13), or forced for testing.
		_essenceBar = new ShadowEssenceBar { Name = "ShadowEssenceBar", Visible = ShowShadowEssenceBar || _abilities.Has(PlayerAbilities.Spell) };
		hudBox.AddChild(_essenceBar);
		hudBox.MoveChild(_essenceBar, 1);
		_essenceBar.SetRatio(_shadowEssence / MaxShadowEssence);
		healthBar.SetRatio((float)_stats.CurrentHealth / _stats.MaxHealth);
		staminaBar.SetRatio((float)_stats.CurrentStamina / _stats.MaxStamina);
		_stats.HitTaken += (isProjectile) => FlashHit(_visual, new Color(1f, 0.2f, 0.2f));
		// Every hit lands on the body (a flesh/leather thud, no voice); the voice only now and then,
		// cut to its first bite. A grunt on every hit of a combo turned into a chain of moans.
		_stats.HitTaken += (isProjectile) =>
		{
			// Poison ticks are silent: the green tint already says it, and a thud per tick was a
			// string of hits (user, 2026-12-10).
			if (_poisonTick)
				return;
			ulong now = Time.GetTicksMsec();
			if (now - _lastImpactMsec >= ImpactMinIntervalMsec)
			{
				_lastImpactMsec = now;
				Sfx.PlayIfExistsAt(this, HurtImpactCategory, HurtImpactKey);
			}
			if (now - _lastGruntMsec < (ulong)(HurtVoiceMinInterval * 1000f) || GD.Randf() > HurtVoiceChance)
				return;
			_lastGruntMsec = now;
			Sfx.PlayIfExistsAt(this, VoiceCategory, HurtVoiceKey, maxSeconds: HurtVoiceMaxSeconds);
		};
		// Getting hit while steering a summon snaps control back to the body.
		_stats.HitTaken += (isProjectile) => EndSummonControl();
		_stats.HitTaken += (isProjectile) => EndPuppetControl();
		// No self-flash on hits dealt anymore — the impact reads on the enemy (white flash, sparks).
		_hitbox.HitDealt += () =>
		{
			if (_isKicking)
				Sfx.PlayIfExistsAt(this, HurtImpactCategory, HurtImpactKey);
			else
				Sfx.Play(this, "Combat/Sword", "Sword Impact Hit");
		};
		_hitbox.KilledTarget += OnKillingBlow;
		_hitbox.HitTarget += DetonateShadowMarks;
		_hitbox.PoiseDamage = CurrentPoiseDamage;
		_hitbox.HitDealt += OnSwordHitLanded;
		_hitbox.PoiseBroken += OnPoiseBroken;
		// Poison/fire ticks don't arm the post-hit i-frames, so this skips them: only real hits stop time.
		_stats.HitTaken += isProjectile =>
		{
			if (!_stats.IsInvulnerable)
				return;
			CancelHeal();
			_hitBlinking = true;
			// Bumping an enemy's body is a light hit: a short freeze and only ContactInvulnerability
			// of i-frames, so a brush can't swallow the real attack that follows.
			if (Metroidvania.World.Enemy.DealingContactDamage)
			{
				_stats.SetInvulnerability(ContactInvulnerability);
				_ = HitStop(ContactHitStopDuration);
				ShakeCamera(ContactShake, 0.1f);
				return;
			}
			_ = HitStop(DamageTakenHitStopDuration);
			ShakeCamera(DamageTakenShake, DamageTakenShakeDuration);
		};
		_healFlask.ChargesChanged += (current, max) => UpdateHealChargesLabel(current, max);
		UpdateHealChargesLabel(_healFlask.CurrentCharges, _healFlask.MaxCharges);
		// Heal charges are shown by the quick slot (QuickSlotHud); the old "Curas: x/y" label stays in
		// the scene, hidden. Essence sits right under the status bars.
		hudBox.MoveChild(_essenceBar, 1);
		_healChargesLabel.Visible = false;
		// One named handler (not lambdas) so _ExitTree can unsubscribe it from the autoload.
		LocaleManager.Instance.LocaleChanged += OnLocaleChanged;

		SaveManager.Instance.GoldChanged += UpdateGoldLabel;
		UpdateGoldLabel(SaveManager.Instance.Gold);
		// Gold now lives in the top-right corner (bag icon + Jekyria digits); the old text label stays
		// in the scene, hidden.
		_goldHud = new GoldHud { Name = "GoldHud" };
		GetNode("HUD").AddChild(_goldHud);
		_goldHud.SetGold(SaveManager.Instance.Gold);
		_ecosHud = new EcosHud { Name = "EcosHud" };
		GetNode("HUD").AddChild(_ecosHud);
		_ecosHud.SetEcos(SaveManager.Instance.Ecos);
		SaveManager.Instance.EcosChanged += OnEcosChanged;
		_quickSlotHud = new QuickSlotHud { Name = "QuickSlotHud", Flask = _healFlask };
		GetNode("HUD").AddChild(_quickSlotHud);
		CreateAura();
		_goldLabel.Visible = false;

		// Bastón mini HUD: 5 slot squares in the bottom-left corner of the HUD layer.
		if (BastonSummonsEnabled)
		{
			_summonHud = new Metroidvania.UI.ShadowSlotsHud { Name = "ShadowSlotsHud" };
			GetNode("HUD").AddChild(_summonHud);
			SaveManager.Instance.ShadowUsesChanged += UpdateSummonLabel;
			UpdateSummonLabel();
		}

		// Shadow clone picker (Q casts, C cycles), just above the Bastón row — where the tornado picker
		// sits, which only shows while the (parked) tornado spell is unlocked.
		_shadowSpellHud = new Metroidvania.UI.TornadoVariantsHud { Name = "ShadowSpellHud" };
		GetNode("HUD").AddChild(_shadowSpellHud);
		RebuildShadowSpellHud();
		_abilities.AbilityUnlocked += _ => { RebuildShadowSpellHud(); SyncShadowEssenceBar(); };
		// The level's bootstrap grants its abilities after this _Ready (parents ready last).
		Callable.From(SyncShadowEssenceBar).CallDeferred();

		// Tornado variant picker, just above the Bastón row.
		if (SaveManager.Instance.SessionTornadoVariant is int savedVariant
			&& savedVariant >= 0 && savedVariant < TornadoVariantNameKeys.Length)
			_tornadoVariant = (TornadoVariant)savedVariant;
		_tornadoHud = new Metroidvania.UI.TornadoVariantsHud { Name = "TornadoVariantsHud" };
		GetNode("HUD").AddChild(_tornadoHud);
		_tornadoHud.Build(TornadoVariantNameKeys);
		_tornadoHud.Refresh((int)_tornadoVariant);
		_tornadoHud.Visible = _abilities.Has(PlayerAbilities.TornadoSpell);
	}

	private void OnLocaleChanged(string _)
	{
		if (!IsInstanceValid(this) || !IsInsideTree())
			return;
		UpdateHealChargesLabel(_healFlask.CurrentCharges, _healFlask.MaxCharges);
		UpdateGoldLabel(SaveManager.Instance.Gold);
		if (BastonSummonsEnabled)
			UpdateSummonLabel();
		if (IsInstanceValid(_shadowSpellHud))
			_shadowSpellHud.Refresh(OfferedShadowSpellIndex());
		if (IsInstanceValid(_tornadoHud))
			_tornadoHud.Refresh((int)_tornadoVariant);
	}

	private void CreateAura()
	{
		_aura = new PointLight2D
		{
			Name = "Aura",
			Texture = GD.Load<Texture2D>("res://resources/lighting/PointLightGradient.tres"),
			Color = AuraColor,
			Energy = AuraEnergy,
			TextureScale = AuraTextureScale,
			Position = new Vector2(0f, -20f),
			Visible = false,
		};
		AddChild(_aura);
		// Deferred: the map's CanvasModulate may come after the player in the tree.
		Callable.From(() =>
		{
			if (!IsInstanceValid(_aura))
				return;
			_aura.Visible = AuraEnabled && SceneDarkness.IsDark(this);
			string map = GetTree().CurrentScene?.SceneFilePath ?? "";
			if (!System.Array.Exists(SmallAuraMaps, map.StartsWith))
				return;
			_aura.Energy = SmallAuraEnergy;
			_aura.TextureScale = SmallAuraTextureScale;
			_aura.RangeZMin = AuraBackdropZ;
		}).CallDeferred();
	}

	public override void _Process(double delta)
	{
		UpdateHudFade((float)delta);
		TickBurnTint((float)delta);
		TickHitBlink();
		TickCarapace((float)delta);
	}

	// Alpha on _sprite.Modulate: FlashHit owns _visual.Modulate and burn/poison own SelfModulate,
	// and a hit already ends summon control (the other _sprite.Modulate user). Phase runs on real
	// time so the hit-stop freeze doesn't stall the blink.
	private void TickHitBlink()
	{
		if (!_hitBlinking)
			return;
		if (!_stats.IsInvulnerable || _isDead || _knockdown != KnockdownPhase.None)
		{
			_hitBlinking = false;
			_sprite.Modulate = _sprite.Modulate with { A = 1f };
			return;
		}
		bool dim = (int)(Time.GetTicksMsec() / 1000f / HitBlinkInterval) % 2 == 1;
		_sprite.Modulate = _sprite.Modulate with { A = dim ? HitBlinkAlpha : 1f };
	}

	// Fades the bottom HUD rows while the player's body is on screen behind them.
	private void UpdateHudFade(float delta)
	{
		Vector2 feet = GetGlobalTransformWithCanvas().Origin;
		var body = new Rect2(feet + new Vector2(-30f, -110f), new Vector2(60f, 120f));
		foreach (Control hud in new Control[] { _summonHud, _shadowSpellHud, _quickSlotHud })
		{
			if (!IsInstanceValid(hud) || !hud.Visible)
				continue;
			float target = hud.GetGlobalRect().Grow(12f).Intersects(body) ? HudBehindAlpha : 1f;
			hud.Modulate = hud.Modulate with { A = Mathf.MoveToward(hud.Modulate.A, target, HudFadeSpeed * delta) };
		}
	}

	public override void _ExitTree()
	{
		// SaveManager and LocaleManager are autoloads that outlive this player: a handler left behind
		// keeps calling into this freed player's HUD (ObjectDisposedException on its gold Label as soon
		// as gold changes in the next scene).
		if (SaveManager.Instance is not null)
		{
			SaveManager.Instance.ShadowUsesChanged -= UpdateSummonLabel;
			SaveManager.Instance.EcosChanged -= OnEcosChanged;
			SaveManager.Instance.GoldChanged -= UpdateGoldLabel;
		}
		if (LocaleManager.Instance is not null)
			LocaleManager.Instance.LocaleChanged -= OnLocaleChanged;
		if (GameConfig.Instance is not null)
			GameConfig.Instance.HudHiddenChanged -= RefreshHudVisibility;
	}

	// ── Bastón summons ──

	// Taking an enemy's shadow essence: +1 use. False when all slots are full with other types.
	public bool CollectShadowEssence(string enemyKey)
	{
		if (!SaveManager.Instance.AddShadowUse(enemyKey))
			return false;
		_selectedSummon ??= enemyKey;
		UpdateSummonLabel();
		return true;
	}

	// All slots full: ask which slot to discard to make room for enemyKey (or keep them all).
	public void OfferShadowSlotSwap(string enemyKey, System.Action<bool> onDone)
	{
		string title = string.Format(TranslationServer.Translate("UI_SHADOW_SWAP_TITLE"), Metroidvania.UI.ShadowNames.DisplayName(enemyKey));
		Metroidvania.UI.ShadowSlotPrompt.Open(this, title, TranslationServer.Translate("UI_SHADOW_SWAP_DECLINE"), discarded =>
		{
			bool accepted = discarded is not null && SaveManager.Instance.AddShadowUse(enemyKey);
			if (accepted)
				_selectedSummon = enemyKey;
			EnsureValidSummonSelection();
			onDone?.Invoke(accepted);
		});
	}

	private void CycleSummon()
	{
		var keys = new System.Collections.Generic.List<string>(SaveManager.Instance.GetShadowSlotKeys());
		if (keys.Count == 0)
			return;
		int index = _selectedSummon is null ? -1 : keys.IndexOf(_selectedSummon);
		_selectedSummon = keys[(index + 1) % keys.Count];
		UpdateSummonLabel();
	}

	private void DiscardSummonSlot()
	{
		if (SaveManager.Instance.GetAllShadowUses().Count == 0)
			return;
		Metroidvania.UI.ShadowSlotPrompt.Open(this, TranslationServer.Translate("UI_SHADOW_DISCARD_TITLE"),
			TranslationServer.Translate("UI_SHADOW_CANCEL"), _ => EnsureValidSummonSelection());
	}

	private void EnsureValidSummonSelection()
	{
		if (_selectedSummon is null || !SaveManager.Instance.HasShadowSlot(_selectedSummon))
		{
			_selectedSummon = null;
			foreach (string key in SaveManager.Instance.GetShadowSlotKeys())
			{
				_selectedSummon = key;
				break;
			}
		}
		UpdateSummonLabel();
	}

	private void CastShadowSummon()
	{
		EnsureValidSummonSelection();
		double now = Time.GetTicksMsec() / 1000.0;
		if (_selectedSummon is null || now < _summonReadyAt || SaveManager.Instance.GetShadowUses(_selectedSummon) <= 0
			|| GetTree().CurrentScene is not Node scene || !TrySpendShadowEssence(ShadowSummonEssenceCost))
			return;
		SaveManager.Instance.SpendShadowUse(_selectedSummon);
		_summonReadyAt = now + ShadowSummonCooldown;
		PulseShadowVeil();

		var summon = new ShadowSummon();
		summon.Setup(_selectedSummon, Mathf.Max(1, Mathf.RoundToInt(_stats.AttackPower * ShadowSummonDamageMultiplier)),
			_facingRight, ShadowSummonReach, ShadowSummonHits, ShadowSummonDuration, ShadowSummonMoveSpeed, Gravity,
			ShadowSummonColor, ShadowSummonIntensity);
		scene.AddChild(summon);
		ShadowInk.Attach(summon);
		summon.PlaceOnFloor(GlobalPosition + new Vector2(_facingRight ? 30f : -30f, 0f));
		_controlledSummon = summon;
		summon.Finished += EndSummonControl;
		// Same kneel-and-concentrate pose as steering the flying sword.
		_sprite.Play(_sprite.SpriteFrames.HasAnimation("flying_sword_loop") ? "flying_sword_loop" : TorchAnim("idle"));
	}

	// Freezes the body in place and keeps the camera on the shadow; the summon reads the input itself.
	private void UpdateRemoteControl(Node2D target, float delta)
	{
		Velocity = new Vector2(0f, IsOnFloor() ? 0f : Velocity.Y + Gravity * delta);
		MoveAndSlide();
		_camera.GlobalPosition = target.GlobalPosition;
		// Soft red pulse on the body: it's exposed while the shadow is out. _sprite.Modulate is free —
		// FlashHit drives _visual.Modulate and poison drives _sprite.SelfModulate.
		float pulse = 0.5f + 0.5f * Mathf.Sin(Time.GetTicksMsec() / 1000f * SummonVulnerablePulseSpeed);
		_sprite.Modulate = Colors.White.Lerp(SummonVulnerableTint, pulse);
	}

	private void EndPuppetControl()
	{
		if (_controlledPuppet is null)
			return;
		ShadowPuppet puppet = _controlledPuppet;
		_controlledPuppet = null;
		ReleaseEnemyTargeting(puppet);
		_camera.Position = Vector2.Zero;
		_sprite.Modulate = Colors.White;
		if (IsInstanceValid(puppet))
			puppet.Finish();
	}

	private void EndSummonControl()
	{
		if (_controlledSummon is null)
			return;
		ShadowSummon summon = _controlledSummon;
		_controlledSummon = null;
		ReleaseEnemyTargeting(summon);
		_camera.Position = Vector2.Zero;
		_sprite.Modulate = Colors.White;
		if (IsInstanceValid(summon))
			summon.Finish();
	}

	private void UpdateSummonLabel()
	{
		if (_summonHud is null)
			return;
		EnsureSelectionSilently();
		_summonHud.Refresh(_selectedSummon);
	}

	private void EnsureSelectionSilently()
	{
		if (_selectedSummon is not null && SaveManager.Instance.HasShadowSlot(_selectedSummon))
			return;
		_selectedSummon = null;
		foreach (string key in SaveManager.Instance.GetShadowSlotKeys())
		{
			_selectedSummon = key;
			break;
		}
	}

	private void UpdateGoldLabel(int gold)
	{
		_goldLabel.Text = string.Format(TranslationServer.Translate("UI_HUD_GOLD"), gold);
		_goldHud?.SetGold(gold);
	}

	private void UpdateHealChargesLabel(int current, int max)
	{
		_healChargesLabel.Text = string.Format(TranslationServer.Translate("UI_HUD_HEAL_CHARGES"), current, max);
	}

	private void FlashHit(Node2D visual, Color flashColor)
	{
		var tween = CreateTween();
		visual.Modulate = flashColor * 2f;
		tween.TweenProperty(visual, "modulate", Colors.White, 0.25f);
	}

	public void ApplyKnockback(Vector2 direction, float force)
	{
		// A blocked or parried hit holds the player's ground: attackers call this right after
		// TakeDamage, in the same physics frame the block intercepted it.
		if (_blockedHitFrame == Engine.GetPhysicsFrames())
			return;
		ApplyKnockbackThroughBlock(direction, force);
	}

	// For moves designed to shove the player even through a guard (e.g. Bandido7's charged cleave).
	public void ApplyKnockbackThroughBlock(Vector2 direction, float force)
	{
		// Inside the wind shield nothing reaches the player — not even the shove.
		if (_windShieldActive || (_knockdown != KnockdownPhase.None && KnockdownInvulnerable))
			return;
		_hurtAirborne = !IsOnFloor();
		_knockbackVelocity = new Vector2(direction.X * force, -KnockbackUpwardVelocity);
		_knockbackTimer = KnockbackDuration;
		if (force >= KnockdownMinForce)
			StartKnockdown(_knockbackVelocity.X);
		ReleaseGrip(Vector2.Zero);

		if (_isLedgeHanging || _isLedgeClimbing)
		{
			_isLedgeHanging = false;
			_isLedgeClimbing = false;
			_ledgeGrabLockout = LedgeGrabLockoutDuration;
			_visual.Position = Vector2.Zero;
		}
	}

	// Called by hazards (e.g. PoisonPool) via HasMethod/Call duck-typing, same convention as
	// ApplyKnockback above. Re-touching the source while already poisoned restarts the clock
	// instead of stacking a second parallel tick loop — the sequence guard makes the old loop's
	// next iteration see a stale _poisonSequence and quietly stop.
	private int _poisonSequence;

	// Tint on the character while poisoned, so being poisoned reads at a glance.
	[Export] public Color PoisonTint = new(0.7f, 1.25f, 0.6f, 1f);

	// Burn (dragon breath and other fire streams): the source deals its own ticks and calls this on
	// each one; the sprite flickers BurnTint while it keeps coming, fading out `linger` seconds after
	// the last tick. Shares _sprite.SelfModulate with poison, so it hands back to the poison tint.
	[Export] public Color BurnTint = new(1.6f, 0.45f, 0.3f, 1f);
	[Export] public float BurnFlickerSpeed = 22f;
	private float _burnTimer;
	private float _burnLinger = 0.6f;
	private ulong _lastGruntMsec;
	private ulong _lastImpactMsec;
	// Burn/poison ticks would otherwise thud on every tick.
	private const ulong ImpactMinIntervalMsec = 150;
	[ExportGroup("Golpe recibido")]
	[Export] public string HurtImpactCategory = "Combat/GolpeRecibido";
	[Export] public string HurtImpactKey = "Golpe Recibido";
	[Export(PropertyHint.Range, "0,1")] public float HurtVoiceChance = 0.33f;
	[Export] public float HurtVoiceMinInterval = 1.6f;
	[Export] public float HurtVoiceMaxSeconds = 0.35f;
	[ExportGroup("")]

	// Whose voice the body makes (folder under Sonidos/). A scene can swap it — ModoJoven gives the
	// young Delfrad his own. Keys missing from the folder are simply silent, so a voice set doesn't
	// need every bark.
	// Delfrad's barks everywhere (the user's pick, 2026-11-05): the young Delfrad's set, which has
	// attacks, finishers, rolls, jumps and hurt grunts. The old "Voice/Player" pack stays on disk.
	[Export] public string VoiceCategory = "Voice/DelfradJoven";
	[Export] public string HurtVoiceKey = "Golpeado";
	[Export(PropertyHint.Range, "0,1")] public float AttackVoiceChance = 0.5f;
	// 0 for now: the roll barks exist (young Delfrad) but are muted until they're judged in play.
	[Export(PropertyHint.Range, "0,1")] public float RollVoiceChance = 0f;
	[Export(PropertyHint.Range, "0,1")] public float ParryVoiceChance = 0.6f;
	// Loudness of the parry clang (1 = the clip as recorded).
	[Export] public float ParryVolume = 1.1f;

	public void VoiceBark(string key, float chance = 1f)
	{
		if (chance >= 1f || GD.Randf() < chance)
			Sfx.PlayIfExistsAt(this, VoiceCategory, key);
	}

	// Self-talk when the player tries a traversal they don't have yet, so a locked mechanic reads as
	// "not yet" instead of a bug (e.g. jumping at a rope two hundred times without the gloves). Each
	// array holds translation keys, spoken in rotation (voice from Voces/<locale>/<KEY>.mp3 + a
	// floating subtitle). ThoughtCooldown keeps it from nagging on every touch.
	[Export] public string[] MissingRopeSwingThoughts = { "PENSAR_SOGA_SIN_GUANTES_1", "PENSAR_SOGA_SIN_GUANTES_2" };
	// Reaching for a vine (a Ladder with RequiredAbility) without that ability. Only the first rope
	// line: the second one names the rope.
	[Export] public string[] MissingVineThoughts = { "PENSAR_SOGA_SIN_GUANTES_1" };
	[Export] public float ThoughtCooldown = 8f;
	[Export] public float ThoughtHeight = 95f;
	private float _thoughtCooldownTimer;
	private int _thoughtIndex;

	// ignoreCooldown: a scripted line (a boss fight's reaction) that must not be swallowed by an
	// earlier thought's cooldown; it still never talks over a voice already playing.
	public void SayThought(string[] keys, bool ignoreCooldown = false)
	{
		if (keys == null || keys.Length == 0 || (_thoughtCooldownTimer > 0f && !ignoreCooldown) || Sfx.IsVoicePlaying)
			return;
		string key = keys[_thoughtIndex++ % keys.Length];
		AudioStream stream = Sfx.LoadVoice(key);
		float length = stream is null ? 2.5f : (float)stream.GetLength();
		Sfx.PlayVoice(this, key, this);
		FloatingSubtitle.Show(this, key, length, ThoughtHeight);
		_thoughtCooldownTimer = ThoughtCooldown + length;
	}
	private bool _poisonTinted;
	// True only while a poison tick is being applied, so the hurt sounds can skip it.
	private bool _poisonTick;

	// Mini-cinematic lock (e.g. a boss waking up and roaring): no input, idle pose, gravity still
	// applies and the camera keeps updating (shake, boss zoom). CutscenePush slides the player
	// horizontally while held, decaying to a stop — a roar's shove without the knockback hop.
	[Export] public float CutscenePushDeceleration = 900f;
	private bool _cutsceneHold;
	private float _cutscenePushX;
	private float _cutsceneWalkX;

	public void HoldForCutscene(bool hold)
	{
		SetHudHiddenForCutscene(hold);
		_cutsceneHold = hold;
		if (hold)
		{
			EndKnockdown();
			EndRest();
		}
		_cutscenePushX = 0f;
		_cutsceneWalkX = 0f;
		if (!hold)
		{
			_cutsceneFocus = null;
			_cutsceneZoom = 1f;
		}
		if (hold)
		{
			Velocity = new Vector2(0f, Velocity.Y);
			_sprite.Play(TorchAnim("idle"));
		}
		SetLetterbox(hold);
	}

	// No HUD during cutscenes (it breaks the film framing). Remembers whether it was showing, so a
	// map that hides it anyway (LevelBootstrap.HideHud) keeps it hidden afterwards.
	private bool _hudHiddenByCutscene;

	private void SetHudHiddenForCutscene(bool hide)
	{
		if (GetNodeOrNull<CanvasLayer>("HUD") is not { } hud)
			return;
		if (hide && !_cutsceneHold)
		{
			_hudHiddenByCutscene = hud.Visible;
			hud.Visible = false;
		}
		else if (!hide && _cutsceneHold)
		{
			if (_hudHiddenByCutscene && GameConfig.Instance?.HudHidden != true)
				hud.Visible = true;
			_hudHiddenByCutscene = false;
		}
	}

	// Set by LevelBootstrap from the map's HideHud. Combined with the "HUD: No" display option.
	public bool MapHidesHud;

	public void RefreshHudVisibility()
	{
		if (_cutsceneHold || GetNodeOrNull<CanvasLayer>("HUD") is not { } hud)
			return;
		hud.Visible = !MapHidesHud && GameConfig.Instance?.HudHidden != true;
	}

	// Cinema bars: black strips sliding in from the top and bottom while a cutscene holds the player.
	// Own CanvasLayer above everything, so they show even on maps that hide the HUD.
	[Export] public float LetterboxHeight = 0.12f;
	[Export] public float LetterboxSlideTime = 0.45f;
	private CanvasLayer _letterbox;
	private ColorRect _letterboxTop;
	private ColorRect _letterboxBottom;
	private Tween _letterboxTween;

	private void SetLetterbox(bool show)
	{
		if (_letterbox is null)
		{
			if (!show)
				return;
			_letterbox = new CanvasLayer { Name = "FranjasCine", Layer = 90 };
			_letterboxTop = new ColorRect { Color = Colors.Black, MouseFilter = Control.MouseFilterEnum.Ignore };
			_letterboxBottom = new ColorRect { Color = Colors.Black, MouseFilter = Control.MouseFilterEnum.Ignore };
			foreach (ColorRect bar in new[] { _letterboxTop, _letterboxBottom })
			{
				bar.AnchorLeft = 0f;
				bar.AnchorRight = 1f;
				bar.OffsetLeft = bar.OffsetRight = bar.OffsetTop = bar.OffsetBottom = 0f;
				_letterbox.AddChild(bar);
			}
			_letterboxTop.AnchorTop = 0f;
			_letterboxTop.AnchorBottom = 0f;
			_letterboxBottom.AnchorTop = 1f;
			_letterboxBottom.AnchorBottom = 1f;
			AddChild(_letterbox);
		}
		_letterboxTween?.Kill();
		_letterboxTween = CreateTween().SetParallel().SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
		_letterboxTween.TweenProperty(_letterboxTop, "anchor_bottom", show ? LetterboxHeight : 0f, LetterboxSlideTime);
		_letterboxTween.TweenProperty(_letterboxBottom, "anchor_top", show ? 1f - LetterboxHeight : 1f, LetterboxSlideTime);
	}

	// Leaving the map along a path drawn in depth (LevelTransition.Camino): input is over and the
	// drawing alone walks to `destination`, shrinking and darkening into the background or growing
	// toward the camera. Nothing to undo: the scene change that follows replaces this player.
	public void WalkIntoDepth(Vector2 destination, bool away, float seconds)
	{
		if (_cutsceneHold || _isDead)
			return;
		EndKnockdown();
		EndRest();
		_cutsceneHold = true;
		Velocity = new Vector2(0f, Velocity.Y);
		_stats.ExternalInvulnerable = true;
		CutsceneWalk(0f);
		_sprite.Play(TorchAnim("run"));
		_visual.ZIndex = away ? _visual.ZIndex : 5;
		if (GetNodeOrNull<CharacterFlair>("CharacterFlair") is { } flair)
			flair.InDepth = true;
		float size = away ? 0.5f : 1.3f;
		Tween walk = CreateTween().SetParallel().SetProcessMode(Tween.TweenProcessMode.Physics);
		walk.TweenProperty(_visual, "global_position", destination, seconds);
		walk.TweenProperty(_visual, "scale", new Vector2(_facingRight ? size : -size, size), seconds);
		walk.TweenProperty(_visual, "modulate", new Color(0.25f, 0.28f, 0.35f), seconds);
	}

	public void CutscenePush(float velocityX) => _cutscenePushX = velocityX;

	// A cinematic walking the held player (StepMove with an empty Actor): a steady horizontal
	// speed with the run animation, facing that way; 0 stops and goes back to idle.
	public void CutsceneWalk(float velocityX)
	{
		if (!_cutsceneHold)
			return;
		_cutsceneWalkX = velocityX;
		CutsceneFace(velocityX);
		_sprite.Play(TorchAnim(Mathf.IsZeroApprox(velocityX) ? "idle" : "run"));
	}

	// Turns the held player toward a direction (sign of `direction`; 0 = leave as is).
	public void CutsceneFace(float direction)
	{
		if (Mathf.Abs(direction) < 0.01f)
			return;
		_facingRight = direction > 0f;
		_visual.Scale = new Vector2(_facingRight ? 1 : -1, 1f);
	}

	// A horizontal shove with no hop (e.g. a boss roar's blast of air): rides the knockback slot.
	public void Shove(float velocityX, float duration)
	{
		if (_windShieldActive || (_knockdown > KnockdownPhase.Air && KnockdownInvulnerable))
			return;
		_hurtAirborne = !IsOnFloor();
		_knockbackVelocity = new Vector2(velocityX, 0f);
		_knockbackTimer = duration;
		if (_hurtAirborne && Mathf.Abs(velocityX) >= KnockdownMinForce)
			StartKnockdown(velocityX);
	}

	private void StartKnockdown(float velocityX)
	{
		if (!KnockdownEnabled || _isDead || _cutsceneHold || _water != null || !_sprite.SpriteFrames.HasAnimation("knockdown_start")
			|| !_sprite.SpriteFrames.HasAnimation("knockdown_loop") || !_sprite.SpriteFrames.HasAnimation("knockdown_land")
			|| !_sprite.SpriteFrames.HasAnimation("knockdown_getup"))
			return;
		bool alreadyFlying = _knockdown == KnockdownPhase.Air;
		_knockdown = KnockdownPhase.Air;
		EndPound();
		_jumpSquatTimer = 0f;
		// The clips fall backwards, so the body faces against the throw.
		if (Mathf.Abs(velocityX) > 1f)
			_facingRight = velocityX < 0f;
		_visual.Scale = new Vector2(_facingRight ? 1 : -1, 1f);
		if (KnockdownInvulnerable)
			_stats.ExternalInvulnerable = true;
		if (!alreadyFlying)
		{
			_sprite.Stop();
			_sprite.Play("knockdown_start");
		}
	}

	private void EndKnockdown()
	{
		if (_knockdown == KnockdownPhase.None)
			return;
		_knockdown = KnockdownPhase.None;
		if (!KnockdownInvulnerable)
			return;
		_stats.ExternalInvulnerable = _windShieldActive || _dodgeIframesActive;
		_stats.SetInvulnerability(KnockdownWakeInvulnerability);
	}

	// Runs the knockdown once the knockback's own flight is over. True while it owns the player.
	private bool UpdateKnockdown(double delta)
	{
		if (_knockdown == KnockdownPhase.None)
			return false;
		if (_water != null)
		{
			EndKnockdown();
			return false;
		}
		// A dodge's trailing window could have switched it off.
		if (KnockdownInvulnerable)
			_stats.ExternalInvulnerable = true;

		float dt = (float)delta;
		if (_knockdown == KnockdownPhase.Air && IsOnFloor())
		{
			_knockdown = KnockdownPhase.Down;
			_knockdownDownTimer = 0f;
			ShakeCamera(KnockdownLandShake, 0.15f);
			Sfx.Play(this, "Footsteps/Dirt", "Dirt Land");
		}
		else if (_knockdown != KnockdownPhase.Air)
		{
			_knockdownDownTimer += dt;
			// Rolling out of it: the buffered press is picked up by the normal roll this same frame.
			if (_knockdownDownTimer >= KnockdownRollDelay && _rollBufferTimer > 0f && _canRoll && IsOnFloor()
				&& _abilities.Has(PlayerAbilities.Roll) && _stats.CurrentStamina >= RollStaminaCost)
			{
				EndKnockdown();
				return false;
			}
			if (_knockdown == KnockdownPhase.Down && _knockdownDownTimer >= KnockdownFloorTime
				&& Mathf.Abs(Velocity.X) < 1f && _sprite.Animation == "knockdown_land" && !_sprite.IsPlaying())
			{
				_knockdown = KnockdownPhase.GettingUp;
				_sprite.Play("knockdown_getup");
			}
			else if (_knockdown == KnockdownPhase.GettingUp && !_sprite.IsPlaying())
			{
				// Presses made on the floor don't fire on standing up.
				_jumpBufferTimer = _attackBufferTimer = _dashBufferTimer = _rollBufferTimer = 0f;
				EndKnockdown();
				return false;
			}
		}

		Velocity = new Vector2(Mathf.MoveToward(Velocity.X, 0f, KnockdownBrake * dt),
			IsOnFloor() ? 0f : Mathf.Min(Velocity.Y + Gravity * dt, MaxFallSpeed));
		MoveAndSlide();
		UpdateCameraLook(delta);
		UpdateAnimation(delta, false);
		return true;
	}

	// Resting at a hoguera (SavePoint): walk to the seat, sit facing the fire, cook or drink something,
	// then the caller fades out and reloads the level, where the player wakes up lying by the fire
	// (WakeByFireToward) and gets up. Any action button cuts straight to the fade, and any
	// input while getting up gives control back.
	private enum RestPhase { None, Walk, Sit, Reach, Fire, Fading, Asleep, Rising }
	private RestPhase _rest;
	private float _restTimer;
	private float _restSeatX;
	private float _restFireX;
	private string _restClip;
	private System.Action _onRested;
	// What the player does at the fire, one after the other from one rest to the next.
	private static readonly string[] RestClips = { "rest_pan", "rest_drink", "rest_meat" };
	private static int _restClipIndex;
	// Side the fire is on (-1/1) for the player of the level about to load; 0 = a normal arrival.
	public static int WakeByFireToward;
	[ExportGroup("Hoguera")]
	[Export] public float RestWalkSpeed = 120f;
	// How long the food stays over the fire before the screen fades.
	[Export] public float RestFireTime = 1.4f;
	[Export] public float RestSleepTime = 0.35f;
	[Export] public float RestWakeInvulnerability = 0.5f;
	[ExportGroup("")]

	public bool CanRest => _rest == RestPhase.None && IsOnFloor() && !_isDead && !_cutsceneHold && !_attacking && !_healing
		&& !_isDashing && !_isRolling && !_isBlocking && !_isTransforming && !_isBackstabbing && !_isShooting && !_isCastingSpell2
		&& !_crouching && !_isClimbing && _knockbackTimer <= 0f && _knockdown == KnockdownPhase.None
		&& _controlledSummon is null && _controlledPuppet is null && _sprite.SpriteFrames.HasAnimation("rest_sit");

	public void StartRest(float seatX, float fireX, System.Action onRested)
	{
		_restSeatX = seatX;
		_restFireX = fireX;
		_onRested = onRested;
		_restClip = RestClips[_restClipIndex++ % RestClips.Length];
		_jumpSquatTimer = 0f;
		_moveSpeedX = 0f;
		SetRestPhase(RestPhase.Walk);
	}

	// Called from _Ready when the level was reloaded by a rest: the fade-in already shows the player
	// asleep (the tree is still paused then).
	private void WakeByFire()
	{
		if (WakeByFireToward == 0)
			return;
		CutsceneFace(WakeByFireToward);
		WakeByFireToward = 0;
		if (_sprite.SpriteFrames.HasAnimation("rest_sleep"))
			SetRestPhase(RestPhase.Asleep);
	}

	private void SetRestPhase(RestPhase phase)
	{
		_rest = phase;
		_restTimer = 0f;
		// RestScreen pauses the tree while it fades: the food keeps cooking behind it.
		_sprite.ProcessMode = ProcessModeEnum.Always;
		string clip = phase switch
		{
			RestPhase.Walk => "run",
			RestPhase.Sit => "rest_sit",
			RestPhase.Reach => "rest_reach",
			RestPhase.Fire => _restClip,
			RestPhase.Asleep => "rest_sleep",
			RestPhase.Rising => "rest_rise",
			_ => null,
		};
		if (clip is not null)
			_sprite.Play(clip);
	}

	private void EndRest()
	{
		if (_rest == RestPhase.None)
			return;
		_rest = RestPhase.None;
		_onRested = null;
		_sprite.ProcessMode = ProcessModeEnum.Inherit;
		_stats.ExternalInvulnerable = _windShieldActive || _dodgeIframesActive;
		_stats.SetInvulnerability(RestWakeInvulnerability);
	}

	private static bool RestSkipPressed() => Input.IsActionJustPressed("attack") || Input.IsActionJustPressed("jump")
		|| Input.IsActionJustPressed("roll") || Input.IsActionJustPressed("interact");

	private void UpdateRest(float dt)
	{
		_stats.ExternalInvulnerable = true;
		_restTimer += dt;
		float velocityX = 0f;
		bool skip = _restTimer > 0.1f && RestSkipPressed();
		switch (_rest)
		{
			case RestPhase.Walk:
				float left = _restSeatX - GlobalPosition.X;
				// Never stuck on the way: sits wherever it got to.
				if (Mathf.Abs(left) <= 2f || _restTimer > 1.2f || (_restTimer > 0.1f && IsOnWall()))
				{
					CutsceneFace(_restFireX - GlobalPosition.X);
					SetRestPhase(RestPhase.Sit);
					break;
				}
				CutsceneFace(left);
				velocityX = Mathf.Sign(left) * Mathf.Min(RestWalkSpeed, Mathf.Abs(left) / dt);
				_sprite.SpeedScale = RestWalkSpeed / Speed;
				break;
			case RestPhase.Sit when skip:
			case RestPhase.Reach when skip:
			case RestPhase.Fire when skip:
				FinishRest();
				break;
			case RestPhase.Sit when !_sprite.IsPlaying():
				SetRestPhase(_restClip == "rest_drink" ? RestPhase.Fire : RestPhase.Reach);
				break;
			case RestPhase.Reach when !_sprite.IsPlaying():
				SetRestPhase(RestPhase.Fire);
				break;
			case RestPhase.Fire when _restClip == "rest_drink" ? !_sprite.IsPlaying() : _restTimer >= RestFireTime:
				FinishRest();
				break;
			// The fade reloads the level; this only runs if it never did.
			case RestPhase.Fading when _restTimer > 0.5f:
				EndRest();
				return;
			case RestPhase.Asleep when _restTimer >= RestSleepTime:
				SetRestPhase(RestPhase.Rising);
				break;
			case RestPhase.Rising when !_sprite.IsPlaying() || skip || Mathf.Abs(Input.GetAxis("move_left", "move_right")) > 0.3f:
				EndRest();
				return;
		}
		Velocity = new Vector2(velocityX, IsOnFloor() ? 0f : Mathf.Min(Velocity.Y + Gravity * dt, MaxFallSpeed));
		MoveAndSlide();
		UpdateCameraLook(dt);
	}

	private void FinishRest()
	{
		System.Action rested = _onRested;
		_onRested = null;
		SetRestPhase(RestPhase.Fading);
		rested?.Invoke();
	}

	private void PlayKnockdownClip(bool onFloor)
	{
		string current = _sprite.Animation;
		if (_knockdown == KnockdownPhase.GettingUp)
			return;
		if (_knockdown == KnockdownPhase.Down || (onFloor && _knockbackVelocity.Y >= 0f))
		{
			// Also a long throw that is already scraping along the floor.
			if (current != "knockdown_land")
				_sprite.Play("knockdown_land");
		}
		else if (current != "knockdown_loop" && (current != "knockdown_start" || !_sprite.IsPlaying()))
		{
			_sprite.Play("knockdown_loop");
		}
	}

	// While held, the camera pans `weight` of the way toward this world point (null = off; default
	// CutsceneFocusWeight, 1 = centred on it) and zooms by `zoom` × the map's zoom.
	[Export] public float CutsceneFocusWeight = 0.5f;
	// Vertical nudge of that framing (negative = camera higher, characters lower in the shot).
	[Export] public float CutsceneFramingOffsetY = 0f;
	private Vector2? _cutsceneFocus;
	private float _cutsceneFocusWeight = 0.5f;
	private float _cutsceneZoom = 1f;
	public void FocusCameraDuringCutscene(Vector2? worldPoint, float weight = -1f, float zoom = 1f)
	{
		_cutsceneFocus = worldPoint;
		_cutsceneFocusWeight = weight < 0f ? CutsceneFocusWeight : weight;
		_cutsceneZoom = zoom;
	}

	private void UpdateCutsceneHold(double delta)
	{
		float dt = (float)delta;
		_cutscenePushX = Mathf.MoveToward(_cutscenePushX, 0f, CutscenePushDeceleration * dt);
		Velocity = new Vector2(_cutscenePushX + _cutsceneWalkX, IsOnFloor() ? 0f : Velocity.Y + Gravity * dt);
		MoveAndSlide();
		UpdateCameraLook(delta);
	}

	public void ApplyBurn(float linger)
	{
		_burnLinger = Mathf.Max(0.05f, linger);
		_burnTimer = _burnLinger;
	}

	private void TickBurnTint(float dt)
	{
		if (_burnTimer <= 0f)
			return;
		_burnTimer -= dt;
		if (_burnTimer <= 0f)
		{
			_sprite.SelfModulate = _poisonTinted ? PoisonTint : Colors.White;
			return;
		}
		float flicker = 0.75f + 0.25f * Mathf.Sin(Time.GetTicksMsec() / 1000f * BurnFlickerSpeed);
		float fade = Mathf.Min(1f, _burnTimer / (_burnLinger * 0.5f));
		Color rest = _poisonTinted ? PoisonTint : Colors.White;
		_sprite.SelfModulate = rest.Lerp(BurnTint, flicker * fade);
	}

	public async void ApplyPoison(int tickDamage, float tickInterval, float duration)
	{
		if (_windShieldActive)
			return;
		int mySequence = ++_poisonSequence;
		float elapsed = 0f;
		_poisonTinted = true;
		_sprite.SelfModulate = PoisonTint;

		while (elapsed < duration)
		{
			await ToSignal(GetTree().CreateTimer(tickInterval), SceneTreeTimer.SignalName.Timeout);
			if (!IsInstanceValid(this) || mySequence != _poisonSequence)
				return;

			// Ticks don't grant i-frames: with the 1s post-hit invulnerability, every tick used to
			// make a poisoned player immune to real hits for as long as the poison lasted.
			_poisonTick = true;
			_stats.TakeDamage(tickDamage, ignoreInvulnerability: true, armInvulnerability: false);
			_poisonTick = false;
			elapsed += tickInterval;
		}

		if (IsInstanceValid(this) && mySequence == _poisonSequence)
		{
			_poisonTinted = false;
			if (_burnTimer <= 0f)
				_sprite.SelfModulate = Colors.White;
		}
	}

	private bool IsTouchingClimbableWall(out float wallNormalX)
	{
		for (int i = 0; i < GetSlideCollisionCount(); i++)
		{
			KinematicCollision2D collision = GetSlideCollision(i);
			if (collision.GetCollider() is not CollisionObject2D body)
				continue;
			if ((body.CollisionLayer & PhysicsLayers.ClimbableWalls) == 0)
				continue;

			Vector2 normal = collision.GetNormal();
			if (Mathf.Abs(normal.Y) > Mathf.Abs(normal.X))
				continue; // floor/ceiling-like normal, not a wall

			wallNormalX = normal.X;
			return true;
		}

		wallNormalX = 0f;
		return false;
	}

	private bool TryDropThroughOneWayPlatform()
	{
		for (int i = 0; i < GetSlideCollisionCount(); i++)
		{
			KinematicCollision2D collision = GetSlideCollision(i);
			if (collision.GetCollider() is not CollisionObject2D body)
				continue;
			if ((body.CollisionLayer & PhysicsLayers.OneWayPlatforms) == 0)
				continue;

			Vector2 normal = collision.GetNormal();
			if (normal.Y > -0.5f)
				continue; // not standing on top of it

			IgnorePlatformTemporarily(body);

			// The same platform is often tagged both OneWayPlatforms and ClimbableWalls (cave
			// floors double as ledges), so without this the auto ledge-grab/wall-climb would just
			// catch the player again the instant the shape re-enables, undoing the drop.
			_ledgeGrabLockout = DropThroughLedgeLockoutDuration;
			_wallJumpLockout = DropThroughLedgeLockoutDuration;

			return true;
		}

		return false;
	}

	// Only the player stops colliding with the platform (a collision exception between the two
	// bodies), so enemies and anything else standing on it stay put. Works the same for shape- and
	// polygon-based platforms (MiniRampa), since it's per body, not per shape.
	private async void IgnorePlatformTemporarily(CollisionObject2D platform)
	{
		AddCollisionExceptionWith(platform);
		await ToSignal(GetTree().CreateTimer(DropThroughDuration), SceneTreeTimer.SignalName.Timeout);
		if (IsInstanceValid(this) && IsInstanceValid(platform))
			RemoveCollisionExceptionWith(platform);
	}

	// Ledge detection is two steps rather than a fixed two-raycast band: first find ANY wall in
	// front near head height (a small shapecast, not a single pixel-precise ray, but kept tight
	// and high so the hang reads as grabbing with the hands near the top of the sprite instead of
	// snagging on the chest), then probe straight down from well above the player to find the
	// ledge's actual top surface. Using the real surface height (instead of just keeping the
	// player's current Y) is what makes the grab position — and therefore the climb-up target —
	// land correctly on top.
	// The input gate from LedgeGrabInput. The ledge is always looked for on the facing side, so
	// "toward the wall" means holding the direction the player faces.
	private bool WantsLedgeGrab()
	{
		bool holdingUp = Input.IsActionPressed("move_up");
		return LedgeGrabInput switch
		{
			LedgeGrabInputMode.HoldUp => holdingUp,
			LedgeGrabInputMode.TowardWallOrUp => holdingUp || Input.GetAxis("move_left", "move_right") * (_facingRight ? 1f : -1f) > 0.5f,
			_ => true,
		};
	}

	private bool TryDetectLedge(out Vector2 grabPosition)
	{
		float dir = _facingRight ? 1f : -1f;
		grabPosition = Vector2.Zero;

		_ledgeWallCheck.TargetPosition = new Vector2(Mathf.Abs(_ledgeWallCheck.TargetPosition.X) * dir, _ledgeWallCheck.TargetPosition.Y);
		_ledgeWallCheck.ForceShapecastUpdate();
		if (!_ledgeWallCheck.IsColliding())
			return false;

		Vector2 wallPoint = _ledgeWallCheck.GetCollisionPoint(0);
		Vector2 probeFrom = new(wallPoint.X + dir * 4f, GlobalPosition.Y - LedgeSurfaceProbeHeight);
		Vector2 probeTo = new(probeFrom.X, GlobalPosition.Y + 8f);

		var query = PhysicsRayQueryParameters2D.Create(probeFrom, probeTo, PhysicsLayers.ClimbableWalls);
		Godot.Collections.Dictionary result = GetWorld2D().DirectSpaceState.IntersectRay(query);
		if (result.Count == 0)
			return false;

		float surfaceY = ((Vector2)result["position"]).Y;
		_ledgeSurfaceY = surfaceY;
		grabPosition = new Vector2(wallPoint.X - dir * LedgeGrabOffsetX, surfaceY + LedgeHangDropY);
		return true;
	}

	// Hands on the rungs: centred on a vertical ladder, hanging under a horizontal one (its rungs
	// at hand height, the body below).
	[Export] public float HorizontalLadderHangOffset = 26f;
	// How far from a side-on ladder's centre the player climbs (its rungs reach toward him).
	[Export] public float SideLadderStandOff = 10f;

	private void SnapToLadder()
	{
		if (_ladder is null)
			return;
		if (_ladder.DeCostado)
		{
			// Beside the ladder, facing it, hands on its rungs.
			_facingRight = _ladder.MiraDerecha;
			GlobalPosition = new Vector2(_ladder.GlobalPosition.X - (_ladder.MiraDerecha ? 1f : -1f) * SideLadderStandOff, GlobalPosition.Y);
			return;
		}
		GlobalPosition = _ladder.Horizontal
			? new Vector2(GlobalPosition.X, _ladder.GlobalPosition.Y + HorizontalLadderHangOffset)
			: new Vector2(_ladder.GlobalPosition.X, GlobalPosition.Y);
	}

	public void EnterLadder(Ladder ladder)
	{
		_ladder = ladder;
	}

	// Arriving through a LevelTransition with SpawnOnLadder: latch onto the ladder we spawned
	// inside as soon as its Area2D registers us (a physics frame or two after the teleport),
	// instead of falling off it until up is pressed.
	private float _latchLadderOnSpawnTimer;

	public void LatchLadderOnSpawn() => _latchLadderOnSpawnTimer = 0.5f;

	public void ExitLadder(Ladder ladder)
	{
		if (_ladder != ladder)
			return;

		_ladder = null;
		_isClimbing = false;
	}

	public void EnterWater(Water water)
	{
		_water = water;
	}

	public void ExitWater(Water water)
	{
		if (_water != water)
			return;

		_water = null;
		_isSwimming = false;
	}

	public void EnterRope(Rope rope)
	{
		_ropeInZone = rope;
	}

	public void ExitRope(Rope rope)
	{
		if (_ropeInZone == rope)
			_ropeInZone = null;
		if (_lastReleasedRope == rope)
			_lastReleasedRope = null;
	}

	// Visual only: pins the raised fist to the rope, leans the body with it and lets the legs lag
	// behind the swing. The body itself stays on the rope's tip, so jumps off it don't change.
	private void ApplyRopePose()
	{
		_ropePosed = true;
		if (_sprite.Animation != "rope_swing" || _sprite.IsPlaying())
		{
			_sprite.Play("rope_swing");
			_sprite.Pause();
		}
		float facing = _facingRight ? 1f : -1f;
		float forward = _rope.SwingRatio * facing;
		_sprite.Frame = Mathf.RoundToInt((1f - forward) * 0.5f * RopeSwingLastFrame);

		Vector2 grip = _rope.PointFromEnd(RopeGripFromEnd, out Vector2 down);
		Vector2 frameSize = _sprite.SpriteFrames.GetFrameTexture("rope_swing", 0).GetSize();
		Vector2 fist = _sprite.Position + (RopeFistPixel - frameSize / 2f + _sprite.Offset) * _sprite.Scale;
		_visual.Scale = new Vector2(facing, 1f);
		_visual.Rotation = (down.Angle() - Mathf.Pi / 2f) * RopeBodyTilt;
		_visual.Position = ToLocal(grip) - (fist * _visual.Scale).Rotated(_visual.Rotation);
	}

	private void ClearRopePose()
	{
		_ropePosed = false;
		_visual.Rotation = 0f;
		_visual.Position = Vector2.Zero;
	}

	// True while hanging off something: a swinging rope, a hand-over-hand rope, a ladder or vine.
	public bool EstaAgarrado => _isSwinging || _isHanging || _isClimbing;

	// Knocks the player off whatever they hang from (the Raíces birds), with a small push so they
	// fall clear instead of re-grabbing the same rope on the next frame.
	public void SoltarAgarre(float pushX)
	{
		if (_isSwinging)
		{
			_isSwinging = false;
			_lastReleasedRope = _rope;
			_rope = null;
		}
		if (_isHanging)
		{
			_isHanging = false;
			_droppedHangRope = _hangRopeInZone;
		}
		if (_isClimbing)
		{
			_isClimbing = false;
			_ladderGrabLockout = LadderJumpLockoutDuration;
		}
		Velocity = new Vector2(pushX, 0f);
		_jumpCount = 1;
	}

	public void EnterHangRope(HangRope rope)
	{
		_hangRopeInZone = rope;
	}

	public void ExitHangRope(HangRope rope)
	{
		if (_hangRopeInZone != rope)
			return;

		_hangRopeInZone = null;
		_isHanging = false;
		_droppedHangRope = null;
	}

	public void EnterClimbZone(ZonaTrepable zone)
	{
		if (!_climbZones.Contains(zone))
			_climbZones.Add(zone);
	}

	public void ExitClimbZone(ZonaTrepable zone)
	{
		_climbZones.Remove(zone);
	}

	// Pushes the player by a world offset this frame (suction, wind): while gripping it slides the
	// grip point over the surface (staying on it), otherwise it moves the body with collisions.
	public void AddExternalDisplacement(Vector2 offset)
	{
		if (_gripZone is not null)
		{
			Vector2 target = GlobalPosition + offset;
			if (_gripZone.ContainsGlobalPoint(target))
			{
				GlobalPosition = target;
				_gripLocal = _gripZone.ToLocal(target);
			}
			return;
		}
		MoveAndCollide(offset);
	}

	// A jolt from the surface being held (a boss shaking you off): costs stamina at once; running
	// out lets go on the next grip frame, with the surface's motion as the fling.
	public void ApplyGripJolt(int staminaCost)
	{
		if (_gripZone is null)
			return;
		_stats.SpendStaminaClamped(staminaCost);
	}

	// Lets go of a ZonaTrepable, keeping the surface's own motion (a swinging arm throws you).
	private void ReleaseGrip(Vector2 extraVelocity)
	{
		if (_gripZone is null)
			return;
		_gripZone = null;
		_gripLockout = GripLockoutDuration;
		_gripStaminaDebt = 0f;
		Velocity = _gripSurfaceVelocity.LimitLength(GripMaxFlingSpeed) + extraVelocity;
	}

	// The first overlapped zone whose surface contains this world point (zones can overlap, e.g.
	// upper arm over torso — the last one added wins, which is usually the one drawn on top).
	private ZonaTrepable ClimbZoneAt(Vector2 globalPoint)
	{
		for (int i = _climbZones.Count - 1; i >= 0; i--)
		{
			ZonaTrepable zone = _climbZones[i];
			if (IsInstanceValid(zone) && zone.ContainsGlobalPoint(globalPoint))
				return zone;
		}
		return null;
	}

	// Grip state: returns true when it handled this physics frame.
	private bool ProcessGrip(double delta)
	{
		float dt = (float)delta;
		if (_gripLockout > 0f)
			_gripLockout -= dt;

		if (_gripZone is null)
		{
			if (_gripLockout > 0f || _climbZones.Count == 0 || !Input.IsActionPressed("move_up")
				|| _stats.CurrentStamina <= 0)
				return false;
			ZonaTrepable zone = ClimbZoneAt(GlobalPosition);
			if (zone is null)
				return false;
			_gripZone = zone;
			_gripLocal = zone.ToLocal(GlobalPosition);
			_gripSurfaceVelocity = Vector2.Zero;
			_gripStaminaDebt = 0f;
			_jumpCount = 0;
		}

		if (!IsInstanceValid(_gripZone))
		{
			_gripZone = null;
			return false;
		}

		// Where the surface carried the grip point since last frame.
		Vector2 carried = _gripZone.ToGlobal(_gripLocal);
		_gripSurfaceVelocity = dt > 0f ? (carried - GlobalPosition) / dt : Vector2.Zero;

		// Snared (e.g. a tentacle's grab) pins the grip in place, same as it pins the feet on the ground.
		Vector2 input = IsSnared ? Vector2.Zero
			: new Vector2(Input.GetAxis("move_left", "move_right"), Input.GetAxis("move_up", "move_down"));
		Vector2 move = input.LimitLength(1f) * GripClimbSpeed * _gripZone.ClimbSpeedMultiplier * dt;
		Vector2 target = carried + move;
		// Only move onto climbable surface; crossing into an overlapping zone switches to it.
		if (move != Vector2.Zero)
		{
			ZonaTrepable onto = _gripZone.ContainsGlobalPoint(target) ? _gripZone : ClimbZoneAt(target);
			if (onto is null)
				target = carried;
			else
				_gripZone = onto;
		}
		GlobalPosition = target;
		_gripLocal = _gripZone.ToLocal(target);
		if (input.X != 0f)
			_facingRight = input.X > 0f;

		bool moving = target != carried;
		_gripStaminaDebt += ((moving ? GripMoveStaminaPerSecond : GripStaminaPerSecond + _gripZone.ExtraStaminaWhenStill)
			+ _gripZone.ExtraStaminaPerSecond) * dt;
		if (_gripStaminaDebt >= 1f)
		{
			int spend = Mathf.FloorToInt(_gripStaminaDebt);
			_gripStaminaDebt -= spend;
			_stats.SpendStaminaClamped(spend);
		}

		_visual.Scale = new Vector2(_facingRight ? 1 : -1, 1f);
		_visual.Position = Vector2.Zero;

		// Letting go skips the rest of this frame so the normal air logic starts from the release
		// velocity (surface fling + jump) instead of the stale one it read at the top of the frame.
		if (_stats.CurrentStamina <= 0 || (!IsSnared && Input.IsActionJustPressed("jump")))
		{
			bool jumped = _stats.CurrentStamina > 0;
			ReleaseGrip(jumped ? new Vector2(0f, JumpVelocity) : Vector2.Zero);
			if (jumped)
			{
				_jumpCount = 1;
				_jumpBufferTimer = 0f;
			}
			UpdateAnimation(delta, false, Velocity.X);
			return true;
		}

		// Only read by UpdateAnimation's ladder branch, to advance the climb cycle while moving.
		Velocity = moving ? (target - carried) / dt : Vector2.Zero;
		UpdateAnimation(delta, false, Velocity.X, true);
		return true;
	}

	public override void _PhysicsProcess(double delta)
	{
		UpdateLightningBolts((float)delta);
		if (_ropePosed && !_isSwinging)
			ClearRopePose();
		if (_isDead)
			return;

		if (_debugFlashlight != null && Input.IsActionJustPressed("debug_flashlight"))
			_debugFlashlight.Enabled = !_debugFlashlight.Enabled;

		if (OS.HasFeature("debug") && Input.IsActionJustPressed("debug_infinite_jump"))
			_infiniteJumpDebug = !_infiniteJumpDebug;

		// F5 (debug builds): GodMode, not ExternalInvulnerable — dodge/wind-shield i-frames reset that
		// one when they end, and unparryable traps ignore it. Static so it survives scene changes.
		if (OS.HasFeature("debug") && Input.IsActionJustPressed("debug_invincible"))
		{
			DebugGodMode = !DebugGodMode;
			_stats.GodMode = DebugGodMode;
			GD.Print("[debug] Invencible: ", DebugGodMode ? "SI" : "NO");
		}

		// F7 (debug builds): recording mode, hides the mouse cursor for clean captures. MouseMode is
		// engine-global, so it survives scene changes; clicks still work in menus while hidden.
		if (OS.HasFeature("debug") && Input.IsActionJustPressed("debug_hide_cursor"))
		{
			bool hide = Input.MouseMode != Input.MouseModeEnum.Hidden;
			Input.MouseMode = hide ? Input.MouseModeEnum.Hidden : Input.MouseModeEnum.Visible;
			GD.Print("[debug] Cursor oculto: ", hide ? "SI" : "NO");
		}

		// While a scene transition is fading/loading, this (old-scene) player keeps falling through
		// a pit exit — that fall must not count as a death (see SceneFader.IsChangingScene).
		if (GlobalPosition.Y > FallDeathY && !SceneFader.IsChangingScene)
		{
			_stats.Kill();
			return;
		}

		RecordEchoFrame();
		TickImbue((float)delta);
		TickConsumibles((float)delta);
		if (IsOnFloor())
			_lastFloorPosition = GlobalPosition;

		if (_controlledSummon is not null)
		{
			if (IsInstanceValid(_controlledSummon))
			{
				if (_stolenShadowActive && DrainForStolenShadow((float)delta))
				{
					EndSummonControl();
					return;
				}
				UpdateRemoteControl(_controlledSummon, (float)delta);
				return;
			}
			EndSummonControl();
		}
		if (_controlledPuppet is not null)
		{
			if (IsInstanceValid(_controlledPuppet))
			{
				if (_controlledPuppet is ShadowBerserker && !InfiniteShadowEssence)
				{
					AddShadowEssence(-BerserkerEssenceDrainPerSecond * (float)delta);
					if (_shadowEssence <= 0f)
						ShatterBerserker();
				}
				UpdateRemoteControl(_controlledPuppet, (float)delta);
				return;
			}
			EndPuppetControl();
		}

		if (_cutsceneHold)
		{
			UpdateCutsceneHold(delta);
			return;
		}

		if (_rest != RestPhase.None)
		{
			UpdateRest((float)delta);
			return;
		}

		// Water has no solid collision — anything that moves the player fast enough (dash, pound,
		// roll, run-thrust) can carry them below the float line before the state machine ever
		// reaches the swim block further down to catch it. Rather than chase every individual
		// movement mode with its own water check, just clamp back up here every frame, unconditionally,
		// whenever inside a water zone and sunk past where floating should hold — never pushes
		// down, only up, so a jump arcing over/through water isn't yanked back to the surface.
		if (_water != null && _abilities.Has(PlayerAbilities.Swim))
		{
			float floatY = _water.GlobalPosition.Y - SwimFloatOffset;
			if (GlobalPosition.Y > floatY)
				GlobalPosition = new Vector2(GlobalPosition.X, floatY);
		}

		bool isGroundedOrClimbing = IsOnFloor() || _isClimbing || _isWallClimbing || _isLedgeHanging || _isLedgeClimbing || _isSwinging || _isHanging || _isSwimming || IsGripping;
		_airborneTimer = isGroundedOrClimbing ? 0f : _airborneTimer + (float)delta;
		if (_airborneTimer > MaxAirborneTime && !SceneFader.IsChangingScene)
		{
			// Safety net against out-of-bounds/collision bugs that let the player fall forever
			// without ever crossing FallDeathY (e.g. a hole in the level's collision).
			_stats.Kill();
			return;
		}

		if (_comboResetTimer > 0f)
		{
			_comboResetTimer -= (float)delta;
			if (_comboResetTimer <= 0f)
			{
				_comboStep = 0;
				_airComboStep = 0;
			}
		}
		if (IsOnFloor())
			_airComboStep = 0;

		_attackBufferTimer = Mathf.Max(0f, _attackBufferTimer - (float)delta);
		// A roll/dash pressed in a normal swing's committed part waits for its recovery instead of
		// expiring (only normal swings: a long charge hold shouldn't queue a stale dodge).
		bool swingCommitted = _inNormalSwing && !_attackRecovering;
		if (!swingCommitted)
		{
			_dashBufferTimer = Mathf.Max(0f, _dashBufferTimer - (float)delta);
			_rollBufferTimer = Mathf.Max(0f, _rollBufferTimer - (float)delta);
		}
		_jumpBufferTimer = Mathf.Max(0f, _jumpBufferTimer - (float)delta);
		_snareTimer = Mathf.Max(0f, _snareTimer - (float)delta);
		if (Input.IsActionJustPressed("attack") && !Atrapado)
			_attackBufferTimer = InputBufferWindow;
		if (Input.IsActionJustPressed("dash"))
			_dashBufferTimer = InputBufferWindow;
		if (Input.IsActionJustPressed("roll"))
			_rollBufferTimer = RollBufferWindow;
		if (Input.IsActionJustPressed("jump"))
			_jumpBufferTimer = JumpBufferWindow;

		Vector2 velocity = Velocity;

		if (_knockbackTimer > 0)
		{
			_knockbackTimer -= (float)delta;
			// Locked to the stored launch vector rather than IsOnFloor()-clamped like the old
			// horizontal-only shove — that clamp would zero the upward pop the instant it's applied
			// whenever the hit lands while grounded, which is the common case for most hits.
			velocity = _knockbackVelocity;
			_knockbackVelocity.Y += Gravity * (float)delta;
			Velocity = velocity;
			MoveAndSlide();
			UpdateAnimation(delta, false);
			// Sent flying (a heavy punch, any big knockback): a pale trail of afterimages, so the
			// throw reads. Small shoves stay under the speed gate and leave nothing.
			_knockbackGhostTimer -= (float)delta;
			if (Mathf.Abs(velocity.X) >= KnockbackGhostMinSpeed && _knockbackGhostTimer <= 0f)
			{
				_knockbackGhostTimer = KnockbackGhostInterval;
				SpawnGhost(KnockbackGhostAlpha, KnockbackGhostIntensity, KnockbackGhostLifetime, KnockbackGhostColor);
			}
			return;
		}

		if (UpdateKnockdown(delta))
			return;

		// Water has no solid collision, so a dash that reaches it would otherwise force
		// velocity.Y = 0 for the whole dash duration without ever reaching the swim check
		// further down — letting the player glide clean over/through the water and only find
		// out there was nothing solid there once the dash ends past it. Cancelling the instant
		// it touches water falls through to the ladder/swim block below on this same frame,
		// same idea as the pound-vs-water cancel a few lines down.
		if (_isDashing && _water != null)
			_isDashing = false;

		if (_isBackDashing)
		{
			velocity.X = _backDashMoving ? _backDashDirection * BackDashSpeed : 0f;
			velocity.Y = IsOnFloor() ? 0f : velocity.Y + Gravity * (float)delta;
			Velocity = velocity;
			MoveAndSlide();
			UpdateAnimation(delta, false);
			return;
		}

		if (_isDashing)
		{
			velocity.X = _dashDirection * DashSpeed;
			velocity.Y = 0;
			Velocity = velocity;
			MoveAndSlide();
			UpdateAnimation(delta, false);
			return;
		}

		if (_isRolling)
		{
			velocity.X = _rollDirection * RollSpeed;
			velocity.Y = 0;
			Velocity = velocity;
			MoveAndSlide();
			UpdateAnimation(delta, false);
			return;
		}

		if (_isRunThrusting)
		{
			velocity.X = _runThrustDirection * RunThrustSpeed;
			velocity.Y = 0;
			Velocity = velocity;
			MoveAndSlide();
			UpdateAnimation(delta, false);
			return;
		}

		// Water has no solid collision, so a pound dive that reaches it would otherwise never
		// hit IsOnFloor() and just plunge at PoundSpeed straight through to FallDeathY — cancel
		// the pound the instant it touches water so this frame falls through to the swim/float
		// block below instead of continuing the dive.
		if (_isPounding && _water != null)
			EndPound();

		if (_isPounding)
		{
			// The hit itself is detected via a signal fired mid-physics-step (while Godot is
			// still flushing collision queries), so the actual bounce/deactivate is deferred
			// to here — the start of the next physics frame — rather than applied synchronously
			// from inside that signal callback, which Godot's physics server rejects.
			if (_poundHitLanded)
			{
				Velocity = new Vector2(Velocity.X, PoundBounceVelocity);
				_jumpCount = 0;
				_isDoubleJumping = false;
				EndPound();
				PlayDownAttackBounceSlam();
				UpdateAnimation(delta, false);
				return;
			}

			velocity.X = 0f;
			velocity.Y = PoundSpeed;
			Velocity = velocity;
			MoveAndSlide();
			if (_currentAttackAnimation == "down_attack_start" && _sprite.Animation == "down_attack_start" && !_sprite.IsPlaying())
				_currentAttackAnimation = "down_attack_loop";
			UpdateAnimation(delta, false);

			if (IsOnFloor())
			{
				EndPound();
				PlayDownAttackLanding();
			}
			return;
		}

		// ZonaTrepable grip (climbable boss bodies) — before ladders, so holding up on a boss that
		// happens to stand behind a ladder still prefers whatever was grabbed first.
		if (!_isClimbing && !_isHanging && ProcessGrip(delta))
			return;

		if (_ladderGrabLockout > 0f)
			_ladderGrabLockout -= (float)delta;
		if (_latchLadderOnSpawnTimer > 0f)
			_latchLadderOnSpawnTimer -= (float)delta;

		bool ladderLocked = _ladder != null && !string.IsNullOrEmpty(_ladder.RequiredAbility)
			&& !_abilities.Has(_ladder.RequiredAbility);

		if (_ladder != null && !_isClimbing && _latchLadderOnSpawnTimer > 0f && !ladderLocked)
		{
			_latchLadderOnSpawnTimer = 0f;
			_isClimbing = true;
			velocity = Vector2.Zero;
			SnapToLadder();
		}

		if (_ladder != null)
		{
			// Only up latches onto a ladder; down is reserved for crouching/dropping through
			// platforms and must not snap the player onto a ladder they're merely standing next to.
			// Once latched, down still climbs down (see climbInput below).
			if (!_isClimbing && _ladderGrabLockout <= 0f && Input.IsActionPressed("move_up"))
			{
				if (ladderLocked)
				{
					SayThought(MissingVineThoughts);
				}
				else
				{
					_isClimbing = true;
					SnapToLadder();
				}
			}
		}
		else
		{
			_isClimbing = false;
		}
		UpdateLadderBodyWidth();

		if (_isClimbing)
		{
			if (_isLadderAttacking)
			{
				// Hold position on the rungs while swinging.
				velocity = Vector2.Zero;
			}
			else if (_ladder is { Horizontal: true })
			{
				// Hanging from a horizontal ladder: only sideways; down lets go.
				velocity.Y = 0f;
				float side = Input.GetAxis("move_left", "move_right");
				velocity.X = side * Speed * ClimbHorizontalSpeedMultiplier;
				if (side != 0)
					_facingRight = side > 0;
				if (Input.IsActionJustPressed("move_down"))
				{
					_isClimbing = false;
					_ladderGrabLockout = LadderJumpLockoutDuration;
				}
				else if (_attackBufferTimer > 0f && !_attacking && _sprite.SpriteFrames.HasAnimation("ladder_attack"))
				{
					_attackBufferTimer = 0f;
					LadderAttack();
				}
			}
			else
			{
				float climbInput = (Input.IsActionPressed("move_down") ? 1f : 0f) - (Input.IsActionPressed("move_up") ? 1f : 0f);
				velocity.Y = climbInput * ClimbSpeed;

				// A side-on ladder holds him to its face: no sideways drift, always facing it.
				float climbDirection = _ladder is { DeCostado: true } ? 0f : Input.GetAxis("move_left", "move_right");
				velocity.X = climbDirection * Speed * ClimbHorizontalSpeedMultiplier;
				if (climbDirection != 0)
					_facingRight = climbDirection > 0;

				// The ladder's top: he stops with his head at the last rung, still on the drawn ladder.
				// Without this he climbed until the whole body left the area (feet above the top) and
				// hovered in the air over it. Up there, pushing up or sideways climbs him onto a floor
				// flush with the ladder's top edge, if there is one; otherwise he just holds on.
				if (_ladder is { } escalera)
				{
					float tope = escalera.GlobalPosition.Y - escalera.Length * 0.5f;
					float alto = 2f * BodyHalfHeight();
					float pies = GlobalPosition.Y + _standCollision.Position.Y + BodyHalfHeight();
					float piesArriba = tope + alto;
					if (velocity.Y < 0f)
						velocity.Y = Mathf.Max(velocity.Y, (piesArriba - pies) / (float)delta);
					if (pies <= piesArriba + 2f && !_isLadderAttacking)
					{
						float lado = climbDirection != 0 ? Mathf.Sign(climbDirection) : (_facingRight ? 1f : -1f);
						bool quiere = climbDirection != 0 || Input.IsActionPressed("move_up");
						if (quiere && (TryStepOffLadderTop(lado, tope - 1f - pies, escalera)
							|| (climbDirection == 0 && TryStepOffLadderTop(-lado, tope - 1f - pies, escalera))))
							velocity = Vector2.Zero;
					}
				}

				if (_attackBufferTimer > 0f && !_attacking && _sprite.SpriteFrames.HasAnimation("ladder_attack"))
				{
					_attackBufferTimer = 0f;
					LadderAttack();
				}
			}

			_visual.Scale = new Vector2(_facingRight ? 1 : -1, 1f);
			_visual.Position = Vector2.Zero;

			if (Input.IsActionJustPressed("jump") && !_isLadderAttacking)
			{
				_isClimbing = false;
				_ladderGrabLockout = LadderJumpLockoutDuration;
				velocity.Y = JumpVelocity;
				_jumpCount = 1;
				_jumpBufferTimer = 0f;
			}

			Velocity = velocity;
			MoveAndSlide();
			UpdateAnimation(delta, false, velocity.X, _isClimbing);
			return;
		}

		// Horizontal HangRope: the ladder turned sideways. Up grabs it, or just jumping/falling into
		// its zone does (it's overhead, so you usually arrive airborne); Y stays locked to the rope
		// and left/right shimmies along it. Shares the ladder's grab lockout and climb animation.
		if (_hangRopeInZone != null && _hangRopeInZone != _droppedHangRope && !_isHanging && _ladderGrabLockout <= 0f
			&& (Input.IsActionPressed("move_up") || !IsOnFloor()) && !Input.IsActionPressed("move_down"))
		{
			_isHanging = true;
		}

		if (_isHanging)
		{
			HangRope hangRope = _hangRopeInZone;
			float shimmyDirection = Input.GetAxis("move_left", "move_right");
			if (shimmyDirection != 0)
				_facingRight = shimmyDirection > 0;

			float newX = Mathf.Clamp(GlobalPosition.X + shimmyDirection * hangRope.ShimmySpeed * (float)delta, hangRope.LeftX, hangRope.RightX);
			GlobalPosition = new Vector2(newX, hangRope.RopeYAt(newX) + hangRope.HangOffsetY);
			// Only read by UpdateAnimation's ladder branch, to advance the climb cycle while moving.
			Velocity = new Vector2(newX == hangRope.LeftX || newX == hangRope.RightX ? 0f : shimmyDirection * hangRope.ShimmySpeed, 0f);

			_visual.Scale = new Vector2(_facingRight ? 1 : -1, 1f);
			_visual.Position = Vector2.Zero;

			if (Input.IsActionJustPressed("move_down"))
			{
				_isHanging = false;
				_droppedHangRope = hangRope;
				Velocity = Vector2.Zero;
			}
			else if (Input.IsActionJustPressed("jump"))
			{
				_isHanging = false;
				_ladderGrabLockout = LadderJumpLockoutDuration;
				Velocity = new Vector2(0f, JumpVelocity);
				_jumpCount = 1;
				_jumpBufferTimer = 0f;
			}

			UpdateAnimation(delta, false, Velocity.X, true);
			return;
		}

		// Same zone-based pattern as the ladder above — Y-locked instead of X-locked, since this
		// is a surface float (bobs up to sit on top of the water, no dive control) rather than a
		// free swim, gated by the Swim ability (same idea as RopeSwing/WallClimb/LedgeGrab) rather
		// than always available like Ladder, since it's meant to be a found-later traversal
		// upgrade, not a default one.
		if (_water != null && _abilities.Has(PlayerAbilities.Swim))
			_isSwimming = true;

		if (_isSwimming)
		{
			// Floating counts as grounded for jump purposes — without this, a jump input that
			// lands on a frame where the player isn't yet re-latched into swimming (or any other
			// brief gap while bobbing at the surface) could burn a double-jump charge that then
			// never resets, since IsOnFloor() never becomes true in water.
			_jumpCount = 0;
			_isDoubleJumping = false;

			if (Input.IsActionJustPressed("jump"))
			{
				_isSwimming = false;
				_water = null;
				velocity.Y = JumpVelocity;
				_jumpCount = 1;
				_jumpBufferTimer = 0f;
				Velocity = velocity;
				MoveAndSlide();
				UpdateAnimation(delta, false, velocity.X);
				return;
			}

			float horizontal = Input.GetAxis("move_left", "move_right");
			velocity = new Vector2(horizontal * SwimSpeed, 0f);
			if (horizontal != 0)
				_facingRight = horizontal > 0;

			_visual.Scale = new Vector2(_facingRight ? 1 : -1, 1f);
			_visual.Position = Vector2.Zero;

			Velocity = velocity;
			MoveAndSlide();

			float targetY = _water.GlobalPosition.Y - SwimFloatOffset;
			GlobalPosition = new Vector2(GlobalPosition.X, Mathf.MoveToward(GlobalPosition.Y, targetY, SwimFloatCorrectionSpeed * (float)delta));

			UpdateAnimation(delta, false, velocity.X);
			return;
		}

		if (!_isSwinging && _ropeInZone != null && _ropeInZone != _lastReleasedRope
			&& _abilities.Has(PlayerAbilities.RopeSwing) && !IsOnFloor())
		{
			_rope = _ropeInZone;
			_isSwinging = true;
		}
		else if (!_isSwinging && _ropeInZone != null && !IsOnFloor() && !_abilities.Has(PlayerAbilities.RopeSwing))
			SayThought(MissingRopeSwingThoughts);

		if (_isSwinging)
		{
			// The rope swings on its own fixed schedule whether or not anyone's attached —
			// grabbing on doesn't influence its motion at all, Player just rides wherever the
			// rope's tip currently is each frame.
			GlobalPosition = _rope.EndPosition;
			Velocity = Vector2.Zero;

			ApplyRopePose();

			if (Input.IsActionJustPressed("jump"))
			{
				// Keeps the swing's horizontal fling but replaces the vertical component with a
				// normal jump impulse instead of whatever the tangential velocity happened to be —
				// otherwise letting go right near the bottom/top of the swing (where vertical
				// speed is near zero) barely launches at all and just reads as "dropped", not
				// "jumped".
				Velocity = new Vector2(_rope.EndVelocity.X, JumpVelocity);
				_isSwinging = false;
				_lastReleasedRope = _rope;
				_rope = null;
				ClearRopePose();
				_jumpCount = 1;
				_jumpBufferTimer = 0f;
			}

			return;
		}

		if (_ledgeGrabLockout > 0f)
			_ledgeGrabLockout -= (float)delta;
		if (_thoughtCooldownTimer > 0f)
			_thoughtCooldownTimer -= (float)delta;

		if (_isLedgeClimbing)
		{
			_ledgeClimbTimer += (float)delta;
			float climbT;
			bool climbDone;
			if (_sprite.Animation == "ledge_climb")
			{
				float frame = _sprite.Frame + _sprite.FrameProgress;
				float moveFrames = Mathf.Max(1, LedgeClimbMoveEndFrame - LedgeClimbMoveStartFrame);
				climbT = Mathf.Clamp((frame - LedgeClimbMoveStartFrame) / moveFrames, 0f, 1f);
				climbDone = !_sprite.IsPlaying();
				if (climbDone)
					climbT = 1f;
			}
			else
			{
				climbT = Mathf.Clamp(_ledgeClimbTimer / LedgeClimbDuration, 0f, 1f);
				climbDone = climbT >= 1f;
				if (_sprite.Animation != "wall_climb")
					_sprite.Play("wall_climb");
			}
			GlobalPosition = _ledgeClimbStartPosition.Lerp(_ledgeClimbEndPosition, climbT);
			_visual.Position = new Vector2((_facingRight ? 1f : -1f) * LedgeHangVisualShiftX * (1f - climbT), 0f);

			if (climbDone)
			{
				_visual.Position = Vector2.Zero;
				_isLedgeClimbing = false;
				_jumpCount = 0;
				_isDoubleJumping = false;
			}
			return;
		}

		if (_isLedgeHanging)
		{
			Velocity = Vector2.Zero;
			_visual.Position = new Vector2((_facingRight ? 1f : -1f) * LedgeHangVisualShiftX, 0f);
			string hangAnim = _sprite.SpriteFrames.HasAnimation("ledge_hang") ? "ledge_hang" : "wall_hang";
			if (_sprite.Animation != hangAnim)
				_sprite.Play(hangAnim);

			// Brief beat on the grab pose so the catch actually reads, then climb up on its own —
			// no input wait, the ability is meant to always carry you over the ledge.
			_ledgeHangTimer += (float)delta;
			if (_ledgeHangTimer >= LedgeAutoClimbDelay)
			{
				_isLedgeHanging = false;
				_isLedgeClimbing = true;
				_ledgeClimbTimer = 0f;
				_ledgeClimbStartPosition = GlobalPosition;
				float climbDir = _facingRight ? 1f : -1f;
				_ledgeClimbEndPosition = new Vector2(
					GlobalPosition.X + climbDir * LedgeClimbForwardX,
					_ledgeSurfaceY - _standHalfHeight - 2f);
				// Restart from frame 0 even if the previous climb left this clip parked on its
				// last frame — the climb above ends when the clip stops playing.
				if (_sprite.SpriteFrames.HasAnimation("ledge_climb"))
				{
					_sprite.Stop();
					_sprite.Play("ledge_climb");
				}
			}
			return;
		}

		if (_wallJumpLockout > 0f)
			_wallJumpLockout -= (float)delta;

		if (_abilities.Has(PlayerAbilities.LedgeGrab) && _ledgeGrabLockout <= 0f && !IsOnFloor() && WantsLedgeGrab()
			&& TryDetectLedge(out Vector2 ledgeGrabPosition))
		{
			_isLedgeHanging = true;
			_ledgeHangTimer = 0f;
			GlobalPosition = ledgeGrabPosition;
			Velocity = Vector2.Zero;
			_isWallClimbing = false;
			_sprite.Stop();
			_sprite.Play(_sprite.SpriteFrames.HasAnimation("ledge_hang") ? "ledge_hang" : "wall_hang");
			return;
		}

		// Wall cling + slide disabled for now (2026-10-12): no sliding down walls. Falling past a
		// climbable edge now just drops into the ledge grab above. The wall jump lived in here too.
		_isWallClimbing = false;
		// bool wasWallClimbing = _isWallClimbing;
		// bool touchingClimbableWall = IsTouchingClimbableWall(out float climbableWallNormalX);
		// if (_abilities.Has(PlayerAbilities.WallClimb) && _wallJumpLockout <= 0f && touchingClimbableWall && !IsOnFloor())
		// {
		// 	float wallInputDir = Input.GetAxis("move_left", "move_right");
		// 	bool pressingIntoWall = wallInputDir != 0f && Mathf.Sign(wallInputDir) == -Mathf.Sign(climbableWallNormalX);

		// 	if (pressingIntoWall)
		// 		_isWallClimbing = true;
		// }
		// else
		// {
		// 	_isWallClimbing = false;
		// }

		// // Kill any leftover jump momentum right at the grab instant — otherwise the character
		// // keeps rising for a moment before the slide-down eases in, instead of catching in place.
		// if (_isWallClimbing && !wasWallClimbing)
		// 	velocity.Y = 0f;

		// if (_isWallClimbing)
		// {
		// 	float wallNormalX = climbableWallNormalX;
		// 	// No climbing art exists for this pack — only the wall-hang (grab) pose reads
		// 	// correctly, so this is a wall-cling + controlled slide, not free vertical movement.
		// 	velocity.Y = Mathf.MoveToward(velocity.Y, WallSlideSpeed, WallClimbSpeed * (float)delta);
		// 	velocity.X = 0f;

		// 	_facingRight = wallNormalX < 0f;
		// 	_visual.Scale = new Vector2(_facingRight ? 1 : -1, 1f);

		// 	if (Input.IsActionJustPressed("jump"))
		// 	{
		// 		_isWallClimbing = false;
		// 		_wallJumpLockout = WallJumpLockoutDuration;
		// 		velocity.X = wallNormalX * WallJumpVelocityX;
		// 		velocity.Y = WallJumpVelocityY;
		// 		_jumpCount = 1;
		// 	}

		// 	Velocity = velocity;
		// 	MoveAndSlide();
		// 	UpdateAnimation(delta, false, velocity.X, false, _isWallClimbing);
		// 	return;
		// }

		if (!IsOnFloor())
		{
			float gravity = velocity.Y > 0f ? Gravity * FallGravityMultiplier : Gravity;
			velocity.Y = Mathf.Min(velocity.Y + gravity * (float)delta, MaxFallSpeed);
			if (_coyoteTimer > 0f)
				_coyoteTimer -= (float)delta;
			else if (_jumpCount == 0 && !_infiniteJumpDebug)
				_jumpCount = 1;
		}
		else
		{
			_jumpCount = 0;
			_isDoubleJumping = false;
			_coyoteTimer = CoyoteTime;
		}

		int maxJumps = _abilities.Has(PlayerAbilities.DoubleJump) ? 2 : 1;
		bool droppedThrough = !IsSnared && Input.IsActionPressed("move_down") && Input.IsActionJustPressed("jump")
			&& IsOnFloor() && TryDropThroughOneWayPlatform();
		if (droppedThrough)
		{
			// Dropping through spends the press and the ground jump — no coyote hop back up.
			_jumpBufferTimer = 0f;
			_coyoteTimer = 0f;
		}

		bool jumpPressed = !droppedThrough && !_isBackstabbing && !IsSnared
			&& (_jumpBufferTimer > 0f || Input.IsActionJustPressed("jump")) && _jumpSquatTimer <= 0f
			&& (IsOnFloor() || _infiniteJumpDebug || _jumpCount < maxJumps);
		if (jumpPressed)
		{
			_jumpBufferTimer = 0f;
			_coyoteTimer = 0f;
		}
		// Ground jumps crouch for JumpSquatDuration on the floor before lifting off (a short
		// anticipation beat, like a fighting game's jump squat); air jumps launch at once.
		if (jumpPressed && IsOnFloor() && JumpSquatDuration > 0f && _sprite.SpriteFrames.HasAnimation("jump_squat"))
			_jumpSquatTimer = JumpSquatDuration;
		else if (jumpPressed)
			LaunchJump(ref velocity);

		if (_jumpSquatTimer > 0f)
		{
			_jumpSquatTimer -= (float)delta;
			if (_jumpSquatTimer <= 0f)
				LaunchJump(ref velocity);
		}

		if (_jumpRising)
		{
			if (velocity.Y >= 0f)
				_jumpRising = false;
			else if (!Input.IsActionPressed("jump"))
			{
				velocity.Y *= JumpCutMultiplier;
				_jumpRising = false;
			}
		}

		UpdateCrouch();
		UpdateBlock(delta);

		float rawDirection = Input.GetAxis("move_left", "move_right");
		// Facing stays put while throwing the sword, so the catch pose faces where it was thrown.
		if (rawDirection != 0 && !_isShooting)
			_facingRight = rawDirection > 0;

		// An air parry keeps the jump's momentum; only a ground parry plants the feet.
		if (_landingLagTimer > 0f)
			_landingLagTimer -= (float)delta;
		float direction = (_attacking || _healing || (_isBlocking && IsOnFloor()) || _isTransforming || _isShooting
			|| _isCastingSpell || _isCastingSpell2 || IsSnared || _landingLagTimer > 0f) ? 0f : rawDirection;
		bool sprinting = !_attacking && !_healing && _abilities.Has(PlayerAbilities.Sprint) && Input.IsActionPressed("sprint")
			&& !_crouching && direction != 0;
		float speed = _crouching ? Speed * CrouchSpeedMultiplier : sprinting ? Speed * SprintSpeedMultiplier : Speed;
		if (AirControl || IsOnFloor())
			velocity.X = UpdateMoveSpeedX(velocity.X, direction, speed, (float)delta);
		if (_hitRecoilTimer > 0f)
		{
			_hitRecoilTimer -= (float)delta;
			velocity.X += _hitRecoilDirection * HitRecoilSpeed;
		}

		_visual.Scale = new Vector2(_facingRight ? 1 : -1, 1f);

		UpdateCameraLook(delta);

		// Dodges only start outside a swing or in its recovery (which they cancel): never over the
		// windup/active frames, where the attack clip would hide the roll and it'd slide.
		bool canDodgeOutOfSwing = !_attacking || _attackRecovering;

		if (_dashBufferTimer > 0f && _abilities.Has(PlayerAbilities.Dash) && _canDash && !_healing && !_isRolling && !_isBackstabbing && !IsSnared
			&& canDodgeOutOfSwing)
		{
			_dashBufferTimer = 0f;
			StartDash();
		}

		if (_rollBufferTimer > 0f && _abilities.Has(PlayerAbilities.Roll) && _canRoll && !_healing && !_isDashing && !IsSnared
			&& !_isBackstabbing && IsOnFloor() && canDodgeOutOfSwing)
		{
			_rollBufferTimer = 0f;
			StartRoll();
		}

		if (_stats.CurrentStamina >= AttackStaminaCost)
			_kicksInARow = 0;
		if (_attackBufferTimer > 0f && !_attacking && !_isRolling && !_healing && !_isBlocking && !_isTransforming && !_windShieldActive)
		{
			_attackBufferTimer = 0f;
			bool wantsRunThrust = Input.IsActionPressed("run_thrust") && _abilities.Has(PlayerAbilities.RunThrust)
				&& _canRunThrust && rawDirection != 0;
			bool wantsPound = !IsOnFloor() && Input.IsActionPressed("move_down") && _abilities.Has(PlayerAbilities.PoundAttack);
			bool wantsUpAttack = Input.IsActionPressed("move_up") && _abilities.Has(PlayerAbilities.UpAttack);
			if (wantsPound)
				StartPound();
			else if (IsOnFloor() && !_crouching && _stats.CurrentStamina < (wantsRunThrust ? RunThrustStaminaCost : AttackStaminaCost))
			{
				if (!TryBackstab())
					Kick();
			}
			else if (wantsRunThrust)
				RunThrust();
			else if (wantsUpAttack)
				UpAttack();
			else if (_crouching)
				CrouchAttack();
			else if (!TryBackstab())
				Attack();
		}

		if (Input.IsActionJustPressed("charged_attack") && _abilities.Has(PlayerAbilities.ChargedAttack) && !_isCharging && !_windShieldActive
			&& !_attacking && !_healing && !_isBlocking && !_isTransforming && !_crouching
			&& !_isDashing && !_isRolling && !_isRunThrusting)
		{
			StartCharging();
		}

		// Only sheets with the flying sword clips can throw it.
		if (Input.IsActionJustPressed("throw_sword") && !_isShooting
			&& !_attacking && !_healing && !_isBlocking && !_isTransforming && !_crouching
			&& !_isDashing && !_isRolling && !_isRunThrusting && !_isCharging
			&& !_isCastingSpell && !_isCastingSpell2
			&& _abilities.Has(PlayerAbilities.FlyingSword) && _sprite.SpriteFrames.HasAnimation("flying_sword_start"))
		{
			ThrowFlyingSword();
		}

		// A shadow spell found but no relic to wake it: Delfrad notices, nothing happens.
		if (Input.IsActionJustPressed("spell") && !_abilities.Has(PlayerAbilities.Spell) && HasAnyShadowSpell())
			SayThought(new[] { "PENSAR_SOMBRA_SIN_RELIQUIA" });

		if (Input.IsActionJustPressed("spell") && _abilities.Has(PlayerAbilities.Spell) && HasAnyShadowSpell() && !_isCastingSpell
			&& !_isCastingSpell2 && !_attacking && !_healing && !_isBlocking && !_isTransforming && !_crouching
			&& !_isDashing && !_isRolling && !_isRunThrusting && !_isCharging && !_isShooting)
		{
			CastSpell();
		}

		if (Input.IsActionJustPressed("spell2") && _abilities.Has(PlayerAbilities.Spell))
			CycleShadowSpell();

		if (Input.IsActionJustPressed("spell_tornado") && _abilities.Has(PlayerAbilities.TornadoSpell) && !_isCastingSpell
			&& !_isCastingSpell2 && !_attacking && !_healing && !_isBlocking && !_isTransforming && !_crouching
			&& !_isDashing && !_isRolling && !_isRunThrusting && !_isCharging && !_isShooting)
		{
			CastTornado();
		}

		if (Input.IsActionJustPressed("spell_poison") && _abilities.Has(PlayerAbilities.PoisonSpell) && !_isCastingSpell
			&& !_isCastingSpell2 && !_attacking && !_healing && !_isBlocking && !_isTransforming && !_crouching
			&& !_isDashing && !_isRolling && !_isRunThrusting && !_isCharging && !_isShooting)
		{
			CastPoisonSpit();
		}

		if (Input.IsActionJustPressed("spell_fireball") && _abilities.Has(PlayerAbilities.FireballSpell) && !_isCastingSpell
			&& !_isCastingSpell2 && !_attacking && !_healing && !_isBlocking && !_isTransforming && !_crouching
			&& !_isDashing && !_isRolling && !_isRunThrusting && !_isCharging && !_isShooting)
		{
			CastFireball();
		}

		if (Input.IsActionJustPressed("tornado_cycle") && _abilities.Has(PlayerAbilities.TornadoSpell))
			CycleTornadoVariant();

		if (Input.IsActionJustPressed("wind_shield") && _abilities.Has(PlayerAbilities.WindShield) && !_windShieldActive && !_isCastingSpell
			&& !_isCastingSpell2 && !_attacking && !_healing && !_isTransforming
			&& !_isDashing && !_isRolling && !_isRunThrusting && !_isCharging && !_isShooting)
		{
			StartWindShield();
		}

		if (Input.IsActionJustPressed("wind_hurricane") && !_isCastingSpell
			&& !_isCastingSpell2 && !_attacking && !_healing && !_isBlocking && !_isTransforming && !_crouching
			&& !_isDashing && !_isRolling && !_isRunThrusting && !_isCharging && !_isShooting)
		{
			CastHurricane();
		}
		if (BastonSummonsEnabled && Input.IsActionJustPressed("summon_cycle"))
			CycleSummon();
		if (BastonSummonsEnabled && Input.IsActionJustPressed("summon_discard"))
			DiscardSummonSlot();
		if (BastonSummonsEnabled && Input.IsActionJustPressed("summon_cast") && !_attacking && !_healing && !_isBlocking && !_isTransforming
			&& !_isDashing && !_isRolling && !_isRunThrusting && !_isCharging)
			CastShadowSummon();

		// One button uses whatever the quick slot shows: the heal flask or a consumable. Maps that hide
		// the slot (LevelBootstrap.HideQuickBar) always heal.
		if (Input.IsActionJustPressed("heal") && !_attacking && !_healing && !_isDashing && !_isRolling)
		{
			if (SaveManager.Instance.HealQuickSelected || !_quickSlotHud.Visible)
			{
				if (!Atrapado)
					UseHealFlask();
			}
			else if (!_isRunThrusting && !_isTransforming
				&& ItemDatabase.Instance.Get(SaveManager.Instance.SelectedQuickItem) is { } quickItem)
				UseConsumable(quickItem);
		}

		if (Input.IsActionJustPressed("quick_cycle"))
			SaveManager.Instance.CycleQuickSlot(1);
		else if (Input.IsActionJustPressed("quick_cycle_prev"))
			SaveManager.Instance.CycleQuickSlot(-1);

		// F only cycles the element on maps with FreeElementCycle.
		// Debounced on release rather than IsActionJustPressed: OS key-repeat while the button is
		// held sends repeated keydown events that Godot treats as fresh presses, which used to
		// re-trigger an element change mid-transform and corrupt the sprite state.
		bool quickUsePressed = Input.IsActionPressed("quick_use");
		if (!quickUsePressed)
			_quickUseKeyReleased = true;

		if (quickUsePressed && _quickUseKeyReleased && !_attacking && !_healing && !_isDashing && !_isRolling
			&& !_isRunThrusting && !_isTransforming)
		{
			_quickUseKeyReleased = false;
			if (FreeElementCycle)
				CycleElementFree();
		}

		bool equipTorchPressed = Input.IsActionPressed("equip_torch");
		if (!equipTorchPressed)
			_equipTorchKeyReleased = true;

		if (equipTorchPressed && _equipTorchKeyReleased && _abilities.Has(PlayerAbilities.Torch)
			&& !_attacking && !_isDashing && !_isRolling && !_isTransforming && !_isFireImbued)
		{
			_equipTorchKeyReleased = false;
			_torchEquipped = !_torchEquipped;
			SaveManager.Instance.SessionTorchEquipped = _torchEquipped;
			if (_torchEquipped)
				Sfx.Play(this, "World/Torch", "Light Torch");
		}

		_torchLight.Enabled = _torchEquipped && !_isFireImbued;
		_swordFireLight.Enabled = _isFireImbued;

		velocity.X += BodyPushX((float)delta);
		Velocity = velocity;
		MoveAndSlide();
		_lastVelocityX = Velocity.X;
		UpdateAnimation(delta, sprinting, velocity.X);
	}

	private float UpdateMoveSpeedX(float currentX, float direction, float speed, float delta)
	{
		_turnDustTimer = Mathf.Max(0f, _turnDustTimer - delta);
		_moveDirection = direction;
		bool wasSkidding = _turnSkidding;
		_turnSkidding = false;

		// Something else moved the player since the last frame here (dash, roll, knockback, rope...):
		// pick up from that speed, capped so none of it outlasts its own state.
		if (!Mathf.IsEqualApprox(currentX, _lastVelocityX))
			_moveSpeedX = Mathf.Clamp(currentX, -speed, speed);
		// Leaving a wall starts from still instead of first braking the speed it was blocking.
		if (IsOnWall() && _moveSpeedX * GetWallNormal().X < 0f && direction * GetWallNormal().X >= 0f)
			_moveSpeedX = 0f;

		if (_isBackstabbing || IsSnared)
			return _moveSpeedX = 0f;

		float target = direction * speed;
		float easeTime;
		if (!IsOnFloor())
		{
			easeTime = _attacking && !_isCharging ? AirAttackBrakeTime : 0f;
		}
		else if (direction == 0f)
		{
			easeTime = GroundBrakeTime;
		}
		else if (_moveSpeedX * direction < 0f)
		{
			easeTime = GroundTurnTime;
			bool fullSpeedTurn = Mathf.Abs(_moveSpeedX) >= Speed * TurnDustSpeedRatio;
			_turnSkidding = wasSkidding || fullSpeedTurn;
			if (fullSpeedTurn && _turnDustTimer <= 0f)
			{
				_turnDustTimer = TurnDustCooldown;
				SpawnDust("jump_dust");
			}
		}
		else
		{
			easeTime = GroundAccelTime;
		}

		_moveSpeedX = easeTime <= 0f ? target : Mathf.MoveToward(_moveSpeedX, target, Speed / easeTime * delta);
		if (_moveSpeedX * direction >= 0f)
			_turnSkidding = false;
		return _moveSpeedX;
	}

	// The clips between standing and running: push-off, brake and the heel-plant of a turn. Returns
	// true while one of them owns the sprite. Frame sets without them (torch, fire) go straight to run.
	private bool PlayRunTransition(bool justLanded)
	{
		if (_attacking || TorchAnim("run") != "run" || !_sprite.SpriteFrames.HasAnimation("run_start")
			|| !_sprite.SpriteFrames.HasAnimation("run_end") || !_sprite.SpriteFrames.HasAnimation("run_turn"))
			return false;

		if (justLanded && _moveDirection == 0f && _sprite.SpriteFrames.HasAnimation("landing"))
			_sprite.Play("landing");
		string current = _sprite.Animation;
		// A landing squat isn't run over by the leftover slide, nor by input while the lag holds.
		if (current == "landing" && _sprite.IsPlaying() && (_moveDirection == 0f || _landingLagTimer > 0f))
			return true;

		if (_turnSkidding)
		{
			// Drawn mirrored on the sheet: the player already faces the new way while skidding the old.
			if (current != "run_turn")
				_sprite.Play("run_turn");
			return true;
		}

		if (_moveDirection == 0f)
		{
			bool braking = Mathf.Abs(_moveSpeedX) > 0.01f;
			if (braking && current != "run_end")
				_sprite.Play("run_end");
			return braking || (current == "run_end" && _sprite.IsPlaying());
		}

		if (current is "run_start" or "sword_draw_run")
			return _sprite.IsPlaying();
		// Setting off with the sword on the back: drawn on the move, in the time run_start would take.
		if (IsSheathedClip(current) && _sprite.SpriteFrames.HasAnimation("sword_draw_run"))
		{
			_sprite.Play("sword_draw_run");
			return true;
		}
		if (current is "idle" or "sword_draw" or "idle_wounded" or "knockdown_getup" or "run_end" or "run_turn" or "landing" or "block_end" && Mathf.Abs(_moveSpeedX) < Speed * 0.95f)
		{
			_sprite.Play("run_start");
			return true;
		}
		return false;
	}

	// Only idle/run/jump have a "_torch" sprite variant today (the rest of the moveset needs
	// both hands, so the torch is treated as dropped rather than drawn for those animations).
	private string TorchAnim(string baseAnim) => _torchEquipped && !_isFireImbued ? $"{baseAnim}_torch" : baseAnim;

	// Left alone for a while, the player puts the sword on their back; any input draws it again. It's
	// only a look: running draws it on the move and attacks or jumps cut straight in.
	[ExportGroup("Espada en la espalda")]
	// Seconds without touching anything. 0 = never.
	[Export] public float SheatheDelay = 12f;
	// Not put away with an enemy closer than this, and drawn if one comes within SheatheDrawRange.
	[Export] public float SheatheSafeRange = 450f;
	[Export] public float SheatheDrawRange = 280f;
	[ExportGroup("")]
	private float _stillTimer;
	private ulong _stillPhysicsFrame;
	private string _lastSwordClip = "";

	private static bool IsSheathedClip(string clip) => clip is "sword_sheathe" or "idle_sheathed";

	// Runs only while standing idle. True while it owns the sprite.
	private bool PlaySheathed(float delta)
	{
		string current = _sprite.Animation;
		// Anything else that took over the sprite since the last call restarts the wait.
		ulong frame = Engine.GetPhysicsFrames();
		if (frame - _stillPhysicsFrame > 1)
			_stillTimer = 0f;
		_stillPhysicsFrame = frame;

		// Not with the torch, a wounded stance or the fire blade's own sheet.
		if (SheatheDelay <= 0f || IdleAnim() != "idle" || !_sprite.SpriteFrames.HasAnimation("sword_sheathe")
			|| !_sprite.SpriteFrames.HasAnimation("idle_sheathed") || !_sprite.SpriteFrames.HasAnimation("sword_draw"))
			return false;

		bool touched = Input.IsAnythingPressed();
		_stillTimer = touched ? 0f : _stillTimer + delta;
		if (current == "sword_draw")
			return _sprite.IsPlaying();
		if (IsSheathedClip(current))
		{
			if (touched || NearestEnemyWithin(SheatheDrawRange) is not null)
				_sprite.Play("sword_draw");
			else if (current == "sword_sheathe" && !_sprite.IsPlaying())
				_sprite.Play("idle_sheathed");
			return true;
		}
		if (_stillTimer < SheatheDelay)
			return false;
		if (NearestEnemyWithin(SheatheSafeRange) is not null)
		{
			_stillTimer = Mathf.Max(SheatheDelay - 2f, 0f);
			return false;
		}
		_sprite.Play("sword_sheathe");
		return true;
	}

	// The unsheathing sound goes with whatever takes the sword off the back, not only its own clip.
	private void OnClipChangedSword()
	{
		string clip = _sprite.Animation;
		if (IsSheathedClip(_lastSwordClip) && !IsSheathedClip(clip) && !_isDead)
			Sfx.PlayIfExistsAt(this, "Combat/Sword", "Sword Unsheath");
		_lastSwordClip = clip;
	}

	private void OnClipFrameSword()
	{
		if (_sprite.Animation == "sword_sheathe" && _sprite.Frame == 6)
			Sfx.PlayIfExistsAt(this, "Combat/Sword", "Sword Sheath");
	}

	private string IdleAnim()
	{
		string idle = TorchAnim("idle");
		bool wounded = idle == "idle" && _stats.CurrentHealth <= _stats.MaxHealth * WoundedHealthFraction;
		return wounded && _sprite.SpriteFrames.HasAnimation("idle_wounded") ? "idle_wounded" : idle;
	}

	private void UpdateAnimation(double delta, bool sprinting, float velocityX = 0f, bool isLadderClimbing = false, bool isWallClimbing = false)
	{
		// Only the ladder-idle case below ever changes this away from 1 — reset it up front so
		// that pause doesn't leak into whatever animation plays next after leaving the ladder.
		_sprite.SpeedScale = 1f;

		bool onFloor = IsOnFloor();
		bool justLanded = _wasAirborne && onFloor;
		_wasAirborne = !onFloor;
		if (!onFloor)
			_peakFallSpeed = Mathf.Max(_peakFallSpeed, Velocity.Y);
		if (justLanded)
		{
			SpawnDust("land_dust");
			// The pound attack has its own slam landing; don't stack a second impact on it.
			if (_peakFallSpeed >= HeavyLandingSpeed && !_isPounding)
				HeavyLanding();
		}
		if (onFloor)
			_peakFallSpeed = 0f;

		// Surface swimming: treading water when still, stroking when moving, its own hit flinch.
		// Sheets without swim clips fall through to the regular air animations as before.
		if (_isSwimming && _sprite.SpriteFrames.HasAnimation("swim_idle"))
		{
			string swimAnim = Mathf.Abs(velocityX) > 1f && _sprite.SpriteFrames.HasAnimation("swim") ? "swim" : "swim_idle";
			if (_knockbackTimer > 0f && _sprite.SpriteFrames.HasAnimation("swim_hit"))
				swimAnim = "swim_hit";
			if (_sprite.Animation != swimAnim)
				_sprite.Play(swimAnim);
			return;
		}

		if (_knockdown != KnockdownPhase.None)
		{
			PlayKnockdownClip(onFloor);
			return;
		}

		if (_knockbackTimer > 0f)
		{
			_sprite.Play(_hurtAirborne && _sprite.SpriteFrames.HasAnimation("air_hurt") ? "air_hurt" : "hurt");
			return;
		}

		if (_healing)
		{
			if (_sprite.Animation != "heal")
				_sprite.Play("heal");
			return;
		}

		if (_isTransforming)
		{
			string transformAnim = _isFireImbued && _sprite.SpriteFrames.HasAnimation("transformation_out") ? "transformation_out" : "transformation";
			if (_sprite.Animation != transformAnim)
				_sprite.Play(transformAnim);
			return;
		}

		if (_isShooting)
		{
			if (_shootAnimation is not null && _sprite.Animation != _shootAnimation)
				_sprite.Play(_shootAnimation);
			return;
		}

		if (_isBackDashing)
		{
			if (_sprite.Animation != BackDashAnimation)
				_sprite.Play(BackDashAnimation);
			return;
		}

		if (_isCastingSpell)
		{
			if (_sprite.Animation != "spell")
				_sprite.Play("spell");
			return;
		}

		if (_isCastingSpell2)
		{
			if (_sprite.Animation != "spell2")
				_sprite.Play("spell2");
			return;
		}

		if (isLadderClimbing && _isLadderAttacking)
		{
			if (_sprite.Animation != "ladder_attack")
				_sprite.Play("ladder_attack");
			return;
		}

		if (isLadderClimbing)
		{
			// Seen from behind, Kratos-style, so it matches "ladder_attack": climb_up going up or down,
			// climb_side shuffling sideways, climb_idle holding still. Older frame sets without them
			// keep the side-view ladder clip, frozen on its grip pose when not moving.
			bool movingY = Mathf.Abs(Velocity.Y) > 0.01f;
			bool movingX = Mathf.Abs(velocityX) > 0.01f;
			// Side-on ladder: the pack's side-view climb (frozen on its grip pose when still, below).
			string climbAnim = _ladder is { DeCostado: true } && _sprite.SpriteFrames.HasAnimation("trepar_costado") ? "trepar_costado"
				: _ladder is { DeCostado: true } || !_sprite.SpriteFrames.HasAnimation("climb_up") ? "ladder_climb"
				: movingY ? "climb_up"
				: movingX ? "climb_side"
				: "climb_idle";
			if (_sprite.Animation != climbAnim)
				_sprite.Play(climbAnim);
			bool freezesWhenStill = climbAnim is "ladder_climb" or "trepar_costado";
			_sprite.SpeedScale = !freezesWhenStill || movingX || movingY ? 1f : 0f;
			// Going down runs the climb backwards instead of climbing up in place.
			if (climbAnim is "climb_up" or "trepar_costado" && Velocity.Y > 0f)
				_sprite.SpeedScale = -1f;

			_walkPhase += Mathf.Abs(Velocity.Y) * (float)delta * 0.3f;
			float climbSwing = Mathf.Sin(_walkPhase) * 15f;
			_legLeft.RotationDegrees = climbSwing;
			_legRight.RotationDegrees = -climbSwing;
			_armLeft.RotationDegrees = -climbSwing;
			_armRight.RotationDegrees = climbSwing;
			return;
		}

		if (isWallClimbing)
		{
			if (_sprite.Animation != "wall_hang")
				_sprite.Play("wall_hang");
			return;
		}

		if (_attacking)
		{
			if (_sprite.Animation != _currentAttackAnimation)
				_sprite.Play(_currentAttackAnimation);
		}
		else if (_isDashing)
		{
			_sprite.Play("dash");
			_legLeft.RotationDegrees = -10f;
			_legRight.RotationDegrees = -14f;
			_armLeft.RotationDegrees = -30f;
			_armRight.RotationDegrees = -30f;
			return;
		}
		else if (_isRolling)
		{
			_sprite.Play("roll");
			_legLeft.RotationDegrees = -10f;
			_legRight.RotationDegrees = -14f;
			_armLeft.RotationDegrees = -30f;
			_armRight.RotationDegrees = -30f;
			return;
		}
		else if (_jumpSquatTimer > 0f)
		{
			if (_sprite.Animation != "jump_squat")
				_sprite.Play("jump_squat");
			return;
		}
		else if (!onFloor && _isBlocking)
		{
			// Air parry: the guard pose flashes for the parry window, then back to the air clips.
			if (_sprite.Animation != "idle_block")
				_sprite.Play("idle_block");
			return;
		}
		else if (!onFloor)
		{
			// Air sequence is jump (rising) -> jump_to_fall (once, at the apex) -> fall (loop).
			// Torch variants only exist for the rising clip, so with a torch the jump clip is
			// held for the whole airtime rather than swapping to the torchless fall.
			bool torchHeld = TorchAnim("jump") != "jump";
			if (Velocity.Y < 0f || torchHeld)
				_sprite.Play(_isDoubleJumping ? TorchAnim("double_jump") : TorchAnim("jump"));
			else if (_sprite.Animation == "fall" || (_sprite.Animation == "jump_to_fall" && !_sprite.IsPlaying()))
				_sprite.Play("fall");
			else if (_sprite.Animation != "jump_to_fall")
				_sprite.Play("jump_to_fall");
			_legLeft.RotationDegrees = JumpLegAngleDeg;
			_legRight.RotationDegrees = JumpLegAngleDeg * 0.6f;
			_armLeft.RotationDegrees = -JumpArmAngleDeg;
			_armRight.RotationDegrees = JumpArmAngleDeg;
			return;
		}
		else if (_crouching)
		{
			// Crouching is Sigilo: the sneak walk while moving, the sheet's own compact crouch while
			// still (the walk's first frame is a wide lunge that read as deformed when held).
			bool sneaking = Mathf.Abs(velocityX) > 0.01f && _sprite.SpriteFrames.HasAnimation("sigilo");
			string crouchAnim = sneaking ? "sigilo" : "crouch";
			if (_sprite.Animation != crouchAnim)
			{
				// Already low (stopping, or after a crouched swing): skip getting down again.
				bool alreadyLow = _sprite.Animation == "sigilo" || _sprite.Animation == "crouch_attack";
				_sprite.Play(crouchAnim, sneaking ? 1f : CrouchDownSpeed);
				if (!sneaking && alreadyLow)
					_sprite.Frame = _sprite.SpriteFrames.GetFrameCount("crouch") - 1;
			}
			_sprite.SpeedScale = 1f;
			return;
		}
		else if (_isBlocking)
		{
			// Raise the guard with block_start (when the sheet has it), then hold idle_block — in the
			// current pose's version of both (see ParryPoseChainWindow).
			string blockStart = ParryPoseAnim("block_start");
			string idleBlock = ParryPoseAnim("idle_block");
			if (_sprite.Animation == blockStart)
			{
				if (!_sprite.IsPlaying())
					_sprite.Play(idleBlock);
			}
			else if (_sprite.Animation != idleBlock)
			{
				_sprite.Play(_sprite.SpriteFrames.HasAnimation(blockStart) ? blockStart : idleBlock);
			}
			return;
		}

		if (PlayRunTransition(justLanded))
			return;

		float speedRatio = Mathf.Abs(velocityX) / Speed;

		// Lowering the guard: block_end plays once when standing still; moving or attacking cuts it.
		if (!_attacking && speedRatio < 0.05f)
		{
			if ((_sprite.Animation == "idle_block" || _sprite.Animation == "block_start") && _sprite.SpriteFrames.HasAnimation("block_end"))
				_sprite.Play("block_end");
			if (_sprite.Animation == "block_end" && _sprite.IsPlaying())
				return;
		}
		if (speedRatio < 0.05f)
		{
			if (!_attacking)
			{
				// Standing still on touchdown plays the landing squat once before idle; moving
				// or attacking cuts it. Skipped for sheets without a "landing" clip.
				if (justLanded && TorchAnim("idle") == "idle" && _sprite.SpriteFrames.HasAnimation("landing"))
					_sprite.Play("landing");
				if ((_sprite.Animation != "landing" || !_sprite.IsPlaying()) && !PlaySheathed((float)delta))
					_sprite.Play(IdleAnim());
			}

			float t = (float)delta * 10f;
			_legLeft.RotationDegrees = Mathf.Lerp(_legLeft.RotationDegrees, 0f, t);
			_legRight.RotationDegrees = Mathf.Lerp(_legRight.RotationDegrees, 0f, t);
			_armLeft.RotationDegrees = Mathf.Lerp(_armLeft.RotationDegrees, 0f, t);
			_armRight.RotationDegrees = Mathf.Lerp(_armRight.RotationDegrees, 0f, t);
			_walkPhase = 0f;
			return;
		}

		if (!_attacking)
		{
			_sprite.Play(TorchAnim("run"));
			_sprite.SpeedScale = Mathf.Max(Mathf.Abs(_moveSpeedX) / Speed, RunAnimMinScale);
			UpdateRunSteps(sprinting);
		}

		float amplitude = sprinting ? RunSwingAmplitudeDeg : WalkSwingAmplitudeDeg;
		float cycleSpeed = WalkCycleSpeed * (sprinting ? 1.6f : 1f) * Mathf.Max(speedRatio, 0.3f);
		_walkPhase += cycleSpeed * (float)delta;

		float swing = Mathf.Sin(_walkPhase) * amplitude;
		_legLeft.RotationDegrees = swing;
		_legRight.RotationDegrees = -swing;
		_armLeft.RotationDegrees = -swing * 0.7f;
		_armRight.RotationDegrees = swing * 0.7f;
	}

	private void UpdateRunSteps(bool sprinting)
	{
		int frame = _sprite.Frame;
		if (frame == _lastRunFrame)
			return;
		_lastRunFrame = frame;
		if (System.Array.IndexOf(RunStepFrames, frame) < 0)
			return;
		Sfx.Play(this, "Footsteps/Dirt", "Dirt Walk");
		if (sprinting)
			SpawnDust("step_dust", StepDustForward);
	}

	private void UpdateCrouch()
	{
		bool holdingCrouch = Input.IsActionPressed("move_down");
		// Once crouched, only releasing the key stands you back up — we don't re-check
		// IsOnFloor() every frame here, since a one-frame floor-detection blip (e.g. right
		// after swapping collision shapes) would otherwise pop you back up and down.
		bool wantsCrouch = _crouching ? holdingCrouch : holdingCrouch && IsOnFloor();
		if (wantsCrouch == _crouching)
			return;

		_crouching = wantsCrouch;
		_standCollision.Disabled = _crouching;
		_crouchCollision.Disabled = !_crouching;
	}

	// No held guard (decided 2026-10-13): the block button is a parry. A press opens a
	// ParryWindowDuration window, on the ground or in the air; holding it does nothing more. A
	// window that ends without parrying anything locks the button for ParryMissRecovery (so it
	// can't be mashed into a permanent guard); a successful parry can be re-pressed at once, to
	// chain the parries that stun (see Enemy.ParriesToStun). _isBlocking = window open.
	private void UpdateBlock(double delta)
	{
		float dt = (float)delta;
		if (_parryRecoveryTimer > 0f)
			_parryRecoveryTimer -= dt;

		_parryBufferTimer = Mathf.Max(0f, _parryBufferTimer - dt);
		if (_sinceParryOpened < float.MaxValue)
			_sinceParryOpened += dt;
		if (Input.IsActionJustPressed("block") && !Atrapado)
			_parryBufferTimer = ParryInputBuffer;

		// The buffer only bridges the player's own busy states (attack, roll, dash...) — a press
		// during the miss lockout is dropped, not queued, or the lockout would stop meaning anything.
		if (_parryRecoveryTimer > 0f)
			_parryBufferTimer = 0f;
		bool canParry = _abilities.Has(PlayerAbilities.Block) && !_attacking && !_healing && !_isDashing && !_isRolling
			&& !_isRunThrusting && _parryRecoveryTimer <= 0f && (_parryWindowTimer <= 0f || _parryLanded);
		if (canParry && _parryBufferTimer > 0f)
		{
			_parryBufferTimer = 0f;
			_parryWindowTimer = ParryWindowDuration;
			_parryOpenedFor = 0f;
			_parryLanded = false;
			_parryPose = _sinceParryOpened <= ParryPoseChainWindow ? (_parryPose + 1) % Mathf.Max(1, ParryPoseCount) : 0;
			_sinceParryOpened = 0f;
		}
		if (_parryWindowTimer > 0f)
			_parryOpenedFor += dt;

		if (_parryWindowTimer > 0f)
		{
			_parryWindowTimer -= dt;
			if (_parryWindowTimer <= 0f && !_parryLanded)
				_parryRecoveryTimer = ParryMissRecovery;
		}
		_isBlocking = _parryWindowTimer > 0f;
	}

	private bool TryBlockIncomingHit()
	{
		// Body contact is never parried: it lands every physics frame while touching, so each frame
		// would count as a parry — re-freezing time and re-extending the window forever (a fly
		// resting on the player locked the game). It goes through as the light contact hit instead.
		if (Metroidvania.World.Enemy.DealingContactDamage)
			return false;
		// The parry window wins over the carapace: a perfect deflect is still worth more.
		if (!_isBlocking && _carapaceHitsLeft > 0)
		{
			AbsorbWithCarapace();
			return true;
		}
		if (!_isBlocking)
		{
			if (!TryShadowGuard())
				return false;
			ReportMeleeParry();
			return true;
		}

		_blockedHitFrame = Engine.GetPhysicsFrames();
		bool perfect = IsPerfectParry();
		if (!perfect)
			_stats.PendingChipFraction = ImperfectParryChipFraction;
		OnParryLanded(perfect);
		ReportMeleeParry(perfect ? PerfectParryStunWeight : 1);
		return true;
	}

	private bool IsPerfectParry() => _parryOpenedFor <= PerfectParryWindow;

	// "block_start" -> "block_start_2" etc. for the current guard pose; falls back to the base clip
	// when the sheet doesn't have that pose.
	private string ParryPoseAnim(string baseName)
	{
		if (_parryPose == 0)
			return baseName;
		string posed = $"{baseName}_{_parryPose + 1}";
		return _sprite.SpriteFrames.HasAnimation(posed) ? posed : baseName;
	}

	// Shared by melee and projectile parries: essence, the clash, the freeze, and keeping the window
	// open long enough for the next hit of a fast string.
	private void OnParryLanded(bool perfect)
	{
		_parryLanded = true;
		VoiceBark("Parry", ParryVoiceChance);
		// Dry, sharp "ting + crack" (ElevenLabs takes picked by ear, 2026-12-15). Artemisa keeps the
		// old "Sword Parry" for her own deflects, so the player's parry stays the one that stands out.
		Sfx.Play(this, "Combat/Parry", "Parry", Mathf.LinearToDb(ParryVolume));
		_parryWindowTimer = Mathf.Max(_parryWindowTimer, ParryChainExtension);
		AddShadowEssence(perfect ? PerfectParryEssenceGain : ParryEssenceGain);
		// A parry pays for itself: stamina back, more for a perfect one.
		_stats.RestoreStamina(perfect ? PerfectParryStaminaGain : ParryStaminaGain);
		PlayParryFx(perfect);
		_ = HitStop(perfect ? PerfectParryHitStopDuration : ParryHitStopDuration);
		if (perfect)
			ShakeCamera(PerfectParryShake, PerfectParryShakeDuration);
	}

	public void AddShadowEssence(float amount)
	{
		_shadowEssence = Mathf.Clamp(_shadowEssence + amount, 0f, MaxShadowEssence);
		SaveManager.Instance.SessionShadowEssence = _shadowEssence;
		_essenceBar?.SetRatio(_shadowEssence / MaxShadowEssence);
	}

	private bool TrySpendShadowEssence(float amount)
	{
		if (InfiniteShadowEssence)
		{
			AddShadowEssence(MaxShadowEssence);
			return true;
		}
		if (_shadowEssence < amount)
			return false;
		AddShadowEssence(-amount);
		return true;
	}

	// Asked by enemy projectiles on contact (see ProjectileReflect): true inside the parry window,
	// in which case the projectile mirrors back instead of hitting.
	public bool TryParryProjectile()
	{
		if (!_isBlocking)
			return TryShadowGuard();
		// A reflected projectile never chips: it's mirrored back whole.
		OnParryLanded(IsPerfectParry());
		return true;
	}

	// The clash replaces the old ParryFlash sprite + lingering bubble (user call, 2026-10-21): a
	// procedural burst at the blade, essence motes flying into the player, and sparks out front.
	private void PlayParryFx(bool perfect)
	{
		Vector2 facing = _facingRight ? Vector2.Right : Vector2.Left;
		Vector2 contact = GlobalPosition + new Vector2(facing.X * 18f, -14f);
		ParryClash.SpawnAt(this, contact, facing, perfect, this);
		HitSparks.SpawnAt(this, contact, facing, perfect ? 1.8f : 0.8f);
	}

	// Blooms in, holds, then fades out — a lingering energy shield rather than a single-frame
	// flash (see ParryFlash for that instead). Killing any tween already running on _parryBubble
	// first means mashing parries in quick succession restarts the bloom cleanly instead of two
	// tweens fighting over the same modulate alpha.
	private void ShowParryBubble()
	{
		_parryBubbleTween?.Kill();
		_parryBubble.Visible = true;
		_parryBubble.Modulate = new Color(1f, 1f, 1f, 0f);

		_parryBubbleTween = GetTree().CreateTween();
		_parryBubbleTween.TweenProperty(_parryBubble, "modulate:a", 1f, ParryBubbleFadeIn);
		_parryBubbleTween.TweenInterval(ParryBubbleHold);
		_parryBubbleTween.TweenProperty(_parryBubble, "modulate:a", 0f, ParryBubbleFadeOut);
		_parryBubbleTween.TweenCallback(Callable.From(() => _parryBubble.Visible = false));
	}

	// Al aparecer en un lugar nuevo (cargar partida, descansar en la hoguera, entrar por una
	// transición): la cámara salta ya encuadrada, sin el paneo de suavizado ni el offset vertical
	// acomodándose de a poco. ForceUpdateScroll porque descansar recarga la escena con el árbol en
	// pausa (RestScreen), y en pausa la Camera2D no actualiza su vista hasta despausar: sin esto, al
	// aclarar se veía la vista vieja y después la cámara corría hasta el jugador.
	public void EncuadrarCamara()
	{
		_lookOffset = new Vector2(0f, BaseCameraOffsetY + ProfileCameraOffsetY);
		_camera.ResetSmoothing();
		_camera.Offset = _lookOffset;
		_camera.ForceUpdateScroll();
	}

	private void UpdateCameraLook(double delta)
	{
		bool lookingUp = Input.IsActionPressed("move_up");
		float targetY = BaseCameraOffsetY + ProfileCameraOffsetY + (lookingUp ? LookUpOffset : _crouching ? LookDownOffset : 0f);

		Vector2 targetOffset = new Vector2(0, targetY + _bossFramingOffsetY);
		// Cutscene framing: pan part of the way toward the focus point so both stay in shot.
		// Centred on the subjects, without the gameplay's upward look-ahead: with the letterbox and the
		// dialogue box at the bottom, that framing pushed the characters under the box.
		// Measured from where the limits actually put the camera (Camera2D clamps its position first and
		// adds the offset after): near a map edge, an offset from the unclamped position overshot the
		// shot by the clamp and pushed the player off-screen.
		if (_cutsceneHold && _cutsceneFocus is Vector2 focus)
			targetOffset = GlobalPosition.Lerp(focus, Mathf.Min(_cutsceneFocusWeight, 1f)) - LimitedCameraCenter()
				+ new Vector2(0f, CutsceneFramingOffsetY);
		// Tracked separately from _camera.Offset so Shake() can add a jitter on top of it each
		// frame without that jitter itself getting lerped-toward next frame (which would just
		// smooth the shake away to nothing).
		_lookOffset = _lookOffset.Lerp(targetOffset, (float)delta * LookSmoothSpeed);
		_camera.Offset = ClampOffsetToLimits(_lookOffset + GetShakeOffset(delta) + GetMareoOffset(delta));

		float targetHeadAngle = lookingUp ? HeadLookUpAngle : 0f;
		_head.RotationDegrees = Mathf.Lerp(_head.RotationDegrees, targetHeadAngle, (float)delta * LookSmoothSpeed);

		UpdateBossZoom(delta);
	}

	// Camera2D applies Offset AFTER clamping to its Limit*, so looking up/down or a shake near a map
	// edge used to show past the background. Keeps the offsetted view inside the limits. The
	// smoothed (pre-offset) view still moves a bit between here and the render, but always somewhere
	// between where it is now and its limited target — so the offset is clamped to the room that's
	// left at BOTH ends, which covers any point in between.
	private Vector2 ClampOffsetToLimits(Vector2 offset)
	{
		Vector2 halfView = GetViewportRect().Size / _camera.Zoom / 2f;
		Vector2 currentCenter = _camera.GetScreenCenterPosition() - _camera.Offset;
		Vector2 targetCenter = _camera.GlobalPosition;

		// The upward framing (BaseCameraOffsetY, looking up) must never push the player off the bottom
		// of the screen — e.g. a floor painted right at the bottom of the background, where the limit
		// stops the camera from going lower. Keep the feet plus some ground in view.
		float feetY = GlobalPosition.Y + _standHalfHeight + PlayerBottomMargin;

		static float ClampAxis(float value, float current, float target, float half, int min, int max, float mustShowBelow = float.NegativeInfinity)
		{
			// Where the limited view centre can be at all (the limits clamp it into this range).
			float lowCenter = min + half;
			float highCenter = max - half;
			if (lowCenter > highCenter)
				return 0f;
			current = Mathf.Clamp(current, lowCenter, highCenter);
			target = Mathf.Clamp(target, lowCenter, highCenter);

			float low = lowCenter - Mathf.Min(current, target);
			low = Mathf.Max(low, mustShowBelow - half - Mathf.Min(current, target));
			float high = highCenter - Mathf.Max(current, target);
			// If both can't hold, the limits win: never show past the background.
			return Mathf.Min(Mathf.Max(value, low), high);
		}

		return new Vector2(
			ClampAxis(offset.X, currentCenter.X, targetCenter.X, halfView.X, _camera.LimitLeft, _camera.LimitRight),
			ClampAxis(offset.Y, currentCenter.Y, targetCenter.Y, halfView.Y, _camera.LimitTop, _camera.LimitBottom, feetY));
	}

	private Vector2 LimitedCameraCenter()
	{
		Vector2 half = GetViewportRect().Size / _camera.Zoom / 2f;
		Vector2 position = _camera.GlobalPosition;
		static float Limit(float value, float half, int min, int max) =>
			min + half > max - half ? value : Mathf.Clamp(value, min + half, max - half);
		return new Vector2(
			Limit(position.X, half.X, _camera.LimitLeft, _camera.LimitRight),
			Limit(position.Y, half.Y, _camera.LimitTop, _camera.LimitBottom));
	}

	// strength is in pixels; the shake decays linearly to 0 over duration.
	private void SyncShadowEssenceBar()
	{
		if (_essenceBar is not null && !_essenceBar.Visible)
			_essenceBar.Visible = ShowShadowEssenceBar || _abilities.Has(PlayerAbilities.Spell);
	}

	// The relic trance's "bang": the shadow essence bar appears with a violet flash.
	public void RevealShadowEssenceBar()
	{
		if (_essenceBar is null)
			return;
		_essenceBar.Visible = true;
		_essenceBar.Modulate = new Color(3f, 2f, 4f, 1f);
		_essenceBar.CreateTween().TweenProperty(_essenceBar, "modulate", Colors.White, 1.2f);
	}

	// Zoom punch on top of whatever UpdateBossZoom aims for; _golpeZoomAplicado is the factor already
	// baked into _camera.Zoom, divided back out each frame so it never compounds.
	private float _knockbackGhostTimer;
	private float _golpeZoom = 1f;
	private float _golpeZoomAplicado = 1f;
	private Tween _golpeZoomTween;

	public void GolpeFuerte()
	{
		_ = HitStop(GolpeFuerteFreeze);
		Sfx.PlayAt(this, HurtImpactCategory, HurtImpactKey, 1200f, GolpeFuerteVolumenDb);
		Sfx.PlayAt(this, GolpeFuerteGraveCategory, GolpeFuerteGraveKey, 1200f, GolpeFuerteGraveVolumenDb);
		_golpeZoomTween?.Kill();
		// Ignores TimeScale: the zoom has to move during the freeze itself.
		_golpeZoomTween = CreateTween().SetIgnoreTimeScale();
		var fijar = Callable.From<float>(v => _golpeZoom = v);
		_golpeZoomTween.TweenMethod(fijar, _golpeZoom, GolpeFuerteZoom, GolpeFuerteZoomEntrada)
			.SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
		_golpeZoomTween.TweenMethod(fijar, GolpeFuerteZoom, 1f, GolpeFuerteZoomSalida)
			.SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
	}

	public void ShakeCamera(float strength, float duration)
	{
		_shakeStrength = strength;
		_shakeDuration = Mathf.Max(0.0001f, duration);
		_shakeTimer = duration;
	}

	// Mareo (the trance mushroom): for a while the camera drifts in a slow lazy loop and tilts side
	// to side, fading in and out. Eating another one restarts it.
	[ExportGroup("Mareo")]
	[Export] public float MareoAmplitud = 12f;
	[Export] public float MareoInclinacion = 0.04f;
	[Export] public float MareoVelocidad = 1.4f;
	[Export] public float MareoFundido = 1.2f;
	// The screen's colours cycle in rainbow bands on top of the sway (MareoHongo.gdshader), under
	// the HUD. 0 = no colours.
	[Export(PropertyHint.Range, "0,1")] public float MareoColores = 0.85f;
	[ExportGroup("")]
	private float _mareoTotal;
	private float _mareoRestante;
	private float _mareoFase;
	private CanvasLayer _mareoCapa;
	private ShaderMaterial _mareoMaterial;

	public void Marear(float segundos)
	{
		_mareoTotal = Mathf.Max(segundos, 0.01f);
		_mareoRestante = segundos;
		_camera.IgnoreRotation = false;
		if (MareoColores <= 0f || _mareoCapa is not null)
			return;
		_mareoMaterial = new ShaderMaterial { Shader = GD.Load<Shader>("res://resources/shaders/MareoHongo.gdshader") };
		_mareoCapa = new CanvasLayer { Name = "MareoColores", Layer = 2 };
		var rect = new ColorRect { Material = _mareoMaterial, MouseFilter = Control.MouseFilterEnum.Ignore };
		rect.SetAnchorsPreset(Control.LayoutPreset.FullRect);
		_mareoCapa.AddChild(rect);
		AddChild(_mareoCapa);
	}

	private void FijarColoresMareo(float fuerza)
	{
		if (_mareoCapa is null)
			return;
		_mareoMaterial.SetShaderParameter("fuerza", fuerza * MareoColores);
		_mareoCapa.Visible = fuerza > 0f;
	}

	private Vector2 GetMareoOffset(double delta)
	{
		if (_mareoRestante <= 0f)
			return Vector2.Zero;
		float dt = (float)delta;
		_mareoRestante -= dt;
		_mareoFase += dt * MareoVelocidad * Mathf.Tau;
		float transcurrido = _mareoTotal - _mareoRestante;
		float fuerza = Mathf.Clamp(Mathf.Min(transcurrido, _mareoRestante) / MareoFundido, 0f, 1f);
		if (_mareoRestante <= 0f)
		{
			_camera.Rotation = 0f;
			_camera.IgnoreRotation = true;
			FijarColoresMareo(0f);
			return Vector2.Zero;
		}
		FijarColoresMareo(fuerza);
		_camera.Rotation = Mathf.Sin(_mareoFase * 0.5f) * MareoInclinacion * fuerza;
		return new Vector2(Mathf.Sin(_mareoFase * 0.5f), Mathf.Sin(_mareoFase)) * MareoAmplitud * fuerza;
	}

	private Vector2 GetShakeOffset(double delta)
	{
		if (_shakeTimer <= 0f)
			return Vector2.Zero;

		_shakeTimer -= (float)delta;
		float t = Mathf.Clamp(_shakeTimer / _shakeDuration, 0f, 1f);
		float strength = _shakeStrength * t;
		return new Vector2(
			(float)GD.RandRange(-1.0, 1.0) * strength,
			(float)GD.RandRange(-1.0, 1.0) * strength);
	}

	private void UpdateBossZoom(double delta)
	{
		float targetZoom = ProfileZoom;

		Godot.Collections.Array<Node> bosses = GetTree().GetNodesInGroup("boss");
		Enemy bossEnemy = bosses.Count == 1 ? bosses[0] as Enemy : null;

		// A boss sitting in the group from scene load isn't an active encounter yet — wait for the
		// same PlayerDetected flip CaveCollapseOverlay reacts to, then latch it (instead of
		// re-checking PlayerDetected live) so the bar doesn't blink off if the fight carries the
		// player back out of DetectionRange for a moment.
		if (bossEnemy != _trackedBossEnemy)
		{
			_trackedBossEnemy = bossEnemy;
			_bossEncounterActive = false;
		}

		if (bossEnemy is not null && bossEnemy.PlayerDetected)
			_bossEncounterActive = true;

		Node2D boss = _bossEncounterActive ? bossEnemy : null;

		if (boss != _trackedBoss)
			TrackBoss(boss);

		float framingOffsetY = 0f;
		if (boss is not null)
		{
			float distance = GlobalPosition.DistanceTo(boss.GlobalPosition);
			float t = Mathf.Clamp(distance / BossZoomDistance, 0f, 1f);
			targetZoom = ProfileZoom * Mathf.Lerp(BossZoomInMultiplier, 1f, t);

			// Boss high above (e.g. MushroomBoss's scarlet-flower leap): shift the camera up halfway
			// toward it and pull back just enough to keep both in frame, instead of losing it off the top.
			float above = GlobalPosition.Y - boss.GlobalPosition.Y;
			if (above > BossFramingThreshold)
			{
				framingOffsetY = -above * 0.5f;
				float halfViewHeight = GetViewportRect().Size.Y * 0.5f;
				float requiredZoom = halfViewHeight / (above * 0.5f + BossFramingMargin);
				targetZoom = Mathf.Min(targetZoom, Mathf.Max(requiredZoom, BossFramingMinZoom));
			}
		}
		_bossFramingOffsetY = Mathf.Lerp(_bossFramingOffsetY, framingOffsetY, (float)delta * ZoomSmoothSpeed);

		// Cutscene close-up (e.g. a boss waking up) overrides the boss framing.
		if (_cutsceneHold && _cutsceneFocus is not null)
		{
			targetZoom = ProfileZoom * _cutsceneZoom;
			_bossFramingOffsetY = Mathf.Lerp(_bossFramingOffsetY, 0f, (float)delta * ZoomSmoothSpeed);
		}
		if (_isBackstabbing)
			targetZoom *= ExecutionZoomMultiplier;
		float newZoom = Mathf.Lerp(_camera.Zoom.X / _golpeZoomAplicado, targetZoom, (float)delta * ZoomSmoothSpeed);
		_golpeZoomAplicado = _golpeZoom;
		newZoom *= _golpeZoom;
		_camera.Zoom = new Vector2(newZoom, newZoom);
	}

	// Only (re)subscribes when the tracked boss actually changes (not every frame) — the closure
	// below double-checks _trackedBoss == boss before touching the bar, so a stale subscription
	// from a since-defeated boss just quietly no-ops instead of needing an explicit unsubscribe.
	private void TrackBoss(Node2D boss)
	{
		_trackedBoss = boss;
		Stats bossStats = boss?.GetNodeOrNull<Stats>("Stats");
		if (bossStats is null)
		{
			_bossHealthBar.Close();
			_companionHealthBar?.Close();
			return;
		}

		var bossEnemy = boss as Enemy;
		_bossHealthBar.Open(bossEnemy?.BossBarStyle, bossEnemy?.BossNameKey, (float)bossStats.CurrentHealth / bossStats.MaxHealth);
		TrackCompanion(boss, (boss as IJefeConCompanero)?.Companero);
		bossStats.HealthChanged += (current, max) =>
		{
			if (_trackedBoss != boss)
				return;
			_bossHealthBar.SetRatio((float)current / max);
			if (current <= 0)
				_bossHealthBar.Close(BossBarCloseDelay);
		};
	}

	// The companion's bar: hangs just under the boss's, same style, closes when the companion dies
	// (or when the boss's fight ends, through TrackBoss above).
	private void TrackCompanion(Node2D boss, Enemy companion)
	{
		Stats companionStats = companion is not null && IsInstanceValid(companion) ? companion.Stats : null;
		if (companionStats is null || companionStats.CurrentHealth <= 0)
		{
			_companionHealthBar?.Close();
			return;
		}
		if (_companionHealthBar is null)
		{
			var scene = GD.Load<PackedScene>("res://scenes/ui/BarraVidaJefe.tscn");
			_companionHealthBar = scene.Instantiate<BossHealthBar>();
			_companionHealthBar.Name = "BossHealthBarCompanero";
			float frameHeight = _bossHealthBar.DefaultStyle?.Frame?.GetSize().Y ?? 40f;
			_companionHealthBar.TopMargin = _bossHealthBar.TopMargin + frameHeight * _bossHealthBar.BarScale + 2f;
			_companionHealthBar.BarScale = _bossHealthBar.BarScale * 0.8f;
			_companionHealthBar.Visible = false;
			_bossHealthBar.GetParent().AddChild(_companionHealthBar);
		}
		_companionHealthBar.Open(companion.BossBarStyle, companion.BossNameKey, (float)companionStats.CurrentHealth / companionStats.MaxHealth);
		companionStats.HealthChanged += (current, max) =>
		{
			if (_trackedBoss != boss || !IsInstanceValid(_companionHealthBar))
				return;
			_companionHealthBar.SetRatio((float)current / max);
			if (current <= 0)
				_companionHealthBar.Close(BossBarCloseDelay);
		};
	}

	private async void StartDash()
	{
		if (!_stats.TrySpendStamina(DashStaminaCost))
			return;

		CancelAttackRecovery();
		_isDashing = true;
		_canDash = false;
		_dashDirection = _facingRight ? 1f : -1f;
		GrantDodgeIframes(DashIframeDuration);
		RunDashGhosts();

		await ToSignal(GetTree().CreateTimer(DashDuration), SceneTreeTimer.SignalName.Timeout);
		_isDashing = false;

		float remainingIframeTime = Mathf.Max(0f, DashIframeDuration - DashDuration);
		if (remainingIframeTime > 0f)
			await ToSignal(GetTree().CreateTimer(remainingIframeTime), SceneTreeTimer.SignalName.Timeout);

		await ToSignal(GetTree().CreateTimer(DashCooldown), SceneTreeTimer.SignalName.Timeout);
		_canDash = true;
	}

	// Neon afterimages while dashing: every DashGhostInterval a copy of the current frame is left
	// behind in the world, additive-tinted in the same colour as the sword trails (blue, or orange
	// while fire-imbued), fading out over DashGhostLifetime. Plain Sprite2Ds parented to the scene
	// (not the player) so they stay where they were dropped.
	private async void RunDashGhosts()
	{
		while (_isDashing && IsInstanceValid(this))
		{
			SpawnGhost(DashGhostAlpha, DashGhostIntensity, DashGhostLifetime);
			await ToSignal(GetTree().CreateTimer(DashGhostInterval), SceneTreeTimer.SignalName.Timeout);
		}
	}

	// Subtler version of the dash ghosts for the rising part of a jump (and double jump). Ends
	// at the apex, on landing, or when a dash takes over with its own brighter ghosts. The run id
	// stops a double jump from stacking a second loop on top of the first.
	private async void RunJumpGhosts()
	{
		int runId = ++_jumpGhostRunId;
		await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
		while (IsInstanceValid(this) && runId == _jumpGhostRunId && Velocity.Y < 0f && !IsOnFloor() && !_isDashing)
		{
			SpawnGhost(JumpGhostAlpha, JumpGhostIntensity, JumpGhostLifetime);
			await ToSignal(GetTree().CreateTimer(JumpGhostInterval), SceneTreeTimer.SignalName.Timeout);
		}
	}

	private void LaunchJump(ref Vector2 velocity)
	{
		if (IsOnFloor())
			SpawnDust("jump_dust");
		velocity.Y = JumpVelocity;
		// _jumpCount still holds its pre-increment value here, so >=1 means this is the second
		// (double) jump about to happen.
		bool isDoubleJump = !_infiniteJumpDebug && _jumpCount >= 1;
		VoiceBark(isDoubleJump ? "DobleSalto" : "Salto");
		if (!_infiniteJumpDebug)
		{
			_jumpCount++;
			_isDoubleJumping = _jumpCount >= 2;
		}
		RunJumpGhosts();
		_jumpRising = true;
	}

	private void HeavyLanding()
	{
		ShakeCamera(HeavyLandingShake, HeavyLandingShakeDuration);
		_landingLagTimer = HeavyLandingLag;
		// The planted beat zeroes input, but this frame's movement already ran — kick the squat
		// off here so it shows even when touching down mid-run.
		if (!_attacking && TorchAnim("idle") == "idle" && _sprite.SpriteFrames.HasAnimation("landing"))
			_sprite.Play("landing");
	}

	// One-shot dust at the feet, left in the world (not parented to the player) so it stays put
	// while the player moves off. Sized like the character sprite so the pixel scale matches.
	private void SpawnDust(string animation, float forward = 0f)
	{
		if (DustFrames is null || !DustFrames.HasAnimation(animation) || GetTree().CurrentScene is not Node scene)
			return;

		Texture2D first = DustFrames.GetFrameTexture(animation, 0);
		var dust = new AnimatedSprite2D
		{
			SpriteFrames = DustFrames,
			Offset = new Vector2(0f, -first.GetHeight() / 2f),
			Scale = new Vector2(Mathf.Abs(_sprite.Scale.X), _sprite.Scale.Y),
			FlipH = !_facingRight,
			ZIndex = ZIndex,
		};
		scene.AddChild(dust);
		dust.GlobalPosition = GlobalPosition + new Vector2(_facingRight ? forward : -forward, _standHalfHeight);
		dust.AnimationFinished += dust.QueueFree;
		dust.Play(animation);
	}

	private void SpawnGhost(float alpha, float intensity, float lifetime, Color? tintOverride = null)
	{
		Texture2D frame = _sprite.SpriteFrames?.GetFrameTexture(_sprite.Animation, _sprite.Frame);
		if (frame is null || GetTree().CurrentScene is not Node scene)
			return;

		Color tint = tintOverride ?? ElementGhostColor();
		// Solid neon silhouette (the frame's alpha filled with the tint, additive) — tinting the
		// sprite's own colours instead left the mostly dark character nearly invisible.
		var material = NeonSilhouette.CreateMaterial(tint, intensity);
		var ghost = new Sprite2D
		{
			Texture = frame,
			Centered = _sprite.Centered,
			Offset = _sprite.Offset,
			FlipH = _sprite.FlipH,
			Material = material,
			Modulate = new Color(1f, 1f, 1f, alpha),
			ZIndex = ZIndex - 1,
		};
		scene.AddChild(ghost);
		ghost.GlobalTransform = _sprite.GlobalTransform;

		Tween fade = ghost.CreateTween();
		// Ease-in: stays bright most of its life, then drops off — a linear fade read as dim navy.
		fade.TweenProperty(ghost, "modulate:a", 0f, lifetime).SetEase(Tween.EaseType.In).SetTrans(Tween.TransitionType.Quad);
		fade.TweenCallback(Callable.From(ghost.QueueFree));
	}

	private async void StartRoll()
	{
		if (!_stats.TrySpendStamina(RollStaminaCost))
			return;

		VoiceBark("Rodar", RollVoiceChance);
		CancelAttackRecovery();
		_isRolling = true;
		_canRoll = false;
		_rollDirection = _facingRight ? 1f : -1f;
		GrantDodgeIframes(RollIframeDuration);

		// Rolling through an enemy always lands behind it: while overlapping one near the end of
		// the i-frames, they're topped up, and the roll carries on past RollDuration until clear
		// (capped by RollPassThroughMaxExtra) instead of stopping inside its contact damage.
		float elapsed = 0f;
		while (IsInstanceValid(this))
		{
			bool overlapping = OverlapsEnemyContact();
			if (elapsed >= RollDuration && (!overlapping || elapsed >= RollDuration + RollPassThroughMaxExtra))
				break;
			if (overlapping && elapsed + RollPassThroughIframeTopUp > RollIframeDuration)
				GrantDodgeIframes(RollPassThroughIframeTopUp);
			await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
			elapsed += (float)GetPhysicsProcessDeltaTime();
		}
		_isRolling = false;

		await ToSignal(GetTree().CreateTimer(RollCooldown), SceneTreeTimer.SignalName.Timeout);
		_canRoll = true;
	}

	// Built in code from a one-row sheet of BackstabFrameWidth-wide cells, so it also lands in the
	// fire-imbued frames without hand-editing both SpriteFrames resources.
	private void AddSheetAnimation(SpriteFrames frames, string animation, Texture2D sheet, float fps)
	{
		if (frames is null || sheet is null || frames.HasAnimation(animation))
			return;
		frames.AddAnimation(animation);
		frames.SetAnimationLoop(animation, false);
		frames.SetAnimationSpeed(animation, fps);
		int height = sheet.GetHeight();
		for (int x = 0; x + BackstabFrameWidth <= sheet.GetWidth(); x += BackstabFrameWidth)
			frames.AddFrame(animation, new AtlasTexture { Atlas = sheet, Region = new Rect2(x, 0, BackstabFrameWidth, height) });
	}

	// The closest enemy right in front of the player that can be executed: a stunned one from any
	// side (ExecuteGround), or a Backstabbable one facing away (ExecuteDirect). False = no target,
	// the normal attack goes ahead.
	private bool TryBackstab()
	{
		if (!IsOnFloor())
			return false;
		float facing = _facingRight ? 1f : -1f;
		Metroidvania.World.Enemy target = null;
		float closest = BackstabRange;
		foreach (Node node in GetTree().GetNodesInGroup("enemy"))
		{
			if (node is not Metroidvania.World.Enemy enemy)
				continue;
			bool executable = enemy.IsStunned
				? enemy.CanBeExecuted
				: enemy.CanBeBackstabbed && enemy.IsFacingRight == _facingRight;
			if (!executable)
				continue;
			float ahead = (enemy.GlobalPosition.X - GlobalPosition.X) * facing;
			if (ahead <= 0f || ahead > closest || Mathf.Abs(enemy.GlobalPosition.Y - GlobalPosition.Y) > BackstabMaxHeightDiff)
				continue;
			target = enemy;
			closest = ahead;
		}
		if (target is null)
			return false;
		bool riposte = target.IsStunned;
		string animation = riposte ? RiposteAnimation : BackstabAnimation;
		if (!_sprite.SpriteFrames.HasAnimation(animation))
			return false;
		Execute(target, animation, riposte ? RiposteStabFrame : BackstabStabFrame);
		return true;
	}

	private async void Execute(Metroidvania.World.Enemy enemy, string animation, int stabFrame)
	{
		_isBackstabbing = true;
		_attacking = true;
		_currentAttackAnimation = animation;
		float facing = _facingRight ? 1f : -1f;
		GlobalPosition = new Vector2(enemy.GlobalPosition.X - facing * BackstabStandOff, GlobalPosition.Y);
		Velocity = Vector2.Zero;
		enemy.HoldForExecution(true);
		bool holding = true;
		int frameCount = _sprite.SpriteFrames.GetFrameCount(animation);
		GrantDodgeIframes(frameCount / BackstabFps + 0.1f);
		_sprite.Play(animation);

		// Held until the blade goes in; released (and un-stunned) for the hit itself so a kill
		// runs the enemy's normal death, held again for the rest of the clip if it survives.
		while (IsInstanceValid(this) && !_isDead && _sprite.Animation == animation && _sprite.Frame < stabFrame)
			await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
		if (IsInstanceValid(enemy))
		{
			enemy.EndStun();
			enemy.HoldForExecution(false);
			holding = false;
			enemy.Stats.TakeDamage(Mathf.Max(1, Mathf.RoundToInt(_stats.AttackPower * BackstabDamageMultiplier)), ignoreInvulnerability: true);
			bool killed = enemy.Stats.CurrentHealth <= 0;
			if (!killed)
			{
				enemy.HoldForExecution(true);
				holding = true;
			}
			ExecutionImpact(enemy.GlobalPosition, new Vector2(facing, 0f), killed);
		}

		while (IsInstanceValid(this) && !_isDead && _sprite.Animation == animation && _sprite.IsPlaying())
			await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
		if (holding && IsInstanceValid(enemy))
			enemy.HoldForExecution(false);
		if (!IsInstanceValid(this))
			return;
		_isBackstabbing = false;
		_attacking = false;
	}

	// The moment the blade goes in: everything at once (sound, blood, sparks, white pop, shake),
	// then a long freeze, and on a kill a slow-motion tail like OnKillingBlow's, only deeper.
	private async void ExecutionImpact(Vector2 point, Vector2 direction, bool killed)
	{
		// Combat/Placeholder: temporary file, swap it for a licensed one before release.
		Sfx.PlayAt(this, "Combat/Placeholder", "Backstab");
		BloodEffect.SpawnAt(this, point);
		HitImpactBurst.SpawnAt(this, point, HitImpactBurst.ImpactTier.Heavy);
		HitSparks.SpawnAt(this, point, direction, ExecutionSparkIntensity);
		FlashScreen(ExecutionFlashAlpha, ExecutionFlashDuration);
		ShakeCamera(ExecutionShake, ExecutionShakeDuration);
		await HitStop(ExecutionHitStopDuration);
		if (!killed || _hitStopDepth > 0 || ExecutionSlowMoDuration <= 0f || !IsInstanceValid(this))
			return;
		Engine.TimeScale = ExecutionSlowMoScale;
		await ToSignal(GetTree().CreateTimer(ExecutionSlowMoDuration, true, false, true), SceneTreeTimer.SignalName.Timeout);
		if (_hitStopDepth == 0 && Mathf.IsEqualApprox(Engine.TimeScale, ExecutionSlowMoScale))
			Engine.TimeScale = 1.0;
	}

	// A parried melee hit counts toward stunning whoever threw it. The block doesn't know the
	// attacker (most enemies deal damage from their own code, not a shared Hitbox), so it's
	// credited to the closest enemy within melee reach — the one swinging at you up close.
	private void ReportMeleeParry(int weight = 1)
	{
		if (Metroidvania.World.Enemy.DealingContactDamage)
			return;
		Metroidvania.World.Enemy attacker = null;
		float closest = ParryStunAttributionRange;
		foreach (Node node in GetTree().GetNodesInGroup("enemy"))
		{
			if (node is not Metroidvania.World.Enemy enemy || enemy.IsQueuedForDeletion() || enemy.Stats is not { CurrentHealth: > 0 })
				continue;
			// Bosses can't be executed, but they still count parries (each boss decides what a
			// parry chain does to it); their weapons reach further, so they're credited from further.
			bool boss = enemy.IsInGroup("boss");
			if (!boss && !enemy.CanBeExecuted)
				continue;
			float distance = enemy.GlobalPosition.DistanceTo(GlobalPosition) / (boss ? BossParryAttributionScale : 1f);
			if (distance < closest)
			{
				attacker = enemy;
				closest = distance;
			}
		}
		attacker?.RegisterParried(weight);
	}

	// Horizontal drift out of any enemy body the player overlaps (player and enemies never collide
	// physically — that would mean standing on heads and getting wedged). Pushed away from each
	// enemy's center; if a wall blocks that side, the enemy is nudged the other way instead.
	private float BodyPushX(float delta)
	{
		if (BodyPushSpeed <= 0f || _isRolling || _isDashing || _knockbackTimer > 0f || _hitBlinking)
			return 0f;
		float push = 0f;
		foreach (Node node in GetTree().GetNodesInGroup("enemy"))
		{
			if (node is not Metroidvania.World.Enemy enemy || !enemy.CanBeExecuted || enemy.IsStunned
				|| enemy.GetNodeOrNull<Area2D>("ContactArea") is not { Monitoring: true } contact || !contact.OverlapsBody(this))
				continue;
			float dx = GlobalPosition.X - enemy.GlobalPosition.X;
			float side = Mathf.Abs(dx) > 1f ? Mathf.Sign(dx) : (_facingRight ? -1f : 1f);
			if (TestMove(GlobalTransform, new Vector2(side * 4f, 0f)))
				enemy.BodyNudge(-side * BodyPushSpeed * delta);
			else
				push += side * BodyPushSpeed;
		}
		return Mathf.Clamp(push, -BodyPushSpeed, BodyPushSpeed);
	}

	private bool OverlapsEnemyContact()
	{
		foreach (Node node in GetTree().GetNodesInGroup("enemy"))
		{
			if (node.GetNodeOrNull<Area2D>("ContactArea") is { Monitoring: true } contact && contact.OverlapsBody(this))
				return true;
		}
		return false;
	}

	// Shared dash/roll invulnerability window. The run id stops an earlier window from ending a
	// later one early (e.g. a roll started during the dash's trailing i-frames).
	private async void GrantDodgeIframes(float duration)
	{
		int runId = ++_dodgeIframeRunId;
		_dodgeIframesActive = true;
		_stats.ExternalInvulnerable = true;

		await ToSignal(GetTree().CreateTimer(duration), SceneTreeTimer.SignalName.Timeout);
		if (!IsInstanceValid(this) || runId != _dodgeIframeRunId)
			return;
		_dodgeIframesActive = false;
		// The wind shield keeps its own invulnerability going if it was raised mid-dodge.
		_stats.ExternalInvulnerable = _windShieldActive;
	}

	private async void StartCharging()
	{
		_isCharging = true;
		_attacking = true;
		// Sheets with a dedicated windup play charge -> charge_hold (loop); older ones fall back
		// to holding the guard pose.
		bool hasChargeAnims = _sprite.SpriteFrames.HasAnimation("charge") && _sprite.SpriteFrames.HasAnimation("charge_hold");
		_currentAttackAnimation = hasChargeAnims ? "charge" : "idle_block";

		// No effects while building up — the only cue is a red blink once the charge is ready.
		Tween readyBlink = null;
		float heldTime = 0f;
		while (Input.IsActionPressed("charged_attack"))
		{
			await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
			heldTime += (float)GetPhysicsProcessDeltaTime();
			if (_currentAttackAnimation == "charge" && _sprite.Animation == "charge" && !_sprite.IsPlaying())
				_currentAttackAnimation = "charge_hold";

			if (readyBlink is null && heldTime >= ChargedAttackDuration)
			{
				readyBlink = CreateTween().SetLoops();
				readyBlink.TweenProperty(_visual, "modulate", ChargedReadyBlinkColor, 0.1f);
				readyBlink.TweenProperty(_visual, "modulate", Colors.White, 0.1f);
			}
		}

		readyBlink?.Kill();
		_visual.Modulate = Colors.White;

		if (heldTime < ChargedAttackDuration)
		{
			// Released before finishing the charge — no attack, just drop back to normal.
			_isCharging = false;
			_attacking = false;
			return;
		}

		bool hasChargedAnim = _sprite.SpriteFrames.HasAnimation("charged_attack");
		_currentAttackAnimation = hasChargedAnim ? "charged_attack" : "attack3";

		bool hitLanded = false;
		void OnHitLanded() => hitLanded = true;
		_hitbox.HitDealt += OnHitLanded;
		PlaySwingSound();
		bool impactPlayed = false;
		void OnChargedTarget(Node2D target)
		{
			LaunchChargedTarget(target);
			if (impactPlayed)
				return;
			impactPlayed = true;
			PlayChargedImpact();
		}
		_hitbox.HitTarget += OnChargedTarget;

		_hitboxShape.Size = ChargedAttackHitboxSize;
		_hitbox.Position = new Vector2(_facingRight ? ChargedAttackReach : -ChargedAttackReach, 0);
		_hitbox.Activate(_stats, element: _currentElement, customImpactEffect: SpawnChargedImpact, damageMultiplier: ChargedDamageMultiplier);

		RunChargedNeonTrail();

		await ToSignal(GetTree().CreateTimer(AttackDuration), SceneTreeTimer.SignalName.Timeout);
		_hitbox.Deactivate();
		_hitbox.HitDealt -= OnHitLanded;
		_hitbox.HitTarget -= OnChargedTarget;

		// Sō Ryū Sen: the draw missed (whiffed or dodged) → a second, wider spin follows at once and
		// catches whoever slipped the first one. Replaces the charged clip's recovery.
		if (!hitLanded && SoRyuSenEnabled && _sprite.SpriteFrames.HasAnimation("attack2") && !_isDead)
		{
			await ToSignal(GetTree().CreateTimer(SoRyuSenDelay), SceneTreeTimer.SignalName.Timeout);
			if (!IsInstanceValid(this) || _isDead)
				return;
			await SoRyuSenFollowUp();
			_isCharging = false;
			_attacking = false;
			return;
		}

		// Let the full lunge + recover play out when the sheet has it, never shorter than the old
		// fixed 0.2s tail.
		float tail = 0.2f;
		if (hasChargedAnim)
		{
			float clipLength = _sprite.SpriteFrames.GetFrameCount("charged_attack") / (float)_sprite.SpriteFrames.GetAnimationSpeed("charged_attack");
			tail = Mathf.Max(tail, clipLength - AttackDuration);
		}
		await ToSignal(GetTree().CreateTimer(tail), SceneTreeTimer.SignalName.Timeout);
		_isCharging = false;
		_attacking = false;
	}

	// Any sword hit on a shadow-marked enemy detonates every mark on it at once. The charged draw
	// gets this too, on top of its own impact.
	private void DetonateShadowMarks(Node2D target)
	{
		if (target is not Metroidvania.World.Enemy enemy || enemy.ShadowMarks <= 0
			|| enemy.GetNodeOrNull<Stats>("Stats") is not { } targetStats)
			return;
		int marks = enemy.ConsumeShadowMarks();
		targetStats.TakeDamage(Mathf.RoundToInt(_stats.AttackPower * DetonationDamagePerMark * marks),
			ignoreInvulnerability: true, armInvulnerability: false);
		Vector2 at = enemy.GlobalPosition + new Vector2(0f, -16f);
		ShadowImpact.SpawnAt(this, at, 1.2f + 0.6f * marks);
		_ = HitStop(DetonationHitStopBase + DetonationHitStopPerMark * marks);
		ShakeCamera(DetonationShakePerMark * marks, 0.25f);
	}

	// The world goes grey and dark for a beat when a shadow is called — on real time.
	private void PulseShadowVeil()
	{
		if (ShadowVeilStrength <= 0f || GetTree().CurrentScene is not Node scene)
			return;
		var layer = new CanvasLayer { Layer = 1 };
		var material = new ShaderMaterial { Shader = GD.Load<Shader>("res://resources/shaders/ShadowCastVeil.gdshader") };
		var rect = new ColorRect { Material = material, MouseFilter = Control.MouseFilterEnum.Ignore };
		rect.SetAnchorsPreset(Control.LayoutPreset.FullRect);
		layer.AddChild(rect);
		scene.AddChild(layer);
		// TweenMethod + SetShaderParameter rather than tweening "shader_parameter/strength": that
		// property only exists once the shader compiles, which never happens without a renderer.
		var setStrength = Callable.From<float>(s => material.SetShaderParameter("strength", s));
		Tween veil = layer.CreateTween().SetIgnoreTimeScale();
		veil.TweenMethod(setStrength, 0f, ShadowVeilStrength, ShadowVeilIn);
		veil.TweenInterval(ShadowVeilHold);
		veil.TweenMethod(setStrength, ShadowVeilStrength, 0f, ShadowVeilOut);
		veil.TweenCallback(Callable.From(layer.QueueFree));
	}

	// Per target: the burst at the contact point.
	private void SpawnChargedImpact(Vector2 point)
	{
		HitImpactBurst.SpawnAt(this, point, HitImpactBurst.ImpactTier.Heavy);
		HitSparks.SpawnAt(this, point, _facingRight ? Vector2.Right : Vector2.Left, ChargedSparkIntensity);
	}

	// Once per swing, on the first contact: the world stops.
	private void PlayChargedImpact()
	{
		_ = HitStop(ChargedHitStopDuration);
		ShakeCamera(ChargedShake, ChargedShakeDuration);
		_hitRecoilDirection = _facingRight ? -1f : 1f;
		_hitRecoilTimer = ChargedRecoilDuration;
		SpawnDust("land_dust");
		FlashScreen(ChargedScreenFlashAlpha, ChargedScreenFlashDuration);
	}

	private void LaunchChargedTarget(Node2D target)
	{
		if (target is not Metroidvania.World.Enemy enemy || !enemy.BodyPushable)
			return;
		float side = Mathf.Sign(enemy.GlobalPosition.X - GlobalPosition.X);
		if (side == 0f)
			side = _facingRight ? 1f : -1f;
		enemy.Launch(new Vector2(side * ChargedLaunchVelocity.X, ChargedLaunchVelocity.Y), ChargedLaunchDuration);
	}

	// Brief full-screen white pop, on real time so the hit-stop it lands in doesn't stretch it.
	private void FlashScreen(float alpha, float duration)
	{
		if (alpha <= 0f || GetTree().CurrentScene is not Node scene)
			return;
		var layer = new CanvasLayer { Layer = 18 };
		var rect = new ColorRect { Color = new Color(1f, 1f, 1f, alpha), MouseFilter = Control.MouseFilterEnum.Ignore };
		rect.SetAnchorsPreset(Control.LayoutPreset.FullRect);
		layer.AddChild(rect);
		scene.AddChild(layer);
		Tween fade = layer.CreateTween().SetIgnoreTimeScale();
		fade.TweenProperty(rect, "color:a", 0f, duration);
		fade.TweenCallback(Callable.From(layer.QueueFree));
	}

	private async Task SoRyuSenFollowUp()
	{
		_currentAttackAnimation = "attack2";
		RunSwordSpinTrail();
		if (AttackHitboxDelay > 0f)
			await ToSignal(GetTree().CreateTimer(AttackHitboxDelay), SceneTreeTimer.SignalName.Timeout);
		if (!IsInstanceValid(this))
			return;
		_hitboxShape.Size = SoRyuSenHitboxSize;
		_hitbox.Position = new Vector2(_facingRight ? SoRyuSenReach : -SoRyuSenReach, 0f);
		_hitbox.Activate(_stats, element: _currentElement, customImpactEffect: SpawnComboImpact);
		await ToSignal(GetTree().CreateTimer(AttackDuration), SceneTreeTimer.SignalName.Timeout);
		if (!IsInstanceValid(this))
			return;
		_hitbox.Deactivate();
		SpriteFrames frames = _sprite.SpriteFrames;
		float clip = frames.GetFrameCount("attack2") / (float)frames.GetAnimationSpeed("attack2");
		float rest = clip - AttackHitboxDelay - AttackDuration;
		if (rest > 0f)
			await ToSignal(GetTree().CreateTimer(rest), SceneTreeTimer.SignalName.Timeout);
	}

	private void StartPound()
	{
		if (!_stats.TrySpendStamina(AttackStaminaCost))
			return;

		_attacking = true;
		_isPounding = true;
		_poundHitLanded = false;
		// Sheets with a real plunge (start -> loop, then a landing clip) use it; older ones fake
		// the dive by turning attack3 sideways.
		bool hasDownAttack = _sprite.SpriteFrames.HasAnimation("down_attack_start")
			&& _sprite.SpriteFrames.HasAnimation("down_attack_loop");
		_currentAttackAnimation = hasDownAttack ? "down_attack_start" : "attack3";

		_hitboxShape.Size = PoundHitboxSize;
		_hitbox.Position = new Vector2(0, PoundHitboxReach);
		_hitbox.Activate(_stats, element: _currentElement);

		if (!hasDownAttack)
			_sprite.Rotation = Mathf.Pi / 2f;

		_hitbox.HitDealt += OnPoundHit;
		RunPoundFallTrail();
	}

	// While diving: a neon line anchored where the dive began and stretched down to the blade
	// (thin at the top, full width at the blade — the same taper as the sword trails), with faint
	// afterimages stacking up behind the body. Ends when the dive does; a landing hands over to
	// the slam's own trail (PlayDownAttackLanding), a bounce/cancel just fades it out.
	private async void RunPoundFallTrail()
	{
		if (!_sprite.SpriteFrames.HasAnimation("down_attack_loop"))
			return;

		int runId = ++_swordArcRunId;
		Color tint = ElementGhostColor();
		Vector2 frameSize = _sprite.SpriteFrames.GetFrameTexture("down_attack_loop", 0).GetSize();
		Vector2 bladeLocal = _sprite.Position + (PoundTrailBladePixel - frameSize / 2f + _sprite.Offset) * _sprite.Scale;
		Vector2 startGlobal = _visual.ToGlobal(bladeLocal);

		_swordArcCore.Modulate = tint;
		_swordArcGlow.Modulate = tint;
		_swordArcCore.Width = _swordArcBaseCoreWidth * 1.8f;
		_swordArcGlow.Width = _swordArcBaseGlowWidth * 1.8f;
		PrepareTrailSparks(16, tint);
		_swordArcSparks.Emitting = true;

		float ghostTimer = 0f;
		while (_isPounding)
		{
			Vector2 bladeGlobal = _visual.ToGlobal(bladeLocal);
			Vector2[] points = { _swordArcCore.ToLocal(startGlobal), _swordArcCore.ToLocal(startGlobal.Lerp(bladeGlobal, 0.5f)), _swordArcCore.ToLocal(bladeGlobal) };
			_swordArcCore.Points = points;
			_swordArcGlow.Points = points;
			_swordArcSparks.Position = points[^1];

			ghostTimer -= (float)GetPhysicsProcessDeltaTime();
			if (ghostTimer <= 0f)
			{
				SpawnGhost(JumpGhostAlpha * 1.5f, JumpGhostIntensity, JumpGhostLifetime * 1.5f);
				ghostTimer = JumpGhostInterval;
			}

			await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
			if (!IsInstanceValid(this) || runId != _swordArcRunId)
				return;
		}

		_swordArcSparks.Emitting = false;
		Tween fadeTween = CreateTween();
		fadeTween.TweenProperty(_swordArcCore, "modulate:a", 0f, 0.18f);
		fadeTween.Parallel().TweenProperty(_swordArcGlow, "modulate:a", 0f, 0.18f);
	}

	private void OnPoundHit()
	{
		// Just raise the flag here — _PhysicsProcess applies the bounce and deactivates the
		// hitbox next frame. See the comment at the _isPounding branch for why.
		_poundHitLanded = true;
	}

	private void EndPound()
	{
		if (!_isPounding)
			return;

		_isPounding = false;
		_attacking = false;
		_sprite.Rotation = 0f;
		_weaponTrail.Rotation = 0f;
		_hitbox.Deactivate();
		_hitbox.HitDealt -= OnPoundHit;
	}

	// Bouncing off an enemy still shows the slam: the landing clip's crescent frame alone
	// ("down_attack_slam"), held for PoundBounceSlamHold while rising, with the same slam trail —
	// without the grounded crouch/get-up frames, which would read wrong in mid-air.
	private async void PlayDownAttackBounceSlam()
	{
		if (!_sprite.SpriteFrames.HasAnimation("down_attack_slam"))
			return;

		_attacking = true;
		_currentAttackAnimation = "down_attack_slam";
		RunPathNeonTrail("down_attack_landing", PoundLandingTrailPath, PoundLandingTrailTiming.Y, PoundLandingTrailTiming.X, 1.8f, 20);
		await ToSignal(GetTree().CreateTimer(PoundBounceSlamHold), SceneTreeTimer.SignalName.Timeout);
		if (_currentAttackAnimation == "down_attack_slam")
			_attacking = false;
	}

	// The plunge's touchdown recovery — only when the dive actually reached the floor (an enemy
	// bounce or a water cancel goes straight back to normal air/swim animations).
	private async void PlayDownAttackLanding()
	{
		if (!_sprite.SpriteFrames.HasAnimation("down_attack_landing"))
			return;

		_attacking = true;
		_currentAttackAnimation = "down_attack_landing";
		RunPathNeonTrail("down_attack_landing", PoundLandingTrailPath, PoundLandingTrailTiming.Y, PoundLandingTrailTiming.X, 1.8f, 20);
		float clipLength = _sprite.SpriteFrames.GetFrameCount("down_attack_landing") / (float)_sprite.SpriteFrames.GetAnimationSpeed("down_attack_landing");
		await ToSignal(GetTree().CreateTimer(clipLength), SceneTreeTimer.SignalName.Timeout);
		if (_currentAttackAnimation == "down_attack_landing")
			_attacking = false;
	}

	private async void UpAttack()
	{
		if (!_canUpAttack)
			return;

		_canUpAttack = false;
		if (!_stats.TrySpendStamina(AttackStaminaCost))
		{
			_canUpAttack = true;
			return;
		}

		_attacking = true;
		// Sheets with the air combo's rising slash use it for the up attack (it's the pack's only
		// upward swing), with that slash's trail pushed further out to match this hitbox's longer
		// upward reach. Older sheets keep attack1 + the rotated sprite trail.
		bool sheetUpSlash = _sprite.SpriteFrames.HasAnimation("air_attack1") && AirAttack1TrailPath.Length >= 2;
		_currentAttackAnimation = sheetUpSlash ? "air_attack1" : "attack1";

		PlaySwingSound();

		if (sheetUpSlash)
		{
			var reachPath = new Vector2[AirAttack1TrailPath.Length];
			for (int i = 0; i < reachPath.Length; i++)
				reachPath[i] = UpAttackTrailPivot + (AirAttack1TrailPath[i] - UpAttackTrailPivot) * UpAttackTrailReachScale;
			RunPathNeonTrail("air_attack1", reachPath, AirAttack1TrailTiming.Y, AirAttack1TrailTiming.X, 1.8f, 18);
		}
		else
		{
			_weaponTrail.Rotation = -Mathf.Pi / 2f;
		}

		if (AttackHitboxDelay > 0f)
			await ToSignal(GetTree().CreateTimer(AttackHitboxDelay), SceneTreeTimer.SignalName.Timeout);

		_hitboxShape.Size = UpAttackHitboxSize;
		_hitbox.Position = new Vector2(0, -UpAttackHitboxReach);
		_isUpAttacking = true;
		_hitbox.Activate(_stats, element: _currentElement);

		if (!sheetUpSlash)
		{
			_weaponTrail.Position = new Vector2(0, -UpAttackHitboxReach);
			string upAttackTrail = WeaponTrailAnimation(_currentAttackAnimation);
			_weaponTrail.Scale = WeaponTrailScale(upAttackTrail);
			_weaponTrail.Visible = true;
			_weaponTrail.Play(upAttackTrail);
		}

		await ToSignal(GetTree().CreateTimer(AttackDuration), SceneTreeTimer.SignalName.Timeout);
		_hitbox.Deactivate();
		_isUpAttacking = false;

		_weaponTrail.Rotation = 0f;

		float remainingAnimTime = Mathf.Max(0f, AttackAnimDuration - AttackHitboxDelay - AttackDuration);
		await ToSignal(GetTree().CreateTimer(remainingAnimTime), SceneTreeTimer.SignalName.Timeout);
		_attacking = false;

		await ToSignal(GetTree().CreateTimer(UpAttackCooldown), SceneTreeTimer.SignalName.Timeout);
		_canUpAttack = true;
	}

	// Flying sword (G, replaces the bow on sheets that have the clips): throw (flying_sword_start),
	// kneel concentrating while it's out (flying_sword_loop), catch (flying_sword_end). The sword
	// itself is a FlyingSword boomerang that hits on the way out and back.
	private async void ThrowFlyingSword()
	{
		if (_swordOut || !_stats.TrySpendStamina(FlyingSwordStaminaCost))
			return;

		_isShooting = true;
		_shootAnimation = "flying_sword_start";
		bool facingRight = _facingRight;

		await ToSignal(GetTree().CreateTimer(FlyingSwordReleaseDelay), SceneTreeTimer.SignalName.Timeout);
		if (!IsInstanceValid(this) || _isDead || GetTree().CurrentScene is not Node scene)
		{
			_shootAnimation = null;
			_isShooting = false;
			return;
		}

		var sword = new FlyingSword();
		Vector2 catchOffset = new(0f, FlyingSwordHeight);
		sword.Setup(this, catchOffset, facingRight ? 1f : -1f,
			Mathf.Max(1, Mathf.RoundToInt(_stats.AttackPower * FlyingSwordDamageMultiplier)), _currentElement, ElementGhostColor());
		sword.MaxDistance = FlyingSwordRange;
		_swordOut = true;
		sword.Returned += () => _swordOut = false;
		scene.AddChild(sword);
		sword.GlobalPosition = GlobalPosition + new Vector2(facingRight ? 24f : -24f, FlyingSwordHeight);
		Sfx.Play(this, "Combat/Sword", "Sword Attack");

		_shootAnimation = "flying_sword_loop";
		while (_swordOut && IsInstanceValid(sword))
		{
			await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
			if (!IsInstanceValid(this))
				return;
		}
		_swordOut = false;

		_shootAnimation = "flying_sword_end";
		float catchTime = _sprite.SpriteFrames.GetFrameCount("flying_sword_end") / (float)_sprite.SpriteFrames.GetAnimationSpeed("flying_sword_end");
		await ToSignal(GetTree().CreateTimer(catchTime), SceneTreeTimer.SignalName.Timeout);
		if (!IsInstanceValid(this))
			return;
		_shootAnimation = null;
		_isShooting = false;
	}

	// Plays the "spell"/"spell2" clip only — no effect/projectile yet, see the SpellAnimDuration
	// export doc. Split into two methods (rather than one CastSpell(int slot)) to match how every
	// other single-purpose action here (ThrowFlyingSword, StartDash, StartRoll...) is its own method.
	// Spell 1: shadow clone. Partway through the "spell" clip a neon silhouette of the player pops
	// in beside them (facing side), throws one normal attack1 with the player's own hitbox size,
	// reach, timing and AttackPower, then fades out (see ShadowClone). Costs stamina, has its own
	// cooldown on top of the cast animation.
	private async void CastSpell()
	{
		// Robo de sombra pays its own cost, and only once it has found a target.
		if (_shadowSpell == ShadowSpell.Steal)
		{
			TryShadowSteal();
			return;
		}
		if (_shadowSpell == ShadowSpell.Carapace)
		{
			TryShadowCarapace();
			return;
		}
		double now = Time.GetTicksMsec() / 1000.0;
		// Shadow spells run on shadow essence (filled by parrying), not stamina.
		if (now < _shadowCloneReadyAt || !TrySpendShadowEssence(ShadowCloneEssenceCost))
			return;
		PulseShadowVeil();

		_isCastingSpell = true;
		_shadowCloneReadyAt = now + ShadowCloneCooldown;
		ShadowSpell spell = _shadowSpell;
		bool facingRight = _facingRight;

		// Clon básico: no cast pose — the clone takes the player's spot at once while they hop back.
		if (spell == ShadowSpell.Basic && _sprite.SpriteFrames.HasAnimation(BackDashAnimation))
		{
			SpawnShadowClone(GlobalPosition, facingRight, ShadowCloneLevel + 1);
			await BackDash();
			if (IsInstanceValid(this))
				_isCastingSpell = false;
			return;
		}

		await ToSignal(GetTree().CreateTimer(ShadowCloneSpawnDelay), SceneTreeTimer.SignalName.Timeout);
		if (!IsInstanceValid(this) || _isDead)
			return;
		switch (spell)
		{
			case ShadowSpell.Basic:
				SpawnShadowClone(GlobalPosition + new Vector2(_facingRight ? ShadowCloneOffsetX : -ShadowCloneOffsetX, 0f), _facingRight, ShadowCloneLevel + 1);
				break;
			case ShadowSpell.Decoy:
				SpawnShadowDecoy(facingRight);
				break;
			case ShadowSpell.Echo:
				SpawnShadowEchoes();
				break;
			case ShadowSpell.Puppet:
				_isCastingSpell = false;
				SpawnShadowPuppet(facingRight);
				return;
			case ShadowSpell.Rush:
				SpawnShadowRush(facingRight);
				break;
			case ShadowSpell.Sentinel:
				SpawnShadowSentinel(facingRight);
				break;
			case ShadowSpell.Berserker:
				_isCastingSpell = false;
				SpawnShadowBerserker(facingRight);
				return;
		}

		await ToSignal(GetTree().CreateTimer(Mathf.Max(0f, SpellAnimDuration - ShadowCloneSpawnDelay)), SceneTreeTimer.SignalName.Timeout);
		if (IsInstanceValid(this))
			_isCastingSpell = false;
	}

	private void CycleShadowSpell()
	{
		ShadowSpell[] available = AvailableShadowSpells();
		if (available.Length == 0)
			return;
		_shadowSpell = available[(OfferedShadowSpellIndex() + 1) % available.Length];
		_shadowSpellHud?.Refresh(OfferedShadowSpellIndex());
	}

	private int OfferedShadowSpellIndex() => Mathf.Max(0, System.Array.IndexOf(AvailableShadowSpells(), _shadowSpell));

	// The picker lists only the spells found so far, and only once the bracelet wakes the shadow.
	private void RebuildShadowSpellHud()
	{
		if (!IsInstanceValid(_shadowSpellHud))
			return;
		ShadowSpell[] available = AvailableShadowSpells();
		if (available.Length > 0 && System.Array.IndexOf(available, _shadowSpell) < 0)
			_shadowSpell = available[0];
		_shadowSpellHud.Build(System.Array.ConvertAll(available, spell => ShadowSpellNameKeys[(int)spell]));
		_shadowSpellHud.Refresh(OfferedShadowSpellIndex());
		_shadowSpellHud.Visible = _abilities.Has(PlayerAbilities.Spell) && available.Length > 0;
	}

	// One entry per physics frame, kept just long enough for the +3 echo's doubled delay.
	private void RecordEchoFrame()
	{
		int capacity = Mathf.CeilToInt(ShadowEchoDelay * 2f * Engine.PhysicsTicksPerSecond) + 2;
		if (_echoHistory.Count >= capacity)
			_echoHistory.RemoveRange(0, _echoHistory.Count - capacity + 1);
		bool hitboxActive = _hitbox.IsActive;
		_echoHistory.Add(new EchoFrame(GlobalPosition, _facingRight, _sprite.Animation, _sprite.Frame,
			hitboxActive, _hitbox.GlobalPosition, hitboxActive ? _hitboxShape.Size : Vector2.Zero, _isBlocking));
	}

	// The frame recorded framesAgo physics ticks back (the oldest one while the history is still
	// shorter than that); null once this player is gone.
	private EchoFrame? EchoFrameAgo(int framesAgo)
	{
		if (!IsInstanceValid(this) || _echoHistory.Count == 0)
			return null;
		return _echoHistory[Mathf.Max(0, _echoHistory.Count - 1 - framesAgo)];
	}

	private void SpawnShadowEchoes()
	{
		if (GetTree().CurrentScene is not Node scene)
			return;
		int delayFrames = Mathf.RoundToInt(ShadowEchoDelay * Engine.PhysicsTicksPerSecond);
		float lifetime = ShadowEchoLevel >= 1 ? ShadowEchoLongDuration : ShadowEchoDuration;
		SpawnShadowEcho(scene, delayFrames, lifetime);
		// +3: a second echo trailing at twice the delay.
		if (ShadowEchoLevel >= 3)
			SpawnShadowEcho(scene, delayFrames * 2, lifetime);
	}

	private void SpawnShadowEcho(Node scene, int delayFrames, float lifetime)
	{
		var echo = new ShadowEcho();
		echo.Setup(EchoFrameAgo, delayFrames, lifetime, _sprite.SpriteFrames, _sprite.Position, _sprite.Offset, _sprite.Scale, _stats,
			ElementGhostColor(), ShadowCloneIntensity, ShadowCloneAlpha, ShadowCloneFadeOut, ShadowEchoLevel >= 2 ? ShadowEchoParryRadius : 0f);
		echo.ZIndex = ZIndex;
		scene.AddChild(echo);
		ShadowInk.Attach(echo);
	}

	private void SpawnShadowDecoy(bool facingRight)
	{
		if (GetTree().CurrentScene is not Node scene)
			return;
		bool burst = ShadowDecoyLevel >= 1;
		bool bigBurst = ShadowDecoyLevel >= 2;
		float burstMultiplier = bigBurst ? ShadowDecoyBigBurstDamageMultiplier : ShadowDecoyBurstDamageMultiplier;
		var decoy = new ShadowDecoy { FeetOffset = BodyHalfHeight() };
		decoy.Setup(_sprite.SpriteFrames, TorchAnim("idle"), facingRight, _sprite.Position, _sprite.Offset, _sprite.Scale,
			ElementGhostColor(), ShadowCloneIntensity, ShadowCloneAlpha,
			new Vector2(facingRight ? ShadowDecoyThrowVelocity.X : -ShadowDecoyThrowVelocity.X, ShadowDecoyThrowVelocity.Y),
			Gravity, ShadowDecoyDuration, ShadowDecoyLureRadius,
			!burst ? 0f : bigBurst ? ShadowDecoyBigBurstRadius : ShadowDecoyBurstRadius,
			Mathf.Max(1, Mathf.RoundToInt(_stats.AttackPower * burstMultiplier)));
		decoy.ZIndex = ZIndex;
		scene.AddChild(decoy);
		ShadowInk.Attach(decoy);
		decoy.GlobalPosition = GlobalPosition + new Vector2(facingRight ? 16f : -16f, -10f);
	}

	private void SpawnShadowPuppet(bool facingRight)
	{
		if (GetTree().CurrentScene is not Node scene)
			return;
		var combo = new List<string> { "attack1" };
		if (ShadowPuppetLevel >= 1)
			combo.AddRange(new[] { "attack2", "attack3", "attack4" });
		var puppet = new ShadowPuppet();
		puppet.Setup(_sprite.SpriteFrames, _sprite.Position, _sprite.Offset, _sprite.Scale,
			((RectangleShape2D)_standCollision.Shape).Size, CollisionMask, facingRight, _stats,
			ElementGhostColor(), ShadowCloneIntensity, ShadowCloneAlpha, Speed, JumpVelocity, Gravity,
			ShadowPuppetLevel >= 1 ? ShadowPuppetLongDuration : ShadowPuppetDuration, combo.ToArray(),
			_hitboxBaseSize, AttackHitboxReach, AttackHitboxYOffset, AttackHitboxDelay, AttackDuration,
			ShadowPuppetLevel >= 3 ? ShadowPuppetBurstRadius : 0f,
			Mathf.Max(1, Mathf.RoundToInt(_stats.AttackPower * ShadowPuppetBurstDamageMultiplier)));
		puppet.ZIndex = ZIndex;
		scene.AddChild(puppet);
		ShadowInk.Attach(puppet);
		puppet.GlobalPosition = GlobalPosition + new Vector2(facingRight ? ShadowCloneOffsetX : -ShadowCloneOffsetX, 0f);
		_controlledPuppet = puppet;
		puppet.Finished += EndPuppetControl;
		// Same kneel-and-concentrate pose as steering a summon or the flying sword.
		_sprite.Play(_sprite.SpriteFrames.HasAnimation("flying_sword_loop") ? "flying_sword_loop" : TorchAnim("idle"));
	}

	private void SpawnShadowBerserker(bool facingRight)
	{
		if (GetTree().CurrentScene is not Node scene)
			return;
		var berserker = new ShadowBerserker
		{
			DamageMultiplier = BerserkerDamageMultiplier,
			MarksPerHit = BerserkerMarksPerHit,
			Moves = BuildBerserkerMoveset(),
		};
		berserker.Setup(_sprite.SpriteFrames, _sprite.Position, _sprite.Offset, _sprite.Scale,
			((RectangleShape2D)_standCollision.Shape).Size, CollisionMask, facingRight, _stats,
			BerserkerColor, ShadowCloneIntensity * 1.6f, 1f, Speed * BerserkerSpeedMultiplier, JumpVelocity, Gravity,
			BerserkerDuration, new[] { "attack1", "attack2", "attack3", "attack4" },
			_hitboxBaseSize, AttackHitboxReach, AttackHitboxYOffset, AttackHitboxDelay, AttackDuration, 0f, 0);
		berserker.ZIndex = ZIndex;
		berserker.HitLanded = OnBerserkerHit;
		berserker.DamageTaken = OnBerserkerDamaged;
		berserker.ShakeOnSwing = () => ShakeCamera(2.5f, 0.1f);
		scene.AddChild(berserker);
		ShadowInk ink = ShadowInk.Attach(berserker);
		ink.Rate = 55f;
		ink.Spread = 18f;
		ink.EmberColor = BerserkerColor;
		berserker.GlobalPosition = GlobalPosition + new Vector2(facingRight ? ShadowCloneOffsetX : -ShadowCloneOffsetX, 0f);
		_controlledPuppet = berserker;
		EnemyTargeting.ControlledShadow = berserker;
		_berserkerLastHit = 0;
		berserker.Finished += EndPuppetControl;
		berserker.Finished += ReleaseBerserkerVeil;
		_berserkerVeil = new BerserkerVeil { Name = "VeloBerserker" };
		scene.AddChild(_berserkerVeil);
		_sprite.Play(_sprite.SpriteFrames.HasAnimation("flying_sword_loop") ? "flying_sword_loop" : TorchAnim("idle"));
	}

	private void TryShadowCarapace()
	{
		if (_carapaceHitsLeft > 0 || !TrySpendShadowEssence(CarapaceEssenceCost))
			return;
		PulseShadowVeil();
		_carapaceHitsLeft = CarapaceHits;
		_carapaceTimer = CarapaceDuration;
		_carapaceStrikers.Clear();
		_carapace = new ShadowCarapace { Name = "CorazaSombra", Source = _sprite, Charges = CarapaceHits, MaxCharges = CarapaceHits };
		_visual.AddChild(_carapace);
		_carapaceInk = ShadowInk.Attach(this);
		_carapaceInk.Rate = 30f;
		_carapacePowerPenalty = _stats.AttackPower - Mathf.RoundToInt(_stats.AttackPower * CarapaceDamageDealtMultiplier);
		_stats.AttackPower -= _carapacePowerPenalty;
		ShadowImpact.SpawnAt(this, GlobalPosition + new Vector2(0f, -16f), 1.2f);
	}

	// A hit soaked by the carapace: half damage (Stats' chip path — no i-frames, no flinch, never
	// lethal), no shove, the striker marked; the last charge breaks it.
	private void AbsorbWithCarapace()
	{
		_stats.PendingChipFraction = CarapaceDamageFraction;
		_blockedHitFrame = Engine.GetPhysicsFrames();
		Metroidvania.World.Enemy striker = NearestEnemyWithin(ParryStunAttributionRange * 1.6f);
		if (striker is not null)
		{
			striker.AddShadowMark(1);
			_carapaceStrikers.Add(striker);
		}
		_carapaceHitsLeft--;
		_carapace?.Hit(_carapaceHitsLeft);
		ShakeCamera(3f, 0.12f);
		_ = HitStop(0.06f);
		if (_carapaceHitsLeft <= 0)
			CallDeferred(MethodName.BreakCarapace);
	}

	private void TickCarapace(float delta)
	{
		if (_carapace is null)
			return;
		_carapaceTimer -= delta;
		if (_carapaceTimer <= 0f)
			BreakCarapace();
	}

	// The shell bursts: everyone who struck it has their marks detonated at once.
	private void BreakCarapace()
	{
		if (_carapace is null)
			return;
		_carapaceHitsLeft = 0;
		// Full strength back first, so the burst's detonations hit at the normal power.
		_stats.AttackPower += _carapacePowerPenalty;
		_carapacePowerPenalty = 0;
		ShadowImpact.SpawnAt(this, GlobalPosition + new Vector2(0f, -16f), 2.4f);
		ShakeCamera(5f, 0.25f);
		_carapace.QueueFree();
		_carapace = null;
		if (IsInstanceValid(_carapaceInk))
			_carapaceInk.QueueFree();
		_carapaceInk = null;
		foreach (Metroidvania.World.Enemy striker in _carapaceStrikers)
		{
			if (IsInstanceValid(striker) && !striker.IsQueuedForDeletion())
				DetonateShadowMarks(striker);
		}
		_carapaceStrikers.Clear();
	}

	private Metroidvania.World.Enemy NearestEnemyWithin(float range)
	{
		Metroidvania.World.Enemy best = null;
		float closest = range;
		foreach (Node node in GetTree().GetNodesInGroup("enemy"))
		{
			if (node is not Metroidvania.World.Enemy enemy || enemy.IsQueuedForDeletion())
				continue;
			float d = enemy.GlobalPosition.DistanceTo(GlobalPosition);
			if (d < closest)
			{
				closest = d;
				best = enemy;
			}
		}
		return best;
	}

	// Nearest enemy in sight within StealRange; one behind the player counts as 30% farther.
	private Metroidvania.World.Enemy FindStealTarget()
	{
		Metroidvania.World.Enemy best = null;
		float bestScore = float.MaxValue;
		Vector2 eye = GlobalPosition + new Vector2(0f, -16f);
		PhysicsDirectSpaceState2D space = GetWorld2D().DirectSpaceState;
		foreach (Node node in GetTree().GetNodesInGroup("enemy"))
		{
			if (node is not Metroidvania.World.Enemy enemy || enemy.IsQueuedForDeletion()
				|| enemy.GetNodeOrNull<Stats>("Stats") is not { CurrentHealth: > 0 })
				continue;
			Vector2 at = enemy.GlobalPosition + new Vector2(0f, -16f);
			float distance = eye.DistanceTo(at);
			if (distance > StealRange)
				continue;
			var ray = PhysicsRayQueryParameters2D.Create(eye, at, 1u);
			if (space.IntersectRay(ray).Count > 0)
				continue;
			bool inFront = (at.X - eye.X) * (_facingRight ? 1f : -1f) >= 0f;
			float score = distance * (inFront ? 1f : 1.3f);
			if (score < bestScore)
			{
				bestScore = score;
				best = enemy;
			}
		}
		return best;
	}

	private void TryShadowSteal()
	{
		if (_controlledSummon is not null || GetTree().CurrentScene is not Node scene)
			return;
		Metroidvania.World.Enemy target = FindStealTarget();
		if (target is null || !TrySpendShadowEssence(StealEssenceCost))
			return;
		PulseShadowVeil();
		_isCastingSpell = true;
		_facingRight = target.GlobalPosition.X >= GlobalPosition.X;

		// Tell which one it's going for: a quick yellow flash on the target.
		if (target.GetNodeOrNull<CanvasItem>("Visual") is CanvasItem targetVisual)
		{
			Color before = targetVisual.Modulate;
			targetVisual.Modulate = StealColor * 2f;
			targetVisual.CreateTween().TweenProperty(targetVisual, "modulate", before, 0.2f);
		}

		var sprite = target.GetNodeOrNull<AnimatedSprite2D>("Visual/CharacterSprite");
		bool hollowable = target.CanBeHollowed && !string.IsNullOrEmpty(target.SceneFilePath);
		var chain = new ShadowChain
		{
			From = this,
			Target = target,
			Glow = StealColor,
			ShadowFrame = hollowable ? sprite?.SpriteFrames?.GetFrameTexture(sprite.Animation, sprite.Frame) : null,
			ShadowScale = sprite?.GlobalScale ?? Vector2.One,
			ShadowFlip = sprite?.FlipH ?? false,
		};
		chain.OnHooked = () =>
		{
			ShakeCamera(4f, 0.18f);
			if (!IsInstanceValid(target))
				return;
			if (hollowable)
			{
				target.Hollow(StealMaxDuration + 1.5f);
				target.AddShadowMark(1);
			}
			else
			{
				// A boss: hooked and marked, but its shadow stays put.
				target.AddShadowMark(2);
			}
		};
		chain.OnRipped = () =>
		{
			_isCastingSpell = false;
			if (!hollowable || !IsInstanceValid(this) || _isDead)
				return;
			TakeStolenShadow(target.SceneFilePath);
		};
		scene.AddChild(chain);
	}

	private void TakeStolenShadow(string enemyScenePath)
	{
		if (GetTree().CurrentScene is not Node scene)
			return;
		var summon = new ShadowSummon { CancelAction = "spell", Hittable = true, DamageTaken = OnStolenShadowDamaged };
		summon.Setup(enemyScenePath, Mathf.Max(1, Mathf.RoundToInt(_stats.AttackPower * StealDamageMultiplier)),
			_facingRight, ShadowSummonReach, 999, StealMaxDuration, ShadowSummonMoveSpeed * 1.1f, Gravity,
			StealColor, ShadowSummonIntensity * 1.4f);
		scene.AddChild(summon);
		ShadowInk ink = ShadowInk.Attach(summon);
		ink.EmberColor = StealColor;
		summon.PlaceOnFloor(GlobalPosition + new Vector2(_facingRight ? 30f : -30f, 0f));
		_controlledSummon = summon;
		_stolenShadowActive = true;
		EnemyTargeting.ControlledShadow = summon;
		_stealDrainAccumulator = 0f;
		summon.Finished += EndSummonControl;
		summon.Finished += () => _stolenShadowActive = false;
		_sprite.Play(_sprite.SpriteFrames.HasAnimation("flying_sword_loop") ? "flying_sword_loop" : TorchAnim("idle"));
	}

	// Enemies go back to hunting the body once the shadow it was steering is gone.
	private static void ReleaseEnemyTargeting(Node2D shadow)
	{
		if (EnemyTargeting.ControlledShadow == shadow)
			EnemyTargeting.ControlledShadow = null;
	}

	// A hit on the stolen shadow is paid in the body's health, as is — never lethal: if it would take
	// the last of it, the shadow breaks and throws the player back at 1 HP.
	private void OnStolenShadowDamaged(int damage)
	{
		ShakeCamera(3f, 0.12f);
		if (_stats.CurrentHealth - damage <= 1)
		{
			_stats.Drain(damage, 1);
			if (_controlledSummon is { } summon && IsInstanceValid(summon))
				ShadowImpact.SpawnAt(this, summon.GlobalPosition + new Vector2(0f, -16f), 2f);
			EndSummonControl();
			return;
		}
		_stats.Drain(damage, 1);
	}

	// Living in another's shadow costs health every second; true = down to 1 HP, time to go back.
	private bool DrainForStolenShadow(float delta)
	{
		_stealDrainAccumulator += _stats.MaxHealth * StealLifeDrainPerSecond * delta;
		int whole = Mathf.FloorToInt(_stealDrainAccumulator);
		if (whole > 0)
		{
			_stealDrainAccumulator -= whole;
			_stats.Drain(whole, 1);
		}
		return _stats.CurrentHealth <= 1;
	}

	// The body's own movement tuning and blade-trail paths, so the berserker moves and cuts like the
	// player does (just faster and harder — the multipliers live on the berserker side).
	private BerserkerMoveset BuildBerserkerMoveset()
	{
		var moves = new BerserkerMoveset
		{
			MaxJumps = _abilities.Has(PlayerAbilities.DoubleJump) ? 2 : 1,
			JumpCutMultiplier = JumpCutMultiplier,
			FallGravityMultiplier = FallGravityMultiplier,
			MaxFallSpeed = MaxFallSpeed,
			RollSpeed = RollSpeed,
			RollDuration = RollDuration,
			DashSpeed = DashSpeed,
			DashDuration = DashDuration,
			PoundSpeed = PoundSpeed,
			PoundHitboxSize = PoundHitboxSize,
			UpHitboxSize = UpAttackHitboxSize,
			UpHitboxReach = UpAttackHitboxReach,
			BaseHitboxSize = _hitboxBaseSize,
		};
		void Path(string anim, Vector2[] path, Vector2 timing)
		{
			if (path is { Length: >= 2 })
			{
				moves.TrailPaths[anim] = path;
				moves.TrailTimings[anim] = timing;
			}
		}
		Path("attack3", Attack3TrailPath, Attack3TrailTiming);
		Path("attack4", Attack4TrailPath, Attack4TrailTiming);
		Path("air_attack1", AirAttack1TrailPath, AirAttack1TrailTiming);
		Path("air_attack2", AirAttack2TrailPath, AirAttack2TrailTiming);
		Path("air_attack3", AirAttack3TrailPath, AirAttack3TrailTiming);
		Path("crouch_attack", CrouchTrailPath, CrouchTrailTiming);
		Path("down_attack_slam", PoundLandingTrailPath, PoundLandingTrailTiming);
		return moves;
	}

	// Each swing that connects: three times the heft of the body's own sword.
	private void OnBerserkerHit(Node2D target)
	{
		_ = HitStop(BerserkerHitStopDuration);
		ShakeCamera(BerserkerShake, 0.3f);
		Vector2 at = target.GlobalPosition + new Vector2(0f, -14f);
		Vector2 dir = new(Mathf.Sign(target.GlobalPosition.X - _controlledPuppet?.GlobalPosition.X ?? 1f), 0f);
		if (GetTree().CurrentScene is Node scene)
		{
			var sparks = new HitSparks { Direction = dir == Vector2.Zero ? Vector2.Right : dir, Intensity = 2.6f, GlowColor = BerserkerColor };
			scene.AddChild(sparks);
			sparks.GlobalPosition = at;
		}
		HitImpactBurst.SpawnAt(this, at, HitImpactBurst.ImpactTier.Heavy);
	}

	// Damage on the berserker is paid in essence; running dry shatters it.
	private void OnBerserkerDamaged(int damage)
	{
		_berserkerLastHit = damage;
		ShakeCamera(3f, 0.12f);
		if (InfiniteShadowEssence)
			return;
		AddShadowEssence(-damage * BerserkerEssencePerDamage);
		if (_shadowEssence <= 0f)
			ShatterBerserker();
	}

	// Out of essence: the shadow breaks apart and the body takes the backlash of the blow that broke
	// it (doubled). Run out on the drain alone and there's no blow to double — it just collapses.
	private void ShatterBerserker()
	{
		if (_controlledPuppet is not ShadowBerserker berserker)
			return;
		Vector2 at = berserker.GlobalPosition + new Vector2(0f, -16f);
		ShadowImpact.SpawnAt(this, at, 2.5f);
		berserker.Finish();
		if (_berserkerLastHit > 0)
			_stats.TakeDamage(Mathf.RoundToInt(_berserkerLastHit * BerserkerBacklashMultiplier), ignoreInvulnerability: true);
		_berserkerLastHit = 0;
	}

	private void ReleaseBerserkerVeil()
	{
		if (IsInstanceValid(_berserkerVeil))
			_berserkerVeil.Release();
		_berserkerVeil = null;
	}

	private void SpawnShadowSentinel(bool facingRight)
	{
		if (GetTree().CurrentScene is not Node scene)
			return;
		var sentinel = new ShadowSentinel();
		sentinel.Setup(_sprite.SpriteFrames, "idle_block", facingRight, _sprite.Position, _sprite.Offset, _sprite.Scale,
			ElementGhostColor(), ShadowCloneIntensity, ShadowCloneAlpha, ShadowSentinelDuration, ShadowSentinelGuardRadius,
			ShadowSentinelCounterRange,
			(target, faceRight) => SpawnShadowClone(target - new Vector2(faceRight ? AttackHitboxReach : -AttackHitboxReach, 0f), faceRight, 1));
		sentinel.ZIndex = ZIndex;
		scene.AddChild(sentinel);
		ShadowInk.Attach(sentinel);
		sentinel.GlobalPosition = GlobalPosition + new Vector2(facingRight ? ShadowCloneOffsetX : -ShadowCloneOffsetX, 0f);
	}

	// Shadow cover: a hit that would land on the player is parried by a sentinel guarding them or an
	// Eco +2 replaying a parry next to them. Body contact doesn't spend it (same as ReportMeleeParry not
	// crediting it).
	private bool TryShadowGuard()
	{
		if (Metroidvania.World.Enemy.DealingContactDamage
			|| !(ShadowSentinel.TryGuard(GlobalPosition) || ShadowEcho.TryParryFor(GlobalPosition)))
			return false;
		// Same clash as a parry, but no essence: the shadow did the work, not the player.
		Vector2 facing = _facingRight ? Vector2.Right : Vector2.Left;
		ParryClash.SpawnAt(this, GlobalPosition + new Vector2(facing.X * 18f, -14f), facing, false, null);
		return true;
	}

	private void SpawnShadowRush(bool facingRight)
	{
		if (GetTree().CurrentScene is not Node scene)
			return;
		var rush = new ShadowRush();
		rush.Setup(_sprite.SpriteFrames, facingRight, _sprite.Position, _sprite.Offset, _sprite.Scale, _stats,
			ElementGhostColor(), ShadowCloneIntensity, ShadowCloneAlpha, _hitboxBaseSize, ShadowRushSpeed, ShadowRushDistance,
			ShadowCloneFadeIn, ShadowCloneFadeOut,
			ShadowRushLevel >= 1 ? ShadowRushMeteorHits : 0, ShadowRushMeteorDuration,
			Mathf.Max(1, Mathf.RoundToInt(_stats.AttackPower * ShadowRushMeteorDamageMultiplier)), ShadowRushMeteorRange);
		rush.ZIndex = ZIndex;
		scene.AddChild(rush);
		ShadowInk.Attach(rush);
		rush.GlobalPosition = GlobalPosition;
	}

	// Slides back (keeping the facing) for BackDashMoveDuration, then waits out the clip's recovery.
	private async Task BackDash()
	{
		_isBackDashing = true;
		_backDashMoving = true;
		_backDashDirection = _facingRight ? -1f : 1f;
		_sprite.Play(BackDashAnimation);
		await ToSignal(GetTree().CreateTimer(BackDashMoveDuration), SceneTreeTimer.SignalName.Timeout);
		if (!IsInstanceValid(this))
			return;
		_backDashMoving = false;
		float clip = _sprite.SpriteFrames.GetFrameCount(BackDashAnimation) / BackDashFps;
		if (clip > BackDashMoveDuration)
			await ToSignal(GetTree().CreateTimer(clip - BackDashMoveDuration), SceneTreeTimer.SignalName.Timeout);
		if (IsInstanceValid(this))
			_isBackDashing = false;
	}

	// swingCount: how many of attack1..attack4 it chains (Clon básico: its level + 1; a sentinel counter: 1).
	private void SpawnShadowClone(Vector2 at, bool facingRight, int swingCount)
	{
		if (GetTree().CurrentScene is not Node scene)
			return;

		var swings = new System.Collections.Generic.List<string>();
		for (int i = 1; i <= Mathf.Clamp(swingCount, 1, 4); i++)
		{
			if (_sprite.SpriteFrames.HasAnimation($"attack{i}"))
				swings.Add($"attack{i}");
		}
		if (swings.Count == 0)
			swings.Add("attack1");

		var clone = new ShadowClone();
		clone.Setup(_sprite.SpriteFrames, swings.ToArray(), facingRight, _sprite.Position, _sprite.Offset, _sprite.Scale, _stats,
			ElementGhostColor(), ShadowCloneIntensity, ShadowCloneAlpha,
			_hitboxBaseSize, AttackHitboxReach, AttackHitboxYOffset, AttackHitboxDelay, AttackDuration,
			ShadowCloneFadeIn, ShadowCloneFadeOut);
		clone.ZIndex = ZIndex;
		scene.AddChild(clone);
		ShadowInk.Attach(clone);
		clone.GlobalPosition = at;
	}

	// Plays the "spell" clip and releases a Tornado in front of the player, heading the way they face.
	private async void CastTornado()
	{
		double now = Time.GetTicksMsec() / 1000.0;
		if (now < _tornadoReadyAt || !_stats.TrySpendStamina(TornadoStaminaCost))
			return;

		_isCastingSpell = true;
		_tornadoReadyAt = now + TornadoCooldown;
		bool facingRight = _facingRight;

		await ToSignal(GetTree().CreateTimer(TornadoCastDelay), SceneTreeTimer.SignalName.Timeout);
		if (!IsInstanceValid(this) || _isDead || GetTree().CurrentScene is not Node scene)
			return;

		SpawnTornadoVariant(scene, facingRight);

		await ToSignal(GetTree().CreateTimer(Mathf.Max(0f, SpellAnimDuration - TornadoCastDelay)), SceneTreeTimer.SignalName.Timeout);
		if (IsInstanceValid(this))
			_isCastingSpell = false;
	}

	// Viento variants: which pattern key 1 casts, picked with tornado_cycle (selectable, they don't
	// stack). Damage per tornado = AttackPower × TornadoDamageMultiplier, scaled per variant below.
	public enum TornadoVariant { Normal, Double, Bidirectional, Mini, Growing }

	private static readonly string[] TornadoVariantNameKeys =
	{
		"UI_TORNADO_NORMAL", "UI_TORNADO_DOUBLE", "UI_TORNADO_BIDIRECTIONAL", "UI_TORNADO_MINI", "UI_TORNADO_GROWING",
	};

	private void CycleTornadoVariant()
	{
		int count = TornadoVariantNameKeys.Length;
		_tornadoVariant = (TornadoVariant)(((int)_tornadoVariant + 1) % count);
		SaveManager.Instance.SessionTornadoVariant = (int)_tornadoVariant;
		_tornadoHud?.Refresh((int)_tornadoVariant);
	}

	private void SpawnTornadoVariant(Node scene, bool facingRight)
	{
		float facing = facingRight ? 1f : -1f;
		int damage = Mathf.Max(1, Mathf.RoundToInt(_stats.AttackPower * TornadoDamageMultiplier));
		// Ground tornadoes stand on the floor under the player; airborne minis start at chest height.
		Vector2 ground = GlobalPosition + new Vector2(0f, BodyHalfHeight());

		Metroidvania.World.Tornado Spawn(Vector2 travel, Vector2 at, int power, float size = 1f, bool growing = false, float lifetime = -1f)
		{
			var tornado = new Metroidvania.World.Tornado();
			tornado.Setup(travel, power, _currentElement, size, growing);
			if (lifetime > 0f)
				tornado.Lifetime = lifetime;
			scene.AddChild(tornado);
			tornado.GlobalPosition = at;
			return tornado;
		}

		switch (_tornadoVariant)
		{
			case TornadoVariant.Double:
				Spawn(new Vector2(facing, 0f), ground + new Vector2(facing * TornadoOffsetX, 0f), damage);
				Spawn(new Vector2(facing, 0f), ground + new Vector2(facing * (TornadoOffsetX + DoubleTornadoGap), 0f), damage);
				break;
			case TornadoVariant.Bidirectional:
				Spawn(Vector2.Right, ground + new Vector2(TornadoOffsetX, 0f), damage);
				Spawn(Vector2.Left, ground + new Vector2(-TornadoOffsetX, 0f), damage);
				break;
			case TornadoVariant.Mini:
				int miniDamage = Mathf.Max(1, Mathf.RoundToInt(damage * MiniTornadoDamageMultiplier));
				Vector2 chest = GlobalPosition + new Vector2(facing * TornadoOffsetX * 0.6f, -MiniTornadoLaunchHeight);
				foreach (float angle in MiniTornadoAngles)
				{
					Vector2 dir = new Vector2(facing, 0f).Rotated(Mathf.DegToRad(angle) * facing);
					Spawn(dir, chest, miniDamage, MiniTornadoScale, lifetime: MiniTornadoLifetime);
				}
				break;
			case TornadoVariant.Growing:
				Spawn(new Vector2(facing, 0f), ground + new Vector2(facing * TornadoOffsetX, 0f), damage, GrowingTornadoStartScale, growing: true);
				break;
			default:
				Spawn(new Vector2(facing, 0f), ground + new Vector2(facing * TornadoOffsetX, 0f), damage);
				break;
		}
	}

	private async void StartWindShield()
	{
		double now = Time.GetTicksMsec() / 1000.0;
		if (now < _windShieldReadyAt || !_stats.TrySpendStamina(WindShieldStaminaCost))
			return;
		_windShieldReadyAt = now + WindShieldCooldown;
		_windShieldActive = true;
		_stats.ExternalInvulnerable = true;

		// A short, wide, nearly straight column hugging the body (not a cone), parented to the
		// player so it moves with them; drawn over the player so they read as inside it.
		var shield = new Metroidvania.World.Tornado
		{
			Height = 110f,
			TipRadius = 34f,
			TopRadius = 48f,
			ConePower = 0.3f,
			BandCount = 7f,
			ThicknessBottom = 7f,
			ThicknessTop = 10f,
			Flatten = 0.35f,
			SwayAmplitude = 4f,
			HitHalfWidth = 40f,
			Speed = 0f,
			Lifetime = WindShieldDuration,
			GrowTime = 0.15f,
			FadeTime = 0.25f,
			TickInterval = 0.25f,
			ZIndex = 1,
		};
		shield.Setup(Vector2.Right, Mathf.Max(1, Mathf.RoundToInt(_stats.AttackPower * WindShieldDamageMultiplier)), _currentElement);
		AddChild(shield);
		shield.Position = new Vector2(0f, BodyHalfHeight());

		await ToSignal(GetTree().CreateTimer(WindShieldDuration), SceneTreeTimer.SignalName.Timeout);
		if (!IsInstanceValid(this))
			return;
		_windShieldActive = false;
		_stats.ExternalInvulnerable = _dodgeIframesActive;
	}

	private async void CastHurricane()
	{
		double now = Time.GetTicksMsec() / 1000.0;
		int needed = Mathf.CeilToInt(_stats.MaxStamina * HurricaneStaminaFraction);
		if (now < _hurricaneReadyAt || _stats.CurrentStamina < needed || _camera is null)
			return;
		_stats.SpendStaminaClamped(_stats.MaxStamina);
		_hurricaneReadyAt = now + HurricaneCooldown;
		_isCastingSpell = true;
		DamageElement element = _currentElement;

		await ToSignal(GetTree().CreateTimer(TornadoCastDelay), SceneTreeTimer.SignalName.Timeout);
		if (!IsInstanceValid(this) || _isDead || GetTree().CurrentScene is not Node scene)
			return;

		// Sized from what the camera shows right now: the funnel's point sits at the bottom-centre
		// of the screen and it opens up to cover the whole view.
		Vector2 view = GetViewport().GetVisibleRect().Size / _camera.Zoom;
		Vector2 screenCenter = _camera.GetScreenCenterPosition();
		float height = view.Y * 1.02f;
		var hurricane = new Metroidvania.World.Tornado
		{
			Height = height,
			TipRadius = 40f,
			TopRadius = view.X * 0.43f,
			ConePower = 0.35f,
			BandCount = Mathf.Round(height / 30f),
			ThicknessBottom = 14f,
			ThicknessTop = 46f,
			// Rounder, thinner rings than the default proportions: very thick lines on very flat
			// ellipses fold over themselves at the ring ends (wedge artifacts).
			Flatten = 0.24f,
			SwayAmplitude = 12f,
			HitHalfWidth = view.X * 0.5f,
			Speed = 0f,
			Lifetime = HurricaneDuration,
			GrowTime = 0.35f,
			FadeTime = 0.45f,
			TickInterval = HurricaneTickInterval,
			ZIndex = 2,
		};
		hurricane.Setup(Vector2.Right, Mathf.Max(1, Mathf.RoundToInt(_stats.AttackPower * HurricaneDamageMultiplier)), element);
		scene.AddChild(hurricane);
		hurricane.GlobalPosition = screenCenter + new Vector2(0f, view.Y * 0.5f);

		await ToSignal(GetTree().CreateTimer(Mathf.Max(0f, SpellAnimDuration - TornadoCastDelay)), SceneTreeTimer.SignalName.Timeout);
		if (IsInstanceValid(this))
			_isCastingSpell = false;
	}

	// Plays the "spell" clip and lobs the spiders' PoisonSpit forward, retargeted at enemies (its
	// mask hits world + enemies, not the player, and its puddle poisons the "enemy" group).
	private async void CastPoisonSpit()
	{
		double now = Time.GetTicksMsec() / 1000.0;
		if (PoisonSpitScene is null || now < _poisonSpitReadyAt || !_stats.TrySpendStamina(PoisonSpitStaminaCost))
			return;

		_isCastingSpell = true;
		_poisonSpitReadyAt = now + PoisonSpitCooldown;
		bool facingRight = _facingRight;

		await ToSignal(GetTree().CreateTimer(PoisonSpitCastDelay), SceneTreeTimer.SignalName.Timeout);
		if (!IsInstanceValid(this) || _isDead || GetTree().CurrentScene is not Node scene)
			return;

		var spit = PoisonSpitScene.Instantiate<Metroidvania.World.PoisonSpit>();
		// World (1) + enemies (4); not the player (2).
		spit.CollisionMask = 1u | 4u;
		spit.ContactDamage = _stats.AttackPower;
		spit.PoisonTickDamage = PoisonSpitTickDamage;
		spit.PuddleTargetGroup = "enemy";
		spit.PuddleCollisionMask = 4u;
		scene.AddChild(spit);
		spit.GlobalPosition = GlobalPosition + new Vector2(facingRight ? 20f : -20f, PoisonSpitSpawnYOffset);
		spit.Launch(new Vector2(facingRight ? PoisonSpitVelocity.X : -PoisonSpitVelocity.X, PoisonSpitVelocity.Y), _stats);

		await ToSignal(GetTree().CreateTimer(Mathf.Max(0f, SpellAnimDuration - PoisonSpitCastDelay)), SceneTreeTimer.SignalName.Timeout);
		if (IsInstanceValid(this))
			_isCastingSpell = false;
	}

	// Plays the "spell" clip and fires a Fireball straight ahead.
	private async void CastFireball()
	{
		double now = Time.GetTicksMsec() / 1000.0;
		if (now < _fireballReadyAt || !_stats.TrySpendStamina(FireballStaminaCost))
			return;

		_isCastingSpell = true;
		_fireballReadyAt = now + FireballCooldown;
		bool facingRight = _facingRight;

		await ToSignal(GetTree().CreateTimer(FireballCastDelay), SceneTreeTimer.SignalName.Timeout);
		if (!IsInstanceValid(this) || _isDead || GetTree().CurrentScene is not Node scene)
			return;

		var fireball = new Metroidvania.World.Fireball();
		fireball.Launch(new Vector2(facingRight ? 1f : -1f, 0f),
			Mathf.Max(1, Mathf.RoundToInt(_stats.AttackPower * FireballDamageMultiplier)), _stats);
		scene.AddChild(fireball);
		fireball.GlobalPosition = GlobalPosition + new Vector2(facingRight ? 24f : -24f, FireballSpawnYOffset);

		await ToSignal(GetTree().CreateTimer(Mathf.Max(0f, SpellAnimDuration - FireballCastDelay)), SceneTreeTimer.SignalName.Timeout);
		if (IsInstanceValid(this))
			_isCastingSpell = false;
	}

	// Px shaved off each side of the body while on a vertical ladder. The body is exactly one
	// 32 px cell wide, so in a one-cell ladder shaft the head snagged on the underside corner of
	// any ledge touching the shaft (even the floor the ladder leads to) and he stopped mid-climb.
	[Export] public float LadderBodyInset = 3f;
	private RectangleShape2D _standShapeNormal, _standShapeLadder;

	private void UpdateLadderBodyWidth()
	{
		if (_standShapeNormal is null)
		{
			if (_standCollision.Shape is not RectangleShape2D normal)
				return;
			_standShapeNormal = normal;
			_standShapeLadder = (RectangleShape2D)normal.Duplicate();
			_standShapeLadder.Size = new Vector2(normal.Size.X - 2f * LadderBodyInset, normal.Size.Y);
		}
		Shape2D want = _isClimbing && _ladder is { Horizontal: false } ? _standShapeLadder : _standShapeNormal;
		if (_standCollision.Shape != want)
			_standCollision.Shape = want;
	}

	// From the top of a ladder onto the floor beside it: lift the feet onto the floor's surface and
	// shift over it, only if the way is clear and there really is floor under the new spot.
	private bool TryStepOffLadderTop(float dir, float subir, Ladder escalera)
	{
		float dx = dir * ((_standShapeNormal?.Size.X ?? 32f) * 0.5f + escalera.Width * 0.5f);
		Transform2D t = GlobalTransform;
		if (TestMove(t, new Vector2(0f, subir)))
			return false;
		Transform2D arriba = t.Translated(new Vector2(0f, subir));
		if (TestMove(arriba, new Vector2(dx, 0f)))
			return false;
		if (!TestMove(arriba.Translated(new Vector2(dx, 0f)), new Vector2(0f, 4f)))
			return false;
		GlobalPosition += new Vector2(dx, subir);
		_isClimbing = false;
		_ladderGrabLockout = LadderJumpLockoutDuration;
		return true;
	}

	private float BodyHalfHeight() =>
		GetNodeOrNull<CollisionShape2D>("CollisionShape2D")?.Shape is RectangleShape2D rect ? rect.Size.Y / 2f
		: GetNodeOrNull<CollisionShape2D>("CollisionShape2D")?.Shape is CapsuleShape2D capsule ? capsule.Height / 2f
		: 30f;

	private async void RunThrust()
	{
		if (!_stats.TrySpendStamina(RunThrustStaminaCost))
			return;

		_attacking = true;
		_isRunThrusting = true;
		_canRunThrust = false;
		// The lunge uses the leaning, legs-tucked dash pose ("air_thrust") both in the air and on
		// the ground — it reads as a lunge either way; sheets without it fall back below.
		if (_sprite.SpriteFrames.HasAnimation("air_thrust"))
			_currentAttackAnimation = "air_thrust";
		else
			_currentAttackAnimation = _sprite.SpriteFrames.HasAnimation("run_thrust") ? "run_thrust" : "attack3";
		_runThrustDirection = _facingRight ? 1f : -1f;

		PlaySwingSound();

		RunThrustEffects(RunThrustDuration);

		if (RunThrustHitboxDelay > 0f)
			await ToSignal(GetTree().CreateTimer(RunThrustHitboxDelay), SceneTreeTimer.SignalName.Timeout);

		_hitboxShape.Size = RunThrustHitboxSize;
		_hitbox.Position = new Vector2(_runThrustDirection * (RunThrustHitboxSize.X / 2f), 0);
		_hitbox.Activate(_stats, element: _currentElement);

		// Two separate hitbox pulses (with a brief gap in between) so an enemy still standing
		// in the lunge's path when it re-activates takes a second tick of damage, instead of
		// Area2D's body_entered only ever firing once for a target that never left the shape.
		float remainingThrustTime = Mathf.Max(0f, RunThrustDuration - RunThrustHitboxDelay);
		float firstPulseTime = Mathf.Max(0f, remainingThrustTime - RunThrustSecondHitGap) / 2f;
		float secondPulseTime = Mathf.Max(0f, remainingThrustTime - firstPulseTime - RunThrustSecondHitGap);

		await ToSignal(GetTree().CreateTimer(firstPulseTime), SceneTreeTimer.SignalName.Timeout);
		_hitbox.Deactivate();

		if (RunThrustSecondHitGap > 0f)
			await ToSignal(GetTree().CreateTimer(RunThrustSecondHitGap), SceneTreeTimer.SignalName.Timeout);

		_hitbox.Activate(_stats, element: _currentElement);
		await ToSignal(GetTree().CreateTimer(secondPulseTime), SceneTreeTimer.SignalName.Timeout);
		_hitbox.Deactivate();

		_isRunThrusting = false;
		_attacking = false;
		Velocity = new Vector2(0f, Velocity.Y);

		await ToSignal(GetTree().CreateTimer(RunThrustCooldown), SceneTreeTimer.SignalName.Timeout);
		_canRunThrust = true;
	}

	// The Ctrl lunge's effect: the old Effect 5 piercing shockwave (it wraps the whole body and
	// opens into a wide arrowhead) rendered as a solid additive neon silhouette, so it matches the
	// rest of the neon kit, plus a dense run of afterimages for the lunge itself. The trail's
	// normal material comes back when the clip finishes (see the AnimationFinished hook in _Ready).
	private async void RunThrustEffects(float duration)
	{
		Color tint = ElementGhostColor();
		_weaponTrail.Material = NeonSilhouette.CreateMaterial(tint, RunThrustNeonIntensity);
		_weaponTrail.Rotation = 0f;
		_weaponTrail.Scale = WeaponTrailScale("thrust_05");
		_weaponTrail.Position = new Vector2(_weaponTrailBaseX, _weaponTrailBaseY);
		_weaponTrail.Visible = true;
		_weaponTrail.Stop();
		_weaponTrail.Play("thrust_05");

		float elapsed = 0f;
		while (elapsed < duration && IsInstanceValid(this) && _isRunThrusting)
		{
			SpawnGhost(DashGhostAlpha, DashGhostIntensity, DashGhostLifetime);
			float step = DashGhostInterval * 0.7f;
			await ToSignal(GetTree().CreateTimer(step), SceneTreeTimer.SignalName.Timeout);
			elapsed += step;
		}
	}

	private async void Attack()
	{
		if (!_stats.TrySpendStamina(AttackStaminaCost))
			return;

		_attacking = true;
		_attackRecovering = false;
		_inNormalSwing = true;
		int runId = ++_attackRunId;
		// In the air, sheets with their own air combo (air_attack1..3) swing that instead; it
		// reuses the matching ground hit's trail/pulses below via comboKey.
		if (!IsOnFloor() && _sprite.SpriteFrames.HasAnimation("air_attack1"))
		{
			_currentAttackAnimation = $"air_attack{_airComboStep + 1}";
			int airHits = 1;
			while (airHits < EffectiveComboHitCount && _sprite.SpriteFrames.HasAnimation($"air_attack{airHits + 1}"))
				airHits++;
			_airComboStep = (_airComboStep + 1) % airHits;
		}
		else
		{
			_currentAttackAnimation = $"attack{_comboStep + 1}";
			// Opening the combo while moving on the ground swings the running slash instead of
			// the planted attack1; the rest of the combo continues as usual.
			if (_comboStep == 0 && IsOnFloor() && Mathf.Abs(Velocity.X) > Speed * RunAttackSpeedThreshold
				&& _sprite.SpriteFrames.HasAnimation("run_attack"))
				_currentAttackAnimation = "run_attack";
			_comboStep = (_comboStep + 1) % EffectiveComboHitCount;
		}
		string comboKey = _currentAttackAnimation switch
		{
			"run_attack" => "attack1",
			_ when _currentAttackAnimation.StartsWith("air_") => _currentAttackAnimation[4..],
			_ => _currentAttackAnimation,
		};
		if (_currentAttackAnimation == "attack3" && IsOnFloor())
			SpawnDust("pierce_dust");
		// The combo's last hit always gets the bigger effort; the others only sometimes.
		if (comboKey == "attack3")
			VoiceBark("Remate");
		else
			VoiceBark("Ataque", AttackVoiceChance);
		_comboResetTimer = 0f;

		PlaySwingSound();

		_weaponPivot.RotationDegrees = WeaponSwingStartAngle;
		Tween swingTween = GetTree().CreateTween();
		swingTween.TweenProperty(_weaponPivot, "rotation_degrees", WeaponSwingEndAngle, AttackHitboxDelay + AttackDuration);

		// All three combo hits now get their own procedural trail instead of a pre-baked sprite:
		// attack1 traces the actual swing (RunSwordArcTrail), attack2 is its own quick circular
		// spin (RunSwordSpinTrail), attack3 is a forward-piercing thrust (RunSwordThrustTrail) —
		// see each method's comment for why none of them just reuse another one's shape. Started
		// here (not after the await below) so attack1's trail captures the windup portion of the
		// swing too.
		(Vector2[] sheetPath, Vector2 sheetTiming) = _currentAttackAnimation switch
		{
			"air_attack1" => (AirAttack1TrailPath, AirAttack1TrailTiming),
			"air_attack2" => (AirAttack2TrailPath, AirAttack2TrailTiming),
			"air_attack3" => (AirAttack3TrailPath, AirAttack3TrailTiming),
			"attack3" => (Attack3TrailPath, Attack3TrailTiming),
			"attack4" => (Attack4TrailPath, Attack4TrailTiming),
			"run_attack" => (RunAttackTrailPath, RunAttackTrailTiming),
			_ => (null, Vector2.Zero),
		};
		bool useSheetPath = sheetPath is { Length: >= 2 } && _sprite.SpriteFrames.HasAnimation(_currentAttackAnimation);
		bool useProceduralArcTrail = useSheetPath || comboKey is "attack1" or "attack2" or "attack3";
		if (useSheetPath)
			RunPathNeonTrail(_currentAttackAnimation, sheetPath, sheetTiming.Y, sheetTiming.X, 1.5f, 16);
		else if (comboKey == "attack1")
			RunSwordArcTrail(AttackHitboxDelay + AttackDuration);
		else if (comboKey == "attack2")
			RunSwordSpinTrail();
		else if (comboKey == "attack3")
			RunSwordThrustTrail();

		if (AttackHitboxDelay > 0f)
			await ToSignal(GetTree().CreateTimer(AttackHitboxDelay), SceneTreeTimer.SignalName.Timeout);

		_hitboxShape.Size = _hitboxBaseSize;
		_hitbox.Position = new Vector2(_facingRight ? AttackHitboxReach : -AttackHitboxReach, AttackHitboxYOffset);
		if (_currentAttackAnimation == "attack3")
			RunThrustVibration();

		if (!useProceduralArcTrail)
		{
			string comboTrail = WeaponTrailAnimation(comboKey);
			_weaponTrail.Scale = WeaponTrailScale(comboTrail);
			_weaponTrail.Position = new Vector2(_weaponTrailBaseX, _weaponTrailBaseY);
			_weaponTrail.Visible = true;
			_weaponTrail.Play(comboTrail);
		}

		int comboPulseCount = comboKey switch
		{
			"attack2" => 2,
			"attack3" => 3,
			"attack4" => 4,
			_ => 1,
		};

		if (comboPulseCount > 1)
		{
			await ComboMultiHit(comboPulseCount);
		}
		else
		{
			_hitbox.Activate(_stats, element: _currentElement, customImpactEffect: SpawnComboImpact);
			await ToSignal(GetTree().CreateTimer(AttackDuration), SceneTreeTimer.SignalName.Timeout);
			_hitbox.Deactivate();
		}


		Tween returnTween = GetTree().CreateTween();
		returnTween.TweenProperty(_weaponPivot, "rotation_degrees", WeaponRestAngle, 0.1f);

		_attackRecovering = true;
		float remainingAnimTime = Mathf.Max(0f, AttackAnimDuration - AttackHitboxDelay - AttackDuration);
		await ToSignal(GetTree().CreateTimer(remainingAnimTime), SceneTreeTimer.SignalName.Timeout);
		if (runId != _attackRunId)
			return;
		_attackRecovering = false;
		_inNormalSwing = false;
		_attacking = false;
		_comboResetTimer = ComboResetWindow;
	}

	// Attacking on the ground without stamina for the swing kicks instead: free, short and weak, but
	// it opens guards and knocks light enemies out of a windup. KickMaxInARow until there's stamina
	// for a swing again. It can't be dodged out of, so a whiff or a heavy enemy leaves the player open.
	[ExportGroup("Patada")]
	[Export] public int KickMaxInARow = 3;
	[Export] public float KickDamageMultiplier = 0.25f;
	[Export] public float KickPoiseDamage = 8f;
	// Seconds a guard stays open after being kicked.
	[Export] public float KickGuardOpenTime = 1.1f;
	// The "kick" clip runs at 16 fps with the leg out on frames 4-7.
	[Export] public float KickHitboxDelay = 0.25f;
	[Export] public float KickActiveTime = 0.12f;
	[Export] public float KickDuration = 0.66f;
	[Export] public Vector2 KickHitboxCenter = new(27f, -2f);
	[Export] public Vector2 KickHitboxSize = new(48f, 40f);
	[ExportGroup("")]
	private bool _isKicking;
	private int _kicksInARow;

	private async void Kick()
	{
		if (_kicksInARow >= KickMaxInARow || !_sprite.SpriteFrames.HasAnimation("kick"))
			return;

		_kicksInARow++;
		_attacking = true;
		_attackRecovering = false;
		_inNormalSwing = true;
		_isKicking = true;
		_attackRunId++;
		_comboStep = 0;
		_comboResetTimer = 0f;
		_currentAttackAnimation = "kick";
		// Chained kicks never leave the clip, so it has to be restarted by hand.
		_sprite.Play("kick");
		_sprite.SetFrameAndProgress(0, 0f);
		VoiceBark("Ataque", AttackVoiceChance);

		await ToSignal(GetTree().CreateTimer(KickHitboxDelay), SceneTreeTimer.SignalName.Timeout);
		_hitboxShape.Size = KickHitboxSize;
		_hitbox.Position = new Vector2(_facingRight ? KickHitboxCenter.X : -KickHitboxCenter.X, KickHitboxCenter.Y);
		_hitbox.BeforeHit = OnKickLanding;
		_hitbox.HitTarget += OnKickTarget;
		_hitbox.KnockbackFilter = body => body is not Metroidvania.World.Enemy { ShrugsOffKick: true };
		_hitbox.Activate(_stats, customImpactEffect: SpawnComboImpact, damageMultiplier: KickDamageMultiplier);
		await ToSignal(GetTree().CreateTimer(KickActiveTime), SceneTreeTimer.SignalName.Timeout);
		_hitbox.Deactivate();
		_hitbox.BeforeHit = null;
		_hitbox.HitTarget -= OnKickTarget;
		_hitbox.KnockbackFilter = null;
		_hitboxShape.Size = _hitboxBaseSize;

		await ToSignal(GetTree().CreateTimer(Mathf.Max(0f, KickDuration - KickHitboxDelay - KickActiveTime)), SceneTreeTimer.SignalName.Timeout);
		_isKicking = false;
		_inNormalSwing = false;
		_attacking = false;
	}

	private void OnKickLanding(Node2D body)
	{
		if (body is not Metroidvania.World.Enemy enemy || !enemy.OpenGuard(KickGuardOpenTime))
			return;
		Sfx.PlayAt(enemy, "Combat/Sword", "Sword Blocked");
		OnPoiseBroken();
	}

	// The kick's own poise damage, whatever sword is equipped (the wooden one doesn't break poise).
	private void OnKickTarget(Node2D body)
	{
		if (body is not Metroidvania.World.Enemy { ShrugsOffKick: false } enemy || enemy.Stats.CurrentHealth <= 0)
			return;
		enemy.OnKicked();
		if (enemy.TakePoiseDamage(KickPoiseDamage))
			OnPoiseBroken();
	}

	// Started with the swing, hit or miss: the recordings open with about 0.15 s of near silence, the
	// same as AttackHitboxDelay, so the whoosh itself lands on the cut.
	private void PlaySwingSound() => Sfx.Play(this, "Combat/Sword", "Sword Attack");

	// A roll or dash started in a swing's recovery ends it on the spot. Rolling out also drops the
	// combo, so the next swing opens with attack1.
	private void CancelAttackRecovery()
	{
		if (!_attackRecovering)
			return;
		_attackRunId++;
		_attackRecovering = false;
		_inNormalSwing = false;
		_attacking = false;
		_comboStep = 0;
		_airComboStep = 0;
		_comboResetTimer = 0f;
	}

	// Jitters only the sprite along X (alternating forward/back from its rest spot) and always puts
	// it back, so the body, hitbox and trails never move.
	private async void RunThrustVibration()
	{
		if (ThrustVibrationAmplitude <= 0f || ThrustVibrationDuration <= 0f)
			return;

		Vector2 rest = _sprite.Position;
		float elapsed = 0f;
		bool forward = true;
		while (elapsed < ThrustVibrationDuration && IsInstanceValid(this) && _attacking)
		{
			_sprite.Position = rest + new Vector2(forward ? ThrustVibrationAmplitude : -ThrustVibrationAmplitude * 0.5f, 0f);
			forward = !forward;
			float step = Mathf.Max(ThrustVibrationInterval, 0.01f);
			await ToSignal(GetTree().CreateTimer(step), SceneTreeTimer.SignalName.Timeout);
			elapsed += step;
		}
		if (IsInstanceValid(this))
			_sprite.Position = rest;
	}

	// A single swing while hanging on a ladder: the climber stops in place (see the _isClimbing
	// branch), swings in the facing direction, then can climb again once the clip ends.
	private async void LadderAttack()
	{
		if (!_stats.TrySpendStamina(AttackStaminaCost))
			return;

		_attacking = true;
		_isLadderAttacking = true;
		_currentAttackAnimation = "ladder_attack";
		_sprite.Stop();
		_sprite.Play("ladder_attack");
		RunPathNeonTrail("ladder_attack", LadderAttackTrailPath, LadderAttackTrailTiming.Y, LadderAttackTrailTiming.X, 1.5f, 14);

		PlaySwingSound();

		if (LadderAttackHitDelay > 0f)
			await ToSignal(GetTree().CreateTimer(LadderAttackHitDelay), SceneTreeTimer.SignalName.Timeout);

		_hitboxShape.Size = _hitboxBaseSize;
		_hitbox.Position = new Vector2(_facingRight ? AttackHitboxReach : -AttackHitboxReach, AttackHitboxYOffset);
		_hitbox.Activate(_stats, element: _currentElement);
		await ToSignal(GetTree().CreateTimer(AttackDuration), SceneTreeTimer.SignalName.Timeout);
		_hitbox.Deactivate();

		float clipLength = _sprite.SpriteFrames.GetFrameCount("ladder_attack") / (float)_sprite.SpriteFrames.GetAnimationSpeed("ladder_attack");
		float remaining = Mathf.Max(0f, clipLength - LadderAttackHitDelay - AttackDuration);
		await ToSignal(GetTree().CreateTimer(remaining), SceneTreeTimer.SignalName.Timeout);
		_isLadderAttacking = false;
		_attacking = false;
	}

	private async void CrouchAttack() => await RunSingleAttack("crouch_attack", "slash_vertical", CrouchWeaponTrailYOffset);

	// Returns whether the attack actually landed/spent stamina — callers use this to skip their
	// own cooldown when it didn't (matches how every other stamina-gated move, e.g. UpAttack,
	// only locks out after actually committing to the attack).
	private async Task<bool> RunSingleAttack(string animationName, string trailAnimation, float trailYOffset = 0f)
	{
		if (!_stats.TrySpendStamina(AttackStaminaCost))
			return false;

		_attacking = true;
		_attackRecovering = false;
		_inNormalSwing = true;
		int runId = ++_attackRunId;
		_currentAttackAnimation = animationName;

		PlaySwingSound();

		if (AttackHitboxDelay > 0f)
			await ToSignal(GetTree().CreateTimer(AttackHitboxDelay), SceneTreeTimer.SignalName.Timeout);

		_hitboxShape.Size = _hitboxBaseSize;
		_hitbox.Position = new Vector2(_facingRight ? AttackHitboxReach : -AttackHitboxReach, 0);
		_hitbox.Activate(_stats, element: _currentElement);

		if (animationName == "crouch_attack")
		{
			if (CrouchTrailPath.Length >= 2 && _sprite.SpriteFrames.HasAnimation("crouch_attack"))
				RunPathNeonTrail("crouch_attack", CrouchTrailPath, CrouchTrailTiming.Y, CrouchTrailTiming.X, 1.3f, 12);
			else
				RunCrouchArcTrail();
		}
		else
		{
			_weaponTrail.Scale = new Vector2(2.904f, 2.904f);
			_weaponTrail.Position = new Vector2(_weaponTrailBaseX, _weaponTrailBaseY + trailYOffset);
			_weaponTrail.Visible = true;
			_weaponTrail.Play(trailAnimation);
		}

		await ToSignal(GetTree().CreateTimer(AttackDuration), SceneTreeTimer.SignalName.Timeout);
		_hitbox.Deactivate();

		_attackRecovering = true;
		float remainingAnimTime = Mathf.Max(0f, AttackAnimDuration - AttackHitboxDelay - AttackDuration);
		await ToSignal(GetTree().CreateTimer(remainingAnimTime), SceneTreeTimer.SignalName.Timeout);
		if (runId == _attackRunId)
		{
			_attackRecovering = false;
			_inNormalSwing = false;
			_attacking = false;
		}
		return true;
	}

	// The charged attack's neon trail: draws a smooth curve through ChargedTrailPath (the blade
	// tip measured per frame of the "charged_attack" sheet), revealed over ChargedTrailDrawTime
	// so it rides along with the sprite's own sweep instead of a canned smear. Reuses the
	// SwordArc lines/sparks (same additive neon look as attack1), just thicker.
	private void RunChargedNeonTrail() =>
		RunPathNeonTrail("charged_attack", ChargedTrailPath, ChargedTrailDrawTime, 0f, 2.2f, 24);

	// Shared by the charged attack and the air combo: path is in the given clip's own frame-pixel
	// space, revealed over drawTime after an optional delay (to line up with the frame where the
	// sheet's swing actually happens).
	private async void RunPathNeonTrail(string animation, Vector2[] path, float drawTime, float delay, float widthMul, int sparkAmount)
	{
		if (path is null || path.Length < 2 || !_sprite.SpriteFrames.HasAnimation(animation))
			return;

		int runId = ++_swordArcRunId;
		if (delay > 0f)
		{
			await ToSignal(GetTree().CreateTimer(delay), SceneTreeTimer.SignalName.Timeout);
			if (!IsInstanceValid(this) || runId != _swordArcRunId)
				return;
		}
		Color tint = ElementTint();

		// Sheet pixel -> Visual-local (the lines live under Visual, so facing flips for free).
		Vector2 frameSize = _sprite.SpriteFrames.GetFrameTexture(animation, 0).GetSize();
		Vector2 ToVisual(Vector2 px) => _sprite.Position + (px - frameSize / 2f + _sprite.Offset) * _sprite.Scale - _swordArcCore.Position;

		const int samplesPerSegment = 8;
		var curve = new List<Vector2>();
		for (int i = 0; i < path.Length - 1; i++)
		{
			Vector2 pre = ToVisual(path[Mathf.Max(i - 1, 0)]);
			Vector2 a = ToVisual(path[i]);
			Vector2 b = ToVisual(path[i + 1]);
			Vector2 post = ToVisual(path[Mathf.Min(i + 2, path.Length - 1)]);
			for (int s = 0; s < samplesPerSegment; s++)
				curve.Add(a.CubicInterpolate(b, pre, post, s / (float)samplesPerSegment));
		}
		curve.Add(ToVisual(path[^1]));

		_swordArcPoints.Clear();
		_swordArcCore.Points = System.Array.Empty<Vector2>();
		_swordArcGlow.Points = System.Array.Empty<Vector2>();
		_swordArcCore.Modulate = tint;
		_swordArcGlow.Modulate = tint;
		_swordArcCore.Width = _swordArcBaseCoreWidth * widthMul;
		_swordArcGlow.Width = _swordArcBaseGlowWidth * widthMul;
		PrepareTrailSparks(sparkAmount, tint);
		_swordArcSparks.Emitting = true;

		float elapsed = 0f;
		while (true)
		{
			float progress = Mathf.Clamp(elapsed / Mathf.Max(drawTime, 0.01f), 0f, 1f);
			int count = Mathf.Max(2, Mathf.CeilToInt(curve.Count * progress));
			Vector2[] shown = curve.GetRange(0, count).ToArray();
			_swordArcCore.Points = shown;
			_swordArcGlow.Points = shown;
			_swordArcSparks.Position = shown[^1];
			if (progress >= 1f)
				break;

			await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
			if (!IsInstanceValid(this) || runId != _swordArcRunId)
				return;
			elapsed += (float)GetPhysicsProcessDeltaTime();
		}

		_swordArcSparks.Emitting = false;
		await ToSignal(GetTree().CreateTimer(0.06f), SceneTreeTimer.SignalName.Timeout);
		if (!IsInstanceValid(this) || runId != _swordArcRunId)
			return;
		Tween fadeTween = CreateTween();
		fadeTween.TweenProperty(_swordArcCore, "modulate:a", 0f, 0.18f);
		fadeTween.Parallel().TweenProperty(_swordArcGlow, "modulate:a", 0f, 0.18f);
	}

	// attack1's own procedural trail: instead of WeaponTrail's pre-baked smear sprite, this
	// literally traces the blade tip's position while _weaponPivot swings, so the streak always
	// matches the real swing's speed/arc instead of a canned animation playing at its own fixed
	// pace. _swordArcRunId guards the fade-out below against a second swing starting before it
	// finishes (shouldn't happen given _attacking's own gating, but it's a cheap guard).
	private async void RunSwordArcTrail(float duration)
	{
		int runId = ++_swordArcRunId;
		Color tint = ElementTint();

		_swordArcPoints.Clear();
		_swordArcCore.Points = System.Array.Empty<Vector2>();
		_swordArcGlow.Points = System.Array.Empty<Vector2>();
		_swordArcCore.Modulate = tint;
		_swordArcGlow.Modulate = tint;
		_swordArcCore.Width = _swordArcBaseCoreWidth * 1.5f;
		_swordArcGlow.Width = _swordArcBaseGlowWidth * 1.5f;
		PrepareTrailSparks(14, tint);
		_swordArcSparks.Emitting = true;

		float elapsed = 0f;
		while (elapsed < duration)
		{
			Vector2 tip = _weaponPivot.Position + Vector2.Right.Rotated(-_weaponPivot.Rotation) * SwordArcTrailRadius;
			// attack2's combo hit-stop (see ComboMultiHit) briefly drops Engine.TimeScale near 0
			// without pausing this loop's own frame ticks — without this check, the barely-moving
			// tip during that freeze piles up a knot of near-duplicate points, reading as a kink/
			// cut in the line once time resumes. Skipping points that haven't actually moved keeps
			// the line paused-but-smooth through the freeze instead.
			if (_swordArcPoints.Count == 0 || _swordArcPoints[^1].DistanceSquaredTo(tip) > MinSwordArcPointSpacing * MinSwordArcPointSpacing)
			{
				_swordArcPoints.Add(tip);
				_swordArcCore.Points = _swordArcPoints.ToArray();
				_swordArcGlow.Points = _swordArcPoints.ToArray();
			}
			_swordArcSparks.Position = tip;

			await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
			if (!IsInstanceValid(this) || runId != _swordArcRunId)
				return;
			elapsed += (float)GetPhysicsProcessDeltaTime();
		}

		_swordArcSparks.Emitting = false;
		Tween fadeTween = CreateTween();
		fadeTween.TweenProperty(_swordArcCore, "modulate:a", 0f, 0.08f);
		fadeTween.Parallel().TweenProperty(_swordArcGlow, "modulate:a", 0f, 0.08f);
	}

	// attack2's own thing: its old bought trail ("Effect 1", see WeaponTrailSpriteFrames.tres's
	// slash_horizontal_09) was a near-full circular spin, not a scaled copy of attack1's straight
	// diagonal swipe ("Effect 7") — so this traces an independent sweep around the weapon hand
	// instead of reusing RunSwordArcTrail's _weaponPivot-following logic. The crouch attack reuses
	// this same crescent-sweep idea (see RunCrouchArcTrail) with its own tighter numbers rather
	// than duplicating the loop.
	private async void RunSwordSpinTrail()
	{
		Color tint = ElementTint();
		await RunSwordCrescentTrail(SwordSpinRadius, SwordSpinDegrees, SwordSpinDuration, tint, widthMul: 1.5f, sparkAmount: 20);
	}

	// The crouch attack's own trail: unlike attack2's invented circle (RunSwordCrescentTrail),
	// this actually swings _weaponPivot through a shallow angle range and traces THAT real
	// rotation — same idea as RunSwordArcTrail (attack1), just its own smaller/lower arc and
	// centered CrouchWeaponTrailYOffset lower to match the crouched stance. RunSingleAttack
	// (crouch_attack's only caller) never otherwise touches _weaponPivot, so this owns driving
	// the swing tween itself, including restoring it to WeaponRestAngle afterward.
	private async void RunCrouchArcTrail()
	{
		Color tint = ElementTint();

		_weaponPivot.RotationDegrees = CrouchSwingStartAngle;
		Tween swingTween = GetTree().CreateTween();
		swingTween.TweenProperty(_weaponPivot, "rotation_degrees", CrouchSwingEndAngle, CrouchArcDuration);

		int runId = ++_swordArcRunId;
		_swordArcPoints.Clear();
		_swordArcCore.Points = System.Array.Empty<Vector2>();
		_swordArcGlow.Points = System.Array.Empty<Vector2>();
		_swordArcCore.Modulate = tint;
		_swordArcGlow.Modulate = tint;
		_swordArcCore.Width = _swordArcBaseCoreWidth;
		_swordArcGlow.Width = _swordArcBaseGlowWidth;
		PrepareTrailSparks(12, tint);
		_swordArcSparks.Emitting = true;

		Vector2 center = _weaponPivot.Position + new Vector2(0f, CrouchWeaponTrailYOffset);

		float elapsed = 0f;
		while (elapsed < CrouchArcDuration)
		{
			Vector2 tip = center + Vector2.Right.Rotated(-_weaponPivot.Rotation) * CrouchArcRadius;
			if (_swordArcPoints.Count == 0 || _swordArcPoints[^1].DistanceSquaredTo(tip) > MinSwordArcPointSpacing * MinSwordArcPointSpacing)
			{
				_swordArcPoints.Add(tip);
				_swordArcCore.Points = _swordArcPoints.ToArray();
				_swordArcGlow.Points = _swordArcPoints.ToArray();
			}
			_swordArcSparks.Position = tip;

			await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
			if (!IsInstanceValid(this) || runId != _swordArcRunId)
				return;
			elapsed += (float)GetPhysicsProcessDeltaTime();
		}

		_swordArcSparks.Emitting = false;
		Tween fadeTween = CreateTween();
		fadeTween.TweenProperty(_swordArcCore, "modulate:a", 0f, 0.08f);
		fadeTween.Parallel().TweenProperty(_swordArcGlow, "modulate:a", 0f, 0.08f);

		Tween restoreTween = GetTree().CreateTween();
		restoreTween.TweenProperty(_weaponPivot, "rotation_degrees", WeaponRestAngle, 0.1f);
	}

	// Shared crescent-sweep tracer: builds an arc of `sweepDegrees` around WeaponPivot's origin
	// over `duration`, with the unswept gap centered behind the character (180°, since 0°=front)
	// so any sweep amount reads as a "C" bulging forward rather than a bowl open at the top. Used
	// by both RunSwordSpinTrail (attack2) and RunCrouchArcTrail with different numbers instead of
	// each duplicating this loop.
	private async Task RunSwordCrescentTrail(float radius, float sweepDegrees, float duration, Color tint, float widthMul, int sparkAmount)
	{
		int runId = ++_swordArcRunId;

		_swordArcPoints.Clear();
		_swordArcCore.Points = System.Array.Empty<Vector2>();
		_swordArcGlow.Points = System.Array.Empty<Vector2>();
		_swordArcCore.Modulate = tint;
		_swordArcGlow.Modulate = tint;
		_swordArcCore.Width = _swordArcBaseCoreWidth * widthMul;
		_swordArcGlow.Width = _swordArcBaseGlowWidth * widthMul;
		PrepareTrailSparks(sparkAmount, tint);
		_swordArcSparks.Emitting = true;

		// No _facingRight branch needed: Visual's own scale flip already mirrors these
		// Visual-local points for facing left (same as RunSwordArcTrail), and a crescent traced
		// either way still reads as a crescent once mirrored.
		Vector2 center = _weaponPivot.Position;
		float startAngleDeg = 180f - (sweepDegrees + 360f) / 2f;

		float elapsed = 0f;
		while (elapsed < duration)
		{
			float t = Mathf.Clamp(elapsed / duration, 0f, 1f);
			float angleRad = Mathf.DegToRad(startAngleDeg + sweepDegrees * t);
			Vector2 tip = center + Vector2.Right.Rotated(angleRad) * radius;
			if (_swordArcPoints.Count == 0 || _swordArcPoints[^1].DistanceSquaredTo(tip) > MinSwordArcPointSpacing * MinSwordArcPointSpacing)
			{
				_swordArcPoints.Add(tip);
				_swordArcCore.Points = _swordArcPoints.ToArray();
				_swordArcGlow.Points = _swordArcPoints.ToArray();
			}
			_swordArcSparks.Position = tip;

			await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
			if (!IsInstanceValid(this) || runId != _swordArcRunId)
				return;
			elapsed += (float)GetPhysicsProcessDeltaTime();
		}

		_swordArcSparks.Emitting = false;
		Tween fadeTween = CreateTween();
		fadeTween.TweenProperty(_swordArcCore, "modulate:a", 0f, 0.08f);
		fadeTween.Parallel().TweenProperty(_swordArcGlow, "modulate:a", 0f, 0.08f);
	}

	// attack3 (the finisher, "la estocada"): a straight piercing beam that grows forward from the
	// blade instead of an arc or a spin — it's a lunge, not a swing, so the trail should shoot
	// out and hold rather than sweep. Same taper (thin at the hilt, thick at the tip) as the
	// other two comes for free from the WidthCurve set up in _Ready.
	private async void RunSwordThrustTrail()
	{
		int runId = ++_swordArcRunId;
		Color tint = ElementTint();

		_swordArcCore.Modulate = tint;
		_swordArcGlow.Modulate = tint;
		_swordArcSparks.Modulate = tint;
		_swordArcCore.Width = _swordArcBaseCoreWidth * 1.4f;
		_swordArcGlow.Width = _swordArcBaseGlowWidth * 1.4f;

		Vector2 basePoint = _weaponPivot.Position;

		float elapsed = 0f;
		while (elapsed < SwordThrustExtendDuration)
		{
			float t = Mathf.Clamp(elapsed / SwordThrustExtendDuration, 0f, 1f);
			Vector2 tip = basePoint + Vector2.Right * SwordThrustReach * t;
			Vector2[] points = { basePoint, tip };
			_swordArcCore.Points = points;
			_swordArcGlow.Points = points;
			_swordArcSparks.Position = tip;

			await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
			if (!IsInstanceValid(this) || runId != _swordArcRunId)
				return;
			elapsed += (float)GetPhysicsProcessDeltaTime();
		}

		PrepareTrailSparks(18, tint);
		_swordArcSparks.Emitting = true;

		await ToSignal(GetTree().CreateTimer(SwordThrustHoldDuration), SceneTreeTimer.SignalName.Timeout);
		if (!IsInstanceValid(this) || runId != _swordArcRunId)
			return;

		_swordArcSparks.Emitting = false;
		Tween fadeTween = CreateTween();
		fadeTween.TweenProperty(_swordArcCore, "modulate:a", 0f, 0.1f);
		fadeTween.Parallel().TweenProperty(_swordArcGlow, "modulate:a", 0f, 0.1f);
	}

	private string WeaponTrailAnimation(string attackAnimation) => attackAnimation switch
	{
		"attack2" => _isFireImbued ? "slash_horizontal_09_fire" : "slash_horizontal_09",
		"attack3" => _isFireImbued ? "thrust_01_fire" : "thrust_01",
		_ => _isFireImbued ? "slash_horizontal_fire" : "slash_horizontal",
	};

	// The combo's three hits now use much bigger source canvases (Effect Pack #7) than every
	// other move sharing this same AnimatedSprite2D node (crouch/dash-thrust/run-thrust still
	// use the original tiny 48x48 smear frames), so the node's scale has to switch per-animation
	// instead of staying at one fixed value.
	private static Vector2 WeaponTrailScale(string trailAnimation) => trailAnimation switch
	{
		"slash_horizontal" or "slash_horizontal_fire" => new Vector2(0.84f, 0.84f),
		"slash_horizontal_09" or "slash_horizontal_09_fire" => new Vector2(0.756f, 0.756f),
		"thrust_01" or "thrust_01_fire" => new Vector2(1.1025f, 1.1025f),
		"thrust_05" or "thrust_05_fire" => new Vector2(1.155f, 1.155f),
		"thrust_02" or "thrust_02_fire" => new Vector2(0.82f, 0.82f),
		_ => new Vector2(2.904f, 2.904f),
	};

	// Shared by attack2 (2 pulses) and attack3 (3 pulses, the finisher): the hitbox re-activates
	// once per pulse, each landing its own hit-stop freeze, reading as a "thunk-thunk[-thunk]"
	// flurry instead of a single hit.
	private async Task ComboMultiHit(int pulseCount)
	{
		_inComboMultiHit = true;
		try
		{
			for (int i = 0; i < pulseCount; i++)
			{
				bool pulseHitLanded = false;
				void OnPulseHit() => pulseHitLanded = true;
				_hitbox.HitDealt += OnPulseHit;

				_hitbox.Activate(_stats, element: _currentElement, ignoreTargetInvulnerability: true, customImpactEffect: SpawnComboImpact);

				// Give the physics step a moment at normal speed to actually detect the overlap
				// and fire HitDealt before we freeze time out from under it.
				await ToSignal(GetTree().CreateTimer(HitStopDetectWindow), SceneTreeTimer.SignalName.Timeout);
				_hitbox.HitDealt -= OnPulseHit;
				if (!IsInstanceValid(this))
					return;

				// Whiffing shouldn't slow anything down — only a pulse that actually connected
				// earns its freeze.
				if (pulseHitLanded)
				{
					await HitStop(HitStopFreezeDuration);
					if (!IsInstanceValid(this))
						return;
				}

				_hitbox.Deactivate();

				bool isLastPulse = i == pulseCount - 1;
				if (!isLastPulse)
				{
					await ToSignal(GetTree().CreateTimer(HitStopGapDuration), SceneTreeTimer.SignalName.Timeout);
					if (!IsInstanceValid(this))
						return;
				}
			}
		}
		finally
		{
			_inComboMultiHit = false;
			if (IsInstanceValid(this))
				_hitbox.Deactivate();
		}
	}

	// Near-freezes the whole game for `duration` real seconds (the timer ignores TimeScale, or it
	// would be slowed by the freeze it's producing). Overlapping calls nest: time only resumes once
	// the last one ends, so a parry landing mid combo-freeze can't cut either short.
	private async Task HitStop(float duration)
	{
		if (duration <= 0f)
			return;
		_hitStopDepth++;
		Engine.TimeScale = HitStopFreezeScale;
		try
		{
			await ToSignal(GetTree().CreateTimer(duration, true, false, true), SceneTreeTimer.SignalName.Timeout);
		}
		finally
		{
			if (--_hitStopDepth == 0)
				Engine.TimeScale = 1.0;
		}
	}

	private float CurrentPoiseDamage()
	{
		// See OnKickTarget.
		if (_isKicking)
			return 0f;
		if (_isPounding)
			return PoundPoiseDamage;
		return PoiseDamageByAttack.TryGetValue(_currentAttackAnimation, out float poise) ? poise : DefaultPoiseDamage;
	}

	// Every landed sword hit: a hit-stop weighted by the move (combo pulses run their own), and a
	// small recoil away from a horizontal hit.
	private void OnSwordHitLanded()
	{
		float poise = CurrentPoiseDamage();
		if (!_inComboMultiHit)
		{
			float weight = Mathf.Clamp(poise / DefaultPoiseDamage, 1f, HeavyHitStopDuration / LightHitStopDuration);
			_ = HitStop(LightHitStopDuration * weight);
			ShakeCamera(HitDealtShake * weight, HitDealtShakeDuration);
		}
		if (!_isPounding && !_isUpAttacking)
		{
			_hitRecoilDirection = _facingRight ? -1f : 1f;
			_hitRecoilTimer = HitRecoilDuration;
		}
	}

	private void OnPoiseBroken()
	{
		_ = HitStop(PoiseBreakHitStopDuration);
		ShakeCamera(4f, 0.2f);
	}

	// Homemade replacement for the old bought impact_medium/impact_big sprite sheets: attack1 is
	// a quick light burst, attack2 medium, attack3 (the finisher) the biggest one with its own
	// flash. Passed to Hitbox.Activate as a customImpactEffect so this only changes the player's
	// own combo — every other Hitbox caller (enemies, bosses) is untouched.
	private void SpawnComboImpact(Vector2 point)
	{
		HitImpactBurst.ImpactTier tier = _currentAttackAnimation switch
		{
			"attack2" => HitImpactBurst.ImpactTier.Medium,
			"attack3" => HitImpactBurst.ImpactTier.Heavy,
			_ => HitImpactBurst.ImpactTier.Light,
		};
		HitImpactBurst.SpawnAt(this, point, tier);
		float intensity = tier == HitImpactBurst.ImpactTier.Heavy ? FinisherSparkIntensity : HitSparkIntensity;
		HitSparks.SpawnAt(this, point, SwingDirection(), intensity);
	}

	// Which way the blade was travelling for the hit that just landed — sparks fly that way.
	private Vector2 SwingDirection()
	{
		if (_isPounding)
			return Vector2.Down;
		if (_isUpAttacking)
			return Vector2.Up;
		return _facingRight ? Vector2.Right : Vector2.Left;
	}

	private async void OnKillingBlow()
	{
		ShakeCamera(KillShake, KillShakeDuration);
		HitSparks.SpawnAt(this, _hitbox.LastImpactPoint, SwingDirection(), KillSparkIntensity);
		HitImpactBurst.SpawnAt(this, _hitbox.LastImpactPoint, HitImpactBurst.ImpactTier.Heavy);
		await HitStop(KillHitStopDuration);
		// Slow-motion tail once the freeze ends — skipped if some other hit-stop is still holding
		// time, and only restored if nothing else changed TimeScale meanwhile.
		if (_hitStopDepth > 0 || KillSlowMoDuration <= 0f || !IsInstanceValid(this))
			return;
		Engine.TimeScale = KillSlowMoScale;
		await ToSignal(GetTree().CreateTimer(KillSlowMoDuration, true, false, true), SceneTreeTimer.SignalName.Timeout);
		if (_hitStopDepth == 0 && Mathf.IsEqualApprox(Engine.TimeScale, KillSlowMoScale))
			Engine.TimeScale = 1.0;
	}

	private async void UseHealFlask()
	{
		if (!_healFlask.TrySpendCharge(_stats))
			return;

		Sfx.Play(this, "Magic", "Firebuff"); // TODO: swap for a real potion/heal sound once we have one
		int runId = ++_healRunId;
		_healing = true;
		// The health lands on the clip's red flash (HealApplyFrame), not at its very end: a hit after
		// the swallow still cuts the animation, but the drink already counted.
		float fps = _sprite.SpriteFrames.HasAnimation("heal") ? (float)_sprite.SpriteFrames.GetAnimationSpeed("heal") : 12f;
		float applyAt = Mathf.Clamp(HealApplyFrame / Mathf.Max(fps, 1f), 0f, HealAnimDuration);
		await ToSignal(GetTree().CreateTimer(applyAt), SceneTreeTimer.SignalName.Timeout);
		if (!IsInstanceValid(this) || runId != _healRunId)
			return;
		if (!_isDead)
			_healFlask.ApplyHeal(_stats);
		float rest = HealAnimDuration - applyAt;
		if (rest > 0f)
			await ToSignal(GetTree().CreateTimer(rest), SceneTreeTimer.SignalName.Timeout);
		if (!IsInstanceValid(this) || runId != _healRunId)
			return;
		_healing = false;
	}

	// A real hit interrupts the drink: no health if it lands before the swallow (HealApplyFrame), and
	// the animation doesn't resume after the knockback.
	private void CancelHeal()
	{
		_healRunId++;
		_healing = false;
	}

	// Uses one of a consumable (quick bar or inventory). False — and nothing is spent — when none is
	// held or it can't be used right now (e.g. mid-transformation).
	public bool UseConsumable(Item item)
	{
		if (item is null || item.Type != ItemType.Consumable || _isTransforming || _isDead
			|| SaveManager.Instance.GetItemCount(item.Id) <= 0)
			return false;
		if (item.CallsAlly)
		{
			// The horn always sounds, whether or not anyone answers.
			Sfx.PlayAt(this, "World/Cuerno", "Cuerno", 1600f);
			return Metroidvania.World.PuntoAlathea.TryCall(this);
		}
		if (item.MareoDuracion > 0f)
		{
			SaveManager.Instance.ConsumeItem(item.Id);
			Sfx.PlayIfExistsAt(this, "Voice/Capataz", "Mordisco", 600f);
			Marear(item.MareoDuracion);
			SayThought(item.MareoPensamientos, ignoreCooldown: true);
			return true;
		}
		if (item.CuraFraccion > 0f)
		{
			SaveManager.Instance.ConsumeItem(item.Id);
			_curaRestante = item.CuraDuracion;
			_curaPorSegundo = _stats.MaxHealth * item.CuraFraccion / Mathf.Max(item.CuraDuracion, 0.01f);
			_curaAcumulada = 0f;
			_curaPendiente = Mathf.RoundToInt(_stats.MaxHealth * item.CuraFraccion);
			return true;
		}
		if (item.ResistenciaMultiplicador > 1f)
		{
			SaveManager.Instance.ConsumeItem(item.Id);
			Sfx.PlayIfExistsAt(this, "Voice/Capataz", "Mordisco", 600f);
			_resistenciaRestante = item.ResistenciaDuracion;
			_resistenciaMultiplicador = item.ResistenciaMultiplicador;
			_stats.RegenRateMultiplier = _resistenciaMultiplicador;
			return true;
		}
		if (item.ImbueElement == DamageElement.Normal)
			return false;
		SaveManager.Instance.ConsumeItem(item.Id);
		StartImbue(item.ImbueElement, item.ImbueDuration);
		return true;
	}

	// Timed consumable effects (life stone, stamina herb), counted down in TickConsumibles.
	private float _curaRestante;
	private float _curaPorSegundo;
	private float _curaAcumulada;
	private int _curaPendiente;
	private float _resistenciaRestante;
	private float _resistenciaMultiplicador = 1f;

	private void TickConsumibles(float dt)
	{
		if (_curaRestante > 0f)
		{
			float paso = Mathf.Min(dt, _curaRestante);
			_curaRestante -= dt;
			if (_isDead)
				_curaRestante = 0f;
			else
			{
				_curaAcumulada += _curaPorSegundo * paso;
				// The last tick hands over whatever rounding left, so it always restores the full amount.
				int entero = _curaRestante <= 0f ? _curaPendiente : Mathf.Min(Mathf.FloorToInt(_curaAcumulada), _curaPendiente);
				if (entero > 0)
				{
					_curaAcumulada -= entero;
					_curaPendiente -= entero;
					_stats.Heal(entero);
				}
			}
		}
		if (_resistenciaRestante > 0f)
		{
			_resistenciaRestante -= dt;
			if (_resistenciaRestante <= 0f || _isDead)
			{
				_resistenciaRestante = 0f;
				_resistenciaMultiplicador = 1f;
				_stats.RegenRateMultiplier = 1f;
			}
		}
	}

	// Resin: coats the blade in `element` for `duration` seconds (a fresh resin restarts the timer;
	// another element swaps over). Counted down in TickImbue; resting or dying clears it.
	private void StartImbue(DamageElement element, float duration)
	{
		_imbueTimeLeft = duration;
		SaveManager.Instance.SessionImbueTimeLeft = duration;
		if (element != _currentElement)
			SetElement(element);
	}

	// Set per map by LevelBootstrap.FreeElementCycle: F (quick_use) cycles the element instead of
	// using the quick-bar item.
	public bool FreeElementCycle { get; set; }

	// The pre-resin F cycle (Normal → Fire → Poison → Ice → Lightning → Normal), free and untimed:
	// _imbueTimeLeft stays 0 so TickImbue never expires it and the next map doesn't carry it over.
	private void CycleElementFree()
	{
		if (_isTransforming)
			return;
		_imbueTimeLeft = 0f;
		SaveManager.Instance.SessionImbueTimeLeft = 0f;
		SetElement(_currentElement switch
		{
			DamageElement.Normal => DamageElement.Fire,
			DamageElement.Fire => DamageElement.Poison,
			DamageElement.Poison => DamageElement.Ice,
			DamageElement.Ice => DamageElement.Lightning,
			_ => DamageElement.Normal,
		});
	}

	private void TickImbue(float dt)
	{
		if (_imbueTimeLeft <= 0f || _currentElement == DamageElement.Normal)
			return;
		_imbueTimeLeft -= dt;
		SaveManager.Instance.SessionImbueTimeLeft = Mathf.Max(0f, _imbueTimeLeft);
		if (_imbueTimeLeft <= 0f && !_isTransforming)
			SetElement(DamageElement.Normal);
		else if (_imbueTimeLeft <= 0f)
			_imbueTimeLeft = 0.1f;
	}

	private async void SetElement(DamageElement element)
	{
		if (_isTransforming)
			return;

		_currentElement = element;
		SaveManager.Instance.SessionElement = _currentElement;

		// Every switch plays the transformation; the new look lands when it ends.
		if (_currentElement == DamageElement.Fire)
		{
			_torchEquipped = false;
			SaveManager.Instance.SessionTorchEquipped = false;
		}
		_isTransforming = true;
		float duration = _currentElement == DamageElement.Normal ? TransformationOutDuration : TransformationInDuration;
		await ToSignal(GetTree().CreateTimer(duration), SceneTreeTimer.SignalName.Timeout);
		if (!IsInstanceValid(this))
			return;
		ApplyElementLook(_currentElement);
		// Sheets that swap SpriteFrames (FireSpriteFrames fallback) can leave the node on a clip the
		// new set lacks — reset to a name every set has.
		_sprite.Play("idle");
		_isFireImbued = _currentElement == DamageElement.Fire;
		_isTransforming = false;
	}

	// Swaps the everyday palette (the one the element looks fall back to), e.g. the young-Delfrad
	// palette in the tutorial.
	public void SetBasePalette(Material material)
	{
		_normalMaterial = material;
		ApplyElementLook(_currentElement);
		if (FireMaterial == null)
			_sprite.Material = material;
	}

	private void ApplyElementLook(DamageElement element)
	{
		if (FireMaterial != null)
		{
			_sprite.Material = element switch
			{
				DamageElement.Fire => FireMaterial,
				DamageElement.Poison => _poisonMaterial ?? _normalMaterial,
				DamageElement.Ice => _iceMaterial ?? _normalMaterial,
				DamageElement.Lightning => _lightningMaterial ?? _normalMaterial,
				_ => _normalMaterial,
			};
		}
		else if (FireSpriteFrames != null)
		{
			_sprite.SpriteFrames = element == DamageElement.Fire ? FireSpriteFrames : _normalSpriteFrames;
		}
	}

	// A copy of FireMaterial (same palette + flicker shader) with its blade colours — the last three
	// target colours — swapped for `blade`. Null when FireMaterial isn't a palette ShaderMaterial.
	private ShaderMaterial BuildBladeVariant(Color[] blade, float flicker)
	{
		if (FireMaterial is not ShaderMaterial fire || blade is null || blade.Length < 3)
			return null;
		var material = (ShaderMaterial)fire.Duplicate();
		Color[] targets = material.GetShaderParameter("target_colors").AsColorArray();
		if (targets.Length < 3)
			return null;
		for (int i = 0; i < 3; i++)
			targets[targets.Length - 3 + i] = blade[i];
		material.SetShaderParameter("target_colors", targets);
		material.SetShaderParameter("flicker_strength", flicker);
		return material;
	}

	// Per-element behaviour of the shared trail sparks (SwordArcSparks): fire = more embers drifting
	// up, ice = more fine frost slowly falling, lightning = fast short crackle (plus the bolts spawned
	// in UpdateLightningBolts); normal/poison keep the scene's original sparks.
	private void BuildElementSparkProcesses()
	{
		_baseSparkProcess = _swordArcSparks.ProcessMaterial as ParticleProcessMaterial;
		_baseSparkLifetime = (float)_swordArcSparks.Lifetime;
		if (_baseSparkProcess is null)
			return;

		_fireSparkProcess = (ParticleProcessMaterial)_baseSparkProcess.Duplicate();
		_fireSparkProcess.Gravity = new Vector3(0f, -150f, 0f);
		_fireSparkProcess.InitialVelocityMin = 30f;
		_fireSparkProcess.InitialVelocityMax = 130f;
		_fireSparkProcess.DampingMin = 10f;
		_fireSparkProcess.DampingMax = 30f;
		_fireSparkProcess.ScaleMin = 0.18f;
		_fireSparkProcess.ScaleMax = 0.5f;

		_iceSparkProcess = (ParticleProcessMaterial)_baseSparkProcess.Duplicate();
		_iceSparkProcess.Gravity = new Vector3(0f, 70f, 0f);
		_iceSparkProcess.InitialVelocityMin = 20f;
		_iceSparkProcess.InitialVelocityMax = 90f;
		_iceSparkProcess.DampingMin = 30f;
		_iceSparkProcess.DampingMax = 60f;
		_iceSparkProcess.ScaleMin = 0.08f;
		_iceSparkProcess.ScaleMax = 0.26f;

		_lightningSparkProcess = (ParticleProcessMaterial)_baseSparkProcess.Duplicate();
		_lightningSparkProcess.Gravity = Vector3.Zero;
		_lightningSparkProcess.InitialVelocityMin = 160f;
		_lightningSparkProcess.InitialVelocityMax = 340f;
		_lightningSparkProcess.ScaleMin = 0.1f;
		_lightningSparkProcess.ScaleMax = 0.3f;
	}

	private void PrepareTrailSparks(int baseAmount, Color tint)
	{
		_swordArcSparks.Modulate = tint;
		(ParticleProcessMaterial process, float lifetime, float multiplier) = _currentElement switch
		{
			DamageElement.Fire => (_fireSparkProcess, 0.6f, ElementSparkMultiplier),
			DamageElement.Ice => (_iceSparkProcess, 0.75f, ElementSparkMultiplier),
			DamageElement.Lightning => (_lightningSparkProcess, 0.18f, ElementSparkMultiplier),
			_ => (_baseSparkProcess, _baseSparkLifetime, 1f),
		};
		if (process is not null)
		{
			_swordArcSparks.ProcessMaterial = process;
			_swordArcSparks.Lifetime = lifetime;
		}
		_swordArcSparks.Amount = Mathf.Max(1, Mathf.RoundToInt(baseAmount * multiplier));
	}

	// Lightning imbue: while any trail's sparks are running, little jagged bolts crackle off the
	// spark point every LightningBoltInterval — short-lived additive zigzags in the trail's tint.
	private void UpdateLightningBolts(float delta)
	{
		if (_currentElement != DamageElement.Lightning || !_swordArcSparks.Emitting)
			return;
		_lightningBoltTimer -= delta;
		if (_lightningBoltTimer > 0f)
			return;
		_lightningBoltTimer = LightningBoltInterval;
		SpawnLightningBolt(_swordArcSparks.Position);
	}

	private void SpawnLightningBolt(Vector2 at)
	{
		var rng = new RandomNumberGenerator();
		rng.Randomize();
		Vector2 dir = Vector2.Right.Rotated(rng.RandfRange(0f, Mathf.Tau));
		Vector2 normal = new(-dir.Y, dir.X);
		float length = rng.RandfRange(10f, 24f);
		const int segments = 5;
		var points = new Vector2[segments + 1];
		for (int i = 0; i <= segments; i++)
		{
			float t = (float)i / segments;
			float jitter = i == 0 || i == segments ? 0f : rng.RandfRange(-4f, 4f);
			points[i] = at + dir * length * t + normal * jitter;
		}

		var bolt = new Line2D
		{
			Points = points,
			Width = rng.RandfRange(1.2f, 2.2f),
			DefaultColor = LightningElementTint.Lightened(0.35f),
			Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add },
			JointMode = Line2D.LineJointMode.Sharp,
		};
		_visual.AddChild(bolt);
		Tween fade = bolt.CreateTween();
		fade.TweenProperty(bolt, "modulate:a", 0f, 0.1f).SetDelay(0.03f);
		fade.TweenCallback(Callable.From(bolt.QueueFree));
	}

	private Color ElementTint() => _currentElement switch
	{
		DamageElement.Fire => new Color(1f, 0.55f, 0.2f, 1f),
		DamageElement.Poison => PoisonElementTint,
		DamageElement.Ice => IceElementTint,
		DamageElement.Lightning => LightningElementTint,
		_ => new Color(0.15f, 0.65f, 1f, 1f),
	};

	private Color ElementGhostColor() => _currentElement switch
	{
		DamageElement.Fire => DashGhostFireColor,
		DamageElement.Poison => PoisonElementTint,
		DamageElement.Ice => IceElementTint,
		DamageElement.Lightning => LightningElementTint,
		_ => DashGhostColor,
	};

	private void OnDied()
	{
		// Killed while the scene is being swapped out (hazard, fall, enemy hit during the fade):
		// ignore it — this whole scene is about to be freed, and the death screen would otherwise
		// show over the new map and call RespawnPlayer on a level that no longer exists.
		if (SceneFader.IsChangingScene)
			return;

		// Dying mid-Pound skips the rest of _PhysicsProcess (see the _isDead guard at its top),
		// which otherwise reaches EndPound() itself — without this, the 90° sprite/trail
		// rotation and the active hitbox would stay stuck through the death animation.
		_crystalEffect.Visible = false;
		EndPound();

		_isDead = true;
		_sprite.Play("death");
		// Only this player's own level may drive the respawn — never a scene that already replaced it.
		if (GetTree().CurrentScene is LevelBootstrap vision && vision.IsAncestorOf(this) && vision.IsVision)
		{
			// Her follow-up hits land on the corpse and fire Died again: only the first one counts,
			// or the second death screen calls back into a level that's already gone.
			if (!vision.VisionDeathHandled)
			{
				vision.VisionDeathHandled = true;
				DeathScreen.Instance.Show(vision.ReturnFromVision);
			}
			return;
		}
		if (GetTree().CurrentScene is LevelBootstrap level && level.IsAncestorOf(this))
		{
			SaveManager.Instance.DropEcosOnDeath(level.ScenePath, _lastFloorPosition ?? GlobalPosition);
			DeathScreen.Instance.Show(level.RespawnPlayer);
		}
	}

	// Brings _stats in line with the Ecos stat levels bought so far. Safe to call again after a
	// level-up (LevelUpUI): only the change since the last call is applied.
	public void ApplyStatLevels()
	{
		LevelingConfig config = LevelingConfig.Get();
		SaveManager save = SaveManager.Instance;
		int health = config.BonusFor(save.GetStatLevel(StatIds.Vitality), config.HealthPerLevel);
		int stamina = config.BonusFor(save.GetStatLevel(StatIds.Endurance), config.StaminaPerLevel);
		int attack = config.BonusFor(save.GetStatLevel(StatIds.Strength), config.AttackPerLevel);
		_stats.ApplyBonus(health - _levelHealthBonus, stamina - _levelStaminaBonus, attack - _levelAttackBonus, 0);
		_levelHealthBonus = health;
		_levelStaminaBonus = stamina;
		_levelAttackBonus = attack;
	}

	private void OnEcosChanged(int ecos) => _ecosHud?.SetEcos(ecos);
}
