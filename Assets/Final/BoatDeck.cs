using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 배(BoatHullSurface 곡면 선체) 안쪽에 가로 널빤지 n장을 깔아 배 바닥을 만든다. (기말 코드 메시)
/// 널빤지 길이는 그 위치에서의 배 폭에 맞춰 계산하므로, 가운데는 길고 앞뒤 끝으로 갈수록 짧아진다.
/// 면마다 정점을 따로 두어(정점 분리) 모서리가 각지게 보이고, UV도 코드로 만든다.
/// 배 안쪽으로 물 평면이 비치던 문제를 가린다.
/// </summary>
[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class BoatDeck : MonoBehaviour
{
    [Tooltip("널빤지 수 (바꾸면 모양이 바뀜)")]
    [Range(2, 30)] public int plankCount = 10;
    [Tooltip("배 바닥에서 갑판 윗면까지 높이 (m, 배 로컬)")]
    public float deckHeight = 0.16f;
    public float thickness = 0.03f;
    [Tooltip("널빤지가 차지하는 비율. 1보다 작으면 사이에 틈이 생김")]
    [Range(0.5f, 1f)] public float fill = 0.92f;
    [Tooltip("배 옆면과 널빤지 사이 여유")]
    public float sideMargin = 0.02f;
    [Tooltip("배 앞뒤 끝은 너무 좁아서 비워 둠 (0~0.5)")]
    [Range(0f, 0.45f)] public float endGap = 0.12f;
    [Tooltip("텍스처 1장이 덮는 길이 (m)")]
    public float uvMeters = 1f;

    BoatHullSurface surface;
    float Length => surface.length;
    readonly List<Vector3> verts = new List<Vector3>();
    readonly List<Vector3> norms = new List<Vector3>();
    readonly List<Vector2> uvs = new List<Vector2>();
    readonly List<int> tris = new List<int>();

    void OnEnable() { Build(); }
    void OnValidate() { Build(); }

    // 배의 길이 방향 위치 t(0~1)에서, 높이 y의 안쪽 반쪽 폭
    float HalfWidthAt(float t, float y)
    {
        return surface.HalfWidthAtHeight(t, y);   // 곡면 선체: 곡면 식에서 그 높이의 폭을 찾음
    }

    void Build()
    {
        surface = GetComponentInParent<BoatHullSurface>();
        if (surface == null) return;
        verts.Clear(); norms.Clear(); uvs.Clear(); tris.Clear();

        int n = Mathf.Max(2, plankCount);
        float span = 1f - 2f * endGap;                 // 널빤지를 까는 구간 (t 단위)
        float step = span / n;
        float yTop = deckHeight, yBot = deckHeight - thickness;

        for (int i = 0; i < n; i++)
        {
            // 반복문으로 널빤지마다 위치와 크기를 계산
            float tc = endGap + step * (i + 0.5f);
            float t0 = tc - step * 0.5f * fill, t1 = tc + step * 0.5f * fill;
            float x0 = Length * (t0 - 0.5f), x1 = Length * (t1 - 0.5f);
            // 좁은 쪽 끝에 맞춰 길이를 정해야 옆면을 뚫고 나가지 않음
            float hw = Mathf.Min(HalfWidthAt(t0, yBot), HalfWidthAt(t1, yBot)) - sideMargin;
            if (hw <= 0.01f) continue;
            AddBox(new Vector3(x0, yBot, -hw), new Vector3(x1, yTop, hw), i);
        }

        var mesh = new Mesh { name = "BoatDeck" };
        mesh.hideFlags = HideFlags.DontSave;
        mesh.SetVertices(verts);
        mesh.SetNormals(norms);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateTangents();                    // 노멀 맵이 제대로 보이려면 필요
        mesh.RecalculateBounds();
        GetComponent<MeshFilter>().sharedMesh = mesh;
    }

    // 상자 하나 = 면 6개. 면마다 정점 4개를 따로 만들어 노멀이 섞이지 않게(정점 분리) 함
    void AddBox(Vector3 a, Vector3 b, int index)
    {
        float u0 = index * 0.37f;                      // 널빤지마다 나뭇결 위치를 다르게
        Vector3 p000 = new Vector3(a.x, a.y, a.z), p100 = new Vector3(b.x, a.y, a.z);
        Vector3 p010 = new Vector3(a.x, b.y, a.z), p110 = new Vector3(b.x, b.y, a.z);
        Vector3 p001 = new Vector3(a.x, a.y, b.z), p101 = new Vector3(b.x, a.y, b.z);
        Vector3 p011 = new Vector3(a.x, b.y, b.z), p111 = new Vector3(b.x, b.y, b.z);
        float lz = (b.z - a.z) / uvMeters, lx = (b.x - a.x) / uvMeters, ly = (b.y - a.y) / uvMeters;

        // 나뭇결이 널빤지 길이(z) 방향으로 흐르도록 u = z, v = x
        AddFace(p010, p011, p111, p110, Vector3.up,      u0, lz, lx);   // 윗면
        AddFace(p000, p100, p101, p001, Vector3.down,    u0, lz, lx);   // 아랫면
        AddFace(p000, p010, p110, p100, Vector3.back,    u0, lx, ly);   // 앞(-z) 끝
        AddFace(p101, p111, p011, p001, Vector3.forward, u0, lx, ly);   // 뒤(+z) 끝
        AddFace(p001, p011, p010, p000, Vector3.left,    u0, lz, ly);   // -x 옆
        AddFace(p100, p110, p111, p101, Vector3.right,   u0, lz, ly);   // +x 옆
    }

    void AddFace(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal, float u0, float uLen, float vLen)
    {
        int s = verts.Count;
        verts.Add(a); verts.Add(b); verts.Add(c); verts.Add(d);
        for (int k = 0; k < 4; k++) norms.Add(normal);
        uvs.Add(new Vector2(u0, 0)); uvs.Add(new Vector2(u0 + uLen, 0));
        uvs.Add(new Vector2(u0 + uLen, vLen)); uvs.Add(new Vector2(u0, vLen));
        tris.Add(s); tris.Add(s + 1); tris.Add(s + 2);
        tris.Add(s); tris.Add(s + 2); tris.Add(s + 3);
    }
}
