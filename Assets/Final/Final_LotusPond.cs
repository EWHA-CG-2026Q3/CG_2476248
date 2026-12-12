using System.Collections.Generic;
using UnityEngine;

// 석단 둘레의 물 위에 연잎 여러 장을 띄움 (S29 팁: 같은 소품도 회전과 크기를 조금씩 바꿔 반복이 덜 보이게)
[ExecuteAlways]   // 에디터에서도 연잎을 미리 보여 줌 (씬 파일에는 저장되지 않음)
public class Final_LotusPond : MonoBehaviour
{
    [Range(0, 60)] public int count = 18;
    public Vector3 center = new Vector3(-0.2f, 0f, 0.1f);  // 석단 중심
    public float minDistance = 10.5f;                      // 석단 바깥부터
    public float maxDistance = 16f;
    public float waterY = -0.8f;
    public Vector2 leafScale = new Vector2(1.5f, 3.2f);   // 연잎 크기 범위 (최소, 최대)
    public int seed = 3;
    // 카메라 경로 앞쪽에 모여 있는 연잎 무리 (중심 x, z / 반지름 / 개수)
    public Vector4[] clusters;
    static readonly Vector4[] DefaultClusters = {
        new Vector4(-4f, -22f, 2.5f, 7f),    // 경로 시작: 멀리 물 위 화면 앞쪽
        new Vector4(-9f, -13.5f, 3f, 10f),   // 연잎 구간
        new Vector4(-12f, -6f, 2.5f, 6f),    // 석단 옆
    };

    void OnEnable() { Spawn(); }
    void OnDisable() { Clear(); }

    void Clear()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            GameObject c = transform.GetChild(i).gameObject;
            if (!c.name.StartsWith("LotusLeaf_")) continue;
            if (Application.isPlaying) Destroy(c); else DestroyImmediate(c);
        }
    }

    // 놓인 연잎들 (중심 x, z, 반지름) — 새 잎이 기존 잎과 크게 겹치지 않게 검사
    readonly List<Vector3> placed = new List<Vector3>();

    // 겹침이 반지름 합의 15% 이하인 자리를 찾음 (30번 시도해도 없으면 그 잎은 놓지 않음)
    bool TryPlace(System.Func<Vector2> pick, float r, out Vector2 at)
    {
        for (int tries = 0; tries < 30; tries++)
        {
            Vector2 p = pick();
            bool ok = true;
            foreach (Vector3 q in placed)
                if (Vector2.Distance(p, new Vector2(q.x, q.y)) < (r + q.z) * 0.85f) { ok = false; break; }
            if (ok) { at = p; return true; }
        }
        at = Vector2.zero;
        return false;
    }

    void MakeLeaf(string name, Vector2 at, float scale)
    {
        GameObject leaf = new GameObject(name);
        leaf.hideFlags = HideFlags.DontSave;     // 실행할 때마다 새로 만들므로 씬에는 저장하지 않음
        leaf.transform.SetParent(transform, false);
        // 나중에 놓인 잎일수록 아주 조금 높게: 살짝 겹친 가장자리에서 위 잎이 아래 잎을 덮음
        leaf.transform.position = new Vector3(at.x, waterY + 0.02f + placed.Count * 0.004f, at.y);
        leaf.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
        leaf.transform.localScale = Vector3.one * scale;
        leaf.AddComponent<Final_LotusLeafSurface>();
        placed.Add(new Vector3(at.x, at.y, 0.6f * scale));   // 연잎 반지름 0.6 × 크기
        if (placed.Count == 1 && Application.isPlaying)   // 이름표 (L 키)
            Final_LabelUtil.Add(leaf, "[기말] ⑥ 곡면 메시: 베지어 회전 곡면 연잎", new Vector3(0, 0.8f, 0));
    }

    void Spawn()
    {
        Clear();
        placed.Clear();
        Random.InitState(seed);

        // 연잎 무리 먼저 (카메라 경로 앞쪽): 가운데 큰 잎, 바깥으로 작은 잎
        Vector4[] cs = (clusters == null || clusters.Length == 0) ? DefaultClusters : clusters;
        foreach (Vector4 c in cs)
            for (int k = 0; k < (int)c.w; k++)
            {
                float t = (float)k / Mathf.Max(1, (int)c.w - 1);
                float scale = Mathf.Lerp(leafScale.y, leafScale.x * 0.7f, t);
                float rr = Mathf.Lerp(0f, c.z, Mathf.Sqrt(t));
                if (TryPlace(() => { float a = Random.Range(0f, Mathf.PI * 2f); float r = Random.Range(0f, rr); return new Vector2(c.x + Mathf.Cos(a) * r, c.y + Mathf.Sin(a) * r); },
                             0.6f * scale, out Vector2 at))
                    MakeLeaf("LotusLeaf_C" + placed.Count, at, scale);
            }

        // 석단 둘레
        for (int i = 0; i < count; i++)
        {
            float scale = Random.Range(leafScale.x, leafScale.y);
            if (TryPlace(() => { float a = Random.Range(0f, Mathf.PI * 2f); float d = Random.Range(minDistance, maxDistance); return new Vector2(center.x + Mathf.Cos(a) * d, center.z + Mathf.Sin(a) * d); },
                         0.6f * scale, out Vector2 at))
                MakeLeaf("LotusLeaf_" + i, at, scale);
        }
    }
}
