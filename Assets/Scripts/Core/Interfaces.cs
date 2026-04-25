namespace DetectiveGame.Core
{
    public interface IDataContainer<T>
    {
        T Data { get; }
    }

    public interface IInitializable
    {
        void Initialize();
    }

    public interface IResettable
    {
        void ResetState();
    }

    public interface ISavable
    {
        object GetSaveData();
        void LoadSaveData(object data);
    }

    public interface IProgressTracker
    {
        float Progress { get; }
        bool IsComplete { get; }
    }
}
