using Nixirtrace.Models;

namespace Nixirtrace.Core
{
    public static class AppState
    {
        public static User? CurrentUser { get; set; }
        public static string CurrentMode { get; set; } = string.Empty;

        // Valid Modes
        public const string ModeIRPcba = "IR PCBA SUB ASSy";
        public const string ModeIRIndication = "IR INDICATION PCBA SUB ASSY";
        public const string ModeCameraSubAssy = "Camera sub assy";
        public const string ModeIRAndIndication = "IR & INDICATION PCBA SUB ASSY";
    }
}
