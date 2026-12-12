using UnityEngine;

// [기말] 코드 메시: 층마다 넓어지는 n각 석단
// 정점 분할 + UV + 서브메시 2개 (0: 옆면 석축, 1: 윗면 판석)
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class Final_StoneBaseMesh : MonoBehaviour
{
    [Range(3, 16)] public int n = 8;     // 한 층의 변 개수 (8 = 팔각)
    [Range(1, 5)] public int tiers = 3;  // 층 수
    public float topRadius = 8.5f;       // 맨 위층 반지름 (중심 ~ 꼭짓점)
    public float step = 0.8f;            // 한 층 내려갈 때마다 넓어지는 길이
    public float tierHeight = 0.3f;      // 한 층의 높이
    public float uvScale = 2f;           // 텍스처 한 장이 덮는 길이 (m)

    void Start() { Build(); }

    // Play 중에 Inspector 값을 바꾸면 바로 다시 만듦
    void OnValidate()
    {
        if (Application.isPlaying && GetComponent<MeshFilter>() != null) Build();
    }

    // i번째 꼭짓점 (평평한 면이 x, z 축을 향하도록 반 칸 돌림)
    Vector3 Corner(float r, int i)
    {
        float a = (2f * Mathf.PI * i / n) + Mathf.PI / n;
        return new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
    }

    void Build()
    {
        int vPerTier = n * 4 + (n + 1);              // 옆면 n×4 + 윗면 (가운데 1 + 둘레 n)
        Vector3[] v = new Vector3[vPerTier * tiers];
        Vector2[] uv = new Vector2[v.Length];
        int[] triSide = new int[tiers * n * 6];      // 서브메시 0: 옆면
        int[] triTop = new int[tiers * n * 3];       // 서브메시 1: 윗면
        int vi = 0, si = 0, ti = 0;

        for (int k = 0; k < tiers; k++)
        {
            float r = topRadius + step * k;   // 아래층일수록 넓게
            float yTop = -tierHeight * k;     // 이 층 윗면 높이
            float yBot = yTop - tierHeight;   // 이 층 아랫면 높이

            // ---- 옆면: 면마다 정점 4개를 따로 둠 (정점 분할) ----
            for (int i = 0; i < n; i++)
            {
                Vector3 p0 = Corner(r, i);
                Vector3 p1 = Corner(r, i + 1);
                float w = Vector3.Distance(p0, p1) / uvScale; // 면 너비만큼 u
                float h = tierHeight / uvScale;               // 층 높이만큼 v

                int s = vi;
                v[vi] = new Vector3(p0.x, yBot, p0.z); uv[vi++] = new Vector2(0, 0); // 왼쪽 아래
                v[vi] = new Vector3(p1.x, yBot, p1.z); uv[vi++] = new Vector2(w, 0); // 오른쪽 아래
                v[vi] = new Vector3(p0.x, yTop, p0.z); uv[vi++] = new Vector2(0, h); // 왼쪽 위
                v[vi] = new Vector3(p1.x, yTop, p1.z); uv[vi++] = new Vector2(w, h); // 오른쪽 위

                // 바깥에서 볼 때 시계 방향
                triSide[si++] = s + 2; triSide[si++] = s + 3; triSide[si++] = s + 1;
                triSide[si++] = s + 2; triSide[si++] = s + 1; triSide[si++] = s;
            }

            // ---- 윗면: 가운데 점 + 둘레 n개 ----
            int c = vi;
            v[vi] = new Vector3(0f, yTop, 0f); uv[vi++] = Vector2.zero;
            for (int i = 0; i < n; i++)
            {
                Vector3 p = Corner(r, i);
                v[vi] = new Vector3(p.x, yTop, p.z);
                uv[vi++] = new Vector2(p.x / uvScale, p.z / uvScale); // 위에서 본 평면 UV
            }
            // 위에서 볼 때 시계 방향
            for (int i = 0; i < n; i++)
            {
                triTop[ti++] = c;
                triTop[ti++] = c + 1 + (i + 1) % n;
                triTop[ti++] = c + 1 + i;
            }
        }

        Mesh mesh = new Mesh();
        mesh.name = "StoneBase";
        mesh.vertices = v;
        mesh.uv = uv;
        mesh.subMeshCount = 2;            // 삼각형 목록 2개
        mesh.SetTriangles(triSide, 0);    // 0번: 옆면 → 첫 번째 재질
        mesh.SetTriangles(triTop, 1);     // 1번: 윗면 → 두 번째 재질
        mesh.RecalculateNormals();        // 면마다 정점이 따로라 각진 법선
        mesh.RecalculateTangents();       // Normal Map용
        mesh.RecalculateBounds();
        GetComponent<MeshFilter>().mesh = mesh;

        // 걸어서 올라설 수 있도록 같은 메시로 충돌체를 만듦 (없으면 자동으로 붙임)
        MeshCollider col = GetComponent<MeshCollider>();
        if (col == null) col = gameObject.AddComponent<MeshCollider>();
        col.sharedMesh = mesh;
    }
}