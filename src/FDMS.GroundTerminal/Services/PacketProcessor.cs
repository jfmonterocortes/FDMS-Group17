//
// FILE          : PacketProcessor.cs
// PROJECT       : SENG3020 - FDMS Term Project (Milestone 2)
// PROGRAMMER    : Juan Felipe Montero Cortes, Kevin Napoles Paneque, Halvin Silva Mayes
// FIRST VERSION : 2026-12-05
//

using FDMS.Common;
using FDMS.GroundTerminal.Data;
using FDMS.GroundTerminal.Models;

namespace FDMS.GroundTerminal.Services
{
    /*
     * NAME    : PacketProcessor
     * PURPOSE : Processes one packet from received (REQ-FN-010 to REQ-FN-040):
     *           - invalid packet is dropped and inserted into the error table as-is and a
     *             PacketRejected event is raised;
     *           - valid packet is parsed and inserted into the telemetry tables G-Force and
     *             Attitude and published to the GUI feed.
     */
    public sealed class PacketProcessor
    {
        private readonly IPacketValidator validator;
        private readonly TelemetryParser parser;
        private readonly ITelemetryFeed feed;
        private readonly ITelemetryRepository telemetryRepository;
        private readonly IErrorPacketRepository errorPacketRepository;

        public event Action<string>? PacketRejected;

        //
        // FUNCTION    : PacketProcessor
        // DESCRIPTION : Creates the processor.
        // PARAMETERS  : IPacketValidator validator                    : validates packets
        //               TelemetryParser parser                        : builds records
        //               ITelemetryFeed feed                           : the live display feed
        //               ITelemetryRepository telemetryRepository      : stores valid telemetry
        //               IErrorPacketRepository errorPacketRepository  : stores invalid packets
        // RETURNS     : none
        //
        public PacketProcessor(
            IPacketValidator validator,
            TelemetryParser parser,
            ITelemetryFeed feed,
            ITelemetryRepository telemetryRepository,
            IErrorPacketRepository errorPacketRepository)
        {
            if (validator == null)
            {
                throw new ArgumentNullException(nameof(validator));
            }

            this.validator = validator;
            if (parser == null)
            {
                throw new ArgumentNullException(nameof(parser));
            }

            this.parser = parser;
            if (feed == null)
            {
                throw new ArgumentNullException(nameof(feed));
            }

            this.feed = feed;
            if (telemetryRepository == null)
            {
                throw new ArgumentNullException(nameof(telemetryRepository));
            }

            this.telemetryRepository = telemetryRepository;
            if (errorPacketRepository == null)
            {
                throw new ArgumentNullException(nameof(errorPacketRepository));
            }

            this.errorPacketRepository = errorPacketRepository;
        }

        //
        // FUNCTION    : Process
        // DESCRIPTION : Validates a packet and either stores it in the error table, or
        //               publishes it to the GUI feed and stores it in the telemetry tables.
        // PARAMETERS  : string rawPacket : the packet exactly as received
        // RETURNS     : bool : true if the packet was valid
        //
        public bool Process(string rawPacket)
        {
            TelemetryRecord? record = null;
            bool isValid = validator.TryValidate(rawPacket, out TelemetryPacket? packet)
                && packet != null
                && parser.TryParse(packet, out record)
                && record != null;

            if (!isValid || record == null)
            {
                errorPacketRepository.Store(rawPacket);
                if (PacketRejected != null)
                {
                    PacketRejected.Invoke(rawPacket);
                }
                return false;
            }

            feed.Publish(record);
            telemetryRepository.Store(record);
            return true;
        }
    }
}
