using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Splines;
using Unity.Mathematics;

// 메뉴: CG > Final > 카메라 경로 만들기
// 내 장면(물 위의 정자 + 풍등)에 맞춘 제어점과 바라볼 점을 놓아 Spline 경로를 만든다.
// 만든 뒤에는 Scene 뷰에서 Spline 제어점을 직접 끌어 다듬을 수 있다.
public static class Final_CameraPathBuilder
{
    [MenuItem("CG/Final/카메라 경로 만들기")]
    static void Build()
    {
        // (카메라 위치, 바라볼 점, 보여 주는 항목) — 약 15초 간격
        // 카메라 위치 (약 12초 간격). 바라볼 점은 Final_CameraPathPlayer의 DefaultLooks
        Vector3[] knots = {
            new Vector3(-3f, 1.6f, -30f),   // 멀리 물 위: 별 하늘(GL), 수면 반사, 전체
            new Vector3(-13f, 0.4f, -17f),   // 연잎 곡면 메시
            new Vector3(-9.5f, 0.6f, -9f),   // 석단 코드 메시, 물때 데칼
            new Vector3(-1.3f, 1.4f, -12f),   // 계단 앞 석등
            new Vector3(0.3f, 2.3f, -6.8f),   // 소원 거치대, 풍등 날리기
            new Vector3(-1.3f, 2.3f, -3.0f),   // 정자 입구
            new Vector3(-1.3f, 2.2f, 1.2f),   // 정자 안: 래스터화 소원 그림, 소원 쓰는 테이블, 나무 셰이더(조명 2)
            new Vector3(-0.5f, 2.4f, -3.2f),   // 정자에서 나오며 우물 쪽으로
            new Vector3(3.5f, 2.2f, -7.5f),   // ProBuilder 우물
            new Vector3(8f, 3f, 4f),   // 하늘 풍등: 반복문 메시, 한지 셰이더(조명 1)
            new Vector3(3f, 1.5f, 15f),   // 북두칠성, 은하수
            new Vector3(-10f, 5f, 16f),   // 전체 장면 마무리
        };

        GameObject old = GameObject.Find("Final_CameraPath");
        if (old != null) Undo.DestroyObjectImmediate(old);

        GameObject go = new GameObject("Final_CameraPath");
        Undo.RegisterCreatedObjectUndo(go, "카메라 경로 만들기");
        SplineContainer c = go.AddComponent<SplineContainer>();
        Spline s = c.Spline;
        s.Clear();
        foreach (Vector3 k in knots) s.Add(new BezierKnot((float3)k), TangentMode.AutoSmooth);   // 제어점 사이를 부드러운 곡선으로

        Final_CameraPathPlayer p = go.AddComponent<Final_CameraPathPlayer>();
        p.path = c;
        Camera main = Camera.main;
        if (main != null) p.cam = main.transform;
        GameObject walker = GameObject.Find("SceneWalker (1)");
        if (walker != null) p.walker = walker.GetComponent("SceneWalker") as MonoBehaviour;

        Selection.activeGameObject = go;
        EditorSceneManager.MarkSceneDirty(go.scene);
    }
}
                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                         