using UnityEngine;

namespace LDY.Audio {
    // SfxLoop AudioSource 신호를 배율만큼 증폭(오디오 스레드). 원본 파일은 그대로
    // 같은 GameObject의 AudioSource 뒤에 붙어야 적용됨. Knee(0.7) 초과분은 부드럽게 눌러 ±1 안에 유지
    [RequireComponent(typeof(AudioSource))]
    public sealed class SfxLoopBoost : MonoBehaviour {
        // 오디오 스레드에서 읽으니 단순 volatile float
        private volatile float _gain = 1f;

        public float Gain {
            get => _gain;
            set => _gain = value;
        }

        private void OnAudioFilterRead(float[] data, int channels) {
            var g = _gain;
            if (g == 1f)
                return;

            for (var i = 0; i < data.Length; i++)
                data[i] = SoftLimit(data[i] * g);
        }

        private const float Knee = 0.7f;

        // |s| ≤ Knee는 그대로, 초과분은 tanh로 눌러서 튀는 소리 찢어짐 방지
        private static float SoftLimit(float s) {
            var a = s < 0f ? -s : s;
            if (a <= Knee)
                return s;
            var over = (float)System.Math.Tanh((a - Knee) / (1f - Knee)) * (1f - Knee);
            return s < 0f ? -(Knee + over) : Knee + over;
        }
    }
}
