using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.ProBuilder;
using UnityEngine.ProBuilder.MeshOperations;

// [기말] ProBuilder 메시: 소원 우물 (S26 기말 조건 — 우물)
//  부분 4개: 안이 파인 둥근 벽 / 기둥 2개 / 용마루가 있는 지붕 / 두레박
//  도구 4개: Extrude(벽 안쪽 파기, 지붕 올리기, 두레박 파기) / Bevel(벽 윗테두리 깎기)
//           Weld(지붕 꼭대기 정점을 합쳐 용마루) / Merge Objects(부분들을 오브젝트 하나로)
//  스무딩 그룹: 둥근 벽·두레박 옆면은 같은 그룹(부드럽게), 기둥·지붕은 그룹 없음(각지게)
//  면별 재질: 0 돌(벽), 1 나무(기둥·지붕·두레박), 2 빨간 끈(밧줄)
// 메뉴: CG > Final > 우물 만들기
public static class Final_WellBuilder
{
    static readonly Vector3 WellPos = new Vector3(5.5f, 0f, -3.5f);

    [MenuItem("CG/Final/우물 만들기")]
    static void Build()
    {
        GameObject old = GameObject.Find("Final_Well");
        if (old != null) Undo.DestroyObjectImmediate(old);

        // ---- 1) 안이 파인 둥근 벽: 원기둥 → 윗테두리 Bevel → 윗면 Extrude(조금 올리고 안쪽으로 좁힘) → 다시 Extrude(아래로 파기)
        ProBuilderMesh wall = Cylinder("Wall", 16, 0.6f, 0.7f, 0f, 0, 1);
        try { Bevel.BevelEdges(wall, TopFace(wall).edges.ToList(), 0.04f); } catch (System.Exception e) { Debug.LogWarning("우물 Bevel: " + e.Message); }
        Face top = TopFace(wall);
        wall.Extrude(new[] { top }, ExtrudeMethod.FaceNormal, 0.02f);
        ScaleFace(wall, top, 0.78f, 0.78f);                       // 테두리 두께를 남기고 안쪽 면만 남김
        Face[] inner = wall.Extrude(new[] { top }, ExtrudeMethod.FaceNormal, -0.62f);   // 아래로 파서 우물 안쪽
        foreach (Face f in inner) f.smoothingGroup = 1;

        // ---- 2) 기둥 2개 + 도르래 가로대
        ProBuilderMesh postL = Box("PostL", new Vector3(-0.72f, 0.95f, 0), new Vector3(0.1f, 1.9f, 0.1f), 1);
        ProBuilderMesh postR = Box("PostR", new Vector3(0.72f, 0.95f, 0), new Vector3(0.1f, 1.9f, 0.1f), 1);
        ProBuilderMesh bar = Cylinder("Bar", 8, 0.035f, 1.44f, 0f, 1, 2, true, new Vector3(-0.72f, 1.5f, 0));

        // ---- 3) 용마루가 있는 지붕: 판 → 윗면 Extrude로 올림 → 윗면 앞뒤를 가운데로 모아 Weld
        ProBuilderMesh roof = Box("Roof", new Vector3(0, 1.95f, 0), new Vector3(1.9f, 0.1f, 1.2f), 1);
        Face rt = TopFace(roof);
        roof.Extrude(new[] { rt }, ExtrudeMethod.FaceNormal, 0.4f);
        ScaleFace(roof, rt, 1f, 0f);                              // 앞뒤 정점이 같은 자리로 모임
        List<int> ridge = roof.GetCoincidentVertices(rt.distinctIndexes);
        roof.WeldVertices(ridge, 0.01f);                          // 겹친 정점을 하나로 합쳐 용마루 선

        // ---- 4) 두레박 + 밧줄: 작은 원기둥 → 윗면 Extrude로 테두리 남기고 → 아래로 파기
        ProBuilderMesh bucket = Cylinder("Bucket", 12, 0.12f, 0.18f, 0.82f, 1, 3);
        Face bt = TopFace(bucket);
        bucket.Extrude(new[] { bt }, ExtrudeMethod.FaceNormal, 0.01f);
        ScaleFace(bucket, bt, 0.8f, 0.8f);
        bucket.Extrude(new[] { bt }, ExtrudeMethod.FaceNormal, -0.15f);
        ProBuilderMesh rope = Box("Rope", new Vector3(0, 1.255f, 0), new Vector3(0.015f, 0.49f, 0.015f), 2);

        // ---- 5) Merge Objects: 모두 벽 하나로 합침
        // 모든 부분에 같은 재질 목록을 줘야 합칠 때 면별 재질 번호(0 돌, 1 나무, 2 끈)가 유지됨
        Material[] mats = {
            WellStone(),
            AssetDatabase.LoadAssetAtPath<Material>("Assets/Final/Mat_Final_Wood_c.mat"),
            AssetDatabase.LoadAssetAtPath<Material>("Assets/Final/Mat_Final_WishString.mat") };
        var parts = new List<ProBuilderMesh> { wall, postL, postR, bar, roof, bucket, rope };
        foreach (var p in parts) { p.GetComponent<MeshRenderer>().sharedMaterials = mats; p.ToMesh(); p.Refresh(); }
        CombineMeshes.Combine(parts, wall);
        foreach (var p in parts) if (p != wall) Object.DestroyImmediate(p.gameObject);

        // ---- 6) 재질 (면별 재질)
        wall.ToMesh();
        wall.Refresh();
        wall.gameObject.name = "Final_Well";
        wall.transform.position = WellPos;
        wall.gameObject.AddComponent<MeshCollider>();
        Undo.RegisterCreatedObjectUndo(wall.gameObject, "우물 만들기");
        Selection.activeGameObject = wall.gameObject;
        EditorSceneManager.MarkSceneDirty(wall.gameObject.scene);
    }

    // 벽 안쪽도 보이도록 양면으로 그리는 돌 재질 (석단 옆면과 같은 텍스처)
    static Material WellStone()
    {
        const string path = "Assets/Final/Mat_Final_WellStone.mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null) return m;
        Material src = AssetDatabase.LoadAssetAtPath<Material>("Assets/Final/Mat_Final_StoneWall.mat");
        m = src != null ? new Material(src) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.SetFloat("_Cull", 0f);
        m.SetTextureScale("_BaseMap", new Vector2(2f, 0.6f));
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    // ---------- 도우미 ----------
    static List<Vector3> pos; static List<Face> faces;

    static void Poly(List<Vector3> loop, Vector3 n, int sub, int smooth)
    {
        int b = pos.Count; pos.AddRange(loop);
        var tri = new List<int>();
        for (int i = 1; i < loop.Count - 1; i++) { tri.Add(b); tri.Add(b + i); tri.Add(b + i + 1); }
        if (Vector3.Dot(Vector3.Cross(loop[1] - loop[0], loop[2] - loop[0]), n) < 0)
            for (int i = 0; i < tri.Count; i += 3) { int t = tri[i + 1]; tri[i + 1] = tri[i + 2]; tri[i + 2] = t; }
        faces.Add(new Face(tri) { submeshIndex = sub, smoothingGroup = smooth });
    }

    static ProBuilderMesh Finish(string name)
    {
        ProBuilderMesh pb = ProBuilderMesh.Create(pos, faces);
        pb.gameObject.name = name;
        return pb;
    }

    // 원기둥: y축(또는 alongX면 x축) 방향, 옆면 smoothing 그룹 지정
    static ProBuilderMesh Cylinder(string name, int n, float r, float h, float y0, int sub, int smooth, bool alongX = false, Vector3 start = default)
    {
        pos = new List<Vector3>(); faces = new List<Face>();
        Vector3 P(float a, float t)
        {
            float c = Mathf.Cos(a) * r, s = Mathf.Sin(a) * r;
            return alongX ? start + new Vector3(t * h, c, s) : new Vector3(c, y0 + t * h, s);
        }
        Vector3 axis = alongX ? Vector3.right : Vector3.up;
        var topL = new List<Vector3>(); var botL = new List<Vector3>();
        for (int i = 0; i < n; i++)
        {
            float a0 = 2 * Mathf.PI * i / n, a1 = 2 * Mathf.PI * (i + 1) / n;
            Vector3 mid = (P(a0, 0.5f) + P(a1, 0.5f)) * 0.5f - (alongX ? start + new Vector3(0.5f * h, 0, 0) : new Vector3(0, y0 + 0.5f * h, 0));
            Poly(new List<Vector3> { P(a0, 0), P(a1, 0), P(a1, 1), P(a0, 1) }, mid, sub, smooth);
            topL.Add(P(a0, 1)); botL.Add(P(a0, 0));
        }
        Poly(topL, axis, sub, 0);
        Poly(botL, -axis, sub, 0);
        return Finish(name);
    }

    static ProBuilderMesh Box(string name, Vector3 c, Vector3 s, int sub)
    {
        pos = new List<Vector3>(); faces = new List<Face>();
        Vector3 h = s * 0.5f;
        Vector3 P(float x, float y, float z) => c + new Vector3(x * h.x, y * h.y, z * h.z);
        Poly(new List<Vector3> { P(-1, 1, -1), P(-1, 1, 1), P(1, 1, 1), P(1, 1, -1) }, Vector3.up, sub, 0);
        Poly(new List<Vector3> { P(-1, -1, -1), P(1, -1, -1), P(1, -1, 1), P(-1, -1, 1) }, Vector3.down, sub, 0);
        Poly(new List<Vector3> { P(-1, -1, -1), P(-1, 1, -1), P(1, 1, -1), P(1, -1, -1) }, Vector3.back, sub, 0);
        Poly(new List<Vector3> { P(-1, -1, 1), P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1) }, Vector3.forward, sub, 0);
        Poly(new List<Vector3> { P(-1, -1, -1), P(-1, -1, 1), P(-1, 1, 1), P(-1, 1, -1) }, Vector3.left, sub, 0);
        Poly(new List<Vector3> { P(1, -1, -1), P(1, 1, -1), P(1, 1, 1), P(1, -1, 1) }, Vector3.right, sub, 0);
        return Finish(name);
    }

    // 가장 위에 있고 위를 향하는 면
    static Face TopFace(ProBuilderMesh pb)
    {
        Vector3[] p = pb.positions.ToArray();
        Face best = null; float by = float.MinValue;
        foreach (Face f in pb.faces)
        {
            var d = f.distinctIndexes;
            float y = d.Average(i => p[i].y);
            bool flat = d.All(i => Mathf.Abs(p[i].y - y) < 1e-4f);
            if (flat && y > by && d.Count >= 3) { by = y; best = f; }
        }
        return best;
    }

    // 면의 정점(같은 자리 정점 포함)을 면 중심 기준으로 x, z 방향 배율만큼 모음
    static void ScaleFace(ProBuilderMesh pb, Face face, float sx, float sz)
    {
        List<int> idx = pb.GetCoincidentVertices(face.distinctIndexes);
        Vector3[] p = pb.positions.ToArray();
        Vector3 c = Vector3.zero;
        foreach (int i in face.distinctIndexes) c += p[i];
        c /= face.distinctIndexes.Count;
        foreach (int i in idx) { Vector3 d = p[i] - c; p[i] = new Vector3(c.x + d.x * sx, p[i].y, c.z + d.z * sz); }
        pb.positions = p;
    }
}
