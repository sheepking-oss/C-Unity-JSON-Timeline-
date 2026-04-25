using System.Collections.Generic;
using System.Linq;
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

        [Header("Event Binding (双向绑定)")]
        [SerializeField] private List<EventBinding> _eventBindings = new List<EventBinding>();

        [Header("Timeline Segments (分段校验)")]
        [SerializeField] private List<TimelineSegment> _segments = new List<TimelineSegment>();

        [Header("Adjacency Logic (相邻事件逻辑)")]
        [SerializeField] private List<AdjacencyRule> _adjacencyRules = new List<AdjacencyRule>();

        [Header("Scoring")]
        [SerializeField] private int _pointsPerCorrectPlacement;
        [SerializeField] private int _bonusForPerfectOrder;
        [SerializeField] private int _pointsPerCorrectBinding;
        [SerializeField] private int _pointsPerCorrectSegment;

        public string TimelineTitle => _timelineTitle;
        public string TimelineDescription => _timelineDescription;
        public string StartTimeLabel => _startTimeLabel;
        public string EndTimeLabel => _endTimeLabel;
        public float TotalTimeHours => _totalTimeHours;
        public IReadOnlyList<TimelineEventSO> AllEvents => _allEvents;
        public IReadOnlyList<TimelineEventSO> CorrectOrder => _correctOrder;
        public IReadOnlyList<EventBinding> EventBindings => _eventBindings;
        public IReadOnlyList<TimelineSegment> Segments => _segments;
        public IReadOnlyList<AdjacencyRule> AdjacencyRules => _adjacencyRules;
        public int PointsPerCorrectPlacement => _pointsPerCorrectPlacement;
        public int BonusForPerfectOrder => _bonusForPerfectOrder;
        public int PointsPerCorrectBinding => _pointsPerCorrectBinding;
        public int PointsPerCorrectSegment => _pointsPerCorrectSegment;

        public int GetEventCorrectIndex(TimelineEventSO timelineEvent)
        {
            return _correctOrder.IndexOf(timelineEvent);
        }

        public TimelineValidationResult ValidateFullOrder(List<TimelineEventSO> playerOrder)
        {
            var result = new TimelineValidationResult();
            result.IsFullyCorrect = true;
            result.Errors = new List<TimelineValidationError>();

            if (playerOrder.Count != _correctOrder.Count)
            {
                result.IsFullyCorrect = false;
                result.Errors.Add(new TimelineValidationError
                {
                    ErrorType = TimelineErrorType.Incomplete,
                    Message = $"事件数量不匹配：预期 {_correctOrder.Count} 个，实际 {playerOrder.Count} 个"
                });
                return result;
            }

            for (int i = 0; i < playerOrder.Count; i++)
            {
                if (playerOrder[i] != _correctOrder[i])
                {
                    result.IsFullyCorrect = false;
                    result.Errors.Add(new TimelineValidationError
                    {
                        ErrorType = TimelineErrorType.WrongPosition,
                        PlayerIndex = i,
                        PlayerEvent = playerOrder[i],
                        ExpectedEvent = _correctOrder[i],
                        Message = $"位置 {i + 1} 错误：应该是 \"{_correctOrder[i]?.EventName}\"，实际是 \"{playerOrder[i]?.EventName}\""
                    });
                }
            }

            return result;
        }

        public BindingValidationResult ValidateBindings(List<TimelineEventSO> playerOrder)
        {
            var result = new BindingValidationResult();
            result.IsFullyCorrect = true;
            result.Errors = new List<BindingError>();

            var playerIndexMap = new Dictionary<TimelineEventSO, int>();
            for (int i = 0; i < playerOrder.Count; i++)
            {
                playerIndexMap[playerOrder[i]] = i;
            }

            var correctIndexMap = new Dictionary<TimelineEventSO, int>();
            for (int i = 0; i < _correctOrder.Count; i++)
            {
                correctIndexMap[_correctOrder[i]] = i;
            }

            foreach (var binding in _eventBindings)
            {
                if (!playerIndexMap.TryGetValue(binding.BeforeEvent, out int playerBeforeIdx) ||
                    !playerIndexMap.TryGetValue(binding.AfterEvent, out int playerAfterIdx))
                {
                    continue;
                }

                if (!correctIndexMap.TryGetValue(binding.BeforeEvent, out int correctBeforeIdx) ||
                    !correctIndexMap.TryGetValue(binding.AfterEvent, out int correctAfterIdx))
                {
                    continue;
                }

                bool playerOrderCorrect = playerBeforeIdx < playerAfterIdx;
                bool adjacentCorrect = binding.MustBeAdjacent ? (playerAfterIdx == playerBeforeIdx + 1) : true;

                if (!playerOrderCorrect)
                {
                    result.IsFullyCorrect = false;
                    result.Errors.Add(new BindingError
                    {
                        Binding = binding,
                        ErrorType = BindingErrorType.WrongOrder,
                        Message = $"绑定关系错误：\"{binding.BeforeEvent.EventName}\" 应该在 \"{binding.AfterEvent.EventName}\" 之前"
                    });
                }
                else if (binding.MustBeAdjacent && !adjacentCorrect)
                {
                    result.IsFullyCorrect = false;
                    result.Errors.Add(new BindingError
                    {
                        Binding = binding,
                        ErrorType = BindingErrorType.NotAdjacent,
                        Message = $"相邻关系错误：\"{binding.BeforeEvent.EventName}\" 和 \"{binding.AfterEvent.EventName}\" 应该是相邻事件"
                    });
                }
            }

            int correctBindings = _eventBindings.Count - result.Errors.Count;
            result.CorrectBindingCount = correctBindings;
            result.TotalBindingCount = _eventBindings.Count;

            return result;
        }

        public SegmentValidationResult ValidateSegments(List<TimelineEventSO> playerOrder)
        {
            var result = new SegmentValidationResult();
            result.IsFullyCorrect = true;
            result.Errors = new List<SegmentError>();
            result.SegmentResults = new List<SegmentIndividualResult>();

            var playerIndexMap = new Dictionary<TimelineEventSO, int>();
            for (int i = 0; i < playerOrder.Count; i++)
            {
                playerIndexMap[playerOrder[i]] = i;
            }

            foreach (var segment in _segments)
            {
                var segResult = new SegmentIndividualResult
                {
                    Segment = segment,
                    IsCorrect = true
                };

                int? minIdx = null;
                int? maxIdx = null;

                foreach (var ev in segment.Events)
                {
                    if (!playerIndexMap.TryGetValue(ev, out int idx))
                    {
                        segResult.IsCorrect = false;
                        continue;
                    }

                    if (!minIdx.HasValue || idx < minIdx.Value)
                        minIdx = idx;
                    if (!maxIdx.HasValue || idx > maxIdx.Value)
                        maxIdx = idx;
                }

                if (minIdx.HasValue && maxIdx.HasValue)
                {
                    int expectedStart = segment.ExpectedStartIndex;
                    int expectedEnd = segment.ExpectedStartIndex + segment.Events.Count - 1;

                    if (minIdx.Value != expectedStart || maxIdx.Value != expectedEnd)
                    {
                        segResult.IsCorrect = false;
                    }
                }

                if (segment.RequireInternalOrder && segResult.IsCorrect)
                {
                    for (int i = 0; i < segment.Events.Count - 1; i++)
                    {
                        var curr = segment.Events[i];
                        var next = segment.Events[i + 1];

                        if (playerIndexMap.TryGetValue(curr, out int currIdx) &&
                            playerIndexMap.TryGetValue(next, out int nextIdx))
                        {
                            if (currIdx >= nextIdx)
                            {
                                segResult.IsCorrect = false;
                                break;
                            }
                        }
                    }
                }

                if (!segResult.IsCorrect)
                {
                    result.IsFullyCorrect = false;
                    result.Errors.Add(new SegmentError
                    {
                        Segment = segment,
                        Message = $"分段 \"{segment.SegmentName}\" 顺序错误"
                    });
                }

                result.SegmentResults.Add(segResult);
            }

            result.CorrectSegmentCount = result.SegmentResults.Count(r => r.IsCorrect);
            result.TotalSegmentCount = _segments.Count;

            return result;
        }

        public AdjacencyValidationResult ValidateAdjacency(List<TimelineEventSO> playerOrder)
        {
            var result = new AdjacencyValidationResult();
            result.IsFullyCorrect = true;
            result.Errors = new List<AdjacencyError>();

            var playerIndexMap = new Dictionary<TimelineEventSO, int>();
            for (int i = 0; i < playerOrder.Count; i++)
            {
                playerIndexMap[playerOrder[i]] = i;
            }

            foreach (var rule in _adjacencyRules)
            {
                if (!playerIndexMap.TryGetValue(rule.EventA, out int idxA) ||
                    !playerIndexMap.TryGetValue(rule.EventB, out int idxB))
                {
                    continue;
                }

                bool areAdjacent = Mathf.Abs(idxA - idxB) == 1;
                bool correctOrder = rule.RequireSpecificOrder ?
                    (idxA < idxB && rule.Order == AdjacencyOrder.ABeforeB) ||
                    (idxB < idxA && rule.Order == AdjacencyOrder.BBeforeA) :
                    true;

                if (rule.MustBeAdjacent && !areAdjacent)
                {
                    result.IsFullyCorrect = false;
                    result.Errors.Add(new AdjacencyError
                    {
                        Rule = rule,
                        ErrorType = AdjacencyErrorType.NotAdjacent,
                        Message = $"相邻关系错误：\"{rule.EventA.EventName}\" 和 \"{rule.EventB.EventName}\" 应该相邻"
                    });
                }

                if (rule.RequireSpecificOrder && !correctOrder)
                {
                    result.IsFullyCorrect = false;
                    result.Errors.Add(new AdjacencyError
                    {
                        Rule = rule,
                        ErrorType = AdjacencyErrorType.WrongOrder,
                        Message = $"相邻顺序错误：{GetOrderErrorMessage(rule)}"
                    });
                }
            }

            return result;
        }

        private string GetOrderErrorMessage(AdjacencyRule rule)
        {
            if (rule.Order == AdjacencyOrder.ABeforeB)
            {
                return $"\"{rule.EventA.EventName}\" 应该在 \"{rule.EventB.EventName}\" 之前";
            }
            return $"\"{rule.EventB.EventName}\" 应该在 \"{rule.EventA.EventName}\" 之前";
        }

        public ComprehensiveValidationResult PerformComprehensiveValidation(List<TimelineEventSO> playerOrder)
        {
            var result = new ComprehensiveValidationResult();

            result.OrderValidation = ValidateFullOrder(playerOrder);
            result.BindingValidation = ValidateBindings(playerOrder);
            result.SegmentValidation = ValidateSegments(playerOrder);
            result.AdjacencyValidation = ValidateAdjacency(playerOrder);

            result.IsFullyCorrect =
                result.OrderValidation.IsFullyCorrect &&
                result.BindingValidation.IsFullyCorrect &&
                result.SegmentValidation.IsFullyCorrect &&
                result.AdjacencyValidation.IsFullyCorrect;

            result.AllErrors = new List<string>();
            result.AllErrors.AddRange(result.OrderValidation.Errors.Select(e => e.Message));
            result.AllErrors.AddRange(result.BindingValidation.Errors.Select(e => e.Message));
            result.AllErrors.AddRange(result.SegmentValidation.Errors.Select(e => e.Message));
            result.AllErrors.AddRange(result.AdjacencyValidation.Errors.Select(e => e.Message));

            int score = 0;

            if (result.OrderValidation.IsFullyCorrect)
            {
                score += _correctOrder.Count * _pointsPerCorrectPlacement;
            }
            else
            {
                int correctCount = 0;
                for (int i = 0; i < playerOrder.Count && i < _correctOrder.Count; i++)
                {
                    if (playerOrder[i] == _correctOrder[i])
                    {
                        correctCount++;
                    }
                }
                score += correctCount * _pointsPerCorrectPlacement;
            }

            score += result.BindingValidation.CorrectBindingCount * _pointsPerCorrectBinding;
            score += result.SegmentValidation.CorrectSegmentCount * _pointsPerCorrectSegment;

            if (result.IsFullyCorrect)
            {
                score += _bonusForPerfectOrder;
            }

            result.TotalScore = score;
            result.MaxPossibleScore = CalculateMaxScore();

            return result;
        }

        public int CalculateMaxScore()
        {
            int max = _correctOrder.Count * _pointsPerCorrectPlacement;
            max += _eventBindings.Count * _pointsPerCorrectBinding;
            max += _segments.Count * _pointsPerCorrectSegment;
            max += _bonusForPerfectOrder;
            return max;
        }

        public int CalculateScore(List<TimelineEventSO> playerOrder)
        {
            var result = PerformComprehensiveValidation(playerOrder);
            return result.TotalScore;
        }

        public bool IsOrderPerfect(List<TimelineEventSO> playerOrder)
        {
            if (playerOrder.Count != _correctOrder.Count)
                return false;

            for (int i = 0; i < playerOrder.Count; i++)
            {
                if (playerOrder[i] != _correctOrder[i])
                    return false;
            }

            return true;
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

    [System.Serializable]
    public class EventBinding
    {
        [Header("双向事件绑定")]
        [SerializeField] private TimelineEventSO _beforeEvent;
        [SerializeField] private TimelineEventSO _afterEvent;
        [SerializeField] private bool _mustBeAdjacent;
        [TextArea]
        [SerializeField] private string _bindingDescription;

        public TimelineEventSO BeforeEvent => _beforeEvent;
        public TimelineEventSO AfterEvent => _afterEvent;
        public bool MustBeAdjacent => _mustBeAdjacent;
        public string BindingDescription => _bindingDescription;
    }

    [System.Serializable]
    public class TimelineSegment
    {
        [Header("分段定义")]
        [SerializeField] private string _segmentName;
        [SerializeField] private int _expectedStartIndex;
        [SerializeField] private bool _requireInternalOrder;
        [SerializeField] private List<TimelineEventSO> _events = new List<TimelineEventSO>();
        [TextArea]
        [SerializeField] private string _segmentHint;

        public string SegmentName => _segmentName;
        public int ExpectedStartIndex => _expectedStartIndex;
        public bool RequireInternalOrder => _requireInternalOrder;
        public IReadOnlyList<TimelineEventSO> Events => _events;
        public string SegmentHint => _segmentHint;
    }

    [System.Serializable]
    public class AdjacencyRule
    {
        [Header("相邻事件规则")]
        [SerializeField] private TimelineEventSO _eventA;
        [SerializeField] private TimelineEventSO _eventB;
        [SerializeField] private bool _mustBeAdjacent;
        [SerializeField] private bool _requireSpecificOrder;
        [SerializeField] private AdjacencyOrder _order;
        [TextArea]
        [SerializeField] private string _ruleHint;

        public TimelineEventSO EventA => _eventA;
        public TimelineEventSO EventB => _eventB;
        public bool MustBeAdjacent => _mustBeAdjacent;
        public bool RequireSpecificOrder => _requireSpecificOrder;
        public AdjacencyOrder Order => _order;
        public string RuleHint => _ruleHint;
    }

    public enum AdjacencyOrder
    {
        ABeforeB,
        BBeforeA
    }

    public class TimelineValidationResult
    {
        public bool IsFullyCorrect;
        public List<TimelineValidationError> Errors;
    }

    public class TimelineValidationError
    {
        public TimelineErrorType ErrorType;
        public int PlayerIndex;
        public TimelineEventSO PlayerEvent;
        public TimelineEventSO ExpectedEvent;
        public string Message;
    }

    public enum TimelineErrorType
    {
        Incomplete,
        WrongPosition,
        Duplicate,
        Missing
    }

    public class BindingValidationResult
    {
        public bool IsFullyCorrect;
        public List<BindingError> Errors;
        public int CorrectBindingCount;
        public int TotalBindingCount;
    }

    public class BindingError
    {
        public EventBinding Binding;
        public BindingErrorType ErrorType;
        public string Message;
    }

    public enum BindingErrorType
    {
        WrongOrder,
        NotAdjacent
    }

    public class SegmentValidationResult
    {
        public bool IsFullyCorrect;
        public List<SegmentError> Errors;
        public List<SegmentIndividualResult> SegmentResults;
        public int CorrectSegmentCount;
        public int TotalSegmentCount;
    }

    public class SegmentIndividualResult
    {
        public TimelineSegment Segment;
        public bool IsCorrect;
    }

    public class SegmentError
    {
        public TimelineSegment Segment;
        public string Message;
    }

    public class AdjacencyValidationResult
    {
        public bool IsFullyCorrect;
        public List<AdjacencyError> Errors;
    }

    public class AdjacencyError
    {
        public AdjacencyRule Rule;
        public AdjacencyErrorType ErrorType;
        public string Message;
    }

    public enum AdjacencyErrorType
    {
        NotAdjacent,
        WrongOrder
    }

    public class ComprehensiveValidationResult
    {
        public bool IsFullyCorrect;
        public TimelineValidationResult OrderValidation;
        public BindingValidationResult BindingValidation;
        public SegmentValidationResult SegmentValidation;
        public AdjacencyValidationResult AdjacencyValidation;
        public List<string> AllErrors;
        public int TotalScore;
        public int MaxPossibleScore;

        public float ScorePercentage => MaxPossibleScore > 0 ? (float)TotalScore / MaxPossibleScore : 0f;

        public List<string> GetDetailedErrorReport()
        {
            var report = new List<string>();

            if (OrderValidation?.Errors != null && OrderValidation.Errors.Count > 0)
            {
                report.Add("【顺序错误】");
                foreach (var error in OrderValidation.Errors)
                {
                    report.Add($"  - {error.Message}");
                }
            }

            if (BindingValidation?.Errors != null && BindingValidation.Errors.Count > 0)
            {
                report.Add("【绑定关系错误】");
                foreach (var error in BindingValidation.Errors)
                {
                    report.Add($"  - {error.Message}");
                }
            }

            if (SegmentValidation?.Errors != null && SegmentValidation.Errors.Count > 0)
            {
                report.Add("【分段错误】");
                foreach (var error in SegmentValidation.Errors)
                {
                    report.Add($"  - {error.Message}");
                    if (error.Segment != null && !string.IsNullOrEmpty(error.Segment.SegmentHint))
                    {
                        report.Add($"    提示：{error.Segment.SegmentHint}");
                    }
                }
            }

            if (AdjacencyValidation?.Errors != null && AdjacencyValidation.Errors.Count > 0)
            {
                report.Add("【相邻关系错误】");
                foreach (var error in AdjacencyValidation.Errors)
                {
                    report.Add($"  - {error.Message}");
                    if (error.Rule != null && !string.IsNullOrEmpty(error.Rule.RuleHint))
                    {
                        report.Add($"    提示：{error.Rule.RuleHint}");
                    }
                }
            }

            return report;
        }
    }
}
