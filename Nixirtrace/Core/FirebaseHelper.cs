using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Firebase.Database;
using Firebase.Database.Query;
using Nixirtrace.Models;

namespace Nixirtrace.Core
{
    public static class FirebaseHelper
    {
        // Note: We no longer use SanitizeKey for QR because we are using PostAsync (List approach)
        // to allow dots (.) and other characters in the data fields.

        private static readonly HttpClient _http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };

        public static async Task<bool> PushScanRecordAsync(ScanRecord record, string nodeName)
        {
            try
            {
                var firebase = new FirebaseClient(SettingsManager.Current.FirebaseUrl);
                // Using PostAsync instead of PutAsync to avoid key character restrictions.
                // This creates a unique ID, and the data inside (PcbaQR) preserves the dot.
                await firebase.Child(nodeName).PostAsync(record);

                // Increment daily metric in Firebase Metrics node
                string metricType = nodeName switch
                {
                    string s when s.Contains("IR INDICATION", StringComparison.OrdinalIgnoreCase) ||
                                  s.Contains("IR_INDICATION",  StringComparison.OrdinalIgnoreCase) => "IrIndScanned",
                    string s when s.Contains("Camera",         StringComparison.OrdinalIgnoreCase) => "CamScanned",
                    _ => "IrScanned"  // default = IR PCBA
                };
                _ = IncrementDailyMetricAsync(metricType);

                return true;
            }
            catch { return false; }
        }

        /// <summary>Increments a Firebase Metrics counter: AllTime, Month, and Day buckets.</summary>
        public static async Task IncrementDailyMetricAsync(string metricType)
        {
            try
            {
                string baseUrl = SettingsManager.Current.FirebaseUrl?.TrimEnd('/');
                if (string.IsNullOrEmpty(baseUrl)) return;
                baseUrl += "/";

                string monthStr = DateTime.Now.ToString("yyyy-MM");
                string dayStr   = DateTime.Now.ToString("yyyy-MM-dd");

                await IncrementSingleAsync($"{baseUrl}Metrics/AllTime/Total{metricType}.json");
                await IncrementSingleAsync($"{baseUrl}Metrics/{monthStr}/Month{metricType}.json");
                await IncrementSingleAsync($"{baseUrl}Metrics/{dayStr}/Today{metricType}.json");
            }
            catch { }
        }

        private static async Task IncrementSingleAsync(string url)
        {
            try
            {
                int currentVal = 0;
                var getRes = await _http.GetAsync(url);
                if (getRes.IsSuccessStatusCode)
                {
                    string content = await getRes.Content.ReadAsStringAsync();
                    if (!string.IsNullOrWhiteSpace(content) && content != "null")
                        int.TryParse(content, out currentVal);
                }
                currentVal++;
                var putContent = new StringContent(currentVal.ToString(), Encoding.UTF8, "application/json");
                await _http.PutAsync(url, putContent);
            }
            catch { }
        }

        /// <summary>Checks if QR exists by querying the PcbaQR field in the node list.</summary>
        public static async Task<bool> CheckExistsAsync(string qr, string nodeName)
        {
            try
            {
                var firebase = new FirebaseClient(SettingsManager.Current.FirebaseUrl);
                var result = await firebase
                    .Child(nodeName)
                    .OrderBy("PcbaQR")
                    .EqualTo(qr)
                    .OnceAsync<ScanRecord>();
                
                return result != null && result.Count > 0;
            }
            catch { return false; }
        }

        /// <summary>Fetches all records from one Firebase node.</summary>
        public static async Task<List<ScanRecord>> GetAllRecordsAsync(string nodeName)
        {
            var list = new List<ScanRecord>();
            try
            {
                var firebase = new FirebaseClient(SettingsManager.Current.FirebaseUrl);
                var items = await firebase.Child(nodeName).OnceAsync<ScanRecord>();
                foreach (var item in items)
                {
                    if (item.Object != null)
                    {
                        item.Object.NodeName = nodeName;
                        list.Add(item.Object);
                    }
                }
            }
            catch { }
            return list;
        }

        /// <summary>
        /// Moves records from old format (Key = Sanitized QR) to new format (Key = Random ID).
        /// This fixes the underscore issue in keys for older records.
        /// </summary>
        public static async Task<(int Migrated, int Failed)> MigrateNodeDataAsync(string nodeName)
        {
            int migrated = 0;
            int failed = 0;
            try
            {
                var firebase = new FirebaseClient(SettingsManager.Current.FirebaseUrl);
                var items = await firebase.Child(nodeName).OnceAsync<ScanRecord>();

                foreach (var item in items)
                {
                    // If the key starts with '-' it's likely already in the new PushID format.
                    // Old format keys were usually the QR code (often starting with letters).
                    if (item.Key.StartsWith("-")) continue;

                    try
                    {
                        // 1. Re-push using PostAsync (New Format)
                        await firebase.Child(nodeName).PostAsync(item.Object);
                        
                        // 2. Delete the old node (Old Format)
                        await firebase.Child(nodeName).Child(item.Key).DeleteAsync();
                        
                        migrated++;
                    }
                    catch { failed++; }
                }
            }
            catch { }
            return (migrated, failed);
        }
    }
}
