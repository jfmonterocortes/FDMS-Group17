//
// FILE          : Program.cs
// PROJECT       : SENG3020 - FDMS Term Project (Milestone 2)
// PROGRAMMER    : Juan Felipe Montero Cortes, Kevin Napoles Paneque, Halvin Silva Mayes
// FIRST VERSION : 2026-12-05
// DESCRIPTION   :
//   Entry point and composition root of the Aircraft Transmission System (ATS).
//   It reads the arguments, builds the reader, packet builder, sender and
//   scheduler, and sends one telemetry line per second to the Ground Terminal.
//   Usage: FDMS.AircraftTransmitter.exe <telemetry file> [host] [port]
//   Exit codes: 0 = all lines sent, 1 = error before sending (arguments, file,
//   connection), 2 = the connection was lost while sending.
//

using FDMS.Common;

namespace FDMS.AircraftTransmitter
{
    /*
     * NAME    : Program
     * PURPOSE : Starts a simulation of one aircraft. All errors are reported with a short
     *           message and exit code, but no stack trace.
     */
    public static class Program
    {
        public const int kExitSuccess = 0;
        public const int kExitError = 1;
        public const int kExitConnectionLost = 2;

        private static CancellationTokenSource? userCancellation;
        private static int totalLineCount = 0;

        //
        // FUNCTION    : Main
        // DESCRIPTION : Reads arguments and loads the telemetry file from which to send the
        //               telemetry.
        // PARAMETERS  : string[] args : <telemetry file> [host] [port]
        // RETURNS     : Task<int> : the exit code (0 success, 1 error, 2 connection lost)
        //
        public static async Task<int> Main(string[] args)
        {
            if (!TransmitterConfig.TryParse(args, out TransmitterConfig? config, out string argumentError)
                || config == null)
            {
                Console.Error.WriteLine(argumentError);
                return kExitError;
            }

            TelemetryFileReader reader = new TelemetryFileReader(config.FilePath);
            TelemetryReadResult readResult;

            try
            {
                readResult = reader.Read();
            }
            catch (FileNotFoundException)
            {
                Console.Error.WriteLine($"File not found: {config.FilePath}");
                return kExitError;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                Console.Error.WriteLine($"Cannot read {config.FilePath}: {ex.Message}");
                return kExitError;
            }

            foreach (string lineError in readResult.Errors)
            {
                Console.Error.WriteLine(lineError);
            }

            if (readResult.Lines.Count == 0)
            {
                Console.Error.WriteLine($"No valid telemetry lines in {config.FilePath}. Nothing to send.");
                return kExitError;
            }

            return await TransmitAsync(config, reader.TailNumber, readResult.Lines).ConfigureAwait(false);
        }

        //
        // FUNCTION    : TransmitAsync
        // DESCRIPTION : Connects to the Ground Terminal and sends each line. The first line
        //               is sent immediately and all other lines are sent one interval
        //               apart. The loop is stopped if cancelled (Ctrl+C). A
        //               TransmissionException from the sender is turned into an exit code.
        // PARAMETERS  : TransmitterConfig config     : the run settings
        //               string tailNumber            : the aircraft tail number
        //               IReadOnlyList<string> lines  : the telemetry lines to send
        // RETURNS     : Task<int> : the program exit code
        //
        private static async Task<int> TransmitAsync(
            TransmitterConfig config,
            string tailNumber,
            IReadOnlyList<string> lines)
        {
            ChecksumCalculator checksumCalculator = new ChecksumCalculator();
            PacketBuilder packetBuilder = new PacketBuilder(tailNumber, checksumCalculator);

            using (CancellationTokenSource cancellation = new CancellationTokenSource())
            {
                using (TcpPacketSender sender = new TcpPacketSender(config.Host, config.Port))
                {
                    userCancellation = cancellation;
                    totalLineCount = lines.Count;
                    Console.CancelKeyPress += OnCancelKeyPress;

                    TransmissionScheduler scheduler = new TransmissionScheduler(packetBuilder, sender, config.SendInterval);
                    scheduler.PacketSent += OnPacketSent;

                    try
                    {
                        sender.Connect();
                        Console.WriteLine(
                            $"{tailNumber}: connected to {config.Host}:{config.Port}, sending {lines.Count} lines");

                        int sentCount = await scheduler.RunAsync(lines, cancellation.Token).ConfigureAwait(false);
                        Console.WriteLine($"{tailNumber}: finished, {sentCount} packets sent");
                        return kExitSuccess;
                    }
                    catch (TransmissionException ex)
                    {
                        Console.Error.WriteLine(ex.Message);
                        if (ex.IsConnectionLost)
                        {
                            return kExitConnectionLost;
                        }
                        else
                        {
                            return kExitError;
                        }
                    }
                    catch (OperationCanceledException)
                    {
                        Console.WriteLine($"{tailNumber}: stopped by the user");
                        return kExitSuccess;
                    }
                }
            }
        }

        //
        // FUNCTION    : OnCancelKeyPress
        // DESCRIPTION : Called when the user hits Ctrl+C. Rather than terminating the
        //               application the sending loop is stopped.
        // PARAMETERS  : object? source                 : the console
        //               ConsoleCancelEventArgs eventArgs : lets us keep the program running
        // RETURNS     : none
        //
        private static void OnCancelKeyPress(object? source, ConsoleCancelEventArgs eventArgs)
        {
            eventArgs.Cancel = true;

            if (userCancellation != null)
            {
                userCancellation.Cancel();
            }
        }

        //
        // FUNCTION    : OnPacketSent
        // DESCRIPTION : Called after each packet has been sent. Progress is displayed.
        // PARAMETERS  : TelemetryPacket packet : the packet that was sent
        // RETURNS     : none
        //
        private static void OnPacketSent(TelemetryPacket packet)
        {
            Console.WriteLine($"{packet.TailNumber} sent packet {packet.Sequence} of {totalLineCount}");
        }
    }
}
