using UnityEngine;
using UnityEngine.UI;
using BoardUI;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.EventSystems;

public class BoardPageRenderer : MonoBehaviour
{
    [Header("Board Page Canvases")]
    [SerializeField] MainBoardPageCanvas mainPageCanvas;
    [SerializeField] BoardPageCanvas mapPageCanvas;
    [SerializeField] BoardPageCanvas folderPageCanvas;
    [SerializeField] BoardPageCanvas objectPageCanvas;
    [SerializeField] BoardPageCanvas textPageCanvas;
    [SerializeField] private BoardUIDirector boardUIDirector;
    [Header("Generic Animation")]
    [SerializeField] private KnoweledgeNodeBubble knoweledgeBubblePrefab;
    [SerializeField] private float hideAnimationTime;
    [SerializeField] private float showMainAnimationTime;
    [SerializeField] private CanvasGroup navigationCanvasGroup;
    [SerializeField] private CanvasGroup contentCanvasGroup;
    [SerializeField] private AnimationCurve contentHideProgression;
    [SerializeField] private Transform navigationParentTransform;
    [SerializeField] private float bubblesMaxAngle = 45f;
    [SerializeField] private float bubblesCircleRadius = 10f;
    [SerializeField] private float bubblesFarRadius = 30f;
    [SerializeField] private AnimationCurve bubblesIncomingProgression;
    [SerializeField] private AnimationCurve bubblesOutcomingProgression;
    [SerializeField] private AnimationCurve bubblesFadeProgression;
    [Header("Debug")]
    [SerializeField] private bool debug;
    [SerializeField] private KnoweledgeNode debugNode;

    private readonly List<BubbleEntry> bubbles = new List<BubbleEntry>();
    private readonly List<PageEntry> history = new List<PageEntry>();
    private readonly List<RaycastResult> pointerHits = new List<RaycastResult>();
    private BoardPageCanvas activePageCanvas;
    private Coroutine transitionCoroutine;

    public bool IsMainPage => activePageCanvas == mainPageCanvas;
    public bool IsTransitioning => transitionCoroutine != null;

    private sealed class PageEntry
    {
        public BoardPageCanvas Canvas;
        public KnoweledgeNode Node;
    }

    private sealed class BubbleEntry
    {
        public KnoweledgeNodeBubble View;
        public Vector3 Direction;
        public bool Reusable;
        public Transform OriginalParent;
        public int OriginalSiblingIndex;
        public Vector3 OriginalLocalPosition;
        public Quaternion OriginalLocalRotation;
        public Vector3 OriginalLocalScale;
        public Vector3 OriginalMovingPosition;
        public Vector3 OriginalIconScale;
        public bool OriginalActive;
    }

    private void Awake()
    {
        if (boardUIDirector == null)
            boardUIDirector = GetComponentInParent<BoardUIDirector>();
        if (boardUIDirector == null)
            boardUIDirector = FindFirstObjectByType<BoardUIDirector>();

        DisablePages();
        if (mainPageCanvas != null)
            mainPageCanvas.Initialize(this);
    }

    private void Start()
    {
        if (debug && debugNode != null)
            OpenPage(debugNode);
        else
            OpenMainPage();
    }

    private void LateUpdate()
    {
        if (!PlayerInput.SecondaryFireDown || IsTransitioning ||
            (boardUIDirector != null && !boardUIDirector.IsInteractable))
            return;

        // Handle the cargo action and Back in one place so the same RMB
        // press cannot trigger both, regardless of EventSystem update order.
        if (!TrySecondaryBubbleAction())
            Back();
    }

    public void OpenMainPage()
    {
        if (mainPageCanvas == null || IsTransitioning)
            return;

        history.Clear();
        transitionCoroutine = StartCoroutine(TransitionTo(
            new PageEntry { Canvas = mainPageCanvas }, null, true));
    }

    public void OpenPage(KnoweledgeNode knoweledgeNode)
    {
        if (knoweledgeNode == null || transitionCoroutine != null)
            return;

        history.Clear();
        AddMainToHistory();
        transitionCoroutine = StartCoroutine(TransitionTo(
            new PageEntry { Canvas = GetPageCanvas(knoweledgeNode), Node = knoweledgeNode }, null, true));
    }

    public void Back()
    {
        if (transitionCoroutine != null || history.Count < 2)
            return;

        history.RemoveAt(history.Count - 1);
        PageEntry previousPage = history[history.Count - 1];
        transitionCoroutine = StartCoroutine(TransitionTo(previousPage, null, false));
    }

    public void OpenFromBubble(KnoweledgeNode node, KnoweledgeNodeBubble selectedBubble)
    {
        if (node == null || transitionCoroutine != null)
            return;

        transitionCoroutine = StartCoroutine(TransitionTo(
            new PageEntry { Canvas = GetPageCanvas(node), Node = node }, selectedBubble, true));
    }

    public void OpenMapFromBubble(KnoweledgeNodeBubble selectedBubble)
    {
        if (mapPageCanvas == null || IsTransitioning)
            return;

        transitionCoroutine = StartCoroutine(TransitionTo(
            new PageEntry { Canvas = mapPageCanvas }, selectedBubble, true));
    }

    public void CloseBoard()
    {
        if (boardUIDirector != null)
            boardUIDirector.Hide();
    }

    private void AddMainToHistory()
    {
        if (mainPageCanvas != null)
            history.Add(new PageEntry { Canvas = mainPageCanvas });
    }

    private bool TrySecondaryBubbleAction()
    {
        EventSystem eventSystem = EventSystem.current;
        if (eventSystem == null)
            return false;

        var pointer = new PointerEventData(eventSystem) { position = Input.mousePosition };
        pointerHits.Clear();
        eventSystem.RaycastAll(pointer, pointerHits);
        if (pointerHits.Count == 0)
            return false;

        KnoweledgeNodeBubble bubble = pointerHits[0].gameObject.GetComponentInParent<KnoweledgeNodeBubble>();
        return bubble != null && bubbles.Exists(entry => entry.View == bubble) && bubble.TrySecondaryClick();
    }

    private IEnumerator TransitionTo(PageEntry page, KnoweledgeNodeBubble selectedBubble, bool addToHistory)
    {
        SetBubblesInteractable(false);
        PrepareExternalSelectedBubble(selectedBubble);

        bool hideFinished = false;
        bool bubblesFinished = false;
        StartCoroutine(RunAndSignal(MainHideAnimation(), () => hideFinished = true));
        StartCoroutine(RunAndSignal(RemoveBubblesAnimation(selectedBubble, page.Canvas), () => bubblesFinished = true));
        yield return new WaitUntil(() => hideFinished && bubblesFinished);

        activePageCanvas = page.Canvas;

        bool showFinished = false;
        bool incomingFinished = false;
        StartCoroutine(RunAndSignal(activePageCanvas.ShowAnimation(page.Node), () => showFinished = true));
        StartCoroutine(RunAndSignal(CreateBubblesAnimation(page), () => incomingFinished = true));

        // ShowAnimation performs its initial setup (including hiding and
        // assigning animated text) before the canvas becomes visible.
        activePageCanvas.Enable();
        contentCanvasGroup.alpha = 1f;

        yield return new WaitUntil(() => showFinished && incomingFinished);

        navigationCanvasGroup.interactable = true;
        SetBubblesInteractable(true);

        if (addToHistory && (history.Count == 0 || history[history.Count - 1].Canvas != page.Canvas ||
            history[history.Count - 1].Node != page.Node))
            history.Add(page);

        transitionCoroutine = null;
    }

    private void PrepareExternalSelectedBubble(KnoweledgeNodeBubble selectedBubble)
    {
        if (selectedBubble == null || bubbles.Exists(entry => entry.View == selectedBubble))
            return;

        if (activePageCanvas is FolderBoardPageCanvas folderPage)
            folderPage.ReleaseBubble(selectedBubble);

        selectedBubble.transform.SetParent(navigationParentTransform, true);
        selectedBubble.SetInteractable(false);
    }

    private BoardPageCanvas GetPageCanvas(KnoweledgeNode node)
    {
        if (node is FolderKnoweledgeNode) return folderPageCanvas;
        if (node is ObjectKnoweledgeNode) return objectPageCanvas;
        if (node is TextKnoweledgeNode) return textPageCanvas;

        throw new System.ArgumentException($"Unsupported knowledge node type: {node.GetType().Name}", nameof(node));
    }

    private IEnumerator CreateBubblesAnimation(PageEntry page)
    {
        if (page.Canvas == mainPageCanvas)
        {
            mainPageCanvas.PrepareBubbles(bubblesMaxAngle, AddPreparedBubble);
            // Capture every original hierarchy position before reparenting any
            // prepared view; removing a sibling changes the remaining indices.
            foreach (BubbleEntry entry in bubbles)
            {
                entry.View.transform.SetParent(navigationParentTransform, true);
                entry.View.gameObject.SetActive(true);
                entry.View.MovingTransform.position = navigationParentTransform.TransformPoint(entry.Direction * bubblesFarRadius);
            }
            yield return AnimateBubbleRadius(bubblesFarRadius, bubblesCircleRadius, bubblesIncomingProgression);
            yield break;
        }

        KnoweledgeLink[] links = page.Node == null ? new KnoweledgeLink[0] : page.Node.links ?? new KnoweledgeLink[0];
        var targets = new List<KnoweledgeNode>(links.Length);
        foreach (KnoweledgeLink link in links)
            if (link.target != null)
                targets.Add(link.target);

        int rightCount = (targets.Count + 1) / 2;
        int leftCount = targets.Count / 2;
        int rightIndex = 0;
        int leftIndex = 0;

        for (int i = 0; i < targets.Count; i++)
        {
            KnoweledgeNode target = targets[i];

            bool isRight = i % 2 == 0;
            int sideIndex = isRight ? rightIndex++ : leftIndex++;
            int sideCount = isRight ? rightCount : leftCount;
            float angle = GetSectorCenterAngle(sideIndex, sideCount, bubblesMaxAngle);
            float radians = angle * Mathf.Deg2Rad;
            Vector3 direction = new Vector3((isRight ? 1f : -1f) * Mathf.Cos(radians), Mathf.Sin(radians), 0f);

            KnoweledgeNodeBubble bubble = Instantiate(knoweledgeBubblePrefab, navigationParentTransform);
            bubble.Setup(target, () => OpenFromBubble(target, bubble));
            bubble.SetInteractable(false);
            bubble.SetAlpha(0f);
            bubble.MovingTransform.localPosition = direction * bubblesFarRadius;
            bubbles.Add(new BubbleEntry { View = bubble, Direction = direction });
        }

        yield return AnimateBubbleRadius(bubblesFarRadius, bubblesCircleRadius, bubblesIncomingProgression);
    }

    private void AddPreparedBubble(KnoweledgeNodeBubble bubble, Vector3 direction)
    {
        if (bubbles.Exists(entry => entry.View == bubble))
        {
            Debug.LogError("MainPage: the same prepared bubble is assigned more than once.", bubble);
            return;
        }

        var entry = new BubbleEntry
        {
            View = bubble,
            Direction = direction,
            Reusable = true,
            OriginalParent = bubble.transform.parent,
            OriginalSiblingIndex = bubble.transform.GetSiblingIndex(),
            OriginalLocalPosition = bubble.transform.localPosition,
            OriginalLocalRotation = bubble.transform.localRotation,
            OriginalLocalScale = bubble.transform.localScale,
            OriginalMovingPosition = bubble.MovingTransform.localPosition,
            OriginalIconScale = bubble.IconSizingTransform.localScale,
            OriginalActive = bubble.gameObject.activeSelf
        };
        bubble.SetInteractable(false);
        bubble.SetAlpha(0f);
        bubbles.Add(entry);
    }

    private IEnumerator RemoveBubblesAnimation(KnoweledgeNodeBubble selectedBubble, BoardPageCanvas targetCanvas)
    {
        float duration = Mathf.Max(0f, showMainAnimationTime);
        float elapsed = 0f;
        var startPositions = new Dictionary<KnoweledgeNodeBubble, Vector3>();
        var startScales = new Dictionary<KnoweledgeNodeBubble, Vector3>();
        bool selectedBubbleIsExternal = selectedBubble != null &&
            !bubbles.Exists(entry => entry.View == selectedBubble);

        if (selectedBubbleIsExternal)
        {
            startPositions[selectedBubble] = selectedBubble.MovingTransform.position;
            startScales[selectedBubble] = selectedBubble.IconSizingTransform.localScale;
        }

        foreach (BubbleEntry entry in bubbles)
        {
            startPositions[entry.View] = entry.View.MovingTransform.position;
            startScales[entry.View] = entry.View.IconSizingTransform.localScale;
        }

        while (elapsed < duration)
        {
            float p = duration <= 0f ? 1f : elapsed / duration;
            float curveP = bubblesOutcomingProgression.Evaluate(p);
            float fadeP = bubblesFadeProgression.Evaluate(p);
            foreach (BubbleEntry entry in bubbles)
            {
                entry.View.SetAlpha(Mathf.LerpUnclamped(1f, 0f, fadeP));

                if (entry.View == selectedBubble)
                {
                    entry.View.MovingTransform.position = Vector3.LerpUnclamped(startPositions[entry.View], targetCanvas.TargetBubbleTransform.position, curveP);
                    entry.View.IconSizingTransform.localScale = Vector3.LerpUnclamped(startScales[entry.View], Vector3.one * targetCanvas.TargetBubbleIconSize, curveP);
                }
                else
                {
                    Vector3 target = navigationParentTransform.TransformPoint(entry.Direction * bubblesFarRadius);
                    entry.View.MovingTransform.position = Vector3.LerpUnclamped(startPositions[entry.View], target, curveP);
                }
            }

            if (selectedBubbleIsExternal && selectedBubble != null)
            {
                selectedBubble.SetAlpha(Mathf.LerpUnclamped(1f, 0f, fadeP));
                selectedBubble.MovingTransform.position = Vector3.LerpUnclamped(
                    startPositions[selectedBubble], targetCanvas.TargetBubbleTransform.position, curveP);
                selectedBubble.IconSizingTransform.localScale = Vector3.LerpUnclamped(
                    startScales[selectedBubble], Vector3.one * targetCanvas.TargetBubbleIconSize, curveP);
            }

            elapsed += ESTime.uiDeltaTime;
            yield return null;
        }

        // Restore siblings in their original order, including views whose
        // Inspector order differs from their order in the scene hierarchy.
        bubbles.Sort((first, second) => first.OriginalSiblingIndex.CompareTo(second.OriginalSiblingIndex));
        foreach (BubbleEntry entry in bubbles)
        {
            entry.View.SetAlpha(0f);
            if (entry.Reusable)
                RestorePreparedBubble(entry);
            else
                Destroy(entry.View.gameObject);
        }
        bubbles.Clear();

        if (selectedBubbleIsExternal && selectedBubble != null)
            Destroy(selectedBubble.gameObject);
    }

    private static void RestorePreparedBubble(BubbleEntry entry)
    {
        KnoweledgeNodeBubble bubble = entry.View;
        bubble.SetInteractable(false);
        bubble.transform.SetParent(entry.OriginalParent, false);
        bubble.transform.SetSiblingIndex(entry.OriginalSiblingIndex);
        bubble.transform.localPosition = entry.OriginalLocalPosition;
        bubble.transform.localRotation = entry.OriginalLocalRotation;
        bubble.transform.localScale = entry.OriginalLocalScale;
        bubble.MovingTransform.localPosition = entry.OriginalMovingPosition;
        bubble.IconSizingTransform.localScale = entry.OriginalIconScale;
        bubble.gameObject.SetActive(entry.OriginalActive);
    }

    private IEnumerator AnimateBubbleRadius(float from, float to, AnimationCurve curve)
    {
        float duration = Mathf.Max(0f, showMainAnimationTime);
        float elapsed = 0f;
        while (elapsed < duration)
        {
            float p = duration <= 0f ? 1f : elapsed / duration;
            float curveP = curve.Evaluate(p);
            float fadeP = bubblesFadeProgression.Evaluate(p);
            float radius = Mathf.LerpUnclamped(from, to, curveP);
            foreach (BubbleEntry entry in bubbles)
            {
                entry.View.MovingTransform.position = navigationParentTransform.TransformPoint(entry.Direction * radius);
                entry.View.SetAlpha(Mathf.LerpUnclamped(0f, 1f, fadeP));
            }
            elapsed += ESTime.uiDeltaTime;
            yield return null;
        }

        foreach (BubbleEntry entry in bubbles)
        {
            entry.View.MovingTransform.position = navigationParentTransform.TransformPoint(entry.Direction * to);
            entry.View.SetAlpha(1f);
        }
    }

    public static float GetSectorCenterAngle(int index, int count, float maxAngle)
    {
        if (count <= 1)
            return 0f;

        float segmentSize = maxAngle * 2f / count;
        return -maxAngle + segmentSize * (index + 0.5f);
    }

    private IEnumerator RunAndSignal(IEnumerator routine, System.Action onFinished)
    {
        while (routine.MoveNext())
            yield return routine.Current;

        onFinished();
    }

    private void SetBubblesInteractable(bool value)
    {
        foreach (BubbleEntry entry in bubbles)
            entry.View.SetInteractable(value);
    }

    private IEnumerator MainHideAnimation()
    {
        navigationCanvasGroup.interactable = false;
        bool pageHideFinished = activePageCanvas == null;
        if (activePageCanvas != null)
            StartCoroutine(RunAndSignal(activePageCanvas.HideAnimation(), () => pageHideFinished = true));
        float t = 0f;

        while (t < hideAnimationTime)
        {
            float p = t / hideAnimationTime;
            float hideProgress = contentHideProgression.Evaluate(p);

            contentCanvasGroup.alpha = Mathf.Lerp(1f, 0, hideProgress);

            t += ESTime.uiDeltaTime;
            yield return null;
        }

        contentCanvasGroup.alpha = 0f;
        yield return new WaitUntil(() => pageHideFinished);

        DisablePages();
    }

    private void DisablePages()
    {
        if (mainPageCanvas != null) mainPageCanvas.Disable();
        if (mapPageCanvas != null) mapPageCanvas.Disable();
        if (folderPageCanvas != null) folderPageCanvas.Disable();
        if (objectPageCanvas != null) objectPageCanvas.Disable();
        if (textPageCanvas != null) textPageCanvas.Disable();
    }
}
