// Stub tối thiểu của UnityEngine để compile code runtime ngoài Unity (chỉ dùng cho harness).
using System;

namespace UnityEngine
{
    public class Object { public string name { get; set; } public HideFlags hideFlags { get; set; } }
    [Flags] public enum HideFlags { None = 0 }
    public class ScriptableObject : Object
    {
        public static T CreateInstance<T>() where T : ScriptableObject => (T)Activator.CreateInstance(typeof(T));
    }
    public static class Mathf
    {
        public static float Pow(float f, float p) => (float)Math.Pow(f, p);
        public static float Min(float a, float b) => Math.Min(a, b);
        public static float Max(float a, float b) => Math.Max(a, b);
        public static int Max(int a, int b) => Math.Max(a, b);
        public static int Clamp(int v, int a, int b) => Math.Min(Math.Max(v, a), b);
        public static float Clamp01(float v) => Math.Min(Math.Max(v, 0f), 1f);
        public static float Abs(float v) => Math.Abs(v);
        public static bool Approximately(float a, float b) => Math.Abs(a - b) < Math.Max(1e-6f * Math.Max(Math.Abs(a), Math.Abs(b)), 1.1920929E-07f * 8f);
    }
    [AttributeUsage(AttributeTargets.Class)] public class CreateAssetMenuAttribute : Attribute { public string fileName; public string menuName; public int order; }
    [AttributeUsage(AttributeTargets.Field)] public class HeaderAttribute : Attribute { public HeaderAttribute(string h) { } }
    [AttributeUsage(AttributeTargets.Field)] public class TooltipAttribute : Attribute { public TooltipAttribute(string t) { } }
    [AttributeUsage(AttributeTargets.Field)] public class TextAreaAttribute : Attribute { public TextAreaAttribute(int a, int b) { } }
    [AttributeUsage(AttributeTargets.Field)] public class RangeAttribute : Attribute { public RangeAttribute(float a, float b) { } }
    [AttributeUsage(AttributeTargets.Field)] public class HideInInspectorAttribute : Attribute { }
}
