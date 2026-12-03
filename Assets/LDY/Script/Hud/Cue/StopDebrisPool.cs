using System.Collections.Generic;
using LDY.Hud.Core;
using UnityEngine;

namespace LDY.Hud {
    // 풀릴 때 터지는 픽셀 파편. 정사각형 하나짜리 스프라이트를 코드로 만들어 쓰고, 정해진 개수만 돌려 쓴다.
    // 위치는 칸 단위로만 움직이고 월드 격자(칸 크기)에 스냅한다.
    internal sealed class StopDebrisPool {
        private const int Capacity = 48;
        private const float PieceCells = 2f;

        private sealed class Piece {
            public SpriteRenderer Renderer;
            public Vector3 Origin;
            public float Start;
            public float Seconds;
            public float Speed;
            public float Cell;
            public int Index;
            public int Count;
            public Color Color;
            public bool Live;
        }

        private readonly List<Piece> _pieces = new List<Piece>();
        private Sprite _sprite;
        private Texture2D _texture;

        public void Spawn(Transform root, Material material, int sortingLayerId, int sortingOrder, Color color, float cell,
            IList<Vector3> origins, float now, float seconds, float speed) {
            EnsureSprite();
            var count = origins.Count;
            for (var i = 0; i < count; i++) {
                var piece = Take(root);
                if (piece == null)
                    return;

                piece.Origin = origins[i];
                piece.Start = now;
                piece.Seconds = seconds;
                piece.Speed = speed;
                piece.Cell = cell;
                piece.Index = i;
                piece.Count = count;
                piece.Color = color;
                piece.Live = true;
                var renderer = piece.Renderer;
                renderer.sharedMaterial = material;
                renderer.sprite = _sprite;
                renderer.sortingLayerID = sortingLayerId;
                renderer.sortingOrder = sortingOrder;
                renderer.transform.localScale = new Vector3(cell * PieceCells, cell * PieceCells, 1f);
                renderer.enabled = true;
                Place(piece, 0f);
            }
        }

        public void Tick(float now) {
            foreach (var piece in _pieces) {
                if (!piece.Live)
                    continue;

                var elapsed = now - piece.Start;
                var fade = StopCueMotion.Fade(elapsed, piece.Seconds);
                if (fade <= 0f) {
                    piece.Live = false;
                    piece.Renderer.enabled = false;
                    continue;
                }

                Place(piece, elapsed);
                piece.Renderer.color = new Color(piece.Color.r, piece.Color.g, piece.Color.b, piece.Color.a * fade);
            }
        }

        public void HideAll() {
            foreach (var piece in _pieces) {
                piece.Live = false;
                if (piece.Renderer != null)
                    piece.Renderer.enabled = false;
            }
        }

        private static void Place(Piece piece, float elapsed) {
            var offset = StopCueMotion.DebrisCell(piece.Index, piece.Count, elapsed, piece.Speed);
            var x = PixelSnap.Snap(piece.Origin.x, piece.Cell) + offset.X * piece.Cell;
            var y = PixelSnap.Snap(piece.Origin.y, piece.Cell) + offset.Y * piece.Cell;
            piece.Renderer.transform.position = new Vector3(x, y, piece.Origin.z);
        }

        private Piece Take(Transform root) {
            foreach (var piece in _pieces)
                if (!piece.Live && piece.Renderer != null) {
                    piece.Renderer.transform.SetParent(root, false);
                    return piece;
                }

            _pieces.RemoveAll(p => p.Renderer == null);
            if (_pieces.Count >= Capacity)
                return null;

            var go = new GameObject("LDY_StopDebris") { hideFlags = HideFlags.DontSave };
            go.transform.SetParent(root, false);
            var created = new Piece { Renderer = go.AddComponent<SpriteRenderer>() };
            created.Renderer.enabled = false;
            _pieces.Add(created);
            return created;
        }

        private void EnsureSprite() {
            if (_sprite != null)
                return;

            _texture = new Texture2D(1, 1, TextureFormat.RGBA32, false) {
                filterMode = FilterMode.Point,
                hideFlags = HideFlags.DontSave
            };
            _texture.SetPixel(0, 0, Color.white);
            _texture.Apply(false);
            _sprite = Sprite.Create(_texture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
            _sprite.hideFlags = HideFlags.DontSave;
        }

        public void Dispose() {
            foreach (var piece in _pieces)
                if (piece.Renderer != null)
                    Object.Destroy(piece.Renderer.gameObject);
            _pieces.Clear();
            if (_sprite != null)
                Object.Destroy(_sprite);
            if (_texture != null)
                Object.Destroy(_texture);
            _sprite = null;
            _texture = null;
        }
    }
}
