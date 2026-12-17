//
// FILE          : ChecksumCalculator.cs
// PROJECT       : SENG3020 - FDMS Term Project (Milestone 2)
// PROGRAMMER    : Juan Felipe Montero Cortes, Kevin Napoles Paneque, Halvin Silva Mayes
// FIRST VERSION : 2026-12-05
//

namespace FDMS.Common
{
    /*
     * NAME    : ChecksumCalculator
     * PURPOSE : Calculates the packet checksum in Appendix C as follows: Checksum =
     *           (Altitude + Pitch + Bank) / 3, truncated towards zero to an integer (374.7
     *           becomes 374 and -1.33 becomes -1). This class is used both by the ATS (for
     *           packet construction) and by the Ground Terminal (for packet validation).
     */
    public sealed class ChecksumCalculator
    {
        private const double kAttitudeValueCount = 3.0;

        //
        // FUNCTION    : Calculate
        // DESCRIPTION : Calculates the checksum value from the three attitude parameters.
        // PARAMETERS  : double altitude : the aircraft altitude
        //               double pitch    : the aircraft pitch
        //               double bank     : the aircraft bank
        // RETURNS     : int : the integer checksum
        //
        public int Calculate(double altitude, double pitch, double bank)
        {
            double rawChecksum = (altitude + pitch + bank) / kAttitudeValueCount;
            return (int)Math.Truncate(rawChecksum);
        }

        //
        // FUNCTION    : Calculate
        // DESCRIPTION : Calculates the checksum of parsed telemetry values.
        // PARAMETERS  : TelemetryValues values : the parsed telemetry line
        // RETURNS     : int : the integer checksum
        //
        public int Calculate(TelemetryValues values)
        {
            return Calculate(values.Altitude, values.Pitch, values.Bank);
        }

        //
        // FUNCTION    : TryCalculate
        // DESCRIPTION : Calculates the checksum value for a given telemetry line (packet
        //               body). Fails if the line is not in the format specified in Appendix
        //               D.
        // PARAMETERS  : string body       : the telemetry line
        //               out int checksum  : the checksum, or 0 on failure
        // RETURNS     : bool : true if the checksum could be calculated
        //
        public bool TryCalculate(string body, out int checksum)
        {
            checksum = 0;

            bool isParsed = TelemetryLineParser.TryParse(body, out TelemetryValues? values, out string parseError);

            if (!isParsed || values == null)
            {
                return false;
            }

            checksum = Calculate(values);
            return true;
        }
    }
}
