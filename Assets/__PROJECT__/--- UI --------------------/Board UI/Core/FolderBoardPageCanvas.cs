using System.Collections;
using System.Collections.Generic;
using BoardUI;
using UnityEngine;

public class FolderBoardPageCanvas : BoardPageCanvas
{
    [SerializeField] private BoardPageRenderer boardPageRenderer;
    [SerializeField] private RectTransform parentTransform;
    [SerializeField] private KnoweledgeNodeBubble knoweledgeBubble;
    [Space()]
    [SerializeField] private TypingAnimatedText lotTitleTypingText;
    [SerializeField] private TypingAnimatedText littleTitleTypingText;
    [SerializeField] private float titleTypingCharactersPerSecond = 26f;
    [SerializeField] private float clearingCharactersPerSecond = 40f;
    [Space()]
    [SerializeField] private float smallOrbitRadius = 4.5f;
    [SerializeField] private int smallOrbitCap = 6;
    [SerializeField] private float midOrbitRadius = 6.8f;
    [SerializeField] private int midOrbitCap = 9;
    [SerializeField] private float bigOrbitRadius = 10.2f;
    [SerializeField] private int bigOrbitCap = 14;
    [Header("Animation")]
    [SerializeField, Min(0f)] private float animationTime = 0.5f;
    [SerializeField] private AnimationCurve movementProgression = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
    [SerializeField] private AnimationCurve alphaProgression = AnimationCurve.Linear(0f, 0f, 1f, 1f);

    private readonly List<KnoweledgeNodeBubble> spawnedBubbles = new List<KnoweledgeNodeBubble>();

    public override IEnumerator ShowAnimation(KnoweledgeNode knoweledgeNode)
    {
        if (knoweledgeNode is not FolderKnoweledgeNode)
        {
            Debug.LogError("Попытка отобразить KnoweledgeNode, не являющимся FolderKnoweledgeNode.");
            yield break;
        }

        FolderKnoweledgeNode fkn = (FolderKnoweledgeNode)knoweledgeNode;
        KnoweledgeNode[] nodes = fkn.contentKnoweledgeNodes ?? new KnoweledgeNode[0];

        ClearBubbles();

        if (parentTransform == null || knoweledgeBubble == null)
        {
            Debug.LogError("FolderBoardPageCanvas не настроен: укажите parentTransform и knoweledgeBubble.", this);
            yield break;
        }

        if (nodes.Length > smallOrbitCap + bigOrbitCap)
        {
            Debug.LogError(
                $"В папке '{fkn.name}' слишком много элементов: {nodes.Length}. " +
                $"Максимум: {smallOrbitCap + bigOrbitCap} ({smallOrbitCap} на малой и {bigOrbitCap} на большой орбите).",
                this);
            yield break;
        }

        var targets = new List<Vector3>(nodes.Length);
        if (nodes.Length <= midOrbitCap)
        {
            littleTitleTypingText.ShowText(fkn.localizedName, titleTypingCharactersPerSecond);
            lotTitleTypingText.Clear(-1f);

            CreateOrbit(nodes, 0, nodes.Length, midOrbitRadius, targets);
        }
        else
        {
            lotTitleTypingText.ShowText(fkn.localizedName, titleTypingCharactersPerSecond);
            littleTitleTypingText.Clear(-1f);

            int smallCount = Mathf.Min(smallOrbitCap, nodes.Length);
            CreateOrbit(nodes, 0, smallCount, smallOrbitRadius, targets);
            CreateOrbit(nodes, smallCount, nodes.Length - smallCount, bigOrbitRadius, targets);
        }

        float duration = Mathf.Max(0f, animationTime);
        float elapsed = 0f;
        while (elapsed < duration)
        {
            float normalizedTime = elapsed / duration;
            float movement = EvaluateCurve(movementProgression, normalizedTime);
            float alpha = EvaluateCurve(alphaProgression, normalizedTime);

            for (int i = 0; i < spawnedBubbles.Count; i++)
            {
                spawnedBubbles[i].MovingTransform.localPosition = Vector3.LerpUnclamped(Vector3.zero, targets[i], movement);
                spawnedBubbles[i].SetAlpha(Mathf.LerpUnclamped(0f, 1f, alpha));
            }

            elapsed += ESTime.uiDeltaTime;
            yield return null;
        }

        for (int i = 0; i < spawnedBubbles.Count; i++)
        {
            spawnedBubbles[i].MovingTransform.localPosition = targets[i];
            spawnedBubbles[i].SetAlpha(1f);
            spawnedBubbles[i].SetInteractable(true);
        }
    }

    public override IEnumerator HideAnimation()
    {
        lotTitleTypingText.Clear(clearingCharactersPerSecond);
        littleTitleTypingText.Clear(clearingCharactersPerSecond);
        ClearBubbles();
        yield return null;
    }

    public KnoweledgeNodeBubble CreateBubble(KnoweledgeNode knoweledgeNode)
    {
        KnoweledgeNodeBubble bubble = Instantiate(knoweledgeBubble, parentTransform);
        bubble.Setup(knoweledgeNode, () => boardPageRenderer.OpenFromBubble(knoweledgeNode, bubble));

        return bubble;
    }

    public void ReleaseBubble(KnoweledgeNodeBubble bubble)
    {
        spawnedBubbles.Remove(bubble);
    }

    private void CreateOrbit(
        KnoweledgeNode[] nodes,
        int startIndex,
        int count,
        float radius,
        List<Vector3> targets)
    {
        for (int orbitIndex = 0; orbitIndex < count; orbitIndex++)
        {
            KnoweledgeNode node = nodes[startIndex + orbitIndex];
            if (node == null)
            {
                Debug.LogWarning($"В папке пропущен пустой элемент с индексом {startIndex + orbitIndex}.", this);
                continue;
            }

            float angle = Mathf.PI * 2f * orbitIndex / count;
            Vector3 target = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * radius;
            KnoweledgeNodeBubble bubble = CreateBubble(node);
            bubble.MovingTransform.localPosition = Vector3.zero;
            bubble.SetAlpha(0f);
            bubble.SetInteractable(false);
            spawnedBubbles.Add(bubble);
            targets.Add(target);
        }
    }

    private void ClearBubbles()
    {
        foreach (KnoweledgeNodeBubble bubble in spawnedBubbles)
            if (bubble != null)
                Destroy(bubble.gameObject);

        spawnedBubbles.Clear();
    }

    private static float EvaluateCurve(AnimationCurve curve, float time)
    {
        return curve == null ? time : curve.Evaluate(time);
    }
}
