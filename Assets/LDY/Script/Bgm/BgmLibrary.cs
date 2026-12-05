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

    // 월드 번호 → 배경음. LDY/Audio/Setup BGM (Apply) 메뉴가 만든다. Resources/LDY/Audio/BgmLibrary 에 있어야 BgmPlayer가 찾는다.
    [CreateAssetMenu(menuName = "LDY/Audio/Bgm Library", fileName = "BgmLibrary")]
    public sealed class BgmLibrary : ScriptableObject {
        public const string ResourcePath = "LDY/Audio/BgmLibrary";

        [Tooltip("배경음 믹서 그룹(BGM). 설정 창의 배경음 볼륨이 이 그룹의 BGMVolume을 움직인다")]
        public AudioMixerGroup mixerGroup;
        [Range(0f, 1f)] public float volume = 0.5f;
        [Tooltip("곡이 바뀔 때 겹쳐 넘기는 시간(초, 실제 시간)")] [Min(0f)] public float crossfadeSeconds = 0.5f;
        public List<BgmTrack> tracks = new List<BgmTrack>();

        // 월드에 배정된 곡. 없으면 null(무음).
        public AudioClip ClipFor(int world) {
            if (world <= 0) return null;
            foreach (var track in tracks)
                if (track != null && track.world == world)
                    return track.clip;
            return null;
        }
    }
}
