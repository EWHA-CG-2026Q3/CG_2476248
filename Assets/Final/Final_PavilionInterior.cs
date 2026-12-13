using System.Collections.Generic;
using UnityEngine;

// [기말] 정자 안 꾸미기
//  B. 소원 그림 액자 (② 래스터화, 중간 계획): S06 소프트웨어 래스터라이저를 넓혀 직접 그린 그림
//     - 픽셀마다 무게중심좌표(barycentric) w1, w2, w3로 삼각형 안인지 판정 (S06과 같음)
//     - 바꾼 점 1: 정점마다 색을 주고 w1·c1 + w2·c2 + w3·c3로 색을 보간 → 그라데이션 하늘, 아래가 밝은 풍등
//     - 바꾼 점 2: 캔버스 전체가 아니라 삼각형을 감싸는 상자(bounding box) 안의 픽셀만 검사
//     - 원(달)은 가운데 점과 둘레 점으로 삼각형 부채를 만들어 그림
//  C. 소원 쓰는 테이블: 빈 소원패 묶음, 벼루와 먹물, 붓
[ExecuteAlways]
public class Final_PavilionInterior : MonoBehaviour
{
    [Header("B. 소원 그림 액자")]
    public Vector3 paintingPos = new Vector3(-0.3f, 2.45f, 4.3f);   // 정자 안쪽 벽
    public float paintingSize = 0.9f;
    public int canvasSize = 256;
    public Material frameMat;

    [Header("C. 소원 쓰는 테이블")]
    public Vector3 tableTop = new Vector3(-0.31f, 1.735f, 2.19f);     // 테이블 윗면 가운데
    public Material tabletMat;

    Texture2D canvas;

    void OnEnable() { Build(); }
    void OnDisable() { Clear(); }

    void Clear()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            GameObject c = transform.GetChild(i).gameObject;
            if ((c.hideFlags & HideFlags.DontSave) == 0) continue;
            if (Application.isPlaying) Destroy(c); else DestroyImmediate(c);
        }
    }

    GameObject Part(string name, PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Material m, Quaternion? rot = null)
    {
        GameObject g = GameObject.CreatePrimitive(type);
        g.name = name;
        g.hideFlags = HideFlags.DontSave;
        DestroyImmediate(g.GetComponent<Collider>());
        g.transform.SetParent(parent, false);
        g.transform.position = pos;
        g.transform.rotation = rot ?? Quaternion.identity;
        g.transform.localScale = scale;
        if (m != null) g.GetComponent<MeshRenderer>().sharedMaterial = m;
        return g;
    }

    static Material Lit(Color c, float smooth)
    {
        Material m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { hideFlags = HideFlags.DontSave };
        m.SetColor("_BaseColor", c);
        m.SetFloat("_Smoothness", smooth);
        return m;
    }

    void Build()
    {
        Clear();

        // ---------- B. 액자 ----------
        GameObject frame = new GameObject("WishPainting") { hideFlags = HideFlags.DontSave };
        frame.transform.SetParent(transform, false);
        frame.transform.position = paintingPos;
        if (Application.isPlaying)   // 이름표 (L 키)
            Final_LabelUtil.Add(frame, "[중간] 추가 요소: ② 래스터화로 그린 소원 그림 액자", new Vector3(0, paintingSize * 0.5f + 0.25f, -0.1f));

        DrawPainting();
        Material pm = Lit(Color.white, 0.2f);
        pm.SetTexture("_BaseMap", canvas);
        pm.EnableKeyword("_EMISSION");                       // 어두운 실내에서도 그림이 보이도록 약하게 발광
        pm.SetTexture("_EmissionMap", canvas);
        pm.SetColor("_EmissionColor", Color.white * 0.35f);
        float s = paintingSize, t = 0.06f;
        Part("Canvas", PrimitiveType.Quad, frame.transform, paintingPos, new Vector3(s, s, 1), pm);   // Quad는 -z 쪽을 바라봄
        Part("Frame_Top", PrimitiveType.Cube, frame.transform, paintingPos + new Vector3(0, (s + t) / 2, 0), new Vector3(s + 2 * t, t, 0.05f), frameMat);
        Part("Frame_Bottom", PrimitiveType.Cube, frame.transform, paintingPos - new Vector3(0, (s + t) / 2, 0), new Vector3(s + 2 * t, t, 0.05f), frameMat);
        Part("Frame_Left", PrimitiveType.Cube, frame.transform, paintingPos - new Vector3((s + t) / 2, 0, 0), new Vector3(t, s, 0.05f), frameMat);
        Part("Frame_Right", PrimitiveType.Cube, frame.transform, paintingPos + new Vector3((s + t) / 2, 0, 0), new Vector3(t, s, 0.05f), frameMat);

        // ---------- C. 테이블 위 ----------
        GameObject desk = new GameObject("WishDesk") { hideFlags = HideFlags.DontSave };
        desk.transform.SetParent(transform, false);
        Vector3 T = tableTop;

        // 빈 소원패 묶음 (눕혀서 조금씩 엇갈리게 쌓음)
        Mesh tab = Final_WishTablets.BuildTabletMesh(new Vector3(0.22f, 0.32f, 0.025f));
        for (int i = 0; i < 4; i++)
        {
            GameObject g = new GameObject("BlankTablet_" + i) { hideFlags = HideFlags.DontSave };
            g.transform.SetParent(desk.transform, false);
            g.transform.position = T + new Vector3(-0.2f, 0.013f + i * 0.026f, 0.45f);
            g.transform.rotation = Quaternion.Euler(90f, 0, 0) * Quaternion.Euler(0, 0, 8f * i - 10f);
            g.AddComponent<MeshFilter>().sharedMesh = tab;
            g.AddComponent<MeshRenderer>().sharedMaterial = Final_WishInk.Get(-1);   // 빈 소원패
        }
        // 쓰는 중인 소원패 한 장 (앞쪽에 따로)
        GameObject one = new GameObject("WritingTablet") { hideFlags = HideFlags.DontSave };
        one.transform.SetParent(desk.transform, false);
        one.transform.position = T + new Vector3(0.05f, 0.013f, -0.05f);
        one.transform.rotation = Quaternion.Euler(90f, 0, 0) * Quaternion.Euler(0, 0, 180f + 12f);
        one.AddComponent<MeshFilter>().sharedMesh = tab;
        one.AddComponent<MeshRenderer>().sharedMaterial = Final_WishInk.Get(7);   // 쓰는 중인 소원패에는 글씨

        // 벼루(어두운 돌) + 먹물(반짝이는 검정)
        Material stone = Lit(new Color(0.12f, 0.12f, 0.14f), 0.35f);
        Material ink = Lit(new Color(0.01f, 0.01f, 0.015f), 0.95f);
        Vector3 inkPos = T + new Vector3(0.2f, 0f, -0.35f);
        Part("Inkstone", PrimitiveType.Cube, desk.transform, inkPos + new Vector3(0, 0.03f, 0), new Vector3(0.28f, 0.06f, 0.4f), stone);
        Part("Ink", PrimitiveType.Cylinder, desk.transform, inkPos + new Vector3(0, 0.061f, -0.08f), new Vector3(0.18f, 0.002f, 0.18f), ink);

        // 붓: 벼루 옆에 세로로 눕힘 (대 반지름만큼만 띄워 테이블 윗면에 닿게)
        Quaternion brushRot = Quaternion.Euler(0, 90f, 0) * Quaternion.Euler(0, 0, 90f);
        Vector3 bp = inkPos + new Vector3(0.21f, 0.011f, 0f);
        Part("Brush_Handle", PrimitiveType.Cylinder, desk.transform, bp, new Vector3(0.022f, 0.17f, 0.022f), frameMat, brushRot);
        Part("Brush_Tip", PrimitiveType.Sphere, desk.transform, bp + brushRot * new Vector3(0, -0.2f, 0) + new Vector3(0, 0.006f, 0), new Vector3(0.035f, 0.08f, 0.035f), ink, brushRot);
    }

    // ====== 소프트웨어 래스터라이저 (S06 확장) ======
    void DrawPainting()
    {
        int N = canvasSize;
        canvas = new Texture2D(N, N) { hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        float S = N / 256f;   // 아래 좌표는 256×256 기준
        Vector2 P(float x, float y) => new Vector2(x * S, y * S);

        Color skyTop = new Color(0.06f, 0.04f, 0.18f), skyLow = new Color(0.38f, 0.16f, 0.36f);
        Color water = new Color(0.05f, 0.04f, 0.14f), waterLow = new Color(0.02f, 0.02f, 0.06f);

        // 하늘 (사각형 = 삼각형 2개, 위·아래 정점 색이 달라 그라데이션)
        Quad(P(0, 70), P(256, 70), P(256, 256), P(0, 256), skyLow, skyLow, skyTop, skyTop);
        // 물
        Quad(P(0, 0), P(256, 0), P(256, 70), P(0, 70), waterLow, waterLow, water, water);

        // 별
        Random.State old = Random.state; Random.InitState(5);
        for (int i = 0; i < 60; i++)
        {
            Vector2 c = P(Random.Range(0f, 256f), Random.Range(110f, 256f));
            float r = Random.Range(0.6f, 1.4f) * S;
            Color w = new Color(1f, 0.95f, 0.85f);
            Tri(c + new Vector2(0, r), c + new Vector2(-r, -r), c + new Vector2(r, -r), w, w, w);
        }
        Random.state = old;

        // 달: 삼각형 부채 (가운데가 더 밝음)
        Circle(P(200, 212), 16 * S, new Color(1f, 0.98f, 0.85f), new Color(0.95f, 0.88f, 0.6f), 32);

        // 정자 실루엣 + 따뜻한 실내 불빛
        Color dark = new Color(0.08f, 0.04f, 0.04f), warm = new Color(1f, 0.6f, 0.25f), warmDim = new Color(0.55f, 0.22f, 0.08f);
        Quad(P(82, 82), P(174, 82), P(174, 122), P(82, 122), warm, warm, warmDim, warmDim);        // 안쪽 빛
        Quad(P(66, 70), P(190, 70), P(190, 82), P(66, 82), dark, dark, dark, dark);                // 마루
        foreach (float x in new[] { 80f, 112f, 144f, 172f })
            Quad(P(x, 82), P(x + 5, 82), P(x + 5, 124), P(x, 124), dark, dark, dark, dark);         // 기둥
        Quad(P(84, 88), P(172, 88), P(172, 92), P(84, 92), dark, dark, dark, dark);                // 난간
        Quad(P(58, 124), P(198, 124), P(176, 146), P(80, 146), dark, dark, dark, dark);            // 지붕
        Tri(P(50, 120), P(62, 124), P(58, 128), dark, dark, dark);                                  // 처마 끝 들림
        Tri(P(206, 120), P(198, 128), P(194, 124), dark, dark, dark);
        // 물에 비친 불빛
        Quad(P(92, 40), P(164, 40), P(160, 68), P(96, 68), warmDim * 0.6f, warmDim * 0.6f, warmDim, warmDim);

        // 풍등: 위가 넓은 사다리꼴, 아래 정점이 밝고 위 정점이 어두움 + 물에 비친 그림자
        Vector3[] lanterns = { new Vector3(40, 170, 1.2f), new Vector3(70, 200, 0.8f), new Vector3(120, 182, 1.0f),
                               new Vector3(150, 225, 0.7f), new Vector3(222, 160, 1.1f), new Vector3(100, 236, 0.6f), new Vector3(30, 220, 0.7f) };
        Color lb = new Color(1f, 0.85f, 0.4f), lt = new Color(0.85f, 0.32f, 0.1f);
        foreach (Vector3 L in lanterns)
        {
            float w0 = 6 * L.z, w1 = 8 * L.z, h = 16 * L.z;
            Quad(P(L.x - w0, L.y), P(L.x + w0, L.y), P(L.x + w1, L.y + h), P(L.x - w1, L.y + h), lb, lb, lt, lt);
            float ry = 140 - (L.y - 70) * 0.45f;   // 수면(70) 아래로 비친 자리
            if (ry > 4)
                Quad(P(L.x - w0, ry), P(L.x + w0, ry), P(L.x + w0 * 0.8f, ry - h * 0.6f), P(L.x - w0 * 0.8f, ry - h * 0.6f),
                     lb * 0.5f, lb * 0.5f, lt * 0.25f, lt * 0.25f);
        }
        canvas.Apply();
    }

    void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color ca, Color cb, Color cc, Color cd)
    {
        Tri(a, b, c, ca, cb, cc);
        Tri(a, c, d, ca, cc, cd);
    }

    void Circle(Vector2 c, float r, Color center, Color rim, int n)
    {
        for (int i = 0; i < n; i++)
        {
            float a0 = 2 * Mathf.PI * i / n, a1 = 2 * Mathf.PI * (i + 1) / n;
            Tri(c, c + r * new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)), c + r * new Vector2(Mathf.Cos(a1), Mathf.Sin(a1)), center, rim, rim);
        }
    }

    // 삼각형 채우기: 감싸는 상자 안의 픽셀만 검사하고, 무게중심좌표로 안쪽 판정 + 정점 색 보간
    void Tri(Vector2 a, Vector2 b, Vector2 c, Color ca, Color cb, Color cc)
    {
        float denom = a.x * (b.y - c.y) + b.x * (c.y - a.y) + c.x * (a.y - b.y);
        if (Mathf.Abs(denom) < 1e-6f) return;
        int x0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.x, Mathf.Min(b.x, c.x))));
        int x1 = Mathf.Min(canvas.width - 1, Mathf.CeilToInt(Mathf.Max(a.x, Mathf.Max(b.x, c.x))));
        int y0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.y, Mathf.Min(b.y, c.y))));
        int y1 = Mathf.Min(canvas.height - 1, Mathf.CeilToInt(Mathf.Max(a.y, Mathf.Max(b.y, c.y))));
        for (int x = x0; x <= x1; x++)
            for (int y = y0; y <= y1; y++)
            {
                Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                float w1 = (p.x * (b.y - c.y) + b.x * (c.y - p.y) + c.x * (p.y - b.y)) / denom;
                float w2 = (a.x * (p.y - c.y) + p.x * (c.y - a.y) + c.x * (a.y - p.y)) / denom;
                float w3 = 1f - w1 - w2;
                if (w1 >= 0f && w2 >= 0f && w3 >= 0f)
                    canvas.SetPixel(x, y, w1 * ca + w2 * cb + w3 * cc);
            }
    }
}
    