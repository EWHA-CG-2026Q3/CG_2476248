using System.Collections.Generic;
using UnityEngine;

// [기말] 소원패 개선 (중간 피드백: "소원패가 밋밋하다" → 질감과 빛)
//  - 오각형(집 모양) 소원패를 두께가 있는 코드 메시로 만듦 (S03 오각형 메시를 앞면·뒷면·옆면으로 확장)
//  - 정자 앞 처마에 여러 개를 빨간 끈으로 매달고, 매단 점을 기준으로 sin(시간)으로 흔들림 (계층 변환)
//  - 나무 텍스처 재질 + 따뜻한 Point Light로 비춤
[ExecuteAlways]
public class Final_WishTablets : MonoBehaviour
{
    public int count = 9;
    public float startX = -2.1f, endX = 1.9f;   // 처마를 따라 매다는 범위
    public float hangZ = -1.35f;                // 정자 앞 처마 선
    public float hangY = 4.05f;                 // 처마 높이
    public Vector2 stringLength = new Vector2(0.5f, 1.0f);
    public Vector3 size = new Vector3(0.22f, 0.32f, 0.025f);  // 가로, 세로, 두께
    public float swayAngle = 6f;                // 흔들리는 최대 각도
    public float swaySpeed = 1.2f;
    public Material woodMat;
    public Material stringMat;
    public int seed = 7;

    readonly List<Transform> pivots = new List<Transform>();
    readonly List<float> phases = new List<float>();
    Mesh tabletMesh;

    void OnEnable() { Spawn(); }
    void OnDisable() { Clear(); }

    void Clear()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            GameObject c = transform.GetChild(i).gameObject;
            if (!c.name.StartsWith("WishTablet_")) continue;
            if (Application.isPlaying) Destroy(c); else DestroyImmediate(c);
        }
        pivots.Clear(); phases.Clear();
    }

    void Spawn()
    {
        Clear();
        if (tabletMesh == null) tabletMesh = BuildTabletMesh(size);
        Random.State old = Random.state;
        Random.InitState(seed);
        for (int i = 0; i < count; i++)
        {
            float x = Mathf.Lerp(startX, endX, count == 1 ? 0.5f : (float)i / (count - 1));
            float len = Random.Range(stringLength.x, stringLength.y);

            // 매단 점(피벗) → 끈 → 소원패 (부모를 돌리면 끈과 소원패가 함께 흔들림)
            GameObject pivot = new GameObject("WishTablet_" + i);
            pivot.hideFlags = HideFlags.DontSave;
            pivot.transform.SetParent(transform, false);
            pivot.transform.localPosition = new Vector3(x, hangY, hangZ);

            GameObject str = GameObject.CreatePrimitive(PrimitiveType.Cube);
            str.name = "String";
            DestroyImmediate(str.GetComponent<Collider>());
            str.transform.SetParent(pivot.transform, false);
            str.transform.localPosition = new Vector3(0, -len * 0.5f, 0);
            str.transform.localScale = new Vector3(0.008f, len, 0.008f);
            if (stringMat != null) str.GetComponent<MeshRenderer>().sharedMaterial = stringMat;

            GameObject tab = new GameObject("Tablet");
            tab.transform.SetParent(pivot.transform, false);
            tab.transform.localPosition = new Vector3(0, -len, 0);
            tab.transform.localRotation = Quaternion.Euler(0, Random.Range(-15f, 15f), 0);
            tab.AddComponent<MeshFilter>().sharedMesh = tabletMesh;
            MeshRenderer mr = tab.AddComponent<MeshRenderer>();
            if (woodMat != null) mr.sharedMaterial = woodMat;

            pivots.Add(pivot.transform);
            phases.Add(Random.Range(0f, 10f));
        }
        Random.state = old;
    }

    void Update()
    {
        float t = Application.isPlaying ? Time.time : 0f;
        for (int i = 0; i < pivots.Count; i++)
        {
            if (pivots[i] == null) continue;
            float a = swayAngle * Mathf.Sin(swaySpeed * t + phases[i]);
            float b = swayAngle * 0.5f * Mathf.Sin(swaySpeed * 0.7f * t + phases[i] * 1.3f);
            pivots[i].localRotation = Quaternion.Euler(b, 0, a);   // 매단 점을 기준으로 흔들림
        }
    }

    // 집 모양 오각형을 두께만큼 늘린 메시. 윗꼭짓점이 (0,0,0)에 오도록(끈 끝에 매달리도록) 아래로 내림
    public static Mesh BuildTabletMesh(Vector3 s)
    {
        float w = s.x * 0.5f, h = s.y, d = s.z * 0.5f;
        Vector2[] p = {                       // 앞에서 볼 때 반시계 방향
            new Vector2(-w, -h), new Vector2(w, -h), new Vector2(w, -h * 0.25f),
            new Vector2(0, 0), new Vector2(-w, -h * 0.25f) };
        List<Vector3> v = new List<Vector3>();
        List<Vector2> uv = new List<Vector2>();
        List<int> tri = new List<int>();

        void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 n, Vector2 ua, Vector2 ub, Vector2 uc)
        {
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), n) < 0) { (b, c) = (c, b); (ub, uc) = (uc, ub); }   // 바깥이 앞면
            int i = v.Count;
            v.Add(a); v.Add(b); v.Add(c); uv.Add(ua); uv.Add(ub); uv.Add(uc);
            tri.Add(i); tri.Add(i + 1); tri.Add(i + 2);
        }
        Vector2 U(Vector2 q) => new Vector2(q.x / (2 * w) + 0.5f, q.y / h + 1f);

        Vector2 c2 = new Vector2(0, -h * 0.55f);
        for (int i = 0; i < 5; i++)
        {
            Vector2 a = p[i], b = p[(i + 1) % 5];
            Tri(new Vector3(c2.x, c2.y, -d), new Vector3(a.x, a.y, -d), new Vector3(b.x, b.y, -d), Vector3.back, U(c2), U(a), U(b));    // 앞면
            Tri(new Vector3(c2.x, c2.y, d), new Vector3(a.x, a.y, d), new Vector3(b.x, b.y, d), Vector3.forward, U(c2), U(a), U(b));    // 뒷면
            Vector3 n = new Vector3(b.y - a.y, -(b.x - a.x), 0).normalized;                                                               // 옆면 바깥 방향
            Vector3 fa = new Vector3(a.x, a.y, -d), fb = new Vector3(b.x, b.y, -d), ba = new Vector3(a.x, a.y, d), bb = new Vector3(b.x, b.y, d);
            Tri(fa, fb, bb, n, new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 0.05f));
            Tri(fa, bb, ba, n, new Vector2(0, 0), new Vector2(1, 0.05f), new Vector2(0, 0.05f));
        }
        Mesh m = new Mesh { name = "WishTablet" };
        m.hideFlags = HideFlags.DontSave;
        m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(tri, 0);
        m.RecalculateNormals(); m.RecalculateBounds();
        return m;
    }
}
