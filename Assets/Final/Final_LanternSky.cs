using System.Collections.Generic;
using UnityEngine;

// [기말] 하늘 가득 풍등 (④ 변환 — 중간의 Mid_LanternFloat를 기말용으로 바꿈)
//  - 중간: 시작 위치에서 maxRise만큼 오르면 처음 자리로 "뿅" 돌아감 → 낮은 곳에서 시작하고 금방 되돌아와 어색함
//  - 기말: 처음부터 높이를 고루 흩어 하늘이 가득 차 있고, 풍등은 각자 다른 속도로 끝없이 올라감
//          풍등 하나가 정자 지붕보다 높아지면(nextY) 정자 계단 위 높이(spawnY)에서 새 풍등 하나가 출발
//          아주 높이(topY) 올라간 풍등은 점점 작아지며 사라짐 → 전체 수가 늘 비슷하게 유지됨
//  - 매 프레임: 위로 이동 + sin 두 개를 겹친 바람 흔들림 + y축 회전. 불씨와 빛은 풍등의 자식이라 함께 움직임 (부모 행렬 × 자식 행렬)
// 사용: Hierarchy의 Lanterns(풍등들의 부모)에 붙임. 원래 Mid_LanternFloat는 Play 중에만 꺼 둠
public class Final_LanternSky : MonoBehaviour
{
    public int count = 28;                          // 처음 풍등 수 (모자라면 첫 풍등을 복제해 채움)
    public Vector3 center = new Vector3(-0.2f, 0f, 0.1f);
    public Vector2 radius = new Vector2(4f, 22f);   // 중심에서 떨어진 거리 범위
    public float lowRadius = 7f;                    // 정자 높이보다 낮을 때는 정자와 겹치지 않게 이만큼 이상 떨어짐
    public float spawnY = 1.0f;                     // 새 풍등이 출발하는 높이 (정자 계단 위 마루 높이)
    public float nextY = 5f;                        // 이 높이(정자 지붕 위)를 넘으면 새 풍등이 하나 출발
    public float topY = 40f;                        // 이 높이에서 사라짐
    public float fadeBand = 6f;                     // 맨 위 이 구간에서 점점 작아짐
    public Vector2 riseSpeed = new Vector2(0.3f, 0.6f);

    public float lightMaxY = 12f;                   // 이보다 높은 풍등은 빛(Point Light)을 끔 (멀어서 주변을 비추지 못하고, 빛이 너무 많으면 깜빡임)

    class L { public Transform t; public Vector3 basePos; public float speed, phase, spin; public bool passed; public Light[] lights; }
    readonly List<L> list = new List<L>();
    readonly Stack<Transform> pool = new Stack<Transform>();   // 다 올라간 풍등을 꺼 두었다가 다시 씀
    Transform template;
    Vector3 scale;

    void Start()
    {
        var kids = new List<Transform>();
        foreach (Transform c in transform) kids.Add(c);
        if (kids.Count == 0) return;
        scale = kids[0].localScale;
        template = Instantiate(kids[0], transform);   // 복제용 원본 (숨김)
        template.name = "_SkyTemplate";
        template.gameObject.SetActive(false);
        while (kids.Count < count) kids.Add(Clone());
        foreach (Transform k in kids)
        {
            MonoBehaviour old = k.GetComponent("Mid_LanternFloat") as MonoBehaviour;
            if (old != null) old.enabled = false;
            L l = new L { t = k, lights = Prepare(k) };
            Place(l, Random.Range(spawnY, topY - fadeBand));   // 처음에는 높이를 고루 흩음
            list.Add(l);
        }
    }

    Transform Clone()
    {
        Transform n;
        if (pool.Count > 0) n = pool.Pop();
        else { n = Instantiate(template, transform); n.name = "Lantern_Sky"; }
        n.gameObject.SetActive(true);
        MonoBehaviour old = n.GetComponent("Mid_LanternFloat") as MonoBehaviour;
        if (old != null) old.enabled = false;
        n.localScale = scale;
        return n;
    }

    // 풍등 빛은 그림자를 끔: 움직이는 그림자 빛이 많으면 그림자 아틀라스가 매 프레임 줄었다 늘었다 하며 깜빡임
    static Light[] Prepare(Transform t)
    {
        Light[] ls = t.GetComponentsInChildren<Light>(true);
        foreach (Light lg in ls) lg.shadows = LightShadows.None;
        return ls;
    }

    void Place(L l, float y)
    {
        float minR = y < nextY ? lowRadius : radius.x;
        float a = Random.Range(0f, Mathf.PI * 2f);
        float r = Random.Range(minR, radius.y);
        l.basePos = center + new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
        l.speed = Random.Range(riseSpeed.x, riseSpeed.y);
        l.phase = Random.Range(0f, 10f);
        l.spin = Random.Range(10f, 30f) * (Random.value < 0.5f ? -1f : 1f);
        l.passed = y > nextY;
    }

    void Update()
    {
        float t = Time.time;
        for (int i = list.Count - 1; i >= 0; i--)
        {
            L l = list[i];
            if (l.t == null) { list.RemoveAt(i); continue; }
            l.basePos.y += l.speed * Time.deltaTime;

            // 정자보다 높아지면 계단 위 높이에서 새 풍등 출발
            if (!l.passed && l.basePos.y > nextY)
            {
                l.passed = true;
                Transform nt = Clone();
                L n = new L { t = nt, lights = Prepare(nt) };
                Place(n, spawnY);
                n.t.position = n.basePos;   // 같은 프레임에 바로 제자리로 (안 하면 복제 원본 자리에 한 프레임 보였다가 사라짐 = 깜빡임)
                list.Add(n);
            }
            // 아주 높이 올라가면 사라짐
            if (l.basePos.y > topY) { l.t.gameObject.SetActive(false); pool.Push(l.t); list.RemoveAt(i); continue; }

            // 바람: 서로 다른 sin 두 개를 겹쳐 같은 모양으로 반복되지 않게
            Vector3 sway = new Vector3(Mathf.Sin(t * 0.6f + l.phase) * 0.35f + Mathf.Sin(t * 1.7f + l.phase * 2f) * 0.1f, 0f,
                                       Mathf.Cos(t * 0.45f + l.phase) * 0.35f);
            l.t.position = l.basePos + sway;
            l.t.Rotate(0f, l.spin * Time.deltaTime, 0f);

            // 맨 위 구간에서만 점점 작아지며 멀어짐 (나타날 때는 처음부터 제 크기)
            float fade = Mathf.SmoothStep(0f, 1f, (topY - l.basePos.y) / fadeBand);
            l.t.localScale = scale * fade;
            bool on = l.basePos.y < lightMaxY;
            foreach (Light lg in l.lights) if (lg != null && lg.enabled != on) lg.enabled = on;
        }
    }
}
