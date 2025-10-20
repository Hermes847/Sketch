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
    public class Ceiling : GeometryNodeGraph
    {
        public ControlPoints points;
        public Material ceilingMaterial;
        public Material outlineMaterial;
        public Material legMaterial;
        public float ceilingArcHeight = 0.1f;
        public float width = 0.25f;
        public float ceilingCornerRadius = 0.125f;
        public float height = 0.3f;
        public float legRadius = 0.01f;
        public float outlineThreshold = 20f;
        public float3 offset;
        public bool support1;
        public bool support2;


        protected override IGeometryIdentifier BuildGraph(IGeometryNodeGraphContext ctx)
        {
            if (points == null || ceilingMaterial == null || outlineMaterial == null || legMaterial == null) return null;
            var profileCurve = ctx.Points(ctx.CreateVariable(new PointArg(3)))
                .Foreach<Point>((_, p) => { p.Position = new float3((p.Index - 1) * width, p.Index == 1 ? ceilingArcHeight : 0, 0); })
                .PointsToCurve()
                .FilletCurve((_, p) => new CurveMathematics.FilletCurveArg
                {
                    CornerPointCount = 5,
                    Radius = ceilingCornerRadius,
                    Selection = true
                });
            var curve = ctx.LoadControlPoints(points, transform)
                .Foreach<Point>((_, p) => p.Position += offset)
                .PointsToCurve();
            var mesh = curve.Duplicate()
                .Foreach<CurvePoint>((_, p) => p.Position += new float3(0, height, 0))
                .CurveToMesh(profileCurve, ctx.CreateVariable(new CurveToMeshArg
                {
                    CornerEven = true,
                    FillCaps = false,
                    IsFlatTopology = false,
                    YUp = false
                }))
                .SetMaterial(ceilingMaterial);
            var legs = ctx.Line(ctx.CreateVariable(new LineArg(new float3(0, 0, 0), new float3(0, height, 0))))
                .SSPipe(legRadius, 6, legMaterial)
                .GroupMaterialIndices();

            var legInstances1 = !support1
                ? null
                : curve.Duplicate()
                    .TrimCurve((_, s) => new float2(0.1f, 0.9f))
                    .Foreach<CurvePoint>((_, p) => p.Position += new float3(width - 0.02f, 0, 0))
                    .InstanceOnPoints<CurvePointRO>((_, p) => new InstancingArg
                    {
                        Position = p.Position,
                        Rotation = p.Rotation,
                        Scale = p.Scale,
                        RenderID = legs,
                        Selection = true
                    });

            var legInstances2 = !support2
                ? null
                : curve.Duplicate()
                    .TrimCurve((_, s) => new float2(0.1f, 0.9f))
                    .Foreach<CurvePoint>((_, p) => p.Position += new float3(-width + 0.02f, 0, 0))
                    .InstanceOnPoints<CurvePointRO>((_, p) => new InstancingArg
                    {
                        Position = p.Position,
                        Rotation = p.Rotation,
                        Scale = p.Scale,
                        RenderID = legs,
                        Selection = true
                    });
            
            var outline = mesh.MeshOutline(outlineThreshold, 0.01f, 6, outlineMaterial);

            return mesh.JoinGeometry(outline, legInstances1, legInstances2);
        }
    }
}