// S23 과제 ⑤ 확인용: 메시에 정점 색(mesh.colors)을 칠해 주는 작은 컴포넌트
// Unity 기본 Sphere 같은 메시는 정점 색이 없어서, 정점 색 셰이더를 써도 차이가 안 보입니다.
// 이 컴포넌트를 붙이면 메시를 복사해 "아래 → 위" 높이에 따라 두 색을 섞은 정점 색을 넣어 줍니다.
using UnityEngine;

[ExecuteAlways]
[RequireComponent(typeof(MeshFilter))]
public class S23_VertexColorGradient : MonoBehaviour
{
    public Color bottomColor = new Color(0.12f, 0.20f, 0.12f); // 아래쪽 색
    public Color topColor = new Color(0.60f, 0.78f, 0.45f);    // 위쪽 색

    [SerializeField, HideInInspector] Mesh sourceMesh;          // 원본 메시
    [SerializeField, HideInInspector] Mesh coloredMesh;         // 정점 색을 넣은 복사본

    void OnEnable() { Apply(); }
    void OnValidate() { Apply(); }

    void Apply()
    {
        MeshFilter mf = GetComponent<MeshFilter>();
        if (mf == null || mf.sharedMesh == null) return;

        // 처음 한 번만 원본을 기억하고 복사본을 만듦
        if (coloredMesh == null || mf.sharedMesh != coloredMesh)
        {
            sourceMesh = mf.sharedMesh;
            coloredMesh = Instantiate(sourceMesh);
            coloredMesh.name = sourceMesh.name + "_VertexColor";
            mf.sharedMesh = coloredMesh;
        }

        Vector3[] vertices = coloredMesh.vertices;
        Bounds b = coloredMesh.bounds;
        Color[] colors = new Color[vertices.Length];
        for (int i = 0; i < vertices.Length; i++)
        {
            float t = Mathf.InverseLerp(b.min.y, b.max.y, vertices[i].y); // 0(아래) ~ 1(위)
            colors[i] = Color.Lerp(bottomColor, topColor, t);
        }
        coloredMesh.colors = colors; // ← 이 값이 셰이더의 COLOR 입력으로 들어감
    }
}
