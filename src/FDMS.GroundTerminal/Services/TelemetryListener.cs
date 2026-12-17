//
// FILE          : TelemetryListener.cs
// PROJECT       : SENG3020 - FDMS Term Project (Milestone 2)
// PROGRAMMER    : Juan Felipe Montero Cortes, Kevin Napoles Paneque, Halvin Silva Mayes
// FIRST VERSION : 2026-12-05
//

using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace FDMS.GroundTerminal.Services
{
    /*
     * NAME    : ITelemetryReceiver
     * PURPOSE : Receives raw packets from the aircraft. The TCP implementation is used
     *           currently. A UDP implementation could be added without changing
     *           PacketProcessor (Open/Closed principle).
     */
    public interface ITelemetryReceiver : IDisposable
    {
        event Action<string>? PacketReceived;

        event Action<int>? ConnectionCountChanged;

        int Port { get; }

        //
        // FUNCTION    : Start
        // DESCRIPTION : Starts accepting aircraft connections.
        // PARAMETERS  : none
        // RETURNS     : none
        //
        void Start();

        //
        // FUNCTION    : Stop
        // DESCRIPTION : Stops listening and closes every connection.
        // PARAMETERS  : none
        // RETURNS     : none
        //
        void Stop();
    }

    /*
     * NAME    : TelemetryListener
     * PURPOSE : Telemetry socket for the Ground Terminal (REQ-FN-001 and REQ-DCOM-010). One
     *           TCP connection per aircraft is accepted on each network interface. Each
     *           connection is read on a separate task receiving one newline-terminated
     *           packet at a time. Each line is published via PacketReceived as received. A
     *           broken or closed connection only ends the associated task.
     */
    public sealed class TelemetryListener : ITelemetryReceiver
    {
        private readonly object clientLock = new object();
        private readonly List<TcpClient> clients = new List<TcpClient>();
        private TcpListener? listener;
        private CancellationTokenSource? cancellation;

        public event Action<string>? PacketReceived;

        public event Action<int>? ConnectionCountChanged;

        public int Port { get; }

        //
        // FUNCTION    : TelemetryListener
        // DESCRIPTION : Creates a listener for the given port.
        // PARAMETERS  : int port : the telemetry port (5000 by default)
        // RETURNS     : none
        //
        public TelemetryListener(int port)
        {
            Port = port;
        }

        //
        // FUNCTION    : Start
        // DESCRIPTION : Binds the port and begins the accept loop. Throws a SocketException
        //               if the port is in use.
        // PARAMETERS  : none
        // RETURNS     : none
        //
        public void Start()
        {
            if (listener != null)
            {
                return;
            }

            cancellation = new CancellationTokenSource();
            listener = new TcpListener(IPAddress.Any, Port);
            listener.Start();
            _ = AcceptLoopAsync(listener, cancellation.Token);
        }

        //
        // FUNCTION    : Stop
        // DESCRIPTION : Ends the accept loop and closes all aircraft connections.
        // PARAMETERS  : none
        // RETURNS     : none
        //
        public void Stop()
        {
            if (cancellation != null)
            {
                cancellation.Cancel();
            }
            if (listener != null)
            {
                listener.Stop();
            }
            listener = null;

            lock (clientLock)
            {
                foreach (TcpClient client in clients)
                {
                    client.Dispose();
                }

                clients.Clear();
            }

            if (cancellation != null)
            {
                cancellation.Dispose();
            }
            cancellation = null;
        }

        //
        // FUNCTION    : Dispose
        // DESCRIPTION : Stops the listener.
        // PARAMETERS  : none
        // RETURNS     : none
        //
        public void Dispose()
        {
            Stop();
        }

        //
        // FUNCTION    : AcceptLoopAsync
        // DESCRIPTION : Accepts aircraft connections until the listener stops.
        // PARAMETERS  : TcpListener activeListener          : the bound listener
        //               CancellationToken cancellationToken : stops the loop
        // RETURNS     : Task : completes when the listener stops
        //
        private async Task AcceptLoopAsync(TcpListener activeListener, CancellationToken cancellationToken)
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                TcpClient client;

                try
                {
                    client = await activeListener.AcceptTcpClientAsync(cancellationToken).ConfigureAwait(false);
                }
                catch (Exception ex) when (ex is OperationCanceledException
                    || ex is ObjectDisposedException
                    || ex is SocketException)
                {
                    break;
                }

                _ = HandleClientAsync(client, cancellationToken);
            }
        }

        //
        // FUNCTION    : HandleClientAsync
        // DESCRIPTION : Reads packets from one aircraft until the connection is closed.
        // PARAMETERS  : TcpClient client                    : the aircraft connection
        //               CancellationToken cancellationToken : stops reading
        // RETURNS     : Task : completes when the connection ends
        //
        private async Task HandleClientAsync(TcpClient client, CancellationToken cancellationToken)
        {
            AddClient(client);

            try
            {
                using (NetworkStream stream = client.GetStream())
                using (StreamReader reader = new StreamReader(stream, Encoding.UTF8))
                {
                    while (!cancellationToken.IsCancellationRequested)
                    {
                        string? line = await reader.ReadLineAsync(cancellationToken).ConfigureAwait(false);

                        if (line == null)
                        {
                            break;
                        }

                        if (line.Length > 0)
                        {
                            if (PacketReceived != null)
                            {
                                PacketReceived.Invoke(line);
                            }
                        }
                    }
                }
            }
            catch (Exception ex) when (ex is IOException
                || ex is SocketException
                || ex is ObjectDisposedException
                || ex is OperationCanceledException)
            {
                // the aircraft disconnected or the terminal is closing
            }
            finally
            {
                RemoveClient(client);
            }
        }

        //
        // FUNCTION    : AddClient
        // DESCRIPTION : Records a new connection and reports the new connection count.
        // PARAMETERS  : TcpClient client : the aircraft connection
        // RETURNS     : none
        //
        private void AddClient(TcpClient client)
        {
            int count = 0;

            lock (clientLock)
            {
                clients.Add(client);
                count = clients.Count;
            }

            if (ConnectionCountChanged != null)
            {
                ConnectionCountChanged.Invoke(count);
            }
        }

        //
        // FUNCTION    : RemoveClient
        // DESCRIPTION : Closes a connection and reports the new connection count.
        // PARAMETERS  : TcpClient client : the aircraft connection
        // RETURNS     : none
        //
        private void RemoveClient(TcpClient client)
        {
            int count = 0;
            bool wasRemoved = false;

            lock (clientLock)
            {
                wasRemoved = clients.Remove(client);
                count = clients.Count;
            }

            client.Dispose();

            if (wasRemoved)
            {
                if (ConnectionCountChanged != null)
                {
                    ConnectionCountChanged.Invoke(count);
                }
            }
        }
    }
}
