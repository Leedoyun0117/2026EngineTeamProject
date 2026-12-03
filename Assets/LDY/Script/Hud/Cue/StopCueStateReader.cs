using HTY._01.Scripts.Skill;
using LDY.Hud.Adapters;
using UnityEngine;

namespace LDY.Hud {
    // StopObjSkill_HTY가 지금 고정하고 있는 오브젝트. 공개 상태가 없어 HtyStoppedObjectsSource처럼 비공개 필드를 읽는다.
    // 멈춤은 한 번에 하나, 해제는 같은 대상 재사용·화면 이탈·능력 해제·새 대상 고정 모두 _stopObj가 바뀌는 것으로 드러난다.
    internal sealed class StopCueStateReader {
        private const float RetrySeconds = 1f;

        private static readonly PrivateField<GameObject> StopObject =
            PrivateField<GameObject>.Find(typeof(StopObjSkill_HTY), "_stopObj");
        private static readonly PrivateField<bool> IsStop =
            PrivateField<bool>.Find(typeof(StopObjSkill_HTY), "_isStop");

        private StopObjSkill_HTY _skill;
        private float _nextTry;

        public bool Available => StopObject != null && IsStop != null;

        public GameObject Current() {
            if (!Available)
                return null;

            var skill = Skill();
            if (skill == null || !IsStop.Read(skill))
                return null;

            return StopObject.Read(skill);
        }

        private StopObjSkill_HTY Skill() {
            if (_skill != null || Time.unscaledTime < _nextTry)
                return _skill;

            _nextTry = Time.unscaledTime + RetrySeconds;
            var manager = SkillManager_HTY.Instance;
            _skill = manager != null ? manager.GetComponentInChildren<StopObjSkill_HTY>(true) : null;
            return _skill;
        }
    }
}
