//
// FILE          : ViewModelTests.cs
// PROJECT       : SENG3020 - FDMS Term Project (Milestone 2)
// PROGRAMMER    : Juan Felipe Montero Cortes, Kevin Napoles Paneque, Halvin Silva Mayes
// FIRST VERSION : 2026-12-05
//

using System.IO;
using FDMS.GroundTerminal.Models;
using FDMS.GroundTerminal.Services;
using FDMS.GroundTerminal.ViewModels;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FDMS.Tests
{
    /*
     * NAME    : MainViewModelTests
     * PURPOSE : GUI-01 and GUI-02: live rows, mode switch, mode banner and status bar
     *           counters.
     */
    [TestClass]
    public sealed class MainViewModelTests
    {
        private const int kMaxRows = 50;

        private TelemetryFeed feed = new TelemetryFeed();
        private MainViewModel viewModel;

        //
        // FUNCTION    : MainViewModelTests
        // DESCRIPTION : Creates the ViewModel with fakes and a dispatcher that runs actions
        //               immediately.
        // PARAMETERS  : none
        // RETURNS     : none
        //
        public MainViewModelTests()
        {
            feed = new TelemetryFeed();
            SearchViewModel search = new SearchViewModel(
                new FakeTelemetryRepository(),
                new TelemetryFileExporter(),
                new FakeDialogService());
            viewModel = new MainViewModel(feed, search, new ImmediateDispatcher(), 5000, kMaxRows);
        }

        //
        // FUNCTION    : NewViewModel_StartsInRealTimeMode
        // DESCRIPTION : The window opens in real-time mode with the green mode banner text.
        // PARAMETERS  : none
        // RETURNS     : none
        //
        [TestMethod]
        public void NewViewModel_StartsInRealTimeMode()
        {
            Assert.IsTrue(viewModel.IsRealTime);
            Assert.AreEqual("REAL-TIME: ON", viewModel.ModeBannerText);
            Assert.AreEqual("Switch to Search", viewModel.ToggleButtonText);
            Assert.AreEqual("FDMS Ground Terminal – Real-time mode", viewModel.WindowTitle);
            Assert.AreEqual("Listening on port 5000", viewModel.ListeningText);
        }

        //
        // FUNCTION    : RealTime_NewRecord_IsAddedOnTop
        // DESCRIPTION : Each published record becomes the first row.
        // PARAMETERS  : none
        // RETURNS     : none
        //
        [TestMethod]
        public void RealTime_NewRecord_IsAddedOnTop()
        {
            feed.Publish(TestRecords.Create("C-FGAX", 1));
            feed.Publish(TestRecords.Create("C-FGAX", 2));

            Assert.AreEqual(2, viewModel.LiveRows.Count);
            Assert.AreEqual(2L, viewModel.LiveRows[0].Sequence);
        }

        //
        // FUNCTION    : ToggleMode_SearchMode_StopsLiveRows
        // DESCRIPTION : In search mode the mode banner switches and no rows are added.
        //               Switching back to real-time mode adds the live rows.
        // PARAMETERS  : none
        // RETURNS     : none
        //
        [TestMethod]
        public void ToggleMode_SearchMode_StopsLiveRows()
        {
            viewModel.ToggleModeCommand.Execute(null);

            Assert.IsFalse(viewModel.IsRealTime);
            Assert.IsTrue(viewModel.IsSearchMode);
            Assert.AreEqual("REAL-TIME: OFF – SEARCH RESULTS", viewModel.ModeBannerText);
            Assert.AreEqual("Back to Real-Time", viewModel.ToggleButtonText);
            Assert.AreEqual("FDMS Ground Terminal – Search mode", viewModel.WindowTitle);

            feed.Publish(TestRecords.Create("C-FGAX", 1));
            Assert.AreEqual(0, viewModel.LiveRows.Count);

            viewModel.ToggleModeCommand.Execute(null);
            feed.Publish(TestRecords.Create("C-FGAX", 2));

            Assert.IsTrue(viewModel.IsRealTime);
            Assert.AreEqual(1, viewModel.LiveRows.Count);
        }

        //
        // FUNCTION    : StatusCounters_FollowEvents
        // DESCRIPTION : The text in the status bar follows the events that are reported.
        // PARAMETERS  : none
        // RETURNS     : none
        //
        [TestMethod]
        public void StatusCounters_FollowEvents()
        {
            viewModel.ReportConnectionCount(3);
            viewModel.ReportPacketStored();
            viewModel.ReportPacketRejected();
            viewModel.ReportPacketRejected();

            Assert.AreEqual("Aircraft connected: 3", viewModel.ConnectedText);
            Assert.AreEqual("Packets stored: 1", viewModel.StoredText);
            Assert.AreEqual("Bad checksum: 2", viewModel.BadChecksumText);

            viewModel.ReportDatabaseError("network down");
            Assert.IsTrue(viewModel.IsDatabaseError);
            StringAssert.Contains(viewModel.DatabaseStatus, "network down");

            viewModel.ReportDatabaseRecovered();
            Assert.IsFalse(viewModel.IsDatabaseError);
            Assert.AreEqual("Database: OK", viewModel.DatabaseStatus);
        }
    }

    /*
     * NAME    : SearchViewModelTests
     * PURPOSE : GUI-03 and GUI-04: input validation for search, result count and export
     *           behaviour.
     */
    [TestClass]
    public sealed class SearchViewModelTests
    {
        private FakeTelemetryRepository repository = new FakeTelemetryRepository();
        private FakeDialogService dialogs = new FakeDialogService();
        private SearchViewModel viewModel;

        //
        // FUNCTION    : SearchViewModelTests
        // DESCRIPTION : Creates the ViewModel using a fake repository and dialogs. The
        //               search is performed for the days of the test flights.
        // PARAMETERS  : none
        // RETURNS     : none
        //
        public SearchViewModelTests()
        {
            repository = new FakeTelemetryRepository();
            dialogs = new FakeDialogService();
            viewModel = new SearchViewModel(repository, new TelemetryFileExporter(), dialogs);
            viewModel.FromText = "2025-07-08 00:00";
            viewModel.ToText = "2025-07-08 23:59";
        }

        //
        // FUNCTION    : Search_EmptyTail_AsksForTailAndDoesNotSearch
        // DESCRIPTION : An empty tail number causes a message to be shown and no search is
        //               performed.
        // PARAMETERS  : none
        // RETURNS     : Task : the asynchronous test
        //
        [TestMethod]
        public async Task Search_EmptyTail_AsksForTailAndDoesNotSearch()
        {
            viewModel.TailNumber = "  ";

            await viewModel.SearchAsync();

            StringAssert.Contains(viewModel.Message, "tail number");
            Assert.AreEqual(0, repository.SearchCallCount);
        }

        //
        // FUNCTION    : Search_FromAfterTo_ShowsInvalidRange
        // DESCRIPTION : From later than To causes an error for an invalid date range.
        // PARAMETERS  : none
        // RETURNS     : Task : the asynchronous test
        //
        [TestMethod]
        public async Task Search_FromAfterTo_ShowsInvalidRange()
        {
            viewModel.TailNumber = "C-SHORT";
            viewModel.FromText = "2025-07-09 00:00";

            await viewModel.SearchAsync();

            StringAssert.Contains(viewModel.Message, "date range is invalid");
            Assert.AreEqual(0, repository.SearchCallCount);
        }

        //
        // FUNCTION    : Search_ValidInput_ShowsResultsAndCount
        // DESCRIPTION : Ten results found causes "Results: 10" to be shown and Export to be
        //               enabled.
        // PARAMETERS  : none
        // RETURNS     : Task : the asynchronous test
        //
        [TestMethod]
        public async Task Search_ValidInput_ShowsResultsAndCount()
        {
            for (int i = 1; i <= 10; i++)
            {
                repository.SearchResults.Add(TestRecords.Create("C-SHORT", i));
            }

            viewModel.TailNumber = " C-SHORT ";
            await viewModel.SearchAsync();

            Assert.AreEqual("C-SHORT", repository.LastSearchedTail);
            Assert.AreEqual(10, viewModel.Results.Count);
            Assert.AreEqual("Results: 10", viewModel.ResultsText);
            Assert.IsTrue(viewModel.ExportCommand.CanExecute(null));
        }

        //
        // FUNCTION    : Search_NoRows_ShowsZeroAndDisablesExport
        // DESCRIPTION : C-XXXX causes "Results: 0" to be shown with no error and Export to
        //               be disabled.
        // PARAMETERS  : none
        // RETURNS     : Task : the asynchronous test
        //
        [TestMethod]
        public async Task Search_NoRows_ShowsZeroAndDisablesExport()
        {
            viewModel.TailNumber = "C-XXXX";

            await viewModel.SearchAsync();

            Assert.AreEqual("Results: 0", viewModel.ResultsText);
            Assert.AreEqual(string.Empty, viewModel.Message);
            Assert.IsFalse(viewModel.ExportCommand.CanExecute(null));
        }

        //
        // FUNCTION    : Export_NoWritePermission_ShowsError
        // DESCRIPTION : An attempt to export to a folder that cannot be written causes an
        //               error to be shown.
        // PARAMETERS  : none
        // RETURNS     : Task : the asynchronous test
        //
        [TestMethod]
        public async Task Export_NoWritePermission_ShowsError()
        {
            repository.SearchResults.Add(TestRecords.Create("C-SHORT", 1));
            viewModel.TailNumber = "C-SHORT";
            await viewModel.SearchAsync();
            dialogs.SavePath = Path.Combine(Path.GetTempPath(), "no_such_folder_" + Guid.NewGuid().ToString("N"), "out.dat");

            viewModel.Export();

            Assert.AreEqual(1, dialogs.Errors.Count);
            Assert.AreEqual("Export failed.", viewModel.Message);
        }
    }
}
