using GeometryNode.Runtime.Core;
using GeometryNode.Runtime.Core.Aspects;
using GeometryNode.Runtime.Data;
using GeometryNode.Runtime.Extensions;
using GeometryNode.Runtime.Nodes;
using UnityEngine;

namespace DynamicMeshes
{
    public class Floor : GeometryNodeGraph
    {
        public float width = 1;
        public float height = 1;
        public int widthSegment = 5;
        public int heightSegment = 5;
        public Material baseMaterial;
        public Material strokeMaterial;
        protected override IGeometryIdentifier BuildGraph(IGeometryNodeGraphContext ctx)
        {
            var plane = ctx.Plane(ctx.CreateVariable(new PlaneArg
            {
                Width = width,
                Height = height,
                WidthSegment = widthSegment,
                HeightSegment = heightSegment
            })).SetMaterial(baseMaterial);
            var plane2 = plane.Duplicate()
                .SplitMeshFaces()
                .AllocMeshProperties(MeshUsage.UV1)
                .Foreach<MeshFace>((_, f) =>
                    {
                        var r = new Unity.Mathematics.Random((uint)(f.Index / 2 + 0x131) * 0x1311).NextFloat();
                        var v0 = f.V0;
                        var v1 = f.V1;
                        var v2 = f.V2;
                    
                        v0.UV1 = r;
                        v1.UV1 = r;
                        v2.UV1 = r;
                    });
            var stroke = plane.Duplicate().MeshToCurve(ctx.CreateVariable(0f), (g, e) =>
            {
                var p0 = g.GetMeshPoint(e.Edge.Vertex0);
                var p1 = g.GetMeshPoint(e.Edge.Vertex1);
                return Mathf.Approximately(p0.Position.z - p1.Position.z, 0) || Mathf.Approximately(p0.Position.y - p1.Position.y, 0);
            }).CurveToStroke(strokeMaterial);
            return plane2.JoinGeometry(stroke);
        }
    }
}