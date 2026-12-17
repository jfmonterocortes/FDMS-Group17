//
// FILE          : TransmissionScheduler.cs
// PROJECT       : SENG3020 - FDMS Term Project (Milestone 2)
// PROGRAMMER    : Juan Felipe Montero Cortes, Kevin Napoles Paneque, Halvin Silva Mayes
// FIRST VERSION : 2026-12-05
//

using FDMS.Common;

namespace FDMS.AircraftTransmitter
{
    /*
     * NAME    : TransmissionScheduler
     * PURPOSE : ATS main loop (REQ-FN-080, REQ-FN-090). For each line of telemetry received
     *           a packet is created, serialized and sent. A send interval of one line per
     *           second is ensured by a PeriodicTimer. The scheduler is only dependant on
     *           IPacketSender and PacketBuilder, not on the TcpClient.
     */
    public sealed class TransmissionScheduler
    {
        private readonly PacketBuilder packetBuilder;
        private readonly IPacketSender sender;
        private readonly TimeSpan sendInterval;

        public event Action<TelemetryPacket>? PacketSent;

        //
        // FUNCTION    : TransmissionScheduler
        // DESCRIPTION : Creates the scheduler.
        // PARAMETERS  : PacketBuilder packetBuilder : builds the packets
        //               IPacketSender sender        : sends the packets
        //               TimeSpan sendInterval       : time between two packets
        // RETURNS     : none
        //
        public TransmissionScheduler(PacketBuilder packetBuilder, IPacketSender sender, TimeSpan sendInterval)
        {
            if (packetBuilder == null)
            {
                throw new ArgumentNullException(nameof(packetBuilder));
            }

            this.packetBuilder = packetBuilder;
            if (sender == null)
            {
                throw new ArgumentNullException(nameof(sender));
            }

            this.sender = sender;

            if (sendInterval <= TimeSpan.Zero)
            {
                throw new ArgumentOutOfRangeException(nameof(sendInterval), "The interval must be positive.");
            }

            this.sendInterval = sendInterval;
        }

        //
        // FUNCTION    : RunAsync
        // DESCRIPTION : Sends one line at a time with the first line immediately sent and
        //               all other lines sent one interval apart. Stops early when
        //               cancelled. Any TransmissionException thrown by the sender is passed
        //               on.
        // PARAMETERS  : IReadOnlyList<string> lines       : the telemetry lines
        //               CancellationToken cancellationToken : stops the run
        // RETURNS     : Task<int> : the number of packets sent
        //
        public async Task<int> RunAsync(IReadOnlyList<string> lines, CancellationToken cancellationToken)
        {
            int sentCount = 0;

            using (PeriodicTimer timer = new PeriodicTimer(sendInterval))
            {
                foreach (string line in lines)
                {
                    // wait for the next tick before every packet except the first
                    if (sentCount > 0)
                    {
                        bool isTicking = await timer.WaitForNextTickAsync(cancellationToken).ConfigureAwait(false);

                        if (!isTicking)
                        {
                            break;
                        }
                    }

                    TelemetryPacket packet = packetBuilder.Build(line);
                    sender.Send(PacketSerializer.Serialize(packet));
                    sentCount++;
                    if (PacketSent != null)
                    {
                        PacketSent.Invoke(packet);
                    }
                }
            }

            return sentCount;
        }
    }
}
