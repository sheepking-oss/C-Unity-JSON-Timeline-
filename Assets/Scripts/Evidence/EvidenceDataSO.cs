using System.Collections.Generic;
using UnityEngine;
using DetectiveGame.Core;

namespace DetectiveGame.Evidence
{
    [CreateAssetMenu(fileName = "NewEvidence", menuName = "Detective Game/Evidence Data")]
    public class EvidenceDataSO : IdentifiableSO
    {
        [Header("Basic Information")]
        [SerializeField] private string _evidenceName;
        [SerializeField] private string _evidenceDescription;
        [SerializeField] private EvidenceCategory _category;
        [SerializeField] private Sprite _evidenceImage;
        [SerializeField] private string _evidenceId;

        [Header("Detailed Info")]
        [SerializeField] private List<EvidenceDetail> _details = new List<EvidenceDetail>();

        [Header("Contradiction Info")]
        [SerializeField] private List<ContradictionPair> _contradictsWith = new List<ContradictionPair>();

        [Header("Tagging")]
        [SerializeField] private List<string> _tags = new List<string>();

        public string EvidenceName => _evidenceName;
        public string EvidenceDescription => _evidenceDescription;
        public EvidenceCategory Category => _category;
        public Sprite EvidenceImage => _evidenceImage;
        public string EvidenceId => _evidenceId;
        public IReadOnlyList<EvidenceDetail> Details => _details;
        public IReadOnlyList<ContradictionPair> ContradictsWith => _contradictsWith;
        public IReadOnlyList<string> Tags => _tags;
    }

    [System.Serializable]
    public class EvidenceDetail
    {
        [SerializeField] private string _detailTitle;
        [SerializeField] private string _detailContent;
        [SerializeField] private bool _isInitiallyVisible;
        [SerializeField] private List<EvidenceDataSO> _requiredEvidenceToReveal = new List<EvidenceDataSO>();

        public string DetailTitle => _detailTitle;
        public string DetailContent => _detailContent;
        public bool IsInitiallyVisible => _isInitiallyVisible;
        public IReadOnlyList<EvidenceDataSO> RequiredEvidenceToReveal => _requiredEvidenceToReveal;
    }

    [System.Serializable]
    public class ContradictionPair
    {
        [SerializeField] private EvidenceDataSO _contradictingEvidence;
        [SerializeField] private string _contradictionDescription;
        [SerializeField] private int _contradictionPointValue;

        public EvidenceDataSO ContradictingEvidence => _contradictingEvidence;
        public string ContradictionDescription => _contradictionDescription;
        public int ContradictionPointValue => _contradictionPointValue;
    }
}
