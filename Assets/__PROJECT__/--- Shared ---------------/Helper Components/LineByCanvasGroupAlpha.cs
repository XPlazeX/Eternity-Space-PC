using UnityEngine;

public class LineByCanvasGroupAlpha : MonoBehaviour
{
    [SerializeField] private CanvasGroup observingGroup;
    [SerializeField] private LineRenderer[] lines;

    private float _cachedAlpha = -1f;

    private void OnValidate() {
        if (observingGroup == null)
        {
            observingGroup = GetComponent<CanvasGroup>();
        }
    }

    private void Update()
    {
        if (observingGroup == null || lines == null)
            return;

        float alpha = observingGroup.alpha;

        if (alpha == _cachedAlpha) return;

        foreach (LineRenderer line in lines)
        {
            if (line == null)
                continue;

            Gradient gradient = line.colorGradient;
            GradientAlphaKey[] alphaKeys = gradient.alphaKeys;

            for (int i = 0; i < alphaKeys.Length; i++)
                alphaKeys[i].alpha = alpha;

            gradient.SetKeys(gradient.colorKeys, alphaKeys);
            line.colorGradient = gradient;
        }

        _cachedAlpha = alpha;
    }
}
