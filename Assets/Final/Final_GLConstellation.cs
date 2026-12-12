using UnityEngine;

// [중간] 추가 요소 ③ OpenGL 프로그래밍: GL 클래스로 그린 밤하늘의 북두칠성과 별들
// 바탕: S06_MyGLTriangle.cs (GL.Begin/GL.Vertex3로 삼각형 하나)
// 바꾼 점
//  1) GL.QUADS로 별마다 정점 4개짜리 사각형, GL.LINES로 북두칠성 7개 별을 잇는 선 7개를 그림
//  2) 반복문으로 배경 별 starCount개를 무작위(고정 seed) 위치에 뿌리고, sin(시간)으로 크기·밝기를 바꿔 반짝이게 함
//  3) URP의 게임 카메라에서는 OnRenderObject로 그린 GL이 보이지 않아서,
//     매 프레임 GL.LoadOrtho()로 RenderTexture 한 장에 그리고, 그 텍스처를 카메라를 감싸는 큰 구(하늘 돔) 안쪽에 더해서 보여 줌
//     → 하늘 돔이 카메라를 따라다니므로 어느 방향을 봐도 하늘 끝이 보이지 않음
//  4) 은하수: 둘레(u)를 따라 sin 곡선으로 굽이치는 띠 안에 작은 별을 촘촘히 뿌림
//  5) 하늘 셰이더에서 밝기를 1보다 크게(HDR) 곱해, Bloom으로 별이 은은하게 번지게 함
public class Final_GLConstellation : MonoBehaviour
{
    public Color starColor = new Color(1f, 0.95f, 0.8f, 1f);
    public Color lineColor = new Color(1f, 0.8f, 0.45f, 1f);
    public float dipperStarSize = 0.004f;          // 북두칠성 별 크기 (텍스처 높이 대비)
    public float bgStarSize = 0.0018f;             // 배경 별 크기
    [Range(0, 1500)] public int starCount = 700;   // 배경 별 개수 (하늘 전체)
    public Vector2 dipperCenter = new Vector2(0.25f, 0.66f); // 북두칠성 위치 (u: 둘레 0~1, v: 0.5 지평선 ~ 1 천정)
    public float dipperScale = 0.004f;             // 북두칠성 크기
    public float skyRadius = 300f;                 // 하늘 돔 반지름 (카메라 Far보다 작게)
    public float skyIntensity = 3f;                // 별 밝기 배수 (1보다 크면 Bloom으로 번짐)
    [Range(0, 4000)] public int milkyCount = 2500; // 은하수 별 개수
    public Color milkyColor = new Color(0.75f, 0.7f, 1f, 1f);
    public bool showLines = true;                  // 북두칠성 선 보이기
    public int seed = 7;

    // 북두칠성 7개 별 (모양 좌표, 단위 없음)
    Vector2[] dipperShape =
    {
        new Vector2(0.0f,  0.0f), // 천추
        new Vector2(0.3f, -2.7f), // 천선
        new Vector2(3.6f, -3.3f), // 천기
        new Vector2(3.9f, -0.9f), // 천권
        new Vector2(6.9f,  0.0f), // 옥형
        new Vector2(9.6f,  0.9f), // 개양
        new Vector2(12.9f,-0.6f), // 요광
    };
    int[] links = { 0,1, 1,2, 2,3, 3,0, 3,4, 4,5, 5,6 };   // 선으로 이을 별 번호 쌍

    Vector2[] bgStars;
    Vector2[] milky;
    RenderTexture rt;
    Material glMat;      // GL용: 정점 색을 그대로 쓰는 Unity 내장 셰이더
    GameObject sky;

    void Start()
    {
        // 반복문으로 배경 별 위치를 만듦 (seed가 같으면 매번 같은 하늘). v 0.52 위쪽(지평선 위)만
        Random.InitState(seed);
        bgStars = new Vector2[starCount];
        for (int i = 0; i < starCount; i++)
            bgStars[i] = new Vector2(Random.value, Random.Range(0.52f, 0.95f));

        // 은하수: 기준 높이 v = 0.72 + 0.12·sin(2πu)를 따라 굽이치는 띠, 띠 가운데일수록 촘촘하게
        milky = new Vector2[milkyCount];
        for (int i = 0; i < milkyCount; i++)
        {
            float u = Random.value;
            float center = 0.72f + 0.12f * Mathf.Sin(2f * Mathf.PI * u);
            float spread = (Random.value + Random.value + Random.value - 1.5f) * 0.06f;   // 세 난수의 합 → 가운데 몰림
            milky[i] = new Vector2(u, Mathf.Clamp(center + spread, 0.52f, 0.97f));
        }

        rt = new RenderTexture(4096, 2048, 0);    // 구의 UV: 가로 360°, 세로 180° → 2:1
        glMat = new Material(Shader.Find("Hidden/Internal-Colored"));

        // 카메라를 감싸는 하늘 돔(구). 안쪽에서 보이도록 셰이더가 양면(Cull Off)으로 그림
        sky = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        sky.name = "SkyDome";
        Destroy(sky.GetComponent<Collider>());
        sky.transform.localScale = Vector3.one * skyRadius * 2f;
        Material skyMat = new Material(Shader.Find("CG/Final_SkyAdditive"));
        skyMat.SetTexture("_MainTex", rt);
        skyMat.SetFloat("_Intensity", skyIntensity);
        MeshRenderer mr = sky.GetComponent<MeshRenderer>();
        mr.material = skyMat;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    // 별 하나 = 사각형 하나 (정점 4개). 텍스처가 2:1이라 가로를 절반으로 해서 정사각형으로 보이게 함
    void Quad(Vector2 c, float size)
    {
        float sx = size * 0.5f, sy = size;
        GL.Vertex3(c.x - sx, c.y - sy, 0);
        GL.Vertex3(c.x - sx, c.y + sy, 0);
        GL.Vertex3(c.x + sx, c.y + sy, 0);
        GL.Vertex3(c.x + sx, c.y - sy, 0);
    }

    // 북두칠성 모양 좌표 → 텍스처 좌표
    Vector2 D(int i)
    {
        Vector2 s = dipperShape[i];
        return new Vector2(dipperCenter.x + s.x * dipperScale * 0.5f, dipperCenter.y + s.y * dipperScale);
    }

    void LateUpdate()
    {
        if (rt == null) return;

        // 하늘 돔은 카메라 위치를 따라감 (방향은 이 오브젝트의 회전을 따름 → 북두칠성 위치를 돌릴 수 있음)
        Camera cam = Camera.main;
        if (cam != null) sky.transform.position = cam.transform.position;
        sky.transform.rotation = transform.rotation;

        RenderTexture prev = RenderTexture.active;
        RenderTexture.active = rt;
        GL.Clear(true, true, Color.black);     // 검정 = 하늘에서 투명하게 보임
        GL.PushMatrix();
        GL.LoadOrtho();                         // 좌표 (0,0)~(1,1)이 텍스처 전체
        glMat.SetPass(0);

        // 1) 별: GL.QUADS
        GL.Begin(GL.QUADS);
        for (int i = 0; i < bgStars.Length; i++)
        {
            float twinkle = 0.6f + 0.4f * Mathf.Sin(Time.time * 2f + i * 1.7f);   // 별마다 다른 박자로 반짝임
            GL.Color(starColor * (0.4f + 0.6f * twinkle));
            Quad(bgStars[i], bgStarSize * twinkle);
        }
        for (int i = 0; i < milky.Length; i++)
        {
            float twinkle = 0.7f + 0.3f * Mathf.Sin(Time.time * 1.5f + i * 2.3f);
            GL.Color(milkyColor * (0.15f + 0.2f * twinkle));      // 은하수는 어둡고 작게
            Quad(milky[i], bgStarSize * 0.6f);
        }
        GL.Color(starColor);
        for (int i = 0; i < dipperShape.Length; i++)
            Quad(D(i), dipperStarSize * (0.85f + 0.15f * Mathf.Sin(Time.time * 1.3f + i)));
        GL.End();

        // 2) 별자리 선: GL.LINES (정점 2개씩 선 하나)
        if (showLines)
        {
        GL.Begin(GL.LINES);
        GL.Color(lineColor * 0.12f);                            // 선은 아주 은은하게
        for (int i = 0; i < links.Length; i += 2)
        {
            Vector2 a = D(links[i]), b = D(links[i + 1]);
            GL.Vertex3(a.x, a.y, 0);
            GL.Vertex3(b.x, b.y, 0);
        }
        GL.End();
        }

        GL.PopMatrix();
        RenderTexture.active = prev;
    }

    void OnDestroy()
    {
        if (rt != null) rt.Release();
        if (sky != null) Destroy(sky);
    }
}
