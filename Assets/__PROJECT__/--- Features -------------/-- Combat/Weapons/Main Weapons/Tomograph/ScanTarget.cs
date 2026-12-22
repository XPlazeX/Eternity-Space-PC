using UnityEngine;

public class ScanTarget : MonoBehaviour
{
    [Tooltip("Чем выше - тем быстрее сканирование")]
    [SerializeField] private float scanDensity = 1f;
    [SerializeField] private ScanKey scanKey;
    [SerializeField] private MRTScanData mrtScanData;
    [SerializeField] private GammaScanData gammaScanData;

    private float _cachedProgress;

    public float ScanDensity => scanDensity;
    public ScanKey Key => scanKey;
    public MRTScanData MRTData => mrtScanData;
    public GammaScanData GammaData => gammaScanData;
    public float CachedProgress => _cachedProgress;

    public void AddCachedProgress(float p)
    {
        _cachedProgress += p;
    }
}

public enum ScanKey
{
    MRT,
    Gamma
}

[System.Serializable]
public class MRTScanData
{
    public string localizedClass = "Элемент-Оператор";
    public string localizedOrganization = "KRAFTAN";
    public string localizedShell = "КАПС";
    public string localizedState = "Ожидает";
    public string localizedSignature = "Пьезо-";
}

[System.Serializable]
public class GammaScanData
{
    public string localizedContainment = "Объект";
    public bool isGammaSensitive = false;
    public string localizedIntegrity = "100%";
    public string localizedActivity = "Нет";
    public string localizedImprint = "По умолчанию";
}