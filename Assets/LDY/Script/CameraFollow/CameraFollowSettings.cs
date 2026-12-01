using LDY.CameraFollow.Core;
using UnityEngine;

namespace LDY.CameraFollow {
    [CreateAssetMenu(menuName = "LDY/Camera/Follow Settings", fileName = ResourceName)]
    public sealed class CameraFollowSettings : ScriptableObject {
        public const string ResourceName = "CameraFollowSettings";

        private static CameraFollowSettings _shared;

        [Header("데드존(칸, 화면 가운데)")]
        [SerializeField] [Range(0f, 12f)] private float deadZoneWidth = FollowTuning.Default.DeadZoneWidth;
        [SerializeField] [Range(0f, 8f)] private float deadZoneHeight = FollowTuning.Default.DeadZoneHeight;

        [Header("추적 시간(초, SmoothDamp)")]
        [SerializeField] [Range(0f, 1.5f)] private float horizontalSmoothTime = FollowTuning.Default.HorizontalSmoothTime;
        [SerializeField] [Range(0f, 1.5f)] private float verticalSmoothTime = FollowTuning.Default.VerticalSmoothTime;

        [Header("세로")]
        [Tooltip("공중에서 데드존 위·아래로 화면 높이의 이 비율만큼 넘게 벗어나면 따라간다")]
        [SerializeField] [Range(0f, 0.5f)] private float airborneEscape = FollowTuning.Default.AirborneEscape;
        [Tooltip("공중 추적 한계선을 화면 가장자리에서 최소 이만큼(칸) 안쪽에 둔다")]
        [SerializeField] [Range(0f, 3f)] private float edgeMargin = FollowTuning.Default.EdgeMargin;

        [Header("속도·순간이동")]
        [SerializeField] [Range(1f, 30f)] private float maxSpeed = FollowTuning.Default.MaxSpeed;
        [SerializeField] [Range(1f, 20f)] private float snapDistance = FollowTuning.Default.SnapDistance;

        [Header("픽셀 스냅")]
        [SerializeField] private bool pixelSnap = true;
        [SerializeField] [Min(1)] private int pixelsPerUnit = FollowTuning.Default.PixelsPerUnit;

        public float DeadZoneWidth { get => deadZoneWidth; set => deadZoneWidth = value; }
        public float DeadZoneHeight { get => deadZoneHeight; set => deadZoneHeight = value; }
        public float HorizontalSmoothTime { get => horizontalSmoothTime; set => horizontalSmoothTime = value; }
        public float VerticalSmoothTime { get => verticalSmoothTime; set => verticalSmoothTime = value; }
        public float AirborneEscape { get => airborneEscape; set => airborneEscape = value; }
        public float EdgeMargin { get => edgeMargin; set => edgeMargin = value; }
        public float MaxSpeed { get => maxSpeed; set => maxSpeed = value; }
        public float SnapDistance { get => snapDistance; set => snapDistance = value; }
        public bool PixelSnap { get => pixelSnap; set => pixelSnap = value; }
        public int PixelsPerUnit { get => pixelsPerUnit; set => pixelsPerUnit = value; }

        public FollowTuning Tuning => new FollowTuning(deadZoneWidth, deadZoneHeight, horizontalSmoothTime,
            verticalSmoothTime, airborneEscape, edgeMargin, maxSpeed, snapDistance, pixelSnap ? pixelsPerUnit : 0);

        public static CameraFollowSettings Shared {
            get {
                if (_shared != null)
                    return _shared;

                _shared = Resources.Load<CameraFollowSettings>(ResourceName);
                if (_shared != null)
                    return _shared;

                Debug.LogWarning($"[CameraFollow] Resources/{ResourceName} 없음: 기본값으로 실행 " +
                                 "(LDY/Camera/1. Create Settings Asset 메뉴로 만들 수 있음)");
                _shared = CreateInstance<CameraFollowSettings>();
                _shared.hideFlags = HideFlags.DontSave;
                return _shared;
            }
        }

        public static CameraFollowSettings Resolve(CameraFollowSettings assigned) =>
            assigned != null ? assigned : Shared;
    }
}
