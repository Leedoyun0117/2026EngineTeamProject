using LDY.Hive.Core;
using UnityEngine;

namespace LDY.Hive {
    // 벌집과 벌 떼의 모든 수치. 값은 코드가 아니라 이 에셋에서 조절한다.
    [CreateAssetMenu(menuName = "LDY/Stage2/Hive Settings", fileName = "HiveSettings")]
    public sealed class HiveSettings : ScriptableObject {
        [Header("떨어짐")]
        [Tooltip("로프 끝점 속도(m/s)가 이 값 이상이면 떨어진다. 로프를 잡고 크게 흔들어야 넘는 값")]
        [SerializeField] [Min(0f)] private float fallSpeed = 6f;
        [Tooltip("로프 각도(수직 기준, 도)가 이 값 이상이면 떨어진다. 0이면 각도는 보지 않는다")]
        [SerializeField] [Min(0f)] private float fallAngleDegrees = 0f;
        [Tooltip("씬 시작 후 이 시간(초) 동안은 떨어짐을 판정하지 않는다(로프가 자리잡는 시간)")]
        [SerializeField] [Min(0f)] private float armDelay = 1f;
        [Tooltip("기준을 이 시간(초) 연속으로 넘어야 떨어진다(잡음 방지)")]
        [SerializeField] [Min(0f)] private float confirmTime = 0.05f;
        [Tooltip("끝점 속도를 매끄럽게 하는 평균 시간(초)")]
        [SerializeField] [Min(0.001f)] private float velocitySmoothing = 0.08f;
        [Tooltip("떨어질 때 중력 배율. 가로 속도는 0이고 로프 속도는 이어받지 않는다")]
        [SerializeField] [Min(0f)] private float gravityScale = 3f;
        [Tooltip("매달린 벌집의 접촉 사망 판정: 플레이어 발밑 이 거리 안에 Ground가 있어야 바닥에 서 있는 것으로 본다. 로프에 매달리거나 공중이면 죽지 않는다")]
        [SerializeField] [Min(0.01f)] private float groundProbeDistance = 0.15f;

        [Header("장식 벌(매달린 동안, 무해)")]
        [Tooltip("벌집 주위를 맴도는 장식 벌 수(2~3)")]
        [SerializeField] [Range(0, 6)] private int decorBeeCount = 3;
        [SerializeField] [Min(0.1f)] private float orbitRadius = 0.9f;
        [Tooltip("마리마다 반지름이 달라지는 비율(0.3이면 ±30%)")]
        [SerializeField] [Range(0f, 0.9f)] private float orbitRadiusSpread = 0.3f;
        [Tooltip("평균 각속도(rad/s). 작을수록 느리게 맴돈다")]
        [SerializeField] [Min(0.05f)] private float orbitAngularSpeed = 1.2f;
        [SerializeField] [Range(0f, 0.9f)] private float orbitSpeedSpread = 0.3f;
        [Tooltip("맴도는 방향을 바꾸는 간격(초)의 범위")]
        [SerializeField] [Min(0.5f)] private float orbitFlipMinSeconds = 3f;
        [SerializeField] [Min(0.5f)] private float orbitFlipMaxSeconds = 7f;
        [Tooltip("궤도의 세로 비율(1이면 원, 작으면 납작)")]
        [SerializeField] [Range(0.2f, 1f)] private float orbitSquash = 0.7f;
        [Tooltip("장식 벌이 궤도 위의 자기 자리를 따라가는 최고 속도")]
        [SerializeField] [Min(0.1f)] private float decorSpeed = 5f;
        [SerializeField] [Min(0.1f)] private float decorTurnRate = 5f;

        [Header("낙하 중 / 곰덫에 부서진 뒤(벌)")]
        [Tooltip("낙하 중 장식 벌이 벌집 위쪽으로 흩어져 따라가는 높이")]
        [SerializeField] [Min(0f)] private float followRise = 1.2f;
        [Tooltip("낙하 중 궤도 반지름 배율(흩어져 보이게)")]
        [SerializeField] [Min(0.5f)] private float followSpread = 1.6f;
        [Tooltip("곰덫에 부서지면 모든 벌이 흩어져 사라지는 시간(초)")]
        [SerializeField] [Min(0f)] private float scatterSeconds = 0.6f;
        [SerializeField] [Min(0.1f)] private float scatterSpeed = 6f;

        [Header("바닥에 남은 벌집의 추격 벌(닿으면 죽음)")]
        [Tooltip("바닥에 남은 벌집에서 동시에 날 수 있는 벌의 최대 수. 장식 벌 수보다 적으면 장식 벌 수가 쓰인다")]
        [SerializeField] [Min(1)] private int groundBeeMax = 6;
        [Tooltip("바닥에 남은 벌집이 벌을 새로 내보내는 간격(초). 최대 수에 닿으면 멈춘다")]
        [SerializeField] [Min(0.05f)] private float groundBeeInterval = 1.5f;
        [SerializeField] [Min(0.1f)] private float beeSpeed = 4.5f;
        [SerializeField] [Min(0.1f)] private float beeTurnRate = 4f;
        [SerializeField] [Min(0f)] private float beeWobbleSpeed = 2.5f;
        [SerializeField] [Min(0.1f)] private float beeWobbleHz = 1.6f;
        [Tooltip("새로 나오는 벌이 벌집 중심에서 퍼지는 반지름")]
        [SerializeField] [Min(0f)] private float beeSpawnSpread = 0.4f;

        [Header("부서짐·착지")]
        [Tooltip("벌집 콜라이더 아래 끝이 곰덫 트리거 위 끝에서 이만큼(칸) 위에만 와도 닿은 것으로 본다")]
        [SerializeField] [Min(0f)] private float trapTouchTolerance = 0.05f;
        [Tooltip("바닥 착지 판정: 아래 캐스트가 '이번 물리 틱 이동량 + 이 여유(칸)' 안에서 Ground를 찾으면 착지")]
        [SerializeField] [Min(0f)] private float groundCastMargin = 0.05f;
        [Tooltip("break 애니메이션이 끝난 뒤 벌집이 사라지기까지의 시간(초)")]
        [SerializeField] [Min(0f)] private float breakLingerSeconds = 0.3f;

        [Header("그림 재생")]
        [SerializeField] [Min(0.1f)] private float idleFps = 3f;
        [SerializeField] [Min(0.1f)] private float breakFps = 10f;
        [SerializeField] [Min(0.1f)] private float beeFlapFps = 14f;

        public float VelocitySmoothing => velocitySmoothing;
        public float GravityScale => gravityScale;
        public float GroundProbeDistance => groundProbeDistance;
        public int DecorBeeCount => decorBeeCount;
        public float FollowRise => followRise;
        public float FollowSpread => followSpread;
        public float ScatterSpeed => scatterSpeed;
        // 최대 수는 장식 벌 수보다 적을 수 없다(장식 벌이 그대로 추격 벌이 되므로).
        public int GroundBeeMax => Mathf.Max(groundBeeMax, decorBeeCount);
        public float GroundBeeInterval => groundBeeInterval;
        public float BeeSpawnSpread => beeSpawnSpread;
        public float TrapTouchTolerance => trapTouchTolerance;
        public float GroundCastMargin => groundCastMargin;
        public float BreakLingerSeconds => breakLingerSeconds;
        public float IdleFps => idleFps;
        public float BreakFps => breakFps;
        public float BeeFlapFps => beeFlapFps;

        public HiveTuning ToHiveTuning() =>
            new HiveTuning(fallSpeed, fallAngleDegrees, armDelay, confirmTime, scatterSeconds);

        public OrbitTuning ToOrbitTuning() => new OrbitTuning(orbitRadius, orbitRadiusSpread, orbitAngularSpeed,
            orbitSpeedSpread, orbitFlipMinSeconds, Mathf.Max(orbitFlipMinSeconds, orbitFlipMaxSeconds), orbitSquash, 3f);

        public BeeTuning ToDecorTuning() => new BeeTuning(decorSpeed, decorTurnRate, 0f, 1f, 0.3f);

        public BeeTuning ToScatterTuning() => new BeeTuning(scatterSpeed, 3f, 0f, 1f, 0f);

        public BeeTuning ToChaseTuning() => new BeeTuning(beeSpeed, beeTurnRate, beeWobbleSpeed, beeWobbleHz, 0f);
    }
}
