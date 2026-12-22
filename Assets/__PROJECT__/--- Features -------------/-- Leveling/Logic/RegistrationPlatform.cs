using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class RegistrationPlatform : MonoBehaviour
{
    [SerializeField] private float registrationTime = 3f;
    [SerializeField] private string targetTag;
    [SerializeField] private bool cycling = false;
    [SerializeField] private Image fillImage;
    [SerializeField] private UnityEvent onRegistrationComplete;
    [SerializeField] private bool disableOnStart;
    [SerializeField] private GameObject enabledIndicator;
    [SerializeField] private GameObject disabledIndicator;

    private bool _enabled;
    private float _timer;
    private Collider2D _registrationCollider;
    private bool _expired = false;

    private void Start() {
        if (fillImage != null)
        {
            fillImage.fillAmount = 0f;
        }

        if (disableOnStart)
        {
            Disable();
        } else
        {
            Enable();
        }
    }

    public void Enable()
    {
        _enabled = true;
        if (enabledIndicator != null) enabledIndicator.SetActive(_enabled);
        if (disabledIndicator != null) disabledIndicator.SetActive(!_enabled);
        _timer = 0f;
        if (fillImage != null)
        {
            fillImage.fillAmount = 0f;
        }
    }

    public void Disable()
    {
        _enabled = false;
        if (enabledIndicator != null) enabledIndicator.SetActive(_enabled);
        if (disabledIndicator != null)disabledIndicator.SetActive(!_enabled);
        _timer = 0f;
        if (fillImage != null)
        {
            fillImage.fillAmount = 0f;
        }
    }

    void OnTriggerEnter2D(Collider2D collision)
    {
        if (!_enabled || _registrationCollider != null || _expired)
        {
            return;
        }

        if (collision.CompareTag(targetTag))
        {
            _registrationCollider = collision;
        }
    }

    void OnTriggerStay2D(Collider2D collision)
    {
        if (!_enabled || _expired) return;

        if (_registrationCollider == null && collision.CompareTag(targetTag))
        {
            _registrationCollider = collision;
        } else if (_registrationCollider != null)
        {
            UpdateRegistration(_timer += ESTime.worldFixedDeltaTime);
        }
    }

    void OnTriggerExit2D(Collider2D collision)
    {
        if (!_enabled || _expired) return;

        _registrationCollider = null;
        UpdateRegistration(0);
    }

    private void UpdateRegistration(float t)
    {
        _timer = t;

        if (fillImage != null)
        {
            fillImage.fillAmount = _timer / registrationTime;
        }

        if (_timer >= registrationTime)
        {
            if (!cycling)
            {
                _expired = true;
            } else
            {
                _timer = 0f;
            }

            RegistrationComplete();
        }
    }

    private void RegistrationComplete()
    {
        onRegistrationComplete?.Invoke();
    }
}
