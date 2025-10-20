using GeometryNode.Runtime.Core;
using GeometryNode.Runtime.Core.Aspects;
using GeometryNode.Runtime.Extensions;
using GeometryNode.Runtime.Math;
using GeometryNode.Runtime.Utilities;
using Unity.Mathematics;
using UnityEngine;

namespace DynamicMeshes
{
    public class AxisymmetricObject : GeometryNodeGraph
    {
        public ControlPoints points;
        public float3 axis = new float3(0, 1, 0);
        public int resolution = 16;
        public Material material;
        protected override IGeometryIdentifier BuildGraph(IGeometryNodeGraphContext ctx)
        {
            if (material == null || points == null) return null;
            return ctx.LoadControlPoints(points, transform)
                .PointsToCurve()
                .SpinCurve((_, s) => new CurveMathematics.SpinCurveArg
                {
                    Axis = axis,
                    Resolution = resolution
                }).Foreach<MeshPoint>((_, p) =>
                {
                    var pos = math.project(p.Position, axis);
                    p.UV0 = new float4(pos, 0); 
                    p.UV3 = new float4(axis, math.length(pos));
                })
                .SetMaterial(material);
        }
    }
}