using System.Collections.Generic;
using UnityEngine;
using DetectiveGame.Evidence;
using DetectiveGame.Witness;
using DetectiveGame.Timeline;
using DetectiveGame.Deduction;

namespace DetectiveGame.Core
{
    [CreateAssetMenu(fileName = "NewCase", menuName = "Detective Game/Case Data")]
    public class CaseDataSO : IdentifiableSO
    {
        [Header("Basic Information")]
        [SerializeField] private string _caseTitle;
        [SerializeField] private string _caseDescription;
        [SerializeField] private int _caseNumber;
        [SerializeField] private string _caseDate;

        [Header("Case Progression")]
        [SerializeField] private List<SceneDataSO> _scenes = new List<SceneDataSO>();
        [SerializeField] private List<EvidenceDataSO> _allEvidence = new List<EvidenceDataSO>();
        [SerializeField] private List<WitnessDataSO> _witnesses = new List<WitnessDataSO>();
        [SerializeField] private TimelineDataSO _timelineData;
        [SerializeField] private DeductionBoardDataSO _deductionBoard;

        [Header("Case Resolution")]
        [SerializeField] private List<AnswerKeySO> _answerKeys = new List<AnswerKeySO>();
        [SerializeField] private int _perfectScoreThreshold;
        [SerializeField] private string _normalEndingText;
        [SerializeField] private string _perfectEndingText;

        public string CaseTitle => _caseTitle;
        public string CaseDescription => _caseDescription;
        public int CaseNumber => _caseNumber;
        public string CaseDate => _caseDate;
        public IReadOnlyList<SceneDataSO> Scenes => _scenes;
        public IReadOnlyList<EvidenceDataSO> AllEvidence => _allEvidence;
        public IReadOnlyList<WitnessDataSO> Witnesses => _witnesses;
        public TimelineDataSO TimelineData => _timelineData;
        public DeductionBoardDataSO DeductionBoard => _deductionBoard;
        public IReadOnlyList<AnswerKeySO> AnswerKeys => _answerKeys;
        public int PerfectScoreThreshold => _perfectScoreThreshold;
        public string NormalEndingText => _normalEndingText;
        public string PerfectEndingText => _perfectEndingText;
    }

    [CreateAssetMenu(fileName = "NewScene", menuName = "Detective Game/Scene Data")]
    public class SceneDataSO : IdentifiableSO
    {
        [Header("Scene Info")]
        [SerializeField] private string _sceneName;
        [SerializeField] private string _sceneDescription;
        [SerializeField] private string _sceneId;

        [Header("Investigation Points")]
        [SerializeField] private List<InvestigationPointDataSO> _investigationPoints = new List<InvestigationPointDataSO>();

        [Header("Scene Unlock")]
        [SerializeField] private List<EvidenceDataSO> _requiredEvidenceToUnlock = new List<EvidenceDataSO>();
        [SerializeField] private bool _isInitiallyUnlocked;

        public string SceneName => _sceneName;
        public string SceneDescription => _sceneDescription;
        public string SceneId => _sceneId;
        public IReadOnlyList<InvestigationPointDataSO> InvestigationPoints => _investigationPoints;
        public IReadOnlyList<EvidenceDataSO> RequiredEvidenceToUnlock => _requiredEvidenceToUnlock;
        public bool IsInitiallyUnlocked => _isInitiallyUnlocked;
    }

    [CreateAssetMenu(fileName = "NewInvestigationPoint", menuName = "Detective Game/Investigation Point")]
    public class InvestigationPointDataSO : IdentifiableSO
    {
        [Header("Point Info")]
        [SerializeField] private string _pointName;
        [SerializeField] private string _pointDescription;
        [SerializeField] private string _examineText;

        [Header("Position")]
        [SerializeField] private float _xPosition;
        [SerializeField] private float _yPosition;

        [Header("Rewards")]
        [SerializeField] private List<EvidenceDataSO> _evidenceObtained = new List<EvidenceDataSO>();
        [SerializeField] private List<WitnessDataSO> _witnessUnlocked = new List<WitnessDataSO>();
        [SerializeField] private List<SceneDataSO> _sceneUnlocked = new List<SceneDataSO>();

        [Header("Unlock Conditions")]
        [SerializeField] private List<EvidenceDataSO> _requiredEvidence = new List<EvidenceDataSO>();

        public string PointName => _pointName;
        public string PointDescription => _pointDescription;
        public string ExamineText => _examineText;
        public float XPosition => _xPosition;
        public float YPosition => _yPosition;
        public IReadOnlyList<EvidenceDataSO> EvidenceObtained => _evidenceObtained;
        public IReadOnlyList<WitnessDataSO> WitnessUnlocked => _witnessUnlocked;
        public IReadOnlyList<SceneDataSO> SceneUnlocked => _sceneUnlocked;
        public IReadOnlyList<EvidenceDataSO> RequiredEvidence => _requiredEvidence;
    }

    [CreateAssetMenu(fileName = "NewAnswerKey", menuName = "Detective Game/Answer Key")]
    public class AnswerKeySO : IdentifiableSO
    {
        [Header("Question")]
        [SerializeField] private string _questionId;
        [SerializeField] private string _questionText;
        [SerializeField] private int _pointValue;

        [Header("Correct Answer")]
        [SerializeField] private List<string> _correctAnswerIds = new List<string>();
        [SerializeField] private bool _requiresAllCorrect;

        [Header("Hint")]
        [SerializeField] private string _hintText;

        public string QuestionId => _questionId;
        public string QuestionText => _questionText;
        public int PointValue => _pointValue;
        public IReadOnlyList<string> CorrectAnswerIds => _correctAnswerIds;
        public bool RequiresAllCorrect => _requiresAllCorrect;
        public string HintText => _hintText;
    }
}
