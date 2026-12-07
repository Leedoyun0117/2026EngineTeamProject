using System.IO;
using System.Linq;
using LDY.BackgroundEditor;
using LDY.Flow;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace LDY.FlowEditor {
    // 배치 모드 실행: Unity -batchmode -projectPath . -executeMethod LDY.FlowEditor.ThumbnailCaptureCli.Run -quit
    public static class ThumbnailCaptureCli {
        public static void Run() {
            var log = new FlowLog("[Merge] Capture Thumbnails (batch)");
            ThumbnailCapture.Run(log);
            log.Print();
        }
    }

    // Ready 씬마다 맵 전체(Confiner > Bounds > 타일맵)가 들어오게 메인 카메라 옮겨 192x108 촬영
    // 씬 저장 없음, 끝나면 원래 열려 있던 씬 구성으로 복구
    internal static class ThumbnailCapture {
        private const int Width = 192;
        private const int Height = 108;
        private const int Supersample = 4;
        private const float PixelsPerUnit = 100f;

        // OpenScene이 참조 없는 에셋을 언로드해 카탈로그가 파괴됨 → 씬 열기 전에 값만 복사해 두고 끝나면 다시 로드
        private readonly struct Target {
            public Target(StageEntry entry, StageCatalog catalog) {
                Id = entry.id;
                ScenePath = entry.scenePath;
                SubRoot = entry.subRootName;
                KnownRoots = catalog.SubStagesIn(entry.scenePath).Select(e => e.subRootName).ToArray();
            }

            public string Id { get; }
            public string ScenePath { get; }
            public string SubRoot { get; }
            public string[] KnownRoots { get; }
            public bool UsesSubRoot => !string.IsNullOrEmpty(SubRoot);
        }

        public static void Run(FlowLog log) {
            var catalog = LoadCatalog();
            if (catalog == null) {
                log.Warn("카탈로그가 없다. LDY/Flow/Build Flow Assets 먼저 실행");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var targets = catalog.Entries.Where(e => e.IsReady).Select(e => new Target(e, catalog)).ToList();
            var setup = EditorSceneManager.GetSceneManagerSetup();
            FlowPaths.EnsureFolder(FlowPaths.Thumbnails);
            var captured = targets.Where(t => Capture(t, log)).Select(t => t.Id).ToList();

            if (setup.Length > 0 && setup.All(s => !string.IsNullOrEmpty(s.path)))
                EditorSceneManager.RestoreSceneManagerSetup(setup);
            AssetDatabase.Refresh();
            catalog = LoadCatalog();
            foreach (var id in captured) Link(catalog, id, log);
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            log.Info($"찍음 {captured.Count}개, 대상 {targets.Count}개");
        }

        private static StageCatalog LoadCatalog() => AssetDatabase.LoadAssetAtPath<StageCatalog>(FlowPaths.Catalog);

        private static bool Capture(Target target, FlowLog log) {
            if (!File.Exists(target.ScenePath)) {
                log.Warn($"{target.Id}: 씬 파일 없음 {target.ScenePath}");
                return false;
            }

            var scene = EditorSceneManager.OpenScene(target.ScenePath, OpenSceneMode.Single);
            if (target.UsesSubRoot && SubStageRoots.Apply(scene, target.SubRoot, target.KnownRoots) == null) {
                log.Warn($"{target.Id}: 루트 {target.SubRoot} 없음");
                return false;
            }

            var camera = FindCamera(scene);
            if (camera == null) {
                log.Warn($"{target.Id}: 카메라 없음");
                return false;
            }

            var framing = FrameMap(scene, camera);
            File.WriteAllBytes(PathOf(target.Id), Render(camera));
            log.Info($"{target.Id}: {target.ScenePath}{(target.UsesSubRoot ? $" [{target.SubRoot}]" : "")} {framing} -> {PathOf(target.Id)}");
            return true;
        }

        private static Camera FindCamera(Scene scene) {
            var cameras = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Camera>(true)).ToList();
            return cameras.FirstOrDefault(c => c.CompareTag("MainCamera")) ?? cameras.FirstOrDefault();
        }

        // 저장 안 하니 카메라 그냥 이동. Brain/픽셀퍼펙트 등 카메라 구동 컴포넌트는 덮어쓰지 못하게 꺼 둠
        private static string FrameMap(Scene scene, Camera camera) {
            if (!BackgroundMapFitter.TryFindBounds(scene, out var bounds, out var source)) return "(맵 bounds 없음, 카메라 그대로)";

            foreach (var behaviour in camera.GetComponents<MonoBehaviour>())
                if (!(behaviour is UniversalAdditionalCameraData))
                    behaviour.enabled = false;

            const float aspect = (float)Width / Height;
            camera.orthographic = true;
            camera.orthographicSize = Mathf.Max(bounds.height * 0.5f, bounds.width * 0.5f / aspect);
            camera.transform.position = new Vector3(bounds.center.x, bounds.center.y, camera.transform.position.z);
            return $"[{source} {bounds.width:0.#}x{bounds.height:0.#}]";
        }

        private static byte[] Render(Camera camera) {
            const int w = Width * Supersample, h = Height * Supersample;
            var target = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { filterMode = FilterMode.Point };
            var previousTarget = camera.targetTexture;
            var previousActive = RenderTexture.active;
            try {
                var request = new RenderPipeline.StandardRequest { destination = target };
                if (RenderPipeline.SupportsRenderRequest(camera, request)) {
                    RenderPipeline.SubmitRenderRequest(camera, request);
                }
                else {
                    camera.targetTexture = target;
                    camera.Render();
                }

                RenderTexture.active = target;
                var big = new Texture2D(w, h, TextureFormat.RGBA32, false);
                big.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                big.Apply();
                var texture = Downsample(big);
                var png = texture.EncodeToPNG();
                Object.DestroyImmediate(big);
                Object.DestroyImmediate(texture);
                return png;
            }
            finally {
                camera.targetTexture = previousTarget;
                RenderTexture.active = previousActive;
                target.Release();
                Object.DestroyImmediate(target);
            }
        }

        // 맵 전체를 크게 축소하니 점 샘플링이면 타일 깨짐 → Supersample 배로 찍고 박스 평균으로 축소
        private static Texture2D Downsample(Texture2D big) {
            var src = big.GetPixels32();
            var dst = new Color32[Width * Height];
            const int srcWidth = Width * Supersample;
            const int count = Supersample * Supersample;
            for (var y = 0; y < Height; y++)
            for (var x = 0; x < Width; x++) {
                int r = 0, g = 0, b = 0;
                for (var dy = 0; dy < Supersample; dy++)
                for (var dx = 0; dx < Supersample; dx++) {
                    var c = src[(y * Supersample + dy) * srcWidth + x * Supersample + dx];
                    r += c.r;
                    g += c.g;
                    b += c.b;
                }

                dst[y * Width + x] = new Color32((byte)(r / count), (byte)(g / count), (byte)(b / count), 255);
            }

            var texture = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
            texture.SetPixels32(dst);
            texture.Apply();
            return texture;
        }

        private static void Link(StageCatalog catalog, string id, FlowLog log) {
            var path = PathOf(id);
            if (AssetImporter.GetAtPath(path) is TextureImporter importer) {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = PixelsPerUnit;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }

            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null) {
                log.Warn($"{id}: 스프라이트로 읽지 못함 {path}");
                return;
            }

            catalog.Find(id).thumbnail = sprite;
        }

        private static string PathOf(string id) => $"{FlowPaths.Thumbnails}/{id}.png";
    }
}
