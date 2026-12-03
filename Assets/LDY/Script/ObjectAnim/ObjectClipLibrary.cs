using System;
using System.Collections.Generic;
using LDY.Script;
using UnityEngine;

namespace LDY.ObjectAnim {
    // 오브젝트 그림(.aseprite)의 프레임과 태그 구간을 런타임에서 읽을 수 있게 구워 둔 표.
    // 에디터 메뉴 "LDY/ObjectAnim/Build Library"가 만든다. 에셋이 없으면 연결은 통째로 꺼진다.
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

        // 렌더러의 현재 스프라이트가 이 표의 어느 그림 파일에 속하는지(프레임 번호는 상관없다).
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

        // 태그 구간을 SpriteFramePlayer가 읽는 클립으로 만든다. 같은 요청은 한 번만 만든다.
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
