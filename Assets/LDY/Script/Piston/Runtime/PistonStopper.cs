using UnityEngine;

namespace LDY.Piston {
    public interface IPistonStopper {
    }

    // 피스톤 머리가 이 위에서 멈춘다(상자 Variant에 붙인다).
    [DisallowMultipleComponent]
    public sealed class PistonStopper : MonoBehaviour, IPistonStopper {
    }
}
