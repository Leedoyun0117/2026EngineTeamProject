using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

namespace LDY.Bgm {
    [Serializable]
    public sealed class BgmTrack {
        [Tooltip("스테이지 카탈로그의 월드 번호(1, 2, 3...)")] public int world;
        public AudioClip clip;
    }

    // 스테이지 외 화면 종류. 판별은 FlowSettings의 타이틀/선택 화면 씬 경로 우선
    public enum BgmScreen {
        None = 0,
        Title = 1,
        Menu = 2
    }

    [Serializable]
    public sealed class BgmScreenTrack {
        public BgmScreen screen;
        public AudioClip clip;
        [Tooltip("이 곡의 음량(0~1). 설정 창 배경음 볼륨은 믹서에서 따로 곱해진다")]
        [Range(0f, 1f)] public float volume = 0.38f;
        [Tooltip("FlowSettings 경로 말고도 이 화면으로 칠 씬 이름(확장자 없이). 보통 비워 둔다")]
        public List<string> extraSceneNames = new List<string>();
    }

    // 월드/화면(타이틀·메뉴) → 배경음. Setup BGM (Apply) 메뉴로 생성
    // Resources/LDY/Audio/BgmLibrary 위치여야 BgmPlayer가 찾음
    [CreateAssetMenu(menuName = "LDY/Audio/Bgm Library", fileName = "BgmLibrary")]
    public sealed class BgmLibrary : ScriptableObject {
        public const string ResourcePath = "LDY/Audio/BgmLibrary";

        [Tooltip("배경음 믹서 그룹(BGM). 설정 창의 배경음 볼륨이 이 그룹의 BGMVolume을 움직인다")]
        public AudioMixerGroup mixerGroup;
        [Tooltip("월드 곡 음량")] [Range(0f, 1f)] public float volume = 0.5f;
        [Tooltip("곡이 바뀔 때 겹쳐 넘기는 시간(초, 실제 시간)")] [Min(0f)] public float crossfadeSeconds = 0.5f;
        public List<BgmTrack> tracks = new List<BgmTrack>();
        [Tooltip("타이틀·메뉴(스테이지 선택) 화면 곡")]
        public List<BgmScreenTrack> screens = new List<BgmScreenTrack>();

        // 없으면 null(무음)
        public AudioClip ClipFor(int world) {
            if (world <= 0) return null;
            foreach (var track in tracks)
                if (track != null && track.world == world)
                    return track.clip;
            return null;
        }

        // 없으면 null(무음)
        public BgmScreenTrack TrackFor(BgmScreen screen) {
            if (screen == BgmScreen.None || screens == null) return null;
            foreach (var track in screens)
                if (track != null && track.screen == screen)
                    return track;
            return null;
        }

        // 화면별 추가 이름 목록에서 검색. 없으면 None
        public BgmScreen ScreenByExtraName(string sceneName) {
            if (string.IsNullOrEmpty(sceneName) || screens == null) return BgmScreen.None;
            foreach (var track in screens) {
                if (track?.extraSceneNames == null) continue;
                foreach (var name in track.extraSceneNames)
                    if (!string.IsNullOrEmpty(name) && string.Equals(name, sceneName, StringComparison.OrdinalIgnoreCase))
                        return track.screen;
            }

            return BgmScreen.None;
        }
    }
}
