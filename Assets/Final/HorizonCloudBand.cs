using UnityEngine;

/// <summary>
/// 장면을 멀리 둘러싸는 원통 띠 메시를 만든다. 구름 셰이더(Final_HorizonClouds)를 입혀
/// 지평선에 낮게 깔린 구름과 연무를 그리고, 물과 하늘이 만나는 경계를 가린다.
/// </summary>
[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class HorizonCloudBand : MonoBehaviour
{
    public int segments = 96;       // 원을 나누는 칸 수
    public float radius = 140f;     // 띠의 반지름 (m)
    public float bottom = -3f;      // 띠 아래 끝 높이
    public float top = 110f;        // 띠 위 끝 높이

    void OnEnable() { Build(); }
    void OnValidate() { Build(); }

    void Build()
    {
        int n = Mathf.Max(8, segments);
        var verts = new Vector3[(n + 1) * 2];
        var uvs = new Vector2[(n + 1) * 2];
        var tris = new int[n * 6];
        for (int i = 0; i <= n; i++)
        {
            float a = 2f * Mathf.PI * i / n;
            float x = Mathf.Cos(a) * radius, z = Mathf.Sin(a) * radius;
            verts[i * 2] = new Vector3(x, bottom, z);
            verts[i * 2 + 1] = new Vector3(x, top, z);
            uvs[i * 2] = new Vector2((float)i / n, 0f);
            uvs[i * 2 + 1] = new Vector2((float)i / n, 1f);
        }
        for (int i = 0; i < n; i++)
        {
            int b = i * 2;
            tris[i * 6 + 0] = b;     tris[i * 6 + 1] = b + 1; tris[i * 6 + 2] = b + 2;
            tris[i * 6 + 3] = b + 1; tris[i * 6 + 4] = b + 3; tris[i * 6 + 5] = b + 2;
        }
        var mesh = new Mesh { name = "HorizonCloudBand" };
        mesh.vertices = verts;
        mesh.uv = uvs;
        mesh.triangles = tris;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        GetComponent<MeshFilter>().sharedMesh = mesh;
    }
}
