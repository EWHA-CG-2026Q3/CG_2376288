using System.Collections.Generic;
using UnityEngine;

[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class FinalLotusPetalMesh : MonoBehaviour
{
    public int segments = 8;
    public float length = 0.45f;     // 꽃잎 길이 (+X 방향)
    public float halfWidth = 0.14f;  // 가장 넓은 곳의 반쪽 폭
    public float cup = 0.04f;        // 가장자리가 올라간 정도
    public float curl = 0.08f;       // 끝이 말려 올라가는 정도

    List<Vector3> verts = new List<Vector3>();
    List<int> tris = new List<int>();

    void OnEnable()
    {
        verts.Clear();
        tris.Clear();

        Vector3[] L = new Vector3[segments + 1];
        Vector3[] C = new Vector3[segments + 1];
        Vector3[] R = new Vector3[segments + 1];

        // 반복문으로 정점 만들기: 길이 방향 칸마다 왼쪽/가운데/오른쪽 정점
        for (int k = 0; k <= segments; k++)
        {
            float t = (float)k / segments;
            float x = length * t;
            float wn = Mathf.Sin(Mathf.PI * Mathf.Pow(t, 0.7f)); // 0 → 1 → 0, 가장 넓은 곳은 앞쪽
            float w = halfWidth * wn;
            float y0 = curl * t * t;

            L[k] = new Vector3(x, y0 + cup * wn, -w);
            C[k] = new Vector3(x, y0, 0f);
            R[k] = new Vector3(x, y0 + cup * wn, w);
        }

        for (int k = 0; k < segments; k++)
        {
            AddQuad(L[k], L[k + 1], C[k + 1], C[k]);
            AddQuad(C[k], C[k + 1], R[k + 1], R[k]);
        }

        Mesh mesh = new Mesh();
        mesh.name = "LotusPetal";
        mesh.hideFlags = HideFlags.DontSave;
        mesh.SetVertices(verts);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        GetComponent<MeshFilter>().sharedMesh = mesh;
    }

    // a,b = 아래 줄 / d,c = 위 줄, 앞뒤 양면
    void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
    {
        AddTri(a, d, c); AddTri(a, c, b);   // 앞면
        AddTri(a, c, d); AddTri(a, b, c);   // 뒷면
    }

    void AddTri(Vector3 a, Vector3 b, Vector3 c)
    {
        int n = verts.Count;
        verts.Add(a); verts.Add(b); verts.Add(c);
        tris.Add(n); tris.Add(n + 1); tris.Add(n + 2);
    }
}