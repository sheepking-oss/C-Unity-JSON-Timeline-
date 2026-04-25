using System;
using System.Collections.Generic;
using UnityEngine;
using DetectiveGame.Core;
using DetectiveGame.Evidence;

namespace DetectiveGame.Investigation
{
    public class ContradictionSystem : MonoBehaviour, ICaseAware
    {
        public static ContradictionSystem Instance { get; private set; }

        public event Action<EvidenceDataSO, EvidenceDataSO, string> OnContradictionDetected;
        public event Action<int> OnContradictionScoreUpdated;
        public event Action OnContradictionModeStarted;
        public event Action OnContradictionModeEnded;
        public event Action OnContradictionCleared;

        private bool _isInContradictionMode;
        private EvidenceDataSO _selectedEvidence1;
        private EvidenceDataSO _selectedEvidence2;
        private int _totalContradictionPoints;
        private List<ContradictionAttempt> _contradictionHistory = new List<ContradictionAttempt>();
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
            var evidenceState = currentCase.EvidenceState;
            evidenceState.TotalContradictionPoints = _totalContradictionPoints;
        }

        public void LoadStateFromCase(CaseInstance currentCase)
        {
            var evidenceState = currentCase.EvidenceState;
            _totalContradictionPoints = evidenceState.TotalContradictionPoints;
        }

        public void ClearAllStates()
        {
            _isInContradictionMode = false;
            _selectedEvidence1 = null;
            _selectedEvidence2 = null;
            _totalContradictionPoints = 0;
            _contradictionHistory.Clear();
            OnContradictionCleared?.Invoke();
        }

        public void StartContradictionMode()
        {
            _isInContradictionMode = true;
            _selectedEvidence1 = null;
            _selectedEvidence2 = null;
            OnContradictionModeStarted?.Invoke();
        }

        public void EndContradictionMode()
        {
            _isInContradictionMode = false;
            _selectedEvidence1 = null;
            _selectedEvidence2 = null;
            OnContradictionModeEnded?.Invoke();
        }

        public bool SelectEvidenceForContradiction(EvidenceDataSO evidence)
        {
            if (!_isInContradictionMode) return false;

            var evidenceManager = EvidenceManager.Instance;
            if (evidenceManager == null) return false;

            if (!evidenceManager.IsEvidenceCollected(evidence)) return false;

            if (_selectedEvidence1 == null)
            {
                _selectedEvidence1 = evidence;
                return true;
            }

            if (_selectedEvidence2 == null)
            {
                if (_selectedEvidence1 == evidence) return false;

                _selectedEvidence2 = evidence;
                return true;
            }

            return false;
        }

        public void ClearSelection()
        {
            _selectedEvidence1 = null;
            _selectedEvidence2 = null;
        }

        public bool AttemptContradiction()
        {
            if (!_isInContradictionMode) return false;
            if (_selectedEvidence1 == null || _selectedEvidence2 == null) return false;

            var evidenceManager = EvidenceManager.Instance;
            if (evidenceManager == null) return false;

            var attempt = new ContradictionAttempt
            {
                Evidence1 = _selectedEvidence1,
                Evidence2 = _selectedEvidence2,
                Timestamp = DateTime.Now
            };

            bool success = evidenceManager.CheckContradiction(_selectedEvidence1, _selectedEvidence2);

            if (success)
            {
                var contradictions = evidenceManager.GetDiscoveredContradictions();
                var discovered = contradictions.Find(c =>
                    (c.Evidence1 == _selectedEvidence1 && c.Evidence2 == _selectedEvidence2) ??
                    contradictions.Find(c => c.Evidence1 == _selectedEvidence2 && c.Evidence2 == _selectedEvidence1);

                if (discovered != null)
                {
                    _totalContradictionPoints += discovered.Points;
                    attempt.WasSuccessful = true;
                    attempt.PointsEarned = discovered.Points;
                    attempt.Description = discovered.Description;

                    OnContradictionDetected?.Invoke(_selectedEvidence1, _selectedEvidence2, discovered.Description);
                    OnContradictionScoreUpdated?.Invoke(_totalContradictionPoints);
                }
            }
            else
            {
                attempt.WasSuccessful = false;
                attempt.Description = "没有发现矛盾。";
            }

            _contradictionHistory.Add(attempt);

            ClearSelection();
            return success;
        }

        public bool IsInContradictionMode => _isInContradictionMode;
        public EvidenceDataSO SelectedEvidence1 => _selectedEvidence1;
        public EvidenceDataSO SelectedEvidence2 => _selectedEvidence2;
        public int TotalContradictionPoints => _totalContradictionPoints;

        public bool HasDiscoveredContradiction(EvidenceDataSO e1, EvidenceDataSO e2)
        {
            var evidenceManager = EvidenceManager.Instance;
            return evidenceManager != null && evidenceManager.IsContradictionDiscovered(e1, e2);
        }

        public List<ContradictionAttempt> GetContradictionHistory()
        {
            return new List<ContradictionAttempt>(_contradictionHistory);
        }

        public int GetTotalPossibleContradictionPoints(CaseDataSO currentCase)
        {
            if (currentCase == null) return 0;

            HashSet<string> countedPairs = new HashSet<string>();
            int total = 0;

            foreach (var evidence in currentCase.AllEvidence)
            {
                foreach (var contradiction in evidence.ContradictsWith)
                {
                    string pairKey = GetPairKey(evidence.EvidenceId, contradiction.ContradictingEvidence.EvidenceId);
                    if (!countedPairs.Contains(pairKey))
                    {
                        total += contradiction.ContradictionPointValue;
                        countedPairs.Add(pairKey);
                    }
                }
            }

            return total;
        }

        private string GetPairKey(string id1, string id2)
        {
            return string.CompareOrdinal(id1, id2) < 0 ? $"{id1}_{id2}" : $"{id2}_{id1}";
        }

        public ContradictionSystemData GetContradictionData()
        {
            var data = new ContradictionSystemData();
            data.TotalContradictionPoints = _totalContradictionPoints;
            data.History = _contradictionHistory
                .Select(a => new ContradictionAttemptEntry
                {
                    Evidence1Id = a.Evidence1?.EvidenceId ?? "",
                    Evidence2Id = a.Evidence2?.EvidenceId ?? "",
                    WasSuccessful = a.WasSuccessful,
                    PointsEarned = a.PointsEarned,
                    Description = a.Description
                })
                .ToList();
            return data;
        }

        public void LoadContradictionData(ContradictionSystemData data)
        {
            _totalContradictionPoints = data.TotalContradictionPoints;
            _contradictionHistory.Clear();
        }
    }

    public class ContradictionAttempt
    {
        public EvidenceDataSO Evidence1;
        public EvidenceDataSO Evidence2;
        public bool WasSuccessful;
        public int PointsEarned;
        public string Description;
        public DateTime Timestamp;
    }

    [System.Serializable]
    public class ContradictionSystemData
    {
        public int TotalContradictionPoints;
        public List<ContradictionAttemptEntry> History = new List<ContradictionAttemptEntry>();
    }

    [System.Serializable]
    public class ContradictionAttemptEntry
    {
        public string Evidence1Id;
        public string Evidence2Id;
        public bool WasSuccessful;
        public int PointsEarned;
        public string Description;
    }
}
