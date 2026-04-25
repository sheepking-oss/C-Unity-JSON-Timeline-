using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using DetectiveGame.Core;
using DetectiveGame.Evidence;
using DetectiveGame.Witness;
using DetectiveGame.Timeline;
using DetectiveGame.Deduction;
using DetectiveGame.Investigation;

namespace DetectiveGame.CaseResolution
{
    public class CaseManager : MonoBehaviour
    {
        public static CaseManager Instance { get; private set; }

        public event Action<CaseDataSO> OnCaseStarted;
        public event Action<CaseDataSO, CaseResolutionResult> OnCaseCompleted;
        public event Action<string> OnSaveLoaded;
        public event Action<string> OnSaveCreated;
        public event Action<CaseDataSO> OnCaseSwitched;

        [Header("Available Cases")]
        [SerializeField] private List<CaseDataSO> _availableCases = new List<CaseDataSO>();

        private CaseLifecycleManager _lifecycleManager;
        private Dictionary<string, CaseProgress> _caseProgress = new Dictionary<string, CaseProgress>();

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            FindLifecycleManager();
        }

        private void FindLifecycleManager()
        {
            if (_lifecycleManager == null)
            {
                _lifecycleManager = FindObjectOfType<CaseLifecycleManager>();
                if (_lifecycleManager == null)
                {
                    Debug.LogWarning("CaseLifecycleManager not found in scene. Case switching may not work correctly.");
                }
            }
        }

        public void StartCase(CaseDataSO caseData)
        {
            if (caseData == null) return;

            FindLifecycleManager();

            if (_lifecycleManager != null)
            {
                var caseInstance = _lifecycleManager.StartNewCase(caseData);
                if (caseInstance == null)
                {
                    Debug.LogError("Failed to start case through CaseLifecycleManager");
                    return;
                }
            }
            else
            {
                FallbackInitializeManagers(caseData);
            }

            if (!_caseProgress.ContainsKey(caseData.Id))
            {
                _caseProgress[caseData.Id] = new CaseProgress
                {
                    CaseId = caseData.Id,
                    IsStarted = true,
                    IsCompleted = false
                };
            }
            else
            {
                _caseProgress[caseData.Id].IsStarted = true;
            }

            OnCaseStarted?.Invoke(caseData);
            OnCaseSwitched?.Invoke(caseData);
        }

        private void FallbackInitializeManagers(CaseDataSO caseData)
        {
            var investigationManager = InvestigationManager.Instance;
            var evidenceManager = EvidenceManager.Instance;
            var dialogueManager = DialogueManager.Instance;
            var timelineManager = TimelineManager.Instance;
            var deductionManager = DeductionManager.Instance;
            var scoreManager = ScoreManager.Instance;

            evidenceManager?.ClearAllStates();
            dialogueManager?.ClearAllStates();
            timelineManager?.ClearAllStates();
            deductionManager?.ClearAllStates();
            investigationManager?.ClearAllStates();
            scoreManager?.ClearAllStates();

            investigationManager?.InitializeInvestigation(caseData);
            evidenceManager?.InitializeEvidence(caseData.AllEvidence);
            dialogueManager?.InitializeWitnesses(caseData.Witnesses);
            timelineManager?.InitializeTimeline(caseData.TimelineData);
            deductionManager?.InitializeBoard(caseData.DeductionBoard);
            scoreManager?.InitializeForCase(caseData);
        }

        public void CompleteCurrentCase()
        {
            var currentCaseData = CurrentCase;
            if (currentCaseData == null) return;

            FindLifecycleManager();

            if (_lifecycleManager != null && _lifecycleManager.HasActiveCase)
            {
                _lifecycleManager.CurrentCase.Outcome = CaseOutcome.InProgress;
            }

            var scoreManager = ScoreManager.Instance;
            var result = scoreManager?.CloseCase();

            if (result != null)
            {
                var outcome = result.IsPerfectEnding ? CaseOutcome.ClosedPerfect : CaseOutcome.ClosedNormal;

                if (_lifecycleManager != null && _lifecycleManager.HasActiveCase)
                {
                    _lifecycleManager.CurrentCase.Outcome = outcome;
                    _lifecycleManager.CurrentCase.CompletionTime = DateTime.Now;
                }

                if (_caseProgress.TryGetValue(currentCaseData.Id, out var progress))
                {
                    progress.IsCompleted = true;
                    progress.FinalScore = result.TotalScore;
                    progress.MaxScore = result.MaxScore;
                    progress.Rating = result.Rating;
                    progress.IsPerfectEnding = result.IsPerfectEnding;
                    progress.CompletionTimestamp = DateTime.Now;
                }
            }

            OnCaseCompleted?.Invoke(currentCaseData, result);
        }

        public void SaveGame(string saveSlotName)
        {
            var saveData = new GameSaveData
            {
                SaveName = saveSlotName,
                Timestamp = DateTime.Now,
                CurrentCaseId = _currentCase?.Id ?? ""
            };

            var evidenceManager = EvidenceManager.Instance;
            if (evidenceManager != null)
            {
                saveData.EvidenceState = evidenceManager.GetEvidenceStateData();
            }

            var dialogueManager = DialogueManager.Instance;
            if (dialogueManager != null)
            {
                saveData.DialogueState = dialogueManager.GetDialogueStateData();
            }

            var timelineManager = TimelineManager.Instance;
            if (timelineManager != null)
            {
                saveData.TimelineState = timelineManager.GetTimelineStateData();
            }

            var deductionManager = DeductionManager.Instance;
            if (deductionManager != null)
            {
                saveData.DeductionState = deductionManager.GetDeductionStateData();
            }

            var investigationManager = InvestigationManager.Instance;
            if (investigationManager != null)
            {
                saveData.InvestigationState = investigationManager.GetInvestigationStateData();
            }

            var contradictionSystem = ContradictionSystem.Instance;
            if (contradictionSystem != null)
            {
                saveData.ContradictionData = contradictionSystem.GetContradictionData();
            }

            saveData.CaseProgress = new Dictionary<string, CaseProgressEntry>();
            foreach (var kvp in _caseProgress)
            {
                saveData.CaseProgress[kvp.Key] = new CaseProgressEntry
                {
                    CaseId = kvp.Value.CaseId,
                    IsStarted = kvp.Value.IsStarted,
                    IsCompleted = kvp.Value.IsCompleted,
                    FinalScore = kvp.Value.FinalScore,
                    MaxScore = kvp.Value.MaxScore,
                    Rating = kvp.Value.Rating,
                    IsPerfectEnding = kvp.Value.IsPerfectEnding
                };
            }

            string json = JsonUtility.ToJson(saveData, true);
            string path = GetSavePath(saveSlotName);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, json);

            OnSaveCreated?.Invoke(saveSlotName);
        }

        public bool LoadGame(string saveSlotName)
        {
            string path = GetSavePath(saveSlotName);
            if (!File.Exists(path)) return false;

            string json = File.ReadAllText(path);
            var saveData = JsonUtility.FromJson<GameSaveData>(json);

            var targetCase = _availableCases.Find(c => c.Id == saveData.CurrentCaseId);
            if (targetCase == null) return false;

            StartCase(targetCase);

            var evidenceLookup = new Dictionary<string, EvidenceDataSO>();
            var witnessLookup = new Dictionary<string, WitnessDataSO>();
            var eventLookup = new Dictionary<string, TimelineEventSO>();
            var characterLookup = new Dictionary<string, CharacterDataSO>();
            var nodeLookup = new Dictionary<string, DeductionNodeSO>();
            var sceneLookup = new Dictionary<string, SceneDataSO>();
            var pointLookup = new Dictionary<string, InvestigationPointDataSO>();

            BuildLookups(targetCase, evidenceLookup, witnessLookup, eventLookup,
                characterLookup, nodeLookup, sceneLookup, pointLookup);

            var evidenceManager = EvidenceManager.Instance;
            if (evidenceManager != null && saveData.EvidenceState != null)
            {
                evidenceManager.LoadEvidenceStateData(saveData.EvidenceState, evidenceLookup);
            }

            var dialogueManager = DialogueManager.Instance;
            if (dialogueManager != null && saveData.DialogueState != null)
            {
                dialogueManager.LoadDialogueStateData(saveData.DialogueState, witnessLookup);
            }

            var timelineManager = TimelineManager.Instance;
            if (timelineManager != null && saveData.TimelineState != null)
            {
                timelineManager.LoadTimelineStateData(saveData.TimelineState, targetCase.TimelineData, eventLookup);
            }

            var deductionManager = DeductionManager.Instance;
            if (deductionManager != null && saveData.DeductionState != null)
            {
                deductionManager.LoadDeductionStateData(saveData.DeductionState,
                    targetCase.DeductionBoard, characterLookup, nodeLookup);
            }

            var investigationManager = InvestigationManager.Instance;
            if (investigationManager != null && saveData.InvestigationState != null)
            {
                investigationManager.LoadInvestigationStateData(saveData.InvestigationState,
                    targetCase, sceneLookup, pointLookup);
            }

            _caseProgress.Clear();
            foreach (var kvp in saveData.CaseProgress)
            {
                _caseProgress[kvp.Key] = new CaseProgress
                {
                    CaseId = kvp.Value.CaseId,
                    IsStarted = kvp.Value.IsStarted,
                    IsCompleted = kvp.Value.IsCompleted,
                    FinalScore = kvp.Value.FinalScore,
                    MaxScore = kvp.Value.MaxScore,
                    Rating = kvp.Value.Rating,
                    IsPerfectEnding = kvp.Value.IsPerfectEnding
                };
            }

            OnSaveLoaded?.Invoke(saveSlotName);
            return true;
        }

        private void BuildLookups(CaseDataSO caseData,
            Dictionary<string, EvidenceDataSO> evidenceLookup,
            Dictionary<string, WitnessDataSO> witnessLookup,
            Dictionary<string, TimelineEventSO> eventLookup,
            Dictionary<string, CharacterDataSO> characterLookup,
            Dictionary<string, DeductionNodeSO> nodeLookup,
            Dictionary<string, SceneDataSO> sceneLookup,
            Dictionary<string, InvestigationPointDataSO> pointLookup)
        {
            foreach (var evidence in caseData.AllEvidence)
            {
                evidenceLookup[evidence.EvidenceId] = evidence;
            }

            foreach (var witness in caseData.Witnesses)
            {
                witnessLookup[witness.Id] = witness;
            }

            if (caseData.TimelineData != null)
            {
                foreach (var ev in caseData.TimelineData.AllEvents)
                {
                    eventLookup[ev.Id] = ev;
                }
            }

            if (caseData.DeductionBoard != null)
            {
                foreach (var dedChar in caseData.DeductionBoard.Characters)
                {
                    characterLookup[dedChar.Character.CharacterId] = dedChar.Character;
                }
                foreach (var node in caseData.DeductionBoard.DeductionNodes)
                {
                    nodeLookup[node.Id] = node;
                }
            }

            foreach (var scene in caseData.Scenes)
            {
                sceneLookup[scene.SceneId] = scene;
                foreach (var point in scene.InvestigationPoints)
                {
                    pointLookup[point.Id] = point;
                }
            }
        }

        public List<string> GetAvailableSaveSlots()
        {
            string savesDir = GetSavesDirectory();
            if (!Directory.Exists(savesDir)) return new List<string>();

            var files = Directory.GetFiles(savesDir, "*.json");
            var slots = new List<string>();
            foreach (var file in files)
            {
                slots.Add(Path.GetFileNameWithoutExtension(file));
            }
            return slots;
        }

        private string GetSavePath(string slotName)
        {
            return Path.Combine(GetSavesDirectory(), $"{slotName}.json");
        }

        private string GetSavesDirectory()
        {
            return Path.Combine(Application.persistentDataPath, "DetectiveGameSaves");
        }

        public CaseDataSO CurrentCase
        {
            get
            {
                FindLifecycleManager();
                if (_lifecycleManager != null && _lifecycleManager.HasActiveCase)
                {
                    return _lifecycleManager.CurrentCase.CaseData;
                }
                return null;
            }
        }

        public CaseOutcome CurrentCaseOutcome
        {
            get
            {
                FindLifecycleManager();
                if (_lifecycleManager != null && _lifecycleManager.HasActiveCase)
                {
                    return _lifecycleManager.CurrentCase.Outcome;
                }
                return CaseOutcome.InProgress;
            }
        }

        public IReadOnlyList<CaseDataSO> AvailableCases => _availableCases;
    }

    public class CaseProgress
    {
        public string CaseId;
        public bool IsStarted;
        public bool IsCompleted;
        public int FinalScore;
        public int MaxScore;
        public CaseRating Rating;
        public bool IsPerfectEnding;
        public DateTime CompletionTimestamp;
    }

    [System.Serializable]
    public class GameSaveData
    {
        public string SaveName;
        public DateTime Timestamp;
        public string CurrentCaseId;
        public EvidenceStateData EvidenceState;
        public DialogueStateData DialogueState;
        public TimelineStateData TimelineState;
        public DeductionStateData DeductionState;
        public InvestigationStateData InvestigationState;
        public ContradictionSystemData ContradictionData;
        public Dictionary<string, CaseProgressEntry> CaseProgress;
    }

    [System.Serializable]
    public class CaseProgressEntry
    {
        public string CaseId;
        public bool IsStarted;
        public bool IsCompleted;
        public int FinalScore;
        public int MaxScore;
        public CaseRating Rating;
        public bool IsPerfectEnding;
    }
}
