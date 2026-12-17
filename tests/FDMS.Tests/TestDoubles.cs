//
// FILE          : TestDoubles.cs
// PROJECT       : SENG3020 - FDMS Term Project (Milestone 2)
// PROGRAMMER    : Juan Felipe Montero Cortes, Kevin Napoles Paneque, Halvin Silva Mayes
// FIRST VERSION : 2026-12-05
//

using System.IO;
using FDMS.AircraftTransmitter;
using FDMS.GroundTerminal.Data;
using FDMS.GroundTerminal.Models;
using FDMS.GroundTerminal.Services;
using FDMS.GroundTerminal.ViewModels;

namespace FDMS.Tests
{
    /*
     * NAME    : TestFiles
     * PURPOSE : Paths of files in the TestData directory copied next to the test assembly
     *           and telemetry packets used by multiple test classes.
     */
    internal static class TestFiles
    {
        public const string kFirstFgaxLine =
            "2025-07-08, 19:34:03, -0.319754, -0.716176, 1.797150, 2154.670410, 1643.844116, 0.022278, 0.033622, ";

        public const string kValidPacket = "C-FGAX|1|" + kFirstFgaxLine + "|547";
        public const string kWrongChecksumPacket = "C-FGAX|1|" + kFirstFgaxLine + "|999";

        //
        // FUNCTION    : PathOf
        // DESCRIPTION : Returns the full path of a file in the TestData directory.
        // PARAMETERS  : string fileName : the test file name
        // RETURNS     : string : the full path
        //
        public static string PathOf(string fileName)
        {
            return Path.Combine(AppContext.BaseDirectory, "TestData", fileName);
        }
    }

    /*
     * NAME    : RecordingPacketSender
     * PURPOSE : Fake IPacketSender that records each packet and the time it was sent. This
     *           is used instead of TCP in the ATS tests.
     */
    internal sealed class RecordingPacketSender : IPacketSender
    {
        public List<string> Packets { get; } = new List<string>();

        public List<DateTime> SendTimes { get; } = new List<DateTime>();

        //
        // FUNCTION    : Connect
        // DESCRIPTION : Does nothing (no network in unit tests).
        // PARAMETERS  : none
        // RETURNS     : none
        //
        public void Connect()
        {
        }

        //
        // FUNCTION    : Send
        // DESCRIPTION : Records the packet and the current time.
        // PARAMETERS  : string packet : the packet sent
        // RETURNS     : none
        //
        public void Send(string packet)
        {
            Packets.Add(packet);
            SendTimes.Add(DateTime.UtcNow);
        }

        //
        // FUNCTION    : Close
        // DESCRIPTION : Does nothing.
        // PARAMETERS  : none
        // RETURNS     : none
        //
        public void Close()
        {
        }

        //
        // FUNCTION    : Dispose
        // DESCRIPTION : Does nothing.
        // PARAMETERS  : none
        // RETURNS     : none
        //
        public void Dispose()
        {
        }
    }

    /*
     * NAME    : FakeTelemetryRepository
     * PURPOSE : In-memory ITelemetryRepository that stores inserted rows and returns a
     *           preset list (or throws) when searching.
     */
    internal sealed class FakeTelemetryRepository : ITelemetryRepository
    {
        public List<TelemetryRecord> Stored { get; } = new List<TelemetryRecord>();

        public List<TelemetryRecord> SearchResults { get; } = new List<TelemetryRecord>();

        public int SearchCallCount { get; private set; } = 0;

        public string? LastSearchedTail { get; private set; }

        public Exception? SearchError { get; set; }

        //
        // FUNCTION    : Store
        // DESCRIPTION : Records the stored row.
        // PARAMETERS  : TelemetryRecord record : the record
        // RETURNS     : none
        //
        public void Store(TelemetryRecord record)
        {
            Stored.Add(record);
        }

        //
        // FUNCTION    : SearchAsync
        // DESCRIPTION : Returns the preset results, or throws SearchError.
        // PARAMETERS  : string tailNumber    : the tail number searched
        //               DateTime from        : not used
        //               DateTime to          : not used
        //               CancellationToken cancellationToken : not used
        // RETURNS     : Task<IReadOnlyList<TelemetryRecord>> : the preset results
        //
        public Task<IReadOnlyList<TelemetryRecord>> SearchAsync(
            string tailNumber,
            DateTime from,
            DateTime to,
            CancellationToken cancellationToken)
        {
            SearchCallCount++;
            LastSearchedTail = tailNumber;

            if (SearchError != null)
            {
                throw SearchError;
            }

            List<TelemetryRecord> copyOfResults = new List<TelemetryRecord>(SearchResults);
            IReadOnlyList<TelemetryRecord> results = copyOfResults;
            return Task.FromResult(results);
        }
    }

    /*
     * NAME    : FakeErrorPacketRepository
     * PURPOSE : In-memory IErrorPacketRepository that records each raw packet.
     */
    internal sealed class FakeErrorPacketRepository : IErrorPacketRepository
    {
        public List<string> Stored { get; } = new List<string>();

        //
        // FUNCTION    : Store
        // DESCRIPTION : Records the raw packet.
        // PARAMETERS  : string rawPacket : the packet as received
        // RETURNS     : none
        //
        public void Store(string rawPacket)
        {
            Stored.Add(rawPacket);
        }
    }

    /*
     * NAME    : ImmediateDispatcher
     * PURPOSE : IUiDispatcher that runs the action immediately on the test thread.
     */
    internal sealed class ImmediateDispatcher : IUiDispatcher
    {
        //
        // FUNCTION    : Post
        // DESCRIPTION : Runs the action immediately.
        // PARAMETERS  : Action action : the work to run
        // RETURNS     : none
        //
        public void Post(Action action)
        {
            action();
        }
    }

    /*
     * NAME    : FakeDialogService
     * PURPOSE : IDialogService that returns a preset file location for save dialog and
     *           records error messages that are shown.
     */
    internal sealed class FakeDialogService : IDialogService
    {
        public string? SavePath { get; set; }

        public List<string> Errors { get; } = new List<string>();

        //
        // FUNCTION    : AskSavePath
        // DESCRIPTION : Returns the preset save path.
        // PARAMETERS  : string suggestedName : not used
        // RETURNS     : string? : the preset path
        //
        public string? AskSavePath(string suggestedName)
        {
            return SavePath;
        }

        //
        // FUNCTION    : ShowError
        // DESCRIPTION : Records the error message.
        // PARAMETERS  : string message : the message
        // RETURNS     : none
        //
        public void ShowError(string message)
        {
            Errors.Add(message);
        }
    }

    /*
     * NAME    : TestRecords
     * PURPOSE : Builds TelemetryRecord objects for the tests.
     */
    internal static class TestRecords
    {
        //
        // FUNCTION    : Create
        // DESCRIPTION : Creates a record with simple values.
        // PARAMETERS  : string tailNumber : the tail number
        //               long sequence     : the sequence number
        // RETURNS     : TelemetryRecord : the record
        //
        public static TelemetryRecord Create(string tailNumber, long sequence)
        {
            DateTime time = new DateTime(2025, 7, 8, 19, 34, 3);
            return new TelemetryRecord(tailNumber, sequence, time, -0.319754, -0.716176, 1.79715, 2154.67041,
                1643.844116, 0.022278, 0.033622);
        }
    }
}
