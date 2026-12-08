using System;
using LDY.Alt.Core;
using Unity.Cinemachine;
using UnityEngine;

namespace LDY.Script {
    // Alt 동안 카메라 추적 정지. 두 가지 병행
    // 1) 인스펙터 등록 followBehaviours 끄기(기존 방식)
    // 2) 목록이 비어도 켜진 CinemachineCamera 전부의 Follow를 비움
    //    DeadZoneFollow는 대상이 없으면 위치를 안 건드려서 Alt 직전 자리에 머묾
    //    컴포넌트를 끄지 않으니 복원 때 OnEnable 스냅이 없고, 플레이어가 제자리로 돌아온 뒤
    //    원래 추적 규칙(데드존·부드러운 이동)이 그대로 이어짐
    // 필요 이유: CameraFollowRig.Step은 시간 변화량 보기 전에 "snapDistance 이상 이동 시 스냅"부터 처리함
    // Alt 중 플레이어(=포인터)가 크게 튀면 timeScale 0이어도 카메라가 스냅 → 포인터 월드 좌표가
    // 다시 멀어지는 되먹임이 매 프레임 발생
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

        // 씬 전환으로 사라진 카메라는 스킵
        private void ReleaseCinemachine() {
            foreach (var item in _held.Drain())
                if (item.Key != null)
                    item.Key.Target.TrackingTarget = item.Value;
        }
    }
}
