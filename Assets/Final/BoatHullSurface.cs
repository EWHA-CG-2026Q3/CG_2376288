using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 배 선체를 곡면으로 만든다. (기말 ⑥ 곡면 메시)
/// 두 곡선, 뱃전 곡선 G(u)와 용골 곡선 K(u)를 단면 곡선(2차 베지어)으로 이어 만든 면이다.
///   S(u, v) = (1 − v)²·K(u) + 2v(1 − v)·C(u) + v²·G(u)
///   u: 배 길이 방향(0 = 뒤, 1 = 앞), v: 용골(0)에서 뱃전(1)까지
///   C(u): 단면을 둥글게 부풀리는 조절점. 용골 높이 근처에서 뱃전 폭만큼 바깥에 둠 → 둥근 배 밑(빌지)
/// 뱃전 곡선의 폭은 3차 베지어로 정해, 가운데는 넓고 앞뒤로 갈수록 부드럽게 뾰족해진다.
/// 중간 때의 BoatHullMesh(판 4장을 이은 각진 선체)와 달리 면 전체가 매끄럽게 휜다.
/// </summary>
[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class BoatHullSurface : MonoBehaviour
{
    [Header("크기")]
    public float length = 3.0f;       // 배 길이 (X)
    public float halfWidth = 0.55f;   // 가운데 뱃전의 반쪽 폭 (Z)
    public float height = 0.35f;      // 가운데 뱃전 높이
    public float sheer = 0.3f;        // 앞뒤 끝에서 뱃전이 올라가는 높이
    public float rocker = 0.08f;      // 앞뒤 끝에서 용골이 올라가는 높이

    [Header("단면 모양")]
    [Tooltip("배 밑이 얼마나 둥글게 부푸는지 (0이면 V자, 1이면 둥글고 넓음)")]
    [Range(0f, 1.2f)] public float bilge = 0.9f;
    [Tooltip("앞뒤 끝이 얼마나 뾰족한지 (클수록 가운데가 통통함)")]
    [Range(1f, 2f)] public float fullness = 1.33f;

    [Header("나누는 칸 수 (곡면의 매끄러움)")]
    [Range(4, 64)] public int segU = 32;
    [Range(2, 24)] public int segV = 10;

    readonly List<Vector3> verts = new List<Vector3>();
    readonly List<Vector3> norms = new List<Vector3>();
    readonly List<Vector2> uvs = new List<Vector2>();
    readonly List<int> tris = new List<int>();

    void OnEnable() { Build(); }
    void OnValidate() { Build(); }

    // 3차 베지어 (1차원)
    static float Bez3(float a, float b, float c, float d, float t)
    {
        float s = 1 - t;
        return s * s * s * a + 3 * s * s * t * b + 3 * s * t * t * c + t * t * t * d;
    }

    // 뱃전 곡선 G(u): 폭은 3차 베지어 (0, f·W, f·W, 0), 높이는 앞뒤로 올라감
    Vector3 Gunwale(float u)
    {
        float e = 2f * u - 1f;
        float x = length * (u - 0.5f);
        float z = Bez3(0f, fullness * halfWidth, fullness * halfWidth, 0f, u);
        float y = height + sheer * e * e;
        return new Vector3(x, y, z);
    }

    // 용골 곡선 K(u): 배 한가운데 줄, 앞뒤로 조금 올라감
    Vector3 Keel(float u)
    {
        float e = 2f * u - 1f;
        return new Vector3(length * (u - 0.5f), rocker * e * e, 0f);
    }

    // 곡면 위의 점 S(u, v): 용골과 뱃전을 2차 베지어 단면으로 이음
    public Vector3 Surface(float u, float v)
    {
        Vector3 K = Keel(u), G = Gunwale(u);
        Vector3 C = new Vector3(K.x, K.y + (G.y - K.y) * 0.1f, G.z * bilge);
        float s = 1 - v;
        return s * s * K + 2 * v * s * C + v * v * G;
    }

    // 높이 y에서의 안쪽 반쪽 폭 (BoatDeck이 널빤지 길이를 정할 때 씀)
    public float HalfWidthAtHeight(float u, float y)
    {
        Vector3 prev = Surface(u, 0f);
        if (y <= prev.y) return 0f;
        const int steps = 48;
        for (int i = 1; i <= steps; i++)
        {
            Vector3 p = Surface(u, (float)i / steps);
            if (p.y >= y)
            {
                float k = (y - prev.y) / Mathf.Max(0.00001f, p.y - prev.y);
                return Mathf.Lerp(prev.z, p.z, k);
            }
            prev = p;
        }
        return prev.z;
    }

    void Build()
    {
        verts.Clear(); norms.Clear(); uvs.Clear(); tris.Clear();
        int nu = Mathf.Max(4, segU), nv = Mathf.Max(2, segV);

        // 반복문으로 곡면의 격자 점 계산 (오른쪽 면 기준, 왼쪽은 z를 뒤집어 씀)
        var grid = new Vector3[nu + 1, nv + 1];
        for (int i = 0; i <= nu; i++)
            for (int j = 0; j <= nv; j++)
                grid[i, j] = Surface((float)i / nu, (float)j / nv);

        for (int side = -1; side <= 1; side += 2)       // 왼쪽(-1), 오른쪽(+1)
            for (int face = 0; face < 2; face++)        // 바깥면, 안쪽면
                AddSheet(grid, nu, nv, side, face == 1);

        var mesh = new Mesh { name = "BoatHullSurface" };
        mesh.hideFlags = HideFlags.DontSave;
        mesh.SetVertices(verts);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        GetComponent<MeshFilter>().sharedMesh = mesh;
    }

    // 한쪽 면을 정점 격자로 추가. inner면 감김 순서를 뒤집어 안쪽에서 보이게 함
    void AddSheet(Vector3[,] grid, int nu, int nv, int side, bool inner)
    {
        int start = verts.Count;
        for (int i = 0; i <= nu; i++)
            for (int j = 0; j <= nv; j++)
            {
                Vector3 p = grid[i, j];
                p.z *= side;
                verts.Add(p);
                uvs.Add(new Vector2((float)i / nu, (float)j / nv));
            }
        bool flip = (side < 0) ^ inner;
        for (int i = 0; i < nu; i++)
            for (int j = 0; j < nv; j++)
            {
                int a = start + i * (nv + 1) + j, b = a + (nv + 1), c = b + 1, d = a + 1;
                if (flip) { tris.Add(a); tris.Add(d); tris.Add(c); tris.Add(a); tris.Add(c); tris.Add(b); }
                else      { tris.Add(a); tris.Add(b); tris.Add(c); tris.Add(a); tris.Add(c); tris.Add(d); }
            }
    }
}
