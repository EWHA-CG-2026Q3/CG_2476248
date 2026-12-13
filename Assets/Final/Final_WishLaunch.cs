using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// [기말] 심화: 풍등 날리기 (중간 소개글의 기말 계획을 다듬음)
//  정자 앞마루(지붕 없는 곳)에 소원 거치대가 있고, 소원패들이 끈으로 걸려 흔들림. 거치대 앞 마루에는 불 꺼진 접힌 풍등이 놓여 있음
//  F 키(또는 15~25초 사이 무작위):
//   1) 불 켜기: 풍등 안 불빛이 서서히 밝아지고(조명 세기, 종이 발광), 납작하던 풍등이 부풂(크기 y 0.15 → 1)
//   2) 데리러 가기: 2차 베지어 곡선으로 떠올라 거치대의 소원패 바로 앞까지 감
//   3) 들어 올리기: 소원패 끈을 풍등의 "자식"으로 옮겨 풍등 아래에 매닮 (④ 계층 변환)
//   4) 날아가기: 곧게 위로 → 매번 다른 방향·높이·속도의 3차 베지어 곡선 (⑥ 곡선) + 높이 올라갈수록 커지는 바람 흔들림
//   5) 떠난 자리에는 새 접힌 풍등이 천천히 펴지고, 빈 고리에는 새 소원패가 천천히 나타남
public class Final_WishLaunch : MonoBehaviour
{
    public Transform lanternTemplate;           // 복제할 풍등
    public Transform rack;                      // 소원 거치대
    public float beamHeight = 1.71f;            // 거치대 바닥에서 가로대(고리)까지 높이
    public float beamHalf = 0.85f;
    public int hookCount = 6;
    public Vector3 launchOffset = new Vector3(0f, 0f, -1.1f);   // 거치대 기준 접힌 풍등 자리 (바닥)
    public Material woodMat, stringMat;
    public Vector3 tabletSize = new Vector3(0.22f, 0.32f, 0.025f);
    public float stringLength = 0.3f;
    public float lanternScale = 0.7f;
    public float igniteTime = 2f, approachTime = 3f, pickTime = 1f;
    public Vector2 flightTimeRange = new Vector2(16f, 22f);
    public Vector2 autoIntervalRange = new Vector2(15f, 25f);   // (0,0)이면 F 키로만
    public int maxFlying = 3;

    class Hook { public Vector3 pos; public Transform tablet; public float refill; public float grow = 1f; }
    class Wish
    {
        public Transform lantern, tablet; public Hook hook; public float age; public Vector3 baseScale, ground, near;
        public Vector3 tabletFrom; public Light[] lights; public float[] lightBase;
        public Renderer[] papers; public Color[] glowB, glowT; public GameObject[] flames;
        public float flight, phase; public Vector3 p1, p2, p3; public bool attached, launched;
    }
    readonly List<Hook> hooks = new List<Hook>();
    readonly List<Wish> flying = new List<Wish>();
    Wish waiting;                // 마루에 놓여 기다리는 접힌 풍등
    float waitingGrow = 1f;      // 새 접힌 풍등이 펴지는 정도
    float respawnTimer = -1f;
    Mesh tabletMesh;
    float timer, nextAuto;
    MaterialPropertyBlock mpb;
    bool labeled;
    Vector3 templateScale;       // 하늘 풍등이 커지고 작아져도 처음 크기를 기준으로 씀

    void Start()
    {
        mpb = new MaterialPropertyBlock();
        if (lanternTemplate != null) templateScale = lanternTemplate.lossyScale;
        tabletMesh = Final_WishTablets.BuildTabletMesh(tabletSize);
        if (rack == null) rack = transform;
        for (int i = 0; i < hookCount; i++)
        {
            float x = Mathf.Lerp(-beamHalf, beamHalf, hookCount == 1 ? 0.5f : (float)i / (hookCount - 1));
            Hook h = new Hook { pos = rack.TransformPoint(new Vector3(x, beamHeight, 0f)) };
            h.tablet = MakeTablet(h.pos);
            hooks.Add(h);
        }
        SpawnFolded(1f);
        nextAuto = Random.Range(autoIntervalRange.x, autoIntervalRange.y);
    }

    // 끈 + 소원패 묶음. 반환하는 Transform은 끈 위쪽 끝(매단 점)
    Transform MakeTablet(Vector3 hangPoint)
    {
        GameObject hang = new GameObject("WishTablet");
        hang.transform.SetParent(transform, true);
        hang.transform.position = hangPoint;
        hang.transform.rotation = rack.rotation * Quaternion.Euler(0, Random.Range(-12f, 12f), 0);

        GameObject str = GameObject.CreatePrimitive(PrimitiveType.Cube);
        str.name = "String";
        Destroy(str.GetComponent<Collider>());
        str.transform.SetParent(hang.transform, false);
        str.transform.localPosition = new Vector3(0, -stringLength * 0.5f, 0);
        str.transform.localScale = new Vector3(0.008f, stringLength, 0.008f);
        if (stringMat != null) str.GetComponent<MeshRenderer>().sharedMaterial = stringMat;

        GameObject tab = new GameObject("Tablet");
        tab.transform.SetParent(hang.transform, false);
        tab.transform.localPosition = new Vector3(0, -stringLength, 0);
        tab.AddComponent<MeshFilter>().sharedMesh = tabletMesh;
        tab.AddComponent<MeshRenderer>().sharedMaterial = Final_WishInk.Get(Random.Range(0, 6));   // 붓글씨가 그려진 소원패
        hang.AddComponent<Final_Sway>().Init(Random.Range(0f, 10f));
        return hang.transform;
    }

    // 마루 위 접힌 풍등 (불 꺼짐, 납작함)
    void SpawnFolded(float grow)
    {
        if (lanternTemplate == null) return;
        Transform l = Instantiate(lanternTemplate, transform);
        l.name = "WishLantern";
        l.gameObject.SetActive(true);   // 원본 풍등이 하늘에서 쉬는 중(꺼짐)이어도 복제본은 켬
        Component f = l.GetComponent("Mid_LanternFloat");
        if (f != null) Destroy(f);
        Wish w = new Wish { lantern = l, phase = Random.Range(0f, 10f) };
        w.ground = rack.TransformPoint(launchOffset);
        w.baseScale = templateScale * lanternScale;
        w.lights = l.GetComponentsInChildren<Light>();
        foreach (Light lg in w.lights) lg.shadows = LightShadows.None;   // 깜빡임 방지 (그림자 아틀라스)
        w.lightBase = new float[w.lights.Length];
        for (int i = 0; i < w.lights.Length; i++) w.lightBase[i] = w.lights[i].intensity;
        var papers = new List<Renderer>(); var gb = new List<Color>(); var gt = new List<Color>();
        foreach (Renderer r in l.GetComponentsInChildren<Renderer>())
            if (r.sharedMaterial != null && r.sharedMaterial.HasProperty("_GlowBottom"))
            { papers.Add(r); gb.Add(r.sharedMaterial.GetColor("_GlowBottom")); gt.Add(r.sharedMaterial.GetColor("_GlowTop")); }
        w.papers = papers.ToArray(); w.glowB = gb.ToArray(); w.glowT = gt.ToArray();
        var flames = new List<GameObject>();
        foreach (Transform t in l.GetComponentsInChildren<Transform>()) if (t.name.StartsWith("Flame")) flames.Add(t.gameObject);
        w.flames = flames.ToArray();
        l.position = w.ground;
        l.rotation = Quaternion.Euler(0, Random.Range(0f, 360f), 0);
        // 이름표 (L 키): 거치대 앞에 놓인 접힌 풍등에 붙임 (날아갈 때 떼고, 새 접힌 풍등에 다시 붙임)
        {
            Final_LabelUtil.Add(l.gameObject, "[중간] ① 반복문 메시: 둥근 풍등", new Vector3(0, 1.3f, 0));
            Final_LabelUtil.Add(l.gameObject, "[기말] ⑤ 조명 1: 아래가 밝은 한지 풍등 셰이더", new Vector3(0, 1.75f, 0));
            Final_LabelUtil.Add(l.gameObject, "[중간] ④ 변환: 풍등 상승·회전, 소원패 매달기(부모-자식)", new Vector3(0, 2.2f, 0));
        }
        SetLit(w, 0f);
        SetShape(w, 0f, grow);
        waiting = w;
        waitingGrow = grow;
    }

    // 불빛 세기 k (0 꺼짐 ~ 1 원래 밝기): 조명, 종이 발광, 불씨
    void SetLit(Wish w, float k)
    {
        for (int i = 0; i < w.lights.Length; i++) if (w.lights[i] != null) w.lights[i].intensity = w.lightBase[i] * k;
        for (int i = 0; i < w.papers.Length; i++)
        {
            w.papers[i].GetPropertyBlock(mpb);
            mpb.SetColor("_GlowBottom", w.glowB[i] * Mathf.Lerp(0.02f, 1f, k));
            mpb.SetColor("_GlowTop", w.glowT[i] * k);
            w.papers[i].SetPropertyBlock(mpb);
        }
        foreach (GameObject fl in w.flames) if (fl != null) fl.SetActive(k > 0.05f);
    }

    // 부푼 정도 k (0 납작 ~ 1 다 부풂), 펴진 정도 grow (새로 놓일 때 0 → 1)
    void SetShape(Wish w, float k, float grow)
    {
        Vector3 s = w.baseScale * grow;
        s.y *= Mathf.Lerp(0.15f, 1f, k);
        w.lantern.localScale = s;
    }

    void Launch()
    {
        if (waiting == null || waitingGrow < 1f || flying.Count >= maxFlying) return;
        Hook h = null; float best = float.MaxValue;
        foreach (Hook k in hooks)   // 풍등에서 가장 가까운, 소원패가 다 자란 고리
        {
            if (k.tablet == null || k.grow < 1f) continue;
            float d = Vector3.Distance(k.pos, waiting.ground) + Random.Range(0f, 0.6f);
            if (d < best) { best = d; h = k; }
        }
        if (h == null) return;

        Wish w = waiting; waiting = null;
        foreach (FinalLabel fl in w.lantern.GetComponents<FinalLabel>()) Destroy(fl);   // 날아가는 풍등에서는 이름표를 뗌
        w.launched = true; w.hook = h; w.tablet = h.tablet; h.tablet = null; h.refill = 5f;
        // 소원패 바로 앞, 풍등 바닥이 고리 높이쯤 오는 자리
        w.near = h.pos + rack.TransformDirection(new Vector3(0, 0.05f, -0.6f));
        w.flight = Random.Range(flightTimeRange.x, flightTimeRange.y);
        // 매번 다른 방향: 정자 반대쪽 반원(-z 쪽) 안에서 무작위 방향, 거리, 높이
        float a = Random.Range(-80f, 80f) * Mathf.Deg2Rad;
        Vector3 dir = new Vector3(Mathf.Sin(a), 0, -Mathf.Cos(a));
        w.p1 = w.near + Vector3.up * Random.Range(2.5f, 4f);
        w.p2 = w.near + dir * Random.Range(3f, 6f) + Vector3.up * Random.Range(6f, 9f);
        w.p3 = w.near + dir * Random.Range(9f, 15f) + Vector3.up * Random.Range(14f, 22f);
        flying.Add(w);
        respawnTimer = 4f;   // 4초 뒤 새 접힌 풍등
    }

    static Vector3 Bezier2(Vector3 a, Vector3 b, Vector3 c, float t) { float s = 1 - t; return s * s * a + 2 * s * t * b + t * t * c; }
    static Vector3 Bezier3(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t)
    { float s = 1 - t; return s * s * s * a + 3 * s * s * t * b + 3 * s * t * t * c + t * t * t * d; }

    void Update()
    {
        bool key = Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame;
        if (autoIntervalRange.y > 0f)
        {
            timer += Time.deltaTime;
            if (timer >= nextAuto) { timer = 0f; nextAuto = Random.Range(autoIntervalRange.x, autoIntervalRange.y); key = true; }
        }
        if (key) Launch();

        // 새 접힌 풍등 놓기 / 펴기
        if (respawnTimer > 0f && (respawnTimer -= Time.deltaTime) <= 0f) SpawnFolded(0f);
        if (waiting != null && waitingGrow < 1f)
        {
            waitingGrow = Mathf.Min(1f, waitingGrow + Time.deltaTime / 2.5f);
            SetShape(waiting, 0f, Mathf.SmoothStep(0f, 1f, waitingGrow));
        }

        // 빈 고리에 새 소원패가 천천히 나타남
        foreach (Hook h in hooks)
        {
            if (h.tablet == null && (h.refill -= Time.deltaTime) <= 0f) { h.tablet = MakeTablet(h.pos); h.grow = 0f; }
            if (h.tablet != null && h.grow < 1f)
            {
                h.grow = Mathf.Min(1f, h.grow + Time.deltaTime / 1.5f);
                h.tablet.localScale = Vector3.one * Mathf.SmoothStep(0f, 1f, h.grow);
            }
        }

        for (int i = flying.Count - 1; i >= 0; i--)
        {
            Wish w = flying[i];
            if (w.lantern == null) { flying.RemoveAt(i); continue; }
            w.age += Time.deltaTime;
            float t1 = igniteTime, t2 = t1 + approachTime, t3 = t2 + pickTime;

            // 1) 불 켜기 + 부풀기 (제자리)
            float k = Mathf.SmoothStep(0f, 1f, w.age / igniteTime);
            SetLit(w, k);
            SetShape(w, k, 1f);

            Vector3 lp;
            if (w.age < t1) lp = w.ground;
            else if (w.age < t2)   // 2) 거치대 소원패 앞으로 (위로 볼록한 곡선)
            {
                float u = Mathf.SmoothStep(0f, 1f, (w.age - t1) / approachTime);
                Vector3 mid = new Vector3(w.ground.x, w.near.y + 0.6f, w.ground.z);
                lp = Bezier2(w.ground, mid, w.near, u);
            }
            else if (w.age < t3) lp = w.near + Vector3.up * 0.05f * Mathf.Sin((w.age - t2) * 6f);   // 3) 잠깐 머물며 들어 올림
            else                   // 4) 날아가기
            {
                float ft = (w.age - t3) / w.flight;
                float e = Mathf.SmoothStep(0f, 1f, Mathf.Min(ft, 1f));
                lp = Bezier3(w.near, w.p1, w.p2, w.p3, e);
                if (ft > 1f) lp += Vector3.up * (ft - 1f) * w.flight * 0.3f;
                float tt = Time.time;   // 바람: 높이 오를수록 커지는 흔들림
                lp += new Vector3(Mathf.Sin(tt * 0.7f + w.phase) * 0.5f + Mathf.Sin(tt * 1.9f + w.phase * 2f) * 0.15f, 0,
                                  Mathf.Cos(tt * 0.5f + w.phase) * 0.5f) * e;
                if (ft > 4f) { Destroy(w.lantern.gameObject); flying.RemoveAt(i); continue; }
            }
            w.lantern.position = lp;
            w.lantern.rotation = Quaternion.Euler(0, w.phase * 30f + Mathf.Max(0f, w.age - t1) * 15f, 0);

            // 3) 소원패 들어 올리기: 고리 → 풍등 바닥 (짧은 거리라 자연스럽게 따라옴)
            if (!w.attached && w.tablet != null && w.age >= t2)
            {
                if (w.tabletFrom == Vector3.zero) { w.tabletFrom = w.tablet.position; Destroy(w.tablet.GetComponent<Final_Sway>()); }
                float m = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((w.age - t2) / pickTime));
                w.tablet.position = Vector3.Lerp(w.tabletFrom, w.lantern.position, m);
                if (m >= 1f) { w.tablet.SetParent(w.lantern, true); w.attached = true; }
            }
            if (w.attached && w.tablet != null)
                w.tablet.localRotation = Quaternion.Euler(6f * Mathf.Sin(Time.time * 1.7f + w.phase), 0, 8f * Mathf.Sin(Time.time * 1.3f + w.phase));
        }
    }
}
