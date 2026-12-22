using UnityEngine;
using BoardUI;

[CreateAssetMenu(fileName = "KnoweledgeNode", menuName = "BoardUI/Object Knoweledge Node", order = 0)]
public class ObjectKnoweledgeNode : KnoweledgeNode
{
    public string localizedDescription;
    public ObjectStat[] objectStats;

    [System.Serializable]
    public struct ObjectStat
    {
        public string localizedName;
        public KnoweldegeLayedString knoweldegeLayedString;
    }
}

[System.Serializable]
public struct KnoweldegeLayedString
{
    public string[] layedStrings;

    public string Get() => layedStrings[0];
}
