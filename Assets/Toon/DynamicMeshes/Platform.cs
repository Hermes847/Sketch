using GeometryNode.Runtime.Core;
using GeometryNode.Runtime.Core.Aspects;
using GeometryNode.Runtime.Extensions;
using GeometryNode.Runtime.Nodes;
using GeometryNode.Runtime.Utilities;
using Unity.Mathematics;
using UnityEngine;

namespace DynamicMeshes
{
    public class Platform : GeometryNodeGraph
    {
        public ControlPoints points;
        public float platformThickness;
        public float offset = 0.1f;
        public Material outlineMaterial;
        public Material baseMaterial;

        protected override IGeometryIdentifier BuildGraph(IGeometryNodeGraphContext ctx)
        {
            if (points == null || points.GetPointCount() != 4 || baseMaterial == null || outlineMaterial == null) return null;
            var positions = ctx.CreateVariable<float3>();
            var curve = ctx.LoadControlPoints(points, transform)
                .PointsToCurve()
                .OffsetCurveAlongNormal(ctx.CreateVariable(new OffsetCurveAlongNormalArg(offset, true)))
                .Foreach<CurvePoint>((_, p) => positions.Value = p.Position);
            var platform = ctx.Plane(ctx.CreateVariable(new PlaneArg(1, 1)))
                .Foreach<MeshPoint>((_, p) =>
                {
                    switch (p.Index)
                    {
                        case 0:
                            p.Position = positions.Sample(0);
                            break;
                        case 1:
                            p.Position = positions.Sample(1);
                            break;
                        case 2:
                            p.Position = positions.Sample(3);
                            break;
                        case 3:
                            p.Position = positions.Sample(2);
                            break;
                    }
                });
            platform = platform.JoinGeometry(platform.Duplicate().ExtrudeMesh((_, f) => new ExtrudeMeshArg
            {
                Offset = new float3(0, -platformThickness, 0),
                Selection = true
            })).SetMaterial(baseMaterial);
            return platform.JoinGeometry(platform.MeshOutline(1, 0.01f, 6, outlineMaterial));
        }
    }
}