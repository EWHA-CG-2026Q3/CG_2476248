using UnityEngine;

// 반복문으로 정점을 만드는 둥근 돌 기단 (옆면 + 윗면)
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class Final_StoneBaseMesh : MonoBehaviour
{
    public int n = 32;           // 원을 몇 각형으로 나눌지 (클수록 둥글다)
    public float radius = 8f;    // 기단 반지름
    public float height = 0.8f;  // 기단 높이 (윗면 y = 0, 아랫면 y = -height)

    void Start()
    {
        Mesh mesh = new Mesh();
        mesh.name = "StoneBase";

        // 정점 개수: 아래 원 (n+1) + 위 원 (n+1) + 뚜껑 가운데 1 + 뚜껑 둘레 (n+1)
        // 원을 한 바퀴 닫을 때 i = n 자리에 첫 점과 같은 위치의 점을 하나 더 둔다 (텍스처를 위해)
        int ring = n + 1;
        Vector3[] vertices = new Vector3[ring * 3 + 1];
        Vector2[] uv = new Vector2[vertices.Length];

        int bottomStart = 0;          // 아래 원 시작 index
        int topStart = ring;          // 위 원 시작 index
        int center = ring * 2;        // 뚜껑 가운데 점 index
        int capStart = ring * 2 + 1;  // 뚜껑 둘레 시작 index

        // ---- 정점: 반복문으로 원 위에 점 놓기 ----
        for (int i = 0; i <= n; i++)
        {
            float angle = 360f / n * i * Mathf.Deg2Rad;
            float x = Mathf.Cos(angle) * radius;
            float z = Mathf.Sin(angle) * radius;
            float u = (float)i / n;

            vertices[bottomStart + i] = new Vector3(x, -height, z); // 아래 원
            vertices[topStart + i] = new Vector3(x, 0f, z);      // 위 원
            vertices[capStart + i] = new Vector3(x, 0f, z);      // 뚜껑 둘레 (위 원과 위치는 같지만 따로)

            uv[bottomStart + i] = new Vector2(u, 0f);
            uv[topStart + i] = new Vector2(u, 1f);
            uv[capStart + i] = new Vector2(0.5f + 0.5f * Mathf.Cos(angle), 0.5f + 0.5f * Mathf.Sin(angle));
        }
        vertices[center] = new Vector3(0f, 0f, 0f);
        uv[center] = new Vector2(0.5f, 0.5f);

        // ---- 삼각형: 옆면 n칸 × 6 + 뚜껑 n개 × 3 ----
        int[] triangles = new int[n * 6 + n * 3];
        int t = 0;

        // 옆면: 사각형 한 칸 = 삼각형 2개 (바깥에서 보아 시계 방향)
        for (int i = 0; i < n; i++)
        {
            int a = bottomStart + i;  // 왼쪽 아래
            int b = a + 1;            // 오른쪽 아래
            int c = topStart + i;     // 왼쪽 위
            int d = c + 1;            // 오른쪽 위

            triangles[t++] = a; triangles[t++] = c; triangles[t++] = b; // 삼각형 1
            triangles[t++] = b; triangles[t++] = c; triangles[t++] = d; // 삼각형 2
        }

        // 윗면: 가운데 점 + 이웃한 두 점 (위에서 보아 시계 방향)
        for (int i = 0; i < n; i++)
        {
            triangles[t++] = center;
            triangles[t++] = capStart + i + 1;
            triangles[t++] = capStart + i;
        }

        mesh.vertices = vertices;
        mesh.uv = uv;
        mesh.triangles = triangles;
        mesh.RecalculateNormals(); // 빛 계산을 위한 면 방향 자동 계산
        mesh.RecalculateBounds();

        GetComponent<MeshFilter>().mesh = mesh;
    }
}