using System.Collections.Generic;
using UnityEngine;
using DetectiveGame.Core;
using DetectiveGame.Evidence;

namespace DetectiveGame.Witness
{
    [CreateAssetMenu(fileName = "NewWitness", menuName = "Detective Game/Witness Data")]
    public class WitnessDataSO : IdentifiableSO
    {
        [Header("Character Reference")]
        [SerializeField] private CharacterDataSO _character;

        [Header("Witness State")]
        [SerializeField] private bool _isInitiallyAvailable;
        [SerializeField] private List<EvidenceDataSO> _requiredEvidenceToUnlock = new List<EvidenceDataSO>();
        [SerializeField] private string _unlockText;

        [Header("Dialogue")]
        [SerializeField] private DialogueNodeSO _openingDialogue;
        [SerializeField] private List<DialogueNodeSO> _allDialogueNodes = new List<DialogueNodeSO>();

        [Header("Gifts")]
        [SerializeField] private List<EvidenceDataSO> _evidenceOnUnlock = new List<EvidenceDataSO>();
        [SerializeField] private List<EvidenceDataSO> _hiddenEvidence = new List<EvidenceDataSO>();

        public CharacterDataSO Character => _character;
        public bool IsInitiallyAvailable => _isInitiallyAvailable;
        public IReadOnlyList<EvidenceDataSO> RequiredEvidenceToUnlock => _requiredEvidenceToUnlock;
        public string UnlockText => _unlockText;
        public DialogueNodeSO OpeningDialogue => _openingDialogue;
        public IReadOnlyList<DialogueNodeSO> AllDialogueNodes => _allDialogueNodes;
        public IReadOnlyList<EvidenceDataSO> EvidenceOnUnlock => _evidenceOnUnlock;
        public IReadOnlyList<EvidenceDataSO> HiddenEvidence => _hiddenEvidence;
    }

    [CreateAssetMenu(fileName = "NewDialogueNode", menuName = "Detective Game/Dialogue Node")]
    public class DialogueNodeSO : IdentifiableSO
    {
        [Header("Node Type")]
        [SerializeField] private DialogueNodeType _nodeType;

        [Header("Speaker")]
        [SerializeField] private string _speakerName;
        [SerializeField] private SpeakerEmotion _emotion;

        [Header("Text")]
        [TextArea]
        [SerializeField] private string _dialogueText;

        [Header("Options (for PlayerChoice)")]
        [SerializeField] private List<DialogueOption> _options = new List<DialogueOption>();

        [Header("Auto Next (for SingleSpeaker)")]
        [SerializeField] private DialogueNodeSO _nextNode;

        [Header("Rewards")]
        [SerializeField] private List<EvidenceDataSO> _evidenceObtained = new List<EvidenceDataSO>();
        [SerializeField] private List<EvidenceDataSO> _requiredEvidenceToUnlock = new List<EvidenceDataSO>();

        [Header("Contradiction Point (for ContradictionCheck)")]
        [SerializeField] private ContradictionCheckData _contradictionCheck;

        public DialogueNodeType NodeType => _nodeType;
        public string SpeakerName => _speakerName;
        public SpeakerEmotion Emotion => _emotion;
        public string DialogueText => _dialogueText;
        public IReadOnlyList<DialogueOption> Options => _options;
        public DialogueNodeSO NextNode => _nextNode;
        public IReadOnlyList<EvidenceDataSO> EvidenceObtained => _evidenceObtained;
        public IReadOnlyList<EvidenceDataSO> RequiredEvidenceToUnlock => _requiredEvidenceToUnlock;
        public ContradictionCheckData ContradictionCheck => _contradictionCheck;
    }

    [System.Serializable]
    public class DialogueOption
    {
        [SerializeField] private string _optionText;
        [SerializeField] private DialogueNodeSO _nextNode;
        [SerializeField] private List<EvidenceDataSO> _requiredEvidence = new List<EvidenceDataSO>();
        [SerializeField] private bool _requiresAllEvidence;
        [SerializeField] private string _lockedHint;

        public string OptionText => _optionText;
        public DialogueNodeSO NextNode => _nextNode;
        public IReadOnlyList<EvidenceDataSO> RequiredEvidence => _requiredEvidence;
        public bool RequiresAllEvidence => _requiresAllEvidence;
        public string LockedHint => _lockedHint;
    }

    [System.Serializable]
    public class ContradictionCheckData
    {
        [SerializeField] private EvidenceDataSO _correctContradictingEvidence;
        [SerializeField] private DialogueNodeSO _onSuccessNode;
        [SerializeField] private DialogueNodeSO _onFailureNode;
        [SerializeField] private int _successPoints;
        [SerializeField] private int _maxFailureAttempts;
        [SerializeField] private string _hintOnFailure;

        public EvidenceDataSO CorrectContradictingEvidence => _correctContradictingEvidence;
        public DialogueNodeSO OnSuccessNode => _onSuccessNode;
        public DialogueNodeSO OnFailureNode => _onFailureNode;
        public int SuccessPoints => _successPoints;
        public int MaxFailureAttempts => _maxFailureAttempts;
        public string HintOnFailure => _hintOnFailure;
    }

    public enum DialogueNodeType
    {
        SingleSpeaker,
        PlayerChoice,
        ContradictionCheck,
        End
    }

    public enum SpeakerEmotion
    {
        Neutral,
        Happy,
        Sad,
        Angry,
        Surprised,
        Fearful,
        Confident,
        Nervous,
        Thinking
    }
}
