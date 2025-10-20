using GeometryNode.Runtime.Core;
using GeometryNode.Runtime.Core.Aspects;
using GeometryNode.Runtime.Extensions;
using UnityEngine;

namespace DynamicMeshes
{
    [RequireComponent(typeof(MeshFilter))]
    public class BackfaceOutline : GeometryNodeGraph
    {
        public Material material;
        public float thickness = 0.02f;
        protected override IGeometryIdentifier BuildGraph(IGeometryNodeGraphContext ctx)
        {
            var mf = GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null || material == null)
            {
                return null;
            }
            return ctx.LoadMesh(mf.sharedMesh, null)
                .CalculateAverageMeshNormal(out var normal)
                .Foreach<MeshPoint>((_,p)=> p.Position += thickness * normal.Value)
                .FlipMeshFace()
                .SetMaterial(material);
        }
    }
}