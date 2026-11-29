// S23 과제 ④용 에디터 도구: Pavilion_Roof 자리에 bilinear patch 캐노피의 "뼈대"를 만들어 줍니다.
// 사용법: 상단 메뉴 CG → S23 → 지붕 자리에 캐노피 만들기
// 하는 일:
//   1. Pavilion_Roof의 크기(경계 상자)를 읽음
//   2. MyCanopy 오브젝트에 교수님 S23_BilinearPatch_Finish + Mesh Renderer를 붙임
//   3. 지붕 네 모서리 위치에 Corner00~11을 만들어 연결
//      - Corner00, Corner11(대각선)은 높게, Corner10, Corner01은 낮게 → 말안장 모양(차양 천) 곡면
//   4. 양면이 보이는 캐노피 재질(Mat_S23_Canopy, Render Face: Both)을 S23 폴더에 만들어 입힘
//   5. 원래 Pavilion_Roof는 끔
// 모양은 Corner들의 Position(특히 Y)을 직접 바꿔 가며 다듬으세요. 교수님 스크립트가 바로 다시 계산합니다.
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class S23_CanopyBuilder
{
    const string MatPath = "Assets/S23/Mat_S23_Canopy.mat";

    [MenuItem("CG/S23/지붕 자리에 캐노피 만들기")]
    static void Build()
    {
        GameObject roof = FindInScene("Pavilion_Roof");
        if (roof == null)
        {
            EditorUtility.DisplayDialog("캐노피 만들기", "씬에서 Pavilion_Roof를 찾지 못했습니다.", "확인");
            return;
        }
        Renderer[] rs = roof.GetComponentsInChildren<Renderer>(true);
        if (rs.Length == 0)
        {
            EditorUtility.DisplayDialog("캐노피 만들기", "Pavilion_Roof에 보이는 메시가 없습니다.", "확인");
            return;
        }
        Bounds b = rs[0].bounds;
        foreach (Renderer r in rs) b.Encapsulate(r.bounds);

        // 1. 캐노피 오브젝트 (위치 = 지붕 아랫면 높이의 가운데)
        GameObject canopy = new GameObject(GameObjectUtility.GetUniqueNameForSibling(null, "MyCanopy"));
        canopy.transform.position = new Vector3(b.center.x, b.min.y, b.center.z);
        canopy.AddComponent<MeshFilter>();
        MeshRenderer mr = canopy.AddComponent<MeshRenderer>();

        // 2. 코너 4개 (Corners 아래 자식으로)
        GameObject cornersRoot = new GameObject("Corners");
        cornersRoot.transform.SetParent(canopy.transform, false);

        float ex = b.extents.x + 0.15f;                       // 처마가 기둥보다 살짝 밖으로 나오게
        float ez = b.extents.z + 0.15f;
        float high = Mathf.Clamp(b.size.y, 0.4f, 1.0f);     // 높은 두 모서리
        float low = 0f;                                      // 낮은 두 모서리 (지붕 아랫면 높이)

        Transform c00 = MakeCorner("Corner00", cornersRoot.transform, new Vector3(-ex, high, -ez)); // u=0, v=0 (높음)
        Transform c10 = MakeCorner("Corner10", cornersRoot.transform, new Vector3(ex, low, -ez));   // u=1, v=0 (낮음)
        Transform c01 = MakeCorner("Corner01", cornersRoot.transform, new Vector3(-ex, low, ez));   // u=0, v=1 (낮음)
        Transform c11 = MakeCorner("Corner11", cornersRoot.transform, new Vector3(ex, high, ez));   // u=1, v=1 (높음)

        // 3. 교수님 bilinear patch 스크립트 연결
        S23_BilinearPatch_Finish patch = canopy.AddComponent<S23_BilinearPatch_Finish>();
        patch.corner00 = c00;
        patch.corner10 = c10;
        patch.corner01 = c01;
        patch.corner11 = c11;
        patch.uSegments = 12;
        patch.vSegments = 12;

        // 4. 양면 재질
        mr.sharedMaterial = GetOrCreateCanopyMaterial();

        Undo.RegisterCreatedObjectUndo(canopy, "캐노피 만들기");

        // 5. 원래 지붕 끄기
        Undo.RecordObject(roof, "기존 지붕 끄기");
        roof.SetActive(false);

        Selection.activeGameObject = canopy;
        EditorSceneManager.MarkSceneDirty(canopy.scene);
        SceneView.RepaintAll();
    }

    static Transform MakeCorner(string name, Transform parent, Vector3 localPos)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        return go.transform;
    }

    static Material GetOrCreateCanopyMaterial()
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(MatPath);
        if (mat != null) return mat;

        Shader lit = Shader.Find("Universal Render Pipeline/Lit");
        mat = new Material(lit != null ? lit : Shader.Find("Standard"));
        mat.SetColor("_BaseColor", new Color(0.93f, 0.88f, 0.78f)); // 크림색 천
        mat.SetFloat("_Smoothness", 0.15f);
        mat.SetFloat("_Cull", 0f);                                  // Render Face: Both (위·아래 모두 보이게)
        AssetDatabase.CreateAsset(mat, MatPath);
        AssetDatabase.SaveAssets();
        return mat;
    }

    static GameObject FindInScene(string name)
    {
        foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t.gameObject;
        return null;
    }
}
