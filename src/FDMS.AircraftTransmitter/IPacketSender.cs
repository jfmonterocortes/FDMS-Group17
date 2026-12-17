//
// FILE          : IPacketSender.cs
// PROJECT       : SENG3020 - FDMS Term Project (Milestone 2)
// PROGRAMMER    : Juan Felipe Montero Cortes, Kevin Napoles Paneque, Halvin Silva Mayes
// FIRST VERSION : 2026-12-05
//

namespace FDMS.AircraftTransmitter
{
    /*
     * NAME    : IPacketSender
     * PURPOSE : Strategy for transport used to send packets to the Ground Terminal.
     *           TcpPacketSender is used as the real transport. RecordingPacketSender is
     *           used for unit testing. Implementations throw a TransmissionException if a
     *           connection fails to open or if the connection is lost.
     */
    public interface IPacketSender : IDisposable
    {
        //
        // FUNCTION    : Connect
        // DESCRIPTION : Opens the connection to the Ground Terminal.
        // PARAMETERS  : none
        // RETURNS     : none
        //
        void Connect();

        //
        // FUNCTION    : Send
        // DESCRIPTION : Sends one serialized packet.
        // PARAMETERS  : string packet : the packet in wire format (no newline)
        // RETURNS     : none
        //
        void Send(string packet);

        //
        // FUNCTION    : Close
        // DESCRIPTION : Closes the connection.
        // PARAMETERS  : none
        // RETURNS     : none
        //
        void Close();
    }

    /*
     * NAME    : TransmissionException
     * PURPOSE : Error information presented to the user which allows for an action to be
     *           taken. Either the Ground Terminal is unavailable or the connection has been
     *           lost.
     */
    public sealed class TransmissionException : Exception
    {
        public bool IsConnectionLost { get; }

        //
        // FUNCTION    : TransmissionException
        // DESCRIPTION : Creates the exception.
        // PARAMETERS  : string message        : the message shown to the user
        //               bool isConnectionLost : true if an open connection was lost
        //               Exception? inner      : the original socket error
        // RETURNS     : none
        //
        public TransmissionException(string message, bool isConnectionLost, Exception? inner)
            : base(message, inner)
        {
            IsConnectionLost = isConnectionLost;
        }
    }
}
