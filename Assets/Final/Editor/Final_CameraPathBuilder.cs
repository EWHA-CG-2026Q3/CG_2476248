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
        Vector3[] knots = {
            new Vector3(-3f, 1.6f, -30f),   // 멀리 물 위: 별 하늘, 수면 반사, 전체 모습
            new Vector3(-13f, 0.4f, -17f),  // 물 가까이: 연잎 곡면
            new Vector3(-9.5f, 0.6f, -9f),  // 석단 모서리: 코드 메시 석단, 물때 데칼
            new Vector3(-1.3f, 1.4f, -12f), // 계단 정면: ProBuilder 석등
            new Vector3(-1.3f, 2.0f, -7.6f),// 계단 위로: 정자 나무 셰이더
            new Vector3(4.5f, 2.6f, -3f),   // 정자 옆: 풍등(반복문 메시, 한지 셰이더, 계층 변환)
            new Vector3(8f, 2.2f, 6f),      // 정자 뒤로 돌기: 풍등과 정자
            new Vector3(3f, 1.5f, 15f),     // 물 위: 북두칠성과 은하수(GL)
            new Vector3(-10f, 4f, 16f),     // 마무리: 높이 올라 전체 장면
        };
        Vector3[] looks = {
            new Vector3(-0.5f, 2.5f, 0f),
            new Vector3(-6f, -0.7f, -12f),
            new Vector3(-5f, -0.3f, -5f),
            new Vector3(-1.3f, 1.2f, -6.9f),
            new Vector3(-0.5f, 2.0f, -1f),
            new Vector3(0f, 6f, 0f),
            new Vector3(0f, 4f, 0f),
            new Vector3(20f, 16f, 21f),
            new Vector3(0f, 3f, 0f),
        };
        string[] notes = {
            "별 하늘(GL), 수면 반사, 전체",
            "연잎 곡면 메시",
            "석단 코드 메시, 물때 데칼",
            "ProBuilder 석등",
            "정자 나무 셰이더(조명 2)",
            "풍등 반복문 메시, 한지 셰이더(조명 1), 계층 변환",
            "풍등과 정자",
            "북두칠성, 은하수",
            "전체 장면 마무리",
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
                                                        