using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[ExecuteAlways]
public class NewBehaviourScript : MonoBehaviour
{
    private Mesh _mesh;

    public Material material;

    // Start is called before the first frame update
    void Awake()
    {
        Mesh mesh = new Mesh();
        mesh.name = "CubeWireframe";

        // 立方体的8个顶点（以原点为中心，边长1）
        Vector3[] vertices = new Vector3[]
        {
            new Vector3(-0.5f, -0.5f, -0.5f), // 0
            new Vector3(0.5f, -0.5f, -0.5f), // 1
            new Vector3(0.5f, 0.5f, -0.5f), // 2
            new Vector3(-0.5f, 0.5f, -0.5f), // 3
            new Vector3(-0.5f, -0.5f, 0.5f), // 4
            new Vector3(0.5f, -0.5f, 0.5f), // 5
            new Vector3(0.5f, 0.5f, 0.5f), // 6
            new Vector3(-0.5f, 0.5f, 0.5f), // 7
        };

        // 立方体的12条边 (每两个数字是一条边)
        int[] indices = new int[]
        {
            0, 1, 1, 2, 2, 3, 3, 0, // 底面
            4, 5, 5, 6, 6, 7, 7, 4, // 顶面
            0, 4, 1, 5, 2, 6, 3, 7 // 竖向
        };

        mesh.SetVertices(vertices);
        mesh.SetIndices(indices, MeshTopology.Lines, 0);

        _mesh = mesh;
    }

    // Update is called once per frame
    void Update()
    {
        Graphics.DrawMesh(_mesh, transform.localToWorldMatrix, material, 0);
    }
}