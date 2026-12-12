using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 중간 때의 RockMesh(바위)를 매끄러운 표면으로 바꾼 버전.
/// 바뀐 점: RockMesh는 삼각형마다 정점을 따로 만들어(정점 분리) 면마다 노멀이 달라 각져 보였다.
/// 여기서는 위도·경도 격자의 정점을 이웃 삼각형들이 함께 쓰게 하고(정점 공유),
/// 경도가 한 바퀴 돌아오는 이음매(i = slices → 0)와 위·아래 극점도 정점 하나로 합친다.
/// 그래서 RecalculateNormals가 주변 면의 노멀을 평균 내어 표면이 부드럽게 이어진다.
/// 모양을 정하는 계산(펄린 노이즈로 반지름을 울퉁불퉁하게, 바닥은 납작하게)은 RockMesh와 같다.
/// </summary>
[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class RockMeshSmooth : MonoBehaviour
{
    public int slices = 48;           // 가로 칸(경도)
    public int stacks = 28;           // 세로 칸(위도)
    public float radius = 1f;
    public float bumpiness = 0.3f;    // 울퉁불퉁한 정도
    public float frequency = 1.6f;    // 울퉁불퉁한 무늬의 잘고 굵음
    public float seed = 0f;           // 돌마다 모양을 다르게 하는 값
    public float bottomSquash = 0.35f;

    void OnEnable() { Build(); }
    void OnValidate() { Build(); }

    Vector3 Point(float theta, float phi)
    {
        Vector3 d = new Vector3(Mathf.Sin(theta) * Mathf.Cos(phi), Mathf.Cos(theta), Mathf.Sin(theta) * Mathf.Sin(phi));
        float n1 = Mathf.PerlinNoise(d.x * frequency + 10f + seed, d.y * frequency + 10f + seed);
        float n2 = Mathf.PerlinNoise(d.z * frequency + 30f + seed, d.y * frequency + 30f + seed);
        float n = (n1 + n2) * 0.5f - 0.5f;
        Vector3 v = d * (radius * (1f + bumpiness * n * 2f));
        if (v.y < 0f) v.y *= bottomSquash;
        return v;
    }

    void Build()
    {
        int sl = Mathf.Max(3, slices), st = Mathf.Max(2, stacks);
        var verts = new List<Vector3>();
        var uvs = new List<Vector2>();

        // 정점 공유: 위 극점 1개 + 가운데 줄들(경도 sl개씩) + 아래 극점 1개
        verts.Add(Point(0f, 0f)); uvs.Add(new Vector2(0.5f, 1f));
        for (int j = 1; j < st; j++)
            for (int i = 0; i < sl; i++)
            {
                verts.Add(Point(Mathf.PI * j / st, 2f * Mathf.PI * i / sl));
                uvs.Add(new Vector2((float)i / sl, 1f - (float)j / st));
            }
        verts.Add(Point(Mathf.PI, 0f)); uvs.Add(new Vector2(0.5f, 0f));
        int bottom = verts.Count - 1;

        // 격자 (i, j)의 정점 번호. 경도 이음매는 i % sl로 첫 정점과 합침
        int Index(int i, int j)
        {
            if (j == 0) return 0;
            if (j == st) return bottom;
            return 1 + (j - 1) * sl + (i % sl);
        }

        var tris = new List<int>();
        for (int j = 0; j < st; j++)
            for (int i = 0; i < sl; i++)
            {
                int a = Index(i, j), b = Index(i + 1, j), c = Index(i + 1, j + 1), d = Index(i, j + 1);
                if (j != 0)      { tris.Add(a); tris.Add(b); tris.Add(c); }   // 위 극점 줄은 삼각형 하나만
                if (j != st - 1) { tris.Add(a); tris.Add(c); tris.Add(d); }   // 아래 극점 줄도 하나만
            }

        var mesh = new Mesh { name = "RockSmooth" };
        mesh.hideFlags = HideFlags.DontSave;
        mesh.SetVertices(verts);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();       // 공유 정점이라 이웃 면의 노멀이 평균 나서 매끄러움
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
        GetComponent<MeshFilter>().sharedMesh = mesh;

        MeshCollider mc = GetComponent<MeshCollider>();
        if (mc != null) mc.sharedMesh = mesh;
    }
}
