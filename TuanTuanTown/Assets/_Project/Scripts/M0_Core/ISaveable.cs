namespace TuanTuanTown.Core
{
    /// <summary>
    /// Decoupled persistence contract for S7 local JSON Save/Load system.
    /// </summary>
    public interface ISaveable
    {
        string SaveKey { get; }
        string CaptureStateJson();
        void RestoreStateJson(string json);
    }
}
