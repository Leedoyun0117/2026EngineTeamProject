using UnityEngine;
using UnityEngine.Audio;

namespace LDY.Script {
    public class MixerAudioVolume : MonoBehaviour, IAudioVolume {
        private const string KeyPrefix = "Settings.Volume.";
        private const float SaveDelay = 0.5f;
        private const float MinDecibel = -80f;

        [SerializeField] private AudioMixer mixer;
        [SerializeField] private string bgmParameter = "BGMVolume";
        [SerializeField] private string sfxParameter = "SFXVolume";
        [SerializeField] [Range(0f, 1f)] private float defaultVolume = 0.7f;

        private readonly float[] _values = new float[3];
        private bool _dirty;
        private float _lastChange;

        private void Awake() {
            for (var i = 0; i < _values.Length; i++) {
                var channel = (VolumeChannel)i;
                _values[i] = Mathf.Clamp01(PlayerPrefs.GetFloat(KeyPrefix + channel, defaultVolume));
                Apply(channel);
            }
        }

        // Awake의 SetFloat은 믹서 초기화 전이라 무시될 때가 있어서 첫 프레임 전에 재적용
        private void Start() {
            for (var i = 0; i < _values.Length; i++)
                Apply((VolumeChannel)i);
        }

        // 드래그 중 매 프레임 디스크 쓰기 방지 - 변경이 멈춘 뒤 저장
        private void Update() {
            if (_dirty && Time.unscaledTime - _lastChange >= SaveDelay)
                Flush();
        }

        private void OnDestroy() {
            Flush();
        }

        private void OnApplicationQuit() {
            Flush();
        }

        // 코드로 만든 인스턴스(일시정지 설정)용 믹서 주입 경로. 켜기 전에 호출할 것
        public void Configure(AudioMixer audioMixer) {
            mixer = audioMixer;
        }

        // 다른 인스턴스(타이틀/선택 화면)가 저장한 값 재로드
        public void Reload() {
            for (var i = 0; i < _values.Length; i++) {
                var channel = (VolumeChannel)i;
                _values[i] = Mathf.Clamp01(PlayerPrefs.GetFloat(KeyPrefix + channel, defaultVolume));
                Apply(channel);
            }
        }

        // 슬라이더 표시값 기준은 어댑터가 들고 있는 값. 믹서를 되읽으면 SetFloat 무시됐을 때 0dB(100%)로 잘못 보임
        public float Get(VolumeChannel channel) {
            return _values[(int)channel];
        }

        public void Set(VolumeChannel channel, float value) {
            _values[(int)channel] = Mathf.Clamp01(value);
            Apply(channel);
            PlayerPrefs.SetFloat(KeyPrefix + channel, _values[(int)channel]);
            _dirty = true;
            _lastChange = Time.unscaledTime;
        }

        [ContextMenu("저장된 음량 지우기")]
        private void ClearSaved() {
            for (var i = 0; i < _values.Length; i++)
                PlayerPrefs.DeleteKey(KeyPrefix + (VolumeChannel)i);

            PlayerPrefs.Save();
        }

        private void Flush() {
            if (!_dirty)
                return;

            _dirty = false;
            PlayerPrefs.Save();
        }

        private void Apply(VolumeChannel channel) {
            var value = _values[(int)channel];
            if (channel == VolumeChannel.Master) {
                AudioListener.volume = value;
                return;
            }

            if (mixer != null)
                mixer.SetFloat(ParameterOf(channel), LinearToDecibel(value));
        }

        private string ParameterOf(VolumeChannel channel) {
            return channel == VolumeChannel.Bgm ? bgmParameter : sfxParameter;
        }

        private static float LinearToDecibel(float linear) {
            return linear <= 0.0001f ? MinDecibel : Mathf.Max(MinDecibel, 20f * Mathf.Log10(linear));
        }
    }
}