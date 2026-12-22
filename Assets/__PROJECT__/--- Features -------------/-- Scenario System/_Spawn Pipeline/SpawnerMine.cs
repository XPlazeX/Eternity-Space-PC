using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Serialization;

public class SpawnerMine : MonoBehaviour
{
    // [SerializeField] private DamageBody spawningDamageBody;
    [FormerlySerializedAs("spawningDamageBody")][SerializeField] private GameObject spawningGameObject;
    [SerializeField] private bool setChildGameObject;
    [SerializeField] private Transform spawnPoint;
    [SerializeField] private bool animateScale = false;
    [SerializeField] private float startScale = 0.8f;
    [SerializeField] private float animationTime = 1f;
    [SerializeField] private AnimationCurve animationCurve = new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(1f, 1f));
    [SerializeField] private UnityEvent onSpawned;

    private float _animationTimer;
    private Transform _animatingTransform;

    public void InitSpawn()
    {
        Spawn();
    }

    private void Spawn()
    {
        Transform t = null;

        if (spawningGameObject.GetComponent<DamageBody>() != null)
        {
            t = EnemySpawner.Spawn(spawningGameObject.GetComponent<DamageBody>(), spawnPoint.position).transform;
        }
        else
        {
            t = Instantiate(spawningGameObject, spawnPoint).transform;
        }

        if (!setChildGameObject)
        {
            t.SetParent(null);
        } else
        {
            t.SetParent(spawnPoint);
        }
        t.gameObject.SetActive(true);

        if (animateScale)
        {
            _animatingTransform = t.transform;
            _animatingTransform.localScale = Vector3.one * startScale;
            _animationTimer = 0f;
        }
        onSpawned?.Invoke();
    }

    void Update()
    {
        if (_animationTimer > animationTime || _animatingTransform == null) return;

        _animationTimer += ESTime.worldDeltaTime;

        if (_animationTimer >= animationTime)
        {
            _animatingTransform.localScale = Vector3.one;
            _animatingTransform = null;
            return;
        }

        _animatingTransform.localScale = Vector3.one * Mathf.Lerp(startScale, 1f, animationCurve.Evaluate(_animationTimer / animationTime));
    }
}
