using UnityEngine;

namespace LDY.Spider {
    [CreateAssetMenu(menuName = "LDY/Stage2/Spider Settings", fileName = "SpiderSettings")]
    public sealed class SpiderSettings : ScriptableObject {
        [Header("Follow")]
        [SerializeField] [Min(0f)] private float followMaxSpeed = 2.5f;
        [SerializeField] [Min(0.1f)] private float followAcceleration = 4f;

        [Header("Attack Timing")]
        [SerializeField] [Min(0f)] private float aimDuration = 0.4f;
        [SerializeField] [Min(0.05f)] private float raiseTime = 1f;
        [SerializeField] [Min(0f)] private float tremorTime = 0.35f;
        [SerializeField] [Min(0.02f)] private float stabTime = 0.2f;
        [SerializeField] [Min(0f)] private float trackSpeed = 6f;
        [SerializeField] [Min(0f)] private float holdTime = 2f;
        [SerializeField] [Min(0.1f)] private float retractTime = 1f;
        [SerializeField] [Min(0f)] private float cooldown = 1.2f;
        [SerializeField] [Min(0f)] private float targetError = 0.6f;

        [Header("Attack Shape")]
        [SerializeField] [Min(0f)] private float raiseHeight = 6f;
        [SerializeField] [Min(0f)] private float tremorAmplitude = 0.08f;
        [SerializeField] [Min(1f)] private float tremorHertz = 40f;
        [SerializeField] [Min(0f)] private float holdShake = 0.04f;
        [SerializeField] [Min(1f)] private float holdShakeHertz = 25f;
        [SerializeField] [Range(0.05f, 0.95f)] private float retractLiftShare = 0.4f;
        [SerializeField] [Min(0f)] private float retractRise = 3f;
        [SerializeField] [Min(0f)] private float retractArcHeight = 1.2f;
        [SerializeField] [Min(0.01f)] private float tipRadius = 0.25f;

        [Header("Stepping")]
        [SerializeField] [Min(0.1f)] private float stepThreshold = 1.5f;
        [SerializeField] [Min(0.05f)] private float stepTime = 0.35f;
        [SerializeField] [Min(0f)] private float stepHeight = 0.8f;

        [Header("Body")]
        [SerializeField] [Min(0f)] private float bobAmplitude = 0.12f;
        [SerializeField] [Min(0.1f)] private float bobPeriod = 3f;
        [SerializeField] [Min(0f)] private float leanDegrees = 3f;
        [SerializeField] [Min(0.1f)] private float leanRate = 8f;
        [SerializeField] [Min(0f)] private float impactAmplitude = 0.35f;
        [SerializeField] [Min(0.05f)] private float impactDuration = 0.35f;
        [SerializeField] [Min(0f)] private float glitchInterval = 6f;
        [SerializeField] [Min(0f)] private float glitchDuration = 0.15f;

        [Header("Attack Range")]
        [SerializeField] private LegReach[] legReach = {
            new LegReach(3.5f, 6.5f), new LegReach(2f, 5.5f), new LegReach(2f, 5.5f), new LegReach(3.5f, 6.5f)
        };
        [SerializeField] [Min(0.5f)] private float standoff = 4.5f;
        [SerializeField] [Min(0.01f)] private float arriveTolerance = 0.3f;

        [Header("Hurt")]
        [SerializeField] [Min(0f)] private float hurtTime = 0.8f;
        [SerializeField] [Min(0f)] private float hurtCooldown = 2.5f;
        [SerializeField] [Min(0f)] private float hurtRecoil = 0.6f;
        [SerializeField] [Min(0.05f)] private float hurtRecoilTime = 0.35f;
        [SerializeField] [Min(0f)] private float flailDegrees = 14f;
        [SerializeField] [Min(0.1f)] private float flailHertz = 7f;
        [SerializeField] [Min(0.01f)] private float hurtFrameTime = 0.1f;

        [Header("Flee")]
        [SerializeField] [Range(0.05f, 1f)] private float fleeTuckShare = 0.35f;
        [SerializeField] [Min(0f)] private float fleeTuckHang = 1.5f;
        [SerializeField] [Min(0.02f)] private float fleeGlitchInterval = 0.12f;
        [SerializeField] [Min(0.01f)] private float fleeGlitchDuration = 0.06f;

        [Header("Defeat")]
        [SerializeField] [Min(1)] private int seversToDefeat = 2;
        [SerializeField] [Min(0f)] private float fleeTime = 2.5f;
        [SerializeField] [Min(0f)] private float fleeDistance = 30f;
        [SerializeField] [Min(0f)] private float pieceLifetime = 5f;

        [Header("Death (곰덫 몸 접촉)")]
        [SerializeField] [Min(0f)] private float deathHold = 0.5f;
        [SerializeField] [Min(0f)] private float deathFade = 1f;

        [Header("Life (제자리 고정 거미의 생동감)")]
        [Tooltip("좌우 흔들림 진폭(칸). 몸은 고정점 기준 lifeMaxOffset 안에 머문다")]
        [SerializeField] [Min(0f)] private float swayAmplitudeX = 0.12f;
        [SerializeField] [Min(0.1f)] private float swayPeriodX = 4.3f;
        [Tooltip("위아래 숨쉬기 진폭(칸)")]
        [SerializeField] [Min(0f)] private float breathAmplitudeY = 0.08f;
        [SerializeField] [Min(0.1f)] private float breathPeriodY = 2.6f;
        [Tooltip("흔들림·숨쉬기·웅크림 합이 고정점에서 벗어날 수 있는 한계(칸)")]
        [SerializeField] [Min(0f)] private float lifeMaxOffset = 0.3f;
        [Tooltip("쉬는 동안 발끝을 살짝 드는 높이(칸)")]
        [SerializeField] [Min(0f)] private float toeLiftHeight = 0.18f;
        [Tooltip("한 다리가 발끝을 드는 간격(초). 다리마다 아래 차이가 더해져 박자가 다르다")]
        [SerializeField] [Min(0.3f)] private float toeLiftPeriod = 2.8f;
        [SerializeField] [Min(0f)] private float toePeriodSpread = 0.6f;
        [SerializeField] [Min(0.05f)] private float toeLiftDuration = 0.45f;
        [Tooltip("가끔 한 다리가 발 위치를 옮겨 딛는 간격 범위(초)")]
        [SerializeField] [Min(0.5f)] private float restepMinSeconds = 3f;
        [SerializeField] [Min(0.5f)] private float restepMaxSeconds = 6f;
        [Tooltip("옮겨 딛을 때 원래 발 위치에서 벗어나는 최대 거리(칸)")]
        [SerializeField] [Min(0f)] private float restepShift = 0.5f;
        [Tooltip("플레이어 쪽으로 몸을 기울이는 최대 각도(도)")]
        [SerializeField] [Min(0f)] private float lookLeanDegrees = 4f;
        [Tooltip("이 거리(칸) 안에서 가까울수록 더 기울인다")]
        [SerializeField] [Min(0.1f)] private float lookRange = 14f;
        [Tooltip("공격 예고 중 몸을 낮추는 깊이(칸)")]
        [SerializeField] [Min(0f)] private float crouchDepth = 0.25f;
        [Tooltip("찍는 순간 튕기듯 오르는 높이(칸)와 걸리는 시간(초)")]
        [SerializeField] [Min(0f)] private float springHeight = 0.2f;
        [SerializeField] [Min(0.01f)] private float springRiseTime = 0.1f;
        [SerializeField] [Min(0.01f)] private float springDecayTime = 0.35f;
        [Tooltip("공격 구역을 벗어나도 이 시간(초) 안에 돌아오면 안에 있던 것으로 본다(경계 떨림 방지)")]
        [SerializeField] [Min(0f)] private float zoneExitGrace = 0.3f;

        [Header("Telegraph Marker")]
        [SerializeField] [Min(0.1f)] private float markerBlinkHz = 6f;
        [SerializeField] [Range(0.05f, 1f)] private float markerStartScale = 0.25f;

        public float FollowMaxSpeed => followMaxSpeed;
        public float FollowAcceleration => followAcceleration;
        public float TipRadius => tipRadius;
        public float StepThreshold => stepThreshold;
        public float StepTime => stepTime;
        public float StepHeight => stepHeight;
        public float BobAmplitude => bobAmplitude;
        public float BobPeriod => bobPeriod;
        public float LeanDegrees => leanDegrees;
        public float LeanRate => leanRate;
        public float ImpactAmplitude => impactAmplitude;
        public float ImpactDuration => impactDuration;
        public float GlitchInterval => glitchInterval;
        public float GlitchDuration => glitchDuration;
        public float FleeDistance => fleeDistance;
        public float PieceLifetime => pieceLifetime;
        public float Standoff => standoff;
        public float HurtRecoil => hurtRecoil;
        public float HurtRecoilTime => hurtRecoilTime;
        public float FlailDegrees => flailDegrees;
        public float FlailHertz => flailHertz;
        public float HurtFrameTime => hurtFrameTime;
        public float FleeTuckShare => fleeTuckShare;
        public float FleeTuckHang => fleeTuckHang;
        public float FleeGlitchInterval => fleeGlitchInterval;
        public float FleeGlitchDuration => fleeGlitchDuration;
        public float DeathHold => deathHold;
        public float DeathFade => deathFade;
        public float MarkerBlinkHz => markerBlinkHz;
        public float MarkerStartScale => markerStartScale;

        public float RestepShift => restepShift;
        public float ZoneExitGrace => zoneExitGrace;

        public LifeTuning ToLifeTuning() {
            return new LifeTuning {
                SwayAmplitudeX = swayAmplitudeX, SwayPeriodX = swayPeriodX,
                BreathAmplitudeY = breathAmplitudeY, BreathPeriodY = breathPeriodY, MaxOffset = lifeMaxOffset,
                ToeLiftHeight = toeLiftHeight, ToeLiftPeriod = toeLiftPeriod, ToePeriodSpread = toePeriodSpread,
                ToeLiftDuration = toeLiftDuration, RestepMin = restepMinSeconds, RestepMax = restepMaxSeconds,
                RestepShift = restepShift, LookLeanDegrees = lookLeanDegrees, LookRange = lookRange,
                CrouchDepth = crouchDepth, SpringHeight = springHeight, SpringRiseTime = springRiseTime,
                SpringDecayTime = springDecayTime
            };
        }

        public SpiderBrainConfig ToBrainConfig(int legCount, CombatZone zone) {
            return new SpiderBrainConfig {
                LegCount = legCount,
                AimDuration = aimDuration,
                TelegraphTime = raiseTime + tremorTime,
                LockTime = raiseTime,
                StuckTime = holdTime,
                RetractTime = retractTime,
                Cooldown = cooldown,
                TargetError = targetError,
                SeversToDefeat = seversToDefeat,
                FleeTime = fleeTime,
                HurtTime = hurtTime,
                HurtCooldown = hurtCooldown,
                Reach = legReach.Length >= legCount ? legReach : null,
                Standoff = standoff,
                ArriveTolerance = arriveTolerance,
                Zone = zone
            };
        }

        public AttackMotionConfig ToAttackMotion() {
            return new AttackMotionConfig {
                RaiseHeight = raiseHeight,
                RaiseTime = raiseTime,
                TremorAmplitude = tremorAmplitude,
                TremorHertz = tremorHertz,
                StabTime = stabTime,
                FollowSpeed = trackSpeed,
                HoldShake = holdShake,
                HoldShakeHertz = holdShakeHertz,
                RetractLiftShare = retractLiftShare,
                RetractRise = retractRise,
                RetractArcHeight = retractArcHeight
            };
        }
    }
}
