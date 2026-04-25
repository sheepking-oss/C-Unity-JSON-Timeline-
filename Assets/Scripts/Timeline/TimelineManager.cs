using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using DetectiveGame.Core;
using DetectiveGame.Evidence;

namespace DetectiveGame.Timeline
{
    public class TimelineManager : MonoBehaviour, ICaseAware
    {
        public static TimelineManager Instance { get; private set; }

        public event Action<TimelineEventSO> OnEventUnlocked;
        public event Action<TimelineEventSO, int> OnEventPlaced;
        public event Action<TimelineEventSO> OnEventRemoved;
        public event Action<int> OnTimelineScoreChanged;
        public event Action<bool> OnTimelineCompleted;
        public event Action<ComprehensiveValidationResult> OnValidationPerformed;
        public event Action<List<string>> OnErrorsFound;
        public event Action OnTimelineCleared;

        private TimelineDataSO _currentTimeline;
        private Dictionary<string, TimelineEventState> _eventStates = new Dictionary<string, TimelineEventState>();
        private List<TimelineEventSO> _placedEvents = new List<TimelineEventSO>();
        private int _currentScore;
        private bool _isCompleted;
        private ComprehensiveValidationResult _lastValidationResult;
        private CaseInstance _boundCase;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        public void OnCaseChanged(CaseInstance newCase)
        {
            _boundCase = newCase;
        }

        public void OnCaseCleared()
        {
            ClearAllStates();
            _boundCase = null;
        }

        public void SaveStateToCase(CaseInstance currentCase)
        {
            var state = currentCase.TimelineState;
            state.EventStates.Clear();
            state.PlacedEventOrder.Clear();

            foreach (var kvp in _eventStates)
            {
                state.EventStates[kvp.Key] = new TimelineEventStateEntry
                {
                    IsUnlocked = kvp.Value.IsUnlocked,
                    IsPlaced = kvp.Value.IsPlaced,
                    PlacementIndex = kvp.Value.PlacementIndex
                };
            }

            state.PlacedEventOrder = _placedEvents.Select(e => e.Id).ToList();
            state.CurrentScore = _currentScore;
            state.IsCompleted = _isCompleted;
        }

        public void LoadStateFromCase(CaseInstance currentCase)
        {
            var state = currentCase.TimelineState;
            if (state.EventStates.Count == 0) return;

            var eventLookup = new Dictionary<string, TimelineEventSO>();
            if (currentCase.CaseData?.TimelineData != null)
            {
                foreach (var ev in currentCase.CaseData.TimelineData.AllEvents)
                {
                    eventLookup[ev.Id] = ev;
                }
            }

            var timelineStateData = new TimelineStateData
            {
                TimelineId = currentCase.CaseData?.TimelineData?.Id ?? "",
                CurrentScore = state.CurrentScore,
                IsCompleted = state.IsCompleted,
                EventStates = state.EventStates,
                PlacedEventOrder = state.PlacedEventOrder
            };

            LoadTimelineStateData(timelineStateData, currentCase.CaseData?.TimelineData, eventLookup);
        }

        public void ClearAllStates()
        {
            _currentTimeline = null;
            _eventStates.Clear();
            _placedEvents.Clear();
            _currentScore = 0;
            _isCompleted = false;
            _lastValidationResult = null;
            OnTimelineCleared?.Invoke();
        }

        public void InitializeTimeline(TimelineDataSO timeline)
        {
            _currentTimeline = timeline;
            _eventStates.Clear();
            _placedEvents.Clear();
            _currentScore = 0;
            _isCompleted = false;
            _lastValidationResult = null;

            if (timeline == null) return;

            foreach (var ev in timeline.AllEvents)
            {
                bool isUnlocked = ev.RequiredEvidenceToUnlock.Count == 0;
                _eventStates[ev.Id] = new TimelineEventState
                {
                    Event = ev,
                    IsUnlocked = isUnlocked,
                    IsPlaced = false,
                    PlacementIndex = -1
                };

                if (isUnlocked)
                {
                    OnEventUnlocked?.Invoke(ev);
                }
            }
        }

        public void CheckForUnlockableEvents()
        {
            if (_currentTimeline == null) return;

            var evidenceManager = EvidenceManager.Instance;
            if (evidenceManager == null) return;

            foreach (var ev in _currentTimeline.AllEvents)
            {
                if (_eventStates.TryGetValue(ev.Id, out var state) && !state.IsUnlocked)
                {
                    bool allRequired = true;
                    foreach (var required in ev.RequiredEvidenceToUnlock)
                    {
                        if (!evidenceManager.IsEvidenceCollected(required))
                        {
                            allRequired = false;
                            break;
                        }
                    }

                    if (allRequired)
                    {
                        state.IsUnlocked = true;
                        OnEventUnlocked?.Invoke(ev);
                    }
                }
            }
        }

        public bool IsEventUnlocked(TimelineEventSO ev)
        {
            return _eventStates.TryGetValue(ev.Id, out var state) && state.IsUnlocked;
        }

        public bool IsEventPlaced(TimelineEventSO ev)
        {
            return _eventStates.TryGetValue(ev.Id, out var state) && state.IsPlaced;
        }

        public List<TimelineEventSO> GetUnlockedEvents()
        {
            return _eventStates.Values
                .Where(s => s.IsUnlocked && !s.IsPlaced)
                .Select(s => s.Event)
                .ToList();
        }

        public List<TimelineEventSO> GetPlacedEvents()
        {
            return new List<TimelineEventSO>(_placedEvents);
        }

        public bool PlaceEvent(TimelineEventSO ev, int index)
        {
            if (!_eventStates.TryGetValue(ev.Id, out var state))
            {
                return false;
            }

            if (!state.IsUnlocked)
            {
                return false;
            }

            if (state.IsPlaced)
            {
                RemoveEvent(ev);
            }

            index = Mathf.Clamp(index, 0, _placedEvents.Count);
            _placedEvents.Insert(index, ev);

            state.IsPlaced = true;
            state.PlacementIndex = index;

            for (int i = index + 1; i < _placedEvents.Count; i++)
            {
                var placed = _placedEvents[i];
                if (_eventStates.TryGetValue(placed.Id, out var placedState))
                {
                    placedState.PlacementIndex = i;
                }
            }

            OnEventPlaced?.Invoke(ev, index);
            RecalculateScore();
            CheckCompletion();

            return true;
        }

        public bool RemoveEvent(TimelineEventSO ev)
        {
            if (!_eventStates.TryGetValue(ev.Id, out var state))
            {
                return false;
            }

            if (!state.IsPlaced)
            {
                return false;
            }

            int removedIndex = state.PlacementIndex;
            _placedEvents.RemoveAt(removedIndex);

            state.IsPlaced = false;
            state.PlacementIndex = -1;

            for (int i = removedIndex; i < _placedEvents.Count; i++)
            {
                var placed = _placedEvents[i];
                if (_eventStates.TryGetValue(placed.Id, out var placedState))
                {
                    placedState.PlacementIndex = i;
                }
            }

            OnEventRemoved?.Invoke(ev);
            RecalculateScore();
            return true;
        }

        public int GetEventPlacementIndex(TimelineEventSO ev)
        {
            return _eventStates.TryGetValue(ev.Id, out var state) ? state.PlacementIndex : -1;
        }

        private void RecalculateScore()
        {
            if (_currentTimeline == null) return;

            int newScore = _currentTimeline.CalculateScore(_placedEvents);
            if (newScore != _currentScore)
            {
                _currentScore = newScore;
                OnTimelineScoreChanged?.Invoke(newScore);
            }
        }

        public ComprehensiveValidationResult PerformValidation()
        {
            if (_currentTimeline == null) return null;

            _lastValidationResult = _currentTimeline.PerformComprehensiveValidation(_placedEvents);
            OnValidationPerformed?.Invoke(_lastValidationResult);

            if (_lastValidationResult.AllErrors != null && _lastValidationResult.AllErrors.Count > 0)
            {
                OnErrorsFound?.Invoke(_lastValidationResult.AllErrors);
            }

            return _lastValidationResult;
        }

        public List<string> GetCurrentErrors()
        {
            if (_lastValidationResult == null)
            {
                return PerformValidation()?.GetDetailedErrorReport() ?? new List<string>();
            }
            return _lastValidationResult.GetDetailedErrorReport();
        }

        public bool ValidateFullOrderOnly()
        {
            if (_currentTimeline == null) return false;
            return _currentTimeline.IsOrderPerfect(_placedEvents);
        }

        public bool ValidateBindingsOnly()
        {
            if (_currentTimeline == null) return false;
            var result = _currentTimeline.ValidateBindings(_placedEvents);
            return result.IsFullyCorrect;
        }

        public bool ValidateSegmentsOnly()
        {
            if (_currentTimeline == null) return false;
            var result = _currentTimeline.ValidateSegments(_placedEvents);
            return result.IsFullyCorrect;
        }

        public bool ValidateAdjacencyOnly()
        {
            if (_currentTimeline == null) return false;
            var result = _currentTimeline.ValidateAdjacency(_placedEvents);
            return result.IsFullyCorrect;
        }

        private void CheckCompletion()
        {
            if (_currentTimeline == null || _isCompleted) return;

            int unlockedCount = _eventStates.Values.Count(s => s.IsUnlocked);
            int placedCount = _placedEvents.Count;

            if (unlockedCount == _currentTimeline.AllEvents.Count &&
                placedCount == _currentTimeline.CorrectOrder.Count)
            {
                var validationResult = PerformValidation();

                if (validationResult != null && validationResult.IsFullyCorrect)
                {
                    _isCompleted = true;
                    OnTimelineCompleted?.Invoke(true);
                }
                else
                {
                    OnTimelineCompleted?.Invoke(false);
                }
            }
        }

        public int GetCurrentScore()
        {
            return _currentScore;
        }

        public int GetMaxPossibleScore()
        {
            if (_currentTimeline == null) return 0;
            return _currentTimeline.CalculateMaxScore();
        }

        public bool IsTimelineCompleted()
        {
            return _isCompleted;
        }

        public bool IsAllEventsPlaced()
        {
            if (_currentTimeline == null) return false;
            int unlockedCount = _eventStates.Values.Count(s => s.IsUnlocked);
            return unlockedCount == _currentTimeline.AllEvents.Count &&
                   _placedEvents.Count == _currentTimeline.CorrectOrder.Count;
        }

        public ComprehensiveValidationResult LastValidationResult => _lastValidationResult;
        public TimelineDataSO CurrentTimeline => _currentTimeline;

        public List<string> GetHintForErrorAtPosition(int index)
        {
            var hints = new List<string>();

            if (_currentTimeline == null || index < 0 || index >= _placedEvents.Count ||
                index >= _currentTimeline.CorrectOrder.Count)
            {
                return hints;
            }

            var playerEvent = _placedEvents[index];
            var correctEvent = _currentTimeline.CorrectOrder[index];

            if (playerEvent != correctEvent)
            {
                hints.Add($"位置 {index + 1}：当前是 \"{playerEvent.EventName}\"");
                hints.Add($"提示：这个位置应该是 \"{correctEvent.EventName}\"");

                foreach (var binding in _currentTimeline.EventBindings)
                {
                    if (binding.BeforeEvent == correctEvent)
                    {
                        hints.Add($"提示：\"{correctEvent.EventName}\" 应该在 \"{binding.AfterEvent.EventName}\" 之前");
                    }
                    if (binding.AfterEvent == correctEvent)
                    {
                        hints.Add($"提示：\"{correctEvent.EventName}\" 应该在 \"{binding.BeforeEvent.EventName}\" 之后");
                    }
                }
            }

            return hints;
        }

        public List<string> GetSegmentHints()
        {
            var hints = new List<string>();

            if (_currentTimeline == null) return hints;

            foreach (var segment in _currentTimeline.Segments)
            {
                if (!string.IsNullOrEmpty(segment.SegmentHint))
                {
                    hints.Add($"【{segment.SegmentName}】{segment.SegmentHint}");
                }
            }

            return hints;
        }

        public List<string> GetBindingHints()
        {
            var hints = new List<string>();

            if (_currentTimeline == null) return hints;

            foreach (var binding in _currentTimeline.EventBindings)
            {
                if (!string.IsNullOrEmpty(binding.BindingDescription))
                {
                    hints.Add(binding.BindingDescription);
                }
                else
                {
                    string adjacencyText = binding.MustBeAdjacent ? "（必须相邻）" : "";
                    hints.Add($"\"{binding.BeforeEvent.EventName}\" 应该在 \"{binding.AfterEvent.EventName}\" 之前{adjacencyText}");
                }
            }

            return hints;
        }

        public TimelineStateData GetTimelineStateData()
        {
            var data = new TimelineStateData();
            data.TimelineId = _currentTimeline?.Id ?? "";
            data.CurrentScore = _currentScore;
            data.IsCompleted = _isCompleted;

            foreach (var kvp in _eventStates)
            {
                data.EventStates.Add(kvp.Key, new TimelineEventStateEntry
                {
                    IsUnlocked = kvp.Value.IsUnlocked,
                    IsPlaced = kvp.Value.IsPlaced,
                    PlacementIndex = kvp.Value.PlacementIndex
                });
            }

            data.PlacedEventOrder = _placedEvents.Select(e => e.Id).ToList();
            return data;
        }

        public void LoadTimelineStateData(TimelineStateData data, TimelineDataSO timeline,
            Dictionary<string, TimelineEventSO> eventLookup)
        {
            _currentTimeline = timeline;
            _currentScore = data.CurrentScore;
            _isCompleted = data.IsCompleted;
            _lastValidationResult = null;

            _eventStates.Clear();
            if (timeline != null)
            {
                foreach (var ev in timeline.AllEvents)
                {
                    if (data.EventStates.TryGetValue(ev.Id, out var entry))
                    {
                        _eventStates[ev.Id] = new TimelineEventState
                        {
                            Event = ev,
                            IsUnlocked = entry.IsUnlocked,
                            IsPlaced = entry.IsPlaced,
                            PlacementIndex = entry.PlacementIndex
                        };
                    }
                }
            }

            _placedEvents.Clear();
            foreach (var eventId in data.PlacedEventOrder)
            {
                if (eventLookup.TryGetValue(eventId, out var ev))
                {
                    _placedEvents.Add(ev);
                }
            }
        }
    }

    public class TimelineEventState
    {
        public TimelineEventSO Event;
        public bool IsUnlocked;
        public bool IsPlaced;
        public int PlacementIndex;
    }

    [System.Serializable]
    public class TimelineStateData
    {
        public string TimelineId;
        public int CurrentScore;
        public bool IsCompleted;
        public Dictionary<string, TimelineEventStateEntry> EventStates = new Dictionary<string, TimelineEventStateEntry>();
        public List<string> PlacedEventOrder = new List<string>();
    }

    [System.Serializable]
    public class TimelineEventStateEntry
    {
        public bool IsUnlocked;
        public bool IsPlaced;
        public int PlacementIndex;
    }
}
