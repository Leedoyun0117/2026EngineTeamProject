using UnityEngine;

namespace LDY.Spider {
    [CreateAssetMenu(menuName = "LDY/Stage2/Trap Settings", fileName = "TrapSettings")]
    public sealed class TrapSettings : ScriptableObject {
        [SerializeField] [Min(0.1f)] private float restMass = 1000f;
        [SerializeField] [Min(0f)] private float gravityScale = 3f;
        [SerializeField] [Min(0f)] private float hazardPadding = 0.05f;
        [Tooltip("공격 범위(트리거) 폭. 곰덫 가운데 기준, 실행 시 MouseTrap이 적용")]
        [SerializeField] [Min(0.05f)] private float hazardWidth = 0.2f;

        public float RestMass => restMass;
        public float GravityScale => gravityScale;
        public float HazardPadding => hazardPadding;
        public float HazardWidth => hazardWidth;
    }
}
