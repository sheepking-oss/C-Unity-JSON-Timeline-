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

        [Header("Available Cases")]
        [SerializeField] private List<CaseDataSO> _availableCases = new List<CaseDataSO>();

        private CaseDataSO _currentCase;
        private CaseOutcome _currentCaseOutcome;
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
        }

        public void StartCase(CaseDataSO caseData)
        {
            if (caseData == null) return;

            _currentCase = caseData;
            _currentCaseOutcome = CaseOutcome.InProgress;

            InitializeManagers();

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
        }

        private void InitializeManagers()
        {
            var investigationManager = InvestigationManager.Instance;
            var evidenceManager = EvidenceManager.Instance;
            var dialogueManager = DialogueManager.Instance;
            var timelineManager = TimelineManager.Instance;
            var deductionManager = DeductionManager.Instance;
            var scoreManager = ScoreManager.Instance;

            investigationManager?.InitializeInvestigation(_currentCase);
            evidenceManager?.InitializeEvidence(_currentCase.AllEvidence);
            dialogueManager?.InitializeWitnesses(_currentCase.Witnesses);
            timelineManager?.InitializeTimeline(_currentCase.TimelineData);
            deductionManager?.InitializeBoard(_currentCase.DeductionBoard);
            scoreManager?.InitializeForCase(_currentCase);
        }

        public void CompleteCurrentCase()
        {
            if (_currentCase == null) return;

            var scoreManager = ScoreManager.Instance;
            var result = scoreManager?.CloseCase();

            if (result != null)
            {
                _currentCaseOutcome = result.IsPerfectEnding ? CaseOutcome.ClosedPerfect : CaseOutcome.ClosedNormal;

                if (_caseProgress.TryGetValue(_currentCase.Id, out var progress))
                {
                    progress.IsCompleted = true;
                    progress.FinalScore = result.TotalScore;
                    progress.MaxScore = result.MaxScore;
                    progress.Rating = result.Rating;
                    progress.IsPerfectEnding = result.IsPerfectEnding;
                    progress.CompletionTimestamp = DateTime.Now;
                }
            }

            OnCaseCompleted?.Invoke(_currentCase, result);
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

        public CaseDataSO CurrentCase => _currentCase;
        public CaseOutcome CurrentCaseOutcome => _currentCaseOutcome;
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
