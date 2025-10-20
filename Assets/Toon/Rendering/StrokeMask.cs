using System.Collections.Generic;
using System.IO;
using Unity.Collections;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class StrokeMask : ScriptableRendererFeature
{
    private readonly List<StrokeDrawCall> _strokes = new();
    private static StrokeMask _inst;
    StrokeMaskRenderPass m_ScriptablePass;
    private static readonly int Matrices = Shader.PropertyToID("_Matrices");

    class StrokeMaskRenderPass : ScriptableRenderPass
    {
        private readonly StrokeMask _owner;
        private RTHandle colorRT;
        private RTHandle depthRT; // 可选
        private readonly string _profilerTag = "StrokeMaskRenderPass";
        private readonly int _globalShaderID;
        private readonly Material _material;
        private GraphicsBuffer _matrices;
        private MaterialPropertyBlock _mpb;
        private const string _globalTextureName = "_StrokeMask";


        public StrokeMaskRenderPass(StrokeMask owner)
        {
            _owner = owner;
            _globalShaderID = Shader.PropertyToID(_globalTextureName);
            _material = new Material(Shader.Find("Unlit/StrokeMask"));
        }

        // This method is called before executing the render pass.
        // It can be used to configure render targets and their clear state. Also to create temporary render target textures.
        // When empty this render pass will render to the active camera render target.
        // You should never call CommandBuffer.SetRenderTarget. Instead call <c>ConfigureTarget</c> and <c>ConfigureClear</c>.
        // The render pipeline will ensure target setup and clearing happens in a performant manner.
        public override void OnCameraSetup(CommandBuffer cmd, ref RenderingData renderingData)
        {
            var desc = renderingData.cameraData.cameraTargetDescriptor;
            desc.colorFormat = RenderTextureFormat.RFloat;
            desc.depthBufferBits = 0;
            RenderingUtils.ReAllocateIfNeeded(
                ref colorRT, desc, FilterMode.Point, TextureWrapMode.Clamp, name: _globalTextureName
            );
        }


        // Here you can implement the rendering logic.
        // Use <c>ScriptableRenderContext</c> to issue drawing commands or execute command buffers
        // https://docs.unity3d.com/ScriptReference/Rendering.ScriptableRenderContext.html
        // You don't have to call ScriptableRenderContext.submit, the render pipeline will call it at specific points in the pipeline.
        public override void Execute(ScriptableRenderContext context, ref RenderingData renderingData)
        {
            if (_owner._strokes.Count <= 0) return;
            var cmd = CommandBufferPool.Get(_profilerTag);
            cmd.SetRenderTarget(colorRT, renderingData.cameraData.renderer.cameraDepthTargetHandle);
            cmd.ClearRenderTarget(RTClearFlags.Color, Color.clear);

            var planes = GeometryUtility.CalculateFrustumPlanes(renderingData.cameraData.camera);
            for (int i = 0; i < _owner._strokes.Count; i++)
            {
                var stroke = _owner._strokes[i];
                ref var mats = ref stroke.matrices;
                if (mats.Length == 1)
                {
                    var local2World = mats[0];
                    if (GeometryUtility.TestPlanesAABB(planes, stroke.mesh.bounds.TransformBounds(local2World)))
                    {
                        cmd.DrawMesh(stroke.mesh, local2World, _material);
                    }
                }
                else if (mats.Length > 1)
                {
                    var count = mats.Length;
                    _matrices = new GraphicsBuffer(GraphicsBuffer.Target.Structured, count, sizeof(float) * 16);
                    _matrices.SetData(mats);

                    _mpb ??= new MaterialPropertyBlock();
                    _mpb.SetBuffer(Matrices, _matrices);
                    cmd.DrawMeshInstancedProcedural(stroke.mesh, 0, _material, 0, count, _mpb);
                }
            }

            cmd.SetGlobalTexture(_globalShaderID, colorRT.nameID);
            context.ExecuteCommandBuffer(cmd);
            CommandBufferPool.Release(cmd);
        }
        public override void OnFinishCameraStackRendering(CommandBuffer cmd)
        {
            DisposeDrawCalls();
        }

        public void Dispose()
        {
            colorRT?.Release();
            depthRT?.Release();
            DisposeDrawCalls();
        }

        private void DisposeDrawCalls()
        {
            for (int i = 0; i < _owner._strokes.Count; i++)
            {
                var stroke = _owner._strokes[i];
                ref var mats = ref stroke.matrices;
                if (mats.IsCreated)
                {
                    mats.Dispose();
                }
            }

            _owner._strokes.Clear();
        }
    }

    struct StrokeDrawCall
    {
        public Mesh mesh;
        public NativeArray<float4x4> matrices;
    }

    public static void AddStroke(Mesh mesh, ref NativeArray<float4x4> local2World)
    {
        if (_inst != null)
        {
            _inst._strokes.Add(new StrokeDrawCall
            {
                mesh = mesh,
                matrices = new NativeArray<float4x4>(local2World, Allocator.Persistent)
            });
        }
    }

    /// <inheritdoc/>
    public override void Create()
    {
        m_ScriptablePass = new StrokeMaskRenderPass(this);

        // Configures where the render pass should be injected.
        m_ScriptablePass.renderPassEvent = RenderPassEvent.AfterRenderingOpaques;
        _inst = this;
    }

    // Here you can inject one or multiple render passes in the renderer.
    // This method is called when setting up the renderer once per-camera.
    public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
    {
        renderer.EnqueuePass(m_ScriptablePass);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        m_ScriptablePass?.Dispose();
    }
}