using UnityEngine;

// [중간] ① 반복문 메시 (기말에서 다듬음): 층으로 나눠 둥글게 부푼 풍등
// 바탕: Assets/Mid/Mid_LanternMesh.cs (위아래 원 2개를 이은 12각 원뿔대)
// 바꾼 점 (중간 피드백 "너무 각지다" 반영)
//  1) 옆면을 rings 층으로 나눔: 층마다 높이 t(0~1)에서 반지름을 따로 계산
//  2) 반지름 = 아래~위 반지름의 직선 보간 + bulge * sin(πt) → 가운데가 부풀어 오른 종이 모양
//  3) 이웃 칸이 정점을 공유하고, UV 이음새의 법선을 평균 내서 둘레가 매끈하게 보이도록 함
//  4) 위·아래 뚜껑은 옆면과 정점을 따로 두어 모서리는 또렷하게 유지
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class Final_LanternMesh : MonoBehaviour
{
    [Range(3, 48)] public int n = 24;       // 둘레 칸 수 (클수록 둥글다)
    [Range(1, 24)] public int rings = 8;    // 높이 방향 층 수 (클수록 곡선이 부드럽다)
    public float bottomRadius = 0.35f;      // 아래 입구 반지름
    public float topRadius = 0.5f;          // 위 반지름
    public float bulge = 0.08f;             // 가운데가 부푸는 정도
    public float height = 1f;               // 풍등 높이

    void Start() { Build(); }

    void OnValidate()
    {
        if (Application.isPlaying && GetComponent<MeshFilter>() != null) Build();
    }

    // 높이 비율 t(0=아래, 1=위)에서의 반지름
    float RadiusAt(float t)
    {
        return Mathf.Lerp(bottomRadius, topRadius, t) + bulge * Mathf.Sin(Mathf.PI * t);
    }

    void Build()
    {
        int cols = n + 1;                       // 마지막 열은 첫 열과 같은 위치 (UV u가 1까지 가도록)
        int sideCount = (rings + 1) * cols;
        int topCenter = sideCount;              // 위 뚜껑 가운데
        int topRing = topCenter + 1;            // 위 뚜껑 둘레 n개
        int bottomCenter = topRing + n;         // 아래 뚜껑 가운데
        int bottomRing = bottomCenter + 1;      // 아래 뚜껑 둘레 n개

        Vector3[] v = new Vector3[bottomRing + n];
        Vector2[] uv = new Vector2[v.Length];

        // ---------- 옆면 정점: 층(r) × 둘레(i) ----------
        for (int r = 0; r <= rings; r++)
        {
            float t = (float)r / rings;
            float radius = RadiusAt(t);
            float y = t * height;
            for (int i = 0; i <= n; i++)
            {
                float angle = 360f / n * i * Mathf.Deg2Rad;
                v[r * cols + i] = new Vector3(Mathf.Cos(angle) * radius, y, Mathf.Sin(angle) * radius);
                uv[r * cols + i] = new Vector2((float)i / n, t);   // v: 아래 0 → 위 1 (셰이더의 발광 계산에 씀)
            }
        }

        // ---------- 뚜껑 정점 (옆면과 따로) ----------
        v[topCenter] = new Vector3(0f, height, 0f); uv[topCenter] = new Vector2(0.5f, 1f);
        v[bottomCenter] = Vector3.zero;              uv[bottomCenter] = new Vector2(0.5f, 0f);
        for (int i = 0; i < n; i++)
        {
            float angle = 360f / n * i * Mathf.Deg2Rad;
            float c = Mathf.Cos(angle), s = Mathf.Sin(angle);
            v[topRing + i] = new Vector3(c * RadiusAt(1f), height, s * RadiusAt(1f));
            v[bottomRing + i] = new Vector3(c * RadiusAt(0f), 0f, s * RadiusAt(0f));
            uv[topRing + i] = new Vector2((float)i / n, 1f);
            uv[bottomRing + i] = new Vector2((float)i / n, 0f);
        }

        // ---------- 삼각형 ----------
        int[] tri = new int[rings * n * 6 + n * 6];
        int k = 0;
        for (int r = 0; r < rings; r++)
        {
            for (int i = 0; i < n; i++)
            {
                int b0 = r * cols + i;      // 아래층 i
                int b1 = b0 + 1;            // 아래층 다음
                int t0 = b0 + cols;         // 위층 i
                int t1 = t0 + 1;            // 위층 다음
                // 중간 코드와 같은 순서: 바깥에서 보아 시계 방향
                tri[k++] = t0; tri[k++] = t1; tri[k++] = b1;
                tri[k++] = t0; tri[k++] = b1; tri[k++] = b0;
            }
        }
        for (int i = 0; i < n; i++)
        {
            int next = (i + 1) % n;
            tri[k++] = topCenter;    tri[k++] = topRing + next;    tri[k++] = topRing + i;      // 위에서 보아 시계 방향
            tri[k++] = bottomCenter; tri[k++] = bottomRing + i;    tri[k++] = bottomRing + next; // 아래에서 보아 시계 방향
        }

        Mesh mesh = new Mesh();
        mesh.name = "FinalLantern";
        mesh.vertices = v;
        mesh.uv = uv;
        mesh.triangles = tri;
        mesh.RecalculateNormals();

        // UV 이음새(첫 열 = 마지막 열)의 법선을 평균 내서 세로 줄무늬가 생기지 않게 함
        Vector3[] normals = mesh.normals;
        for (int r = 0; r <= rings; r++)
        {
            int a = r * cols, b = r * cols + n;
            Vector3 avg = (normals[a] + normals[b]).normalized;
            normals[a] = avg; normals[b] = avg;
        }
        mesh.normals = normals;
        mesh.RecalculateBounds();

        GetComponent<MeshFilter>().mesh = mesh;
    }
}
