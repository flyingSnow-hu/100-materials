using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class XRayShaderFeature : ScriptableRendererFeature
{
    [System.Serializable]
    public class Settings
    {
        public Material xRayMaterial;
        public LayerMask layerMask;
        public Material blockMaterial;
        public LayerMask blockLayerMask;
        public RenderPassEvent renderPassEvent = RenderPassEvent.AfterRenderingTransparents;
    }

    public Settings settings = new Settings();
    public XRayShaderPass pass;

    public override void Create()
    {
        // 创建Pass实例，传入执行时机和名称
        pass = new XRayShaderPass(settings);
        // 将Pass加入渲染队列
        // renderer.EnqueuePass(pass);
    }

    public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
    {
        pass.ConfigureInput(ScriptableRenderPassInput.Normal); // 需要法线缓冲
        renderer.EnqueuePass(pass);
    }
}

public class XRayShaderPass : ScriptableRenderPass
{
    private static readonly ShaderTagId[] ShaderTagIds =
    {
        new ShaderTagId("UniversalForward"),
        new ShaderTagId("UniversalForwardOnly"),
        new ShaderTagId("SRPDefaultUnlit")
    };

    private XRayShaderFeature.Settings settings;
    private bool hasWarnedLayerMaskOverlap;

    public XRayShaderPass(XRayShaderFeature.Settings settings)
    {
        this.settings = settings;
        renderPassEvent = settings.renderPassEvent;
    }

    public override void Execute(ScriptableRenderContext context, ref RenderingData renderingData)
    {
        if (settings.xRayMaterial == null || settings.blockMaterial == null)
        {
            Debug.LogWarning("XRay or Block material is not assigned.");
            return;
        }

        WarnIfLayerMasksOverlap();

        DrawObjectStencil(context, ref renderingData);
        DrawBlocks(context, ref renderingData);
        DrawObjects(context, ref renderingData);
    }

    private void DrawObjectStencil(ScriptableRenderContext context, ref RenderingData renderingData)
    {
        int xRayLayerMask = GetXRayLayerMask();
        FilteringSettings filteringSettings = new FilteringSettings(RenderQueueRange.all, xRayLayerMask);

        DrawingSettings drawingSettings = CreateOverrideDrawingSettings(ref renderingData, SortingCriteria.CommonOpaque);
        drawingSettings.overrideMaterial = settings.blockMaterial;
        drawingSettings.overrideMaterialPassIndex = 1; // 使用Block材质的第二个Pass
        context.DrawRenderers(renderingData.cullResults, ref drawingSettings, ref filteringSettings);
    }

    private void DrawBlocks(ScriptableRenderContext context, ref RenderingData renderingData)
    {
        FilteringSettings filteringSettings = new FilteringSettings(RenderQueueRange.opaque, settings.blockLayerMask);

        DrawingSettings drawingSettings = CreateOverrideDrawingSettings(ref renderingData, SortingCriteria.CommonOpaque);
        drawingSettings.overrideMaterial = settings.blockMaterial;
        drawingSettings.overrideMaterialPassIndex = 0; // 使用Block材质的第一个Pass
        context.DrawRenderers(renderingData.cullResults, ref drawingSettings, ref filteringSettings);
    }

    private void DrawObjects(ScriptableRenderContext context, ref RenderingData renderingData)
    {
        int xRayLayerMask = GetXRayLayerMask();
        FilteringSettings filteringSettings = new FilteringSettings(RenderQueueRange.all, xRayLayerMask);

        DrawingSettings drawingSettings = CreateOverrideDrawingSettings(ref renderingData, SortingCriteria.CommonTransparent);
        drawingSettings.overrideMaterial = settings.xRayMaterial;
        drawingSettings.overrideMaterialPassIndex = 0; // 使用XRay材质的第一个Pass
        context.DrawRenderers(renderingData.cullResults, ref drawingSettings, ref filteringSettings);
    }

    private DrawingSettings CreateOverrideDrawingSettings(ref RenderingData renderingData, SortingCriteria sortingCriteria)
    {
        DrawingSettings drawingSettings = CreateDrawingSettings(ShaderTagIds[0], ref renderingData, sortingCriteria);
        for (int i = 1; i < ShaderTagIds.Length; i++)
        {
            drawingSettings.SetShaderPassName(i, ShaderTagIds[i]);
        }

        return drawingSettings;
    }

    private int GetXRayLayerMask()
    {
        return settings.layerMask.value & ~settings.blockLayerMask.value;
    }

    private void WarnIfLayerMasksOverlap()
    {
        if (hasWarnedLayerMaskOverlap)
        {
            return;
        }

        if ((settings.layerMask.value & settings.blockLayerMask.value) != 0)
        {
            Debug.LogWarning("XRay layerMask and blockLayerMask overlap. Overlapping layers can cause stencil to stay at 0.");
            hasWarnedLayerMaskOverlap = true;
        }
    }
}