namespace PipeFlow.Save
{
    /// <summary>
    /// Raw persistence seam. Gameplay talks to <see cref="SaveManager"/>, which delegates
    /// storage here — so a cloud implementation (Google Play Games Snapshots) can decorate
    /// the local store later without touching gameplay, with the local file as source of truth.
    /// </summary>
    public interface ISaveStore
    {
        /// <summary>Atomic read + .bak recovery + integrity verify + migration.</summary>
        SaveData Load();

        void Persist(SaveData data);
    }
}
