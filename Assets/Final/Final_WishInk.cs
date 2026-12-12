using System.Collections.Generic;
using UnityEngine;

// 소원패 앞면에 붓글씨 느낌의 먹 획을 그린 텍스처 (② 래스터화: S06 소프트웨어 래스터라이저 활용)
//  - 나무 바탕: 픽셀마다 결 무늬(sin) + 정점 색을 보간한 삼각형으로 옹이 얼룩
//  - 먹 획: 세로쓰기로 글자 2~4개, 글자마다 짧은 획 2~4개. 획 하나 = 양 끝이 뾰족한 육각형(삼각형 4개)
//  - 삼각형 채우기: 감싸는 상자 안 픽셀만 무게중심좌표로 안쪽 판정 + 정점 색 보간 (Final_PavilionInterior와 같은 방식)
public static class Final_WishInk
{
    static readonly Dictionary<int, Material> cache = new Dictionary<int, Material>();
    const int W = 96, H = 140;

    // 같은 variant면 같은 재질을 돌려줌 (variant < 0 이면 글씨 없는 빈 소원패)
    public static Material Get(int variant)
    {
        if (cache.TryGetValue(variant, out Material m) && m != null) return m;
        Texture2D t = Draw(variant);
        m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { hideFlags = HideFlags.DontSave };
        m.SetTexture("_BaseMap", t);
        m.SetFloat("_Smoothness", 0.25f);
        cache[variant] = m;
        return m;
    }

    static Texture2D tex;

    static Texture2D Draw(int variant)
    {
        tex = new Texture2D(W, H) { hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        Random.State old = Random.state;
        Random.InitState(1000 + variant);

        // 나무 바탕 + 결
        Color wood = new Color(0.80f, 0.62f, 0.42f);
        for (int x = 0; x < W; x++)
            for (int y = 0; y < H; y++)
            {
                float g = 0.92f + 0.06f * Mathf.Sin(x * 0.55f + Mathf.Sin(y * 0.07f) * 3f) + 0.03f * Mathf.Sin(x * 1.7f);
                tex.SetPixel(x, y, wood * g);
            }
        // 테두리를 살짝 어둡게 (사각형 = 삼각형 2개, 바깥 정점이 어두움)
        Color edge = wood * 0.7f; edge.a = 1;

        if (variant >= 0)
        {
            // 세로쓰기: 위(소원패 지붕 아래)에서 아래로 글자 2~4개
            int chars = Random.Range(2, 5);
            float top = H * 0.70f, bottom = H * 0.14f;
            float cell = (top - bottom) / chars;
            float size = Mathf.Min(cell * 0.85f, W * 0.34f);
            for (int c = 0; c < chars; c++)
            {
                Vector2 center = new Vector2(W * 0.5f, top - cell * (c + 0.5f));
                int strokes = Random.Range(2, 5);
                for (int s = 0; s < strokes; s++)
                {
                    // 획 종류: 가로, 세로, 삐침
                    int kind = Random.Range(0, 3);
                    Vector2 a, b;
                    Vector2 jitter = new Vector2(Random.Range(-0.25f, 0.25f), Random.Range(-0.25f, 0.25f)) * size;
                    if (kind == 0) { a = new Vector2(-0.4f, 0f); b = new Vector2(0.4f, 0.05f); }
                    else if (kind == 1) { a = new Vector2(0f, 0.4f); b = new Vector2(0.02f, -0.4f); }
                    else { a = new Vector2(0.25f, 0.35f); b = new Vector2(-0.3f, -0.35f); }
                    float len = Random.Range(0.6f, 1f);
                    Stroke(center + jitter * 0.6f + a * size * len, center + jitter * 0.6f + b * size * len, Random.Range(2.2f, 3.6f));
                }
            }
        }
        Random.state = old;
        tex.Apply();
        return tex;
    }

    // 양 끝이 뾰족하고 가운데가 두꺼운 붓 획: 점 6개 → 삼각형 4개
    static void Stroke(Vector2 a, Vector2 b, float thick)
    {
        Vector2 d = (b - a).normalized, n = new Vector2(-d.y, d.x);
        Vector2 m1 = Vector2.Lerp(a, b, 0.25f), m2 = Vector2.Lerp(a, b, 0.7f);
        Color ink = new Color(0.06f, 0.04f, 0.04f), inkLight = new Color(0.22f, 0.15f, 0.12f);
        Vector2 m1u = m1 + n * thick, m1d = m1 - n * thick, m2u = m2 + n * thick * 0.8f, m2d = m2 - n * thick * 0.8f;
        Tri(a, m1u, m1d, inkLight, ink, ink);
        Tri(m1u, m2u, m2d, ink, ink, ink);
        Tri(m1u, m2d, m1d, ink, ink, ink);
        Tri(m2u, b, m2d, ink, inkLight, ink);
    }

    static void Tri(Vector2 a, Vector2 b, Vector2 c, Color ca, Color cb, Color cc)
    {
        float denom = a.x * (b.y - c.y) + b.x * (c.y - a.y) + c.x * (a.y - b.y);
        if (Mathf.Abs(denom) < 1e-6f) return;
        int x0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.x, Mathf.Min(b.x, c.x))));
        int x1 = Mathf.Min(W - 1, Mathf.CeilToInt(Mathf.Max(a.x, Mathf.Max(b.x, c.x))));
        int y0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.y, Mathf.Min(b.y, c.y))));
        int y1 = Mathf.Min(H - 1, Mathf.CeilToInt(Mathf.Max(a.y, Mathf.Max(b.y, c.y))));
        for (int x = x0; x <= x1; x++)
            for (int y = y0; y <= y1; y++)
            {
                Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                float w1 = (p.x * (b.y - c.y) + b.x * (c.y - p.y) + c.x * (p.y - b.y)) / denom;
                float w2 = (a.x * (p.y - c.y) + p.x * (c.y - a.y) + c.x * (a.y - p.y)) / denom;
                float w3 = 1f - w1 - w2;
                if (w1 >= 0f && w2 >= 0f && w3 >= 0f) tex.SetPixel(x, y, w1 * ca + w2 * cb + w3 * cc);
            }
    }
}
