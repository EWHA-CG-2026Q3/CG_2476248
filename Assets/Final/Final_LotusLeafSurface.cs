using UnityEngine;

// [기말] ⑥ 곡면 메시: 물 위에 떠 있는 연잎 (곡선을 축 둘레로 돌린 회전 곡면 + 시간에 따라 움직이는 가장자리)
// 바탕: S23 Bilinear Patch (네 꼭짓점 사이를 u, v로 보간한 사각 곡면)
// 바꾼 점
//  1) 단면 곡선을 2차 베지어 곡선 B(t) = (1-t)²P0 + 2(1-t)t·P1 + t²P2 로 계산 (P0 가운데, P1 오목한 곳, P2 가장자리)
//  2) 이 곡선을 y축 둘레로 돌려 회전 곡면을 만듦. 연잎처럼 한쪽에 notchAngle만큼 갈라진 틈을 남김
//  3) 가장자리 물결: 높이에 rippleHeight · sin(waves·θ + 시간) · t² 를 더해, 바깥일수록 크게 출렁이고 시간에 따라 움직임
//  4) 이웃 칸이 정점을 공유해 매끈하게 보이고, 칸 수(segments, rings)를 Inspector에서 바꾸면 형태가 바뀜
[ExecuteAlways]   // Play를 누르지 않아도 에디터에서 연잎이 보이도록
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class Final_LotusLeafSurface : MonoBehaviour
{
    [Range(6, 96)] public int segments = 48;    // 둘레 방향 칸 수
    [Range(2, 32)] public int rings = 12;       // 가운데 → 가장자리 칸 수
    public float radius = 0.6f;                 // 연잎 반지름
    public Vector2 p1 = new Vector2(0.4f, -0.015f); // 베지어 가운데 제어점 (반지름 비율, 높이): 음수면 가운데가 오목
    public float edgeLift = 0.008f;             // 가장자리(P2) 높이
    [Range(0, 60)] public float notchAngle = 6f;    // 갈라진 틈 각도 (도)
    public float rippleHeight = 0.004f;         // 가장자리 물결 높이
    public int waves = 5;                       // 둘레를 따라 물결 개수
    public float waveSpeed = 0.6f;              // 물결이 움직이는 속도
    public Color leafColor = Color.white;           // 텍스처에 곱해지는 색 (잎마다 조금씩 다르게)
    public float glow = 0.12f;                  // 밤 장면에서도 잎 모양이 보이도록 아주 약한 자체 발광

    static Texture2D leafTex;                   // 모든 연잎이 같이 쓰는 잎맥 텍스처
    Mesh mesh;
    Vector3[] v;
    float phase;                                // 연잎마다 물결 시작점을 다르게

    void Start()
    {
        phase = Random.Range(0f, 10f);
        MeshRenderer mr = GetComponent<MeshRenderer>();
        if (mr.sharedMaterial == null)
        {
            // 재질이 없으면 잎맥 텍스처를 입힌 양면 Lit 재질을 만들어 줌
            if (leafTex == null) leafTex = MakeLeafTexture();
            float k = Random.Range(0.8f, 1.15f);   // 잎마다 밝기와 색을 조금씩 다르게 (사진처럼 연두~진초록)
            Color tint = new Color(leafColor.r * k * Random.Range(0.9f, 1.1f), leafColor.g * k, leafColor.b * k * Random.Range(0.8f, 1f), 1f);
            Material m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.SetTexture("_BaseMap", leafTex);
            m.SetColor("_BaseColor", tint);
            m.SetFloat("_Smoothness", 0.6f);    // 젖은 잎처럼 풍등 빛을 반사
            m.SetFloat("_Cull", 0f);            // 0 = 양면
            m.SetFloat("_SpecularHighlights", 0f);   // 달빛이 잎에 하얗게 반짝이지 않도록
            m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            m.EnableKeyword("_EMISSION");       // 밤에도 잎 모양이 보이도록 아주 약한 자체 발광
            m.SetTexture("_EmissionMap", leafTex);
            m.SetColor("_EmissionColor", tint * glow);
            m.hideFlags = HideFlags.DontSave;
            mr.sharedMaterial = m;
        }
        Build();
    }

    void OnValidate()
    {
        if (Application.isPlaying && GetComponent<MeshFilter>() != null) Build();
    }

    void Update()
    {
        if (mesh == null) return;
        UpdateVertices(Time.time * waveSpeed + phase);   // 정점 위치만 다시 계산 (삼각형은 그대로)
        mesh.vertices = v;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
    }

    // 2차 베지어: 단면 곡선 위의 점 (x = 가운데로부터 거리, y = 높이)
    Vector2 Bezier(float t)
    {
        Vector2 P0 = Vector2.zero;
        Vector2 P1 = new Vector2(p1.x * radius, p1.y);
        Vector2 P2 = new Vector2(radius, edgeLift);
        float s = 1f - t;
        return s * s * P0 + 2f * s * t * P1 + t * t * P2;
    }

    void UpdateVertices(float time)
    {
        float gap = notchAngle * Mathf.Deg2Rad;
        for (int r = 0; r <= rings; r++)
        {
            float t = (float)r / rings;
            Vector2 b = Bezier(t);
            for (int i = 0; i <= segments; i++)
            {
                // 틈을 뺀 나머지 각도만 돌림: gap/2 ~ 2π - gap/2
                float theta = gap * 0.5f + (2f * Mathf.PI - gap) * i / segments;
                float ripple = rippleHeight * Mathf.Sin(waves * theta + time) * t * t;
                v[r * (segments + 1) + i] = new Vector3(Mathf.Cos(theta) * b.x, b.y + ripple, Mathf.Sin(theta) * b.x);
            }
        }
    }

    void Build()
    {
        int cols = segments + 1;
        v = new Vector3[(rings + 1) * cols];
        Vector2[] uv = new Vector2[v.Length];
        for (int r = 0; r <= rings; r++)
            for (int i = 0; i <= segments; i++)
                uv[r * cols + i] = new Vector2((float)i / segments, (float)r / rings);
        UpdateVertices(phase);

        int[] tri = new int[rings * segments * 6];
        int k = 0;
        for (int r = 0; r < rings; r++)
        {
            for (int i = 0; i < segments; i++)
            {
                int a = r * cols + i;   // 안쪽 i
                int b = a + 1;          // 안쪽 다음
                int c = a + cols;       // 바깥 i
                int d = c + 1;          // 바깥 다음
                // 위에서 볼 때 시계 방향
                tri[k++] = a; tri[k++] = b; tri[k++] = d;
                tri[k++] = a; tri[k++] = d; tri[k++] = c;
            }
        }

        mesh = new Mesh();
        mesh.name = "LotusLeaf";
        mesh.vertices = v;
        mesh.uv = uv;
        mesh.triangles = tri;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        mesh.hideFlags = HideFlags.DontSave;
        GetComponent<MeshFilter>().sharedMesh = mesh;
    }

    // 잎맥 텍스처를 코드로 만듦. UV의 u = 둘레 방향(θ), v = 가운데→가장자리(t)
    // 가운데는 밝은 연두, 바깥으로 갈수록 진한 초록, 가장자리는 살짝 어둡게, 가운데에서 뻗는 방사형 잎맥
    static Texture2D MakeLeafTexture()
    {
        int w = 512, h = 128;
        Texture2D t = new Texture2D(w, h);
        t.wrapMode = TextureWrapMode.Clamp;
        t.hideFlags = HideFlags.DontSave;
        Color center = new Color(0.55f, 0.7f, 0.3f);
        Color green = new Color(0.17f, 0.42f, 0.12f);
        Color rim = new Color(0.08f, 0.22f, 0.06f);
        for (int y = 0; y < h; y++)
        {
            float v = (float)y / (h - 1);
            for (int x = 0; x < w; x++)
            {
                float u = (float)x / (w - 1);
                Color c = Color.Lerp(center, green, Mathf.SmoothStep(0f, 1f, v / 0.12f));
                c = Color.Lerp(c, rim, Mathf.SmoothStep(0f, 1f, (v - 0.88f) / 0.12f) * 0.7f);
                float d = Mathf.Abs(Mathf.Repeat(u * 24f, 1f) - 0.5f);           // 잎맥 선까지의 거리
                float vein = (1f - Mathf.SmoothStep(0f, 1f, d / 0.05f)) * Mathf.SmoothStep(0f, 1f, (v - 0.05f) / 0.15f);
                c = Color.Lerp(c, c * 1.35f, vein * 0.6f);                        // 잎맥은 살짝 밝게
                c *= 0.9f + 0.2f * Mathf.PerlinNoise(u * 20f, v * 6f);            // 얼룩
                c.a = 1f;
                t.SetPixel(x, y, c);
            }
        }
        t.Apply();
        return t;
    }
}
