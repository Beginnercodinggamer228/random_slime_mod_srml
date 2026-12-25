using System.Text;
using UnityEngine;

/*
 Why is this class needed?
 The problem is that I have a pirated version of SR1 (yes, I downloaded it - it’s a GOG release), and I had to use Wine; the issue is that it DOESN'T SAVE the SRML.log file! That’s why I’m writing everything here.

 kormaba
*/

namespace RndSlimeMod
{
    internal static class Diagnostics
    {
        public static void DumpShader(string label, Shader shader)
        {
            if (shader == null)
            {
                Debug.Log("[RndSlimeMod] " + label + ": shader not found");
                return;
            }

            StringBuilder text = new StringBuilder();
            text.Append("[RndSlimeMod] ").Append(label).Append(": shader '").Append(shader.name).Append("' properties:");
            int count = shader.GetPropertyCount();
            for (int i = 0; i < count; i++)
                text.Append("\n    ").Append(shader.GetPropertyName(i)).Append(" (").Append(shader.GetPropertyType(i)).Append(')');
            Debug.Log(text.ToString());
        }

        public static void DumpHierarchy(string label, GameObject root)
        {
            StringBuilder text = new StringBuilder();
            text.Append("[RndSlimeMod] ").Append(label).Append(" hierarchy:");
            Walk(root.transform, 0, text);
            Debug.Log(text.ToString());
        }

        private static void Walk(Transform t, int depth, StringBuilder text)
        {
            text.Append('\n').Append(' ', depth * 2 + 4).Append(t.name).Append(" [");
            foreach (Component c in t.GetComponents<Component>())
            {
                if (c == null || c is Transform) continue;
                text.Append(c.GetType().Name).Append(' ');
            }
            text.Append(']');
            for (int i = 0; i < t.childCount; i++)
                Walk(t.GetChild(i), depth + 1, text);
        }
    }
}
