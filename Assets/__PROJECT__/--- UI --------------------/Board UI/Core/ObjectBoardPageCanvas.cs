using System.Collections;
using BoardUI;
using UnityEngine;
using UnityEngine.UI;

public class ObjectBoardPageCanvas : BoardPageCanvas
{
    [SerializeField] private Image icon;
    [Space()]
    [SerializeField] private TypingAnimatedText titleTypingText;
    [SerializeField] private float titleTypingCharactersPerSecond = 26f;
    [SerializeField] private TypingAnimatedText descriptionTypingText;
    [SerializeField] private float descriptionTypingTextTypingCharactersPerSecond = 26f;
    [SerializeField] private float descriptionSpeedBoosterDivider = 100f;
    [SerializeField] private TypingAnimatedText statsTypingText;
    [SerializeField] private float statsTypingCharactersPerSecond = 26f;
    [Space()]
    [SerializeField] private float clearingCharactersPerSecond = 40f;
    [SerializeField] private float timeJitterForShow = 0.5f;
    [SerializeField] private float timeJitterForHide = 0.3f;

    public override IEnumerator ShowAnimation(KnoweledgeNode knoweledgeNode)
    {
        if (knoweledgeNode is not ObjectKnoweledgeNode)
        {
            Debug.LogError("Попытка отобразить KnoweledgeNode, не являющимся ObjectKnoweledgeNode.");
            yield break;
        }

        ObjectKnoweledgeNode okn = (ObjectKnoweledgeNode)knoweledgeNode;

        titleTypingText.ShowText(okn.localizedName, titleTypingCharactersPerSecond);
        float descriptionSpeed = Mathf.Max(1f, (float)okn.localizedDescription.Length / descriptionSpeedBoosterDivider);
        descriptionTypingText.ShowText(okn.localizedDescription, descriptionTypingTextTypingCharactersPerSecond * descriptionSpeed);

        string b = "";
        for (int i = 0; i < okn.objectStats.Length; i++)
        {
            b += okn.objectStats[i].localizedName + ": " + okn.objectStats[i].knoweldegeLayedString.Get() + "\n";
        }

        statsTypingText.ShowText(b, statsTypingCharactersPerSecond);

        icon.sprite = okn.icon;

        yield return new WaitForSeconds(timeJitterForShow);
    }

    public override IEnumerator HideAnimation()
    {
        titleTypingText.Clear(clearingCharactersPerSecond);
        descriptionTypingText.Clear(clearingCharactersPerSecond);
        statsTypingText.Clear(clearingCharactersPerSecond);

        yield return new WaitForSeconds(timeJitterForHide);
    }
}
