using GeometryNode.Runtime.Core;
using GeometryNode.Runtime.Core.Aspects;
using GeometryNode.Runtime.Extensions;
using GeometryNode.Runtime.Math;
using GeometryNode.Runtime.Nodes;
using GeometryNode.Runtime.Utilities;
using Unity.Mathematics;
using UnityEngine;

namespace DynamicMeshes
{
    public class HandrailGrounded : GeometryNodeGraph
    {
        public Material wallMaterial;
        public Material outlineMat;
        public Material fenceMaterial;
        public Material handrailMaterial;
        public ControlPoints points;
        public float width = 0.1f;
        public float fenceRadius = 0.01f;
        public float fenceInterval = 0.1f;
        public float handrailHeight = 0.5f;
        public float handrailRadius = 0.05f;
        public float handrailCornerSize = 0.1f;


        protected override IGeometryIdentifier BuildGraph(IGeometryNodeGraphContext ctx)
        {
            if (wallMaterial == null || outlineMat == null || fenceMaterial == null || handrailMaterial == null) return null;
            if (points.GetPointCount() < 2)
                return null;


            points.GetPointAt(0, out var p0, out _, out _, out _);
            points.GetPointAt(1, out var p1, out _, out _, out _);
            p0 = transform.InverseTransformPoint(p0);
            p1 = transform.InverseTransformPoint(p1);
            var d0 = (float3)(p1 - p0);
            d0.y = 0;
            d0 = math.normalize(d0);
            var p0Offset = d0 * fenceInterval / 2;

            var curve = ctx.LoadControlPoints(points, transform)
                .PointsToCurve();

            return curve.Handrail_Grounded(wallMaterial, outlineMat, fenceMaterial, handrailMaterial, p0, p0Offset, width, fenceInterval, handrailHeight, handrailRadius, handrailCornerSize,fenceRadius);
        }
    }
}