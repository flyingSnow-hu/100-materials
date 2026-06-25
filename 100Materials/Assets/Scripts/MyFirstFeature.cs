using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Feature：负责配置和创建Pass
public class MyFirstFeature : ScriptableRendererFeature
{
    [System.Serializable]
    public class Settings
    {
        public RenderPassEvent renderPassEvent = RenderPassEvent.AfterRenderingOpaques;
    }

    public Settings settings = new Settings();
    private MyFirstPass pass;

    public override void Create()
    {
        // 1. 创建Pass实例，传入执行时机和名称
        pass = new MyFirstPass(settings.renderPassEvent, "My First Pass");
    }

    public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
    {
        // 2. 将Pass加入渲染队列
        renderer.EnqueuePass(pass);
    }
}

// Pass：负责执行具体的渲染逻辑
public class MyFirstPass : ScriptableRenderPass
{
    private string passName;

    public MyFirstPass(RenderPassEvent evt, string name)
    {
        renderPassEvent = evt;
        passName = name;
    }

    public override void Execute(ScriptableRenderContext context, ref RenderingData renderingData)
    {
        // 3. 这里写你的渲染逻辑
        Debug.Log($"Pass [{passName}] executed at {renderPassEvent}");

        // 暂时不画任何东西，只证明我们进来了
    }
}