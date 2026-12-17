//
// FILE          : PacketSerializer.cs
// PROJECT       : SENG3020 - FDMS Term Project (Milestone 2)
// PROGRAMMER    : Juan Felipe Montero Cortes, Kevin Napoles Paneque, Halvin Silva Mayes
// FIRST VERSION : 2026-12-05
//

using System.Globalization;

namespace FDMS.Common
{
    /*
     * NAME    : PacketSerializer
     * PURPOSE : Converts a telemetry packet into and from its wire format which consists of
     *           TAIL|SEQUENCE|BODY|CHECKSUM with one packet sent per line over TCP. The
     *           wire format is only validated for field count and content (four fields,
     *           sequence and checksum must be integers). The checksum itself is verified by
     *           the Ground Terminal's ChecksumValidator.
     */
    public static class PacketSerializer
    {
        public const char kSeparator = '|';
        public const int kMaxTailNumberLength = 10;

        private const int kPartCount = 4;
        private const int kTailIndex = 0;
        private const int kSequenceIndex = 1;
        private const int kBodyIndex = 2;
        private const int kChecksumIndex = 3;

        //
        // FUNCTION    : Serialize
        // DESCRIPTION : Creates the wire format string for a packet (without the trailing
        //               newline).
        // PARAMETERS  : TelemetryPacket packet : the packet to send
        // RETURNS     : string : the packet as TAIL|SEQUENCE|BODY|CHECKSUM
        //
        public static string Serialize(TelemetryPacket packet)
        {
            CultureInfo culture = CultureInfo.InvariantCulture;

            return string.Join(
                kSeparator,
                packet.TailNumber,
                packet.Sequence.ToString(culture),
                packet.Body,
                packet.Checksum.ToString(culture));
        }

        //
        // FUNCTION    : TryParse
        // DESCRIPTION : Splits a received line into a telemetry packet. Fails on an
        //               incorrect number of fields, an invalid tail number (empty or too
        //               long) or a sequence/Checksum that is not an integer.
        // PARAMETERS  : string? raw                 : the line as received
        //               out TelemetryPacket? packet : the packet, or null
        // RETURNS     : bool : true if the structure is valid
        //
        public static bool TryParse(string? raw, out TelemetryPacket? packet)
        {
            packet = null;

            if (string.IsNullOrEmpty(raw))
            {
                return false;
            }

            string[] parts = raw.Split(kSeparator);

            if (parts.Length != kPartCount)
            {
                return false;
            }

            string tailNumber = parts[kTailIndex].Trim();

            if (tailNumber.Length == 0 || tailNumber.Length > kMaxTailNumberLength)
            {
                return false;
            }

            bool isSequenceValid = uint.TryParse(
                parts[kSequenceIndex].Trim(),
                NumberStyles.None,
                CultureInfo.InvariantCulture,
                out uint sequence);

            bool isChecksumValid = int.TryParse(
                parts[kChecksumIndex].Trim(),
                NumberStyles.AllowLeadingSign,
                CultureInfo.InvariantCulture,
                out int checksum);

            if (!isSequenceValid || !isChecksumValid)
            {
                return false;
            }

            packet = new TelemetryPacket(tailNumber, sequence, parts[kBodyIndex], checksum);
            return true;
        }
    }
}
