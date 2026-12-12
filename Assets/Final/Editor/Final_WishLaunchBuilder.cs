using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.ProBuilder;

// 메뉴: CG > Final > 소원 풍등 날리기 설정
//  - 정자 앞마루에 ProBuilder 소원 거치대(기둥 2개 + 가로대, 메시 하나)를 놓음
//  - Final_WishLaunch(거치대의 소원패, 풍등 날리기)와 조명을 놓음
//  - 테이블 위의 수업용 오브젝트(Coal, FireBowl, Quads)와 중간의 평면 소원패를 끔
public static class Final_WishLaunchBuilder
{
    static readonly Vector3 RackPos = new Vector3(1.5f, 0.87f, -3.0f);   // 앞마루 바닥

    [MenuItem("CG/Final/소원 풍등 날리기 설정")]
    static void Build()
    {
        Material wood = Final_WishTabletsBuilder.GetMat("Assets/Final/Mat_Final_WishWood.mat", m =>
        {
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/ThirdParty/IGBlocks/Pavilion/Textures/Wood_c.png"));
            m.SetColor("_BaseColor", new Color(1f, 0.85f, 0.7f));
            m.SetFloat("_Smoothness", 0.3f);
        });
        Material str = Final_WishTabletsBuilder.GetMat("Assets/Final/Mat_Final_WishString.mat", m =>
        {
            m.SetColor("_BaseColor", new Color(0.75f, 0.1f, 0.08f));
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", new Color(0.4f, 0.03f, 0.02f));
        });

        foreach (string n in new[] { "Final_WishTablets", "Final_WishLaunch", "Final_WishRack" })
        {
            GameObject o = GameObject.Find(n);
            if (o != null) Undo.DestroyObjectImmediate(o);
        }

        GameObject rack = BuildRack();

        GameObject go = new GameObject("Final_WishLaunch");
        Undo.RegisterCreatedObjectUndo(go, "소원 풍등 날리기 설정");
        Final_WishLaunch w = go.AddComponent<Final_WishLaunch>();
        w.woodMat = wood;
        w.stringMat = str;
        w.rack = rack.transform;
        GameObject lanterns = GameObject.Find("Lanterns");
        if (lanterns != null && lanterns.transform.childCount > 0) w.lanternTemplate = lanterns.transform.GetChild(0);

        GameObject lg = new GameObject("WishLight");   // 거치대의 소원패를 비추는 따뜻한 조명
        lg.transform.SetParent(go.transform, false);
        lg.transform.position = RackPos + new Vector3(0f, 2.3f, -0.9f);
        Light l = lg.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = new Color(1f, 0.69f, 0.44f);
        l.intensity = 1.5f;
        l.range = 3f;
        l.shadows = LightShadows.None;

        // 테이블 위 수업용 오브젝트와 중간의 평면 소원패 끄기
        var off = new HashSet<string> { "Coal", "Coal (1)", "FireBowl", "Quads", "WishTablet" };
        foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            if (t != null && off.Contains(t.name) && t.gameObject.activeSelf)
            { Undo.RecordObject(t.gameObject, "소원 풍등 날리기 설정"); t.gameObject.SetActive(false); }

        Selection.activeGameObject = go;
        EditorSceneManager.MarkSceneDirty(go.scene);
    }

    // ProBuilder 메시 하나로 만든 거치대: 기둥 2개 + 가로대 + 가로대 위 작은 지붕
    static GameObject BuildRack()
    {
        List<Vector3> pos = new List<Vector3>();
        List<Face> faces = new List<Face>();
        void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n)
        {
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), n) < 0) { Vector3 t = b; b = d; d = t; }
            int i = pos.Count; pos.Add(a); pos.Add(b); pos.Add(c); pos.Add(d);
            faces.Add(new Face(new[] { i, i + 1, i + 2, i, i + 2, i + 3 }));
        }
        void Box(Vector3 c, Vector3 s)
        {
            Vector3 h = s * 0.5f;
            Vector3 P(float x, float y, float z) => c + new Vector3(x * h.x, y * h.y, z * h.z);
            Quad(P(-1, 1, -1), P(-1, 1, 1), P(1, 1, 1), P(1, 1, -1), Vector3.up);
            Quad(P(-1, -1, -1), P(1, -1, -1), P(1, -1, 1), P(-1, -1, 1), Vector3.down);
            Quad(P(-1, -1, -1), P(-1, 1, -1), P(1, 1, -1), P(1, -1, -1), Vector3.back);
            Quad(P(-1, -1, 1), P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1), Vector3.forward);
            Quad(P(-1, -1, -1), P(-1, -1, 1), P(-1, 1, 1), P(-1, 1, -1), Vector3.left);
            Quad(P(1, -1, -1), P(1, 1, -1), P(1, 1, 1), P(1, -1, 1), Vector3.right);
        }
        Box(new Vector3(-1.0f, 0.95f, 0f), new Vector3(0.1f, 1.9f, 0.1f));    // 왼쪽 기둥
        Box(new Vector3(1.0f, 0.95f, 0f), new Vector3(0.1f, 1.9f, 0.1f));     // 오른쪽 기둥
        Box(new Vector3(0f, 1.75f, 0f), new Vector3(2.3f, 0.08f, 0.08f));     // 소원패를 거는 가로대
        // 맨 위 작은 박공지붕 (양쪽으로 기운 판 2장)
        float y0 = 1.92f, y1 = 2.12f, x = 1.3f, z0 = 0.28f;
        Quad(new Vector3(-x, y0, -z0), new Vector3(x, y0, -z0), new Vector3(x, y1, 0), new Vector3(-x, y1, 0), new Vector3(0, 1, -1));
        Quad(new Vector3(-x, y0, z0), new Vector3(-x, y1, 0), new Vector3(x, y1, 0), new Vector3(x, y0, z0), new Vector3(0, 1, 1));
        Quad(new Vector3(-x, y0, -z0), new Vector3(-x, y1, 0), new Vector3(x, y1, 0), new Vector3(x, y0, -z0), new Vector3(0, -1, 0));
        Quad(new Vector3(-x, y0, z0), new Vector3(x, y0, z0), new Vector3(x, y1, 0), new Vector3(-x, y1, 0), new Vector3(0, -1, 0));
        Box(new Vector3(0f, 1.9f, 0f), new Vector3(2.1f, 0.06f, 0.1f));       // 지붕 받침

        ProBuilderMesh pb = ProBuilderMesh.Create(pos, faces);
        pb.gameObject.name = "Final_WishRack";
        Material m = AssetDatabase.LoadAssetAtPath<Material>("Assets/Final/Mat_Final_Wood_a.mat");
        if (m != null) pb.GetComponent<MeshRenderer>().sharedMaterial = m;
        pb.ToMesh();
        pb.Refresh();
        pb.transform.position = RackPos;
        Undo.RegisterCreatedObjectUndo(pb.gameObject, "소원 풍등 날리기 설정");
        return pb.gameObject;
    }
}
