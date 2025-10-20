using GeometryNode.Runtime.Core;
using GeometryNode.Runtime.Core.Aspects;
using GeometryNode.Runtime.Data;
using GeometryNode.Runtime.Extensions;
using GeometryNode.Runtime.Math;
using GeometryNode.Runtime.Nodes;
using Unity.Mathematics;
using UnityEngine;

namespace DynamicMeshes
{
    public class BaseBoard : GeometryNodeGraph
    {
        public float height = 0.1f;
        public float offset = 0.01f;
        public Material baseMaterial;
        public Material outlineMaterial;
        protected override IGeometryIdentifier BuildGraph(IGeometryNodeGraphContext ctx)
        {
            if (baseMaterial == null || outlineMaterial == null) return null;
            var mf = GetComponent<MeshFilter>();
            if (mf == null) return null;
            var lowest = ctx.CreateVariable(1e9);
            var mesh = ctx.LoadMesh(mf.sharedMesh, null)
                .MergeByDistance(ctx.CreateVariable(0.01f))
                .RecalculateMeshNormal()
                .Foreach<MeshPoint>((_,p)=>p.Position += p.Normal * offset);
            mesh = mesh.InvokeGeometry((g) =>
                {
                    var vertCount = g.GetDomainAspectSize(DomainAspect.MeshPoint);//g.Mesh.VertexCount;
                    for (int i = 0; i < vertCount; i++)
                    {
                        lowest.Value = math.min(lowest.Value, g.GetMeshPoint(i).Position.y);
                    }
                })
                .MeshToCurve(ctx.CreateVariable(1.0f), (g, e) =>
                {
                    var p0 = g.GetMeshPoint(e.Edge.Vertex0);
                    var p1 = g.GetMeshPoint(e.Edge.Vertex1);
                    return math.abs(p0.Position.y - lowest.Value) < 0.01f && math.abs(p1.Position.y - lowest.Value) < 0.01f;
                })
                .MergeByDistance(ctx.CreateVariable(0.01f))
                .CurveToMesh(ctx.Line(ctx.CreateVariable(new LineArg(float3.zero, new float3(0, height, 0)))), ctx.CreateVariable(new CurveToMeshArg
                {
                    CornerEven = true,
                    FillCaps = false,
                    IsFlatTopology = true,
                    YUp = true
                }))
                .FlipMeshFace()
                .SetMaterial(baseMaterial);
            return mesh.JoinGeometry(mesh.MeshOutline(1, 0.01f, 6, outlineMaterial));
        }
    }
}