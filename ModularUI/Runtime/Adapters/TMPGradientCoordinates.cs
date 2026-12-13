using TMPro;
using UnityEngine;

namespace ModularUIEffects
{
    internal static class TMPGradientCoordinates
    {
        static bool TryQuad(TMP_TextInfo info, int i, out int index)
        {
            index = 0;
            if (i < 0 || i >= info.characterCount) return false;
            var ch = info.characterInfo[i];
            if (!ch.isVisible || ch.elementType != TMP_TextElementType.Character || ch.materialReferenceIndex != 0) return false;
            index = ch.vertexIndex;
            var mesh = info.meshInfo[0];
            return index >= 0 && index + 3 < mesh.vertices.Length && index + 3 < mesh.uvs2.Length;
        }

        public static void Apply(TMP_TextInfo info, GradientMapping mapping)
        {
            if (info == null || info.materialCount == 0 || mapping == GradientMapping.EntireGraphic) return;
            for (int i = 0; i < info.characterCount; i++)
                if (TryQuad(info, i, out int v)) WriteCharacter(info, v);

            if (mapping == GradientMapping.PerWord)
            {
                for (int i = 0; i < info.wordCount; i++)
                {
                    var word = info.wordInfo[i];
                    WriteRange(info, word.firstCharacterIndex, word.lastCharacterIndex);
                }
            }
            else if (mapping == GradientMapping.PerLine)
            {
                for (int i = 0; i < info.lineCount; i++)
                {
                    var line = info.lineInfo[i];
                    WriteRange(info, line.firstCharacterIndex, line.lastCharacterIndex);
                }
            }
        }

        static void WriteCharacter(TMP_TextInfo info, int v)
        {
            var uv = info.meshInfo[0].uvs2;
            uv[v] = new Vector2(2, 2);
            uv[v + 1] = new Vector2(2, 3);
            uv[v + 2] = new Vector2(3, 3);
            uv[v + 3] = new Vector2(3, 2);
        }

        static void WriteRange(TMP_TextInfo info, int first, int last)
        {
            first = Mathf.Max(0, first);
            last = Mathf.Min(info.characterCount - 1, last);
            var mesh = info.meshInfo[0];
            var min = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
            var max = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
            bool found = false;
            for (int i = first; i <= last; i++)
            {
                if (!TryQuad(info, i, out int v)) continue;
                found = true;
                for (int j = 0; j < 4; j++)
                {
                    Vector2 point = mesh.vertices[v + j];
                    min = Vector2.Min(min, point);
                    max = Vector2.Max(max, point);
                }
            }
            if (!found) return;
            var span = max - min;
            for (int i = first; i <= last; i++)
            {
                if (!TryQuad(info, i, out int v)) continue;
                for (int j = 0; j < 4; j++)
                {
                    Vector2 point = mesh.vertices[v + j];
                    mesh.uvs2[v + j] = new Vector2(2 + Mathf.Clamp01((point.x - min.x) / Mathf.Max(.0001f, span.x)), 2 + Mathf.Clamp01((point.y - min.y) / Mathf.Max(.0001f, span.y)));
                }
            }
        }
    }
}
