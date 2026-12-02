using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace LDY.Diagnostics {
    // 플레이 중 화면에 보이는 흰 세로줄을 찾는 진단 메뉴. 아무것도 저장하지 않는다.
    // 1) 메인 카메라를 Game 뷰 크기로 한 번 더 그려 흰 픽셀이 세로로 길게 이어진 열을 찾는다.
    // 2) 그 열을 덮는 렌더러를 하나씩 잠깐 꺼서 다시 그려 보고, 흰 열이 사라지면 그 렌더러를 원인으로 적는다.
    // 3) 카메라 그림에 흰 열이 없으면 Overlay UI나 Game 뷰 기즈모 쪽이므로, 오른쪽 가장자리 UI 그래픽을 적는다.
    internal static class WhiteLineProbe {
        private const float WhiteMin = 0.85f;       // 세 채널 모두 이 값 이상이면 흰 픽셀
        private const float ColumnFill = 0.5f;      // 열 높이의 이 비율 이상이 흰 픽셀이면 흰 열
        private const float UiEdge = 0.05f;         // 오른쪽 가장자리 UI 검사 폭(화면 폭 비율)

        [MenuItem("LDY/Debug/Probe White Vertical Line (Play Mode)")]
        private static void Probe() {
            if (!EditorApplication.isPlaying) {
                Debug.LogWarning("[WhiteLineProbe] 플레이 중에, 흰 세로줄이 보이는 상태에서 실행한다");
                return;
            }

            var cam = Camera.main;
            if (cam == null) {
                Debug.LogWarning("[WhiteLineProbe] MainCamera 태그 카메라가 없다");
                return;
            }

            var size = Handles.GetMainGameViewSize();
            int w = Mathf.Max(16, (int)size.x), h = Mathf.Max(16, (int)size.y);
            var sb = new StringBuilder($"[WhiteLineProbe] 카메라 {cam.name}, Game 뷰 {w}x{h}px, ortho {cam.orthographicSize}, 위치 {cam.transform.position}\n");

            var columns = WhiteColumns(Render(cam, w, h), w, h);
            if (columns.Count == 0) {
                sb.AppendLine("카메라 그림에는 흰 세로 열이 없다 → 월드 오브젝트가 아니다. Overlay UI 또는 Game 뷰 Gizmos(버튼 켜짐) 쪽이다.");
                AppendEdgeUi(sb, w, h);
                Debug.Log(sb.ToString());
                return;
            }

            foreach (var (from, to) in Ranges(columns)) {
                var mid = (from + to) / 2;
                var worldX = cam.ViewportToWorldPoint(new Vector3((mid + 0.5f) / w, 0.5f, 0f)).x;
                sb.AppendLine($"\n흰 열: 화면 x {from}~{to}px (오른쪽 끝에서 {w - 1 - to}px), 월드 x ≈ {worldX:0.###}");

                var halfPixel = cam.orthographicSize * 2f / h * 0.5f;
                var candidates = Covering(cam, worldX, halfPixel);
                if (candidates.Count == 0) sb.AppendLine("  이 열을 덮는 렌더러 없음 (카메라 배경색일 수 있음)");

                foreach (var r in candidates) {
                    var gone = DisappearsWithout(cam, r, w, h, from, to);
                    sb.AppendLine($"  {(gone ? "★원인" : "  -  ")} {Path(r.transform)} [{r.GetType().Name}] {Describe(r)}");
                }
            }

            Debug.Log(sb.ToString());
        }

        private static Color32[] Render(Camera cam, int w, int h) {
            var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var previousTarget = cam.targetTexture;
            var previousActive = RenderTexture.active;
            try {
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                tex.Apply();
                var pixels = tex.GetPixels32();
                Object.DestroyImmediate(tex);
                return pixels;
            }
            finally {
                cam.targetTexture = previousTarget;
                RenderTexture.active = previousActive;
                RenderTexture.ReleaseTemporary(rt);
            }
        }

        private static List<int> WhiteColumns(Color32[] pixels, int w, int h) {
            var result = new List<int>();
            var min = (byte)(WhiteMin * 255f);
            for (var x = 0; x < w; x++) {
                var white = 0;
                for (var y = 0; y < h; y++) {
                    var c = pixels[y * w + x];
                    if (c.r >= min && c.g >= min && c.b >= min) white++;
                }

                if (white >= h * ColumnFill) result.Add(x);
            }

            return result;
        }

        private static IEnumerable<(int, int)> Ranges(List<int> columns) {
            var start = columns[0];
            var prev = start;
            foreach (var x in columns.Skip(1)) {
                if (x == prev + 1) {
                    prev = x;
                    continue;
                }

                yield return (start, prev);
                start = prev = x;
            }

            yield return (start, prev);
        }

        private static List<Renderer> Covering(Camera cam, float worldX, float halfPixel) {
            var bottom = cam.ViewportToWorldPoint(new Vector3(0f, 0f, 0f)).y;
            var top = cam.ViewportToWorldPoint(new Vector3(0f, 1f, 0f)).y;
            return Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)
                .Where(r => r.enabled && r.gameObject.activeInHierarchy && (cam.cullingMask & (1 << r.gameObject.layer)) != 0)
                .Where(r => r.bounds.min.x <= worldX + halfPixel && r.bounds.max.x >= worldX - halfPixel)
                .Where(r => r.bounds.max.y >= bottom && r.bounds.min.y <= top)
                .OrderBy(r => r.sortingLayerID).ThenBy(r => r.sortingOrder)
                .ToList();
        }

        private static bool DisappearsWithout(Camera cam, Renderer r, int w, int h, int from, int to) {
            r.enabled = false;
            try {
                var columns = WhiteColumns(Render(cam, w, h), w, h);
                return !columns.Any(x => x >= from && x <= to);
            }
            finally {
                r.enabled = true;
            }
        }

        private static string Describe(Renderer r) {
            var b = r.bounds;
            var text = $"x {b.min.x:0.###}~{b.max.x:0.###}, y {b.min.y:0.###}~{b.max.y:0.###}, 정렬 {SortingLayer.IDToName(r.sortingLayerID)}/{r.sortingOrder}";
            switch (r) {
                case SpriteRenderer s:
                    text += $", 그림 {(s.sprite ? s.sprite.name : "없음")}, 색 {s.color}, drawMode {s.drawMode}, 크기 {s.size}, 배율 {s.transform.lossyScale}";
                    break;
                case LineRenderer l:
                    text += $", 선 색 {l.startColor}, 두께 {l.startWidth}, 점 {l.positionCount}";
                    break;
            }

            return text + $", 재질 {(r.sharedMaterial ? r.sharedMaterial.name : "없음")}";
        }

        // Overlay UI는 카메라 그림에 안 들어가므로 화면 오른쪽 가장자리를 덮는 밝은 그래픽을 따로 적는다.
        private static void AppendEdgeUi(StringBuilder sb, int w, int h) {
            var edge = w * (1f - UiEdge);
            var corners = new Vector3[4];
            var found = 0;
            foreach (var g in Object.FindObjectsByType<Graphic>(FindObjectsSortMode.None)) {
                if (!g.isActiveAndEnabled || g.canvas == null || g.canvas.renderMode != RenderMode.ScreenSpaceOverlay) continue;
                g.rectTransform.GetWorldCorners(corners);
                var minX = corners.Min(c => c.x);
                var maxX = corners.Max(c => c.x);
                var height = corners.Max(c => c.y) - corners.Min(c => c.y);
                if (maxX < edge || g.color.a < 0.05f) continue;
                found++;
                sb.AppendLine($"  UI {Path(g.transform)} [{g.GetType().Name}] 화면 x {minX:0}~{maxX:0}, 높이 {height:0}px, 색 {g.color}");
            }

            if (found == 0) sb.AppendLine("  오른쪽 가장자리 Overlay UI 없음 → Game 뷰 Gizmos 버튼을 끄고 다시 본다");
        }

        private static string Path(Transform t) {
            var names = new List<string>();
            for (; t != null; t = t.parent) names.Add(t.name);
            names.Reverse();
            return string.Join("/", names);
        }
    }
}
