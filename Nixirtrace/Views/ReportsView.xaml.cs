using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using Nixirtrace.Core;
using Nixirtrace.Models;

namespace Nixirtrace.Views
{
    public partial class ReportsView : UserControl
    {
        private List<ScanRecord> _allRecords = new();

        private static readonly string[] AllNodes =
        {
            AppState.ModeIRPcba,
            AppState.ModeIRIndication,
            AppState.ModeCameraSubAssy
        };

        public ReportsView()
        {
            InitializeComponent();
            Loaded += async (s, e) => await LoadAllRecordsAsync();
        }

        // ── Load ─────────────────────────────────────────────────────────────
        private async Task LoadAllRecordsAsync()
        {
            SetStatus("Loading records from Firebase...");
            DataGridReports.ItemsSource = null;
            _allRecords.Clear();

            var tasks = AllNodes.Select(node => FirebaseHelper.GetAllRecordsAsync(node));
            var results = await Task.WhenAll(tasks);

            foreach (var list in results)
                _allRecords.AddRange(list);

            ApplyFilter();
            SetStatus($"Loaded {_allRecords.Count} total records from all nodes.");
        }

        // ── Filter ────────────────────────────────────────────────────────────
        private void ApplyFilter()
        {
            var filtered = _allRecords.AsEnumerable();

            // Date From
            if (DpFrom.SelectedDate.HasValue)
                filtered = filtered.Where(r => ParseDate(r.ScannedAt) >= DpFrom.SelectedDate.Value.Date);

            // Date To
            if (DpTo.SelectedDate.HasValue)
                filtered = filtered.Where(r => ParseDate(r.ScannedAt) <= DpTo.SelectedDate.Value.Date.AddDays(1).AddSeconds(-1));

            // Node filter
            string selectedNode = (CmbNode.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "All Nodes";
            if (selectedNode != "All Nodes")
                filtered = filtered.Where(r => r.NodeName.Equals(selectedNode, StringComparison.OrdinalIgnoreCase));

            // Default sort: newest first
            var result = filtered.OrderByDescending(r => r.ScannedAt).ToList();

            DataGridReports.ItemsSource = result;
            TxtCount.Text = $"{result.Count} record(s) shown";
        }

        private static DateTime ParseDate(string raw)
        {
            return DateTime.TryParseExact(raw, "yyyy-MM-dd HH:mm:ss",
                System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None, out var dt)
                ? dt : DateTime.MinValue;
        }

        // ── Button Handlers ───────────────────────────────────────────────────
        private void BtnBack_Click(object sender, RoutedEventArgs e)
        {
            if (Window.GetWindow(this) is MainWindow mw)
                mw.NavigateTo(new DashboardView());
        }

        private async void BtnRefresh_Click(object sender, RoutedEventArgs e)
            => await LoadAllRecordsAsync();

        private void BtnFilter_Click(object sender, RoutedEventArgs e)
        {
            ApplyFilter();
            SetStatus("Filter applied.");
        }

        private void BtnClearFilter_Click(object sender, RoutedEventArgs e)
        {
            DpFrom.SelectedDate = null;
            DpTo.SelectedDate = null;
            CmbNode.SelectedIndex = 0;
            ApplyFilter();
            SetStatus("Filter cleared.");
        }

        // ── CSV Export ────────────────────────────────────────────────────────
        private void BtnExportCsv_Click(object sender, RoutedEventArgs e)
        {
            var records = DataGridReports.ItemsSource as IEnumerable<ScanRecord>;
            if (records == null || !records.Any())
            {
                SetStatus("No records to export.");
                return;
            }

            var dlg = new SaveFileDialog
            {
                Title = "Export Reports to CSV",
                Filter = "CSV Files (*.csv)|*.csv",
                FileName = $"NixirtraceReport_{DateTime.Now:yyyyMMdd_HHmmss}.csv",
                InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)
            };

            if (dlg.ShowDialog() != true) return;

            try
            {
                using var writer = new StreamWriter(dlg.FileName, false, System.Text.Encoding.UTF8);
                writer.WriteLine("PCBA QR Code,Node / Module,Scanned By,Date & Time");

                foreach (var r in records)
                    writer.WriteLine($"\"{r.PcbaQR}\",\"{r.NodeName}\",\"{r.ScannedBy}\",\"{r.ScannedAt}\"");

                SetStatus($"✔ Exported {records.Count()} records to: {Path.GetFileName(dlg.FileName)}");
            }
            catch (Exception ex)
            {
                SetStatus($"Export failed: {ex.Message}");
            }
        }

        private void SetStatus(string msg) => TxtStatus.Text = msg;
    }
}
