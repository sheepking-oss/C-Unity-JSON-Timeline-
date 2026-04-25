using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using DetectiveGame.Core;

namespace DetectiveGame.Evidence
{
    public class EvidenceManager : MonoBehaviour, ICaseAware
    {
        public static EvidenceManager Instance { get; private set; }

        public event Action<EvidenceDataSO> OnEvidenceAdded;
        public event Action<EvidenceDataSO> OnEvidenceUpdated;
        public event Action<EvidenceDataSO, EvidenceDataSO, string> OnContradictionFound;
        public event Action OnEvidenceCleared;

        private Dictionary<string, EvidenceState> _evidenceStates = new Dictionary<string, EvidenceState>();
        private List<ContradictionRecord> _discoveredContradictions = new List<ContradictionRecord>();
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
            var state = currentCase.EvidenceState;
            state.EvidenceStates.Clear();
            state.DiscoveredContradictions.Clear();

            foreach (var kvp in _evidenceStates)
            {
                state.EvidenceStates[kvp.Key] = new EvidenceStateEntry
                {
                    IsCollected = kvp.Value.IsCollected,
                    RevealedDetails = kvp.Value.RevealedDetails.ToList(),
                    IsExhausted = kvp.Value.IsExhausted
                };
            }

            foreach (var record in _discoveredContradictions)
            {
                state.DiscoveredContradictions.Add(new ContradictionRecordEntry
                {
                    Evidence1Id = record.Evidence1.EvidenceId,
                    Evidence2Id = record.Evidence2.EvidenceId,
                    Description = record.Description,
                    Points = record.Points
                });
            }

            state.TotalContradictionPoints = GetTotalContradictionPoints();
        }

        public void LoadStateFromCase(CaseInstance currentCase)
        {
            var state = currentCase.EvidenceState;
            if (state.EvidenceStates.Count == 0) return;

            var evidenceLookup = new Dictionary<string, EvidenceDataSO>();
            if (currentCase.CaseData != null)
            {
                foreach (var ev in currentCase.CaseData.AllEvidence)
                {
                    evidenceLookup[ev.EvidenceId] = ev;
                }
            }

            var evidenceStateData = new EvidenceStateData
            {
                EvidenceStates = state.EvidenceStates,
                DiscoveredContradictions = state.DiscoveredContradictions
            };

            LoadEvidenceStateData(evidenceStateData, evidenceLookup);
        }

        public void ClearAllStates()
        {
            _evidenceStates.Clear();
            _discoveredContradictions.Clear();
            OnEvidenceCleared?.Invoke();
        }

        public void InitializeEvidence(IEnumerable<EvidenceDataSO> allEvidence)
        {
            _evidenceStates.Clear();
            foreach (var evidence in allEvidence)
            {
                _evidenceStates[evidence.EvidenceId] = new EvidenceState
                {
                    Evidence = evidence,
                    IsCollected = false,
                    RevealedDetails = new HashSet<string>(),
                    IsExhausted = false
                };
            }
        }

        public bool AddEvidence(EvidenceDataSO evidence)
        {
            if (!_evidenceStates.TryGetValue(evidence.EvidenceId, out var state))
            {
                return false;
            }

            if (state.IsCollected)
            {
                return false;
            }

            state.IsCollected = true;
            foreach (var detail in evidence.Details.Where(d => d.IsInitiallyVisible))
            {
                state.RevealedDetails.Add(detail.DetailTitle);
            }

            OnEvidenceAdded?.Invoke(evidence);
            return true;
        }

        public bool IsEvidenceCollected(EvidenceDataSO evidence)
        {
            return _evidenceStates.TryGetValue(evidence.EvidenceId, out var state) && state.IsCollected;
        }

        public List<EvidenceDataSO> GetCollectedEvidence()
        {
            return _evidenceStates.Values
                .Where(s => s.IsCollected)
                .Select(s => s.Evidence)
                .ToList();
        }

        public List<EvidenceDataSO> GetCollectedEvidenceByCategory(EvidenceCategory category)
        {
            return GetCollectedEvidence()
                .Where(e => e.Category == category)
                .ToList();
        }

        public bool RevealDetail(EvidenceDataSO evidence, string detailTitle)
        {
            if (!_evidenceStates.TryGetValue(evidence.EvidenceId, out var state))
            {
                return false;
            }

            if (state.RevealedDetails.Contains(detailTitle))
            {
                return false;
            }

            var detail = evidence.Details.FirstOrDefault(d => d.DetailTitle == detailTitle);
            if (detail == null)
            {
                return false;
            }

            foreach (var required in detail.RequiredEvidenceToReveal)
            {
                if (!IsEvidenceCollected(required))
                {
                    return false;
                }
            }

            state.RevealedDetails.Add(detailTitle);
            OnEvidenceUpdated?.Invoke(evidence);
            return true;
        }

        public bool IsDetailRevealed(EvidenceDataSO evidence, string detailTitle)
        {
            if (!_evidenceStates.TryGetValue(evidence.EvidenceId, out var state))
            {
                return false;
            }
            return state.RevealedDetails.Contains(detailTitle);
        }

        public bool CheckContradiction(EvidenceDataSO evidence1, EvidenceDataSO evidence2)
        {
            var pair = evidence1.ContradictsWith.FirstOrDefault(c => c.ContradictingEvidence == evidence2);
            if (pair != null)
            {
                if (!IsContradictionDiscovered(evidence1, evidence2))
                {
                    _discoveredContradictions.Add(new ContradictionRecord
                    {
                        Evidence1 = evidence1,
                        Evidence2 = evidence2,
                        Description = pair.ContradictionDescription,
                        Points = pair.ContradictionPointValue
                    });
                    OnContradictionFound?.Invoke(evidence1, evidence2, pair.ContradictionDescription);
                }
                return true;
            }

            pair = evidence2.ContradictsWith.FirstOrDefault(c => c.ContradictingEvidence == evidence1);
            if (pair != null)
            {
                if (!IsContradictionDiscovered(evidence1, evidence2))
                {
                    _discoveredContradictions.Add(new ContradictionRecord
                    {
                        Evidence1 = evidence2,
                        Evidence2 = evidence1,
                        Description = pair.ContradictionDescription,
                        Points = pair.ContradictionPointValue
                    });
                    OnContradictionFound?.Invoke(evidence2, evidence1, pair.ContradictionDescription);
                }
                return true;
            }

            return false;
        }

        public bool IsContradictionDiscovered(EvidenceDataSO evidence1, EvidenceDataSO evidence2)
        {
            return _discoveredContradictions.Any(c =>
                (c.Evidence1 == evidence1 && c.Evidence2 == evidence2) ||
                (c.Evidence1 == evidence2 && c.Evidence2 == evidence1));
        }

        public int GetTotalContradictionPoints()
        {
            return _discoveredContradictions.Sum(c => c.Points);
        }

        public List<ContradictionRecord> GetDiscoveredContradictions()
        {
            return new List<ContradictionRecord>(_discoveredContradictions);
        }

        public void MarkEvidenceExhausted(EvidenceDataSO evidence)
        {
            if (_evidenceStates.TryGetValue(evidence.EvidenceId, out var state))
            {
                state.IsExhausted = true;
            }
        }

        public bool IsEvidenceExhausted(EvidenceDataSO evidence)
        {
            return _evidenceStates.TryGetValue(evidence.EvidenceId, out var state) && state.IsExhausted;
        }

        public EvidenceStateData GetEvidenceStateData()
        {
            var data = new EvidenceStateData();
            foreach (var kvp in _evidenceStates)
            {
                data.EvidenceStates.Add(kvp.Key, new EvidenceStateEntry
                {
                    IsCollected = kvp.Value.IsCollected,
                    RevealedDetails = kvp.Value.RevealedDetails.ToList(),
                    IsExhausted = kvp.Value.IsExhausted
                });
            }
            data.DiscoveredContradictions = _discoveredContradictions
                .Select(c => new ContradictionRecordEntry
                {
                    Evidence1Id = c.Evidence1.EvidenceId,
                    Evidence2Id = c.Evidence2.EvidenceId,
                    Description = c.Description,
                    Points = c.Points
                })
                .ToList();
            return data;
        }

        public void LoadEvidenceStateData(EvidenceStateData data, Dictionary<string, EvidenceDataSO> evidenceLookup)
        {
            _evidenceStates.Clear();
            foreach (var kvp in data.EvidenceStates)
            {
                if (evidenceLookup.TryGetValue(kvp.Key, out var evidence))
                {
                    _evidenceStates[kvp.Key] = new EvidenceState
                    {
                        Evidence = evidence,
                        IsCollected = kvp.Value.IsCollected,
                        RevealedDetails = new HashSet<string>(kvp.Value.RevealedDetails),
                        IsExhausted = kvp.Value.IsExhausted
                    };
                }
            }

            _discoveredContradictions.Clear();
            foreach (var entry in data.DiscoveredContradictions)
            {
                if (evidenceLookup.TryGetValue(entry.Evidence1Id, out var e1) &&
                    evidenceLookup.TryGetValue(entry.Evidence2Id, out var e2))
                {
                    _discoveredContradictions.Add(new ContradictionRecord
                    {
                        Evidence1 = e1,
                        Evidence2 = e2,
                        Description = entry.Description,
                        Points = entry.Points
                    });
                }
            }
        }
    }

    public class EvidenceState
    {
        public EvidenceDataSO Evidence;
        public bool IsCollected;
        public HashSet<string> RevealedDetails;
        public bool IsExhausted;
    }

    public class ContradictionRecord
    {
        public EvidenceDataSO Evidence1;
        public EvidenceDataSO Evidence2;
        public string Description;
        public int Points;
    }

    [System.Serializable]
    public class EvidenceStateData
    {
        public Dictionary<string, EvidenceStateEntry> EvidenceStates = new Dictionary<string, EvidenceStateEntry>();
        public List<ContradictionRecordEntry> DiscoveredContradictions = new List<ContradictionRecordEntry>();
    }

    [System.Serializable]
    public class EvidenceStateEntry
    {
        public bool IsCollected;
        public List<string> RevealedDetails;
        public bool IsExhausted;
    }

    [System.Serializable]
    public class ContradictionRecordEntry
    {
        public string Evidence1Id;
        public string Evidence2Id;
        public string Description;
        public int Points;
    }
}
