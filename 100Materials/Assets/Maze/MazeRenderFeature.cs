using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using System;

public class MazeRenderFeature : ScriptableRendererFeature
{
    [Serializable]
    public class Settings
    {
        public Mesh mesh;
        public Material material;
        [Tooltip("匹配模型的 Import Scale Factor，FBX 默认 0.01")]
        public float scaleFactor = 0.01f;
    }
    private MazeRenderPass pass;
    [SerializeField] private Settings settings;

    public override void Create()
    {
        pass = new MazeRenderPass(RenderPassEvent.BeforeRenderingTransparents, "Maze Render Pass", settings);
    }

    public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
    {
        if (settings.mesh == null || settings.material == null)
            return;
        renderer.EnqueuePass(pass);
    }
}

public class MazeRenderPass : ScriptableRenderPass
{
    private string passName;
    private Material material;
    private Mesh mesh;
    private float scaleFactor;

    public MazeRenderPass(RenderPassEvent evt, string name, MazeRenderFeature.Settings settings)
    {
        renderPassEvent = evt;
        passName = name;
        material = settings.material;
        mesh = settings.mesh;
        scaleFactor = settings.scaleFactor;
    }

    public override void OnCameraSetup(CommandBuffer cmd, ref RenderingData renderingData)
    {
        ConfigureTarget(
            renderingData.cameraData.renderer.cameraColorTargetHandle,
            renderingData.cameraData.renderer.cameraDepthTargetHandle
        );
    }

    public override void Execute(ScriptableRenderContext context, ref RenderingData renderingData)
    {
        Maze maze = Maze.Instance;
        if (maze == null)
        {
            return;
        }

        var solutionPath = maze.GetPathPosition();
        if (solutionPath == null || solutionPath.Length == 0)
        {
            return;
        }

        var pathMatrices = (Matrix4x4[])solutionPath.Clone();
        for (int i = 0; i < pathMatrices.Length; i++)
        {
            Vector3 pos = pathMatrices[i].GetPosition();
            // pos.y += 0.5f;
            pathMatrices[i] = Matrix4x4.TRS(pos, Quaternion.Euler(-90, 0, 0), Vector3.one * scaleFactor);
        }

        CommandBuffer cmd = CommandBufferPool.Get(passName);

        // for (int i = 0; i < pathMatrices.Length; i++)
        // {
        //     cmd.DrawMesh(mesh, pathMatrices[i], material, 0, 0);
        // }
        cmd.DrawMeshInstanced(mesh, 0, material, 0, pathMatrices, pathMatrices.Length);

        context.ExecuteCommandBuffer(cmd);
        CommandBufferPool.Release(cmd);
    }
}