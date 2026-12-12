using UnityEngine;

// 거치대에 걸린 소원패가 바람에 흔들림 (매단 점 기준 회전)
public class Final_Sway : MonoBehaviour
{
    float phase; Quaternion baseRot;
    public void Init(float p) { phase = p; baseRot = transform.localRotation; }
    void Update()
    {
        transform.localRotation = baseRot * Quaternion.Euler(5f * Mathf.Sin(Time.time * 1.6f + phase), 0, 7f * Mathf.Sin(Time.time * 1.2f + phase * 1.3f));
    }
}
