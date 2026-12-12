using UnityEngine;
using UnityEngine.Splines;
using UnityEngine.InputSystem;

// [기말] ⑥ 카메라 경로: 내 장면에 맞게 놓은 Spline(곡선) 제어점을 따라 Main Camera를 움직이며
// 요구 항목들을 차례로 보여 준다. (S22 곡선: Spline을 따라 카메라 움직이기 + 카메라가 한 점을 계속 바라보기)
//  - 위치: Spline 위의 점 (제어점 사이를 같은 시간씩 지나감)
//  - 방향: 제어점마다 정한 "바라볼 점"을 시간에 따라 부드럽게 바꿔 가며 그쪽을 바라봄
//  - P 키: 경로 재생 / 멈춤 (재생 중에는 SceneWalker 조작을 끔)
public class Final_CameraPathPlayer : MonoBehaviour
{
    public SplineContainer path;
    public Transform cam;                    // Main Camera
    public MonoBehaviour walker;             // 재생 중에 끌 SceneWalker
    public float duration = 120f;            // 전체 경로 시간 (초)
    // 제어점마다 바라볼 점 (제어점 수와 같게) — 내 장면의 요구 항목 위치
    public Vector3[] lookPoints;
    static readonly Vector3[] DefaultLooks = {
        new Vector3(-0.5f, 2.5f, 0f),    // 0 멀리 물 위: 별 하늘(GL), 수면 반사, 전체
        new Vector3(-7f, -0.8f, -9f),    // 1 연잎 곡면 메시
        new Vector3(-5f, -0.4f, -6f),    // 2 석단 코드 메시, 물때 데칼
        new Vector3(-1.3f, 1.0f, -6.9f),    // 3 계단 앞 석등
        new Vector3(1.5f, 1.8f, -3f),    // 4 소원 거치대, 풍등 날리기
        new Vector3(-0.3f, 2.3f, 4.3f),    // 5 정자 입구
        new Vector3(-0.3f, 2.2f, 4.3f),    // 6 정자 안: 래스터화 소원 그림, 소원 쓰는 테이블, 나무 셰이더(조명 2)
        new Vector3(5.5f, 1.0f, -3.5f),    // 7 정자에서 나오며 우물 쪽으로
        new Vector3(5.5f, 1.0f, -3.5f),    // 8 ProBuilder 우물
        new Vector3(0f, 8f, 0f),    // 9 하늘 풍등: 반복문 메시, 한지 셰이더(조명 1)
        new Vector3(20f, 16f, 21f),    // 10 북두칠성, 은하수
        new Vector3(0f, 3f, 0f),    // 11 전체 장면 마무리
    };
    public bool playOnStart = false;

    float time;
    bool playing;

    void Start()
    {
        if (lookPoints == null || lookPoints.Length == 0) lookPoints = (Vector3[])DefaultLooks.Clone();   // 비어 있으면 기본 바라볼 점 사용
        if (playOnStart) Play();
    }

    void Play()
    {
        playing = true;
        time = 0f;
        if (walker != null) walker.enabled = false;
    }

    void Stop()
    {
        playing = false;
        if (walker != null) walker.enabled = true;
    }

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.pKey.wasPressedThisFrame) { if (playing) Stop(); else Play(); }
        if (!playing || path == null || cam == null) return;

        time += Time.deltaTime;
        if (time >= duration) { time = duration; Apply(); Stop(); return; }
        Apply();
    }

    void Apply()
    {
        Spline s = path.Spline;
        int segments = s.Closed ? s.Count : s.Count - 1;
        float curve = Mathf.Clamp01(time / duration) * segments;           // 몇 번째 구간의 어디쯤인지
        float splineT = s.CurveToSplineT(curve);
        cam.position = (Vector3)path.EvaluatePosition(splineT);

        if (lookPoints != null && lookPoints.Length > 1)
        {
            int i = Mathf.Min(Mathf.FloorToInt(curve), lookPoints.Length - 2);
            float f = Mathf.SmoothStep(0f, 1f, curve - i);                  // 구간 안에서 부드럽게
            Vector3 look = Vector3.Lerp(lookPoints[i], lookPoints[i + 1], f);
            cam.rotation = Quaternion.LookRotation(look - cam.position, Vector3.up);
        }
    }

    // Scene 뷰에서 바라볼 점을 노란 공으로 표시
    void OnDrawGizmos()
    {
        if (lookPoints == null) return;
        Gizmos.color = Color.yellow;
        foreach (Vector3 p in lookPoints) Gizmos.DrawWireSphere(p, 0.3f);
    }
}
