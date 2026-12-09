using System.Collections.Generic;
using System.Reflection;
using HES.Script.Object;
using UnityEngine;

namespace LDY.StageFix {
    // HTY NormalBtnofCanon 신호 여부를 팀원 코드 수정 없이 읽기
    // 버튼은 눌리면 door 목록을 SetActive(false), StopBlack_HTY 고정된 문만 스킵
    // 그래서 신호 = (버튼 눌림) 또는 (같은 버튼의 다른 문이 꺼짐)
    internal static class ButtonSignalProbe {
        private const float RefreshSeconds = 0.5f;

        private static readonly FieldInfo DoorField =
            typeof(NormalBtnofCanon_HTY).GetField("door", BindingFlags.Instance | BindingFlags.NonPublic);

        private static readonly FieldInfo PressedField =
            typeof(ButtonParent).GetField("IsPressed", BindingFlags.Instance | BindingFlags.NonPublic);

        private static NormalBtnofCanon_HTY[] _buttons = new NormalBtnofCanon_HTY[0];
        private static float _refreshedAt = -100f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() {
            _buttons = new NormalBtnofCanon_HTY[0];
            _refreshedAt = -100f;
        }

        public static bool IsSignalOn(GameObject door) {
            if (DoorField == null || door == null)
                return false;

            // 영구 멈춤 벽은 신호 무시(고정이 풀려도 안 사라짐)
            if (PermanentStopLatch.BlocksSignal(door))
                return false;

            if (Time.unscaledTime - _refreshedAt > RefreshSeconds) {
                _refreshedAt = Time.unscaledTime;
                _buttons = Object.FindObjectsByType<NormalBtnofCanon_HTY>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            }

            foreach (var button in _buttons) {
                if (button == null)
                    continue;

                var doors = DoorField.GetValue(button) as List<GameObject>;
                if (doors == null || !doors.Contains(door))
                    continue;

                if (PressedField != null && PressedField.GetValue(button) is bool pressed && pressed)
                    return true;

                foreach (var other in doors) {
                    if (other == null)
                        return true; // 열린 문이 파괴됨
                    if (other != door && !other.activeSelf)
                        return true;
                }
            }

            return false;
        }
    }
}
