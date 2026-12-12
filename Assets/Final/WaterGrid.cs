using UnityEngine;

/// <summary>
/// 물 오브젝트의 Quad(삼각형 2개)를 촘촘한 격자 메시로 바꾼다.
/// 정점이 많아야 물 셰이더(Final_SunGlitterWater)가 정점을 위아래로 움직여 실제 파도 모양을 만들 수 있다.
/// Quad와 같은 방향(로컬 XY 평면, 크기 1)으로 만들기 때문에 Transform은 그대로 둔다.
/// </summary>
[ExecuteAlways]
[RequireComponent(typeof(MeshFilter))]
public class WaterGrid : MonoBehaviour
{
    [Tooltip("한 변을 나누는 칸 수 (Scale 200이면 200칸일 때 1m 간격)")]
    [Range(10, 250)] public int resolution = 200;

    void OnEnable() { Build(); }
    void OnValidate() { Build(); }

    void Build()
    {
        int n = Mathf.Clamp(resolution, 10, 250);
        int row = n + 1;
        var verts = new Vector3[row * row];
        var uvs = new Vector2[row * row];
        var normals = new Vector3[row * row];
        for (int j = 0; j <= n; j++)
            for (int i = 0; i <= n; i++)
            {
                float u = (float)i / n, v = (float)j / n;
                verts[j * row + i] = new Vector3(u - 0.5f, v - 0.5f, 0f);   // Quad와 같은 로컬 XY 평면
                uvs[j * row + i] = new Vector2(u, v);
                normals[j * row + i] = Vector3.back;                       // Quad처럼 -Z를 향함
            }
        var tris = new int[n * n * 6];
        int k = 0;
        for (int j = 0; j < n; j++)
            for (int i = 0; i < n; i++)
            {
                int v00 = j * row + i, v10 = v00 + 1, v01 = v00 + row, v11 = v01 + 1;
                tris[k++] = v00; tris[k++] = v01; tris[k++] = v10;      // Quad와 같은 감김 순서
                tris[k++] = v01; tris[k++] = v11; tris[k++] = v10;
            }
        var mesh = new Mesh { name = "WaterGrid" };
        mesh.hideFlags = HideFlags.DontSave;
        mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.vertices = verts;
        mesh.uv = uvs;
        mesh.normals = normals;
        mesh.triangles = tris;
        mesh.RecalculateBounds();
        var b = mesh.bounds; b.Expand(new Vector3(0f, 0f, 0.01f)); mesh.bounds = b;
        GetComponent<MeshFilter>().sharedMesh = mesh;
    }
}
