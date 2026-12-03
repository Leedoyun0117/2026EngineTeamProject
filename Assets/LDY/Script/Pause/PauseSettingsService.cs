using LDY.Flow;
using LDY.StageSelect;
using UnityEngine;
using UnityEngine.Audio;

namespace LDY.Script {
    // 스테이지 씬에는 타이틀/선택 화면의 음량 어댑터가 없어서, 같은 구현(MixerAudioVolume, StageSelectSettings)을
    // 일시정지 메뉴가 직접 하나 들고 있는다. 저장 키(Settings.Volume.*, Settings.ScreenMode)도 같다.
    internal sealed class PauseSettingsService {
        private const string MixerName = "JJBAudioMixer";
        private MixerAudioVolume _volume;

        public IStageSelectSettings Settings { get; private set; }

        public static PauseSettingsService Create(Transform parent) {
            var service = new PauseSettingsService();
            // 꺼 둔 채로 붙여서 Awake(저장값 읽기, 믹서 적용) 전에 믹서를 건넨다.
            var go = new GameObject("[LDY Pause Settings]");
            go.SetActive(false);
            go.transform.SetParent(parent, false);
            service._volume = go.AddComponent<MixerAudioVolume>();
            service._volume.Configure(FindMixer());
            service.Settings = go.AddComponent<StageSelectSettings>();
            go.SetActive(true);
            return service;
        }

        // 다른 화면에서 바꾼 저장값을 열 때마다 다시 읽는다.
        public void Reload() => _volume.Reload();

        private static AudioMixer FindMixer() {
            var settings = Resources.Load<FlowSettings>(FlowSettings.ResourcePath);
            if (settings != null && settings.audioMixer != null) return settings.audioMixer;
            foreach (var mixer in Resources.FindObjectsOfTypeAll<AudioMixer>())
                if (mixer.name == MixerName)
                    return mixer;

            Debug.LogWarning("[Pause] 오디오 믹서를 찾지 못했다. 전체 음량만 적용된다. LDY/Flow/Build Flow Assets 실행 필요");
            return null;
        }
    }
}
