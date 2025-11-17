using GeometryNode.Runtime.Core;
using GeometryNode.Runtime.Core.Aspects;
using GeometryNode.Runtime.Data;
using GeometryNode.Runtime.Extensions;
using GeometryNode.Runtime.Math;
using GeometryNode.Runtime.Nodes;
using Unity.Mathematics;
using UnityEngine;
using Random = Unity.Mathematics.Random;

namespace DynamicMeshes
{
    public static class Utils
    {
        public static IGeometryIdentifier StairHandrail(this IGeometryIdentifier curve,
            float2 curbSize,
            float handrailHeight,
            float handrailRadius,
            float fenceInterval,
            float fenceRadius,
            Material baseMaterial,
            Material handrailMaterial,
            Material fenceMaterial,
            Material outlineMaterial,
            float outlineThickness = 0.01f,
            float trimStart = 0.1f,
            float trimEnd = 0.1f,
            bool bendStart = true,
            bool bendEnd = false,
            float bendRadius = 0.05f,
            bool hasCurb = true,
            float handrailCornerRadius = 0.1f)
        {
            var ctx = curve.GetContext();
            var handrailCurveBase = curve.Duplicate()
                .TrimCurve((c, s) =>
                {
                    var splineLen = c.GetSplineLength(in s);
                    return new float2(trimStart / splineLen, 1 - trimEnd / splineLen);
                });
            var handrailCurve = handrailCurveBase.Duplicate()
                .Foreach<CurvePoint>((_, p) => p.Position += new float3(0, handrailHeight, 0));
            if (bendStart || bendEnd)
            {
                var startArg = ctx.CreateVariable<LineArg>();
                var endArg = ctx.CreateVariable<LineArg>();
                var h = handrailHeight;


                handrailCurve.InvokeGeometry((g) =>
                {
                    var count = g.GetDomainAspectSize(DomainAspect.CurvePoint);
                    var p0 = g.GetCurvePoint(0).Position;
                    var p1 = g.GetCurvePoint(count - 1).Position;
                    startArg.Value = new LineArg(p0 + new float3(0, -h, 0), p0);
                    endArg.Value = new LineArg(p1 + new float3(0, -h, 0), p1);
                });
                if (bendStart)
                {
                    handrailCurve = ctx.Line(startArg).JoinGeometry(handrailCurve);
                }

                if (bendEnd)
                {
                    handrailCurve = handrailCurve.JoinGeometry(ctx.Line(endArg));
                }

                handrailCurve.MergeByDistance(ctx.CreateVariable(0.01f))
                    .FilletCurve((_, s) => new CurveMathematics.FilletCurveArg
                    {
                        CornerPointCount = 5,
                        Radius = bendRadius,
                        Selection = true
                    });
            }


            var quad = ctx.QuadCurve(ctx.CreateVariable(new QuadCurveArg(curbSize.x, curbSize.y)));
            var handrail = handrailCurve.FilletCurve((_, s) => new CurveMathematics.FilletCurveArg
                {
                    CornerPointCount = 5,
                    Radius = handrailCornerRadius,
                    Selection = true
                })
                .SSPipe(handrailRadius, 8, handrailMaterial);
            IGeometryIdentifier curb = null;
            if (hasCurb)
            {
                curb = curve.Duplicate().CurveToMesh(quad, ctx.CreateVariable(new CurveToMeshArg
                {
                    CornerEven = true,
                    FillCaps = true,
                    IsFlatTopology = true,
                    YUp = true
                })).SetMaterial(baseMaterial);
                curb = curb.JoinGeometry(curb.MeshOutline(1, outlineThickness, 6, outlineMaterial));
            }

            var cylinder = ctx.SSCylinder(fenceRadius, handrailHeight, fenceMaterial)
                .GroupMaterialIndices();
            var fence = handrailCurveBase.Duplicate()
                .ResampleCurve((_, p) => new CurveMathematics.ResampleCurveArg
                {
                    Delta = fenceInterval,
                    KeepShape = false
                })
                .InstanceOnPoints<CurvePointRO>((_, p) => new InstancingArg
                {
                    RenderID = cylinder,
                    Position = p.Position,
                    Rotation = quaternion.identity,
                    Scale = 1,
                    Selection = p.Index != 0
                });
            return handrail.JoinGeometry(curb, fence);
        }

        public static IGeometryIdentifier StairPath(this IGeometryIdentifier curve, float stepWidth, float stepHeight, Material baseMaterial, Material outlineMaterial)
        {
            var ctx = curve.GetContext();
            curve.SeparateCurve((g, p) =>
            {
                var nextIndex = math.min(p.Index + 1, g.GetDomainAspectSize(DomainAspect.CurvePoint) - 1);
                var next = g.GetCurvePoint(nextIndex);
                return math.abs(next.Position.y - p.Position.y) > stepHeight;
            }, out var flat, out var steep);
            var quad = ctx.QuadCurve(ctx.CreateVariable(new QuadCurveArg(stepWidth, stepHeight)));
            var way = flat.CurveToMesh(quad, ctx.CreateVariable(new CurveToMeshArg
                {
                    CornerEven = true,
                    FillCaps = true,
                    IsFlatTopology = true,
                    YUp = true
                }))
                .SetMaterial(baseMaterial);
            way = way.JoinGeometry(way.MeshOutline(1, 0.01f, 6, outlineMaterial));
            var stairStep = ctx.StairStep(ctx.CreateVariable(new StairStepArg(new float3(stepWidth, stepHeight, 1))))
                .SetMaterial(baseMaterial);
            stairStep = stairStep.JoinGeometry(stairStep.MeshOutline(1, 0.01f, 6, outlineMaterial)).GroupMaterialIndices();
            var stairInfo = ctx.CreateVariable<float2>();
            steep.ResampleCurve((g, s) =>
            {
                var start = g.GetCurvePoint(s.StartIndex);
                var end = g.GetCurvePoint(s.StartIndex + s.PointCount - 1);
                var h = end.Position.y - start.Position.y;
                var len = math.distance(start.Position, end.Position);
                var count = Mathf.FloorToInt(math.abs(h) / stepHeight);
                stairInfo.Value = new float2(math.distance(start.Position.xz, end.Position.xz) / count, h);
                return new CurveMathematics.ResampleCurveArg { Delta = len / count };
            });
            var stairs = steep.InstanceOnPoints<CurvePointRO>((g, p) =>
            {
                var info = stairInfo.Sample(p.SplineIndex);
                return new InstancingArg
                {
                    RenderID = stairStep,
                    Position = p.Position,
                    Rotation = quaternion.LookRotationSafe(math.sign(info[1]) * math.normalize(new float3(p.Tangent.x, 0, p.Tangent.z)), new float3(0, 1, 0)),
                    Scale = new float3(1, 1, info[0]),
                    Selection = true
                };
            });

            //var leftCurve = curve.Duplicate().OffsetCurveAlongNormal(ctx.CreateVariable(new OffsetCurveAlongNormalArg(-stepWidth / 2, true)));
            //var rightCurve = curve.Duplicate().OffsetCurveAlongNormal(ctx.CreateVariable(new OffsetCurveAlongNormalArg(stepWidth / 2, true)));
            return way.JoinGeometry(stairs);
        }

        public static IGeometryIdentifier Handrail_Grounded(this IGeometryIdentifier curve, Material wallMaterial,
            Material outlineMat,
            Material fenceMaterial,
            Material handrailMaterial,
            float3 p0,
            float3 p0Offset,
            float width = 0.1f,
            float fenceInterval = 0.1f,
            float handrailHeight = 0.5f,
            float handrailRadius = 0.05f,
            float handrailCornerSize = 0.1f,
            float fenceRadius = 0.01f)
        {
            var ctx = curve.GetContext();
            var wall = curve.Duplicate().CurveToMesh(ctx.QuadCurve(ctx.CreateVariable(new QuadCurveArg(width, width))), ctx.CreateVariable(new CurveToMeshArg
            {
                CornerEven = false,
                FillCaps = true,
                IsFlatTopology = false,
                YUp = true
            })).Foreach<MeshPoint>((_, p) =>
            {
                if ((p.Index < p.DomainSize - 10 && (p.Index % 4 == 0 || p.Index % 4 == 1))
                    || p.Index == p.DomainSize - 9 || p.Index == p.DomainSize - 8 || p.Index == p.DomainSize - 4 || p.Index == p.DomainSize - 3)
                {
                    var pos = p.Position;
                    pos.y = 0;
                    p.Position = pos;
                }
            });
            var outline = wall.Duplicate().MeshOutline(10, 0.01f, 6, outlineMat);
            var wall2 = wall.Duplicate()
                .SplitMeshFaces()
                .RecalculateMeshNormal()
                .SetMaterial(wallMaterial);

            var pipe = ctx.SSCylinder(fenceRadius, handrailHeight, fenceMaterial).GroupMaterialIndices();
            var handrailCurve = curve.Duplicate()
                .Foreach<CurvePoint>((_, p) =>
                {
                    if (p.Index == 0)
                    {
                        p.Position += p0Offset;
                    }
                });

            var fence = handrailCurve.Duplicate().ResampleCurve((_, _) => new CurveMathematics.ResampleCurveArg
            {
                Delta = fenceInterval,
                KeepShape = false
            }).InstanceOnPoints<CurvePointRO>((_, p) => new InstancingArg
            {
                Position = p.Position,
                Rotation = quaternion.identity,
                Scale = new float3(1, 1, 1),
                Selection = p.Index > 0,
                RenderID = pipe
            });

            var handrail = ctx.Line(ctx.CreateVariable(new LineArg((float3)p0 + p0Offset, (float3)p0 + p0Offset + new float3(0, handrailHeight, 0))))
                .JoinGeometry(handrailCurve.Duplicate()
                    .Foreach<CurvePoint>((_, p) => p.Position += new float3(0, handrailHeight, 0)))
                .MergeByDistance(ctx.CreateVariable(0.001f))
                .FilletCurve((_, p) => new CurveMathematics.FilletCurveArg
                {
                    CornerPointCount = 5,
                    Radius = handrailCornerSize,
                    Selection = true
                })
                .SSPipe(handrailRadius * 1.5f, 8, handrailMaterial);

            return wall2.JoinGeometry(outline, fence, handrail);
        }

        public static IGeometryIdentifier SSCylinder(this IGeometryNodeGraphContext ctx, float radius, float height, Material material)
        {
            return ctx.Line(ctx.CreateVariable(new LineArg(float3.zero, new float3(0, height, 0))))
                .SSPipe(radius, 8, material);
        }

        public static IGeometryIdentifier MeshToStrokes(this IGeometryIdentifier mesh, float angleThreshold, Material material)
        {
            var ctx = mesh.GetContext();
            var curve = mesh
                .MeshToCurve(ctx.CreateVariable(angleThreshold), (_, _) => true);
            var line = ctx.Line(ctx.CreateVariable(new LineArg(float3.zero, float3.zero)));
            var curveData = ctx.CreateVariable<float4>();
            curve.Foreach<CurvePoint>((_, p) =>
            {
                curveData.Value = new float4(p.Tangent.xyz, p.Length);
            });
            return curve.CurveToMesh(line, ctx.CreateVariable(new CurveToMeshArg
                {
                    CornerEven = true,
                    FillCaps = false,
                    IsFlatTopology = false,
                })).Foreach<MeshPoint>((_, p) =>
                {
                    var pd = curveData.Sample(p.Index / 2);
                    var w = math.max(math.abs(pd.w), 0.0001f);
                    p.Tangent = new float4(pd.xyz, (p.Index % 2 == 0 ? -1 : 1) * w);
                })
                .SetMaterial(material);
        }

        public static IGeometryIdentifier CurveToStroke(this IGeometryIdentifier curve, Material material)
        {
            var ctx = curve.GetContext();
            var line = ctx.Line(ctx.CreateVariable(new LineArg(float3.zero, float3.zero)));
            var curveData = ctx.CreateVariable<float4>();
            curve.Foreach<CurvePoint>((_, p) =>
            {
                curveData.Value = new float4(p.Tangent.xyz, p.Length);
            });
            return curve.CurveToMesh(line, ctx.CreateVariable(new CurveToMeshArg
                {
                    CornerEven = true,
                    FillCaps = false,
                    IsFlatTopology = false,
                })).Foreach<MeshPoint>((_, p) =>
                {
                    var pd = curveData.Sample(p.Index / 2);
                    var w = math.max(math.abs(pd.w), 0.0001f);
                    p.Tangent = new float4(pd.xyz, (p.Index % 2 == 0 ? -1 : 1) * w);
                    p.UV0 = pd;
                })
                .SetMaterial(material);
        }

        public static IGeometryIdentifier MeshOutline(this IGeometryIdentifier mesh, float angleThreshold, float thickness, int resolution, Material material)
        {
            var ctx = mesh.GetContext();
            return mesh.MeshToCurve(ctx.CreateVariable(angleThreshold),
                    (_, _) => true)
                .SSPipe(thickness, resolution, material);
        }

        public static IGeometryIdentifier SSPipe(this IGeometryIdentifier curve, float radius, int resolution, Material material)
        {
            var ctx = curve.GetContext();
            var curveData = ctx.CreateVariable<float4x2>();
            curve.Foreach<CurvePoint>((_, p) =>
            {
                var uv0 = math.float4(p.Position, 0);
                var uv3 = math.float4(p.Tangent, p.Length);
                curveData.Value = math.float4x2(uv0, uv3);
            });

            var mesh = curve.CurveToMesh(ctx.CircleCurve(ctx.CreateVariable(new CircleCurveArg(radius, resolution))),
                ctx.CreateVariable(new CurveToMeshArg
                {
                    CornerEven = false,
                    FillCaps = false,
                    IsFlatTopology = false,
                    YUp = false
                }));

            mesh.Foreach<MeshPoint>((_, p) =>
            {
                var data = curveData.Sample(p.Index / resolution);
                p.UV0 = data.c0;
                p.UV3 = data.c1;
            }).SetMaterial(material);
            return mesh;
        }
    }
}