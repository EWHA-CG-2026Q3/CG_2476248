using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.ProBuilder;
using UnityEngine.ProBuilder.MeshOperations;

// [기말] ProBuilder 석등: ProBuilder 정육면체 하나에서 윗면을 6번 Extrude(밀어 올리기)하고
// 면을 넓히거나 좁혀 받침 → 기둥 → 화사석(불 넣는 칸) → 지붕을 쌓은 뒤,
// 꼭대기 꼭짓점 4개를 하나로 합쳐(Collapse) 뾰족한 지붕을 만든다. 결과는 오브젝트 하나, 메시 하나.
// 메뉴: CG > Final > 석등 만들기
public static class Final_StoneLanternBuilder
{
    [MenuItem("CG/Final/석등 만들기")]
    static void Build()
    {
        // 1) 정육면체 (가로 0.8, 높이 0.3, 세로 0.8, 바닥이 피벗)
        List<Vector3> pos = new List<Vector3>();
        List<Face> faces = new List<Face>();
        Vector3 s = new Vector3(0.8f, 0.3f, 0.8f);
        Vector3 P(float x, float y, float z) => Vector3.Scale(new Vector3(x, y, z), s) + new Vector3(0, 0.15f, 0);
        void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n)
        {
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), n) < 0) { Vector3 t = b; b = d; d = t; } // 바깥이 앞면이 되도록
            int i = pos.Count;
            pos.Add(a); pos.Add(b); pos.Add(c); pos.Add(d);
            faces.Add(new Face(new int[] { i, i + 1, i + 2, i, i + 2, i + 3 }));
        }
        float h = 0.5f;
        Quad(P(-h, h, -h), P(-h, h, h), P(h, h, h), P(h, h, -h), Vector3.up);       // 윗면 (faces[0])
        Quad(P(-h, -h, -h), P(h, -h, -h), P(h, -h, h), P(-h, -h, h), Vector3.down);
        Quad(P(-h, -h, -h), P(-h, h, -h), P(h, h, -h), P(h, -h, -h), Vector3.back);
        Quad(P(-h, -h, h), P(h, -h, h), P(h, h, h), P(-h, h, h), Vector3.forward);
        Quad(P(-h, -h, -h), P(-h, -h, h), P(-h, h, h), P(-h, h, -h), Vector3.left);
        Quad(P(h, -h, -h), P(h, h, -h), P(h, h, h), P(h, -h, h), Vector3.right);

        ProBuilderMesh pb = ProBuilderMesh.Create(pos, faces);
        pb.gameObject.name = "Final_StoneLantern";
        Face top = pb.faces[0];

        // 2) 윗면 Extrude 6번: (올리는 높이, 넓이 배율)
        float[,] steps = {
            { 0.08f, 0.45f },  // ① 기둥 시작 (좁게)
            { 0.80f, 1.00f },  // ② 기둥
            { 0.05f, 2.20f },  // ③ 화사석 받침 (넓게)
            { 0.40f, 1.00f },  // ④ 화사석 = 불 넣는 칸
            { 0.05f, 1.60f },  // ⑤ 지붕 처마 (더 넓게)
            { 0.30f, 0.15f },  // ⑥ 지붕 (좁게)
        };
        for (int k = 0; k < steps.GetLength(0); k++)
        {
            Face[] sides = pb.Extrude(new[] { top }, ExtrudeMethod.FaceNormal, steps[k, 0]);
            ScaleFace(pb, top, steps[k, 1]);
            if (k == 3) foreach (Face f in sides) f.submeshIndex = 1;   // 화사석 옆면은 불빛 재질
        }

        // 3) 꼭짓점 편집: 지붕 꼭대기 4점을 한 점으로 합쳐 뾰족하게
        List<int> tip = pb.GetCoincidentVertices(top.distinctIndexes);
        pb.MergeVertices(tip.ToArray());

        // 4) 재질: 0번 = 석재, 1번 = 불빛
        Material stone = AssetDatabase.LoadAssetAtPath<Material>("Assets/Final/Mat_Final_StoneWall.mat");
        Material fire = GetFireMaterial();
        pb.GetComponent<MeshRenderer>().sharedMaterials = new[] { stone, fire };

        pb.ToMesh();
        pb.Refresh();

        pb.transform.position = new Vector3(6.5f, 0.9f, 0f);
        Undo.RegisterCreatedObjectUndo(pb.gameObject, "석등 만들기");
        Selection.activeGameObject = pb.gameObject;
        EditorSceneManager.MarkSceneDirty(pb.gameObject.scene);
    }

    // 면의 꼭짓점(같은 위치를 공유하는 옆면 꼭짓점 포함)을 면 중심 기준으로 가로/세로만 넓히거나 좁힘
    static void ScaleFace(ProBuilderMesh pb, Face face, float scale)
    {
        if (Mathf.Approximately(scale, 1f)) return;
        List<int> idx = pb.GetCoincidentVertices(face.distinctIndexes);
        Vector3[] p = pb.positions.ToArray();
        Vector3 c = Vector3.zero;
        foreach (int i in face.distinctIndexes) c += p[i];
        c /= face.distinctIndexes.Count;
        foreach (int i in idx)
        {
            Vector3 d = p[i] - c;
            p[i] = new Vector3(c.x + d.x * scale, p[i].y, c.z + d.z * scale);
        }
        pb.positions = p;
    }

    static Material GetFireMaterial()
    {
        const string path = "Assets/Final/Mat_Final_LanternFire.mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null) return m;
        m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.SetColor("_BaseColor", new Color(0.35f, 0.2f, 0.1f));
        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", new Color(1f, 0.7f, 0.28f) * 2f);   // FFB347, 세기 2 (Bloom으로 빛남)
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        AssetDatabase.CreateAsset(m, path);
        return m;
    }
}
