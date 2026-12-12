using System.Collections.Generic;
using UnityEngine;

[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class RockMesh : MonoBehaviour
{
    public int slices = 24;           // 가로 칸(경도)
    public int stacks = 14;           // 세로 칸(위도)
    public float radius = 1f;
    public float bumpiness = 0.3f;    // 울퉁불퉁한 정도
    public float frequency = 1.6f;    // 울퉁불퉁한 무늬의 잘고 굵음
    public float seed = 0f;           // 돌마다 모양을 다르게 하는 값
    public float bottomSquash = 0.35f;

    List<Vector3> verts = new List<Vector3>();
    List<int> tris = new List<int>();

    void OnEnable()
    {
        verts.Clear();
        tris.Clear();

        Vector3[,] p = new Vector3[slices + 1, stacks + 1];

        // 반복문으로 정점 만들기: 위도(j) × 경도(i)
        for (int j = 0; j <= stacks; j++)
        {
            float theta = Mathf.PI * j / stacks;
            for (int i = 0; i <= slices; i++)
            {
                float phi = 2f * Mathf.PI * (i % slices) / slices;
                Vector3 d = new Vector3(
                    Mathf.Sin(theta) * Mathf.Cos(phi),
                    Mathf.Cos(theta),
                    Mathf.Sin(theta) * Mathf.Sin(phi));

                float n1 = Mathf.PerlinNoise(d.x * frequency + 10f + seed, d.y * frequency + 10f + seed);
                float n2 = Mathf.PerlinNoise(d.z * frequency + 30f + seed, d.y * frequency + 30f + seed);
                float n = (n1 + n2) * 0.5f - 0.5f;                 // -0.5 ~ 0.5
                float r = radius * (1f + bumpiness * n * 2f);

                Vector3 v = d * r;
                if (v.y < 0f) v.y *= bottomSquash;                 // 바닥은 납작하게
                p[i, j] = v;
            }
        }

        for (int j = 0; j < stacks; j++)
            for (int i = 0; i < slices; i++)
                AddQuad(p[i, j], p[i + 1, j], p[i + 1, j + 1], p[i, j + 1]);

        Mesh mesh = new Mesh();
        mesh.name = "Rock";
        mesh.hideFlags = HideFlags.DontSave;
        mesh.SetVertices(verts);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        GetComponent<MeshFilter>().sharedMesh = mesh;

        MeshCollider mc = GetComponent<MeshCollider>();
        if (mc != null) mc.sharedMesh = mesh;                       // 위에 서 있을 수 있게
    }

    // 안팎 양면으로 그리기
    void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
    {
        AddTri(a, d, c); AddTri(a, c, b);
        AddTri(a, c, d); AddTri(a, b, c);
    }

    void AddTri(Vector3 a, Vector3 b, Vector3 c)
    {
        // 넓이가 거의 0인 삼각형(극점)은 건너뜀
        if (Vector3.Cross(b - a, c - a).sqrMagnitude < 1e-10f) return;
        int n = verts.Count;
        verts.Add(a); verts.Add(b); verts.Add(c);
        tris.Add(n); tris.Add(n + 1); tris.Add(n + 2);
    }
}