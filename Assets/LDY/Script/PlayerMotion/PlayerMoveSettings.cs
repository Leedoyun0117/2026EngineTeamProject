using LDY.PlayerMotion.Core;
using UnityEngine;

namespace LDY.PlayerMotion {
    [CreateAssetMenu(menuName = "LDY/Player/Move Settings", fileName = ResourceName)]
    public sealed class PlayerMoveSettings : ScriptableObject {
        public const string ResourceName = "PlayerMoveSettings";

        // Default(0) | Ground(6) | Desk(8) | Object(9) | Gimmick(10)
        public const int DefaultStandableLayers = (1 << 0) | (1 << 6) | (1 << 8) | (1 << 9) | (1 << 10);

        private static PlayerMoveSettings _shared;

        [Header("수평 이동")]
        [SerializeField] [Range(1f, 12f)] private float maxSpeed = MotionTuning.Default.MaxSpeed;
        [SerializeField] [Range(0f, 0.5f)] private float accelTime = MotionTuning.Default.AccelTime;
        [SerializeField] [Range(0f, 0.5f)] private float decelTime = MotionTuning.Default.DecelTime;
        [SerializeField] [Range(0f, 1f)] private float airAccelMultiplier = MotionTuning.Default.AirAccelMultiplier;

        [Header("점프")]
        [SerializeField] [Range(0.5f, 6f)] private float jumpHeight = MotionTuning.Default.JumpHeight;
        [SerializeField] [Range(0.1f, 1f)] private float timeToApex = MotionTuning.Default.TimeToApex;
        [SerializeField] [Range(0.1f, 1f)] private float jumpCutMultiplier = MotionTuning.Default.JumpCutMultiplier;
        [SerializeField] [Range(0f, 0.3f)] private float coyoteTime = MotionTuning.Default.CoyoteTime;
        [SerializeField] [Range(0f, 0.3f)] private float jumpBufferTime = MotionTuning.Default.JumpBufferTime;

        [Header("중력")]
        [SerializeField] [Range(1f, 4f)] private float fallGravityMultiplier = MotionTuning.Default.FallGravityMultiplier;
        [SerializeField] [Range(4f, 30f)] private float maxFallSpeed = MotionTuning.Default.MaxFallSpeed;
        [SerializeField] [Range(0.1f, 1f)] private float apexGravityMultiplier = MotionTuning.Default.ApexGravityMultiplier;
        [SerializeField] [Range(0f, 5f)] private float apexSpeedThreshold = MotionTuning.Default.ApexSpeedThreshold;

        [Header("땅 판정")]
        [SerializeField] private LayerMask standableLayers = DefaultStandableLayers;
        [SerializeField] [Range(0.3f, 1f)] private float minGroundNormalY = 0.65f;
        [SerializeField] [Range(0f, 0.3f)] private float stepTolerance = 0.06f;

        public float MaxSpeed { get => maxSpeed; set => maxSpeed = value; }
        public float AccelTime { get => accelTime; set => accelTime = value; }
        public float DecelTime { get => decelTime; set => decelTime = value; }
        public float AirAccelMultiplier { get => airAccelMultiplier; set => airAccelMultiplier = value; }
        public float JumpHeight { get => jumpHeight; set => jumpHeight = value; }
        public float TimeToApex { get => timeToApex; set => timeToApex = value; }
        public float JumpCutMultiplier { get => jumpCutMultiplier; set => jumpCutMultiplier = value; }
        public float CoyoteTime { get => coyoteTime; set => coyoteTime = value; }
        public float JumpBufferTime { get => jumpBufferTime; set => jumpBufferTime = value; }
        public float FallGravityMultiplier { get => fallGravityMultiplier; set => fallGravityMultiplier = value; }
        public float MaxFallSpeed { get => maxFallSpeed; set => maxFallSpeed = value; }
        public float ApexGravityMultiplier { get => apexGravityMultiplier; set => apexGravityMultiplier = value; }
        public float ApexSpeedThreshold { get => apexSpeedThreshold; set => apexSpeedThreshold = value; }
        public int StandableLayers { get => standableLayers; set => standableLayers = value; }
        public float MinGroundNormalY { get => minGroundNormalY; set => minGroundNormalY = value; }
        public float StepTolerance { get => stepTolerance; set => stepTolerance = value; }

        public MotionTuning Tuning => new MotionTuning(maxSpeed, accelTime, decelTime, airAccelMultiplier,
            jumpHeight, timeToApex, fallGravityMultiplier, jumpCutMultiplier, maxFallSpeed, coyoteTime,
            jumpBufferTime, apexGravityMultiplier, apexSpeedThreshold);

        public static PlayerMoveSettings Shared {
            get {
                if (_shared != null)
                    return _shared;

                _shared = Resources.Load<PlayerMoveSettings>(ResourceName);
                if (_shared != null)
                    return _shared;

                Debug.LogWarning($"[PlayerMoveSettings] Resources/{ResourceName} 없음: 기본값으로 실행 " +
                                 "(LDY/Player/Movement/Create Settings Asset 메뉴로 만들 수 있음)");
                _shared = CreateInstance<PlayerMoveSettings>();
                _shared.hideFlags = HideFlags.DontSave;
                return _shared;
            }
        }

        public static PlayerMoveSettings Resolve(PlayerMoveSettings assigned) => assigned != null ? assigned : Shared;
    }
}
