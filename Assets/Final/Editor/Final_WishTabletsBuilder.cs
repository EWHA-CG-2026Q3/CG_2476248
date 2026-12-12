using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 메뉴: CG > Final > 소원패 만들기 — 재질 2개를 만들고 소원패 묶음과 조명을 장면에 놓음
public static class Final_WishTabletsBuilder
{
    [MenuItem("CG/Final/소원패 만들기")]
    static void Build()
    {
        Material wood = GetMat("Assets/Final/Mat_Final_WishWood.mat", m =>
        {
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/ThirdParty/IGBlocks/Pavilion/Textures/Wood_c.png"));
            m.SetColor("_BaseColor", new Color(1f, 0.85f, 0.7f));
            m.SetFloat("_Smoothness", 0.3f);
        });
        Material str = GetMat("Assets/Final/Mat_Final_WishString.mat", m =>
        {
            m.SetColor("_BaseColor", new Color(0.75f, 0.1f, 0.08f));   // 빨간 끈
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", new Color(0.4f, 0.03f, 0.02f));
        });

        GameObject old = GameObject.Find("Final_WishTablets");
        if (old != null) Undo.DestroyObjectImmediate(old);
        GameObject go = new GameObject("Final_WishTablets");
        Undo.RegisterCreatedObjectUndo(go, "소원패 만들기");
        Final_WishTablets w = go.AddComponent<Final_WishTablets>();
        w.woodMat = wood;
        w.stringMat = str;
        w.enabled = false; w.enabled = true;   // 재질을 넣은 뒤 다시 만들기

        // 소원패를 비추는 따뜻한 조명
        GameObject lg = new GameObject("WishLight");
        lg.transform.SetParent(go.transform, false);
        lg.transform.localPosition = new Vector3(-0.1f, 3.0f, -2.2f);
        Light l = lg.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = new Color(1f, 0.69f, 0.44f);   // FFB070
        l.intensity = 1.5f;
        l.range = 3.5f;
        l.shadows = LightShadows.None;

        GameObject oldTablet = GameObject.Find("WishTablet");
        if (oldTablet != null) { Undo.RecordObject(oldTablet, "소원패 만들기"); oldTablet.SetActive(false); }   // 중간의 밋밋한 소원패는 끔

        Selection.activeGameObject = go;
        EditorSceneManager.MarkSceneDirty(go.scene);
    }

    public static Material GetMat(string path, System.Action<Material> setup)
    {
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null) return m;
        m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        setup(m);
        AssetDatabase.CreateAsset(m, path);
        return m;
    }
}
