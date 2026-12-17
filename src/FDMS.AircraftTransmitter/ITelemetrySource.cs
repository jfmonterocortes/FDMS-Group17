//
// FILE          : ITelemetrySource.cs
// PROJECT       : SENG3020 - FDMS Term Project (Milestone 2)
// PROGRAMMER    : Juan Felipe Montero Cortes, Kevin Napoles Paneque, Halvin Silva Mayes
// FIRST VERSION : 2026-12-05
//

namespace FDMS.AircraftTransmitter
{
    /*
     * NAME    : ITelemetrySource
     * PURPOSE : Source of the telemetry lines used by the ATS. The real source is provided
     *           by TelemetryFileReader. A memory implementation is used for unit testing.
     */
    public interface ITelemetrySource
    {
        string TailNumber { get; }

        //
        // FUNCTION    : Read
        // DESCRIPTION : All valid telemetry lines and all invalid lines are read.
        // PARAMETERS  : none
        // RETURNS     : TelemetryReadResult : the valid lines and the line errors
        //
        TelemetryReadResult Read();
    }

    /*
     * NAME    : TelemetryReadResult
     * PURPOSE : Result returned by a telemetry source. Valid telemetry lines returned in
     *           the order read from the source with one message for each invalid line.
     */
    public sealed class TelemetryReadResult
    {
        public IReadOnlyList<string> Lines { get; }

        public IReadOnlyList<string> Errors { get; }

        //
        // FUNCTION    : TelemetryReadResult
        // DESCRIPTION : Creates the object and stores every value.
        // PARAMETERS  : IReadOnlyList<string> lines  : the valid lines, in file order
        //               IReadOnlyList<string> errors : one message per skipped line
        // RETURNS     : none
        //
        public TelemetryReadResult(
            IReadOnlyList<string> lines,
            IReadOnlyList<string> errors)
        {
            Lines = lines;
            Errors = errors;
        }
    }
}
