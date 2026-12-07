using System;

namespace LDY.BoxMove.Core {
    // PlayerRenderer 인스펙터 Rules > Box 에서 조정
    [Serializable]
    public class BoxMoveSettings {
        // 스틱 떨림 무시용
        public float inputDeadZone = 0.2f;

        // 잡은 상자와 x 차이가 이보다 작으면 이전 방향 유지(떨림 방지)
        public float sideDeadZone = 0.08f;

        // 이 시간 안의 짧은 체공은 밀기/당기기 유지, 넘으면 점프·낙하 그림으로
        public float groundGrace = 0.1f;

        public float InputDeadZone => Math.Max(0f, inputDeadZone);
        public float SideDeadZone => Math.Max(0f, sideDeadZone);
        public float GroundGrace => Math.Max(0f, groundGrace);
    }
}
