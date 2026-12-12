using System.Collections.Generic;
using UnityEngine;

[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class BoatHullMesh : MonoBehaviour
{
    public int stations = 12;        // 길이 방향 칸 수
    public float length = 3.0f;      // 배 길이 (X 방향)
    public float halfWidth = 0.55f;  // 가운데에서의 반쪽 폭
    public float height = 0.35f;     // 가운데에서의 뱃전 높이
    public float rise = 0.3f;        // 양쪽 끝이 올라가는 정도
    public float bottomRatio = 0.55f; // 바닥 폭 / 윗폭

    List<Vector3> verts = new List<Vector3>();
    List<int> tris = new List<int>();

    void OnEnable()
    {
        verts.Clear();
        tris.Clear();

        Vector3[] GL = new Vector3[stations + 1];  // 왼쪽 뱃전
        Vector3[] BL = new Vector3[stations + 1];  // 왼쪽 바닥
        Vector3[] BR = new Vector3[stations + 1];  // 오른쪽 바닥
        Vector3[] GR = new Vector3[stations + 1];  // 오른쪽 뱃전

        // 반복문으로 정점 만들기: 길이 방향 칸마다 네 점
        for (int k = 0; k <= stations; k++)
        {
            float t = (float)k / stations;
            float x = length * (t - 0.5f);
            float e = Mathf.Abs(2f * t - 1f);                           // 가운데 0 → 끝 1
            float s = Mathf.Max(0f, Mathf.Sin(Mathf.PI * t));   // 음수로 내려가지 않게 0으로 잘라 줌
            float w = halfWidth * Mathf.Pow(s, 0.6f);           // 끝에서 뾰족            
            float h = height + rise * e * e;                             // 끝이 올라감
            float yb = rise * 0.3f * e * e * e;                          // 바닥도 살짝 올라감

            GL[k] = new Vector3(x, h, -w);
            BL[k] = new Vector3(x, yb, -w * bottomRatio);
            BR[k] = new Vector3(x, yb, w * bottomRatio);
            GR[k] = new Vector3(x, h, w);
        }

        for (int k = 0; k < stations; k++)
        {
            AddQuad(BL[k], BL[k + 1], GL[k + 1], GL[k]);   // 왼쪽 옆면
            AddQuad(BL[k], BL[k + 1], BR[k + 1], BR[k]);   // 바닥
            AddQuad(BR[k], BR[k + 1], GR[k + 1], GR[k]);   // 오른쪽 옆면
        }

        Mesh mesh = new Mesh();
        mesh.name = "BoatHull";
        mesh.hideFlags = HideFlags.DontSave;
        mesh.SetVertices(verts);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        GetComponent<MeshFilter>().sharedMesh = mesh;
    }

    // 안팎 양면으로 그리기
    void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
    {
        AddTri(a, d, c); AddTri(a, c, b);
        AddTri(a, c, d); AddTri(a, b, c);
    }

    void AddTri(Vector3 a, Vector3 b, Vector3 c)
    {
        // 넓이가 거의 0인 삼각형은 건너뜀
        if (Vector3.Cross(b - a, c - a).sqrMagnitude < 1e-10f) return;

        int n = verts.Count;
        verts.Add(a); verts.Add(b); verts.Add(c);
        tris.Add(n); tris.Add(n + 1); tris.Add(n + 2);
    }
}