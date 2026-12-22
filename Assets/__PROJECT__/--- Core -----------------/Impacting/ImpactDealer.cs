using UnityEngine;

public class ImpactDealer : MonoBehaviour
{
    [SerializeField] private Impact[] impacts;

    protected Impact[] Impacts => impacts;

    public ImpactResult DealImpact(IImpactReceiver receiver, in ImpactContext context)
    {
        return receiver.ReceiveImpact(context);
    }

    public static ImpactResult DealImpact(GameObject target, GameObject source, Impact[] impacts, float multiplier = 1f)
    {
        IImpactReceiver impactReceiver = target.GetComponentInParent<IImpactReceiver>();

        if (impactReceiver == null)
            return ImpactResult.none;

        Impact[] moddedImpacts = new Impact[impacts.Length];
        for (int i = 0; i < moddedImpacts.Length; i++)
        {
            moddedImpacts[i] = new Impact(impacts[i]);
            moddedImpacts[i].Amount = moddedImpacts[i].Amount * multiplier;
        }

        return impactReceiver.ReceiveImpact(new ImpactContext
        {
            Source = source,
            Instigator = source,
            Point = source.transform.position,
            Direction = (source.transform.position - target.transform.position).normalized,
            Impacts = moddedImpacts
        });
    }
}
