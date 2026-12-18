using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

namespace VisionQuestVR.XR
{
    /// <summary>
    /// URP ScriptableRendererFeature that applies per-eye dichoptic optical modifications
    /// (contrast, brightness, blur, prism shift, anti-suppression flicker) in Single-Pass Instanced stereo.
    /// </summary>
    public class DichopticRendererFeature : ScriptableRendererFeature
    {
        [SerializeField] private Material dichopticMaterial;
        [SerializeField] private RenderPassEvent injectionPoint = RenderPassEvent.BeforeRenderingPostProcessing;

        private DichopticRenderPass _pass;

        public Material RuntimeMaterial => dichopticMaterial;

        public override void Create()
        {
            if (dichopticMaterial == null)
            {
                Shader shader = Shader.Find("VisionQuestVR/DichopticEyePostProcess");
                if (shader != null)
                {
                    dichopticMaterial = CoreUtils.CreateEngineMaterial(shader);
                }
            }

            _pass = new DichopticRenderPass(dichopticMaterial)
            {
                renderPassEvent = injectionPoint
            };
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            if (dichopticMaterial == null || _pass == null) return;
            if (renderingData.cameraData.cameraType != CameraType.Game) return;

            renderer.EnqueuePass(_pass);
        }

        private class DichopticRenderPass : ScriptableRenderPass
        {
            private readonly Material _material;
            private const string PassName = "VisionQuest Dichoptic Eye Pass";

            public DichopticRenderPass(Material material)
            {
                _material = material;
                requiresIntermediateTexture = true;
            }

            public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
            {
                if (_material == null) return;

                var resourceData = frameData.Get<UniversalResourceData>();
                if (resourceData.isActiveTargetBackBuffer) return;

                var source = resourceData.activeColorTexture;
                var desc = renderGraph.GetTextureDesc(source);
                desc.name = "VisionQuest_DichopticTemp";
                desc.clearBuffer = false;

                TextureHandle destination = renderGraph.CreateTexture(desc);

                var blitParams = new RenderGraphUtils.BlitMaterialParameters(source, destination, _material, 0);
                renderGraph.AddBlitPass(blitParams, PassName);

                resourceData.cameraColor = destination;
            }
        }
    }
}
