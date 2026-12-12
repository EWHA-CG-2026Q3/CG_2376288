using System.Collections.Generic;
using UnityEngine;

[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class FinalLotusPadMesh : MonoBehaviour
{
    public int sides = 32;
    public float radius = 0.7f;
    public float rimLift = 0.04f;   // 가장자리가 살짝 올라간 정도

    List<Vector3> verts = new List<Vector3>();
    List<int> tris = new List<int>();

    void OnEnable()
    {
        verts.Clear();
        tris.Clear();

        Vector3 center = Vector3.zero;
        Vector3[] ring = new Vector3[sides];
        for (int i = 0; i < sides; i++)
        {
            float a = 2f * Mathf.PI * i / sides;
            ring[i] = new Vector3(radius * Mathf.Cos(a), rimLift, radius * Mathf.Sin(a));
        }

        for (int i = 0; i < sides; i++)
        {
            int j = (i + 1) % sides;
            AddTri(center, ring[j], ring[i]);  // 윗면
            AddTri(center, ring[i], ring[j]);  // 아랫면
        }

        Mesh mesh = new Mesh();
        mesh.name = "LotusPad";
        mesh.hideFlags = HideFlags.DontSave;
        mesh.SetVertices(verts);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        GetComponent<MeshFilter>().sharedMesh = mesh;
    }

    void AddTri(Vector3 a, Vector3 b, Vector3 c)
    {
        int n = verts.Count;
        verts.Add(a); verts.Add(b); verts.Add(c);
        tris.Add(n); tris.Add(n + 1); tris.Add(n + 2);
    }
}