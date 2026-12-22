using UnityEngine;

namespace BoardUI
{  
    [CreateAssetMenu(fileName = "KnoweledgeNode", menuName = "BoardUI/Knoweledge Node", order = 0)]
    public class KnoweledgeNode : ScriptableObject 
    {
        public string id;
        public Sprite icon;
        public string localizedName;
        public KnoweledgeLink[] links;
    }
    
    [System.Serializable]
    public struct KnoweledgeLink
    {
        public KnoweledgeNode target;
    }
}

