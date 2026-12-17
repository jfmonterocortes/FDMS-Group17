//
// FILE          : TelemetryValues.cs
// PROJECT       : SENG3020 - FDMS Term Project (Milestone 2)
// PROGRAMMER    : Juan Felipe Montero Cortes, Kevin Napoles Paneque, Halvin Silva Mayes
// FIRST VERSION : 2026-12-05
//

namespace FDMS.Common
{
    /*
     * NAME    : TelemetryValues
     * PURPOSE : The eight telemetry parameters contained in one line of a file with format
     *           specified in Appendix D. These are the aircraft timestamp, the G-Force
     *           parameters (Accel-X, Accel-Y, Accel-Z, Weight) and the Attitude parameters
     *           (Altitude, Pitch, Bank). Created by TelemetryLineParser and used by
     *           checksum, Ground Terminal and exporter.
     */
    public sealed class TelemetryValues
    {
        public DateTime TelemetryTime { get; }

        public double AccelX { get; }

        public double AccelY { get; }

        public double AccelZ { get; }

        public double Weight { get; }

        public double Altitude { get; }

        public double Pitch { get; }

        public double Bank { get; }

        //
        // FUNCTION    : TelemetryValues
        // DESCRIPTION : Creates the object and stores every value.
        // PARAMETERS  : DateTime telemetryTime : the aircraft timestamp
        //               double accelX          : acceleration on the X axis
        //               double accelY          : acceleration on the Y axis
        //               double accelZ          : acceleration on the Z axis
        //               double weight          : the aircraft weight
        //               double altitude        : the altitude
        //               double pitch           : the pitch
        //               double bank            : the bank
        // RETURNS     : none
        //
        public TelemetryValues(
            DateTime telemetryTime,
            double accelX,
            double accelY,
            double accelZ,
            double weight,
            double altitude,
            double pitch,
            double bank)
        {
            TelemetryTime = telemetryTime;
            AccelX = accelX;
            AccelY = accelY;
            AccelZ = accelZ;
            Weight = weight;
            Altitude = altitude;
            Pitch = pitch;
            Bank = bank;
        }
    }
}
