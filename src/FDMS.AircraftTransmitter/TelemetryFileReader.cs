//
// FILE          : TelemetryFileReader.cs
// PROJECT       : SENG3020 - FDMS Term Project (Milestone 2)
// PROGRAMMER    : Juan Felipe Montero Cortes, Kevin Napoles Paneque, Halvin Silva Mayes
// FIRST VERSION : 2026-12-05
//

using FDMS.Common;

namespace FDMS.AircraftTransmitter
{
    /*
     * NAME    : TelemetryFileReader
     * PURPOSE : Reads a telemetry file as specified in Appendix D (REQ-FN-070). The tail
     *           number is derived from the file name without its extension (C-FGAX.dat ->
     *           C-FGAX). Blank lines are skipped. Invalid telemetry lines are also skipped
     *           but reported by line number. Valid telemetry lines are returned as they
     *           exist in the file (without the line ending).
     */
    public sealed class TelemetryFileReader : ITelemetrySource
    {
        private const int kFirstLineNumber = 1;

        private readonly string filePath;

        public string TailNumber { get; }

        //
        // FUNCTION    : TelemetryFileReader
        // DESCRIPTION : Creates a reader for the given file.
        // PARAMETERS  : string filePath : path of the telemetry file
        // RETURNS     : none
        //
        public TelemetryFileReader(string filePath)
        {
            if (filePath == null)
            {
                throw new ArgumentNullException(nameof(filePath));
            }

            this.filePath = filePath;
            TailNumber = Path.GetFileNameWithoutExtension(filePath);
        }

        //
        // FUNCTION    : Read
        // DESCRIPTION : Reads all valid telemetry lines from the file and throws a
        //               FileNotFoundException if the file is not found.
        // PARAMETERS  : none
        // RETURNS     : TelemetryReadResult : the valid lines and the line errors
        //
        public TelemetryReadResult Read()
        {
            if (!File.Exists(filePath))
            {
                throw new FileNotFoundException("File not found", filePath);
            }

            List<string> lines = new List<string>();
            List<string> errors = new List<string>();
            int lineNumber = kFirstLineNumber;

            foreach (string line in File.ReadLines(filePath))
            {
                if (!string.IsNullOrWhiteSpace(line))
                {
                    if (TelemetryLineParser.TryParse(line, out TelemetryValues? unusedValues, out string error))
                    {
                        lines.Add(line);
                    }
                    else
                    {
                        errors.Add($"Line {lineNumber} skipped: {error}");
                    }
                }

                lineNumber++;
            }

            return new TelemetryReadResult(lines, errors);
        }
    }
}
