using GeometryNode.Runtime.Core;
using GeometryNode.Runtime.Core.Aspects;
using GeometryNode.Runtime.Extensions;
using GeometryNode.Runtime.Nodes;
using GeometryNode.Runtime.Utilities;
using Unity.Mathematics;
using UnityEngine;

namespace DynamicMeshes
{
    public class Pole : GeometryNodeGraph
    {
        public ControlPoints points;
        public ControlPoints connectors1;
        public float radius = 0.05f;
        public Material poleMaterial;
        public Material supportMaterial;
        public float3 support1Size = new float3(0.03f, 0.03f, 0.1f);
        public float support1Height = 1;
        public Material outlineMaterial;
        protected override IGeometryIdentifier BuildGraph(IGeometryNodeGraphContext ctx)
        {
            if (points == null || poleMaterial == null || outlineMaterial == null) return null;

            var pole =  ctx.LoadControlPoints(points, transform)
                .PointsToCurve()
                .SSPipe(radius, 8, poleMaterial);
            if (connectors1 != null && supportMaterial != null)
            {
                var connectorPoints = ctx.LoadControlPoints(connectors1, transform);
                var support1=  connectorPoints.PointsToCurve()
                    .SSPipe(radius, 8, supportMaterial);
                pole = pole.JoinGeometry(support1);
            }
            return pole;
        }
    }
}