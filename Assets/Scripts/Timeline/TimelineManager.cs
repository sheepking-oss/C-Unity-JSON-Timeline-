using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using DetectiveGame.Core;
using DetectiveGame.Evidence;

namespace DetectiveGame.Timeline
{
    public class TimelineManager : MonoBehaviour
    {
        public static TimelineManager Instance { get; private set; }

        public event Action<TimelineEventSO> OnEventUnlocked;
        public event Action<TimelineEventSO, int> OnEventPlaced;
        public event Action<TimelineEventSO> OnEventRemoved;
        public event Action<int> OnTimelineScoreChanged;
        public event Action<bool> OnTimelineCompleted;

        private TimelineDataSO _currentTimeline;
        private Dictionary<string, TimelineEventState> _eventStates = new Dictionary<string, TimelineEventState>();
        private List<TimelineEventSO> _placedEvents = new List<TimelineEventSO>();
        private int _currentScore;
        private bool _isCompleted;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        public void InitializeTimeline(TimelineDataSO timeline)
        {
            _currentTimeline = timeline;
            _eventStates.Clear();
            _placedEvents.Clear();
            _currentScore = 0;
            _isCompleted = false;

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

        private void CheckCompletion()
        {
            if (_currentTimeline == null || _isCompleted) return;

            int unlockedCount = _eventStates.Values.Count(s => s.IsUnlocked);
            int placedCount = _placedEvents.Count;

            if (unlockedCount == _currentTimeline.AllEvents.Count &&
                placedCount == _currentTimeline.CorrectOrder.Count)
            {
                int correctCount = 0;
                for (int i = 0; i < _placedEvents.Count && i < _currentTimeline.CorrectOrder.Count; i++)
                {
                    if (_placedEvents[i] == _currentTimeline.CorrectOrder[i])
                    {
                        correctCount++;
                    }
                }

                if (correctCount == _currentTimeline.CorrectOrder.Count)
                {
                    _isCompleted = true;
                    OnTimelineCompleted?.Invoke(true);
                }
            }
        }

        public int GetCurrentScore()
        {
            return _currentScore;
        }

        public bool IsTimelineCompleted()
        {
            return _isCompleted;
        }

        public TimelineDataSO CurrentTimeline => _currentTimeline;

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
