using GeometryNode.Runtime.Core;
using GeometryNode.Runtime.Core.Aspects;
using GeometryNode.Runtime.Extensions;
using GeometryNode.Runtime.Utilities;
using Unity.Mathematics;
using UnityEngine;

namespace DynamicMeshes
{
    public class StairHandrail : GeometryNodeGraph
    {
        public ControlPoints points;
        public bool hasCurb = true;
        public float2 curbSize = new float2(0.2f, 0.2f);
        public float handrailHeight = 0.5f;
        public float handrailRadius = 0.1f;
        public float fenceRadius = 0.05f;
        public float fenceInterval = 0.15f;
        public float3 offset;
        public Material baseMaterial, outlineMaterial, handrailMaterial, fenceMaterial;
        public bool bendStart = true;
        public bool bendEnd = false;
        public float bendRadius = 0.05f;
        public float2 trim = new float2(0.1f, 0.1f);
        public float handrailCornerRadius = 0.1f;

        protected override IGeometryIdentifier BuildGraph(IGeometryNodeGraphContext ctx)
        {
            if (baseMaterial == null || outlineMaterial == null || handrailMaterial == null || fenceMaterial == null) return null;
            var curve = ctx.LoadControlPoints(points, transform)
                .Foreach<Point>((_, p) => p.Position += offset)
                .PointsToCurve();
            return curve.StairHandrail(curbSize, handrailHeight, handrailRadius, fenceInterval, fenceRadius, baseMaterial, handrailMaterial, fenceMaterial, outlineMaterial
                ,0.01f,trim.x,trim.y,bendStart,bendEnd,bendRadius,hasCurb,handrailCornerRadius);
        }
    }
}