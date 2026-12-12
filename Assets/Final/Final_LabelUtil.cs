using System.Reflection;
using UnityEngine;

// Play 중에 코드로 만드는 오브젝트(접힌 풍등, 연잎, 액자)에도 S30의 FinalLabel 이름표를 붙이기 위한 도우미
public static class Final_LabelUtil
{
    static readonly FieldInfo labelField = typeof(FinalLabel).GetField("label", BindingFlags.NonPublic | BindingFlags.Instance);
    static readonly FieldInfo offsetField = typeof(FinalLabel).GetField("offset", BindingFlags.NonPublic | BindingFlags.Instance);

    public static void Add(GameObject g, string text, Vector3 offset)
    {
        if (g == null) return;
        FinalLabel l = g.AddComponent<FinalLabel>();
        labelField?.SetValue(l, text);
        offsetField?.SetValue(l, offset);
    }
}
