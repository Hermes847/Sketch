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

        public override void Render(Mesh mesh, Material[] materials, ref NativeArray<float4x4> matrices, RenderingSettings settings)
        {
            if (settings.RenderingTag == StrokeTag)
            {
                StrokeMask.AddStroke(mesh, ref matrices);
            }
            else
            {
                base.Render(mesh, materials, ref matrices, settings);
            }
        }
    }
}