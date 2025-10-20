using System.Collections.Generic;
using GeometryNode.Runtime.Core;
using Unity.Collections;
using Unity.Mathematics;
using UnityEngine;

namespace DynamicMeshes
{
    [CreateAssetMenu]
    public class ToonRenderer : DefaultGeometryRenderer
    {
        public const int StrokeTag = 100;
        private readonly List<(Mesh, NativeArray<float4x4>)> _strokeDrawCalls = new();

        public override void OnWillRenderObject()
        {
            foreach (var (mesh, mat) in _strokeDrawCalls)
            {
                StrokeMask.AddStroke(mesh, mat);
            }
        }

        public override void OnPostRender()
        {
            for (int i = 0; i < _strokeDrawCalls.Count; i++)
            {
                _strokeDrawCalls[i].Item2.Dispose();
            }
            _strokeDrawCalls.Clear();
        }

        public override void Render(Mesh mesh, Material[] materials, ref NativeArray<float4x4> matrices,
            RenderingSettings settings)
        {
            if (settings.RenderingTag == StrokeTag)
            {
                _strokeDrawCalls.Add((mesh, new NativeArray<float4x4>(matrices, Allocator.Persistent)));
            }
            else
            {
                base.Render(mesh, materials, ref matrices, settings);
            }
        }
    }
}