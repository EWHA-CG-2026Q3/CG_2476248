using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 메뉴: CG > Final > 이름표 붙이기
// 채점 대상 오브젝트에 S30의 FinalLabel을 붙이고 "[구분] 항목 이름: 내가 만든 것" 형식으로 적음
// (Play 중에 코드로 생기는 접힌 풍등·연잎·액자는 각 스크립트가 직접 붙임)
public static class Final_LabelBuilder
{
    [MenuItem("CG/Final/이름표 붙이기")]
    static void Build()
    {
        // 다시 실행해도 겹치지 않도록: 장면의 모든 이름표와 이름표 자리를 먼저 지움
        // (같은 이름의 오브젝트가 여럿이면 하나만 지워져 이름표가 두 개 생기던 문제 수정. 예: 정자 프리팹의 Pavilion과 그 자식 Pavilion)
        foreach (FinalLabel l in Object.FindObjectsByType<FinalLabel>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (l != null) Undo.DestroyObjectImmediate(l);
        foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (t != null && t.name.StartsWith("LabelAnchor_")) Undo.DestroyObjectImmediate(t.gameObject);

        // 오브젝트: 직접 만든 것만 (테이블은 수업 S10, 정자는 외부 에셋이라 요구 항목으로 세지 않음)
        Add("Final_WishRack", "[중간] 오브젝트: 소원 거치대와 붓글씨 소원패", new Vector3(1.2f, 2.3f, 0f));
        Add("Final_StoneLantern", "[중간] 오브젝트: 석등", new Vector3(0f, 2.4f, 0f));
        AddAt("Final_Constellation", "[중간] 추가 요소: ③ GL로 그린 별 하늘·은하수·북두칠성", new Vector3(20.5f, 16f, 21.2f));
        AddAt("StoneBase", "[기말] 코드 메시: 층마다 넓어지는 팔각 석단", new Vector3(-5.2f, 0.4f, -6.9f));
        Add("Final_Well", "[기말] ProBuilder 메시: 소원 우물", new Vector3(0f, 2.7f, 0f));
        AddAt("Pavilion", "[기말] ⑤ 조명 2: 반 램버트 + 그림자 색 나무 셰이더 (정자 모델은 외부 에셋)", new Vector3(1.6f, 2.3f, 2.8f));
        AddAt("Final_CameraPath", "[기말] ⑥ 카메라 경로: 요구 항목을 차례로 지나는 Spline (P 키)", new Vector3(-5.5f, 1.8f, -12f));
        AddAt("Final_Decals", "[기말] 심화: 데칼: 석단 물가의 젖은 물때 띠", new Vector3(-0.2f, -0.4f, -10.6f));
        AddAt("Final_Volume", "[기말] 심화: 포스트프로세싱: 블룸·스플릿 토닝·비네팅·피사계 심도", new Vector3(2.4f, 5.8f, -6.4f));
        AddAt("Water", "[기말] 심화: 반사: 카메라를 수면에 뒤집은 실시간 반사 프로브", new Vector3(-8f, -0.4f, -14f));

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("이름표를 붙였습니다. Play 중 L 키로 켜고 끕니다.");
    }

    // 같은 이름이 여럿이면 가장 위(부모가 없는) 오브젝트를 고름
    static GameObject Find(string objName)
    {
        GameObject g = GameObject.Find("/" + objName);
        return g != null ? g : GameObject.Find(objName);
    }

    static void Add(string objName, string text, Vector3 offset)
    {
        GameObject g = Find(objName);
        if (g == null) { Debug.LogWarning("이름표: " + objName + " 을(를) 찾지 못함"); return; }
        FinalLabel l = Undo.AddComponent<FinalLabel>(g);
        SerializedObject so = new SerializedObject(l);
        so.FindProperty("label").stringValue = text;
        so.FindProperty("offset").vector3Value = offset;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // 실제 오브젝트에 붙이되, 이름표는 잘 보이는 세계 좌표 worldPos에 뜨도록 offset을 계산
    static void AddAt(string objName, string text, Vector3 worldPos)
    {
        GameObject g = Find(objName);
        if (g == null) { Anchor(text, worldPos); return; }
        Add(objName, text, worldPos - g.transform.position);
    }

    // 넓은 효과(반사, 포스트, GL 하늘 등)는 잘 보이는 자리에 빈 오브젝트를 두고 이름표를 붙임
    static void Anchor(string text, Vector3 pos)
    {
        GameObject a = new GameObject("LabelAnchor_" + text.Substring(0, Mathf.Min(12, text.Length)));
        Undo.RegisterCreatedObjectUndo(a, "이름표 붙이기");
        a.transform.position = pos;
        FinalLabel l = a.AddComponent<FinalLabel>();
        SerializedObject so = new SerializedObject(l);
        so.FindProperty("label").stringValue = text;
        so.FindProperty("offset").vector3Value = Vector3.zero;
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
    