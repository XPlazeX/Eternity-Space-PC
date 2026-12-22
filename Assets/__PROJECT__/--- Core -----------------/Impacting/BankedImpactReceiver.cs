using UnityEngine;
using UnityEngine.Events;

public class BankedImpactReceiver : MonoBehaviour, IImpactReceiver
{
    [SerializeField] private float bankVolume = 100f;
    [SerializeField] private float bankStartValue = 100f;
    [SerializeField] private ImpactTag reducingImpactTag = ImpactTag.Cutting;
    [SerializeField] private float reducingResistance = 0f;
    [SerializeField] private ImpactTag restoringImpactTag = ImpactTag.Repairing;
    [SerializeField] private float restoringResistance = 0f;
    [Space()]
    [SerializeField][Range(0, 1f)] private float restoringEventBorderFromZero = 0.33f;
    [SerializeField] private UnityEvent<float> onBankValueChanged;
    [SerializeField] private UnityEvent onBankEmpty;
    [SerializeField] private UnityEvent onRestoringToBorderFromZero;
    [SerializeField] private UnityEvent onBankRestored;
    [Header("Debug")]
    [SerializeField] private float currentVolume = 0f;

    private BankState _bankState;
    private float _bankValue;
    private bool _toleranted = false;

    public bool Toleranted => _toleranted;
    public BankState State => _bankState;
    public float ValueNormalized => Mathf.Clamp01(_bankValue / bankVolume);

    private void Start() {
        _bankValue = Mathf.Clamp(bankStartValue, 0, bankVolume);
        _bankState = _bankValue <= 0f
            ? BankState.Empty
            : _bankValue >= bankVolume
                ? BankState.Full
                : BankState.Processing;
        currentVolume = _bankValue;
    }

    public void SetToleranted(bool toleranted)
    {
        _toleranted = toleranted;
    }

    public ImpactResult ReceiveImpact(in ImpactContext context)
    {
        if (_toleranted) return new ImpactResult();

        ImpactResult result = new ImpactResult();
        result.Reactions = new System.Collections.Generic.List<ImpactResult.ImpactReaction>();

        for (int i = 0; i < context.Impacts.Length; i++)
        {
            if (context.Impacts[i].Tag == reducingImpactTag && context.Impacts[i].Amount > reducingResistance)
            {
                float amount = context.Impacts[i].Amount - reducingResistance;
                ReduceBankValue(amount);

                result.Reactions.Add(new ImpactResult.ImpactReaction
                {
                    Tag = context.Impacts[i].Tag,
                    Amount = context.Impacts[i].Amount
                });

                continue;
            }
            if (context.Impacts[i].Tag == restoringImpactTag && context.Impacts[i].Amount > restoringResistance)
            {
                float amount = context.Impacts[i].Amount - restoringResistance;
                IncreaseBankValue(amount);

                result.Reactions.Add(new ImpactResult.ImpactReaction
                {
                    Tag = context.Impacts[i].Tag,
                    Amount = context.Impacts[i].Amount
                });

                continue;
            }
        }

        return result;
    }

    private void ReduceBankValue(float reduce)
    {
        if (_bankValue <= 0 || reduce <= 0) return;
        
        if (_bankValue <= reduce)
        {
            _bankValue = 0f;

            onBankValueChanged?.Invoke(ValueNormalized);
            currentVolume = _bankValue;

            if (_bankState != BankState.Empty)
            {
                onBankEmpty?.Invoke();
            }
            _bankState = BankState.Empty;
        } else
        {
            _bankValue -= reduce;
            onBankValueChanged?.Invoke(ValueNormalized);
            currentVolume = _bankValue;

            if (_bankState == BankState.Full)
            {
                _bankState = BankState.Processing;
            }
        }
    }

    private void IncreaseBankValue(float increase)
    {
        if (_bankValue >= bankVolume || increase <= 0) return;
        
        _bankValue = Mathf.Clamp(_bankValue + increase, 0f, bankVolume);
        onBankValueChanged?.Invoke(ValueNormalized);
        currentVolume = _bankValue;

        if (_bankValue >= bankVolume)
        {
            if (_bankState == BankState.Empty)
            {
                onRestoringToBorderFromZero?.Invoke();
                _bankState = BankState.Processing;
            }
            if (_bankState == BankState.Processing)
            {
                onBankRestored?.Invoke();
                _bankState = BankState.Full;
            }
        } else if (_bankValue >= bankVolume * restoringEventBorderFromZero && _bankState == BankState.Empty)
        {
            onRestoringToBorderFromZero?.Invoke();
            _bankState = BankState.Processing;
        }
    }


    public enum BankState {Empty, Processing, Full}
}
