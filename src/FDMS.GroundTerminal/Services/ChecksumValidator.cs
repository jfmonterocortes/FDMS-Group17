//
// FILE          : ChecksumValidator.cs
// PROJECT       : SENG3020 - FDMS Term Project (Milestone 2)
// PROGRAMMER    : Juan Felipe Montero Cortes, Kevin Napoles Paneque, Halvin Silva Mayes
// FIRST VERSION : 2026-12-05
//

using FDMS.Common;

namespace FDMS.GroundTerminal.Services
{
    /*
     * NAME    : IPacketValidator
     * PURPOSE : Decides whether a received packet is valid.
     */
    public interface IPacketValidator
    {
        //
        // FUNCTION    : TryValidate
        // DESCRIPTION : Checks a raw packet and returns parsed data for a valid packet.
        // PARAMETERS  : string rawPacket            : the packet as received
        //               out TelemetryPacket? packet : the parsed packet, or null
        // RETURNS     : bool : true if the packet is valid
        //
        bool TryValidate(string rawPacket, out TelemetryPacket? packet);
    }

    /*
     * NAME    : ChecksumValidator
     * PURPOSE : Validates packets according to REQ-FN-010. A packet is valid if it has the
     *           Appendix B format, the body is valid Appendix D telemetry, and the checksum
     *           computed from the packet by the shared ChecksumCalculator matches the
     *           checksum in the trailer.
     */
    public sealed class ChecksumValidator : IPacketValidator
    {
        private readonly ChecksumCalculator checksumCalculator;

        //
        // FUNCTION    : ChecksumValidator
        // DESCRIPTION : Creates the validator.
        // PARAMETERS  : ChecksumCalculator checksumCalculator : the shared calculator
        // RETURNS     : none
        //
        public ChecksumValidator(ChecksumCalculator checksumCalculator)
        {
            if (checksumCalculator == null)
            {
                throw new ArgumentNullException(nameof(checksumCalculator));
            }

            this.checksumCalculator = checksumCalculator;
        }

        //
        // FUNCTION    : TryValidate
        // DESCRIPTION : Parses the packet and compares the checksum of the body to the
        //               checksum in the trailer.
        // PARAMETERS  : string rawPacket            : the packet as received
        //               out TelemetryPacket? packet : the parsed packet, or null
        // RETURNS     : bool : true if the packet is valid
        //
        public bool TryValidate(string rawPacket, out TelemetryPacket? packet)
        {
            packet = null;

            if (!PacketSerializer.TryParse(rawPacket, out TelemetryPacket? parsed) || parsed == null)
            {
                return false;
            }

            if (!checksumCalculator.TryCalculate(parsed.Body, out int expectedChecksum))
            {
                return false;
            }

            if (expectedChecksum != parsed.Checksum)
            {
                return false;
            }

            packet = parsed;
            return true;
        }

        //
        // FUNCTION    : IsValid
        // DESCRIPTION : Convenience form of TryValidate.
        // PARAMETERS  : string rawPacket : the packet as received
        // RETURNS     : bool : true if the packet is valid
        //
        public bool IsValid(string rawPacket)
        {
            bool isValid = TryValidate(rawPacket, out TelemetryPacket? unusedPacket);
            return isValid;
        }
    }
}
