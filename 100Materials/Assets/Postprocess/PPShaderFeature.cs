using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class PPShaderFeature : ScriptableRendererFeature
{
    [System.Serializable]
    public class Settings
    {
        public Material material;
        [Range(0, 1)] public float intensity = 1.0f;
        public RenderPassEvent renderPassEvent = RenderPassEvent.AfterRenderingTransparents;
    }

    public Settings settings = new Settings();
    private PPShaderPass pass;

    public override void Create()
    {
        pass = new PPShaderPass(settings);
    }

    protected override void Dispose(bool disposing)
    {
        pass?.Dispose();
    }

    public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
    {
        pass.ConfigureInput(ScriptableRenderPassInput.Color); // 需要颜色缓冲
        renderer.EnqueuePass(pass);
    }
}

public class PPShaderPass : ScriptableRenderPass
{
    private PPShaderFeature.Settings settings;
    private RTHandle tempColorTexture;

    public PPShaderPass(PPShaderFeature.Settings settings)
    {
        this.settings = settings;
        renderPassEvent = settings.renderPassEvent;
    }

    public override void OnCameraSetup(CommandBuffer cmd, ref RenderingData renderingData)
    {
        RenderTextureDescriptor descriptor = renderingData.cameraData.cameraTargetDescriptor;
        descriptor.depthBufferBits = 0;
        descriptor.msaaSamples = 1;
        RenderingUtils.ReAllocateIfNeeded(
            ref tempColorTexture,
            descriptor,
            FilterMode.Bilinear,
            TextureWrapMode.Clamp,
            name: "_PPShaderTempColor");
    }

    public override void Execute(ScriptableRenderContext context, ref RenderingData renderingData)
    {
        if (settings.material == null)
        {
            Debug.LogWarning("Post-process material is not assigned.");
            return;
        }

        CommandBuffer cmd = CommandBufferPool.Get("PPShaderPass");
        // cmd.SetGlobalFloat("_Intensity", settings.intensity);
        settings.material.SetFloat("_Intensity", settings.intensity);

        RTHandle cameraColorTarget = renderingData.cameraData.renderer.cameraColorTargetHandle;
        Blitter.BlitCameraTexture(cmd, cameraColorTarget, tempColorTexture, settings.material, 0);
        Blitter.BlitCameraTexture(cmd, tempColorTexture, cameraColorTarget);

        context.ExecuteCommandBuffer(cmd);
        CommandBufferPool.Release(cmd);
    }

    public void Dispose()
    {
        tempColorTexture?.Release();
    }
}
