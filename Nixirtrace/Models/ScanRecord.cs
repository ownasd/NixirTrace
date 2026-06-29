using Newtonsoft.Json;

namespace Nixirtrace.Models
{
    public class ScanRecord
    {
        public string PcbaQR { get; set; } = string.Empty;
        public string ScannedBy { get; set; } = string.Empty;
        public string ScannedAt { get; set; } = string.Empty;

        /// <summary>Local-only flag — not pushed to Firebase.</summary>
        [JsonIgnore]
        public bool IsSynced { get; set; } = false;

        /// <summary>Local-only — tracks which Firebase node this record belongs to.</summary>
        [JsonIgnore]
        public string NodeName { get; set; } = string.Empty;

        [JsonIgnore]
        public string SyncStatus => IsSynced ? "✔" : "✖";

        [JsonIgnore]
        public string SyncColor => IsSynced ? "LightGreen" : "OrangeRed";
    }
}
