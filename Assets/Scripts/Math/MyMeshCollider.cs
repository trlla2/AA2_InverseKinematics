using System.Collections.Generic;
using UnityEngine;

// Triangles of a mesh in world space, to cast rays against its real shape.
public class MyMeshCollider
{
    private List<MyVector3> vertices = new List<MyVector3>();
    private int[] triangles;
    private MyAABB bounds;

    public MyMeshCollider(Transform owner)
    {
        Mesh mesh = owner.GetComponent<MeshFilter>().sharedMesh;
        var localVertices = mesh.vertices;
        MyVector3 min = new MyVector3(1e6f, 1e6f, 1e6f);
        MyVector3 max = new MyVector3(-1e6f, -1e6f, -1e6f);

        for (int index = 0; index < localVertices.Length; index++)
        {
            MyVector3 vertex = UnityBridge.ToMyVector3(owner.TransformPoint(localVertices[index]));
            vertices.Add(vertex);
            min = new MyVector3(MyMath.Min(min.x, vertex.x), MyMath.Min(min.y, vertex.y), MyMath.Min(min.z, vertex.z));
            max = new MyVector3(MyMath.Max(max.x, vertex.x), MyMath.Max(max.y, vertex.y), MyMath.Max(max.z, vertex.z));
        }

        triangles = mesh.triangles;
        bounds = new MyAABB(min, max);
    }

    public MyAABB GetBounds()
    {
        return bounds;
    }

    // Distance along the ray to the closest triangle. The box around the mesh discards most rays.
    public bool IntersectsRay(MyVector3 origin, MyVector3 direction, out float distance)
    {
        float boxDistance;
        bool hit = false;
        distance = 1e6f;

        if (!bounds.IntersectsRay(origin, direction, out boxDistance))
        {
            return false;
        }

        for (int index = 0; index < triangles.Length; index += 3)
        {
            float triangleDistance;
            MyVector3 a = vertices[triangles[index]];
            MyVector3 b = vertices[triangles[index + 1]];
            MyVector3 c = vertices[triangles[index + 2]];

            if (IntersectsTriangle(origin, direction, a, b, c, out triangleDistance) && triangleDistance < distance)
            {
                distance = triangleDistance;
                hit = true;
            }
        }

        return hit;
    }

    // Moller-Trumbore: solves origin + direction * t = a + (b - a) * u + (c - a) * v.
    static bool IntersectsTriangle(MyVector3 origin, MyVector3 direction, MyVector3 a, MyVector3 b, MyVector3 c, out float distance)
    {
        distance = 0.0f;
        MyVector3 edge1 = b - a;
        MyVector3 edge2 = c - a;
        MyVector3 p = MyVector3.Cross(direction, edge2);
        float determinant = MyVector3.Dot(edge1, p);

        if (MyMath.Abs(determinant) < 1e-8f)
        {
            return false; // parallel to the triangle
        }

        float inverse = 1.0f / determinant;
        MyVector3 s = origin - a;
        float u = MyVector3.Dot(s, p) * inverse;
        if (u < 0.0f || u > 1.0f)
        {
            return false;
        }

        MyVector3 q = MyVector3.Cross(s, edge1);
        float v = MyVector3.Dot(direction, q) * inverse;
        if (v < 0.0f || u + v > 1.0f)
        {
            return false;
        }

        distance = MyVector3.Dot(edge2, q) * inverse;
        return distance >= 0.0f;
    }
}
