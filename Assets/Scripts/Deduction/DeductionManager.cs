using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using DetectiveGame.Core;
using DetectiveGame.Evidence;

namespace DetectiveGame.Deduction
{
    public class DeductionManager : MonoBehaviour, ICaseAware
    {
        public static DeductionManager Instance { get; private set; }

        public event Action<CharacterDataSO> OnCharacterRevealed;
        public event Action<CharacterDataSO, CharacterDataSO, RelationshipType> OnRelationshipAdded;
        public event Action<DeductionNodeSO> OnNodeUnlocked;
        public event Action<DeductionNodeSO, int> OnNodeAnswerSubmitted;
        public event Action<string, JudgementType> OnJudgementMade;
        public event Action<int> OnDeductionScoreChanged;
        public event Action OnDeductionCleared;

        private DeductionBoardDataSO _currentBoard;
        private Dictionary<string, CharacterState> _characterStates = new Dictionary<string, CharacterState>();
        private Dictionary<string, NodeState> _nodeStates = new Dictionary<string, NodeState>();
        private List<PlacedRelationship> _placedRelationships = new List<PlacedRelationship>();
        private Dictionary<JudgementType, string> _finalJudgements = new Dictionary<JudgementType, string>();
        private int _currentScore;
        private CaseInstance _boundCase;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        public void OnCaseChanged(CaseInstance newCase)
        {
            _boundCase = newCase;
        }

        public void OnCaseCleared()
        {
            ClearAllStates();
            _boundCase = null;
        }

        public void SaveStateToCase(CaseInstance currentCase)
        {
            var state = currentCase.DeductionState;
            state.CharacterStates.Clear();
            state.NodeStates.Clear();
            state.PlacedRelationships.Clear();
            state.FinalJudgements.Clear();

            foreach (var kvp in _characterStates)
            {
                state.CharacterStates[kvp.Key] = new CharacterStateEntry
                {
                    IsRevealed = kvp.Value.IsRevealed
                };
            }

            foreach (var kvp in _nodeStates)
            {
                state.NodeStates[kvp.Key] = new NodeStateEntry
                {
                    IsUnlocked = kvp.Value.IsUnlocked,
                    IsAnswered = kvp.Value.IsAnswered,
                    SelectedOptionIndex = kvp.Value.SelectedOptionIndex
                };
            }

            state.PlacedRelationships = _placedRelationships
                .Select(r => new PlacedRelationshipEntry
                {
                    CharacterAId = r.CharacterA.CharacterId,
                    CharacterBId = r.CharacterB.CharacterId,
                    RelationshipType = r.RelationshipType
                })
                .ToList();

            foreach (var kvp in _finalJudgements)
            {
                state.FinalJudgements[kvp.Key.ToString()] = kvp.Value;
            }

            state.BoardId = _currentBoard?.Id ?? "";
            state.CurrentScore = _currentScore;
        }

        public void LoadStateFromCase(CaseInstance currentCase)
        {
            var state = currentCase.DeductionState;
            if (state.CharacterStates.Count == 0 && state.NodeStates.Count == 0) return;

            var characterLookup = new Dictionary<string, CharacterDataSO>();
            var nodeLookup = new Dictionary<string, DeductionNodeSO>();

            if (currentCase.CaseData?.DeductionBoard != null)
            {
                var board = currentCase.CaseData.DeductionBoard;
                foreach (var dedChar in board.Characters)
                {
                    characterLookup[dedChar.Character.CharacterId] = dedChar.Character;
                }
                foreach (var node in board.DeductionNodes)
                {
                    nodeLookup[node.Id] = node;
                }
            }

            var deductionStateData = new DeductionStateData
            {
                BoardId = state.BoardId,
                CurrentScore = state.CurrentScore,
                CharacterStates = state.CharacterStates,
                NodeStates = state.NodeStates,
                PlacedRelationships = state.PlacedRelationships,
                FinalJudgements = state.FinalJudgements
            };

            LoadDeductionStateData(deductionStateData, currentCase.CaseData?.DeductionBoard, characterLookup, nodeLookup);
        }

        public void ClearAllStates()
        {
            _currentBoard = null;
            _characterStates.Clear();
            _nodeStates.Clear();
            _placedRelationships.Clear();
            _finalJudgements.Clear();
            _currentScore = 0;
            OnDeductionCleared?.Invoke();
        }

        public void InitializeBoard(DeductionBoardDataSO board)
        {
            _currentBoard = board;
            _characterStates.Clear();
            _nodeStates.Clear();
            _placedRelationships.Clear();
            _finalJudgements.Clear();
            _currentScore = 0;

            if (board == null) return;

            foreach (var dedChar in board.Characters)
            {
                bool isRevealed = dedChar.RequiredEvidenceToReveal.Count == 0;
                _characterStates[dedChar.Character.CharacterId] = new CharacterState
                {
                    Character = dedChar.Character,
                    DeductionCharacter = dedChar,
                    IsRevealed = isRevealed
                };

                if (isRevealed)
                {
                    OnCharacterRevealed?.Invoke(dedChar.Character);
                }
            }

            foreach (var node in board.DeductionNodes)
            {
                bool isUnlocked = IsNodeUnlockable(node);
                _nodeStates[node.Id] = new NodeState
                {
                    Node = node,
                    IsUnlocked = isUnlocked,
                    IsAnswered = false,
                    SelectedOptionIndex = -1
                };

                if (isUnlocked)
                {
                    OnNodeUnlocked?.Invoke(node);
                }
            }
        }

        public void CheckForRevealableCharacters()
        {
            if (_currentBoard == null) return;

            var evidenceManager = EvidenceManager.Instance;
            if (evidenceManager == null) return;

            foreach (var dedChar in _currentBoard.Characters)
            {
                if (_characterStates.TryGetValue(dedChar.Character.CharacterId, out var state) && !state.IsRevealed)
                {
                    bool allRequired = true;
                    foreach (var required in dedChar.RequiredEvidenceToReveal)
                    {
                        if (!evidenceManager.IsEvidenceCollected(required))
                        {
                            allRequired = false;
                            break;
                        }
                    }

                    if (allRequired)
                    {
                        state.IsRevealed = true;
                        OnCharacterRevealed?.Invoke(dedChar.Character);
                    }
                }
            }
        }

        public void CheckForUnlockableNodes()
        {
            if (_currentBoard == null) return;

            foreach (var node in _currentBoard.DeductionNodes)
            {
                if (_nodeStates.TryGetValue(node.Id, out var state) && !state.IsUnlocked)
                {
                    if (IsNodeUnlockable(node))
                    {
                        state.IsUnlocked = true;
                        OnNodeUnlocked?.Invoke(node);
                    }
                }
            }
        }

        private bool IsNodeUnlockable(DeductionNodeSO node)
        {
            var evidenceManager = EvidenceManager.Instance;

            foreach (var required in node.RequiredEvidence)
            {
                if (evidenceManager == null || !evidenceManager.IsEvidenceCollected(required))
                {
                    return false;
                }
            }

            foreach (var requiredNode in node.RequiredCompletedNodes)
            {
                if (!_nodeStates.TryGetValue(requiredNode.Id, out var reqState) || !reqState.IsAnswered)
                {
                    return false;
                }
            }

            return true;
        }

        public bool IsCharacterRevealed(CharacterDataSO character)
        {
            return _characterStates.TryGetValue(character.CharacterId, out var state) && state.IsRevealed;
        }

        public List<CharacterDataSO> GetRevealedCharacters()
        {
            return _characterStates.Values
                .Where(s => s.IsRevealed)
                .Select(s => s.Character)
                .ToList();
        }

        public DeductionCharacter GetDeductionCharacter(CharacterDataSO character)
        {
            return _characterStates.TryGetValue(character.CharacterId, out var state)
                ? state.DeductionCharacter
                : null;
        }

        public bool AddRelationship(CharacterDataSO charA, CharacterDataSO charB, RelationshipType type)
        {
            if (!IsCharacterRevealed(charA) || !IsCharacterRevealed(charB))
            {
                return false;
            }

            if (charA == charB)
            {
                return false;
            }

            var existing = _placedRelationships.FirstOrDefault(r =>
                (r.CharacterA == charA && r.CharacterB == charB) ||
                (r.CharacterA == charB && r.CharacterB == charA));

            if (existing != null)
            {
                return false;
            }

            _placedRelationships.Add(new PlacedRelationship
            {
                CharacterA = charA,
                CharacterB = charB,
                RelationshipType = type
            });

            CheckRelationshipScore(charA, charB, type);
            OnRelationshipAdded?.Invoke(charA, charB, type);

            return true;
        }

        private void CheckRelationshipScore(CharacterDataSO charA, CharacterDataSO charB, RelationshipType type)
        {
            if (_currentBoard == null) return;

            var correct = _currentBoard.CorrectRelationships.FirstOrDefault(r =>
                (r.CharacterA == charA && r.CharacterB == charB && r.RelationshipType == type) ||
                (r.CharacterA == charB && r.CharacterB == charA && r.RelationshipType == type));

            if (correct != null)
            {
                _currentScore += _currentBoard.PointsPerCorrectRelationship;
                OnDeductionScoreChanged?.Invoke(_currentScore);
            }
        }

        public List<PlacedRelationship> GetPlacedRelationships()
        {
            return new List<PlacedRelationship>(_placedRelationships);
        }

        public bool IsNodeUnlocked(DeductionNodeSO node)
        {
            return _nodeStates.TryGetValue(node.Id, out var state) && state.IsUnlocked;
        }

        public bool IsNodeAnswered(DeductionNodeSO node)
        {
            return _nodeStates.TryGetValue(node.Id, out var state) && state.IsAnswered;
        }

        public int GetNodeSelectedOption(DeductionNodeSO node)
        {
            return _nodeStates.TryGetValue(node.Id, out var state) ? state.SelectedOptionIndex : -1;
        }

        public List<DeductionNodeSO> GetUnlockedNodes()
        {
            return _nodeStates.Values
                .Where(s => s.IsUnlocked)
                .Select(s => s.Node)
                .ToList();
        }

        public bool SubmitNodeAnswer(DeductionNodeSO node, int optionIndex)
        {
            if (!_nodeStates.TryGetValue(node.Id, out var state))
            {
                return false;
            }

            if (!state.IsUnlocked || state.IsAnswered)
            {
                return false;
            }

            if (optionIndex < 0 || optionIndex >= node.Options.Count)
            {
                return false;
            }

            state.IsAnswered = true;
            state.SelectedOptionIndex = optionIndex;

            var option = node.Options[optionIndex];
            if (option.IsCorrect && _currentBoard != null)
            {
                _currentScore += _currentBoard.PointsPerCorrectDeduction;
                OnDeductionScoreChanged?.Invoke(_currentScore);
            }

            OnNodeAnswerSubmitted?.Invoke(node, optionIndex);
            CheckForUnlockableNodes();

            return true;
        }

        public bool IsOptionAvailable(JudgementOption option)
        {
            var evidenceManager = EvidenceManager.Instance;
            if (evidenceManager == null)
            {
                return option.RequiredEvidence.Count == 0;
            }

            return option.RequiredEvidence.All(evidenceManager.IsEvidenceCollected);
        }

        public List<JudgementOption> GetAvailableOptions(JudgementType type)
        {
            if (_currentBoard == null) return new List<JudgementOption>();

            var options = type switch
            {
                JudgementType.Suspect => _currentBoard.SuspectOptions,
                JudgementType.Method => _currentBoard.MethodOptions,
                JudgementType.Motive => _currentBoard.MotiveOptions,
                _ => new List<JudgementOption>()
            };

            return options.Where(IsOptionAvailable).ToList();
        }

        public bool MakeJudgement(JudgementType type, string optionId)
        {
            if (_currentBoard == null) return false;

            var options = type switch
            {
                JudgementType.Suspect => _currentBoard.SuspectOptions,
                JudgementType.Method => _currentBoard.MethodOptions,
                JudgementType.Motive => _currentBoard.MotiveOptions,
                _ => new List<JudgementOption>()
            };

            var option = options.FirstOrDefault(o => o.OptionId == optionId);
            if (option == null || !IsOptionAvailable(option))
            {
                return false;
            }

            _finalJudgements[type] = optionId;

            if (option.IsCorrect)
            {
                int points = type switch
                {
                    JudgementType.Suspect => _currentBoard.PointsForCorrectSuspect,
                    JudgementType.Method => _currentBoard.PointsForCorrectMethod,
                    JudgementType.Motive => _currentBoard.PointsForCorrectMotive,
                    _ => 0
                };
                _currentScore += points;
                OnDeductionScoreChanged?.Invoke(_currentScore);
            }

            OnJudgementMade?.Invoke(optionId, type);
            return true;
        }

        public string GetJudgement(JudgementType type)
        {
            return _finalJudgements.TryGetValue(type, out var id) ? id : null;
        }

        public int GetCurrentScore()
        {
            return _currentScore;
        }

        public int CalculateTotalRelationshipScore()
        {
            if (_currentBoard == null) return 0;

            int score = 0;
            foreach (var placed in _placedRelationships)
            {
                var correct = _currentBoard.CorrectRelationships.FirstOrDefault(r =>
                    (r.CharacterA == placed.CharacterA && r.CharacterB == placed.CharacterB && r.RelationshipType == placed.RelationshipType) ||
                    (r.CharacterA == placed.CharacterB && r.CharacterB == placed.CharacterA && r.RelationshipType == placed.RelationshipType));

                if (correct != null)
                {
                    score += _currentBoard.PointsPerCorrectRelationship;
                }
            }
            return score;
        }

        public int CalculateTotalDeductionScore()
        {
            if (_currentBoard == null) return 0;

            int score = 0;
            foreach (var kvp in _nodeStates)
            {
                if (kvp.Value.IsAnswered && kvp.Value.SelectedOptionIndex >= 0)
                {
                    var option = kvp.Value.Node.Options[kvp.Value.SelectedOptionIndex];
                    if (option.IsCorrect)
                    {
                        score += _currentBoard.PointsPerCorrectDeduction;
                    }
                }
            }
            return score;
        }

        public int CalculateJudgementScore()
        {
            if (_currentBoard == null) return 0;

            int score = 0;

            if (_finalJudgements.TryGetValue(JudgementType.Suspect, out var suspectId))
            {
                var option = _currentBoard.SuspectOptions.FirstOrDefault(o => o.OptionId == suspectId);
                if (option != null && option.IsCorrect)
                {
                    score += _currentBoard.PointsForCorrectSuspect;
                }
            }

            if (_finalJudgements.TryGetValue(JudgementType.Method, out var methodId))
            {
                var option = _currentBoard.MethodOptions.FirstOrDefault(o => o.OptionId == methodId);
                if (option != null && option.IsCorrect)
                {
                    score += _currentBoard.PointsForCorrectMethod;
                }
            }

            if (_finalJudgements.TryGetValue(JudgementType.Motive, out var motiveId))
            {
                var option = _currentBoard.MotiveOptions.FirstOrDefault(o => o.OptionId == motiveId);
                if (option != null && option.IsCorrect)
                {
                    score += _currentBoard.PointsForCorrectMotive;
                }
            }

            return score;
        }

        public DeductionBoardDataSO CurrentBoard => _currentBoard;

        public DeductionStateData GetDeductionStateData()
        {
            var data = new DeductionStateData();
            data.BoardId = _currentBoard?.Id ?? "";
            data.CurrentScore = _currentScore;

            foreach (var kvp in _characterStates)
            {
                data.CharacterStates.Add(kvp.Key, new CharacterStateEntry
                {
                    IsRevealed = kvp.Value.IsRevealed
                });
            }

            foreach (var kvp in _nodeStates)
            {
                data.NodeStates.Add(kvp.Key, new NodeStateEntry
                {
                    IsUnlocked = kvp.Value.IsUnlocked,
                    IsAnswered = kvp.Value.IsAnswered,
                    SelectedOptionIndex = kvp.Value.SelectedOptionIndex
                });
            }

            data.PlacedRelationships = _placedRelationships
                .Select(r => new PlacedRelationshipEntry
                {
                    CharacterAId = r.CharacterA.CharacterId,
                    CharacterBId = r.CharacterB.CharacterId,
                    RelationshipType = r.RelationshipType
                })
                .ToList();

            foreach (var kvp in _finalJudgements)
            {
                data.FinalJudgements[kvp.Key.ToString()] = kvp.Value;
            }

            return data;
        }

        public void LoadDeductionStateData(DeductionStateData data, DeductionBoardDataSO board,
            Dictionary<string, CharacterDataSO> characterLookup,
            Dictionary<string, DeductionNodeSO> nodeLookup)
        {
            _currentBoard = board;
            _currentScore = data.CurrentScore;

            _characterStates.Clear();
            if (board != null)
            {
                foreach (var dedChar in board.Characters)
                {
                    if (data.CharacterStates.TryGetValue(dedChar.Character.CharacterId, out var entry))
                    {
                        _characterStates[dedChar.Character.CharacterId] = new CharacterState
                        {
                            Character = dedChar.Character,
                            DeductionCharacter = dedChar,
                            IsRevealed = entry.IsRevealed
                        };
                    }
                }
            }

            _nodeStates.Clear();
            if (board != null)
            {
                foreach (var node in board.DeductionNodes)
                {
                    if (data.NodeStates.TryGetValue(node.Id, out var entry))
                    {
                        _nodeStates[node.Id] = new NodeState
                        {
                            Node = node,
                            IsUnlocked = entry.IsUnlocked,
                            IsAnswered = entry.IsAnswered,
                            SelectedOptionIndex = entry.SelectedOptionIndex
                        };
                    }
                }
            }

            _placedRelationships.Clear();
            foreach (var entry in data.PlacedRelationships)
            {
                if (characterLookup.TryGetValue(entry.CharacterAId, out var charA) &&
                    characterLookup.TryGetValue(entry.CharacterBId, out var charB))
                {
                    _placedRelationships.Add(new PlacedRelationship
                    {
                        CharacterA = charA,
                        CharacterB = charB,
                        RelationshipType = entry.RelationshipType
                    });
                }
            }

            _finalJudgements.Clear();
            foreach (var kvp in data.FinalJudgements)
            {
                if (Enum.TryParse<JudgementType>(kvp.Key, out var type))
                {
                    _finalJudgements[type] = kvp.Value;
                }
            }
        }
    }

    public class CharacterState
    {
        public CharacterDataSO Character;
        public DeductionCharacter DeductionCharacter;
        public bool IsRevealed;
    }

    public class NodeState
    {
        public DeductionNodeSO Node;
        public bool IsUnlocked;
        public bool IsAnswered;
        public int SelectedOptionIndex;
    }

    public class PlacedRelationship
    {
        public CharacterDataSO CharacterA;
        public CharacterDataSO CharacterB;
        public RelationshipType RelationshipType;
    }

    public enum JudgementType
    {
        Suspect,
        Method,
        Motive
    }

    [System.Serializable]
    public class DeductionStateData
    {
        public string BoardId;
        public int CurrentScore;
        public Dictionary<string, CharacterStateEntry> CharacterStates = new Dictionary<string, CharacterStateEntry>();
        public Dictionary<string, NodeStateEntry> NodeStates = new Dictionary<string, NodeStateEntry>();
        public List<PlacedRelationshipEntry> PlacedRelationships = new List<PlacedRelationshipEntry>();
        public Dictionary<string, string> FinalJudgements = new Dictionary<string, string>();
    }

    [System.Serializable]
    public class CharacterStateEntry
    {
        public bool IsRevealed;
    }

    [System.Serializable]
    public class NodeStateEntry
    {
        public bool IsUnlocked;
        public bool IsAnswered;
        public int SelectedOptionIndex;
    }

    [System.Serializable]
    public class PlacedRelationshipEntry
    {
        public string CharacterAId;
        public string CharacterBId;
        public RelationshipType RelationshipType;
    }
}
