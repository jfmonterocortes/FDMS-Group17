//
// FILE          : App.xaml.cs
// PROJECT       : SENG3020 - FDMS Term Project (Milestone 2)
// PROGRAMMER    : Juan Felipe Montero Cortes, Kevin Napoles Paneque, Halvin Silva Mayes
// FIRST VERSION : 2026-12-05
//

using System.IO;
using System.Net.Sockets;
using System.Windows;
using FDMS.Common;
using FDMS.GroundTerminal.Configuration;
using FDMS.GroundTerminal.Data;
using FDMS.GroundTerminal.Services;
using FDMS.GroundTerminal.ViewModels;
using FDMS.GroundTerminal.Views;

namespace FDMS.GroundTerminal
{
    /*
     * NAME    : App
     * PURPOSE : The composition root of the Ground Terminal. On startup it will read
     *           appsettings.json, create all objects once (data, services, ViewModels and
     *           windows) and then connect these objects through their interfaces. The
     *           telemetry socket will then be started. At exit the telemetry socket will be
     *           closed and the storage queue will allow for any remaining writes to be
     *           completed.
     */
    public partial class App : Application
    {
        private const string kFailureLogFileName = "failed_inserts.log";

        private ITelemetryReceiver? receiver;
        private StorageQueue? storageQueue;
        private PacketProcessor? processor;
        private MainViewModel? mainViewModel;

        //
        // FUNCTION    : OnStartup
        // DESCRIPTION : Creates the object graph, displays the window and then starts the
        //               telemetry socket.
        // PARAMETERS  : StartupEventArgs e : the start-up arguments
        // RETURNS     : none
        //
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            GroundTerminalSettings settings = GroundTerminalSettings.Load(AppContext.BaseDirectory);

            // data layer: SQL repositories behind the background storage queue
            SqlConnectionFactory connectionFactory = new SqlConnectionFactory(settings.ConnectionString);
            TelemetryRepository sqlTelemetry = new TelemetryRepository(connectionFactory);
            storageQueue = new StorageQueue(Path.Combine(AppContext.BaseDirectory, kFailureLogFileName));
            QueuedTelemetryRepository telemetryRepository = new QueuedTelemetryRepository(sqlTelemetry, storageQueue);
            QueuedErrorPacketRepository errorRepository = new QueuedErrorPacketRepository(
                new ErrorPacketRepository(connectionFactory),
                storageQueue);

            // service layer: validate, parse, publish and store each packet
            ChecksumCalculator checksumCalculator = new ChecksumCalculator();
            TelemetryFeed feed = new TelemetryFeed();
            processor = new PacketProcessor(
                new ChecksumValidator(checksumCalculator),
                new TelemetryParser(),
                feed,
                telemetryRepository,
                errorRepository);

            receiver = new TelemetryListener(settings.ListenPort);
            receiver.PacketReceived += OnPacketReceived;

            // view layer
            WpfDialogService dialogs = new WpfDialogService();
            SearchViewModel searchViewModel = new SearchViewModel(
                telemetryRepository,
                new TelemetryFileExporter(),
                dialogs);
            mainViewModel = new MainViewModel(
                feed,
                searchViewModel,
                new WpfUiDispatcher(Dispatcher),
                settings.ListenPort,
                settings.MaxLiveRows);

            // status bar: background events are reported to the ViewModel
            receiver.ConnectionCountChanged += mainViewModel.ReportConnectionCount;
            processor.PacketRejected += OnPacketRejected;
            storageQueue.StorageFailed += mainViewModel.ReportDatabaseError;
            storageQueue.StorageRestored += mainViewModel.ReportDatabaseRecovered;
            storageQueue.Stored += OnStored;

            MainWindow window = new MainWindow { DataContext = mainViewModel };
            MainWindow = window;
            window.Show();

            try
            {
                receiver.Start();
            }
            catch (SocketException ex)
            {
                dialogs.ShowError(
                    $"Cannot listen on port {settings.ListenPort}. Is another Ground Terminal running?\n\n{ex.Message}");
                Shutdown(1);
            }
        }

        //
        // FUNCTION    : OnPacketReceived
        // DESCRIPTION : Called for every received packet on the telemetry socket. Passed to
        //               the PacketProcessor which performs validation, live data display
        //               and storage.
        // PARAMETERS  : string rawPacket : the packet as received
        // RETURNS     : none
        //
        private void OnPacketReceived(string rawPacket)
        {
            if (processor != null)
            {
                processor.Process(rawPacket);
            }
        }

        //
        // FUNCTION    : OnPacketRejected
        // DESCRIPTION : Called when a packet fails validation. Updates the counter for "Bad
        //               checksum".
        // PARAMETERS  : string rawPacket : the rejected packet (not used here)
        // RETURNS     : none
        //
        private void OnPacketRejected(string rawPacket)
        {
            if (mainViewModel != null)
            {
                mainViewModel.ReportPacketRejected();
            }
        }

        //
        // FUNCTION    : OnStored
        // DESCRIPTION : Called after every successful write to the database. Only
        //               successful telemetry is counted as "Packets stored".
        // PARAMETERS  : StorageKind kind : what was stored
        // RETURNS     : none
        //
        private void OnStored(StorageKind kind)
        {
            if (kind == StorageKind.Telemetry && mainViewModel != null)
            {
                mainViewModel.ReportPacketStored();
            }
        }

        //
        // FUNCTION    : OnExit
        // DESCRIPTION : Closes the telemetry socket and the storage queue.
        // PARAMETERS  : ExitEventArgs e : the exit arguments
        // RETURNS     : none
        //
        protected override void OnExit(ExitEventArgs e)
        {
            if (receiver != null)
            {
                receiver.Dispose();
            }
            if (storageQueue != null)
            {
                storageQueue.Dispose();
            }
            base.OnExit(e);
        }
    }
}
