using System;
using System.Collections.Generic;
using DetectiveGame.Evidence;
using DetectiveGame.Witness;
using DetectiveGame.Timeline;
using DetectiveGame.Deduction;
using DetectiveGame.Investigation;

namespace DetectiveGame.Core
{
    public class CaseInstance
    {
        public string CaseId => CaseData.Id;
        public CaseDataSO CaseData { get; private set; }
        public CaseOutcome Outcome { get; internal set; }
        public DateTime? StartTime { get; internal set; }
        public DateTime? CompletionTime { get; internal set; }

        private EvidenceInstanceState _evidenceState;
        private DialogueInstanceState _dialogueState;
        private TimelineInstanceState _timelineState;
        private DeductionInstanceState _deductionState;
        private InvestigationInstanceState _investigationState;

        public EvidenceInstanceState EvidenceState
        {
            get
            {
                _evidenceState ??= new EvidenceInstanceState();
                return _evidenceState;
            }
        }

        public DialogueInstanceState DialogueState
        {
            get
            {
                _dialogueState ??= new DialogueInstanceState();
                return _dialogueState;
            }
        }

        public TimelineInstanceState TimelineState
        {
            get
            {
                _timelineState ??= new TimelineInstanceState();
                return _timelineState;
            }
        }

        public DeductionInstanceState DeductionState
        {
            get
            {
                _deductionState ??= new DeductionInstanceState();
                return _deductionState;
            }
        }

        public InvestigationInstanceState InvestigationState
        {
            get
            {
                _investigationState ??= new InvestigationInstanceState();
                return _investigationState;
            }
        }

        public CaseInstance(CaseDataSO caseData)
        {
            CaseData = caseData;
            Outcome = CaseOutcome.InProgress;
            StartTime = DateTime.Now;
        }

        public void ResetAllStates()
        {
            _evidenceState = null;
            _dialogueState = null;
            _timelineState = null;
            _deductionState = null;
            _investigationState = null;
        }
    }

    public class EvidenceInstanceState
    {
        public Dictionary<string, EvidenceStateEntry> EvidenceStates = new Dictionary<string, EvidenceStateEntry>();
        public List<ContradictionRecordEntry> DiscoveredContradictions = new List<ContradictionRecordEntry>();
        public int TotalContradictionPoints;
    }

    public class DialogueInstanceState
    {
        public Dictionary<string, WitnessStateEntry> WitnessStates = new Dictionary<string, WitnessStateEntry>();
        public string CurrentWitnessId;
        public string CurrentNodeId;
        public int ContradictionFailures;
    }

    public class TimelineInstanceState
    {
        public Dictionary<string, TimelineEventStateEntry> EventStates = new Dictionary<string, TimelineEventStateEntry>();
        public List<string> PlacedEventOrder = new List<string>();
        public int CurrentScore;
        public bool IsCompleted;
    }

    public class DeductionInstanceState
    {
        public string BoardId;
        public int CurrentScore;
        public Dictionary<string, CharacterStateEntry> CharacterStates = new Dictionary<string, CharacterStateEntry>();
        public Dictionary<string, NodeStateEntry> NodeStates = new Dictionary<string, NodeStateEntry>();
        public List<PlacedRelationshipEntry> PlacedRelationships = new List<PlacedRelationshipEntry>();
        public Dictionary<string, string> FinalJudgements = new Dictionary<string, string>();
    }

    public class InvestigationInstanceState
    {
        public string CurrentSceneId;
        public Dictionary<string, SceneStateEntry> SceneStates = new Dictionary<string, SceneStateEntry>();
        public Dictionary<string, PointStateEntry> PointStates = new Dictionary<string, PointStateEntry>();
    }

    public interface ICaseAware
    {
        void OnCaseChanged(CaseInstance newCase);
        void OnCaseCleared();
        void SaveStateToCase(CaseInstance currentCase);
        void LoadStateFromCase(CaseInstance currentCase);
    }
}
