//
// FILE          : TelemetryFeed.cs
// PROJECT       : SENG3020 - FDMS Term Project (Milestone 2)
// PROGRAMMER    : Juan Felipe Montero Cortes, Kevin Napoles Paneque, Halvin Silva Mayes
// FIRST VERSION : 2026-12-05
//

using FDMS.GroundTerminal.Models;

namespace FDMS.GroundTerminal.Services
{
    /*
     * NAME    : ITelemetryFeed
     * PURPOSE : Observer to valid telemetry. Each valid packet is published from
     *           PacketProcessor. MainViewModel subscribes while in real-time mode and
     *           unsubscribes when not in real-time.
     */
    public interface ITelemetryFeed
    {
        //
        // FUNCTION    : Subscribe
        // DESCRIPTION : Adds an observer to receive all published records.
        // PARAMETERS  : Action<TelemetryRecord> observer : called for each record
        // RETURNS     : none
        //
        void Subscribe(Action<TelemetryRecord> observer);

        //
        // FUNCTION    : Unsubscribe
        // DESCRIPTION : Removes an observer.
        // PARAMETERS  : Action<TelemetryRecord> observer : the observer to remove
        // RETURNS     : none
        //
        void Unsubscribe(Action<TelemetryRecord> observer);

        //
        // FUNCTION    : Publish
        // DESCRIPTION : Sends a record to every current observer.
        // PARAMETERS  : TelemetryRecord record : the valid record
        // RETURNS     : none
        //
        void Publish(TelemetryRecord record);
    }

    /*
     * NAME    : TelemetryFeed
     * PURPOSE : Provides a thread-safe ITelemetryFeed. Records are published from socket
     *           threads so the list of observers must be protected by a lock and a copy
     *           made before access.
     */
    public sealed class TelemetryFeed : ITelemetryFeed
    {
        private readonly object observerLock = new object();
        private readonly List<Action<TelemetryRecord>> observers = new List<Action<TelemetryRecord>>();

        //
        // FUNCTION    : Subscribe
        // DESCRIPTION : Adds an observer if not already observing.
        // PARAMETERS  : Action<TelemetryRecord> observer : called for each record
        // RETURNS     : none
        //
        public void Subscribe(Action<TelemetryRecord> observer)
        {
            lock (observerLock)
            {
                if (!observers.Contains(observer))
                {
                    observers.Add(observer);
                }
            }
        }

        //
        // FUNCTION    : Unsubscribe
        // DESCRIPTION : Removes an observer.
        // PARAMETERS  : Action<TelemetryRecord> observer : the observer to remove
        // RETURNS     : none
        //
        public void Unsubscribe(Action<TelemetryRecord> observer)
        {
            lock (observerLock)
            {
                observers.Remove(observer);
            }
        }

        //
        // FUNCTION    : Publish
        // DESCRIPTION : Calls every observer with the record.
        // PARAMETERS  : TelemetryRecord record : the valid record
        // RETURNS     : none
        //
        public void Publish(TelemetryRecord record)
        {
            Action<TelemetryRecord>[] current;

            lock (observerLock)
            {
                current = observers.ToArray();
            }

            foreach (Action<TelemetryRecord> observer in current)
            {
                observer(record);
            }
        }
    }
}
