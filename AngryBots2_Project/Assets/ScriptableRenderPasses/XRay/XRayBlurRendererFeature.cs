using UnityEngine;
using UnityEngine.Rendering;
#if UNITY_RENDER_PIPELINE_UNIVERSAL
using UnityEngine.Rendering.Universal;
#endif

#if UNITY_RENDER_PIPELINE_UNIVERSAL
public class XRayBlurRendererFeature : ScriptableRendererFeature
{
    [System.Serializable]
    public class Settings
    {
        public RenderPassEvent renderPassEvent = RenderPassEvent.BeforeRenderingTransparents;
        public Shader blurShader;
    }

    private class XRayBlurRenderPass : ScriptableRenderPass
    {
        private static readonly int OffsetsId = Shader.PropertyToID("offsets");
        private static readonly int GrabBlurTextureId = Shader.PropertyToID("_GrabBlurTexture");

        private readonly Material m_BlurMaterial;
        private RTHandle m_Source;
        private RTHandle m_BlurTextureA;
        private RTHandle m_BlurTextureB;
        private RenderTextureDescriptor m_CameraDescriptor;

        public XRayBlurRenderPass(Material blurMaterial)
        {
            m_BlurMaterial = blurMaterial;
        }

        public void Setup(RTHandle source, RenderTextureDescriptor cameraDescriptor)
        {
            m_Source = source;
            m_CameraDescriptor = cameraDescriptor;
        }

        public override void OnCameraSetup(CommandBuffer cmd, ref RenderingData renderingData)
        {
            var blurSettings = BlurGrabPass.ActiveInstance;
            if (blurSettings == null)
            {
                return;
            }

            var descriptor = m_CameraDescriptor;
            descriptor.depthBufferBits = 0;
            descriptor.msaaSamples = 1;

            int downsample = Mathf.Max(1, blurSettings.downsample);
            descriptor.width = Mathf.Max(1, descriptor.width / downsample);
            descriptor.height = Mathf.Max(1, descriptor.height / downsample);

            RenderingUtils.ReAllocateIfNeeded(ref m_BlurTextureA, descriptor, FilterMode.Bilinear, TextureWrapMode.Clamp, name: "_GrabBlurTextureA");
            RenderingUtils.ReAllocateIfNeeded(ref m_BlurTextureB, descriptor, FilterMode.Bilinear, TextureWrapMode.Clamp, name: "_GrabBlurTextureB");
        }

        public override void Execute(ScriptableRenderContext context, ref RenderingData renderingData)
        {
            var blurSettings = BlurGrabPass.ActiveInstance;
            if (blurSettings == null || m_BlurMaterial == null || m_Source == null || m_BlurTextureA == null || m_BlurTextureB == null)
            {
                return;
            }

            var cmd = CommandBufferPool.Get("XRay Blur Grab Pass");

            using (new ProfilingScope(cmd, new ProfilingSampler("XRay Blur Grab Pass")))
            {
                Blitter.BlitCameraTexture(cmd, m_Source, m_BlurTextureA);

                Vector2 blurAmount = blurSettings.m_BlurAmount;
                float width = Mathf.Max(1f, m_CameraDescriptor.width);
                float height = Mathf.Max(1f, m_CameraDescriptor.height);

                cmd.SetGlobalVector(OffsetsId, new Vector4(blurAmount.x / width, 0f, 0f, 0f));
                Blitter.BlitCameraTexture(cmd, m_BlurTextureA, m_BlurTextureB, m_BlurMaterial, 0);

                cmd.SetGlobalVector(OffsetsId, new Vector4(0f, blurAmount.y / height, 0f, 0f));
                Blitter.BlitCameraTexture(cmd, m_BlurTextureB, m_BlurTextureA, m_BlurMaterial, 0);

                cmd.SetGlobalTexture(GrabBlurTextureId, m_BlurTextureA.nameID);
            }

            context.ExecuteCommandBuffer(cmd);
            CommandBufferPool.Release(cmd);
        }

        public void Dispose()
        {
            m_BlurTextureA?.Release();
            m_BlurTextureB?.Release();
        }
    }

    public Settings settings = new Settings();

    private Material m_BlurMaterial;
    private XRayBlurRenderPass m_BlurPass;

    public override void Create()
    {
        var shader = settings.blurShader != null ? settings.blurShader : Shader.Find("Hidden/Blur");
        if (shader == null)
        {
            Debug.LogWarning("XRayBlurRendererFeature could not find shader 'Hidden/Blur'.");
            return;
        }

        if (m_BlurMaterial == null)
        {
            m_BlurMaterial = CoreUtils.CreateEngineMaterial(shader);
        }

        m_BlurPass ??= new XRayBlurRenderPass(m_BlurMaterial);
        m_BlurPass.renderPassEvent = settings.renderPassEvent;
        m_BlurPass.ConfigureInput(ScriptableRenderPassInput.Color);
    }

    public override void SetupRenderPasses(ScriptableRenderer renderer, in RenderingData renderingData)
    {
        if (m_BlurPass == null || BlurGrabPass.ActiveInstance == null)
        {
            return;
        }

        m_BlurPass.Setup(renderer.cameraColorTargetHandle, renderingData.cameraData.cameraTargetDescriptor);
    }

    public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
    {
        if (m_BlurPass == null || BlurGrabPass.ActiveInstance == null)
        {
            return;
        }

        if (renderingData.cameraData.isPreviewCamera)
        {
            return;
        }

        renderer.EnqueuePass(m_BlurPass);
    }

    protected override void Dispose(bool disposing)
    {
        m_BlurPass?.Dispose();
        m_BlurPass = null;

        CoreUtils.Destroy(m_BlurMaterial);
        m_BlurMaterial = null;
    }
}
#else
public class XRayBlurRendererFeature : ScriptableObject
{
}
#endif
