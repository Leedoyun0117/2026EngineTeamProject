using System.Collections.Generic;
using JJB.Script;
using UnityEngine;

namespace LDY.Hud {
    // 회전하는 대상을 알아본다. RotateBlock이 붙어 있거나, 월드 회전각이 프레임 사이에 바뀌는 것을 한 번이라도 보면 회전 대상.
    // 한 번 회전 대상이면 멈춰서 각도가 안 변해도 그대로 둔다(멈춤/풀림 때 말풍선이 튀지 않게).
    internal sealed class CueRotationWatch {
        private const float MinDelta = 0.05f;
        private const int Capacity = 256;

        private readonly Dictionary<int, float> _angles = new Dictionary<int, float>();
        private readonly HashSet<int> _rotating = new HashSet<int>();

        public bool Observe(Transform target) {
            if (target == null)
                return false;

            var id = target.GetInstanceID();
            if (_rotating.Contains(id))
                return true;

            var angle = target.eulerAngles.z;
            if (target.GetComponentInParent<RotateBlock>() != null ||
                (_angles.TryGetValue(id, out var last) && Mathf.Abs(Mathf.DeltaAngle(last, angle)) > MinDelta)) {
                _rotating.Add(id);
                return true;
            }

            if (_angles.Count >= Capacity)
                _angles.Clear();
            _angles[id] = angle;
            return false;
        }

        public void Clear() {
            _angles.Clear();
            _rotating.Clear();
        }
    }
}
