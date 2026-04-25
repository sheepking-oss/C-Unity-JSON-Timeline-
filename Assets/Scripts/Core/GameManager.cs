using UnityEngine;
using UnityEngine.SceneManagement;

namespace DetectiveGame.Core
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Managers")]
        [SerializeField] private CaseResolution.CaseManager _caseManager;
        [SerializeField] private Investigation.InvestigationManager _investigationManager;
        [SerializeField] private Evidence.EvidenceManager _evidenceManager;
        [SerializeField] private Witness.DialogueManager _dialogueManager;
        [SerializeField] private Timeline.TimelineManager _timelineManager;
        [SerializeField] private Deduction.DeductionManager _deductionManager;
        [SerializeField] private CaseResolution.ScoreManager _scoreManager;
        [SerializeField] private Investigation.ContradictionSystem _contradictionSystem;

        private GameState _currentState;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            _currentState = GameState.MainMenu;
        }

        private void Start()
        {
            InitializeManagers();
        }

        private void InitializeManagers()
        {
        }

        public void StartNewGame(CaseDataSO caseData)
        {
            if (_caseManager != null)
            {
                _caseManager.StartCase(caseData);
            }
            _currentState = GameState.Investigation;
        }

        public void LoadGame(string saveSlot)
        {
            if (_caseManager != null)
            {
                _caseManager.LoadGame(saveSlot);
            }
            _currentState = GameState.Investigation;
        }

        public void SaveCurrentGame(string slotName)
        {
            if (_caseManager != null)
            {
                _caseManager.SaveGame(slotName);
            }
        }

        public void ChangeGameState(GameState newState)
        {
            _currentState = newState;
        }

        public void ReturnToMainMenu()
        {
            _currentState = GameState.MainMenu;
        }

        public void ExitGame()
        {
            Application.Quit();
        }

        public GameState CurrentState => _currentState;
        public CaseResolution.CaseManager CaseManager => _caseManager;
        public Investigation.InvestigationManager InvestigationManager => _investigationManager;
        public Evidence.EvidenceManager EvidenceManager => _evidenceManager;
        public Witness.DialogueManager DialogueManager => _dialogueManager;
        public Timeline.TimelineManager TimelineManager => _timelineManager;
        public Deduction.DeductionManager DeductionManager => _deductionManager;
        public CaseResolution.ScoreManager ScoreManager => _scoreManager;
        public Investigation.ContradictionSystem ContradictionSystem => _contradictionSystem;
    }

    public enum GameState
    {
        MainMenu,
        CaseSelect,
        Investigation,
        Dialogue,
        ContradictionMode,
        Timeline,
        DeductionBoard,
        FinalJudgement,
        CaseClosing,
        Credits
    }
}
