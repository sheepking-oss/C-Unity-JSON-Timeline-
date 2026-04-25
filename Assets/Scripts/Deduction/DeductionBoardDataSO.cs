using System.Collections.Generic;
using UnityEngine;
using DetectiveGame.Core;
using DetectiveGame.Evidence;

namespace DetectiveGame.Deduction
{
    [CreateAssetMenu(fileName = "NewDeductionBoard", menuName = "Detective Game/Deduction Board Data")]
    public class DeductionBoardDataSO : IdentifiableSO
    {
        [Header("Board Info")]
        [SerializeField] private string _boardTitle;
        [SerializeField] private string _boardDescription;

        [Header("Characters")]
        [SerializeField] private List<DeductionCharacter> _characters = new List<DeductionCharacter>();

        [Header("Relationships")]
        [SerializeField] private List<CorrectRelationship> _correctRelationships = new List<CorrectRelationship>();

        [Header("Deduction Nodes")]
        [SerializeField] private List<DeductionNodeSO> _deductionNodes = new List<DeductionNodeSO>();

        [Header("Final Judgement")]
        [SerializeField] private List<JudgementOption> _suspectOptions = new List<JudgementOption>();
        [SerializeField] private List<JudgementOption> _methodOptions = new List<JudgementOption>();
        [SerializeField] private List<JudgementOption> _motiveOptions = new List<JudgementOption>();

        [Header("Scoring")]
        [SerializeField] private int _pointsPerCorrectRelationship;
        [SerializeField] private int _pointsPerCorrectDeduction;
        [SerializeField] private int _pointsForCorrectSuspect;
        [SerializeField] private int _pointsForCorrectMethod;
        [SerializeField] private int _pointsForCorrectMotive;

        public string BoardTitle => _boardTitle;
        public string BoardDescription => _boardDescription;
        public IReadOnlyList<DeductionCharacter> Characters => _characters;
        public IReadOnlyList<CorrectRelationship> CorrectRelationships => _correctRelationships;
        public IReadOnlyList<DeductionNodeSO> DeductionNodes => _deductionNodes;
        public IReadOnlyList<JudgementOption> SuspectOptions => _suspectOptions;
        public IReadOnlyList<JudgementOption> MethodOptions => _methodOptions;
        public IReadOnlyList<JudgementOption> MotiveOptions => _motiveOptions;
        public int PointsPerCorrectRelationship => _pointsPerCorrectRelationship;
        public int PointsPerCorrectDeduction => _pointsPerCorrectDeduction;
        public int PointsForCorrectSuspect => _pointsForCorrectSuspect;
        public int PointsForCorrectMethod => _pointsForCorrectMethod;
        public int PointsForCorrectMotive => _pointsForCorrectMotive;
    }

    [System.Serializable]
    public class DeductionCharacter
    {
        [SerializeField] private CharacterDataSO _character;
        [SerializeField] private float _boardPositionX;
        [SerializeField] private float _boardPositionY;
        [SerializeField] private List<EvidenceDataSO> _requiredEvidenceToReveal = new List<EvidenceDataSO>();

        public CharacterDataSO Character => _character;
        public float BoardPositionX => _boardPositionX;
        public float BoardPositionY => _boardPositionY;
        public IReadOnlyList<EvidenceDataSO> RequiredEvidenceToReveal => _requiredEvidenceToReveal;
    }

    [System.Serializable]
    public class CorrectRelationship
    {
        [SerializeField] private CharacterDataSO _characterA;
        [SerializeField] private CharacterDataSO _characterB;
        [SerializeField] private RelationshipType _relationshipType;
        [SerializeField] private List<EvidenceDataSO> _supportingEvidence = new List<EvidenceDataSO>();
        [SerializeField] private string _relationshipDescription;

        public CharacterDataSO CharacterA => _characterA;
        public CharacterDataSO CharacterB => _characterB;
        public RelationshipType RelationshipType => _relationshipType;
        public IReadOnlyList<EvidenceDataSO> SupportingEvidence => _supportingEvidence;
        public string RelationshipDescription => _relationshipDescription;
    }

    [CreateAssetMenu(fileName = "NewDeductionNode", menuName = "Detective Game/Deduction Node")]
    public class DeductionNodeSO : IdentifiableSO
    {
        [Header("Node Info")]
        [SerializeField] private string _nodeTitle;
        [SerializeField] private string _nodeQuestion;
        [SerializeField] private float _boardPositionX;
        [SerializeField] private float _boardPositionY;

        [Header("Options")]
        [SerializeField] private List<DeductionOption> _options = new List<DeductionOption>();

        [Header("Unlock")]
        [SerializeField] private List<EvidenceDataSO> _requiredEvidence = new List<EvidenceDataSO>();
        [SerializeField] private List<DeductionNodeSO> _requiredCompletedNodes = new List<DeductionNodeSO>();

        [Header("Connections")]
        [SerializeField] private List<CharacterDataSO> _connectedCharacters = new List<CharacterDataSO>();
        [SerializeField] private List<EvidenceDataSO> _connectedEvidence = new List<EvidenceDataSO>();

        public string NodeTitle => _nodeTitle;
        public string NodeQuestion => _nodeQuestion;
        public float BoardPositionX => _boardPositionX;
        public float BoardPositionY => _boardPositionY;
        public IReadOnlyList<DeductionOption> Options => _options;
        public IReadOnlyList<EvidenceDataSO> RequiredEvidence => _requiredEvidence;
        public IReadOnlyList<DeductionNodeSO> RequiredCompletedNodes => _requiredCompletedNodes;
        public IReadOnlyList<CharacterDataSO> ConnectedCharacters => _connectedCharacters;
        public IReadOnlyList<EvidenceDataSO> ConnectedEvidence => _connectedEvidence;
    }

    [System.Serializable]
    public class DeductionOption
    {
        [SerializeField] private string _optionText;
        [SerializeField] private bool _isCorrect;
        [SerializeField] private string _explanation;
        [SerializeField] private List<EvidenceDataSO> _supportingEvidence = new List<EvidenceDataSO>();

        public string OptionText => _optionText;
        public bool IsCorrect => _isCorrect;
        public string Explanation => _explanation;
        public IReadOnlyList<EvidenceDataSO> SupportingEvidence => _supportingEvidence;
    }

    [System.Serializable]
    public class JudgementOption
    {
        [SerializeField] private string _optionId;
        [SerializeField] private string _optionText;
        [SerializeField] private bool _isCorrect;
        [SerializeField] private List<EvidenceDataSO> _requiredEvidence = new List<EvidenceDataSO>();
        [SerializeField] private string _explanation;

        public string OptionId => _optionId;
        public string OptionText => _optionText;
        public bool IsCorrect => _isCorrect;
        public IReadOnlyList<EvidenceDataSO> RequiredEvidence => _requiredEvidence;
        public string Explanation => _explanation;
    }
}
