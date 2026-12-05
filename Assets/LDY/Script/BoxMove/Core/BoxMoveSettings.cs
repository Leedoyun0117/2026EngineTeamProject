using System;

namespace LDY.BoxMove.Core {
    // 상자 밀기/당기기 판정 설정. PlayerRenderer 인스펙터의 Rules > Box 에서 바꾼다.
    [Serializable]
    public class BoxMoveSettings {
        // 이동 입력 |x|가 이보다 작으면 입력 없음으로 본다(스틱 떨림).
        public float inputDeadZone = 0.2f;

        // 잡은 상자와 플레이어의 x 차이가 이보다 작으면 상자 방향을 새로 정하지 않고 이전 방향을 쓴다(떨림 방지).
        public float sideDeadZone = 0.08f;

        // 땅에서 잠깐 떨어져도 이 시간(초) 안이면 밀기/당기기를 유지한다. 넘으면 점프·낙하 그림으로 넘긴다.
        public float groundGrace = 0.1f;

        public float InputDeadZone => Math.Max(0f, inputDeadZone);
        public float SideDeadZone => Math.Max(0f, sideDeadZone);
        public float GroundGrace => Math.Max(0f, groundGrace);
    }
}
