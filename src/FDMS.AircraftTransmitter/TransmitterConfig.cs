//
// FILE          : TransmitterConfig.cs
// PROJECT       : SENG3020 - FDMS Term Project (Milestone 2)
// PROGRAMMER    : Juan Felipe Montero Cortes, Kevin Napoles Paneque, Halvin Silva Mayes
// FIRST VERSION : 2026-12-05
//

using System.Globalization;

namespace FDMS.AircraftTransmitter
{
    /*
     * NAME    : TransmitterConfig
     * PURPOSE : Configuration information for one simulation of an ATS. This includes the
     *           telemetry file, the host and port of the Ground Terminal and the send
     *           interval (one line per second, REQ-FN-080). Configuration is derived from
     *           the command line.
     */
    public sealed class TransmitterConfig
    {
        public const string kDefaultHost = "127.0.0.1";
        public const int kDefaultPort = 5000;
        public const int kSendIntervalMilliseconds = 1000;

        private const int kFileArgument = 0;
        private const int kHostArgument = 1;
        private const int kPortArgument = 2;
        private const int kMaxArguments = 3;
        private const int kMinPort = 1;
        private const int kMaxPort = 65535;

        public string FilePath { get; }

        public string Host { get; }

        public int Port { get; }

        public TimeSpan SendInterval { get; }

        //
        // FUNCTION    : TransmitterConfig
        // DESCRIPTION : Creates a configuration with explicit values.
        // PARAMETERS  : string filePath       : the telemetry file to send
        //               string host           : the Ground Terminal host name or IP
        //               int port              : the Ground Terminal port
        //               TimeSpan sendInterval : the time between two packets
        // RETURNS     : none
        //
        public TransmitterConfig(string filePath, string host, int port, TimeSpan sendInterval)
        {
            FilePath = filePath;
            Host = host;
            Port = port;
            SendInterval = sendInterval;
        }

        //
        // FUNCTION    : TryParse
        // DESCRIPTION : Derives the configuration from the command line arguments. Host and
        //               port are optional and default to 127.0.0.1:5000 if not specified.
        // PARAMETERS  : string[] args                 : the command line arguments
        //               out TransmitterConfig? config : the configuration, or null
        //               out string error              : why the arguments are invalid
        // RETURNS     : bool : true if the arguments are valid
        //
        public static bool TryParse(string[] args, out TransmitterConfig? config, out string error)
        {
            config = null;
            error = string.Empty;

            if (args.Length == 0 || args.Length > kMaxArguments)
            {
                error = "Usage: FDMS.AircraftTransmitter.exe <telemetry file> [host] [port]";
                return false;
            }

            string host = kDefaultHost;
            int port = kDefaultPort;

            if (args.Length > kHostArgument)
            {
                host = args[kHostArgument];
            }

            if (args.Length > kPortArgument)
            {
                bool isPortNumber = int.TryParse(
                    args[kPortArgument],
                    NumberStyles.None,
                    CultureInfo.InvariantCulture,
                    out port);

                if (!isPortNumber || port < kMinPort || port > kMaxPort)
                {
                    error = $"Invalid port \"{args[kPortArgument]}\". Use a number from {kMinPort} to {kMaxPort}.";
                    return false;
                }
            }

            config = new TransmitterConfig(
                args[kFileArgument],
                host,
                port,
                TimeSpan.FromMilliseconds(kSendIntervalMilliseconds));
            return true;
        }
    }
}
