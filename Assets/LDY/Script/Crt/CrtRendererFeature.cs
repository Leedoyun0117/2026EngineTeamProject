using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

namespace LDY.Crt {
    // 풀스크린 CRT 후처리. 렌더러 에셋에는 메뉴(LDY/Crt/2. Register ...)로 등록한다.
    // Overlay 캔버스는 카메라 렌더 뒤에 그려지므로 이 효과를 받지 않는다(HUD·메뉴 보호).
    public sealed class CrtRendererFeature : ScriptableRendererFeature {
        private static readonly int ScanlineIntensity = Shader.PropertyToID("_ScanlineIntensity");
        private static readonly int ScanlineCount = Shader.PropertyToID("_ScanlineCount");
        private static readonly int VignetteIntensity = Shader.PropertyToID("_VignetteIntensity");
        private static readonly int VignetteSoftness = Shader.PropertyToID("_VignetteSoftness");
        private static readonly int ColorBleed = Shader.PropertyToID("_ColorBleed");
        private static readonly int Saturation = Shader.PropertyToID("_Saturation");
        private static readonly int Contrast = Shader.PropertyToID("_Contrast");
        private static readonly int Tint = Shader.PropertyToID("_Tint");
        private static readonly int TintStrength = Shader.PropertyToID("_TintStrength");

        [SerializeField] private Shader shader;

        private Material _material;
        private CrtPass _pass;

        public override void Create() {
            if (shader == null) shader = Shader.Find("LDY/CrtPost");
            if (shader != null) _material = CoreUtils.CreateEngineMaterial(shader);
            _pass = new CrtPass { renderPassEvent = RenderPassEvent.AfterRenderingPostProcessing };
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData) {
            if (_material == null) return;

            var camera = renderingData.cameraData;
            if (camera.cameraType != CameraType.Game || camera.renderType == CameraRenderType.Overlay) return;

            var settings = CrtSettings.Shared;
            if (!CrtRuntime.ShouldRender(settings)) return;

            Apply(_material, settings, settings.GradeEnabled ? CrtRuntime.Grade : CrtGrade.Neutral);
            _pass.Setup(_material);
            renderer.EnqueuePass(_pass);
        }

        protected override void Dispose(bool disposing) {
            CoreUtils.Destroy(_material);
            _material = null;
        }

        private static void Apply(Material m, CrtSettings s, CrtGrade g) {
            m.SetFloat(ScanlineIntensity, s.ScanlineIntensity);
            m.SetFloat(ScanlineCount, s.ScanlineCount);
            m.SetFloat(VignetteIntensity, s.VignetteIntensity);
            m.SetFloat(VignetteSoftness, s.VignetteSoftness);
            m.SetFloat(ColorBleed, s.ColorBleed);
            m.SetFloat(Saturation, g.saturation);
            m.SetFloat(Contrast, g.contrast);
            m.SetColor(Tint, g.tint);
            m.SetFloat(TintStrength, g.tintStrength);
        }

        private sealed class CrtPass : ScriptableRenderPass {
            private Material _material;

            public CrtPass() {
                profilingSampler = new ProfilingSampler("LDY CRT");
                // 2D 렌더러가 카메라 색을 백버퍼 대신 읽을 수 있는 텍스처에 그리도록 한다.
                requiresIntermediateTexture = true;
            }

            public void Setup(Material material) => _material = material;

            public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData) {
                var resources = frameData.Get<UniversalResourceData>();
                if (!resources.cameraColor.IsValid()) return;

                var desc = renderGraph.GetTextureDesc(resources.cameraColor);
                desc.name = "_LdyCrtColorCopy";
                desc.clearBuffer = false;
                desc.msaaSamples = MSAASamples.None;

                var source = resources.activeColorTexture;
                var copy = renderGraph.CreateTexture(desc);
                renderGraph.AddBlitPass(source, copy, Vector2.one, Vector2.zero, passName: "LDY CRT Copy");
                renderGraph.AddBlitPass(new RenderGraphUtils.BlitMaterialParameters(copy, source, _material, 0),
                    passName: "LDY CRT");
            }
        }
    }
}
