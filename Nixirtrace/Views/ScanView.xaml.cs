using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Nixirtrace.Core;
using Nixirtrace.Models;

namespace Nixirtrace.Views
{
    public partial class ScanView : UserControl
    {
        public ObservableCollection<ScanRecord> SessionScans { get; set; } = new();

        public ScanView()
        {
            InitializeComponent();
            TxtTitle.Text = $"MODULE: {AppState.CurrentMode}";
            DataGridScans.ItemsSource = SessionScans;
            Loaded += (s, e) => TxtScanInput.Focus();
        }

        private void BtnBack_Click(object sender, RoutedEventArgs e)
        {
            if (Window.GetWindow(this) is MainWindow mw)
                mw.NavigateTo(new DashboardView());
        }

        private async void TxtScanInput_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Enter) return;

            string qr = TxtScanInput.Text.Trim();
            TxtScanInput.Clear();
            if (string.IsNullOrEmpty(qr)) return;

            // ── 1. Length Validation ──────────────────────────────────────────
            int minLen = SettingsManager.Current.MinQrLength;
            int maxLen = SettingsManager.Current.MaxQrLength;

            if (qr.Length < minLen)
            {
                SetStatus($"⚠ Too short! Min {minLen} chars required.", Brushes.OrangeRed);
                TxtScanInput.Focus(); return;
            }
            if (qr.Length > maxLen)
            {
                SetStatus($"⚠ Too long! Max {maxLen} chars allowed.", Brushes.OrangeRed);
                TxtScanInput.Focus(); return;
            }

            // ── 2. Determine Target Node ──────────────────────────────────────
            string nodeName = AppState.CurrentMode;
            string irCode  = SettingsManager.Current.IrValidationCode;
            string indCode = SettingsManager.Current.IndicationValidationCode;
            string camCode = SettingsManager.Current.CameraValidationCode;

            if (AppState.CurrentMode == AppState.ModeIRAndIndication)
            {
                if (!string.IsNullOrEmpty(irCode) && qr.Contains(irCode, StringComparison.OrdinalIgnoreCase))
                    nodeName = AppState.ModeIRPcba;
                else if (!string.IsNullOrEmpty(indCode) && qr.Contains(indCode, StringComparison.OrdinalIgnoreCase))
                    nodeName = AppState.ModeIRIndication;
                else
                {
                    SetStatus("Unknown QR Format (Not IR or IND)", Brushes.Red);
                    TxtScanInput.Focus(); return;
                }
            }
            else if (AppState.CurrentMode == AppState.ModeCameraSubAssy)
            {
                if (!string.IsNullOrEmpty(camCode) && !qr.Contains(camCode, StringComparison.OrdinalIgnoreCase))
                {
                    SetStatus("Invalid Camera QR format!", Brushes.Red);
                    TxtScanInput.Focus(); return;
                }
            }

            // ── 3. Local Session Duplicate Check ──────────────────────────────
            if (SessionScans.Any(s => s.PcbaQR.Equals(qr, StringComparison.OrdinalIgnoreCase)))
            {
                SetStatus($"⚠ Already scanned this session!", Brushes.Orange);
                TxtScanInput.Focus(); return;
            }

            // ── 4. Firebase Duplicate Check ───────────────────────────────────
            SetStatus("Checking Firebase...", Brushes.Yellow);
            bool exists = await FirebaseHelper.CheckExistsAsync(qr, nodeName);
            if (exists)
            {
                SetStatus("⚠ Duplicate! Already exists in Firebase.", Brushes.Orange);
                TxtScanInput.Focus(); return;
            }

            // ── 5. Push to Firebase ───────────────────────────────────────────
            SetStatus("Saving...", Brushes.Yellow);
            var record = new ScanRecord
            {
                PcbaQR    = qr,
                ScannedBy = AppState.CurrentUser?.Username ?? "Unknown",
                ScannedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                NodeName  = nodeName,
                IsSynced  = false
            };

            bool success = await FirebaseHelper.PushScanRecordAsync(record, nodeName);
            record.IsSynced = success;

            SessionScans.Insert(0, record);
            UpdatePendingCount();

            SetStatus(success ? "✔ Synced Successfully" : "✖ Save Failed (Pending)", 
                      success ? Brushes.LightGreen : Brushes.OrangeRed);

            TxtScanInput.Focus();
        }

        // ── Force Sync ────────────────────────────────────────────────────────
        private async void BtnForceSync_Click(object sender, RoutedEventArgs e)
        {
            var pending = SessionScans.Where(s => !s.IsSynced).ToList();
            if (!pending.Any())
            {
                SetStatus("✔ All records already synced!", Brushes.LightGreen); return;
            }

            BtnForceSync.IsEnabled = false;
            SetStatus($"Syncing {pending.Count} pending record(s)...", Brushes.Yellow);

            int synced = 0;
            foreach (var rec in pending)
            {
                bool ok = await FirebaseHelper.PushScanRecordAsync(rec, rec.NodeName);
                if (ok) { rec.IsSynced = true; synced++; }
            }

            // Refresh grid to update Sync column
            DataGridScans.Items.Refresh();
            UpdatePendingCount();
            BtnForceSync.IsEnabled = true;

            SetStatus($"Force Sync: {synced}/{pending.Count} records synced.",
                      synced == pending.Count ? Brushes.LightGreen : Brushes.Orange);
        }

        // ── Helpers ───────────────────────────────────────────────────────────
        private void SetStatus(string text, Brush color)
        {
            TxtStatus.Text = text;
            TxtStatus.Foreground = color;
        }

        private void UpdatePendingCount()
        {
            int count = SessionScans.Count(s => !s.IsSynced);
            if (count > 0)
            {
                TxtPendingCount.Text = $"⏳ {count} pending";
                TxtPendingCount.Visibility = Visibility.Visible;
            }
            else
            {
                TxtPendingCount.Visibility = Visibility.Collapsed;
            }
        }
    }
}
