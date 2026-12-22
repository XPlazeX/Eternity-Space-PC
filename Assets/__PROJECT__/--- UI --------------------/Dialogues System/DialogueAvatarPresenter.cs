using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class DialogueAvatarPresenter : MonoBehaviour
{
    [SerializeField] private RectTransform avatarRoot;
    [SerializeField] private RectTransform topLayerAvatarRoot;
    [SerializeField] private Vector2 startPositionLeft;
    [SerializeField] private Vector2 startPositionRight;
    [SerializeField] private float animationTime = 0.5f;

    private readonly Dictionary<string, DialogueAvatar> avatars = new Dictionary<string, DialogueAvatar>();
    private readonly Dictionary<string, DialogueAvatar> avatarPrefabs = new Dictionary<string, DialogueAvatar>();
    private readonly HashSet<DialogueAvatar> visibleAvatars = new HashSet<DialogueAvatar>();
    private readonly Dictionary<DialogueAvatar, Coroutine> animations = new Dictionary<DialogueAvatar, Coroutine>();

    public void Show(DialogueAvatar avatarPrefab)
    {
        if (avatarPrefab == null)
        {
            Debug.LogError("Cannot show a null dialogue avatar.", this);
            return;
        }

        var avatarKey = avatarPrefab.AvatarKey;
        if (string.IsNullOrEmpty(avatarKey))
        {
            Debug.LogError($"Dialogue avatar '{avatarPrefab.gameObject.name}' has no key.", avatarPrefab);
            return;
        }

        if (avatarPrefabs.TryGetValue(avatarKey, out var registeredPrefab) && registeredPrefab != avatarPrefab)
        {
            Debug.LogError($"Dialogue avatar key '{avatarKey}' is already in use by prefab '{registeredPrefab.name}'.", avatarPrefab);
            return;
        }

        var targetRoot = avatarPrefab.IsTopLayer ? topLayerAvatarRoot : avatarRoot;
        if (targetRoot == null)
        {
            Debug.LogError($"Dialogue avatar root for '{(avatarPrefab.IsTopLayer ? "top" : "regular")}' layer is not assigned.", this);
            return;
        }

        if (!avatars.TryGetValue(avatarKey, out var avatar) || avatar == null)
        {
            avatar = Instantiate(avatarPrefab, targetRoot, false);
            avatar.name = avatarPrefab.name;
            avatars[avatarKey] = avatar;
            avatarPrefabs[avatarKey] = avatarPrefab;
        }
        else if (avatar.transform.parent != targetRoot)
        {
            avatar.transform.SetParent(targetRoot, false);
        }

        visibleAvatars.Add(avatar);
        StopAnimation(avatar);

        avatar.gameObject.SetActive(true);
        avatar.RootTransform.anchoredPosition = GetShowStartPosition(avatar);
        avatar.SetAlpha(0f);
        animations[avatar] = StartCoroutine(Animate(
            avatar,
            avatar.RootTransform.anchoredPosition,
            avatar.TargetPosition,
            0f,
            1f,
            false));
    }

    public void Hide(string avatarKey)
    {
        if (!TryGetAvatar(avatarKey, out var avatar))
        {
            return;
        }

        Hide(avatar);
    }

    public void Hide(DialogueAvatar avatar)
    {
        if (avatar == null || !visibleAvatars.Contains(avatar))
        {
            return;
        }

        StopAnimation(avatar);
        animations[avatar] = StartCoroutine(Animate(
            avatar,
            avatar.RootTransform.anchoredPosition,
            GetHideTargetPosition(avatar),
            avatar.Alpha,
            0f,
            true));
    }

    public void SetFeature(string avatarKey, string featureKey, string typeKey)
    {
        if (TryGetAvatar(avatarKey, out var avatar))
        {
            avatar.SetFeature(featureKey, typeKey);
        }
    }

    public void SetFeature(string avatarKey, DialogueAvatarFeaturePair featurePreset)
    {
        if (TryGetAvatar(avatarKey, out var avatar))
        {
            avatar.SetFeature(featurePreset);
        }
    }

    public void SetFeature(DialogueAvatarStep avatarStep)
    {
        SetFeature(avatarStep.avatarKey, avatarStep.featureKey, avatarStep.featureTypeKey);
    }

    public void SetPreset(string avatarKey, string presetKey)
    {
        if (TryGetAvatar(avatarKey, out var avatar))
        {
            avatar.SetPreset(presetKey);
        }
    }

    public void SetPreset(DialogueAvatarPresetStep avatarPresetStep)
    {
        SetPreset(avatarPresetStep.avatarKey, avatarPresetStep.presetKey);
    }

    public void Clear()
    {
        var avatarsToHide = new List<DialogueAvatar>(visibleAvatars);
        foreach (var avatar in avatarsToHide)
        {
            Hide(avatar);
        }
    }

    private IEnumerator Animate(
        DialogueAvatar avatar,
        Vector2 fromPosition,
        Vector2 toPosition,
        float fromAlpha,
        float toAlpha,
        bool deactivateOnComplete)
    {
        if (animationTime > 0f)
        {
            var elapsedTime = 0f;
            while (elapsedTime < animationTime)
            {
                elapsedTime += Time.deltaTime;
                var progress = Mathf.Clamp01(elapsedTime / animationTime);
                avatar.RootTransform.anchoredPosition = Vector2.Lerp(fromPosition, toPosition, progress);
                avatar.SetAlpha(Mathf.Lerp(fromAlpha, toAlpha, progress));
                yield return null;
            }
        }

        avatar.RootTransform.anchoredPosition = toPosition;
        avatar.SetAlpha(toAlpha);
        animations.Remove(avatar);

        if (deactivateOnComplete)
        {
            visibleAvatars.Remove(avatar);
            avatar.gameObject.SetActive(false);
        }
    }

    private Vector2 GetStartPosition(DialogueOrientation orientation)
    {
        return orientation == DialogueOrientation.Left ? startPositionLeft : startPositionRight;
    }

    private Vector2 GetShowStartPosition(DialogueAvatar avatar)
    {
        return avatar.IsTopLayer ? avatar.TargetPosition : GetStartPosition(avatar.Orientation);
    }

    private Vector2 GetHideTargetPosition(DialogueAvatar avatar)
    {
        return avatar.IsTopLayer ? avatar.TargetPosition : GetStartPosition(avatar.Orientation);
    }

    private bool TryGetAvatar(string avatarKey, out DialogueAvatar avatar)
    {
        if (!string.IsNullOrEmpty(avatarKey) && avatars.TryGetValue(avatarKey, out avatar) && avatar != null)
        {
            return true;
        }

        Debug.LogError($"Dialogue avatar with key '{avatarKey}' is not registered.", this);
        avatar = null;
        return false;
    }

    private void StopAnimation(DialogueAvatar avatar)
    {
        if (!animations.TryGetValue(avatar, out var animation))
        {
            return;
        }

        StopCoroutine(animation);
        animations.Remove(avatar);
    }
}
