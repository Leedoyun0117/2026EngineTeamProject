using System;
using UnityEngine;

namespace LDY.Script {
    // strength: 반동 세기, frequency: Hz, rampTime: 최대 세기까지 시간
    [Serializable]
    public struct ClimbSwayTuning {
        public float strength;
        public float frequency;
        public float rampTime;
    }

    // 오르내릴 때 진자에 더할 좌우 반동(sin). 진자 코드에 연출이 섞이지 않게 분리
    public sealed class ClimbSway {
        // 이 값 넘는 세로 입력부터 오르는 중
        private const float ClimbThreshold = 0.1f;
        private const float MinRampTime = 0.01f;

        private readonly ClimbSwayTuning _tuning;
        private float _amount;
        // 오르는 동안만 진행
        private float _phase;

        public ClimbSway(ClimbSwayTuning tuning) {
            _tuning = tuning;
        }

        public float Step(float climb, float deltaTime) {
            var climbing = Mathf.Abs(climb) > ClimbThreshold;
            var rate = deltaTime / Mathf.Max(_tuning.rampTime, MinRampTime);
            _amount = Mathf.MoveTowards(_amount, climbing ? 1f : 0f, rate);

            if (climbing)
                _phase += _tuning.frequency * Mathf.PI * 2f * deltaTime;

            return _tuning.strength * _amount * Mathf.Sin(_phase);
        }

        public void Reset() {
            _amount = 0f;
            _phase = 0f;
        }
    }
}
