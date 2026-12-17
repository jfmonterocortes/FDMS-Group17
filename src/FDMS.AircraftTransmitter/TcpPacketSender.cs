//
// FILE          : TcpPacketSender.cs
// PROJECT       : SENG3020 - FDMS Term Project (Milestone 2)
// PROGRAMMER    : Juan Felipe Montero Cortes, Kevin Napoles Paneque, Halvin Silva Mayes
// FIRST VERSION : 2026-12-05
//

using System.Net.Sockets;
using System.Text;

namespace FDMS.AircraftTransmitter
{
    /*
     * NAME    : TcpPacketSender
     * PURPOSE : Sends packets to the Ground Terminal via TCP (REQ-DCOM-010, REQ-FN-090c). A
     *           packet is sent as one line of ASCII ending in "\n". Socket transmission
     *           errors are converted into a TransmissionException.
     */
    public sealed class TcpPacketSender : IPacketSender
    {
        private const string kLineEnding = "\n";

        private readonly string host;
        private readonly int port;
        private TcpClient? client;
        private StreamWriter? writer;

        //
        // FUNCTION    : TcpPacketSender
        // DESCRIPTION : Creates a sender for the specified Ground Terminal.
        // PARAMETERS  : string host : the Ground Terminal host name or IP address
        //               int port    : the Ground Terminal port
        // RETURNS     : none
        //
        public TcpPacketSender(string host, int port)
        {
            this.host = host;
            this.port = port;
        }

        //
        // FUNCTION    : Connect
        // DESCRIPTION : Opens the TCP connection.
        // PARAMETERS  : none
        // RETURNS     : none
        //
        public void Connect()
        {
            try
            {
                client = new TcpClient();
                client.Connect(host, port);
                client.NoDelay = true;
                writer = new StreamWriter(client.GetStream(), Encoding.ASCII)
                {
                    AutoFlush = true,
                    NewLine = kLineEnding
                };
            }
            catch (SocketException ex)
            {
                Close();
                throw new TransmissionException(
                    $"Cannot connect to ground terminal at {host}:{port}",
                    false,
                    ex);
            }
        }

        //
        // FUNCTION    : Send
        // DESCRIPTION : Writes one packet followed by a newline.
        // PARAMETERS  : string packet : the packet in wire format
        // RETURNS     : none
        //
        public void Send(string packet)
        {
            if (writer == null)
            {
                throw new InvalidOperationException("Connect must be called before Send.");
            }

            try
            {
                writer.WriteLine(packet);
            }
            catch (Exception ex) when (ex is IOException || ex is SocketException || ex is ObjectDisposedException)
            {
                throw new TransmissionException(
                    $"Connection to ground terminal at {host}:{port} was lost",
                    true,
                    ex);
            }
        }

        //
        // FUNCTION    : Close
        // DESCRIPTION : Closes the writer and socket. Can be called multiple times.
        // PARAMETERS  : none
        // RETURNS     : none
        //
        public void Close()
        {
            try
            {
                if (writer != null)
                {
                    writer.Dispose();
                }
            }
            catch (IOException)
            {
                // the connection is already gone, nothing left to flush
            }

            writer = null;
            if (client != null)
            {
                client.Dispose();
            }
            client = null;
        }

        //
        // FUNCTION    : Dispose
        // DESCRIPTION : Releases the socket.
        // PARAMETERS  : none
        // RETURNS     : none
        //
        public void Dispose()
        {
            Close();
        }
    }
}
