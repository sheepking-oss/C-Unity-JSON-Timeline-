using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using DetectiveGame.Core;
using DetectiveGame.Evidence;
using DetectiveGame.Witness;

namespace DetectiveGame.Investigation
{
    public class InvestigationManager : MonoBehaviour, ICaseAware
    {
        public static InvestigationManager Instance { get; private set; }

        public event Action<SceneDataSO> OnSceneChanged;
        public event Action<SceneDataSO> OnSceneUnlocked;
        public event Action<InvestigationPointDataSO> OnPointInvestigated;
        public event Action<EvidenceDataSO> OnEvidenceFromInvestigation;
        public event Action<WitnessDataSO> OnWitnessFromInvestigation;
        public event Action OnInvestigationCleared;

        private CaseDataSO _currentCase;
        private SceneDataSO _currentScene;
        private Dictionary<string, SceneState> _sceneStates = new Dictionary<string, SceneState>();
        private Dictionary<string, PointState> _pointStates = new Dictionary<string, PointState>();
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
            var state = currentCase.InvestigationState;
            state.SceneStates.Clear();
            state.PointStates.Clear();

            foreach (var kvp in _sceneStates)
            {
                state.SceneStates[kvp.Key] = new SceneStateEntry
                {
                    IsUnlocked = kvp.Value.IsUnlocked,
                    VisitCount = kvp.Value.VisitCount
                };
            }

            foreach (var kvp in _pointStates)
            {
                state.PointStates[kvp.Key] = new PointStateEntry
                {
                    Status = kvp.Value.Status
                };
            }

            state.CurrentSceneId = _currentScene?.SceneId ?? "";
        }

        public void LoadStateFromCase(CaseInstance currentCase)
        {
            var state = currentCase.InvestigationState;
            if (state.SceneStates.Count == 0 && state.PointStates.Count == 0) return;

            var sceneLookup = new Dictionary<string, SceneDataSO>();
            var pointLookup = new Dictionary<string, InvestigationPointDataSO>();

            if (currentCase.CaseData != null)
            {
                foreach (var scene in currentCase.CaseData.Scenes)
                {
                    sceneLookup[scene.SceneId] = scene;
                    foreach (var point in scene.InvestigationPoints)
                    {
                        pointLookup[point.Id] = point;
                    }
                }
            }

            var investigationStateData = new InvestigationStateData
            {
                CurrentSceneId = state.CurrentSceneId,
                SceneStates = state.SceneStates,
                PointStates = state.PointStates
            };

            LoadInvestigationStateData(investigationStateData, currentCase.CaseData, sceneLookup, pointLookup);
        }

        public void ClearAllStates()
        {
            _currentCase = null;
            _currentScene = null;
            _sceneStates.Clear();
            _pointStates.Clear();
            OnInvestigationCleared?.Invoke();
        }

        public void InitializeInvestigation(CaseDataSO currentCase)
        {
            _currentCase = currentCase;
            _sceneStates.Clear();
            _pointStates.Clear();

            if (currentCase == null) return;

            foreach (var scene in currentCase.Scenes)
            {
                _sceneStates[scene.SceneId] = new SceneState
                {
                    Scene = scene,
                    IsUnlocked = scene.IsInitiallyUnlocked,
                    VisitCount = 0
                };

                foreach (var point in scene.InvestigationPoints)
                {
                    _pointStates[point.Id] = new PointState
                    {
                        Point = point,
                        Status = point.RequiredEvidence.Count == 0
                            ? InvestigationStatus.Available
                            : InvestigationStatus.Locked
                    };
                }

                if (scene.IsInitiallyUnlocked)
                {
                    OnSceneUnlocked?.Invoke(scene);
                }
            }
        }

        public bool IsSceneUnlocked(SceneDataSO scene)
        {
            return _sceneStates.TryGetValue(scene.SceneId, out var state) && state.IsUnlocked;
        }

        public bool TryUnlockScene(SceneDataSO scene)
        {
            if (!_sceneStates.TryGetValue(scene.SceneId, out var state))
            {
                return false;
            }

            if (state.IsUnlocked)
            {
                return false;
            }

            var evidenceManager = EvidenceManager.Instance;
            if (evidenceManager == null)
            {
                return false;
            }

            foreach (var required in scene.RequiredEvidenceToUnlock)
            {
                if (!evidenceManager.IsEvidenceCollected(required))
                {
                    return false;
                }
            }

            state.IsUnlocked = true;
            OnSceneUnlocked?.Invoke(scene);
            return true;
        }

        public List<SceneDataSO> GetUnlockedScenes()
        {
            return _sceneStates.Values
                .Where(s => s.IsUnlocked)
                .Select(s => s.Scene)
                .ToList();
        }

        public void ChangeScene(SceneDataSO scene)
        {
            if (!IsSceneUnlocked(scene))
            {
                return;
            }

            _currentScene = scene;

            if (_sceneStates.TryGetValue(scene.SceneId, out var state))
            {
                state.VisitCount++;
            }

            OnSceneChanged?.Invoke(scene);
        }

        public SceneDataSO CurrentScene => _currentScene;

        public InvestigationStatus GetPointStatus(InvestigationPointDataSO point)
        {
            return _pointStates.TryGetValue(point.Id, out var state) ? state.Status : InvestigationStatus.Locked;
        }

        public void UpdatePointStatuses()
        {
            var evidenceManager = EvidenceManager.Instance;
            if (evidenceManager == null) return;

            foreach (var kvp in _pointStates)
            {
                if (kvp.Value.Status == InvestigationStatus.Locked)
                {
                    bool allRequired = true;
                    foreach (var required in kvp.Value.Point.RequiredEvidence)
                    {
                        if (!evidenceManager.IsEvidenceCollected(required))
                        {
                            allRequired = false;
                            break;
                        }
                    }

                    if (allRequired)
                    {
                        kvp.Value.Status = InvestigationStatus.Available;
                    }
                }
            }
        }

        public bool InvestigatePoint(InvestigationPointDataSO point)
        {
            if (!_pointStates.TryGetValue(point.Id, out var state))
            {
                return false;
            }

            if (state.Status == InvestigationStatus.Locked)
            {
                return false;
            }

            if (state.Status == InvestigationStatus.Investigated)
            {
                return false;
            }

            state.Status = InvestigationStatus.Investigated;

            var evidenceManager = EvidenceManager.Instance;
            var dialogueManager = DialogueManager.Instance;

            foreach (var evidence in point.EvidenceObtained)
            {
                if (evidenceManager != null)
                {
                    evidenceManager.AddEvidence(evidence);
                    OnEvidenceFromInvestigation?.Invoke(evidence);
                }
            }

            foreach (var witness in point.WitnessUnlocked)
            {
                if (dialogueManager != null)
                {
                    dialogueManager.TryUnlockWitness(witness);
                    OnWitnessFromInvestigation?.Invoke(witness);
                }
            }

            foreach (var scene in point.SceneUnlocked)
            {
                TryUnlockScene(scene);
            }

            OnPointInvestigated?.Invoke(point);
            UpdatePointStatuses();

            return true;
        }

        public List<InvestigationPointDataSO> GetAvailablePointsInCurrentScene()
        {
            if (_currentScene == null) return new List<InvestigationPointDataSO>();

            return _currentScene.InvestigationPoints
                .Where(p => GetPointStatus(p) == InvestigationStatus.Available)
                .ToList();
        }

        public int GetVisitCount(SceneDataSO scene)
        {
            return _sceneStates.TryGetValue(scene.SceneId, out var state) ? state.VisitCount : 0;
        }

        public float GetSceneCompletionPercentage(SceneDataSO scene)
        {
            if (scene == null) return 0f;

            int totalPoints = scene.InvestigationPoints.Count;
            if (totalPoints == 0) return 1f;

            int investigatedCount = 0;
            foreach (var point in scene.InvestigationPoints)
            {
                if (GetPointStatus(point) == InvestigationStatus.Investigated)
                {
                    investigatedCount++;
                }
            }

            return (float)investigatedCount / totalPoints;
        }

        public float GetOverallInvestigationProgress()
        {
            if (_currentCase == null) return 0f;

            int totalPoints = 0;
            int investigatedCount = 0;

            foreach (var scene in _currentCase.Scenes)
            {
                if (IsSceneUnlocked(scene))
                {
                    totalPoints += scene.InvestigationPoints.Count;
                    foreach (var point in scene.InvestigationPoints)
                    {
                        if (GetPointStatus(point) == InvestigationStatus.Investigated)
                        {
                            investigatedCount++;
                        }
                    }
                }
            }

            return totalPoints > 0 ? (float)investigatedCount / totalPoints : 0f;
        }

        public InvestigationStateData GetInvestigationStateData()
        {
            var data = new InvestigationStateData();
            data.CurrentSceneId = _currentScene?.SceneId ?? "";

            foreach (var kvp in _sceneStates)
            {
                data.SceneStates.Add(kvp.Key, new SceneStateEntry
                {
                    IsUnlocked = kvp.Value.IsUnlocked,
                    VisitCount = kvp.Value.VisitCount
                });
            }

            foreach (var kvp in _pointStates)
            {
                data.PointStates.Add(kvp.Key, new PointStateEntry
                {
                    Status = kvp.Value.Status
                });
            }

            return data;
        }

        public void LoadInvestigationStateData(InvestigationStateData data, CaseDataSO currentCase,
            Dictionary<string, SceneDataSO> sceneLookup,
            Dictionary<string, InvestigationPointDataSO> pointLookup)
        {
            _currentCase = currentCase;

            _sceneStates.Clear();
            foreach (var scene in currentCase.Scenes)
            {
                if (data.SceneStates.TryGetValue(scene.SceneId, out var entry))
                {
                    _sceneStates[scene.SceneId] = new SceneState
                    {
                        Scene = scene,
                        IsUnlocked = entry.IsUnlocked,
                        VisitCount = entry.VisitCount
                    };
                }
            }

            _pointStates.Clear();
            foreach (var scene in currentCase.Scenes)
            {
                foreach (var point in scene.InvestigationPoints)
                {
                    if (data.PointStates.TryGetValue(point.Id, out var entry))
                    {
                        _pointStates[point.Id] = new PointState
                        {
                            Point = point,
                            Status = entry.Status
                        };
                    }
                }
            }

            if (sceneLookup.TryGetValue(data.CurrentSceneId, out _currentScene);
        }
    }

    public class SceneState
    {
        public SceneDataSO Scene;
        public bool IsUnlocked;
        public int VisitCount;
    }

    public class PointState
    {
        public InvestigationPointDataSO Point;
        public InvestigationStatus Status;
    }

    [System.Serializable]
    public class InvestigationStateData
    {
        public string CurrentSceneId;
        public Dictionary<string, SceneStateEntry> SceneStates = new Dictionary<string, SceneStateEntry>();
        public Dictionary<string, PointStateEntry> PointStates = new Dictionary<string, PointStateEntry>();
    }

    [System.Serializable]
    public class SceneStateEntry
    {
        public bool IsUnlocked;
        public int VisitCount;
    }

    [System.Serializable]
    public class PointStateEntry
    {
        public InvestigationStatus Status;
    }
}
