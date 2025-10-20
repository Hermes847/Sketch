using GeometryNode.Runtime.Core;
using GeometryNode.Runtime.Extensions;
using UnityEngine;

namespace DynamicMeshes
{
    public class MeshOutline : GeometryNodeGraph
    {
        public Material outlineMaterial;
        public float thickness = 0.01f;
        public float angleThreshold = 30;
        public int resolution = 6;
        public bool mergeByDistance = true;

        protected override IGeometryIdentifier BuildGraph(IGeometryNodeGraphContext ctx)
        {
            var mf = GetComponent<MeshFilter>();
            if (outlineMaterial == null || mf == null) return null;
            var m = ctx.LoadMesh(mf.sharedMesh, null);
            if (mergeByDistance)
            {
                m = m.MergeByDistance(ctx.CreateVariable(0.001f));
            }
            return m.MeshOutline(angleThreshold, thickness, resolution, outlineMaterial);
        }
    }
}