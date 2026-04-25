using System.Collections.Generic;
using UnityEngine;

namespace DetectiveGame.Core
{
    [CreateAssetMenu(fileName = "NewCharacter", menuName = "Detective Game/Character Data")]
    public class CharacterDataSO : IdentifiableSO
    {
        [Header("Basic Info")]
        [SerializeField] private string _characterName;
        [SerializeField] private string _characterDescription;
        [SerializeField] private Sprite _characterPortrait;
        [SerializeField] private string _characterId;

        [Header("Role")]
        [SerializeField] private CharacterRole _role;
        [SerializeField] private bool _isSuspect;
        [SerializeField] private bool _isWitness;
        [SerializeField] private bool _isVictim;

        [Header("Relationships")]
        [SerializeField] private List<CharacterRelationship> _relationships = new List<CharacterRelationship>();

        public string CharacterName => _characterName;
        public string CharacterDescription => _characterDescription;
        public Sprite CharacterPortrait => _characterPortrait;
        public string CharacterId => _characterId;
        public CharacterRole Role => _role;
        public bool IsSuspect => _isSuspect;
        public bool IsWitness => _isWitness;
        public bool IsVictim => _isVictim;
        public IReadOnlyList<CharacterRelationship> Relationships => _relationships;
    }

    [System.Serializable]
    public class CharacterRelationship
    {
        [SerializeField] private CharacterDataSO _targetCharacter;
        [SerializeField] private RelationshipType _relationshipType;
        [SerializeField] private string _relationshipDescription;

        public CharacterDataSO TargetCharacter => _targetCharacter;
        public RelationshipType RelationshipType => _relationshipType;
        public string RelationshipDescription => _relationshipDescription;
    }

    public enum CharacterRole
    {
        Protagonist,
        Victim,
        Suspect,
        Witness,
        NPC,
        Unknown
    }
}
