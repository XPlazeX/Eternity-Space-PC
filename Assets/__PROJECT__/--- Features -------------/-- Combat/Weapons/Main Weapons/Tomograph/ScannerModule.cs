using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ScannerModule : MonoBehaviour
{
    [Header("MRT")]
    [SerializeField] private float mrtScanVolume = 100f;
    [SerializeField] private float mrtVolumePerContact = 3f;
    // [SerializeField] private string emptyDataText = "*";
    [SerializeField] private float printSpeed = 28f;
    [Space()]
    [SerializeField] private Image mrtFillProgress;
    [SerializeField] private TMP_Text mrtTextProgress;
    [SerializeField][Range(0, 1f)] private float mrtClassBorder = 0.1f;
    [SerializeField] private TypingAnimatedText mrtClassLabel;
    [SerializeField][Range(0, 1f)] private float mrtOrganizationBorder = 0.3f;
    [SerializeField] private TypingAnimatedText mrtOrganizationLabel;
    [SerializeField][Range(0, 1f)] private float mrtShellsBorder = 0.55f;
    [SerializeField] private TypingAnimatedText mrtShellLabel;
    [SerializeField][Range(0, 1f)] private float mrtStateBorder = 0.8f;
    [SerializeField] private TypingAnimatedText mrtStateLabel;
    [SerializeField][Range(0, 1f)] private float mrtSignatureBorder = 1f;
    [SerializeField] private TypingAnimatedText mrtSignatureLabel;
    [Header("Gamma")]
    [SerializeField] private float gammaScanVolume = 100f;
    [SerializeField] private float gammaVolumePerContact = 3f;
    [Space()]
    [SerializeField] private Image gammaFillProgress;
    [SerializeField] private TMP_Text gammaTextProgress;
    [SerializeField][Range(0, 1f)] private float gammaContainmentBorder = 0.1f;
    [SerializeField] private TypingAnimatedText gammaContainmentLabel;
    [SerializeField] private GameObject gammaVulnerableIndicator;
    [SerializeField] private GameObject gammaUnvulnerableIndicator;
    [SerializeField][Range(0, 1f)] private float gammaIntegrityBorder = 0.5f;
    [SerializeField] private TypingAnimatedText gammaIntegrityLabel;
    [SerializeField][Range(0, 1f)] private float gammaActivityBorder = 0.75f;
    [SerializeField] private TypingAnimatedText gammaActivityLabel;
    [SerializeField][Range(0, 1f)] private float gammaImprintBorder = 1f;
    [SerializeField] private TypingAnimatedText gammaImprintLabel;
    
    private float _lastMRTProgress;
    private float _currentMRTProgress;
    private float _lastGammaProgress;
    private float _currentGammaProgress;
    private ScanTarget _currentMRTScanTarget;
    private ScanTarget _currentGammaScanTarget;

    private void RegisterMRTScanTarget(ScanTarget scanTarget)
    {
        ClearMRTScanTarget();

        _currentMRTScanTarget = scanTarget;
        _currentMRTProgress = Mathf.Clamp(scanTarget.CachedProgress, 0, mrtScanVolume);

        UpdateMRTData();
    }

    public void MRTScanContact(ScanTarget scanTarget)
    {
        if (scanTarget.Key == ScanKey.MRT && scanTarget != _currentMRTScanTarget)
        {
            RegisterMRTScanTarget(scanTarget);
        }

        float v = mrtVolumePerContact * _currentMRTScanTarget.ScanDensity;
        _currentMRTProgress = Mathf.Clamp(_currentMRTProgress + v, 0, mrtScanVolume);
        _currentMRTScanTarget.AddCachedProgress(v);

        UpdateMRTData();
    }

    public void ClearMRTScanTarget()
    {
        _currentMRTScanTarget = null;
        _currentMRTProgress = 0f;

        UpdateMRTData();
    }

    private void UpdateMRTData()
    {
        float lastP = _lastMRTProgress / mrtScanVolume;
        float p = _currentMRTProgress / mrtScanVolume;

        mrtFillProgress.fillAmount = p;
        mrtTextProgress.text = Mathf.FloorToInt(p * 100f).ToString() + "%";

        if (_currentMRTScanTarget == null)
        {
            mrtClassLabel.Clear(printSpeed);
            mrtOrganizationLabel.Clear(printSpeed);
            mrtShellLabel.Clear(printSpeed);
            mrtStateLabel.Clear(printSpeed);
            mrtSignatureLabel.Clear(printSpeed);
            _lastMRTProgress = 0f;
            return;
        }

        if (p >= mrtClassBorder && lastP < mrtClassBorder)
        {
            mrtClassLabel.ShowText(_currentMRTScanTarget.MRTData.localizedClass, printSpeed);
        }
        if (p >= mrtOrganizationBorder && lastP < mrtOrganizationBorder)
        {
            mrtOrganizationLabel.ShowText(_currentMRTScanTarget.MRTData.localizedOrganization, printSpeed);
        }
        if (p >= mrtShellsBorder && lastP < mrtShellsBorder)
        {
            mrtShellLabel.ShowText(_currentMRTScanTarget.MRTData.localizedShell, printSpeed);
        }
        if (p >= mrtStateBorder && lastP < mrtStateBorder)
        {
            mrtStateLabel.ShowText(_currentMRTScanTarget.MRTData.localizedState, printSpeed);
        }
        if (p >= mrtSignatureBorder && lastP < mrtSignatureBorder)
        {
            mrtSignatureLabel.ShowText(_currentMRTScanTarget.MRTData.localizedSignature, printSpeed);
        }

        _lastMRTProgress = _currentMRTProgress;
    }

    // HHHHHHHHHHHHHHHHHHHHHHHH GAMMA HHHHHHHHHHHHHHHHHHHHHHHHHH

    private void RegisterGammaScanTarget(ScanTarget scanTarget)
    {
        ClearGammaScanTarget();

        _currentGammaScanTarget = scanTarget;
        _currentGammaProgress = scanTarget.CachedProgress;

        UpdateGammaData();
    }

    public void GammaScanContact(ScanTarget scanTarget)
    {
        if (scanTarget.Key == ScanKey.Gamma && scanTarget != _currentGammaScanTarget)
        {
            RegisterGammaScanTarget(scanTarget);
        }

        float v = gammaVolumePerContact * _currentGammaScanTarget.ScanDensity;
        _currentGammaProgress = Mathf.Clamp(_currentGammaProgress + v, 0, gammaScanVolume);
        _currentGammaScanTarget.AddCachedProgress(v);

        UpdateGammaData();
    }

    public void ClearGammaScanTarget()
    {
        _currentGammaScanTarget = null;
        _currentGammaProgress = 0f;

        UpdateGammaData();
    }

    private void UpdateGammaData()
    {
        float lastP = _lastGammaProgress / gammaScanVolume;
        float p = _currentGammaProgress / gammaScanVolume;

        gammaFillProgress.fillAmount = p;
        gammaTextProgress.text = Mathf.FloorToInt(p * 100f).ToString() + "%";

        if (_currentGammaScanTarget == null)
        {
            gammaContainmentLabel.Clear(printSpeed);
            gammaVulnerableIndicator.SetActive(false);
            gammaUnvulnerableIndicator.SetActive(false);
            gammaIntegrityLabel.Clear(printSpeed);
            gammaActivityLabel.Clear(printSpeed);
            gammaImprintLabel.Clear(printSpeed);
            _lastGammaProgress = 0f;
            return;
        }

        if (p >= gammaContainmentBorder && lastP < gammaContainmentBorder)
        {
            gammaContainmentLabel.ShowText(_currentGammaScanTarget.GammaData.localizedContainment, printSpeed);
            gammaVulnerableIndicator.SetActive(_currentGammaScanTarget.GammaData.isGammaSensitive);
            gammaUnvulnerableIndicator.SetActive(!_currentGammaScanTarget.GammaData.isGammaSensitive);
        }
        if (p >= gammaIntegrityBorder && lastP < gammaIntegrityBorder)
        {
            gammaIntegrityLabel.ShowText(_currentGammaScanTarget.GammaData.localizedIntegrity, printSpeed);
        }
        if (p >= gammaActivityBorder && lastP < gammaActivityBorder)
        {
            gammaActivityLabel.ShowText(_currentGammaScanTarget.GammaData.localizedActivity, printSpeed);
        }
        if (p >= gammaImprintBorder && lastP < gammaImprintBorder)
        {
            gammaImprintLabel.ShowText(_currentGammaScanTarget.GammaData.localizedImprint, printSpeed);
        }

        _lastGammaProgress = _currentGammaProgress;
    }
}