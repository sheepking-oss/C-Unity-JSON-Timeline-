using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using DetectiveGame.Core;
using DetectiveGame.Evidence;

namespace DetectiveGame.Witness
{
    public class DialogueManager : MonoBehaviour, ICaseAware
    {
        public static DialogueManager Instance { get; private set; }

        public event Action<DialogueNodeSO> OnDialogueStarted;
        public event Action<DialogueNodeSO> OnDialogueNodeChanged;
        public event Action<DialogueOption> OnOptionSelected;
        public event Action<EvidenceDataSO> OnEvidenceFromDialogue;
        public event Action<bool, string> OnContradictionResult;
        public event Action OnDialogueEnded;
        public event Action<WitnessDataSO> OnWitnessUnlocked;
        public event Action OnDialogueCleared;

        private Dictionary<string, WitnessState> _witnessStates = new Dictionary<string, WitnessState>();
        private WitnessDataSO _currentWitness;
        private DialogueNodeSO _currentNode;
        private int _contradictionFailures;
        private DialogueNodeSO _contradictionCheckNode;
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
            var state = currentCase.DialogueState;
            state.WitnessStates.Clear();

            foreach (var kvp in _witnessStates)
            {
                state.WitnessStates[kvp.Key] = new WitnessStateEntry
                {
                    IsAvailable = kvp.Value.IsAvailable,
                    SpokenTo = kvp.Value.SpokenTo,
                    CompletedNodes = kvp.Value.CompletedNodes.ToList()
                };
            }

            state.CurrentWitnessId = _currentWitness?.Id ?? "";
            state.CurrentNodeId = _currentNode?.Id ?? "";
            state.ContradictionFailures = _contradictionFailures;
        }

        public void LoadStateFromCase(CaseInstance currentCase)
        {
            var state = currentCase.DialogueState;
            if (state.WitnessStates.Count == 0) return;

            var witnessLookup = new Dictionary<string, WitnessDataSO>();
            if (currentCase.CaseData != null)
            {
                foreach (var witness in currentCase.CaseData.Witnesses)
                {
                    witnessLookup[witness.Id] = witness;
                }
            }

            var dialogueStateData = new DialogueStateData
            {
                WitnessStates = state.WitnessStates
            };

            LoadDialogueStateData(dialogueStateData, witnessLookup);
        }

        public void ClearAllStates()
        {
            _witnessStates.Clear();
            _currentWitness = null;
            _currentNode = null;
            _contradictionFailures = 0;
            _contradictionCheckNode = null;
            OnDialogueCleared?.Invoke();
        }

        public void InitializeWitnesses(IEnumerable<WitnessDataSO> witnesses)
        {
            _witnessStates.Clear();
            foreach (var witness in witnesses)
            {
                _witnessStates[witness.Id] = new WitnessState
                {
                    Witness = witness,
                    IsAvailable = witness.IsInitiallyAvailable,
                    SpokenTo = false,
                    CompletedNodes = new HashSet<string>(),
                    DialogueProgress = new Dictionary<string, string>()
                };
            }
        }

        public bool IsWitnessAvailable(WitnessDataSO witness)
        {
            if (!_witnessStates.TryGetValue(witness.Id, out var state))
            {
                return false;
            }
            return state.IsAvailable;
        }

        public bool TryUnlockWitness(WitnessDataSO witness)
        {
            if (!_witnessStates.TryGetValue(witness.Id, out var state))
            {
                return false;
            }

            if (state.IsAvailable)
            {
                return false;
            }

            var evidenceManager = EvidenceManager.Instance;
            if (evidenceManager == null)
            {
                return false;
            }

            foreach (var required in witness.RequiredEvidenceToUnlock)
            {
                if (!evidenceManager.IsEvidenceCollected(required))
                {
                    return false;
                }
            }

            state.IsAvailable = true;

            foreach (var evidence in witness.EvidenceOnUnlock)
            {
                evidenceManager.AddEvidence(evidence);
                OnEvidenceFromDialogue?.Invoke(evidence);
            }

            OnWitnessUnlocked?.Invoke(witness);
            return true;
        }

        public void StartDialogue(WitnessDataSO witness)
        {
            if (!IsWitnessAvailable(witness))
            {
                return;
            }

            _currentWitness = witness;
            _contradictionFailures = 0;

            if (_witnessStates.TryGetValue(witness.Id, out var state))
            {
                state.SpokenTo = true;
            }

            var startingNode = witness.OpeningDialogue;

            OnDialogueStarted?.Invoke(startingNode);
            SetCurrentNode(startingNode);
        }

        private void SetCurrentNode(DialogueNodeSO node)
        {
            _currentNode = node;

            if (_witnessStates.TryGetValue(_currentWitness.Id, out var state))
            {
                state.CompletedNodes.Add(node.Id);
            }

            OnDialogueNodeChanged?.Invoke(node);

            if (node.EvidenceObtained.Count > 0)
            {
                var evidenceManager = EvidenceManager.Instance;
                if (evidenceManager != null)
                {
                    foreach (var evidence in node.EvidenceObtained)
                    {
                        evidenceManager.AddEvidence(evidence);
                        OnEvidenceFromDialogue?.Invoke(evidence);
                    }
                }
            }

            if (node.NodeType == DialogueNodeType.End)
            {
                OnDialogueEnded?.Invoke();
            }
        }

        public void ContinueDialogue()
        {
            if (_currentNode == null)
            {
                return;
            }

            if (_currentNode.NodeType != DialogueNodeType.SingleSpeaker)
            {
                return;
            }

            if (_currentNode.NextNode != null)
            {
                SetCurrentNode(_currentNode.NextNode);
            }
            else
            {
                OnDialogueEnded?.Invoke();
            }
        }

        public void SelectOption(DialogueOption option)
        {
            if (!CanSelectOption(option))
            {
                return;
            }

            OnOptionSelected?.Invoke(option);

            if (option.NextNode != null)
            {
                SetCurrentNode(option.NextNode);
            }
        }

        public bool CanSelectOption(DialogueOption option)
        {
            var evidenceManager = EvidenceManager.Instance;
            if (evidenceManager == null)
            {
                return option.RequiredEvidence.Count == 0;
            }

            if (option.RequiresAllEvidence)
            {
                return option.RequiredEvidence.All(evidenceManager.IsEvidenceCollected);
            }

            return option.RequiredEvidence.Count == 0 ||
                   option.RequiredEvidence.Any(evidenceManager.IsEvidenceCollected);
        }

        public List<DialogueOption> GetAvailableOptions(DialogueNodeSO node)
        {
            return node.Options.Where(CanSelectOption).ToList();
        }

        public void StartContradictionMode(DialogueNodeSO contradictionCheckNode)
        {
            if (contradictionCheckNode.NodeType != DialogueNodeType.ContradictionCheck)
            {
                return;
            }

            _contradictionCheckNode = contradictionCheckNode;
            _contradictionFailures = 0;
        }

        public bool SubmitContradiction(EvidenceDataSO evidence)
        {
            if (_contradictionCheckNode == null ||
                _contradictionCheckNode.ContradictionCheck == null)
            {
                return false;
            }

            var checkData = _contradictionCheckNode.ContradictionCheck;
            bool isCorrect = evidence == checkData.CorrectContradictingEvidence;

            if (isCorrect)
            {
                OnContradictionResult?.Invoke(true, $"正确！你发现了矛盾！获得 {checkData.SuccessPoints} 分。");
                SetCurrentNode(checkData.OnSuccessNode);
                _contradictionCheckNode = null;
                _contradictionFailures = 0;
                return true;
            }
            else
            {
                _contradictionFailures++;
                bool isMaxFailures = checkData.MaxFailureAttempts > 0 &&
                                      _contradictionFailures >= checkData.MaxFailureAttempts;

                string message = isMaxFailures
                    ? $"错误次数过多。{checkData.HintOnFailure}"
                    : $"这不是正确的证据。{checkData.HintOnFailure} ({_contradictionFailures}/{checkData.MaxFailureAttempts})";

                OnContradictionResult?.Invoke(false, message);

                if (isMaxFailures)
                {
                    SetCurrentNode(checkData.OnFailureNode);
                    _contradictionCheckNode = null;
                    _contradictionFailures = 0;
                }
                return false;
            }
        }

        public void CancelContradiction()
        {
            _contradictionCheckNode = null;
            _contradictionFailures = 0;
        }

        public bool HasSpokenToWitness(WitnessDataSO witness)
        {
            return _witnessStates.TryGetValue(witness.Id, out var state) && state.SpokenTo;
        }

        public DialogueNodeSO CurrentNode => _currentNode;
        public WitnessDataSO CurrentWitness => _currentWitness;
        public bool IsInContradictionMode => _contradictionCheckNode != null;

        public DialogueStateData GetDialogueStateData()
        {
            var data = new DialogueStateData();
            foreach (var kvp in _witnessStates)
            {
                data.WitnessStates.Add(kvp.Key, new WitnessStateEntry
                {
                    IsAvailable = kvp.Value.IsAvailable,
                    SpokenTo = kvp.Value.SpokenTo,
                    CompletedNodes = kvp.Value.CompletedNodes.ToList()
                });
            }
            return data;
        }

        public void LoadDialogueStateData(DialogueStateData data, Dictionary<string, WitnessDataSO> witnessLookup)
        {
            foreach (var kvp in data.WitnessStates)
            {
                if (witnessLookup.TryGetValue(kvp.Key, out var witness))
                {
                    _witnessStates[kvp.Key] = new WitnessState
                    {
                        Witness = witness,
                        IsAvailable = kvp.Value.IsAvailable,
                        SpokenTo = kvp.Value.SpokenTo,
                        CompletedNodes = new HashSet<string>(kvp.Value.CompletedNodes),
                        DialogueProgress = new Dictionary<string, string>()
                    };
                }
            }
        }
    }

    public class WitnessState
    {
        public WitnessDataSO Witness;
        public bool IsAvailable;
        public bool SpokenTo;
        public HashSet<string> CompletedNodes;
        public Dictionary<string, string> DialogueProgress;
    }

    [System.Serializable]
    public class DialogueStateData
    {
        public Dictionary<string, WitnessStateEntry> WitnessStates = new Dictionary<string, WitnessStateEntry>();
    }

    [System.Serializable]
    public class WitnessStateEntry
    {
        public bool IsAvailable;
        public bool SpokenTo;
        public List<string> CompletedNodes;
    }
}
