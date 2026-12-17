//
// FILE          : GroundTerminalSettings.cs
// PROJECT       : SENG3020 - FDMS Term Project (Milestone 2)
// PROGRAMMER    : Juan Felipe Montero Cortes, Kevin Napoles Paneque, Halvin Silva Mayes
// FIRST VERSION : 2026-12-05
//

using System.IO;
using System.Text.Json;

namespace FDMS.GroundTerminal.Configuration
{
    /*
     * NAME    : GroundTerminalSettings
     * PURPOSE : Values for the Ground Terminal read from appsettings.json including the
     *           telemetry port, the database connection string and the number of live
     *           packets in the displayed table. The environment variable
     *           FDMS_CONNECTION_STRING can be used to override the value of the connection
     *           string so that the password for the database does not need to be stored in
     *           the file.
     */
    public sealed class GroundTerminalSettings
    {
        public const string kFileName = "appsettings.json";
        public const string kConnectionStringVariable = "FDMS_CONNECTION_STRING";
        public const int kDefaultPort = 5000;
        public const int kDefaultMaxLiveRows = 1000;

        private const int kMinPort = 1;
        private const int kMaxPort = 65535;
        private const int kMinLiveRows = 10;

        public int ListenPort { get; set; } = kDefaultPort;

        public int MaxLiveRows { get; set; } = kDefaultMaxLiveRows;

        public string ConnectionString { get; set; } = string.Empty;

        //
        // FUNCTION    : Load
        // DESCRIPTION : Reads the appsettings.json file adjacent to the executable and
        //               overrides the value of the connection string if the environment
        //               variable FDMS_CONNECTION_STRING is set. Missing or invalid values
        //               (out of range) fall back to the default values.
        // PARAMETERS  : string directory : the folder that holds appsettings.json
        // RETURNS     : GroundTerminalSettings : the settings to use
        //
        public static GroundTerminalSettings Load(string directory)
        {
            GroundTerminalSettings settings = new GroundTerminalSettings();
            string path = Path.Combine(directory, kFileName);

            if (File.Exists(path))
            {
                JsonSerializerOptions options = new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true,
                    ReadCommentHandling = JsonCommentHandling.Skip,
                    AllowTrailingCommas = true
                };

                string fileText = File.ReadAllText(path);
                GroundTerminalSettings? fileSettings = JsonSerializer.Deserialize<GroundTerminalSettings>(fileText, options);

                // an empty file gives null; the default settings are kept then
                if (fileSettings != null)
                {
                    settings = fileSettings;
                }
            }

            string? overrideConnection = Environment.GetEnvironmentVariable(kConnectionStringVariable);

            if (!string.IsNullOrWhiteSpace(overrideConnection))
            {
                settings.ConnectionString = overrideConnection;
            }

            if (settings.ListenPort < kMinPort || settings.ListenPort > kMaxPort)
            {
                settings.ListenPort = kDefaultPort;
            }

            if (settings.MaxLiveRows < kMinLiveRows)
            {
                settings.MaxLiveRows = kDefaultMaxLiveRows;
            }

            return settings;
        }
    }
}
