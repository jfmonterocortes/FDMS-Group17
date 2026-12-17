//
// FILE          : MainViewModel.cs
// PROJECT       : SENG3020 - FDMS Term Project (Milestone 2)
// PROGRAMMER    : Juan Felipe Montero Cortes, Kevin Napoles Paneque, Halvin Silva Mayes
// FIRST VERSION : 2026-12-05
//

using System.Collections.ObjectModel;
using System.Globalization;
using FDMS.GroundTerminal.Models;
using FDMS.GroundTerminal.Services;

namespace FDMS.GroundTerminal.ViewModels
{
    /*
     * NAME    : MainViewModel
     * PURPOSE : Main window functionality (REQ-GUI-001, REQ-GUI-010, REQ-GUI-020,
     *           REQ-FN-040). Provides two modes of operation:
     *           - Real-time: subscribed to the telemetry feed via Observer. Each valid
     *             packet results in a new row at the top of the real-time list.
     *           - Search: unsubscribed from the telemetry feed. The SearchViewModel shows
     *             results from the database. Packets are still stored.
     *           Also provides status bar counters for:
     *           - number of aircraft connected
     *           - number of packets stored
     *           - number of packets with bad checksum
     *           - state of the database.
     *           The Report methods are called from background threads by the packet
     *           receiver, packet processor and packet store queue. Each reports moves the
     *           update to the GUI thread.
     */
    public sealed class MainViewModel : ViewModelBase
    {
        public const string kRealTimeOnText = "REAL-TIME: ON";
        public const string kRealTimeOffText = "REAL-TIME: OFF – SEARCH RESULTS";
        public const string kSwitchToSearchText = "Switch to Search";
        public const string kBackToRealTimeText = "Back to Real-Time";
        public const string kRealTimeWindowTitle = "FDMS Ground Terminal – Real-time mode";
        public const string kSearchWindowTitle = "FDMS Ground Terminal – Search mode";

        private const string kDatabaseOkText = "Database: OK";
        private const string kDatabaseWaitingText = "Database: waiting for first packet";
        private const int kFirstRowIndex = 0;

        private readonly ITelemetryFeed feed;
        private readonly IUiDispatcher dispatcher;
        private readonly int maxLiveRows;
        private bool isRealTime = false;
        private int connectedAircraft = 0;
        private int packetsStored = 0;
        private int badPackets = 0;
        private string databaseStatus = kDatabaseWaitingText;
        private bool isDatabaseError = false;
        private int pendingConnectionCount = 0;
        private string pendingDatabaseError = string.Empty;

        public ObservableCollection<TelemetryRecord> LiveRows { get; } = new ObservableCollection<TelemetryRecord>();

        public SearchViewModel Search { get; }

        public RelayCommand ToggleModeCommand { get; }

        public string ListeningText { get; }

        public bool IsRealTime
        {
            get
            {
                return isRealTime;
            }
            private set
            {
                if (SetProperty(ref isRealTime, value))
                {
                    OnPropertyChanged(nameof(IsSearchMode));
                    OnPropertyChanged(nameof(ModeBannerText));
                    OnPropertyChanged(nameof(ToggleButtonText));
                    OnPropertyChanged(nameof(WindowTitle));
                }
            }
        }

        public bool IsSearchMode
        {
            get
            {
                bool isSearchMode = !IsRealTime;
                return isSearchMode;
            }
        }

        public string ModeBannerText
        {
            get
            {
                if (IsRealTime)
                {
                    return kRealTimeOnText;
                }
                else
                {
                    return kRealTimeOffText;
                }
            }
        }

        public string WindowTitle
        {
            get
            {
                if (IsRealTime)
                {
                    return kRealTimeWindowTitle;
                }
                else
                {
                    return kSearchWindowTitle;
                }
            }
        }

        public string ToggleButtonText
        {
            get
            {
                if (IsRealTime)
                {
                    return kSwitchToSearchText;
                }
                else
                {
                    return kBackToRealTimeText;
                }
            }
        }

        public string ConnectedText
        {
            get
            {
                string countText = connectedAircraft.ToString(CultureInfo.InvariantCulture);
                return "Aircraft connected: " + countText;
            }
        }

        public string StoredText
        {
            get
            {
                string countText = packetsStored.ToString(CultureInfo.InvariantCulture);
                return "Packets stored: " + countText;
            }
        }

        public string BadChecksumText
        {
            get
            {
                string countText = badPackets.ToString(CultureInfo.InvariantCulture);
                return "Bad checksum: " + countText;
            }
        }

        public string DatabaseStatus
        {
            get
            {
                return databaseStatus;
            }
            private set
            {
                SetProperty(ref databaseStatus, value);
            }
        }

        public bool IsDatabaseError
        {
            get
            {
                return isDatabaseError;
            }
            private set
            {
                SetProperty(ref isDatabaseError, value);
            }
        }

        //
        // FUNCTION    : MainViewModel
        // DESCRIPTION : Creates the ViewModel and sets to real-time mode.
        // PARAMETERS  : ITelemetryFeed feed          : the live telemetry feed
        //               SearchViewModel search       : the search interface
        //               IUiDispatcher dispatcher     : runs updates on the GUI thread
        //               int listenPort               : the telemetry port shown in the status bar
        //               int maxLiveRows              : rows kept in the live grid
        // RETURNS     : none
        //
        public MainViewModel(
            ITelemetryFeed feed,
            SearchViewModel search,
            IUiDispatcher dispatcher,
            int listenPort,
            int maxLiveRows)
        {
            if (feed == null)
            {
                throw new ArgumentNullException(nameof(feed));
            }

            this.feed = feed;
            if (dispatcher == null)
            {
                throw new ArgumentNullException(nameof(dispatcher));
            }

            this.dispatcher = dispatcher;
            if (search == null)
            {
                throw new ArgumentNullException(nameof(search));
            }

            Search = search;
            this.maxLiveRows = maxLiveRows;
            ListeningText = "Listening on port " + listenPort.ToString(CultureInfo.InvariantCulture);

            ToggleModeCommand = new RelayCommand(ToggleMode);
            SetRealTime(true);
        }

        //
        // FUNCTION    : ToggleMode
        // DESCRIPTION : Switches between real-time mode and search mode.
        // PARAMETERS  : none
        // RETURNS     : none
        //
        public void ToggleMode()
        {
            SetRealTime(!IsRealTime);
        }

        //
        // FUNCTION    : SetRealTime
        // DESCRIPTION : Turns real-time mode on or off by subscribing to or unsubscribing
        //               from the telemetry feed.
        // PARAMETERS  : bool enabled : true for real-time mode
        // RETURNS     : none
        //
        private void SetRealTime(bool enabled)
        {
            if (enabled)
            {
                feed.Subscribe(OnRecordReceived);
            }
            else
            {
                feed.Unsubscribe(OnRecordReceived);
            }

            IsRealTime = enabled;
        }

        //
        // FUNCTION    : OnRecordReceived
        // DESCRIPTION : Observer callback for valid packets. Called on a socket thread for
        //               each valid packet. The row is added on the GUI thread.
        // PARAMETERS  : TelemetryRecord record : the new telemetry
        // RETURNS     : none
        //
        private void OnRecordReceived(TelemetryRecord record)
        {
            // the grid can only be changed on the GUI thread, so the work is
            // handed to the dispatcher; the lambda remembers which record to add
            dispatcher.Post(() =>
            {
                AddLiveRow(record);
            });
        }

        //
        // FUNCTION    : AddLiveRow
        // DESCRIPTION : Adds a new row to the top of the list and removes old rows over the
        //               limit. Ignored if real-time mode was switched off while a row was
        //               waiting to be processed on the GUI thread.
        // PARAMETERS  : TelemetryRecord record : the new telemetry
        // RETURNS     : none
        //
        private void AddLiveRow(TelemetryRecord record)
        {
            if (!IsRealTime)
            {
                return;
            }

            LiveRows.Insert(kFirstRowIndex, record);

            while (LiveRows.Count > maxLiveRows)
            {
                LiveRows.RemoveAt(LiveRows.Count - 1);
            }
        }

        //
        // FUNCTION    : ReportConnectionCount
        // DESCRIPTION : Updates the connected aircraft counter.
        // PARAMETERS  : int count : the number of open aircraft connections
        // RETURNS     : none
        //
        public void ReportConnectionCount(int count)
        {
            // the count is kept in a field and shown on the GUI thread
            pendingConnectionCount = count;
            dispatcher.Post(ShowConnectionCount);
        }

        //
        // FUNCTION    : ReportPacketStored
        // DESCRIPTION : Increments the number of stored packets in the database.
        // PARAMETERS  : none
        // RETURNS     : none
        //
        public void ReportPacketStored()
        {
            dispatcher.Post(CountPacketStored);
        }

        //
        // FUNCTION    : ReportPacketRejected
        // DESCRIPTION : Counts one more rejected packet.
        // PARAMETERS  : none
        // RETURNS     : none
        //
        public void ReportPacketRejected()
        {
            dispatcher.Post(CountPacketRejected);
        }

        //
        // FUNCTION    : ReportDatabaseError
        // DESCRIPTION : Shows that the database cannot be reached.
        // PARAMETERS  : string errorText : the database error message
        // RETURNS     : none
        //
        public void ReportDatabaseError(string errorText)
        {
            // the message is kept in a field and shown on the GUI thread
            pendingDatabaseError = errorText;
            dispatcher.Post(ShowDatabaseError);
        }

        //
        // FUNCTION    : ReportDatabaseRecovered
        // DESCRIPTION : Shows that the database is working again.
        // PARAMETERS  : none
        // RETURNS     : none
        //
        public void ReportDatabaseRecovered()
        {
            dispatcher.Post(ShowDatabaseOk);
        }

        //
        // FUNCTION    : ShowConnectionCount
        // DESCRIPTION : Runs on the GUI thread and shows the latest aircraft connection
        //               count.
        // PARAMETERS  : none
        // RETURNS     : none
        //
        private void ShowConnectionCount()
        {
            connectedAircraft = pendingConnectionCount;
            OnPropertyChanged(nameof(ConnectedText));
        }

        //
        // FUNCTION    : CountPacketStored
        // DESCRIPTION : Runs on the GUI thread and increments the packet stored count and
        //               sets the database state to OK if waiting or failing.
        // PARAMETERS  : none
        // RETURNS     : none
        //
        private void CountPacketStored()
        {
            packetsStored = packetsStored + 1;
            OnPropertyChanged(nameof(StoredText));

            if (IsDatabaseError || DatabaseStatus == kDatabaseWaitingText)
            {
                ShowDatabaseOk();
            }
        }

        //
        // FUNCTION    : CountPacketRejected
        // DESCRIPTION : Runs on the GUI thread and increments the number of packets with
        //               bad checksum.
        // PARAMETERS  : none
        // RETURNS     : none
        //
        private void CountPacketRejected()
        {
            badPackets = badPackets + 1;
            OnPropertyChanged(nameof(BadChecksumText));
        }

        //
        // FUNCTION    : ShowDatabaseError
        // DESCRIPTION : Runs on the GUI thread and shows the latest database error state.
        // PARAMETERS  : none
        // RETURNS     : none
        //
        private void ShowDatabaseError()
        {
            IsDatabaseError = true;
            DatabaseStatus = "Database error: " + pendingDatabaseError;
        }

        //
        // FUNCTION    : ShowDatabaseOk
        // DESCRIPTION : Shows that the database is working.
        // PARAMETERS  : none
        // RETURNS     : none
        //
        private void ShowDatabaseOk()
        {
            IsDatabaseError = false;
            DatabaseStatus = kDatabaseOkText;
        }
    }
}
