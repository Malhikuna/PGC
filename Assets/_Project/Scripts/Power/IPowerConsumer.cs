using SpaceDorr.Building;

namespace SpaceDorr.Power
{
    /// <summary>
    /// Kontrak untuk setiap fasilitas atau mesin yang mengonsumsi daya listrik dari PowerGridManager.
    /// </summary>
    public interface IPowerConsumer
    {
        string ConsumerId { get; }
        int PowerDraw { get; }
        PowerPriority Priority { get; }
        int RegistrationOrder { get; }
        bool RequiresPower { get; }
        bool IsPowered { get; }

        /// <summary>Mengatur status pasokan daya (false memicu Immediate Shutdown sesuai GDD v6.2).</summary>
        void SetPowered(bool powered);
    }
}
