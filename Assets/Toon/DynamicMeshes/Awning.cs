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
    public class Awning : GeometryNodeGraph
    {
        public ControlPoints points;
        public Material baseMaterial;
        public Material outlineMaterial;
        public float outlineThreshold = 30;
        public float3 endPoint = new(0.2f, -0.2f, 0);
        public float supportHeight = 0.1f;
        public float supportRadius = 0.01f;
        public Material supportMaterial;
        public float supportInterval = 0.2f;
        public float2 supportFootSize = new float2(0.05f, 0.05f);

        protected override IGeometryIdentifier BuildGraph(IGeometryNodeGraphContext ctx)
        {
            if (points == null || baseMaterial == null || outlineMaterial == null || supportMaterial == null) return null;
            var profileCurve = ctx.Line(ctx.CreateVariable(new LineArg(float3.zero, endPoint)));
            var path = ctx.LoadControlPoints(points, transform)
                .PointsToCurve();
            var mesh = path.Duplicate().CurveToMesh(profileCurve, ctx.CreateVariable(new CurveToMeshArg
                {
                    CornerEven = true,
                    FillCaps = false,
                    IsFlatTopology = true,
                    YUp = true
                }))
                .FlipMeshFace()
                .SetMaterial(baseMaterial);

            var profileCurve2 = ctx.Line(ctx.CreateVariable(new LineArg(float3.zero, new float3(endPoint.x, supportHeight, endPoint.z))));
            var supportCurve = path.Duplicate()
                .Foreach<CurvePoint>((_, p) => p.Position += new float3(0, endPoint.y - supportHeight, 0))
                .TrimCurve((_, _) => new float2(0.1f, 0.9f))
                .ResampleCurve((_, s) => new CurveMathematics.ResampleCurveArg
                {
                    Delta = supportInterval,
                    KeepShape = false
                }).CurveToMesh(profileCurve2, ctx.CreateVariable(new CurveToMeshArg
                {
                    CornerEven = true,
                    FillCaps = false,
                    IsFlatTopology = false,
                    YUp = true
                }))
                .MeshToCurve(ctx.CreateVariable(0f), (g, e) => e.Index % 4 == 0);

            var support = supportCurve.Duplicate()
                .SSPipe(supportRadius, 8, supportMaterial);

            var quad = ctx.Plane(ctx.CreateVariable(new PlaneArg(supportFootSize.x, supportFootSize.y, facingAxis: 2)))
                .SetMaterial(baseMaterial);
            var quadOutline = quad.Duplicate().MeshOutline(outlineThreshold, 0.01f, 6, outlineMaterial);
            quad = quad.JoinGeometry(quadOutline).GroupMaterialIndices();

            var supportFoot = supportCurve.Duplicate().InstanceOnPoints<CurveSplineRO>((g, s) =>
            {
                var minY = float.PositiveInfinity;
                var minYIndex = -1;

                for (int i = s.StartIndex; i < s.StartIndex + s.PointCount; i++)
                {
                    var p2 = g.GetCurvePoint(i);
                    if (p2.Position.y < minY)
                    {
                        minY = p2.Position.y;
                        minYIndex = i;
                    }
                }

                var p = g.GetCurvePoint(minYIndex);
                return new InstancingArg
                {
                    Selection = (p.Index == 0 || p.Index % 2 != 0) && p.Index != 1,
                    Position = p.Position,
                    Scale = new float3(1, 1, 1),
                    Rotation = quaternion.LookRotation(new float3(p.Tangent.x, 0, p.Tangent.z), new float3(0, 1, 0)),
                    RenderID = quad
                };
            });

            var outline = mesh.MeshOutline(outlineThreshold, 0.01f, 6, outlineMaterial);
            return mesh.JoinGeometry(outline, support, supportFoot);
        }
    }
}