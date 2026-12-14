using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace CozyGame.Gameplay.Rendering
{
    /// <summary>
    /// Contour (blanc par défaut) autour des <see cref="OutlineTargets"/> : les objets sont dessinés en blanc dans un masque,
    /// puis une passe plein écran trace le bord du masque par-dessus l'image. Épaisseur constante à l'écran, quel que soit
    /// le modèle (pas besoin de normales lissées). À ajouter dans les Renderer Features du Universal Renderer.
    /// </summary>
    public class InteractionOutlineFeature : ScriptableRendererFeature
    {
        [Tooltip("Hidden/CozyGame/OutlineMask")]
        [SerializeField] private Shader maskShader;
        [Tooltip("Hidden/CozyGame/OutlineComposite")]
        [SerializeField] private Shader compositeShader;
        [SerializeField] private Color color = Color.white;
        [Tooltip("Épaisseur du contour, en pixels pour un écran de 1080 px de haut.")]
        [SerializeField, Range(1f, 10f)] private float width = 3f;
        [SerializeField] private RenderPassEvent passEvent = RenderPassEvent.BeforeRenderingPostProcessing;

        private Material maskMaterial;
        private Material compositeMaterial;
        private OutlinePass pass;

        public override void Create()
        {
            pass = new OutlinePass { renderPassEvent = passEvent };
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            if (OutlineTargets.Renderers.Count == 0 || renderingData.cameraData.cameraType != CameraType.Game)
                return;
            if (maskShader == null || compositeShader == null)
                return;

            if (maskMaterial == null)
                maskMaterial = CoreUtils.CreateEngineMaterial(maskShader);
            if (compositeMaterial == null)
                compositeMaterial = CoreUtils.CreateEngineMaterial(compositeShader);

            pass.renderPassEvent = passEvent;
            pass.Setup(maskMaterial, compositeMaterial, color, width);
            renderer.EnqueuePass(pass);
        }

        protected override void Dispose(bool disposing)
        {
            CoreUtils.Destroy(maskMaterial);
            CoreUtils.Destroy(compositeMaterial);
        }

        private class OutlinePass : ScriptableRenderPass
        {
            private static readonly int ColorId = Shader.PropertyToID("_OutlineColor");
            private static readonly int WidthId = Shader.PropertyToID("_OutlineWidth");

            private readonly List<Renderer> renderers = new();
            private Material mask;
            private Material composite;
            private Color color;
            private float width;

            private class MaskData
            {
                public List<Renderer> Renderers;
                public Material Material;
            }

            private class CompositeData
            {
                public TextureHandle Mask;
                public Material Material;
            }

            public void Setup(Material maskMaterial, Material compositeMaterial, Color outlineColor, float outlineWidth)
            {
                mask = maskMaterial;
                composite = compositeMaterial;
                color = outlineColor;
                width = outlineWidth;
                renderers.Clear();
                renderers.AddRange(OutlineTargets.Renderers);
            }

            public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
            {
                var resources = frameData.Get<UniversalResourceData>();
                var cameraData = frameData.Get<UniversalCameraData>();
                if (resources.isActiveTargetBackBuffer)
                    return;

                RenderTextureDescriptor descriptor = cameraData.cameraTargetDescriptor;
                descriptor.depthStencilFormat = GraphicsFormat.None;
                descriptor.msaaSamples = 1;
                descriptor.graphicsFormat = GraphicsFormat.R8_UNorm;
                TextureHandle maskTexture = UniversalRenderer.CreateRenderGraphTexture(renderGraph, descriptor, "_InteractionOutlineMask", true);

                using (IRasterRenderGraphBuilder builder = renderGraph.AddRasterRenderPass("Interaction Outline Mask", out MaskData data))
                {
                    data.Renderers = renderers;
                    data.Material = mask;
                    builder.SetRenderAttachment(maskTexture, 0);
                    builder.AllowPassCulling(false);
                    builder.SetRenderFunc((MaskData passData, RasterGraphContext context) =>
                    {
                        foreach (Renderer target in passData.Renderers)
                        {
                            if (target == null || !target.enabled || !target.gameObject.activeInHierarchy)
                                continue;

                            int submeshes = Mathf.Max(1, target.sharedMaterials.Length);
                            for (int submesh = 0; submesh < submeshes; submesh++)
                                context.cmd.DrawRenderer(target, passData.Material, submesh, 0);
                        }
                    });
                }

                composite.SetColor(ColorId, color);
                composite.SetFloat(WidthId, width * cameraData.cameraTargetDescriptor.height / 1080f);

                using (IRasterRenderGraphBuilder builder = renderGraph.AddRasterRenderPass("Interaction Outline Composite", out CompositeData data))
                {
                    data.Mask = maskTexture;
                    data.Material = composite;
                    builder.UseTexture(maskTexture);
                    builder.SetRenderAttachment(resources.activeColorTexture, 0);
                    builder.SetRenderFunc((CompositeData passData, RasterGraphContext context) =>
                        Blitter.BlitTexture(context.cmd, passData.Mask, new Vector4(1f, 1f, 0f, 0f), passData.Material, 0));
                }
            }
        }
    }
}
