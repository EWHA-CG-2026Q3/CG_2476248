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

    void Spawn()
    {
        Clear();
        Random.InitState(seed);
        for (int i = 0; i < count; i++)
        {
            float ang = Random.Range(0f, Mathf.PI * 2f);
            float dist = Random.Range(minDistance, maxDistance);
            GameObject leaf = new GameObject("LotusLeaf_" + i);
            leaf.hideFlags = HideFlags.DontSave;     // 실행할 때마다 새로 만들므로 씬에는 저장하지 않음
            leaf.transform.SetParent(transform, false);
            leaf.transform.position = center + new Vector3(Mathf.Cos(ang) * dist, waterY + 0.02f + i * 0.002f, Mathf.Sin(ang) * dist);
            leaf.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            leaf.transform.localScale = Vector3.one * Random.Range(leafScale.x, leafScale.y);
            leaf.AddComponent<Final_LotusLeafSurface>();
        }
    }
}
