using GeometryNode.Runtime.Core;
using GeometryNode.Runtime.Core.Aspects;
using GeometryNode.Runtime.Data;
using GeometryNode.Runtime.Extensions;
using GeometryNode.Runtime.Math;
using GeometryNode.Runtime.Nodes;
using GeometryNode.Runtime.Utilities;
using Unity.Mathematics;
using UnityEngine;

namespace DynamicMeshes
{
    public class Stairway : GeometryNodeGraph
    {
        public ControlPoints controlPoints;
        public float stepHeight = 0.1f;
        public float stepWidth = 0.5f;
        public Material baseMaterial;
        public Material outlineMaterial;

        protected override IGeometryIdentifier BuildGraph(IGeometryNodeGraphContext ctx)
        {
            if (controlPoints == null || baseMaterial == null || outlineMaterial == null) return null;

            var curve = ctx.LoadControlPoints(controlPoints, transform)
                .PointsToCurve();
            return curve.StairPath(stepWidth, stepHeight, baseMaterial, outlineMaterial);
        }
        
        
    }
}