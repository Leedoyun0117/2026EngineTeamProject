using UnityEngine;

namespace LDY.Audio {
    // SfxLoop의 AudioSource 신호를 배율만큼 키운다(오디오 스레드). 원본 파일은 건드리지 않는다.
    // 같은 GameObject의 AudioSource 뒤에 붙어야 그 소리에 걸린다. Knee(0.7)를 넘는 부분은 부드럽게 눌러 ±1 안에 둔다.
    [RequireComponent(typeof(AudioSource))]
    public sealed class SfxLoopBoost : MonoBehaviour {
        // 오디오 스레드가 읽으므로 단순 float 필드로 둔다.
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

        // |s| ≤ Knee는 그대로, 그 위는 tanh로 1에 다가가게 누른다(튀는 소리가 찢어지지 않게).
        private static float SoftLimit(float s) {
            var a = s < 0f ? -s : s;
            if (a <= Knee)
                return s;
            var over = (float)System.Math.Tanh((a - Knee) / (1f - Knee)) * (1f - Knee);
            return s < 0f ? -(Knee + over) : Knee + over;
        }
    }
}
