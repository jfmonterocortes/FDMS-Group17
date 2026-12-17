//
// FILE          : PacketBuilder.cs
// PROJECT       : SENG3020 - FDMS Term Project (Milestone 2)
// PROGRAMMER    : Juan Felipe Montero Cortes, Kevin Napoles Paneque, Halvin Silva Mayes
// FIRST VERSION : 2026-12-05
//

using FDMS.Common;

namespace FDMS.AircraftTransmitter
{
    /*
     * NAME    : PacketBuilder
     * PURPOSE : Factory method for telemetry packets (REQ-FN-090a/b). Build() returns the
     *           next sequence number (starting at 1), tail number and the body of the
     *           packet as the telemetry line. For each call the checksum is provided by the
     *           shared ChecksumCalculator.
     */
    public sealed class PacketBuilder
    {
        private const uint kFirstSequence = 1;

        private readonly string tailNumber;
        private readonly ChecksumCalculator checksumCalculator;
        private uint nextSequence = kFirstSequence;

        //
        // FUNCTION    : PacketBuilder
        // DESCRIPTION : Creates a builder for one aircraft.
        // PARAMETERS  : string tailNumber                     : the aircraft tail number
        //               ChecksumCalculator checksumCalculator : calculates the trailer
        // RETURNS     : none
        //
        public PacketBuilder(string tailNumber, ChecksumCalculator checksumCalculator)
        {
            if (tailNumber == null)
            {
                throw new ArgumentNullException(nameof(tailNumber));
            }

            this.tailNumber = tailNumber;
            if (checksumCalculator == null)
            {
                throw new ArgumentNullException(nameof(checksumCalculator));
            }

            this.checksumCalculator = checksumCalculator;
        }

        //
        // FUNCTION    : Build
        // DESCRIPTION : Creates the next telemetry packet for a given telemetry line.
        //               Throws a FormatException if the telemetry line is invalid.
        // PARAMETERS  : string telemetryLine : the line read from the file
        // RETURNS     : TelemetryPacket : the packet with sequence and checksum
        //
        public TelemetryPacket Build(string telemetryLine)
        {
            if (!checksumCalculator.TryCalculate(telemetryLine, out int checksum))
            {
                throw new FormatException("The telemetry line is not in the Appendix D format.");
            }

            TelemetryPacket packet = new TelemetryPacket(tailNumber, nextSequence, telemetryLine, checksum);
            nextSequence++;
            return packet;
        }
    }
}
