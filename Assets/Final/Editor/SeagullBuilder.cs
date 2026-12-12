using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.ProBuilder;
using UnityEngine.ProBuilder.MeshOperations;

/// <summary>
/// 메뉴 Tools > Final > Create Seagull (ProBuilder)를 누르면 바위 위에 앉은 갈매기를 ProBuilder 메시로 만든다.
/// ProBuilder 창에서 손으로 하는 작업(큐브 만들기 → 면 Extrude → 정점 옮기기)을 같은 순서로 실행한다.
/// 만들어진 갈매기는 일반 ProBuilder 오브젝트라, 그 뒤에 ProBuilder 도구로 정점·면을 직접 더 다듬을 수 있다.
/// (Extrude 8번: 목, 머리, 부리 2번, 꼬리 2번, 날개 2번)
/// </summary>
public static class SeagullBuilder
{
    [MenuItem("Tools/Final/Create Seagull (ProBuilder)")]
    static void Create()
    {
        // 1) 몸통: 큐브 (앞 = +X)
        ProBuilderMesh pb = ShapeGenerator.GenerateCube(PivotLocation.Center, new Vector3(0.36f, 0.2f, 0.18f));
        pb.gameObject.name = "Seagull";

        Face front = FaceToward(pb, Vector3.right);
        Face back  = FaceToward(pb, Vector3.left);
        Face top   = FaceToward(pb, Vector3.up);
        Face bottom = FaceToward(pb, Vector3.down);
        Face right = FaceToward(pb, Vector3.forward);
        Face left  = FaceToward(pb, Vector3.back);

        // 몸통 다듬기: 배 아래는 좁히고 등은 조금 좁혀 둥글게
        Shape(pb, bottom, new Vector3(0.75f, 1f, 0.7f), new Vector3(0.02f, 0.02f, 0f));
        Shape(pb, top, new Vector3(0.9f, 1f, 0.85f), Vector3.zero);

        // 2) 목: 앞면을 밀어내고 위로 올리며 좁힘
        Extrude(pb, front, 0.06f);
        Shape(pb, front, new Vector3(1f, 0.8f, 0.75f), new Vector3(0f, 0.06f, 0f));
        // 3) 머리
        Extrude(pb, front, 0.09f);
        Shape(pb, front, new Vector3(1f, 0.85f, 0.85f), new Vector3(0f, 0.025f, 0f));
        // 4) 부리: 두 번 밀어내며 뾰족하게
        Extrude(pb, front, 0.05f);
        Shape(pb, front, new Vector3(1f, 0.35f, 0.4f), new Vector3(0f, -0.015f, 0f));
        Extrude(pb, front, 0.05f);
        Shape(pb, front, new Vector3(1f, 0.3f, 0.3f), new Vector3(0f, -0.01f, 0f));

        // 5) 꼬리: 뒷면을 밀어내며 납작하게, 끝은 살짝 위로
        Extrude(pb, back, 0.12f);
        Shape(pb, back, new Vector3(1f, 0.4f, 0.85f), new Vector3(0f, 0.02f, 0f));
        Extrude(pb, back, 0.08f);
        Shape(pb, back, new Vector3(1f, 0.6f, 0.7f), new Vector3(0f, 0.015f, 0f));

        // 6) 접은 날개: 양옆을 조금 밀어내고 뒤로, 위로 옮김
        Extrude(pb, right, 0.03f);
        Shape(pb, right, new Vector3(1.1f, 0.75f, 1f), new Vector3(-0.05f, 0.02f, 0f));
        Extrude(pb, left, 0.03f);
        Shape(pb, left, new Vector3(1.1f, 0.75f, 1f), new Vector3(-0.05f, 0.02f, 0f));

        pb.ToMesh();
        pb.Refresh();

        // 재질: 노을 림 셰이더의 밝은 회색 (Mat_Final_Seagull)
        var mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Final/Mat_Final_Seagull.mat");
        if (mat != null) { pb.SetMaterial(pb.faces, mat); pb.ToMesh(); pb.Refresh(); }

        // 7) 바위 위에 앉히기 (Rock_5가 없으면 원점)
        var go = pb.gameObject;
        go.transform.localScale = Vector3.one * 1.2f;
        var rock = GameObject.Find("Rock_5");
        if (rock != null && rock.TryGetComponent(out Renderer r))
        {
            Bounds b = r.bounds;
            go.transform.position = new Vector3(b.center.x, b.max.y + 0.08f, b.center.z);
        }
        go.transform.rotation = Quaternion.Euler(0f, 160f, 0f);   // 옆모습이 ShotCamera에 보이도록

        // 이름표 (FinalLabel): 채점 대상이라 바로 붙여 둠
        var label = go.AddComponent<FinalLabel>();
        var so = new SerializedObject(label);
        so.FindProperty("label").stringValue = "[기말] ProBuilder: 바위 위 갈매기";
        so.FindProperty("offset").vector3Value = new Vector3(0f, 0.9f, 0f);
        so.ApplyModifiedPropertiesWithoutUndo();

        Undo.RegisterCreatedObjectUndo(go, "Create Seagull");
        Selection.activeGameObject = go;
        EditorUtility.SetDirty(go);
    }

    // 주어진 방향을 가장 잘 향하는 면
    static Face FaceToward(ProBuilderMesh pb, Vector3 dir)
    {
        return pb.faces.OrderByDescending(f => Vector3.Dot(UnityEngine.ProBuilder.Math.Normal(pb, f), dir)).First();
    }

    // 면 하나를 노멀 방향으로 밀어냄 (ProBuilder의 Extrude와 같음). 밀려난 끝면은 같은 Face로 남음
    static void Extrude(ProBuilderMesh pb, Face face, float distance)
    {
        pb.Extrude(new[] { face }, ExtrudeMethod.FaceNormal, distance);
    }

    // 면의 정점들을 면 중심 기준으로 크기 조절하고 옮김 (붙어 있는 같은 위치의 정점도 함께)
    static void Shape(ProBuilderMesh pb, Face face, Vector3 scale, Vector3 offset)
    {
        Vector3[] pos = pb.positions.ToArray();
        IList<int> idx = face.distinctIndexes;
        Vector3 c = Vector3.zero;
        foreach (int i in idx) c += pos[i];
        c /= idx.Count;

        Vector3[] result = (Vector3[])pos.Clone();
        var coincident = new List<int>();
        foreach (int i in idx)
        {
            Vector3 target = c + Vector3.Scale(pos[i] - c, scale) + offset;
            Vector3 delta = target - pos[i];
            coincident.Clear();
            pb.GetCoincidentVertices(i, coincident);
            foreach (int j in coincident) result[j] = pos[j] + delta;
        }
        pb.positions = result;
    }
}
