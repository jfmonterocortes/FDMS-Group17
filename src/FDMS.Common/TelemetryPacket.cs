//
// FILE          : TelemetryPacket.cs
// PROJECT       : SENG3020 - FDMS Term Project (Milestone 2)
// PROGRAMMER    : Juan Felipe Montero Cortes, Kevin Napoles Paneque, Halvin Silva Mayes
// FIRST VERSION : 2026-12-05
//

namespace FDMS.Common
{
    /*
     * NAME    : TelemetryPacket
     * PURPOSE : One data packet in the format specified in Appendix B consisting of header
     *           (tail number and sequence number), body (the telemetry line) and trailer
     *           (checksum). Created by ATS's PacketBuilder and read back by the
     *           PacketSerializer.
     */
    public sealed class TelemetryPacket
    {
        public string TailNumber { get; }

        public uint Sequence { get; }

        public string Body { get; }

        public int Checksum { get; }

        //
        // FUNCTION    : TelemetryPacket
        // DESCRIPTION : Creates the object and stores every value.
        // PARAMETERS  : string tailNumber : the aircraft tail number
        //               uint sequence     : the packet sequence number
        //               string body       : the telemetry line
        //               int checksum      : the checksum
        // RETURNS     : none
        //
        public TelemetryPacket(
            string tailNumber,
            uint sequence,
            string body,
            int checksum)
        {
            TailNumber = tailNumber;
            Sequence = sequence;
            Body = body;
            Checksum = checksum;
        }
    }
}
