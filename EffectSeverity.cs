namespace EFTEffectManager
{
    /// <summary>
    /// How the in-raid HUD announces a custom effect when its icon appears.
    /// </summary>
    public enum EffectSeverity
    {
        /// <summary>No announcement</summary>
        None = 0,

        /// <summary>
        /// A yellow beam fades out to the right of the HUD icon. The icon itself is left alone
        /// </summary>
        Mild = 1,

        /// <summary>
        /// A red beam fades out to the right of the HUD icon
        /// </summary>
        Critical = 2
    }
}
