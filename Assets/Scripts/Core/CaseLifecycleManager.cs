using System;
using System.Collections.Generic;
using UnityEngine;
using DetectiveGame.CaseResolution;
using DetectiveGame.Evidence;
using DetectiveGame.Witness;
using DetectiveGame.Timeline;
using DetectiveGame.Deduction;
using DetectiveGame.Investigation;

namespace DetectiveGame.Core
{
    public class CaseLifecycleManager : MonoBehaviour
    {
        public static CaseLifecycleManager Instance { get; private set; }

        public event Action<CaseInstance> OnCaseStarted;
        public event Action<CaseInstance> OnCaseCompleted;
        public event Action<CaseInstance> OnCaseSwitched;
        public event Action OnAllCasesCleared;

        [Header("Managers")]
        [SerializeField] private EvidenceManager _evidenceManager;
        [SerializeField] private DialogueManager _dialogueManager;
        [SerializeField] private TimelineManager _timelineManager;
        [SerializeField] private DeductionManager _deductionManager;
        [SerializeField] private InvestigationManager _investigationManager;
        [SerializeField] private ContradictionSystem _contradictionSystem;
        [SerializeField] private ScoreManager _scoreManager;

        private CaseInstance _currentCase;
        private Dictionary<string, CaseInstance> _caseRegistry = new Dictionary<string, CaseInstance>();
        private List<ICaseAware> _caseAwareComponents = new List<ICaseAware>();

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            RegisterCaseAwareComponents();
        }

        private void RegisterCaseAwareComponents()
        {
            var managers = FindObjectsOfType<MonoBehaviour>(true);
            foreach (var manager in managers)
            {
                if (manager is ICaseAware caseAware)
                {
                    _caseAwareComponents.Add(caseAware);
                }
            }
        }

        public CaseInstance StartNewCase(CaseDataSO caseData)
        {
            if (caseData == null)
            {
                Debug.LogError("CaseDataSO is null!");
                return null;
            }

            if (_currentCase != null)
            {
                SaveCurrentCaseState();
                ClearCurrentCase();
            }

            CaseInstance newCase;
            if (_caseRegistry.TryGetValue(caseData.Id, out var existingCase))
            {
                newCase = existingCase;
            }
            else
            {
                newCase = new CaseInstance(caseData);
                _caseRegistry[caseData.Id] = newCase;
            }

            _currentCase = newCase;

            NotifyCaseAwareOfCaseChange(newCase);
            InitializeAllManagersForCase(newCase);
            LoadCaseStateIntoManagers(newCase);

            OnCaseStarted?.Invoke(newCase);
            OnCaseSwitched?.Invoke(newCase);

            return newCase;
        }

        public CaseInstance LoadCaseFromSave(CaseDataSO caseData, GameSaveData saveData)
        {
            if (caseData == null) return null;

            var newCase = StartNewCase(caseData);
            if (newCase == null) return null;

            LoadSaveDataIntoCase(newCase, saveData);
            LoadCaseStateIntoManagers(newCase);

            return newCase;
        }

        private void LoadSaveDataIntoCase(CaseInstance caseInstance, GameSaveData saveData)
        {
            if (saveData.EvidenceState != null)
            {
                caseInstance.EvidenceState.EvidenceStates = saveData.EvidenceState.EvidenceStates;
                caseInstance.EvidenceState.DiscoveredContradictions = saveData.EvidenceState.DiscoveredContradictions;
            }

            if (saveData.DialogueState != null)
            {
                caseInstance.DialogueState.WitnessStates = saveData.DialogueState.WitnessStates;
            }

            if (saveData.TimelineState != null)
            {
                caseInstance.TimelineState.EventStates = saveData.TimelineState.EventStates;
                caseInstance.TimelineState.PlacedEventOrder = saveData.TimelineState.PlacedEventOrder;
                caseInstance.TimelineState.CurrentScore = saveData.TimelineState.CurrentScore;
                caseInstance.TimelineState.IsCompleted = saveData.TimelineState.IsCompleted;
            }

            if (saveData.DeductionState != null)
            {
                caseInstance.DeductionState.BoardId = saveData.DeductionState.BoardId;
                caseInstance.DeductionState.CurrentScore = saveData.DeductionState.CurrentScore;
                caseInstance.DeductionState.CharacterStates = saveData.DeductionState.CharacterStates;
                caseInstance.DeductionState.NodeStates = saveData.DeductionState.NodeStates;
                caseInstance.DeductionState.PlacedRelationships = saveData.DeductionState.PlacedRelationships;
                caseInstance.DeductionState.FinalJudgements = saveData.DeductionState.FinalJudgements;
            }

            if (saveData.InvestigationState != null)
            {
                caseInstance.InvestigationState.CurrentSceneId = saveData.InvestigationState.CurrentSceneId;
                caseInstance.InvestigationState.SceneStates = saveData.InvestigationState.SceneStates;
                caseInstance.InvestigationState.PointStates = saveData.InvestigationState.PointStates;
            }
        }

        private void SaveCurrentCaseState()
        {
            if (_currentCase == null) return;

            foreach (var component in _caseAwareComponents)
            {
                component.SaveStateToCase(_currentCase);
            }
        }

        private void ClearCurrentCase()
        {
            if (_currentCase == null) return;

            ClearAllManagers();
            NotifyCaseAwareOfCaseClear();
            _currentCase = null;
        }

        public void ClearAllCases()
        {
            ClearCurrentCase();
            _caseRegistry.Clear();
            OnAllCasesCleared?.Invoke();
        }

        private void InitializeAllManagersForCase(CaseInstance caseInstance)
        {
            var caseData = caseInstance.CaseData;

            _evidenceManager?.InitializeEvidence(caseData.AllEvidence);
            _dialogueManager?.InitializeWitnesses(caseData.Witnesses);
            _timelineManager?.InitializeTimeline(caseData.TimelineData);
            _deductionManager?.InitializeBoard(caseData.DeductionBoard);
            _investigationManager?.InitializeInvestigation(caseData);
            _scoreManager?.InitializeForCase(caseData);
        }

        private void LoadCaseStateIntoManagers(CaseInstance caseInstance)
        {
            var caseData = caseInstance.CaseData;

            var evidenceLookup = BuildEvidenceLookup(caseData);
            var witnessLookup = BuildWitnessLookup(caseData);
            var eventLookup = BuildEventLookup(caseData);
            var characterLookup = BuildCharacterLookup(caseData);
            var nodeLookup = BuildNodeLookup(caseData);
            var sceneLookup = BuildSceneLookup(caseData);
            var pointLookup = BuildPointLookup(caseData);

            if (_evidenceManager != null && caseInstance.EvidenceState.EvidenceStates != null &&
                caseInstance.EvidenceState.EvidenceStates.Count > 0)
            {
                var evidenceStateData = new EvidenceStateData
                {
                    EvidenceStates = caseInstance.EvidenceState.EvidenceStates,
                    DiscoveredContradictions = caseInstance.EvidenceState.DiscoveredContradictions
                };
                _evidenceManager.LoadEvidenceStateData(evidenceStateData, evidenceLookup);
            }

            if (_dialogueManager != null && caseInstance.DialogueState.WitnessStates != null &&
                caseInstance.DialogueState.WitnessStates.Count > 0)
            {
                var dialogueStateData = new DialogueStateData
                {
                    WitnessStates = caseInstance.DialogueState.WitnessStates
                };
                _dialogueManager.LoadDialogueStateData(dialogueStateData, witnessLookup);
            }

            if (_timelineManager != null && caseInstance.TimelineState.EventStates != null &&
                caseInstance.TimelineState.EventStates.Count > 0)
            {
                var timelineStateData = new TimelineStateData
                {
                    TimelineId = caseInstance.TimelineState.IsCompleted ? caseInstance.CaseData.TimelineData?.Id : "",
                    CurrentScore = caseInstance.TimelineState.CurrentScore,
                    IsCompleted = caseInstance.TimelineState.IsCompleted,
                    EventStates = caseInstance.TimelineState.EventStates,
                    PlacedEventOrder = caseInstance.TimelineState.PlacedEventOrder
                };
                _timelineManager.LoadTimelineStateData(timelineStateData, caseData.TimelineData, eventLookup);
            }

            if (_deductionManager != null && caseInstance.DeductionState.CharacterStates != null &&
                caseInstance.DeductionState.CharacterStates.Count > 0)
            {
                var deductionStateData = new DeductionStateData
                {
                    BoardId = caseInstance.DeductionState.BoardId,
                    CurrentScore = caseInstance.DeductionState.CurrentScore,
                    CharacterStates = caseInstance.DeductionState.CharacterStates,
                    NodeStates = caseInstance.DeductionState.NodeStates,
                    PlacedRelationships = caseInstance.DeductionState.PlacedRelationships,
                    FinalJudgements = caseInstance.DeductionState.FinalJudgements
                };
                _deductionManager.LoadDeductionStateData(deductionStateData,
                    caseData.DeductionBoard, characterLookup, nodeLookup);
            }

            if (_investigationManager != null && caseInstance.InvestigationState.SceneStates != null &&
                caseInstance.InvestigationState.SceneStates.Count > 0)
            {
                var investigationStateData = new InvestigationStateData
                {
                    CurrentSceneId = caseInstance.InvestigationState.CurrentSceneId,
                    SceneStates = caseInstance.InvestigationState.SceneStates,
                    PointStates = caseInstance.InvestigationState.PointStates
                };
                _investigationManager.LoadInvestigationStateData(investigationStateData,
                    caseData, sceneLookup, pointLookup);
            }
        }

        private void ClearAllManagers()
        {
            _evidenceManager?.ClearAllStates();
            _dialogueManager?.ClearAllStates();
            _timelineManager?.ClearAllStates();
            _deductionManager?.ClearAllStates();
            _investigationManager?.ClearAllStates();
            _contradictionSystem?.ClearAllStates();
            _scoreManager?.ClearAllStates();
        }

        private void NotifyCaseAwareOfCaseChange(CaseInstance newCase)
        {
            foreach (var component in _caseAwareComponents)
            {
                try
                {
                    component.OnCaseChanged(newCase);
                }
                catch (Exception e)
                {
                    Debug.LogError($"Error in OnCaseChanged for {component}: {e.Message}");
                }
            }
        }

        private void NotifyCaseAwareOfCaseClear()
        {
            foreach (var component in _caseAwareComponents)
            {
                try
                {
                    component.OnCaseCleared();
                }
                catch (Exception e)
                {
                    Debug.LogError($"Error in OnCaseCleared for {component}: {e.Message}");
                }
            }
        }

        #region Lookup Builders
        private Dictionary<string, EvidenceDataSO> BuildEvidenceLookup(CaseDataSO caseData)
        {
            var lookup = new Dictionary<string, EvidenceDataSO>();
            foreach (var ev in caseData.AllEvidence)
            {
                lookup[ev.EvidenceId] = ev;
            }
            return lookup;
        }

        private Dictionary<string, WitnessDataSO> BuildWitnessLookup(CaseDataSO caseData)
        {
            var lookup = new Dictionary<string, WitnessDataSO>();
            foreach (var witness in caseData.Witnesses)
            {
                lookup[witness.Id] = witness;
            }
            return lookup;
        }

        private Dictionary<string, TimelineEventSO> BuildEventLookup(CaseDataSO caseData)
        {
            var lookup = new Dictionary<string, TimelineEventSO>();
            if (caseData.TimelineData != null)
            {
                foreach (var ev in caseData.TimelineData.AllEvents)
                {
                    lookup[ev.Id] = ev;
                }
            }
            return lookup;
        }

        private Dictionary<string, CharacterDataSO> BuildCharacterLookup(CaseDataSO caseData)
        {
            var lookup = new Dictionary<string, CharacterDataSO>();
            if (caseData.DeductionBoard != null)
            {
                foreach (var dedChar in caseData.DeductionBoard.Characters)
                {
                    lookup[dedChar.Character.CharacterId] = dedChar.Character;
                }
            }
            return lookup;
        }

        private Dictionary<string, DeductionNodeSO> BuildNodeLookup(CaseDataSO caseData)
        {
            var lookup = new Dictionary<string, DeductionNodeSO>();
            if (caseData.DeductionBoard != null)
            {
                foreach (var node in caseData.DeductionBoard.DeductionNodes)
                {
                    lookup[node.Id] = node;
                }
            }
            return lookup;
        }

        private Dictionary<string, SceneDataSO> BuildSceneLookup(CaseDataSO caseData)
        {
            var lookup = new Dictionary<string, SceneDataSO>();
            foreach (var scene in caseData.Scenes)
            {
                lookup[scene.SceneId] = scene;
            }
            return lookup;
        }

        private Dictionary<string, InvestigationPointDataSO> BuildPointLookup(CaseDataSO caseData)
        {
            var lookup = new Dictionary<string, InvestigationPointDataSO>();
            foreach (var scene in caseData.Scenes)
            {
                foreach (var point in scene.InvestigationPoints)
                {
                    lookup[point.Id] = point;
                }
            }
            return lookup;
        }
        #endregion

        public CaseInstance CurrentCase => _currentCase;
        public bool HasActiveCase => _currentCase != null;
        public IReadOnlyDictionary<string, CaseInstance> CaseRegistry => _caseRegistry;
    }
}
