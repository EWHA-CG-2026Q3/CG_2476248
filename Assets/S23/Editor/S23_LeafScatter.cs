// S23 과제용 에디터 도구: 손으로 만든 bilinear patch 나뭇잎 하나를 덩굴(MyWallVine)을 따라 여러 장 복제해 붙입니다.
// 사용법: 직접 만든 잎 오브젝트(S23_BilinearPatch_Finish가 붙어 있고, Corner 4개가 자식)를 선택
//        → 상단 메뉴 CG → S23 → 선택한 잎을 덩굴에 붙이기
// 원리: 덩굴 Spline 위의 위치(EvaluatePosition)와 진행 방향(EvaluateTangent)을 읽어서,
//       그 자리에 잎을 복제하고 줄기에서 비스듬히 뻗어 나가도록 회전시킵니다.
//       잎의 모양 자체는 각 복제본의 S23_BilinearPatch_Finish가 네 Corner로 계산합니다.
//       실행할 때마다 배치가 달라지니, 마음에 안 들면 Ctrl+Z 후 다시 실행하세요.
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Splines;

public static class S23_LeafScatter
{
    [MenuItem("CG/S23/선택한 잎을 덩굴에 붙이기")]
    static void Scatter()
    {
        GameObject leaf = Selection.activeGameObject;
        S23_BilinearPatch_Finish patch = leaf != null ? leaf.GetComponent<S23_BilinearPatch_Finish>() : null;
        if (patch == null)
        {
            EditorUtility.DisplayDialog("잎 붙이기", "직접 만든 나뭇잎(S23_BilinearPatch_Finish가 붙은 오브젝트)을 선택한 뒤 실행하세요.", "확인");
            return;
        }
        Transform[] corners = { patch.corner00, patch.corner10, patch.corner01, patch.corner11 };
        foreach (Transform c in corners)
        {
            if (c == null || !c.IsChildOf(leaf.transform))
            {
                EditorUtility.DisplayDialog("잎 붙이기",
                    "Corner 4개가 모두 연결되어 있고, 잎 오브젝트의 '자식'이어야 복제할 수 있습니다.\nHierarchy에서 Corner들을 잎 오브젝트 위로 드래그해 넣어 주세요.", "확인");
                return;
            }
        }

        // 덩굴(MyWallVine... 안의 Stem, Branch) 찾기
        List<SplineContainer> vines = new List<SplineContainer>();
        foreach (SplineContainer sc in Object.FindObjectsByType<SplineContainer>(FindObjectsSortMode.None))
        {
            if (sc.gameObject.activeInHierarchy && sc.transform.parent != null && sc.transform.parent.name.StartsWith("MyWallVine"))
                vines.Add(sc);
        }
        if (vines.Count == 0)
        {
            EditorUtility.DisplayDialog("잎 붙이기", "씬에서 켜져 있는 MyWallVine 덩굴을 찾지 못했습니다.", "확인");
            return;
        }

        Physics.SyncTransforms();
        System.Random rnd = new System.Random(Random.Range(0, 100000));
        float R(float min, float max) => min + (max - min) * (float)rnd.NextDouble();

        GameObject parent = new GameObject(GameObjectUtility.GetUniqueNameForSibling(null, "MyVine_Leaves"));
        parent.transform.position = Vector3.zero;

        int count = 0;
        foreach (SplineContainer vine in vines)
        {
            bool isStem = vine.name == "Stem";
            float length = vine.CalculateLength();
            if (length < 0.05f) continue;

            float spacing = isStem ? 0.2f : 0.14f;   // 잎 사이 간격(미터)
            float tStart = isStem ? 0.12f : 0.1f;    // 뿌리 쪽은 비워 둠
            float tEnd = isStem ? 0.86f : 0.8f;      // 끝의 말린 덩굴손은 비워 둠
            float side = rnd.Next(2) == 0 ? -1f : 1f;
            float dist = tStart * length + R(0f, spacing);

            while (dist < tEnd * length)
            {
                float t = dist / length;
                Vector3 pos = vine.EvaluatePosition(t);
                Vector3 tan = ((Vector3)vine.EvaluateTangent(t)).normalized;
                Vector3 outward = FindOutward(pos);

                // 줄기 진행 방향을 벽면 위로 눕힌 뒤, 좌우로 번갈아 35~70도 벌리고, 벽 바깥쪽으로 살짝 들어 올림
                Vector3 along = Vector3.ProjectOnPlane(tan, outward);
                if (along.sqrMagnitude < 1e-6f) along = Vector3.up;
                along.Normalize();
                Vector3 dir = Quaternion.AngleAxis(side * R(35f, 70f), outward) * along;
                float tilt = R(15f, 35f) * Mathf.Deg2Rad;
                Vector3 leafDir = (dir * Mathf.Cos(tilt) + outward * Mathf.Sin(tilt)).normalized;

                // 잎의 로컬 +Y(밑동→끝)가 leafDir을 향하게 회전
                Quaternion rot = Quaternion.LookRotation(leafDir, outward) * Quaternion.Euler(90f, 0f, 0f);

                GameObject g = Object.Instantiate(leaf, pos + outward * 0.005f, rot, parent.transform);
                g.name = "Leaf_" + (++count);
                g.transform.localScale = leaf.transform.localScale * (R(0.7f, 1.15f) * (isStem ? 1f : 0.85f));
                g.SetActive(true);

                side = -side;
                dist += spacing * R(0.7f, 1.3f);
            }
        }

        Undo.RegisterCreatedObjectUndo(parent, "덩굴에 잎 붙이기");
        Selection.activeGameObject = parent;
        EditorSceneManager.MarkSceneDirty(parent.scene);
        Debug.Log("[S23] 잎 " + count + "장을 덩굴에 붙였습니다.");
    }

    // 덩굴 위치에서 수평 4방향으로 가까운 벽을 찾아, 벽 바깥쪽 방향을 돌려줌
    static Vector3 FindOutward(Vector3 pos)
    {
        Vector3[] dirs = { Vector3.forward, Vector3.back, Vector3.right, Vector3.left };
        float best = float.MaxValue;
        Vector3 outward = Vector3.back;
        foreach (Vector3 d in dirs)
        {
            RaycastHit[] hits = Physics.RaycastAll(pos, d, 0.35f);
            foreach (RaycastHit h in hits)
            {
                if (h.collider.GetComponentInParent<SplineContainer>() != null) continue;
                if (h.distance < best) { best = h.distance; outward = -d; }
            }
        }
        return outward;
    }
}
