using LDY.Hud.Adapters;
using UnityEngine;

namespace LDY.Script {
    // 태영 DragSkill_HTY가 지금 상자를 잡고 있는지, 상자가 어느 쪽인지 읽기만 한다(태영 코드는 수정하지 않음).
    // 12/6 커밋(02b35c5) 뒤로 DragSkill_HTY는 FixedJoint2D를 끄고 잡은 상자(_dragObj)를 직접 옮긴다.
    // 공개 API가 없어 private 필드를 읽는다. 필드 이름·타입이 바뀌면 경고를 한 번 남기고 '잡지 않음'으로 본다(예외 없음).
    public sealed class DragHoldReader {
        private const float ResolveRetrySeconds = 0.5f;

        private static readonly PrivateField<DragObj> HeldField = PrivateField<DragObj>.Find(typeof(DragSkill_HTY), "_dragObj");
        private static readonly PrivateField<float> OffsetField = PrivateField<float>.Find(typeof(DragSkill_HTY), "_grabOffsetX");
        private static bool _warnedHeld;
        private static bool _warnedOffset;

        private readonly Transform _player;
        private DragSkill_HTY _skill;
        private float _nextResolve;

        public DragHoldReader(Transform player) {
            _player = player;
            Resolve();
        }

        public bool Available => _skill != null && HeldField != null;

        // 잡은 상자 쪽(-1 왼쪽, 1 오른쪽). 잡지 않았으면 0.
        public int HeldSide => TryGetHeld(out var offset) ? (offset > 0f ? 1 : offset < 0f ? -1 : 0) : 0;

        // 잡고 있으면 true와 상자 x - 플레이어 x. 잡는 순간 정해져 잡는 동안 바뀌지 않는 _grabOffsetX가 먼저, 없으면 현재 위치로.
        public bool TryGetHeld(out float offsetX) {
            offsetX = 0f;
            if (_skill == null)
                Resolve();
            if (_skill == null || HeldField == null || _player == null)
                return false;

            var held = HeldField.Read(_skill);
            if (held == null)
                return false;

            if (OffsetField != null)
                offsetX = OffsetField.Read(_skill);
            if (Mathf.Abs(offsetX) < 0.0001f)
                offsetX = held.transform.position.x - _player.position.x;
            return true;
        }

        public string Describe() {
            if (_skill == null) return "드래그 스킬 없음";
            if (HeldField == null) return "드래그 필드 없음";
            return TryGetHeld(out var offset) ? $"잡음 x {offset:0.00}" : "안 잡음";
        }

        // 스킬 오브젝트가 나중에 생길 수 있어 없으면 가끔 다시 찾는다.
        private void Resolve() {
            if (_player == null || Time.unscaledTime < _nextResolve)
                return;

            _nextResolve = Time.unscaledTime + ResolveRetrySeconds;
            _skill = _player.GetComponentInChildren<DragSkill_HTY>(true);
            if (_skill == null)
                return;

            if (HeldField == null && !_warnedHeld) {
                _warnedHeld = true;
                Debug.LogWarning("[DragHoldReader] DragSkill_HTY._dragObj(DragObj)를 찾지 못함: 드래그 인식(방향 고정·밀기/당기기 그림)이 꺼지고 기존 판정만 쓴다");
            }
            else if (OffsetField == null && !_warnedOffset) {
                _warnedOffset = true;
                Debug.LogWarning("[DragHoldReader] DragSkill_HTY._grabOffsetX(float)를 찾지 못함: 상자 쪽은 현재 위치로 정한다");
            }
        }
    }
}
