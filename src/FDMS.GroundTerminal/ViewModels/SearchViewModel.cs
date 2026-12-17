//
// FILE          : SearchViewModel.cs
// PROJECT       : SENG3020 - FDMS Term Project (Milestone 2)
// PROGRAMMER    : Juan Felipe Montero Cortes, Kevin Napoles Paneque, Halvin Silva Mayes
// FIRST VERSION : 2026-12-05
//

using System.IO;
using System.Collections.ObjectModel;
using System.Globalization;
using FDMS.GroundTerminal.Data;
using FDMS.GroundTerminal.Models;
using FDMS.GroundTerminal.Services;

namespace FDMS.GroundTerminal.ViewModels
{
    /*
     * NAME    : SearchViewModel
     * PURPOSE : Search interface (REQ-GUI-030, REQ-FN-050, GOL-FN-060). Inputs are tail
     *           number and date range with validation. There is a grid showing results, a
     *           result count and an export to ASCII file. The database is accessed only via
     *           ITelemetryRepository.
     */
    public sealed class SearchViewModel : ViewModelBase
    {
        public const string kDateTimeFormat = "yyyy-MM-dd HH:mm";

        private const string kExportSuffix = "_export.dat";
        private const string kResultsPrefix = "Results: ";
        private const int kLastMinuteOfDayHour = 23;
        private const int kLastMinuteOfDayMinute = 59;

        private readonly ITelemetryRepository repository;
        private readonly ITelemetryExporter exporter;
        private readonly IDialogService dialogs;
        private string tailNumber = string.Empty;
        private string fromText;
        private string toText;
        private string message = string.Empty;
        private string resultsText = kResultsPrefix + "0";
        private bool isSearching = false;

        public ObservableCollection<TelemetryRecord> Results { get; } = new ObservableCollection<TelemetryRecord>();

        public AsyncRelayCommand SearchCommand { get; }

        public RelayCommand ExportCommand { get; }

        public string TailNumber
        {
            get
            {
                return tailNumber;
            }
            set
            {
                SetProperty(ref tailNumber, value);
            }
        }

        public string FromText
        {
            get
            {
                return fromText;
            }
            set
            {
                SetProperty(ref fromText, value);
            }
        }

        public string ToText
        {
            get
            {
                return toText;
            }
            set
            {
                SetProperty(ref toText, value);
            }
        }

        public string Message
        {
            get
            {
                return message;
            }
            private set
            {
                SetProperty(ref message, value);
            }
        }

        public string ResultsText
        {
            get
            {
                return resultsText;
            }
            private set
            {
                SetProperty(ref resultsText, value);
            }
        }

        public bool IsSearching
        {
            get
            {
                return isSearching;
            }
            private set
            {
                SetProperty(ref isSearching, value);
            }
        }

        //
        // FUNCTION    : SearchViewModel
        // DESCRIPTION : Creates the ViewModel using today's date as the default date range.
        // PARAMETERS  : ITelemetryRepository repository : searches the database
        //               ITelemetryExporter exporter     : writes the export file
        //               IDialogService dialogs          : save dialog and error messages
        // RETURNS     : none
        //
        public SearchViewModel(ITelemetryRepository repository, ITelemetryExporter exporter, IDialogService dialogs)
        {
            if (repository == null)
            {
                throw new ArgumentNullException(nameof(repository));
            }

            this.repository = repository;
            if (exporter == null)
            {
                throw new ArgumentNullException(nameof(exporter));
            }

            this.exporter = exporter;
            if (dialogs == null)
            {
                throw new ArgumentNullException(nameof(dialogs));
            }

            this.dialogs = dialogs;

            DateTime today = DateTime.Today;
            fromText = today.ToString(kDateTimeFormat, CultureInfo.InvariantCulture);
            toText = today.AddHours(kLastMinuteOfDayHour).AddMinutes(kLastMinuteOfDayMinute)
                .ToString(kDateTimeFormat, CultureInfo.InvariantCulture);

            SearchCommand = new AsyncRelayCommand(SearchAsync);
            ExportCommand = new RelayCommand(Export, HasResults);
        }

        //
        // FUNCTION    : SearchAsync
        // DESCRIPTION : Validates the input and performs a search for valid input, then
        //               shows the results. No search is performed for invalid input.
        // PARAMETERS  : none
        // RETURNS     : Task : completes when the results are shown
        //
        public async Task SearchAsync()
        {
            string tail = TailNumber.Trim();

            if (tail.Length == 0)
            {
                Message = "Please enter a tail number.";
                return;
            }

            if (!TryParseDateTime(FromText, out DateTime from) || !TryParseDateTime(ToText, out DateTime to))
            {
                Message = $"Enter the dates as {kDateTimeFormat}, for example 2025-07-08 00:00.";
                return;
            }

            if (from > to)
            {
                Message = "The date range is invalid: From must be earlier than To.";
                return;
            }

            IsSearching = true;
            Message = "Searching...";

            try
            {
                IReadOnlyList<TelemetryRecord> found = await repository
                    .SearchAsync(tail, from, to, CancellationToken.None)
                    .ConfigureAwait(true);

                ShowResults(found);
                Message = string.Empty;
            }
            catch (Exception ex)
            {
                // a database problem is shown to the user; the terminal keeps running
                ShowResults(Array.Empty<TelemetryRecord>());
                Message = $"Search failed: {ex.Message}";
            }
            finally
            {
                IsSearching = false;
            }
        }

        //
        // FUNCTION    : Export
        // DESCRIPTION : Asks for a file name and writes the results in Appendix D format.
        //               Errors are shown but are not thrown.
        // PARAMETERS  : none
        // RETURNS     : none
        //
        public void Export()
        {
            if (Results.Count == 0)
            {
                return;
            }

            string suggestedName = Results[0].TailNumber + kExportSuffix;
            string? path = dialogs.AskSavePath(suggestedName);

            if (string.IsNullOrWhiteSpace(path))
            {
                return;
            }

            try
            {
                int lineCount = exporter.Export(path, Results);
                Message = $"Exported {lineCount} lines to {path}";
            }
            catch (Exception ex) when (ex is IOException
                || ex is UnauthorizedAccessException
                || ex is System.Security.SecurityException
                || ex is ArgumentException
                || ex is NotSupportedException)
            {
                Message = "Export failed.";
                dialogs.ShowError($"The file could not be saved to {path}.\n\n{ex.Message}");
            }
        }

        //
        // FUNCTION    : ShowResults
        // DESCRIPTION : Replaces the results grid and updates the result count.
        // PARAMETERS  : IReadOnlyList<TelemetryRecord> found : the search results
        // RETURNS     : none
        //
        private void ShowResults(IReadOnlyList<TelemetryRecord> found)
        {
            Results.Clear();

            foreach (TelemetryRecord record in found)
            {
                Results.Add(record);
            }

            ResultsText = kResultsPrefix + Results.Count.ToString(CultureInfo.InvariantCulture);
            ExportCommand.RaiseCanExecuteChanged();
        }

        //
        // FUNCTION    : TryParseDateTime
        // DESCRIPTION : Reads a date and time in the format yyyy-MM-dd HH:mm.
        // PARAMETERS  : string text        : the typed text
        //               out DateTime value : the parsed value
        // RETURNS     : bool : true if the text is valid
        //
        private static bool TryParseDateTime(string text, out DateTime value)
        {
            string cleanText = string.Empty;

            if (text != null)
            {
                cleanText = text.Trim();
            }

            bool isValid = DateTime.TryParseExact(
                cleanText,
                kDateTimeFormat,
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out value);
            return isValid;
        }

        //
        // FUNCTION    : HasResults
        // DESCRIPTION : Tells the Export button whether there is anything to export.
        // PARAMETERS  : none
        // RETURNS     : bool : true if the last search found at least one row
        //
        private bool HasResults()
        {
            bool hasResults = Results.Count > 0;
            return hasResults;
        }
    }
}
