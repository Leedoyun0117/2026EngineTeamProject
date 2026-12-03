using LDY.Script;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LDY.ObjectAnim {
    // 꺼진 오브젝트 자리에 남겨 두는 일회용 효과. 클립을 한 번 재생하고 스스로 사라진다.
    public sealed class OneShotSpriteFx : MonoBehaviour {
        private readonly SpriteFramePlayer _player = new SpriteFramePlayer();
        private SpriteRenderer _renderer;

        // 원본의 모양(위치·크기·정렬·색)을 읽어 복사한다. 원본 렌더러는 건드리지 않는다.
        public static void Spawn(SpriteRenderer source, PlayerAnimClip clip, Scene scene) {
            if (source == null || clip == null || !scene.IsValid() || !scene.isLoaded) return;

            var go = new GameObject("[ObjectAnim] " + source.gameObject.name);
            var t = source.transform;
            go.transform.SetPositionAndRotation(t.position, t.rotation);
            go.transform.localScale = t.lossyScale;

            var r = go.AddComponent<SpriteRenderer>();
            clip = ClipFrameGuard.For(clip, source.drawMode);
            r.sprite = clip.frames[0];
            r.drawMode = source.drawMode;
            if (source.drawMode != SpriteDrawMode.Simple) {
                r.size = source.size;
                r.tileMode = source.tileMode;
            }

            r.color = source.color;
            r.sharedMaterial = source.sharedMaterial;
            r.sortingLayerID = source.sortingLayerID;
            r.sortingOrder = source.sortingOrder;
            r.flipX = source.flipX;
            r.flipY = source.flipY;
            r.maskInteraction = source.maskInteraction;

            SceneManager.MoveGameObjectToScene(go, scene);
            var fx = go.AddComponent<OneShotSpriteFx>();
            fx._renderer = r;
            fx._player.Play(clip);
        }

        private void Update() {
            _player.Tick(Time.deltaTime, 1f);
            if (_player.Finished) {
                Destroy(gameObject);
                return;
            }

            var sprite = _player.Sprite;
            if (_renderer.sprite != sprite) // 빈 프레임은 null이라 그대로 감춘다
                _renderer.sprite = sprite;
        }
    }
}
