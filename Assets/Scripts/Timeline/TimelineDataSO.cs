using System.Collections.Generic;
using UnityEngine;
using DetectiveGame.Core;
using DetectiveGame.Evidence;

namespace DetectiveGame.Timeline
{
    [CreateAssetMenu(fileName = "NewTimeline", menuName = "Detective Game/Timeline Data")]
    public class TimelineDataSO : IdentifiableSO
    {
        [Header("Timeline Info")]
        [SerializeField] private string _timelineTitle;
        [SerializeField] private string _timelineDescription;

        [Header("Timeline Start/End")]
        [SerializeField] private string _startTimeLabel;
        [SerializeField] private string _endTimeLabel;
        [SerializeField] private float _totalTimeHours;

        [Header("Timeline Events")]
        [SerializeField] private List<TimelineEventSO> _allEvents = new List<TimelineEventSO>();
        [SerializeField] private List<TimelineEventSO> _correctOrder = new List<TimelineEventSO>();

        [Header("Scoring")]
        [SerializeField] private int _pointsPerCorrectPlacement;
        [SerializeField] private int _bonusForPerfectOrder;

        public string TimelineTitle => _timelineTitle;
        public string TimelineDescription => _timelineDescription;
        public string StartTimeLabel => _startTimeLabel;
        public string EndTimeLabel => _endTimeLabel;
        public float TotalTimeHours => _totalTimeHours;
        public IReadOnlyList<TimelineEventSO> AllEvents => _allEvents;
        public IReadOnlyList<TimelineEventSO> CorrectOrder => _correctOrder;
        public int PointsPerCorrectPlacement => _pointsPerCorrectPlacement;
        public int BonusForPerfectOrder => _bonusForPerfectOrder;

        public int GetEventCorrectIndex(TimelineEventSO timelineEvent)
        {
            return _correctOrder.IndexOf(timelineEvent);
        }

        public int CalculateScore(List<TimelineEventSO> playerOrder)
        {
            int score = 0;
            int correctCount = 0;

            for (int i = 0; i < playerOrder.Count && i < _correctOrder.Count; i++)
            {
                if (playerOrder[i] == _correctOrder[i])
                {
                    score += _pointsPerCorrectPlacement;
                    correctCount++;
                }
            }

            if (correctCount == _correctOrder.Count && correctCount > 0)
            {
                score += _bonusForPerfectOrder;
            }

            return score;
        }
    }

    [CreateAssetMenu(fileName = "NewTimelineEvent", menuName = "Detective Game/Timeline Event")]
    public class TimelineEventSO : IdentifiableSO
    {
        [Header("Event Info")]
        [SerializeField] private string _eventName;
        [SerializeField] private string _eventDescription;
        [SerializeField] private string _eventTimeLabel;

        [Header("Associated Evidence")]
        [SerializeField] private List<EvidenceDataSO> _supportingEvidence = new List<EvidenceDataSO>();
        [SerializeField] private List<EvidenceDataSO> _requiredEvidenceToUnlock = new List<EvidenceDataSO>();

        [Header("Visual")]
        [SerializeField] private Sprite _eventIcon;
        [SerializeField] private Color _eventColor;

        public string EventName => _eventName;
        public string EventDescription => _eventDescription;
        public string EventTimeLabel => _eventTimeLabel;
        public IReadOnlyList<EvidenceDataSO> SupportingEvidence => _supportingEvidence;
        public IReadOnlyList<EvidenceDataSO> RequiredEvidenceToUnlock => _requiredEvidenceToUnlock;
        public Sprite EventIcon => _eventIcon;
        public Color EventColor => _eventColor;
    }
}
