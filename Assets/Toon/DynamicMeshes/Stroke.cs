using System;
using System.Linq;
using GeometryNode.Runtime.Core;
using GeometryNode.Runtime.Data;
using GeometryNode.Runtime.Extensions;
using UnityEngine;

namespace DynamicMeshes
{
    public class Stroke : GeometryNodeGraph
    {
        public Material outlineMaterial;
        public bool mergeByDistance = true;
        public float angleThreshold = 45;
        protected override IGeometryIdentifier BuildGraph(IGeometryNodeGraphContext ctx)
        {
            var mf = GetComponent<MeshFilter>();
            if (outlineMaterial == null || mf == null) return null;
            var m = ctx.LoadMesh(mf.sharedMesh, null);
            if (mergeByDistance)
            {
                m = m.MergeByDistance(ctx.CreateVariable(0.001f));
            }

            var outline = m.MeshToStrokes(angleThreshold, outlineMaterial, out var curve);
            return outline.JoinGeometry(curve);
        }
    }
}