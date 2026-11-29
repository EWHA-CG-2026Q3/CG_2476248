// S23 과제용 에디터 도구: 덩굴 Spline을 자동으로 만들어 줍니다.
//
// [메뉴 1] CG → S23 → 선택한 벽면에 덩굴 뻗기   ← 추천
//   벽 앞에 세운 Quad(이름 VineWall)를 선택하고 실행하면,
//   굵은 줄기 하나가 벽을 타고 구불구불 올라가고, 가는 곁가지들이 옆으로 뻗어 끝에서 말립니다.
//   Knot 위치는 Raycast로 벽 표면을 찾아 그 바로 앞에 놓기 때문에 기둥/벽 속으로 파고들지 않습니다.
//   실행할 때마다 모양이 달라지니, 마음에 안 들면 Ctrl+Z 후 다시 실행하세요.
//
// [메뉴 2] CG → S23 → 선택한 기둥에 덩굴 감기
//   기둥에 겹쳐 놓은 실린더(이름 VineGuide)를 선택하고 실행하면 나선으로 감습니다.
//
// 원리: 스크립트는 Knot 위치만 계산해서 Spline Container에 넣고,
//       두께는 강의 실습 1과 같은 Spline Extrude가 곡선을 따라 단면(원)을 이동시켜 만듭니다.
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Splines;
using Unity.Mathematics;

public static class S23_VineGrower
{
    // ───────────────────────── 메뉴 1: 벽면 덩굴 ─────────────────────────
    [MenuItem("CG/S23/선택한 벽면에 덩굴 뻗기")]
    static void GrowWallVine()
    {
        GameObject guide = Selection.activeGameObject;
        if (guide == null || guide.GetComponent<MeshFilter>() == null)
        {
            EditorUtility.DisplayDialog("벽면 덩굴", "벽 앞에 세워 둔 VineWall Quad를 선택한 뒤 실행하세요.", "확인");
            return;
        }

        // 가이드 Quad 자신에게 Raycast가 맞지 않도록 잠시 Collider를 끔
        Collider[] guideCols = guide.GetComponentsInChildren<Collider>();
        foreach (Collider col in guideCols) col.enabled = false;
        Physics.SyncTransforms();
        try
        {
            BuildWallVine(guide);
        }
        finally
        {
            foreach (Collider col in guideCols) col.enabled = true;
        }
    }

    static void BuildWallVine(GameObject guide)
    {
        Transform g = guide.transform;
        Vector3 center = g.position;
        Vector3 right = g.right;
        Vector3 up = g.up;
        Vector3 fwd = g.forward;
        float width = Mathf.Abs(g.lossyScale.x);   // Quad 기본 크기가 1×1이라 Scale = 실제 크기
        float height = Mathf.Abs(g.lossyScale.y);

        // 1. 벽이 Quad의 앞/뒤 어느 쪽에 있는지 찾고, 바깥 방향(outward) 정하기
        Vector3 outward = -fwd;
        Collider wallCol = null;
        foreach (Vector3 d in new[] { fwd, -fwd })
        {
            if (CastSurface(center - d * 0.8f, d, 1.6f, out RaycastHit h)) { wallCol = h.collider; break; }
        }
        if (wallCol == null)
        {
            EditorUtility.DisplayDialog("벽면 덩굴",
                "VineWall 앞뒤로 벽을 찾지 못했습니다.\nQuad를 벽에 더 가깝게(0.5 이내) 붙여 주세요.\n(벽에 Collider가 있어야 합니다)", "확인");
            return;
        }
        outward = fwd;
        if (Vector3.Dot(outward, center - wallCol.bounds.center) < 0f) outward = -fwd; // 건물 중심 반대쪽이 바깥

        // 2. 벽 앞면의 기준 깊이(wallFront): 5×5 격자로 쏴서 중앙값 사용
        List<float> depths = new List<float>();
        for (int a = 0; a < 5; a++)
            for (int b = 0; b < 5; b++)
            {
                Vector3 p = center + right * ((a / 4f - 0.5f) * width) + up * ((b / 4f - 0.5f) * height);
                if (CastSurface(p + outward * 0.6f, -outward, 1.2f, out RaycastHit h))
                    depths.Add(Vector3.Dot(h.point - center, outward));
            }
        depths.Sort();
        float wallFront = depths.Count > 0 ? depths[depths.Count / 2] : 0f;

        // 3. 모양 만들기 (Quad 평면 위의 2D 경로)
        int seed = UnityEngine.Random.Range(0, 100000);
        System.Random rnd = new System.Random(seed);
        float R(float min, float max) => min + (max - min) * (float)rnd.NextDouble();
        Vector3 P(float u, float v) => center + right * (u * width) + up * (v * height); // u,v: -0.5~0.5

        // 3-1. 주 줄기: 아래 한쪽에서 시작해 S자로 흔들리며 반대쪽 위로
        float side0 = rnd.Next(2) == 0 ? -1f : 1f;
        float u0 = side0 * R(0.15f, 0.38f);
        float u1 = -side0 * R(0.05f, 0.35f);
        float sway = R(0.07f, 0.13f), freq = R(1.6f, 2.5f), phase = R(0f, 6.28f);
        int n = Mathf.Max(10, Mathf.CeilToInt(height / 0.16f));
        List<Vector3> stem = new List<Vector3>();
        for (int i = 0; i <= n; i++)
        {
            float t = (float)i / n;
            float s = t * t * (3f - 2f * t);                                   // 부드러운 출발/도착
            float u = Mathf.Lerp(u0, u1, s) + sway * Mathf.Sin(t * Mathf.PI * freq + phase);
            float v = -0.5f + t * 0.95f;
            stem.Add(P(Mathf.Clamp(u, -0.47f, 0.47f), v));
        }
        AddCurl(stem, outward, 0.09f, 1.1f, rnd.Next(2) == 0 ? 1f : -1f);

        // 3-2. 곁가지: 줄기 중간에서 좌우로 번갈아 뻗고 끝이 말림
        List<List<Vector3>> branches = new List<List<Vector3>>();
        int branchCount = width > 1.5f ? 3 : 2;
        float branchSide = rnd.Next(2) == 0 ? -1f : 1f;
        for (int k = 0; k < branchCount; k++)
        {
            float tb = Mathf.Lerp(0.3f, 0.78f, branchCount == 1 ? 0.5f : (float)k / (branchCount - 1)) + R(-0.05f, 0.05f);
            Vector3 start = stem[Mathf.Clamp(Mathf.RoundToInt(tb * n), 1, n - 1)];
            float len = R(0.22f, 0.4f) * width;
            float rise = R(0.1f, 0.45f);
            float bph = R(0f, 6.28f);
            int steps = Mathf.Max(3, Mathf.CeilToInt(len / 0.14f));
            List<Vector3> br = new List<Vector3> { start };
            for (int j = 1; j <= steps; j++)
            {
                float f = (float)j / steps;
                Vector3 p = start + right * (branchSide * len * f)
                                  + up * (rise * len * f + 0.05f * Mathf.Sin(f * Mathf.PI * 2f + bph));
                // Quad 영역 밖으로 나가지 않게
                float pu = Mathf.Clamp(Vector3.Dot(p - center, right) / width, -0.48f, 0.48f);
                float pv = Mathf.Clamp(Vector3.Dot(p - center, up) / height, -0.48f, 0.5f);
                br.Add(P(pu, pv));
            }
            AddCurl(br, outward, 0.06f, 1.3f, branchSide);
            branches.Add(br);
            branchSide = -branchSide;
        }

        // 4. 벽 표면에 붙이기 (Raycast로 튀어나온 기둥·보 위로 타고 넘어감)
        const float stemRadius = 0.028f, branchRadius = 0.016f;
        List<Vector3> stemOnWall = ProjectToWall(stem, center, outward, wallFront, stemRadius);

        // 뿌리: 줄기 시작점 아래에 땅이 있으면 땅에서부터 자라 오르게
        if (CastSurface(stemOnWall[0], Vector3.down, 3f, out RaycastHit ground) && ground.distance > 0.08f)
            stemOnWall.Insert(0, ground.point + outward * 0.12f + Vector3.up * 0.02f);

        // 5. 오브젝트 만들기
        Material mat = FindMaterial("Mat_S23_Stem") ?? FindMaterial("Mat_S23_Spline 1") ?? FindMaterial("Mat_S23_Spline");
        GameObject root = new GameObject(GameObjectUtility.GetUniqueNameForSibling(null, "MyWallVine"));
        root.transform.position = Vector3.zero;
        CreateVine("Stem", root.transform, stemOnWall, stemRadius, mat);
        for (int k = 0; k < branches.Count; k++)
            CreateVine("Branch_" + (k + 1), root.transform,
                       ProjectToWall(branches[k], center, outward, wallFront, branchRadius), branchRadius, mat);
        Undo.RegisterCreatedObjectUndo(root, "벽면 덩굴 만들기");

        // 6. 가이드 Quad 숨기기
        Undo.RecordObject(guide, "덩굴 가이드 숨기기");
        guide.SetActive(false);

        Selection.activeGameObject = root;
        EditorSceneManager.MarkSceneDirty(root.scene);
    }

    // 평면 위의 점들을 벽 표면 바로 앞으로 옮김
    static List<Vector3> ProjectToWall(List<Vector3> pts, Vector3 center, Vector3 outward, float wallFront, float radius)
    {
        int count = pts.Count;
        float[] raw = new float[count];
        for (int i = 0; i < count; i++)
        {
            Vector3 onPlane = pts[i] - outward * Vector3.Dot(pts[i] - center, outward);
            float depth = wallFront;
            if (CastSurface(onPlane + outward * 0.6f, -outward, 1.2f, out RaycastHit h))
            {
                float d = Vector3.Dot(h.point - center, outward);
                if (d > wallFront - 0.06f && d < wallFront + 0.4f) depth = Mathf.Max(d, wallFront); // 격자 구멍 뒤로는 안 들어감
            }
            raw[i] = depth;
        }

        // 이웃 점 중 가장 튀어나온 깊이를 써서, 점 사이 곡선이 기둥 모서리를 파고들지 않게 함
        List<Vector3> result = new List<Vector3>();
        for (int i = 0; i < count; i++)
        {
            float d = raw[i];
            if (i > 0) d = Mathf.Max(d, raw[i - 1]);
            if (i < count - 1) d = Mathf.Max(d, raw[i + 1]);
            Vector3 onPlane = pts[i] - outward * Vector3.Dot(pts[i] - center, outward);
            result.Add(onPlane + outward * (d + radius + 0.012f));
        }
        return result;
    }

    // 끝을 작은 소용돌이로 말기
    static void AddCurl(List<Vector3> pts, Vector3 outward, float radius, float turns, float sign)
    {
        Vector3 last = pts[pts.Count - 1];
        Vector3 dir = (last - pts[pts.Count - 2]).normalized;
        Vector3 perp = Vector3.Cross(outward, dir).normalized * sign;
        Vector3 c = last + perp * radius;
        int k = 6;
        for (int i = 1; i <= k; i++)
        {
            float f = (float)i / k;
            float ang = f * turns * Mathf.PI * 2f;
            float rr = radius * (1f - 0.55f * f);
            pts.Add(c + (-perp * Mathf.Cos(ang) + dir * Mathf.Sin(ang)) * rr);
        }
    }

    // Raycast: 덩굴(Spline) 오브젝트는 무시하고 가장 가까운 표면을 찾음
    static bool CastSurface(Vector3 origin, Vector3 dir, float maxDist, out RaycastHit hit)
    {
        RaycastHit[] hits = Physics.RaycastAll(origin, dir, maxDist);
        System.Array.Sort(hits, (x, y) => x.distance.CompareTo(y.distance));
        foreach (RaycastHit h in hits)
        {
            if (h.collider.GetComponentInParent<SplineContainer>() != null) continue;
            hit = h;
            return true;
        }
        hit = default;
        return false;
    }

    static void CreateVine(string name, Transform parent, List<Vector3> points, float radius, Material mat)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);

        SplineContainer container = go.AddComponent<SplineContainer>();
        Spline spline = container.Spline;
        spline.Clear();
        foreach (Vector3 p in points)
            spline.Add(new BezierKnot((float3)p), TangentMode.AutoSmooth); // Knot 사이를 부드럽게

        SplineExtrude extrude = go.AddComponent<SplineExtrude>();
        MeshFilter mf = go.GetComponent<MeshFilter>();
        if (mf.sharedMesh == null) mf.sharedMesh = new Mesh { name = parent.name + "_" + name + "_Mesh" };
        extrude.Container = container;
        extrude.Radius = radius;
        extrude.Sides = 8;
        extrude.SegmentsPerUnit = 30;
        extrude.Capped = true;
        extrude.Rebuild();

        if (mat != null) go.GetComponent<MeshRenderer>().sharedMaterial = mat;
    }

    // ───────────────────────── 메뉴 2: 기둥 나선 덩굴 ─────────────────────────
    [MenuItem("CG/S23/선택한 기둥에 덩굴 감기")]
    static void GrowVine()
    {
        GameObject target = Selection.activeGameObject;
        if (target == null)
        {
            EditorUtility.DisplayDialog("덩굴 만들기", "먼저 기둥에 겹쳐 놓은 VineGuide 실린더를 선택하세요.", "확인");
            return;
        }
        Renderer[] renderers = target.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
        {
            EditorUtility.DisplayDialog("덩굴 만들기", "선택한 오브젝트에 보이는 메시가 없습니다.", "확인");
            return;
        }
        Bounds b = renderers[0].bounds;
        foreach (Renderer r in renderers) b.Encapsulate(r.bounds);
        if (b.extents.x > 0.75f || b.extents.z > 0.75f)
        {
            EditorUtility.DisplayDialog("덩굴 만들기",
                "'" + target.name + "'은(는) 기둥 하나보다 너무 큽니다.\n기둥에 겹쳐 놓은 VineGuide 실린더를 선택해 주세요.", "확인");
            return;
        }

        List<Vector3> points = new List<Vector3>();
        System.Random rand = new System.Random(23);
        float Jitter(float amount) => ((float)rand.NextDouble() * 2f - 1f) * amount;

        Vector3 c = b.center;
        float bottom = b.min.y, top = b.max.y;
        float baseRadius = Mathf.Max(b.extents.x, b.extents.z) + 0.04f;
        float turns = 2.25f;
        int count = Mathf.CeilToInt(turns * 5);
        float startAngle = Mathf.PI * 1.25f;

        points.Add(new Vector3(c.x + Mathf.Cos(startAngle - 0.5f) * (baseRadius + 0.35f), bottom + 0.01f,
                               c.z + Mathf.Sin(startAngle - 0.5f) * (baseRadius + 0.35f)));
        float lastAngle = startAngle, lastRadius = baseRadius;
        for (int i = 0; i <= count; i++)
        {
            float t = (float)i / count;
            float angle = startAngle + t * turns * Mathf.PI * 2f + Jitter(0.15f);
            float radius = baseRadius * (1f + Jitter(0.12f));
            float y = Mathf.Lerp(bottom + 0.05f, top - 0.05f, Mathf.Pow(t, 0.85f));
            points.Add(new Vector3(c.x + Mathf.Cos(angle) * radius, y, c.z + Mathf.Sin(angle) * radius));
            lastAngle = angle; lastRadius = radius;
        }
        float[] curlAngle = { 0.6f, 1.1f, 1.6f, 2.0f };
        float[] curlOut = { 0.20f, 0.38f, 0.40f, 0.30f };
        float[] curlUp = { 0.04f, 0.10f, 0.18f, 0.14f };
        for (int k = 0; k < curlAngle.Length; k++)
        {
            float a = lastAngle + curlAngle[k];
            float rr = lastRadius + curlOut[k];
            points.Add(new Vector3(c.x + Mathf.Cos(a) * rr, top + curlUp[k], c.z + Mathf.Sin(a) * rr));
        }

        GameObject root = new GameObject(GameObjectUtility.GetUniqueNameForSibling(null, "MyVine_Stem"));
        root.transform.position = Vector3.zero;
        Material mat = FindMaterial("Mat_S23_Stem") ?? FindMaterial("Mat_S23_Spline 1") ?? FindMaterial("Mat_S23_Spline");
        CreateVine("Stem", root.transform, points, 0.025f, mat);
        Undo.RegisterCreatedObjectUndo(root, "덩굴 만들기");

        if (target.name.StartsWith("VineGuide"))
        {
            Undo.RecordObject(target, "덩굴 가이드 숨기기");
            target.SetActive(false);
        }
        Selection.activeGameObject = root;
        EditorSceneManager.MarkSceneDirty(root.scene);
    }

    static Material FindMaterial(string name)
    {
        foreach (string guid in AssetDatabase.FindAssets(name + " t:Material"))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (System.IO.Path.GetFileNameWithoutExtension(path) == name)
                return AssetDatabase.LoadAssetAtPath<Material>(path);
        }
        return null;
    }
}
