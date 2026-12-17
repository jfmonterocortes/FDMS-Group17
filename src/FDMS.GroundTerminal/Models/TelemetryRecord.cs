//
// FILE          : TelemetryRecord.cs
// PROJECT       : SENG3020 - FDMS Term Project (Milestone 2)
// PROGRAMMER    : Juan Felipe Montero Cortes, Kevin Napoles Paneque, Halvin Silva Mayes
// FIRST VERSION : 2026-12-05
//

using FDMS.Common;

namespace FDMS.GroundTerminal.Models
{
    /*
     * NAME    : TelemetryRecord
     * PURPOSE : One parsed packet of telemetry from the Ground Terminal: header (sequence,
     *           tail number), eight telemetry fields and, for database rows, the local time
     *           the row was inserted. These are displayed in the GUI grids, inserted into
     *           the database by TelemetryRepository and exported by TelemetryFileExporter.
     */
    public sealed class TelemetryRecord
    {
        public string TailNumber { get; }

        public long Sequence { get; }

        public DateTime TelemetryTime { get; }

        public double AccelX { get; }

        public double AccelY { get; }

        public double AccelZ { get; }

        public double Weight { get; }

        public double Altitude { get; }

        public double Pitch { get; }

        public double Bank { get; }

        public DateTime? StoredAt { get; }

        //
        // FUNCTION    : TelemetryRecord
        // DESCRIPTION : Creates the object and stores every value.
        // PARAMETERS  : string tailNumber      : the aircraft tail number
        //               long sequence          : the packet sequence number
        //               DateTime telemetryTime : the aircraft timestamp
        //               double accelX          : acceleration on the X axis
        //               double accelY          : acceleration on the Y axis
        //               double accelZ          : acceleration on the Z axis
        //               double weight          : the aircraft weight
        //               double altitude        : the altitude
        //               double pitch           : the pitch
        //               double bank            : the bank
        //               DateTime? storedAt     : local time the row was stored (database rows only)
        // RETURNS     : none
        //
        public TelemetryRecord(
            string tailNumber,
            long sequence,
            DateTime telemetryTime,
            double accelX,
            double accelY,
            double accelZ,
            double weight,
            double altitude,
            double pitch,
            double bank,
            DateTime? storedAt = null)
        {
            TailNumber = tailNumber;
            Sequence = sequence;
            TelemetryTime = telemetryTime;
            AccelX = accelX;
            AccelY = accelY;
            AccelZ = accelZ;
            Weight = weight;
            Altitude = altitude;
            Pitch = pitch;
            Bank = bank;
            StoredAt = storedAt;
        }

        //
        // FUNCTION    : FromValues
        // DESCRIPTION : Creates a record from parsed data and a packet header.
        // PARAMETERS  : string tailNumber      : the aircraft tail number
        //               long sequence          : the packet sequence number
        //               TelemetryValues values : the parsed packet body
        // RETURNS     : TelemetryRecord : the new record
        //
        public static TelemetryRecord FromValues(string tailNumber, long sequence, TelemetryValues values)
        {
            return new TelemetryRecord(
                tailNumber,
                sequence,
                values.TelemetryTime,
                values.AccelX,
                values.AccelY,
                values.AccelZ,
                values.Weight,
                values.Altitude,
                values.Pitch,
                values.Bank);
        }

        //
        // FUNCTION    : ToValues
        // DESCRIPTION : Returns the eight telemetry items, for formatting.
        // PARAMETERS  : none
        // RETURNS     : TelemetryValues : the telemetry items of this record
        //
        public TelemetryValues ToValues()
        {
            return new TelemetryValues(TelemetryTime, AccelX, AccelY, AccelZ, Weight, Altitude, Pitch, Bank);
        }
    }
}
