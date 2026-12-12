using UnityEngine;

// 수면 반사용: Reflection Probe를 카메라의 "수면 기준 거울 위치"로 매 프레임 옮김
public class Final_MirrorProbe : MonoBehaviour
{
    public Transform cam;          // 따라갈 카메라 (Main Camera)
    public float waterY = -0.3f;   // 수면(Water)의 y 높이

    void LateUpdate()   // 카메라가 움직인 뒤에 실행되도록 LateUpdate 사용
    {
        if (cam == null) return;

        Vector3 p = cam.position;   // 카메라의 월드 위치
        // x, z는 그대로, y만 수면을 기준으로 뒤집음: waterY - (p.y - waterY)
        transform.position = new Vector3(p.x, 2f * waterY - p.y, p.z);
    }
}