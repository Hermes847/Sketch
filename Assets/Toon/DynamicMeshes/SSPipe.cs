using System.Collections;
using System.Collections.Generic;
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
    public class SSPipe : GeometryNodeGraph
    {
        public ControlPoints controlPoints;
        public Material material;
        public float radius = 0.05f;
        public int resolution = 8;
        public Mesh retainerMesh;
        public Material[] retainerMaterials;
        public float retainerScale = 1.0f;
        public float cornerRadius = 0.1f;
        public int cornerPointCount = 8;
        public float distToWall = 0.1f;
        public Mesh pipeEndMesh;
        public Material[] pipeEndMaterials;
        public float pipeEndScale = 1f;

        protected override IGeometryIdentifier BuildGraph(IGeometryNodeGraphContext ctx)
        {
            if (controlPoints == null || material == null)
            {
                return null;
            }

            var curve = ctx.LoadPoints(controlPoints.GetPointCount() + 1, (i) =>
                {
                    if (i == controlPoints.GetPointCount())
                    {
                        controlPoints.GetPointAt(i - 1, out var p, out var r, out var s, out var n);
                        return (p - n * distToWall, r, s, n);
                    }
                    else
                    {
                        controlPoints.GetPointAt(i, out var p, out var r, out var s, out var n);
                        return (p, r, s, n);
                    }
                }, transform)
                .PointsToCurve()
                .FilletCurve((_, p) => new CurveMathematics.FilletCurveArg
                {
                    CornerPointCount = cornerPointCount,
                    Radius = cornerRadius,
                    Selection = true
                });
            var ret = curve.Duplicate().SSPipe(radius, resolution, material);

            if (retainerMesh != null)
            {
                //var retainer = ctx.LoadMesh(retainerMesh, retainerMaterials, LoadMeshOptions.Position | LoadMeshOptions.Normal | LoadMeshOptions.Index | LoadMeshOptions.Material | LoadMeshOptions.UV0);
                var retainer = ctx.RegisterMeshRenderer(retainerMesh, retainerMaterials);
                var retainers = curve.Duplicate()
                    .InstanceOnPoints<CurvePointRO>((_, p) => new InstancingArg
                    {
                        Selection = p.Index < p.DomainSize - 3 &&
                                    (GeneralMathematics.IsInArithmeticSequence(p.Index, 1, cornerPointCount) || GeneralMathematics.IsInArithmeticSequence(p.Index, cornerPointCount, cornerPointCount)),
                        Position = p.Position,
                        Rotation = p.Rotation,
                        Scale = p.Scale * retainerScale,
                        RenderID = retainer
                    });
                ret = ret.JoinGeometry(retainers);
            }

            if (pipeEndMesh != null && pipeEndMaterials != null)
            {
                var pipeEnd = ctx.RegisterMeshRenderer(pipeEndMesh, pipeEndMaterials);
                ret = ret.JoinGeometry(curve.Duplicate().InstanceOnPoints<CurvePointRO>((_, p) => new InstancingArg
                {
                    Position = p.Position,
                    Rotation = p.Rotation,
                    Scale = p.Scale * pipeEndScale,
                    Selection = p.Index == p.DomainSize - 1,
                    RenderID = pipeEnd
                }));
            }

            return ret;
        }
    }
}