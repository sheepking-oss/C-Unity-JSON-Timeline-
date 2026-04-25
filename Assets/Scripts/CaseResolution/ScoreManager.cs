using System;
using System.Collections.Generic;
using UnityEngine;
using DetectiveGame.Core;
using DetectiveGame.Evidence;
using DetectiveGame.Timeline;
using DetectiveGame.Deduction;
using DetectiveGame.Investigation;

namespace DetectiveGame.CaseResolution
{
    public class ScoreManager : MonoBehaviour, ICaseAware
    {
        public static ScoreManager Instance { get; private set; }

        public event Action<int, int> OnScoreUpdated;
        public event Action<CaseOutcome> OnCaseClosed;
        public event Action OnScoreCleared;

        private CaseDataSO _currentCase;
        private int _totalScore;
        private int _maxPossibleScore;
        private ScoreBreakdown _currentBreakdown;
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
            if (currentCase.CaseData != null)
            {
                currentCase.Outcome = CaseOutcome.InProgress;
            }
        }

        public void LoadStateFromCase(CaseInstance currentCase)
        {
            if (currentCase.CaseData != null)
            {
                InitializeForCase(currentCase.CaseData);
            }
        }

        public void ClearAllStates()
        {
            _currentCase = null;
            _totalScore = 0;
            _maxPossibleScore = 0;
            _currentBreakdown = null;
            OnScoreCleared?.Invoke();
        }

        public void InitializeForCase(CaseDataSO currentCase)
        {
            _currentCase = currentCase;
            _totalScore = 0;
            _currentBreakdown = new ScoreBreakdown();
            CalculateMaxPossibleScore();
        }

        private void CalculateMaxPossibleScore()
        {
            _maxPossibleScore = 0;

            if (_currentCase == null) return;

            if (_currentCase.DeductionBoard != null)
            {
                var board = _currentCase.DeductionBoard;
                _maxPossibleScore += board.CorrectRelationships.Count * board.PointsPerCorrectRelationship;
                _maxPossibleScore += board.DeductionNodes.Count * board.PointsPerCorrectDeduction;
                _maxPossibleScore += board.PointsForCorrectSuspect;
                _maxPossibleScore += board.PointsForCorrectMethod;
                _maxPossibleScore += board.PointsForCorrectMotive;
            }

            if (_currentCase.TimelineData != null)
            {
                _maxPossibleScore += _currentCase.TimelineData.CorrectOrder.Count *
                                      _currentCase.TimelineData.PointsPerCorrectPlacement;
                _maxPossibleScore += _currentCase.TimelineData.BonusForPerfectOrder;
            }

            var contradictionSystem = ContradictionSystem.Instance;
            if (contradictionSystem != null)
            {
                _maxPossibleScore += contradictionSystem.GetTotalPossibleContradictionPoints(_currentCase);
            }

            foreach (var answerKey in _currentCase.AnswerKeys)
            {
                _maxPossibleScore += answerKey.PointValue;
            }
        }

        public ScoreBreakdown CalculateCurrentBreakdown()
        {
            var breakdown = new ScoreBreakdown();

            if (_currentCase == null) return breakdown;

            var deductionManager = DeductionManager.Instance;
            if (deductionManager != null && _currentCase.DeductionBoard != null)
            {
                breakdown.RelationshipScore = deductionManager.CalculateTotalRelationshipScore();
                breakdown.DeductionNodeScore = deductionManager.CalculateTotalDeductionScore();
                breakdown.JudgementScore = deductionManager.CalculateJudgementScore();
            }

            var timelineManager = TimelineManager.Instance;
            if (timelineManager != null && _currentCase.TimelineData != null)
            {
                breakdown.TimelineScore = timelineManager.GetCurrentScore();
            }

            var evidenceManager = EvidenceManager.Instance;
            if (evidenceManager != null)
            {
                breakdown.ContradictionScore = evidenceManager.GetTotalContradictionPoints();
            }

            breakdown.Total = breakdown.RelationshipScore +
                              breakdown.DeductionNodeScore +
                              breakdown.JudgementScore +
                              breakdown.TimelineScore +
                              breakdown.ContradictionScore;

            _currentBreakdown = breakdown;
            return breakdown;
        }

        public int GetCurrentTotalScore()
        {
            CalculateCurrentBreakdown();
            return _currentBreakdown.Total;
        }

        public int GetMaxPossibleScore()
        {
            return _maxPossibleScore;
        }

        public float GetScorePercentage()
        {
            if (_maxPossibleScore == 0) return 0f;
            return (float)GetCurrentTotalScore() / _maxPossibleScore;
        }

        public CaseRating GetRating()
        {
            float percentage = GetScorePercentage();

            if (percentage >= 0.9f) return CaseRating.S;
            if (percentage >= 0.75f) return CaseRating.A;
            if (percentage >= 0.5f) return CaseRating.B;
            return CaseRating.C;
        }

        public bool IsPerfectScore()
        {
            return GetCurrentTotalScore() >= _currentCase?.PerfectScoreThreshold ?? _maxPossibleScore;
        }

        public CaseResolutionResult CloseCase()
        {
            var breakdown = CalculateCurrentBreakdown();
            bool isPerfect = IsPerfectScore();

            var result = new CaseResolutionResult
            {
                ScoreBreakdown = breakdown,
                TotalScore = breakdown.Total,
                MaxScore = _maxPossibleScore,
                Rating = GetRating(),
                IsPerfectEnding = isPerfect,
                EndingText = isPerfect ? _currentCase.PerfectEndingText : _currentCase.NormalEndingText,
                Timestamp = DateTime.Now
            };

            _totalScore = breakdown.Total;
            OnScoreUpdated?.Invoke(breakdown.Total, _maxPossibleScore);
            OnCaseClosed?.Invoke(isPerfect ? CaseOutcome.ClosedPerfect : CaseOutcome.ClosedNormal);

            return result;
        }

        public ScoreBreakdown CurrentBreakdown => _currentBreakdown;
    }

    [System.Serializable]
    public class ScoreBreakdown
    {
        public int RelationshipScore;
        public int DeductionNodeScore;
        public int JudgementScore;
        public int TimelineScore;
        public int ContradictionScore;
        public int Total;
    }

    public enum CaseRating
    {
        C,
        B,
        A,
        S
    }

    public class CaseResolutionResult
    {
        public ScoreBreakdown ScoreBreakdown;
        public int TotalScore;
        public int MaxScore;
        public CaseRating Rating;
        public bool IsPerfectEnding;
        public string EndingText;
        public DateTime Timestamp;
    }
}
