//
// FILE          : TelemetryLineParser.cs
// PROJECT       : SENG3020 - FDMS Term Project (Milestone 2)
// PROGRAMMER    : Juan Felipe Montero Cortes, Kevin Napoles Paneque, Halvin Silva Mayes
// FIRST VERSION : 2026-12-05
//

using System.Globalization;

namespace FDMS.Common
{
    /*
     * NAME    : TelemetryLineParser
     * PURPOSE : Parses and formats one line of telemetry in the format specified in
     *           Appendix D: "yyyy-MM-dd, H:mm:ss, AccelX, AccelY, AccelZ, Weight, Altitude,
     *           Pitch, Bank," (comma separated, trailing comma). Either one or two digit
     *           hour, minute and seconds can be provided but H:mm:ss is always used in the
     *           output. The same parser is used by both the ATS (for validation and
     *           checksums) and the Ground Terminal (for packet body).
     */
    public static class TelemetryLineParser
    {
        public const string kDateFormat = "yyyy-MM-dd";
        public const string kTimeFormat = "H:mm:ss";
        public const string kInputTimeFormat = "H:m:s";
        public const string kValueFormat = "F6";
        public const int kFieldCount = 9;

        private const int kDateIndex = 0;
        private const int kTimeIndex = 1;
        private const int kAccelXIndex = 2;
        private const int kAccelYIndex = 3;
        private const int kAccelZIndex = 4;
        private const int kWeightIndex = 5;
        private const int kAltitudeIndex = 6;
        private const int kPitchIndex = 7;
        private const int kBankIndex = 8;
        private const char kFieldSeparator = ',';
        private const string kOutputSeparator = ", ";

        private static readonly string[] kFieldNames =
        {
            "date", "time", "Accel-X", "Accel-Y", "Accel-Z",
            "Weight", "Altitude", "Pitch", "Bank"
        };

        //
        // FUNCTION    : TryParse
        // DESCRIPTION : Splits a telemetry line into its nine fields and converts them.
        // PARAMETERS  : string? line            : the telemetry line (packet body)
        //               out TelemetryValues? values : the parsed values, or null
        //               out string error        : why parsing failed, or empty
        // RETURNS     : bool : true if the line is valid
        //
        public static bool TryParse(string? line, out TelemetryValues? values, out string error)
        {
            values = null;
            error = string.Empty;

            if (string.IsNullOrWhiteSpace(line))
            {
                error = "the line is empty";
                return false;
            }

            List<string> fields = SplitFields(line);

            if (fields.Count != kFieldCount)
            {
                error = $"expected {kFieldCount} fields but found {fields.Count}";
                return false;
            }

            string dateTimeText = fields[kDateIndex] + " " + fields[kTimeIndex];
            bool isTimeValid = DateTime.TryParseExact(
                dateTimeText,
                kDateFormat + " " + kInputTimeFormat,
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out DateTime telemetryTime);

            if (!isTimeValid)
            {
                error = $"the date and time \"{dateTimeText}\" are not valid";
                return false;
            }

            double[] numbers = new double[kFieldCount];

            for (int i = kAccelXIndex; i < kFieldCount; i++)
            {
                bool isNumber = double.TryParse(
                    fields[i],
                    NumberStyles.Float,
                    CultureInfo.InvariantCulture,
                    out numbers[i]);

                if (!isNumber || double.IsNaN(numbers[i]) || double.IsInfinity(numbers[i]))
                {
                    error = $"{kFieldNames[i]} \"{fields[i]}\" is not a number";
                    return false;
                }
            }

            values = new TelemetryValues(
                telemetryTime,
                numbers[kAccelXIndex],
                numbers[kAccelYIndex],
                numbers[kAccelZIndex],
                numbers[kWeightIndex],
                numbers[kAltitudeIndex],
                numbers[kPitchIndex],
                numbers[kBankIndex]);
            return true;
        }

        //
        // FUNCTION    : Format
        // DESCRIPTION : Returns telemetry values formatted in the same way as the provided
        //               files (Appendix D) with six decimals and the trailing comma.
        // PARAMETERS  : TelemetryValues values : the values to format
        // RETURNS     : string : the telemetry line
        //
        public static string Format(TelemetryValues values)
        {
            CultureInfo culture = CultureInfo.InvariantCulture;
            string[] parts =
            {
                values.TelemetryTime.ToString(kDateFormat, culture),
                values.TelemetryTime.ToString(kTimeFormat, culture),
                values.AccelX.ToString(kValueFormat, culture),
                values.AccelY.ToString(kValueFormat, culture),
                values.AccelZ.ToString(kValueFormat, culture),
                values.Weight.ToString(kValueFormat, culture),
                values.Altitude.ToString(kValueFormat, culture),
                values.Pitch.ToString(kValueFormat, culture),
                values.Bank.ToString(kValueFormat, culture)
            };

            return string.Join(kOutputSeparator, parts) + kOutputSeparator;
        }

        //
        // FUNCTION    : SplitFields
        // DESCRIPTION : Splits a telemetry line on commas and trims each part. Empty fields
        //               left from the trailing comma are ignored.
        // PARAMETERS  : string line : the telemetry line
        // RETURNS     : List<string> : the non-empty fields
        //
        private static List<string> SplitFields(string line)
        {
            List<string> fields = new List<string>();

            foreach (string part in line.Split(kFieldSeparator))
            {
                string trimmed = part.Trim();

                if (trimmed.Length > 0)
                {
                    fields.Add(trimmed);
                }
            }

            return fields;
        }
    }
}
