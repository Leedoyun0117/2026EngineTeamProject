using System;
using System.Collections.Generic;
using LDY.Script;
using UnityEngine;

namespace LDY.ObjectAnim {
    // 오브젝트 그림(.aseprite) 프레임·태그 구간을 런타임용으로 구워 둔 표
    // 메뉴 "LDY/ObjectAnim/Build Library"로 생성. 에셋 없으면 연결 전체 꺼짐
    public sealed class ObjectClipLibrary : ScriptableObject {
        public const string ResourcePath = "LDY/ObjectAnim/ObjectAnimLibrary";

        [Serializable]
        public sealed class ClipData {
            public string name;
            public int first;
            public int last;
            public float[] seconds = Array.Empty<float>();
        }

        [Serializable]
        public sealed class ArtData {
            public string artId;
            public Sprite[] frames = Array.Empty<Sprite>();
            public ClipData[] clips = Array.Empty<ClipData>();
        }

        public ArtData[] arts = Array.Empty<ArtData>();

        [NonSerialized] private Dictionary<Sprite, ArtData> _bySprite;
        [NonSerialized] private Dictionary<string, PlayerAnimClip> _cache;

        // 프레임 번호와 무관하게 어느 그림 파일 소속인지만 확인
        public bool TryFind(Sprite sprite, out ArtData art) {
            art = null;
            if (sprite == null) return false;
            if (_bySprite == null) {
                _bySprite = new Dictionary<Sprite, ArtData>();
                foreach (var data in arts)
                foreach (var frame in data.frames)
                    if (frame != null)
                        _bySprite[frame] = data;
            }

            return _bySprite.TryGetValue(sprite, out art);
        }

        // 같은 요청은 캐시해서 한 번만 생성
        public bool TryGetClip(ArtData art, ClipSpec spec, out PlayerAnimClip clip) {
            clip = null;
            if (art == null || spec.IsEmpty) return false;
            _cache ??= new Dictionary<string, PlayerAnimClip>();
            var key = art.artId + "/" + spec.Name + "/" + spec.Loop;
            if (_cache.TryGetValue(key, out clip)) return clip != null;

            foreach (var data in art.clips) {
                if (data.name != spec.Name) continue;
                var count = data.last - data.first + 1;
                if (count <= 0 || data.last >= art.frames.Length || data.seconds.Length != count) break;

                var frames = new Sprite[count];
                Array.Copy(art.frames, data.first, frames, 0, count);
                clip = new PlayerAnimClip { frames = frames, durations = data.seconds, loop = spec.Loop };
                break;
            }

            _cache[key] = clip != null && clip.IsValid ? clip : null;
            clip = _cache[key];
            return clip != null;
        }
    }
}
