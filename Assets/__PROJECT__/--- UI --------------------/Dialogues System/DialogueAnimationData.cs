using UnityEngine;

[CreateAssetMenu(fileName = "DialogueAnimationData", menuName = "Dialogues/DialogueAnimationData", order = 0)]
public class DialogueAnimationData : ScriptableObject 
{
    [SerializeField] private bool affectDialogueCanvasGroup;
    [SerializeField] private float targetAlpha_DCG;
    [SerializeField] private float animationTime_DCG;
    [Space()]
    [SerializeField] private bool affectBackgroundDarkerer;
    [SerializeField] private Color targetColor_BGD;
    [SerializeField] private float animationTime_BGD;
    [Space()]    
    [SerializeField] private bool affectBackgroundGradient;
    [SerializeField] private Gradient colorProgression_BGG;
    [SerializeField] private float animationTime_BGG;
    [SerializeField] private bool loop_BGG;
    [Space()]
    [SerializeField] private bool affectTopChromaticDarkerer;    
    [SerializeField] private Color targetColor_TCD;
    [SerializeField] private float targetChromaticStrength_TCD;
    [SerializeField] private float animationTime_TCD;
    [Space()]
    [SerializeField] private bool affectTopCanvasGroup;    
    [SerializeField] private float targetAlpha_TCG;
    [SerializeField] private float animationTime_TCG;

    public bool AffectBackgroundDarkerer => affectBackgroundDarkerer;
    public Color TargetColorBGD => targetColor_BGD;
    public float AnimationTimeBGD => animationTime_BGD;

    public bool AffectBackgroundGradient => affectBackgroundGradient;
    public Gradient ColorProgressionBGG => colorProgression_BGG;
    public float AnimationTimeBGG => animationTime_BGG;
    public bool LoopBGG => loop_BGG;

    public bool AffectTopChromaticDarkerer => affectTopChromaticDarkerer;
    public Color TargetColorTCD => targetColor_TCD;
    public float TargetChromaticStrengthTCD => targetChromaticStrength_TCD;
    public float AnimationTimeTCD => animationTime_TCD;

    public bool AffectTopCanvasGroup => affectTopCanvasGroup;
    public float TargetAlphaTCG => targetAlpha_TCG;
    public float AnimationTimeTCG => animationTime_TCG;

    public bool AffectDialogueCanvasGroup => affectDialogueCanvasGroup;
    public float TargetAlphaDCG => targetAlpha_DCG;
    public float AnimationTimeDCG => animationTime_DCG;
}
