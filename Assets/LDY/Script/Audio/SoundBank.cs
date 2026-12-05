using System;
using System.Collections.Generic;
using LDY.Audio.Core;
using UnityEngine;
using UnityEngine.Audio;

namespace LDY.Audio {
    [Serializable]
    public sealed class SfxEntry {
        public SfxKey key;
        [Tooltip("여러 개면 재생할 때마다 랜덤(직전과 같은 것은 피함)")] public AudioClip[] clips = new AudioClip[0];
        [Range(0f, 1f)] public float volume = 1f;
        [Tooltip("피치를 1 ± 이 값 안에서 흔든다. 0이면 고정")] [Range(0f, 0.5f)] public float pitchVariance;
        [Tooltip("같은 키의 시작 사이 최소 간격(초). 0이면 제한 없음")] [Min(0f)] public float minInterval = 0.05f;
        [Tooltip("같은 키가 동시에 울리는 최대 수. 0이면 제한 없음")] [Min(0)] public int maxVoices = 3;

        // 선택 항목. 둘 다 0이면 지금처럼 클립 전체를 재생한다. 원본 파일은 건드리지 않고 재생할 때만 자른다.
        [Header("재생 구간 (선택)")]
        [Tooltip("클립의 이 위치(초)부터 재생한다. 앞 무음을 건너뛸 때. 0이면 처음부터")] [Min(0f)] public float startOffset;
        [Tooltip("시작 후 이 시간(초)이 지나면 fadeOut 동안 줄이고 멈춘다. 0이면 제한 없음(끝까지)")] [Min(0f)] public float maxDuration;
        [Tooltip("maxDuration 뒤 볼륨을 0으로 줄이는 시간(초). maxDuration이 0이면 쓰지 않는다")] [Min(0f)] public float fadeOut = 0.08f;
    }

    // 이벤트 키 → 클립/볼륨/피치/간격/동시 수. LDY/Audio/Build Sound Bank 메뉴가 만든다. Resources/LDY/SoundBank 에 있어야 SfxPlayer가 찾는다.
    [CreateAssetMenu(menuName = "LDY/Audio/Sound Bank", fileName = "SoundBank")]
    public sealed class SoundBank : ScriptableObject {
        public const string ResourcePath = "LDY/SoundBank";

        [Tooltip("효과음 믹서 그룹(SFX). 설정 창의 효과음 볼륨이 이 그룹의 SFXVolume을 움직인다")]
        public AudioMixerGroup mixerGroup;
        [Range(0f, 1f)] public float masterVolume = 1f;
        public List<SfxEntry> entries = new List<SfxEntry>();

        private Dictionary<SfxKey, SfxEntry> _map;

        public bool TryGet(SfxKey key, out SfxEntry entry) {
            if (_map == null) {
                _map = new Dictionary<SfxKey, SfxEntry>(entries.Count);
                foreach (var e in entries)
                    if (e != null && e.key != SfxKey.None)
                        _map[e.key] = e;
            }

            return _map.TryGetValue(key, out entry);
        }

        // 에디터 메뉴가 entries를 코드로 바꾼 뒤 부른다(OnValidate가 안 불리는 경우 대비).
        public void InvalidateCache() => _map = null;

        private void OnValidate() => _map = null;
    }
}
