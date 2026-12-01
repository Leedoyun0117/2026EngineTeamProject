using UnityEngine;

namespace LDY.Piston {
    [CreateAssetMenu(menuName = "LDY/Piston/Piston Settings", fileName = "PistonSettings")]
    public sealed class PistonSettings : ScriptableObject {
        [Header("박자")]
        [SerializeField, Min(0f)] private float slamSpeed = 14f;
        [SerializeField, Min(0f)] private float riseSpeed = 2.5f;
        [SerializeField, Min(0f)] private float holdTime = 0.6f;
        [SerializeField, Min(0f)] private float idleTime = 1.2f;
        [Tooltip("첫 하강 전에 더 기다리는 시간. 값이 다른 설정을 쓰면 피스톤끼리 박자가 엇갈린다")]
        [SerializeField, Min(0f)] private float startDelay;

        [Header("멈춤")]
        [Tooltip("머리가 멈추는 바닥 레이어. 상자는 레이어와 상관없이 IPistonStopper로 찾는다")]
        [SerializeField] private LayerMask floorLayers = 1 << 6;
        [Tooltip("아래에 바닥이 없을 때 내려가는 최대 거리")]
        [SerializeField, Min(0f)] private float fallbackStroke = 8f;

        [Header("끼임")]
        [Tooltip("머리와 가로로 이만큼 이상 겹쳐야 아래에 깔린 것으로 본다(옆면 접촉 제외)")]
        [SerializeField, Min(0f)] private float minOverlap = 0.15f;
        [SerializeField, Min(0f)] private float contactTolerance = 0.05f;
        [Tooltip("남은 틈이 플레이어 키보다 이만큼 더 작아지면 죽는다")]
        [SerializeField, Min(0f)] private float squeezeTolerance = 0.05f;
        [SerializeField, Min(0.01f)] private float supportProbe = 0.15f;

        public PistonTiming Timing => new PistonTiming(slamSpeed, riseSpeed, holdTime, idleTime, startDelay);
        public LayerMask FloorLayers => floorLayers;
        public float FallbackStroke => fallbackStroke;
        public CrushTolerance Crush => new CrushTolerance(minOverlap, contactTolerance, squeezeTolerance);
        public float SupportProbe => supportProbe;
    }
}
