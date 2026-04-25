using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace DetectiveGame.Data
{
    public class JsonDataLoader : MonoBehaviour
    {
        public static JsonDataLoader Instance { get; private set; }

        [Header("Data Paths")]
        [SerializeField] private string _casesFolder = "Cases";
        [SerializeField] private string _evidenceFolder = "Evidence";
        [SerializeField] private string _charactersFolder = "Characters";
        [SerializeField] private string _scenesFolder = "Scenes";

        private Dictionary<string, CaseJsonData> _loadedCases = new Dictionary<string, CaseJsonData>();

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        public CaseJsonData LoadCaseFromJson(string caseId)
        {
            string path = Path.Combine(Application.streamingAssetsPath, _casesFolder, $"{caseId}.json");

            if (!File.Exists(path))
            {
                TextAsset jsonAsset = Resources.Load<TextAsset>(Path.Combine(_casesFolder, caseId));
                if (jsonAsset == null)
                {
                    Debug.LogError($"Cannot find case data: {caseId}");
                    return null;
                }
                return JsonUtility.FromJson<CaseJsonData>(jsonAsset.text);
            }

            string json = File.ReadAllText(path);
            return JsonUtility.FromJson<CaseJsonData>(json);
        }

        public List<string> GetAvailableCaseIds()
        {
            var caseIds = new List<string>();

            string resourcesPath = Path.Combine("Resources", _casesFolder);
            if (Directory.Exists(resourcesPath))
            {
                var files = Directory.GetFiles(resourcesPath, "*.json");
                foreach (var file in files)
                {
                    caseIds.Add(Path.GetFileNameWithoutExtension(file));
                }
            }

            string streamingPath = Path.Combine(Application.streamingAssetsPath, _casesFolder);
            if (Directory.Exists(streamingPath))
            {
                var files = Directory.GetFiles(streamingPath, "*.json");
                foreach (var file in files)
                {
                    caseIds.Add(Path.GetFileNameWithoutExtension(file));
                }
            }

            return caseIds;
        }

        public void SaveCaseToJson(CaseJsonData caseData, string caseId)
        {
            string json = JsonUtility.ToJson(caseData, true);
            string path = Path.Combine(Application.streamingAssetsPath, _casesFolder, $"{caseId}.json");
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, json);
        }
    }

    [System.Serializable]
    public class CaseJsonData
    {
        public string Id;
        public string CaseTitle;
        public string CaseDescription;
        public int CaseNumber;
        public string CaseDate;
        public int PerfectScoreThreshold;
        public string NormalEndingText;
        public string PerfectEndingText;
        public List<string> SceneIds;
        public List<string> EvidenceIds;
        public List<string> WitnessIds;
        public string TimelineId;
        public string DeductionBoardId;
        public List<AnswerKeyJsonData> AnswerKeys;
    }

    [System.Serializable]
    public class AnswerKeyJsonData
    {
        public string Id;
        public string QuestionId;
        public string QuestionText;
        public int PointValue;
        public List<string> CorrectAnswerIds;
        public bool RequiresAllCorrect;
        public string HintText;
    }

    [System.Serializable]
    public class CharacterJsonData
    {
        public string Id;
        public string CharacterId;
        public string CharacterName;
        public string CharacterDescription;
        public string Role;
        public bool IsSuspect;
        public bool IsWitness;
        public bool IsVictim;
        public List<CharacterRelationshipJsonData> Relationships;
    }

    [System.Serializable]
    public class CharacterRelationshipJsonData
    {
        public string TargetCharacterId;
        public string RelationshipType;
        public string RelationshipDescription;
    }

    [System.Serializable]
    public class EvidenceJsonData
    {
        public string Id;
        public string EvidenceId;
        public string EvidenceName;
        public string EvidenceDescription;
        public string Category;
        public List<EvidenceDetailJsonData> Details;
        public List<ContradictionPairJsonData> ContradictsWith;
        public List<string> Tags;
    }

    [System.Serializable]
    public class EvidenceDetailJsonData
    {
        public string DetailTitle;
        public string DetailContent;
        public bool IsInitiallyVisible;
        public List<string> RequiredEvidenceToReveal;
    }

    [System.Serializable]
    public class ContradictionPairJsonData
    {
        public string ContradictingEvidenceId;
        public string ContradictionDescription;
        public int ContradictionPointValue;
    }

    [System.Serializable]
    public class SceneJsonData
    {
        public string Id;
        public string SceneId;
        public string SceneName;
        public string SceneDescription;
        public bool IsInitiallyUnlocked;
        public List<string> RequiredEvidenceToUnlock;
        public List<InvestigationPointJsonData> InvestigationPoints;
    }

    [System.Serializable]
    public class InvestigationPointJsonData
    {
        public string Id;
        public string PointName;
        public string PointDescription;
        public string ExamineText;
        public float XPosition;
        public float YPosition;
        public List<string> EvidenceObtained;
        public List<string> WitnessUnlocked;
        public List<string> SceneUnlocked;
        public List<string> RequiredEvidence;
    }

    [System.Serializable]
    public class WitnessJsonData
    {
        public string Id;
        public string CharacterId;
        public bool IsInitiallyAvailable;
        public List<string> RequiredEvidenceToUnlock;
        public string UnlockText;
        public string OpeningDialogueNodeId;
        public List<string> DialogueNodeIds;
        public List<string> EvidenceOnUnlock;
        public List<string> HiddenEvidence;
    }

    [System.Serializable]
    public class DialogueNodeJsonData
    {
        public string Id;
        public string NodeType;
        public string SpeakerName;
        public string Emotion;
        public string DialogueText;
        public List<DialogueOptionJsonData> Options;
        public string NextNodeId;
        public List<string> EvidenceObtained;
        public List<string> RequiredEvidenceToUnlock;
        public ContradictionCheckJsonData ContradictionCheck;
    }

    [System.Serializable]
    public class DialogueOptionJsonData
    {
        public string OptionText;
        public string NextNodeId;
        public List<string> RequiredEvidence;
        public bool RequiresAllEvidence;
        public string LockedHint;
    }

    [System.Serializable]
    public class ContradictionCheckJsonData
    {
        public string CorrectContradictingEvidenceId;
        public string OnSuccessNodeId;
        public string OnFailureNodeId;
        public int SuccessPoints;
        public int MaxFailureAttempts;
        public string HintOnFailure;
    }

    [System.Serializable]
    public class TimelineJsonData
    {
        public string Id;
        public string TimelineTitle;
        public string TimelineDescription;
        public string StartTimeLabel;
        public string EndTimeLabel;
        public float TotalTimeHours;
        public List<string> EventIds;
        public List<string> CorrectOrderIds;
        public int PointsPerCorrectPlacement;
        public int BonusForPerfectOrder;
    }

    [System.Serializable]
    public class TimelineEventJsonData
    {
        public string Id;
        public string EventName;
        public string EventDescription;
        public string EventTimeLabel;
        public List<string> SupportingEvidence;
        public List<string> RequiredEvidenceToUnlock;
    }

    [System.Serializable]
    public class DeductionBoardJsonData
    {
        public string Id;
        public string BoardTitle;
        public string BoardDescription;
        public List<DeductionCharacterJsonData> Characters;
        public List<CorrectRelationshipJsonData> CorrectRelationships;
        public List<string> DeductionNodeIds;
        public List<JudgementOptionJsonData> SuspectOptions;
        public List<JudgementOptionJsonData> MethodOptions;
        public List<JudgementOptionJsonData> MotiveOptions;
        public int PointsPerCorrectRelationship;
        public int PointsPerCorrectDeduction;
        public int PointsForCorrectSuspect;
        public int PointsForCorrectMethod;
        public int PointsForCorrectMotive;
    }

    [System.Serializable]
    public class DeductionCharacterJsonData
    {
        public string CharacterId;
        public float BoardPositionX;
        public float BoardPositionY;
        public List<string> RequiredEvidenceToReveal;
    }

    [System.Serializable]
    public class CorrectRelationshipJsonData
    {
        public string CharacterAId;
        public string CharacterBId;
        public string RelationshipType;
        public List<string> SupportingEvidence;
        public string RelationshipDescription;
    }

    [System.Serializable]
    public class DeductionNodeJsonData
    {
        public string Id;
        public string NodeTitle;
        public string NodeQuestion;
        public float BoardPositionX;
        public float BoardPositionY;
        public List<DeductionOptionJsonData> Options;
        public List<string> RequiredEvidence;
        public List<string> RequiredCompletedNodeIds;
        public List<string> ConnectedCharacterIds;
        public List<string> ConnectedEvidenceIds;
    }

    [System.Serializable]
    public class DeductionOptionJsonData
    {
        public string OptionText;
        public bool IsCorrect;
        public string Explanation;
        public List<string> SupportingEvidence;
    }

    [System.Serializable]
    public class JudgementOptionJsonData
    {
        public string OptionId;
        public string OptionText;
        public bool IsCorrect;
        public List<string> RequiredEvidence;
        public string Explanation;
    }
}
