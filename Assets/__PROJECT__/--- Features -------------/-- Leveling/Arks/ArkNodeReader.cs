using System;
using UnityEngine;

public class ArkNodeReader : MonoBehaviour
{
    [SerializeField] private ArkMeetingPresenter meetingPresenter;
    [Tooltip("Defaults to this transform. Assign the Ark avatar if this component is on another player object.")]
    [SerializeField] private Transform readerPosition;
    [SerializeField] private bool onlyWhileArked = true;
    [SerializeField] private ArkNodeMeeting alotNodesConflictMeeting = new();

    private ArkNode _currentNode;
    private ReadingStage _stage;
    private float _readingElapsed;
    private bool _mainMeeting;
    private bool _waitForFireRelease;
    private ArkMeetingPresenter _subscribedPresenter;

    public bool IsReading => _stage != ReadingStage.Idle;
    public ArkNode CurrentNode => _currentNode;

    private enum ReadingStage
    {
        Idle,
        Charging,
        Meeting
    }

    private void OnEnable()
    {
        ArkDirector.ArkExited += CancelReading;
        SubscribeToPresenter();
    }

    private void OnDisable()
    {
        ArkDirector.ArkExited -= CancelReading;
        CancelReading();
        UnsubscribeFromPresenter();
    }

    private void OnValidate()
    {
        alotNodesConflictMeeting?.ValidateOrThrow($"ArkNodeReader '{name}' conflict meeting", false);
    }

    private void SubscribeToPresenter()
    {
        if (_subscribedPresenter == meetingPresenter)
            return;

        if (IsReading)
            CancelReading();
        UnsubscribeFromPresenter();
        _subscribedPresenter = meetingPresenter;
        if (_subscribedPresenter == null)
            return;

        _subscribedPresenter.MeetingCompleted += OnMeetingCompleted;
        _subscribedPresenter.MeetingCancelled += OnMeetingCancelled;
    }

    private void UnsubscribeFromPresenter()
    {
        if (_subscribedPresenter != null)
        {
            _subscribedPresenter.MeetingCompleted -= OnMeetingCompleted;
            _subscribedPresenter.MeetingCancelled -= OnMeetingCancelled;
        }
        _subscribedPresenter = null;
    }

    // Input and Ark movement both run in Update; evaluate their final values here.
    private void LateUpdate()
    {
        SubscribeToPresenter();
        if (!PlayerInput.SecondaryFirePressed)
            _waitForFireRelease = false;

        if ((onlyWhileArked && !ArkDirector.IsArked) || meetingPresenter == null ||
            !meetingPresenter.isActiveAndEnabled || !meetingPresenter.IsConfigured)
        {
            if (IsReading)
                CancelReading();
            return;
        }

        if (ESTime.arkDeltaTime <= 0f)
            return;

        int nodesInRange = FindNodesInRange(out ArkNode candidate);

        if (_stage != ReadingStage.Idle)
        {
            if (!IsSessionValid(nodesInRange, candidate))
            {
                bool conflict = nodesInRange > 1;
                CancelReading(conflict);
                if (conflict && PlayerInput.SecondaryFirePressed)
                    ShowConflictMeeting();
                return;
            }

            if (_stage == ReadingStage.Charging)
            {
                if (!PlayerInput.SecondaryFirePressed)
                {
                    CancelReading();
                    return;
                }

                UpdateCharging();
            }
            return;
        }

        if (!PlayerInput.SecondaryFirePressed || _waitForFireRelease || nodesInRange == 0 ||
            meetingPresenter.IsBusy)
            return;

        if (nodesInRange > 1)
        {
            ShowConflictMeeting();
            return;
        }

        BeginReading(candidate);
    }

    private int FindNodesInRange(out ArkNode candidate)
    {
        candidate = null;
        int count = 0;
        Vector3 position = readerPosition != null ? readerPosition.position : transform.position;

        foreach (ArkNode node in ArkNode.Nodes)
        {
            if (node == null || !node.isActiveAndEnabled || !node.ContainsPosition(position))
                continue;

            candidate = node;
            if (++count > 1)
                break;
        }

        return count;
    }

    private bool IsSessionValid(int count, ArkNode candidate)
    {
        if (ReferenceEquals(_currentNode, null))
            return _stage == ReadingStage.Meeting && count > 1 && meetingPresenter.IsMeetingOpen;

        if (_currentNode == null || count != 1 || candidate != _currentNode || !_currentNode.isActiveAndEnabled ||
            !_currentNode.Readable ||
            !_currentNode.IsReadingBy(this))
            return false;

        _currentNode.RefreshState();
        if (!_currentNode.AreParentsActive())
            return false;

        if (_mainMeeting && !_currentNode.CanRead)
            return false;

        return _stage != ReadingStage.Meeting || meetingPresenter.IsMeetingOpen;
    }

    private void BeginReading(ArkNode node)
    {
        if (!node.TryBeginReading(this))
        {
            _waitForFireRelease = true;
            return;
        }

        _currentNode = node;
        try
        {
            if (!node.GetAccess())
            {
                ShowMeeting(node.AccessDeniedMeeting, false, node.transform.position);
                return;
            }

            if (node.MainMeeting == null)
                throw new InvalidOperationException($"ArkNode '{node.name}' has no main meeting.");
            node.MainMeeting.ValidateOrThrow($"ArkNode '{node.name}' main meeting");

            _mainMeeting = true;
            _readingElapsed = 0f;
            if (node.IsActive || node.ReadingTime <= 0f)
            {
                node.SetReadingProgress(this, 1f);
                ShowMeeting(node.MainMeeting, true, node.transform.position);
            }
            else
            {
                _stage = ReadingStage.Charging;
                meetingPresenter.ShowReading(0f);
            }
        }
        catch
        {
            CancelReading(true);
            throw;
        }
    }

    private void UpdateCharging()
    {
        _readingElapsed += ESTime.arkDeltaTime;
        float progress = _currentNode.ReadingTime <= 0f ? 1f :
            Mathf.Clamp01(_readingElapsed / _currentNode.ReadingTime);
        _currentNode.SetReadingProgress(this, progress);
        meetingPresenter.ShowReading(progress);

        if (progress >= 1f)
            ShowMeeting(_currentNode.MainMeeting, true, _currentNode.transform.position);
    }

    private void ShowConflictMeeting()
    {
        _currentNode = null;
        Vector3 position = readerPosition != null ? readerPosition.position : transform.position;
        ShowMeeting(alotNodesConflictMeeting, false, position);
    }

    private void ShowMeeting(ArkNodeMeeting meeting, bool mainMeeting, Vector3 position)
    {
        try
        {
            if (meeting == null)
                throw new InvalidOperationException($"ArkNodeReader '{name}' has no meeting to display.");
            meeting.ValidateOrThrow($"ArkNodeReader '{name}' meeting");

            _mainMeeting = mainMeeting;
            _stage = ReadingStage.Meeting;
            if (!meetingPresenter.StartMeeting(meeting, position))
                CancelReading();
        }
        catch
        {
            CancelReading(true);
            throw;
        }
    }

    private void OnMeetingCompleted()
    {
        if (_stage != ReadingStage.Meeting)
            return;

        ArkNode node = _currentNode;
        bool complete = _mainMeeting;
        _currentNode = null;
        _stage = ReadingStage.Idle;
        _mainMeeting = false;
        _readingElapsed = 0f;
        _waitForFireRelease = true;

        if (node != null)
        {
            try
            {
                if (complete)
                    node.CompleteReading(this);
            }
            finally
            {
                // Invalid data or a failing completion listener must not leave the node reserved.
                node.CancelReading(this);
            }
        }
    }

    public void CancelReading()
    {
        CancelReading(false);
    }

    private void OnMeetingCancelled()
    {
        if (IsReading)
            CancelReading();
    }

    private void CancelReading(bool immediate)
    {
        ArkNode node = _currentNode;
        bool wasReading = IsReading;
        _currentNode = null;
        _stage = ReadingStage.Idle;
        _mainMeeting = false;
        _readingElapsed = 0f;
        _waitForFireRelease = PlayerInput.SecondaryFirePressed;

        if (node != null)
            node.CancelReading(this);
        if (wasReading && _subscribedPresenter != null)
            _subscribedPresenter.CancelMeeting(immediate);
    }
}
