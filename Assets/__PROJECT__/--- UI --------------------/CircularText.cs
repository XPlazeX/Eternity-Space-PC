using TMPro;
using UnityEngine;

[ExecuteAlways]
[DisallowMultipleComponent]
[RequireComponent(typeof(TextMeshProUGUI))]
public sealed class CircularText : MonoBehaviour
{
    [Header("Circle")]
    [SerializeField] private bool radiusFromRect = true;
    [SerializeField, Min(0.001f)] private float radius = 100f;
    [SerializeField, Min(0f)] private float edgePadding;
    [SerializeField] private Vector2 centerOffset;

    [Header("Arc")]
    [SerializeField] private float centerAngle = 90f;
    [SerializeField, Range(1f, 360f)] private float maximumArc = 360f;
    [SerializeField] private bool clockwise = true;
    [SerializeField] private bool faceOutward = true;

    [Header("Long text")]
    [SerializeField] private bool shrinkToMaximumArc = true;
    [SerializeField, Range(0.01f, 1f)] private float minimumScale = 0.1f;

    private TextMeshProUGUI textComponent;

    public float Radius
    {
        get => radius;
        set
        {
            radius = Mathf.Max(0.001f, value);
            Refresh();
        }
    }

    public float CenterAngle
    {
        get => centerAngle;
        set
        {
            centerAngle = value;
            Refresh();
        }
    }

    private void OnEnable()
    {
        textComponent = GetComponent<TextMeshProUGUI>();
        textComponent.textWrappingMode = TextWrappingModes.NoWrap;
        textComponent.OnPreRenderText += BendText;
        Refresh();
    }

    private void OnDisable()
    {
        if (textComponent != null)
            textComponent.OnPreRenderText -= BendText;
    }

    private void OnValidate()
    {
        radius = Mathf.Max(0.001f, radius);
        maximumArc = Mathf.Clamp(maximumArc, 1f, 360f);
        minimumScale = Mathf.Clamp(minimumScale, 0.01f, 1f);

        if (isActiveAndEnabled)
        {
            textComponent = GetComponent<TextMeshProUGUI>();
            textComponent.textWrappingMode = TextWrappingModes.NoWrap;
            Refresh();
        }
    }

    private void OnRectTransformDimensionsChange()
    {
        if (isActiveAndEnabled)
            Refresh();
    }

    public void Refresh()
    {
        if (textComponent == null)
            textComponent = GetComponent<TextMeshProUGUI>();

        textComponent.SetVerticesDirty();
    }

    private void BendText(TMP_TextInfo textInfo)
    {
        if (textInfo.characterCount == 0)
            return;

        float circleRadius = GetRadius();
        if (circleRadius <= Mathf.Epsilon)
            return;

        if (!TryGetHorizontalBounds(textInfo, out float textStart, out float textEnd))
            return;

        float textWidth = textEnd - textStart;
        if (textWidth <= Mathf.Epsilon)
            return;

        float maximumLength = circleRadius * maximumArc * Mathf.Deg2Rad;
        float scale = shrinkToMaximumArc
            ? Mathf.Clamp(maximumLength / textWidth, minimumScale, 1f)
            : 1f;

        float textCenter = (textStart + textEnd) * 0.5f;
        float direction = clockwise ? -1f : 1f;
        Vector2 circleCenter = ((RectTransform)transform).rect.center + centerOffset;

        for (int i = 0; i < textInfo.characterCount; i++)
        {
            TMP_CharacterInfo character = textInfo.characterInfo[i];
            if (!character.isVisible)
                continue;

            float advanceCenter = (character.origin + character.xAdvance) * 0.5f;
            float distanceFromCenter = (advanceCenter - textCenter) * scale;
            float angle = centerAngle + direction * distanceFromCenter / circleRadius * Mathf.Rad2Deg;
            float angleRadians = angle * Mathf.Deg2Rad;

            Vector2 radial = new Vector2(Mathf.Cos(angleRadians), Mathf.Sin(angleRadians));
            Vector2 targetBaseline = circleCenter + radial * circleRadius;
            float rotation = angle - 90f;

            if (!clockwise)
                rotation += 180f;
            if (!faceOutward)
                rotation += 180f;

            Vector2 sourcePivot = new Vector2(advanceCenter, character.baseLine);
            int materialIndex = character.materialReferenceIndex;
            int vertexIndex = character.vertexIndex;
            Vector3[] vertices = textInfo.meshInfo[materialIndex].vertices;

            for (int vertex = 0; vertex < 4; vertex++)
            {
                Vector2 local = ((Vector2)vertices[vertexIndex + vertex] - sourcePivot) * scale;
                Vector2 curved = Rotate(local, rotation) + targetBaseline;
                vertices[vertexIndex + vertex] = new Vector3(
                    curved.x,
                    curved.y,
                    vertices[vertexIndex + vertex].z);
            }
        }
    }

    private float GetRadius()
    {
        if (!radiusFromRect)
            return radius;

        Rect rect = ((RectTransform)transform).rect;
        return Mathf.Max(0.001f, Mathf.Min(rect.width, rect.height) * 0.5f - edgePadding);
    }

    private static bool TryGetHorizontalBounds(
        TMP_TextInfo textInfo,
        out float textStart,
        out float textEnd)
    {
        textStart = float.PositiveInfinity;
        textEnd = float.NegativeInfinity;

        for (int i = 0; i < textInfo.characterCount; i++)
        {
            TMP_CharacterInfo character = textInfo.characterInfo[i];
            if (character.character == '\n' || character.character == '\r')
                continue;

            textStart = Mathf.Min(textStart, Mathf.Min(character.origin, character.xAdvance));
            textEnd = Mathf.Max(textEnd, Mathf.Max(character.origin, character.xAdvance));
        }

        return !float.IsInfinity(textStart) && !float.IsInfinity(textEnd);
    }

    private static Vector2 Rotate(Vector2 point, float angle)
    {
        float radians = angle * Mathf.Deg2Rad;
        float sin = Mathf.Sin(radians);
        float cos = Mathf.Cos(radians);

        return new Vector2(
            point.x * cos - point.y * sin,
            point.x * sin + point.y * cos);
    }
}
