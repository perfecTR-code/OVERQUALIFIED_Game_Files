using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Unity 6 URP 17.1 RenderGraph tabanlı, yalnızca FPS_WeaponOverlayCamera (WeaponViewmodel katmanı)
/// üzerinde çalışan Call of Duty: Modern Warfare tarzı Silah Motion Blur özelliği.
/// Dünya piksellerini kesinlikle bulanıklaştırmaz.
/// </summary>
public class WeaponMotionBlurRendererFeature : ScriptableRendererFeature
{
    [SerializeField]
    public Shader motionBlurShader;

    private Material _material;
    private WeaponMotionBlurPass _pass;

    public override void Create()
    {
        if (_pass == null)
        {
            _pass = new WeaponMotionBlurPass();
        }
        _pass.renderPassEvent = RenderPassEvent.AfterRenderingTransparents;
        _pass.ConfigureInput(ScriptableRenderPassInput.Depth | ScriptableRenderPassInput.Motion);
    }

    public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
    {
        if (!Application.isPlaying) return;
        if (!WeaponMotionBlurSettings.Enabled || WeaponMotionBlurSettings.Intensity <= 0.001f) return;
        if (PauseMenuUI.IsPaused || Time.timeScale <= 0.0001f) return;

        ref CameraData camData = ref renderingData.cameraData;
        if (camData.renderType != CameraRenderType.Overlay) return;
        FPSWeaponOverlayCamera overlayComp = FPSWeaponOverlayCamera.Instance;
        if (overlayComp == null || camData.camera != overlayComp.OverlayCamera) return;

        if (_material == null)
        {
            Shader shader = motionBlurShader != null
                ? motionBlurShader
                : Shader.Find("Hidden/Overqualified/WeaponMotionBlur");
            if (shader == null) return;
            _material = CoreUtils.CreateEngineMaterial(shader);
        }

        if (_material == null || _pass == null) return;

        float dt = Mathf.Max(Time.unscaledDeltaTime, 1f / 300f);
        float fpsScale = Mathf.Clamp((1f / 60f) / dt, 0.35f, 2.5f);
        float effectiveIntensity = WeaponMotionBlurSettings.Intensity * 0.95f * fpsScale;

        _pass.Setup(
            _material,
            effectiveIntensity,
            WeaponMotionBlurSettings.MaxBlurRadius,
            WeaponMotionBlurSettings.SampleCount);

        renderer.EnqueuePass(_pass);
    }

    protected override void Dispose(bool disposing)
    {
        if (_material != null)
        {
            CoreUtils.Destroy(_material);
            _material = null;
        }
    }

    private sealed class WeaponMotionBlurPass : ScriptableRenderPass
    {
        private static readonly int s_BlitTextureId = Shader.PropertyToID("_BlitTexture");
        private static readonly int s_BlitScaleBiasId = Shader.PropertyToID("_BlitScaleBias");
        private static readonly int s_WeaponDepthTexId = Shader.PropertyToID("_WeaponDepthTex");
        private static readonly int s_WeaponMotionTexId = Shader.PropertyToID("_WeaponMotionTex");
        private static readonly int s_IntensityId = Shader.PropertyToID("_Intensity");
        private static readonly int s_MaxBlurRadiusId = Shader.PropertyToID("_MaxBlurRadius");
        private static readonly int s_SampleCountId = Shader.PropertyToID("_SampleCount");

        private static readonly MaterialPropertyBlock s_SharedPropertyBlock = new MaterialPropertyBlock();

        private Material _material;
        private float _intensity;
        private float _maxBlurRadius;
        private float _sampleCount;

        public WeaponMotionBlurPass()
        {
            profilingSampler = new ProfilingSampler("CoD MW Weapon Motion Blur");
        }

        public void Setup(Material material, float intensity, float maxBlurRadius, int sampleCount)
        {
            _material = material;
            _intensity = intensity;
            _maxBlurRadius = maxBlurRadius;
            _sampleCount = (float)sampleCount;
        }

        private class CopyPassData
        {
            internal TextureHandle inputTexture;
        }

        private class MainPassData
        {
            internal Material material;
            internal TextureHandle inputTexture;
            internal TextureHandle depthTexture;
            internal TextureHandle motionTexture;
            internal float intensity;
            internal float maxBlurRadius;
            internal float sampleCount;
        }

        public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
        {
            if (_material == null) return;

            UniversalResourceData resourcesData = frameData.Get<UniversalResourceData>();
            if (resourcesData.isActiveTargetBackBuffer
                || !resourcesData.activeColorTexture.IsValid()
                || !resourcesData.cameraDepthTexture.IsValid()
                || !resourcesData.motionVectorColor.IsValid())
            {
                return;
            }

            var targetDesc = renderGraph.GetTextureDesc(resourcesData.cameraColor);
            targetDesc.name = "_WeaponMotionBlurColorCopy";
            targetDesc.clearBuffer = false;

            TextureHandle activeColor = resourcesData.activeColorTexture;
            TextureHandle copiedColor = renderGraph.CreateTexture(targetDesc);

            using (var builder = renderGraph.AddRasterRenderPass<CopyPassData>("Copy Weapon Color for Motion Blur", out var copyData, profilingSampler))
            {
                copyData.inputTexture = activeColor;
                builder.UseTexture(copyData.inputTexture, AccessFlags.Read);
                builder.SetRenderAttachment(copiedColor, 0, AccessFlags.Write);
                builder.SetRenderFunc(static (CopyPassData data, RasterGraphContext rgContext) =>
                {
                    Blitter.BlitTexture(rgContext.cmd, data.inputTexture, new Vector4(1f, 1f, 0f, 0f), 0f, false);
                });
            }

            using (var builder = renderGraph.AddRasterRenderPass<MainPassData>("CoD MW Weapon Motion Blur", out var passData, profilingSampler))
            {
                passData.material = _material;
                passData.inputTexture = copiedColor;
                passData.depthTexture = resourcesData.cameraDepthTexture;
                passData.motionTexture = resourcesData.motionVectorColor;
                passData.intensity = _intensity;
                passData.maxBlurRadius = _maxBlurRadius;
                passData.sampleCount = _sampleCount;

                builder.UseTexture(passData.inputTexture, AccessFlags.Read);
                builder.UseTexture(passData.depthTexture, AccessFlags.Read);
                builder.UseTexture(passData.motionTexture, AccessFlags.Read);
                builder.SetRenderAttachment(activeColor, 0, AccessFlags.Write);

                builder.SetRenderFunc(static (MainPassData data, RasterGraphContext rgContext) =>
                {
                    s_SharedPropertyBlock.Clear();
                    s_SharedPropertyBlock.SetTexture(s_BlitTextureId, data.inputTexture);
                    s_SharedPropertyBlock.SetVector(s_BlitScaleBiasId, new Vector4(1f, 1f, 0f, 0f));
                    s_SharedPropertyBlock.SetTexture(s_WeaponDepthTexId, data.depthTexture);
                    s_SharedPropertyBlock.SetTexture(s_WeaponMotionTexId, data.motionTexture);
                    s_SharedPropertyBlock.SetFloat(s_IntensityId, data.intensity);
                    s_SharedPropertyBlock.SetFloat(s_MaxBlurRadiusId, data.maxBlurRadius);
                    s_SharedPropertyBlock.SetFloat(s_SampleCountId, data.sampleCount);

                    rgContext.cmd.DrawProcedural(Matrix4x4.identity, data.material, 0, MeshTopology.Triangles, 3, 1, s_SharedPropertyBlock);
                });
            }
        }
    }
}
