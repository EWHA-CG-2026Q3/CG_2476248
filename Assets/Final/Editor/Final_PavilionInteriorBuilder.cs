using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.ProBuilder;
using UnityEngine.ProBuilder.MeshOperations;

// 메뉴: CG > Final > 정자 안 꾸미기
//  B 액자 + C 소원 쓰는 테이블 (Final_PavilionInterior)
//  D 방석 2개: ProBuilder 납작한 상자의 윗면 모서리를 Bevel(깎기)해 둥글게
public static class Final_PavilionInteriorBuilder
{
    [MenuItem("CG/Final/정자 안 꾸미기")]
    static void Build()
    {
        foreach (string n in new[] { "Final_PavilionInterior", "Final_Cushion_L", "Final_Cushion_R" })
        {
            GameObject o = GameObject.Find(n);
            if (o != null) Undo.DestroyObjectImmediate(o);
        }

        GameObject go = new GameObject("Final_PavilionInterior");
        Undo.RegisterCreatedObjectUndo(go, "정자 안 꾸미기");
        Final_PavilionInterior pi = go.AddComponent<Final_PavilionInterior>();
        pi.frameMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Final/Mat_Final_Wood_c.mat");
        pi.tabletMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Final/Mat_Final_WishWood.mat");
        pi.enabled = false; pi.enabled = true;

        Material cushion = AssetDatabase.LoadAssetAtPath<Material>("Assets/Final/Mat_Final_Cushion.mat");
        if (cushion == null)
        {
            cushion = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            cushion.SetColor("_BaseColor", new Color(0.48f, 0.12f, 0.12f));   // 7A1E1E 짙은 붉은색 천
            cushion.SetFloat("_Smoothness", 0.15f);
            AssetDatabase.CreateAsset(cushion, "Assets/Final/Mat_Final_Cushion.mat");
        }
        MakeCushion("Final_Cushion_L", new Vector3(-1.25f, 0.86f, 2.2f), cushion);
        MakeCushion("Final_Cushion_R", new Vector3(0.65f, 0.86f, 2.2f), cushion);

        Selection.activeGameObject = go;
        EditorSceneManager.MarkSceneDirty(go.scene);
    }

    static void MakeCushion(string name, Vector3 at, Material m)
    {
        float w = 0.28f, h = 0.08f;
        Vector3[] p = {
            new Vector3(-w, 0, -w), new Vector3(w, 0, -w), new Vector3(w, 0, w), new Vector3(-w, 0, w),
            new Vector3(-w, h, -w), new Vector3(w, h, -w), new Vector3(w, h, w), new Vector3(-w, h, w) };
        var pos = new System.Collections.Generic.List<Vector3>();
        var faces = new System.Collections.Generic.List<Face>();
        void Quad(int a, int b, int c, int d, Vector3 n)
        {
            Vector3 A = p[a], B = p[b], C = p[c], D = p[d];
            if (Vector3.Dot(Vector3.Cross(B - A, C - A), n) < 0) { Vector3 t = B; B = D; D = t; }
            int i = pos.Count; pos.Add(A); pos.Add(B); pos.Add(C); pos.Add(D);
            faces.Add(new Face(new[] { i, i + 1, i + 2, i, i + 2, i + 3 }));
        }
        Quad(4, 5, 6, 7, Vector3.up); Quad(0, 1, 2, 3, Vector3.down);
        Quad(0, 1, 5, 4, Vector3.back); Quad(3, 2, 6, 7, Vector3.forward);
        Quad(0, 3, 7, 4, Vector3.left); Quad(1, 2, 6, 5, Vector3.right);

        ProBuilderMesh pb = ProBuilderMesh.Create(pos, faces);
        pb.gameObject.name = name;
        try { Bevel.BevelEdges(pb, pb.faces[0].edges.ToList(), 0.04f); }   // 윗면 네 모서리를 깎아 푹신한 모양
        catch (System.Exception e) { Debug.LogWarning("방석 Bevel 실패: " + e.Message); }
        pb.GetComponent<MeshRenderer>().sharedMaterial = m;
        pb.ToMesh();
        pb.Refresh();
        pb.transform.position = at;
        Undo.RegisterCreatedObjectUndo(pb.gameObject, "정자 안 꾸미기");

    }
}
