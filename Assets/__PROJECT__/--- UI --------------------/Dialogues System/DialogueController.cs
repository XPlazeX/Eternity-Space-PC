using System.Collections;
using System;
using UnityEngine;

public class DialogueController : MonoBehaviour
{
    private const string PauseReason = "DIALOGUE";
    private const float ExitDelay = 1f;

    [SerializeField] private DialogueAnimationPresenter animationPresenter;
    [SerializeField] private DialogueAvatarPresenter avatarPresenter;
    [SerializeField] private DialogueMessagesPresenter messagesPresenter;
    [SerializeField] private Camera dialogueCamera;

    private DialogueData currentDialogue;
    private PauseHandle pauseHandle;
    private Coroutine finishCoroutine;
    private int currentStepIndex;
    private float inputUnlockTime;
    private bool isDialogueActive;
    private bool isFinishing;

    public event Action Finished;

    private void Update()
    {
        if (!isDialogueActive || isFinishing || Time.unscaledTime < inputUnlockTime)
        {
            return;
        }

        if (!PlayerInput.SecondaryFireDown)
        {
            return;
        }

        if (messagesPresenter.IsPrinting)
        {
            messagesPresenter.CompletePrinting();
            return;
        }

        AdvanceStep();
    }

    void OnEnable()
    {
        dialogueCamera.enabled = false;       
    }

    private void OnDisable()
    {
        var wasActive = isDialogueActive;
        StopFinishCoroutine();
        ReleasePause();
        currentDialogue = null;
        isDialogueActive = false;
        isFinishing = false;

        if (wasActive)
        {
            Finished?.Invoke();
        }
    }

    public void StartDialogue(DialogueData dialogueData)
    {
        if (dialogueData == null)
        {
            Debug.LogError("Cannot start a null dialogue.", this);
            return;
        }

        StopFinishCoroutine();
        ReleasePause();

        pauseHandle = ESTime.AcquirePause(new PauseRequest(
            TimeDomain.World | TimeDomain.Ark,
            PauseReason));

        avatarPresenter.Clear();
        messagesPresenter.Clear();
        animationPresenter.Clear();
        dialogueCamera.enabled = true;

        currentDialogue = dialogueData;
        currentStepIndex = 0;
        isDialogueActive = true;
        isFinishing = false;

        if (currentDialogue.DialogueSteps == null || currentDialogue.DialogueSteps.Length == 0)
        {
            BeginFinish();
            return;
        }

        PlayStep(currentDialogue.DialogueSteps[currentStepIndex]);
    }

    private void PlayStep(DialogueStep step)
    {
        if (step.avatarExits != null)
        {
            foreach (var avatarKey in step.avatarExits)
            {
                if (!string.IsNullOrEmpty(avatarKey))
                {
                    avatarPresenter.Hide(avatarKey);
                }
            }
        }

        if (step.avatarEntrances != null)
        {
            foreach (var avatar in step.avatarEntrances)
            {
                if (avatar != null)
                {
                    avatarPresenter.Show(avatar);
                }
            }
        }

        if (step.avatarPresetSteps != null)
        {
            foreach (var presetStep in step.avatarPresetSteps)
            {
                avatarPresenter.SetPreset(presetStep.avatarKey, presetStep.presetKey);
            }
        }

        if (step.avatarSteps != null)
        {
            foreach (var avatarStep in step.avatarSteps)
            {
                avatarPresenter.SetFeature(
                    avatarStep.avatarKey,
                    avatarStep.featureKey,
                    avatarStep.featureTypeKey);
            }
        }

        if (step.hasMessage)
        {
            messagesPresenter.ShowMessage(step.messageData);
        }

        if (step.hasAnimation && step.animationData != null)
        {
            animationPresenter.Play(step.animationData);
        }

        if (step.customScriptedObjects != null)
        {
            foreach (var scriptedObject in step.customScriptedObjects)
            {
                if (scriptedObject != null)
                {
                    Instantiate(scriptedObject);
                }
            }
        }

        inputUnlockTime = Time.unscaledTime + Mathf.Max(0f, step.unskippableTime);
    }

    private void AdvanceStep()
    {
        if (currentDialogue == null)
        {
            return;
        }

        currentStepIndex++;
        if (currentStepIndex >= currentDialogue.DialogueSteps.Length)
        {
            BeginFinish();
            return;
        }

        PlayStep(currentDialogue.DialogueSteps[currentStepIndex]);
    }

    private void BeginFinish()
    {
        if (isFinishing)
        {
            return;
        }

        isFinishing = true;
        finishCoroutine = StartCoroutine(FinishRoutine());
    }

    private IEnumerator FinishRoutine()
    {
        if (currentDialogue != null &&
            currentDialogue.HasExitAnimation &&
            currentDialogue.ExitAnimationData != null)
        {
            animationPresenter.Play(currentDialogue.ExitAnimationData);
        }

        avatarPresenter.Clear();

        yield return new WaitForSecondsRealtime(ExitDelay);

        ReleasePause();
        dialogueCamera.enabled = false;
        currentDialogue = null;
        isDialogueActive = false;
        isFinishing = false;
        finishCoroutine = null;
        Finished?.Invoke();
    }

    private void StopFinishCoroutine()
    {
        if (finishCoroutine == null)
        {
            return;
        }

        StopCoroutine(finishCoroutine);
        finishCoroutine = null;
    }

    private void ReleasePause()
    {
        if (pauseHandle == null)
        {
            return;
        }

        ESTime.Release(pauseHandle);
        pauseHandle = null;
    }
}
