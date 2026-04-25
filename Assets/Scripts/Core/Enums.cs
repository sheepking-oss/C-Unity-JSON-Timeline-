namespace DetectiveGame.Core
{
    public enum InvestigationStatus
    {
        Locked,
        Available,
        Investigated
    }

    public enum EvidenceCategory
    {
        Physical,
        Testimony,
        Document,
        Forensic
    }

    public enum DeductionResult
    {
        Correct,
        Incorrect,
        Incomplete
    }

    public enum CaseOutcome
    {
        InProgress,
        ClosedNormal,
        ClosedPerfect
    }

    public enum RelationshipType
    {
        Friend,
        Family,
        Colleague,
        Enemy,
        Neutral,
        Unknown
    }
}
