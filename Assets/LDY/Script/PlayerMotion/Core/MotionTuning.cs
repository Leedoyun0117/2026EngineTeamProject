namespace LDY.PlayerMotion.Core {
    // 거리 단위는 칸(1유닛), 시간 단위는 초.
    public readonly struct MotionTuning {
        public static readonly MotionTuning Default = new MotionTuning(
            maxSpeed: 5.5f, accelTime: 0.08f, decelTime: 0.05f, airAccelMultiplier: 0.65f,
            jumpHeight: 2.8f, timeToApex: 0.36f, fallGravityMultiplier: 1.8f, jumpCutMultiplier: 0.5f,
            maxFallSpeed: 14f, coyoteTime: 0.1f, jumpBufferTime: 0.1f,
            apexGravityMultiplier: 0.6f, apexSpeedThreshold: 1.5f);

        public MotionTuning(float maxSpeed, float accelTime, float decelTime, float airAccelMultiplier,
            float jumpHeight, float timeToApex, float fallGravityMultiplier, float jumpCutMultiplier,
            float maxFallSpeed, float coyoteTime, float jumpBufferTime,
            float apexGravityMultiplier, float apexSpeedThreshold) {
            MaxSpeed = maxSpeed;
            AccelTime = accelTime;
            DecelTime = decelTime;
            AirAccelMultiplier = airAccelMultiplier;
            JumpHeight = jumpHeight;
            TimeToApex = timeToApex;
            FallGravityMultiplier = fallGravityMultiplier;
            JumpCutMultiplier = jumpCutMultiplier;
            MaxFallSpeed = maxFallSpeed;
            CoyoteTime = coyoteTime;
            JumpBufferTime = jumpBufferTime;
            ApexGravityMultiplier = apexGravityMultiplier;
            ApexSpeedThreshold = apexSpeedThreshold;
        }

        public float MaxSpeed { get; }
        public float AccelTime { get; }
        public float DecelTime { get; }
        public float AirAccelMultiplier { get; }
        public float JumpHeight { get; }
        public float TimeToApex { get; }
        public float FallGravityMultiplier { get; }
        public float JumpCutMultiplier { get; }
        public float MaxFallSpeed { get; }
        public float CoyoteTime { get; }
        public float JumpBufferTime { get; }
        public float ApexGravityMultiplier { get; }
        public float ApexSpeedThreshold { get; }

        public JumpLaunch Launch => JumpPhysics.FromHeightAndTime(JumpHeight, TimeToApex);
    }
}
