using System;
using LDY.Alt.Core;
using Unity.Cinemachine;
using UnityEngine;

namespace LDY.Script {
    // Alt 동안 카메라 추적을 멈춘다. 두 가지를 함께 한다.
    // 1) 인스펙터에 등록한 followBehaviours를 끈다(기존 방식).
    // 2) 목록이 비어 있어도, 켜진 모든 CinemachineCamera의 추적 대상(Follow)을 비운다.
    //    DeadZoneFollow는 대상이 없으면 위치를 건드리지 않아 카메라가 Alt 직전 자리에 머문다.
    //    컴포넌트를 끄지 않으므로 복원 때 스냅(OnEnable)이 일어나지 않고, 플레이어가 제자리로 돌아온 뒤
    //    원래 추적 규칙(데드존·부드러운 이동)이 그대로 이어서 따라간다.
    // 왜 필요한가: CameraFollowRig.Step은 시간 변화량을 보기 전에 "플레이어가 snapDistance 이상 움직이면 스냅"을 먼저 한다.
    // Alt 중 플레이어(=포인터)가 크게 점프하면 timeScale 0이어도 카메라가 포인터로 스냅하고, 그러면 포인터의 월드 좌표가
    // 다시 멀어져 매 프레임 되먹임이 생긴다.
    [Serializable]
    public class BehaviourCameraLock : ICameraLock {
        [SerializeField] private Behaviour[] followBehaviours;

        private readonly FollowHold<CinemachineCamera, Transform> _held = new();
        private bool[] _wasEnabled;

        public void Freeze() {
            FreezeBehaviours();
            FreezeCinemachine();
        }

        public void Release() {
            ReleaseCinemachine();
            ReleaseBehaviours();
        }

        private void FreezeBehaviours() {
            if (followBehaviours == null || _wasEnabled != null)
                return;

            _wasEnabled = new bool[followBehaviours.Length];
            for (var i = 0; i < followBehaviours.Length; i++) {
                var b = followBehaviours[i];
                if (b == null)
                    continue;

                _wasEnabled[i] = b.enabled;
                b.enabled = false;
            }
        }

        private void ReleaseBehaviours() {
            if (_wasEnabled == null)
                return;

            for (var i = 0; i < followBehaviours.Length; i++)
                if (followBehaviours[i] != null)
                    followBehaviours[i].enabled = _wasEnabled[i];

            _wasEnabled = null;
        }

        private void FreezeCinemachine() {
            if (_held.IsHolding)
                return;

            foreach (var cam in UnityEngine.Object.FindObjectsByType<CinemachineCamera>(FindObjectsSortMode.None)) {
                if (cam == null || !cam.isActiveAndEnabled)
                    continue;

                if (_held.Hold(cam, cam.Target.TrackingTarget))
                    cam.Target.TrackingTarget = null;
            }
        }

        // 씬이 바뀌어 사라진 카메라는 건너뛴다.
        private void ReleaseCinemachine() {
            foreach (var item in _held.Drain())
                if (item.Key != null)
                    item.Key.Target.TrackingTarget = item.Value;
        }
    }
}
