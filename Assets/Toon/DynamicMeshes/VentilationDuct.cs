using GeometryNode.Runtime.Core;
using GeometryNode.Runtime.Extensions;
using GeometryNode.Runtime.Nodes;
using GeometryNode.Runtime.Utilities;
using Unity.Mathematics;

namespace DynamicMeshes
{
    public class VentilationDuct : GeometryNodeGraph
    {
        public float2 size = new float2(0.1f, 0.1f);
        public ControlPoints controlPoints;
        protected override IGeometryIdentifier BuildGraph(IGeometryNodeGraphContext ctx)
        {
            var profileCurve = ctx.QuadCurve(ctx.CreateVariable(new QuadCurveArg(size.x,size.y)));
            return ctx.LoadControlPoints(controlPoints, transform)
                .PointsToCurve()
                .CurveToMesh(profileCurve, ctx.CreateVariable(new CurveToMeshArg
                {
                    CornerEven = true,
                    FillCaps = false,
                    IsFlatTopology = true,
                    YUp = false
                }));
        }
    }
}