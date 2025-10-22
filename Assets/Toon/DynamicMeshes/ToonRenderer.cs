using System;
using System.Collections;
using System.Collections.Generic;
using GeometryNode.Runtime.Core;
using Unity.Collections;
using Unity.Mathematics;
using UnityEngine;

namespace DynamicMeshes
{
    public class ToonRenderer : GeometryRenderer
    {
        public const int StrokeTag = 100;
        private List<(Mesh, NativeArray<float4x4>)> _strokes = new();

        private void ClearStrokes()
        {
            for (int i = 0; i < _strokes.Count; i++)
            {
                var item = _strokes[i];
                item.Item2.Dispose();
            }
            _strokes.Clear();   
        }
        protected override void BeforeRendering()
        {
            ClearStrokes();
        }

        private void OnDisable()
        {
            ClearStrokes();
        }

        protected override void Render(int renderId, Mesh mesh, Material[] materials, NativeArray<float4x4> matrices,
            int renderingTag)
        {
            if (renderingTag == StrokeTag)
            {
                _strokes.Add((mesh, new NativeArray<float4x4>(matrices, Allocator.Persistent)));
            }
            else
            {
                base.Render(renderId, mesh, materials, matrices, renderingTag);
            }
        }
 
        private void OnWillRenderObject()
        {
            for (int i = 0; i < _strokes.Count; i++)
            {
                var item = _strokes[i];
                StrokeMask.AddStroke(item.Item1,item.Item2);
            }
        }
    }
}