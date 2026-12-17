//
// FILE          : StorageQueue.cs
// PROJECT       : SENG3020 - FDMS Term Project (Milestone 2)
// PROGRAMMER    : Juan Felipe Montero Cortes, Kevin Napoles Paneque, Halvin Silva Mayes
// FIRST VERSION : 2026-12-05
//

using System.Collections.Concurrent;
using System.IO;
using FDMS.GroundTerminal.Models;

namespace FDMS.GroundTerminal.Data
{
    /*
     * NAME    : StorageKind
     * PURPOSE : What is written by a storage job. Either valid telemetry or an error
     *           packet.
     */
    public enum StorageKind
    {
        Telemetry,
        ErrorPacket
    }

    /*
     * NAME    : StorageQueue
     * PURPOSE : Writes to the database on a background thread in the order that packets are
     *           received. This means that even if the database is unavailable (DB-03) or
     *           too slow no packets will be dropped from being displayed live. Any failed
     *           write is reported via StorageFailed and written to the failed_inserts.log
     *           file adjacent to the Ground Terminal .exe. The queue will continue to write
     *           packets and the first successful write will trigger a StorageRestored
     *           event.
     */
    public sealed class StorageQueue : IDisposable
    {
        private readonly BlockingCollection<StorageJob> jobs = new BlockingCollection<StorageJob>();
        private readonly Task worker;
        private readonly string failureLogPath;
        private bool isFailing = false;

        public event Action<StorageKind>? Stored;

        public event Action<string>? StorageFailed;

        public event Action? StorageRestored;

        //
        // FUNCTION    : StorageQueue
        // DESCRIPTION : Creates the queue and starts the background writer.
        // PARAMETERS  : string failureLogPath : file that receives one line per failed insert
        // RETURNS     : none
        //
        public StorageQueue(string failureLogPath)
        {
            if (failureLogPath == null)
            {
                throw new ArgumentNullException(nameof(failureLogPath));
            }

            this.failureLogPath = failureLogPath;
            worker = Task.Factory.StartNew(
                ProcessJobs,
                CancellationToken.None,
                TaskCreationOptions.LongRunning,
                TaskScheduler.Default);
        }

        //
        // FUNCTION    : Enqueue
        // DESCRIPTION : Adds a write operation to the queue. This is ignored after a call
        //               to Dispose.
        // PARAMETERS  : StorageKind kind    : what the job stores
        //               string description  : what is stored, written to the log on failure
        //               Action write        : the database write to run
        // RETURNS     : none
        //
        public void Enqueue(StorageKind kind, string description, Action write)
        {
            if (!jobs.IsAddingCompleted)
            {
                jobs.TryAdd(new StorageJob(kind, description, write));
            }
        }

        //
        // FUNCTION    : Dispose
        // DESCRIPTION : Prevents new writes from being added to the queue and allows for
        //               any writes that are already in the queue to be completed.
        // PARAMETERS  : none
        // RETURNS     : none
        //
        public void Dispose()
        {
            const int kShutdownWaitMilliseconds = 5000;

            jobs.CompleteAdding();
            worker.Wait(kShutdownWaitMilliseconds);
            jobs.Dispose();
        }

        //
        // FUNCTION    : ProcessJobs
        // DESCRIPTION : Background loop. Performs each write and reports its result.
        // PARAMETERS  : none
        // RETURNS     : none
        //
        private void ProcessJobs()
        {
            foreach (StorageJob job in jobs.GetConsumingEnumerable())
            {
                try
                {
                    job.Write();

                    if (isFailing)
                    {
                        isFailing = false;
                        if (StorageRestored != null)
                        {
                            StorageRestored.Invoke();
                        }
                    }

                    if (Stored != null)
                    {
                        Stored.Invoke(job.Kind);
                    }
                }
                catch (Exception ex)
                {
                    // any database error is logged and reported; the receiver keeps running
                    isFailing = true;
                    LogFailure(job, ex.Message);
                    if (StorageFailed != null)
                    {
                        StorageFailed.Invoke(ex.Message);
                    }
                }
            }
        }

        //
        // FUNCTION    : LogFailure
        // DESCRIPTION : Appends an entry to the failure log for a failed write. Includes
        //               the time, the type of data, the data that was written and the
        //               error.
        // PARAMETERS  : StorageJob job    : the job that failed
        //               string errorText  : the database error message
        // RETURNS     : none
        //
        private void LogFailure(StorageJob job, string errorText)
        {
            string line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} | {job.Kind} | {job.Description} | {errorText}";

            try
            {
                File.AppendAllText(failureLogPath, line + Environment.NewLine);
            }
            catch (IOException)
            {
                // the status bar still shows the error if the log cannot be written
            }
            catch (UnauthorizedAccessException)
            {
                // same as above
            }
        }

        /*
         * NAME    : StorageJob
         * PURPOSE : One queued write operation. Includes the type of write, a short
         *           description of the data for the failure log and the write to be
         *           performed.
         */
        private sealed class StorageJob
        {
            public StorageKind Kind { get; }

            public string Description { get; }

            public Action Write { get; }

            //
            // FUNCTION    : StorageJob
            // DESCRIPTION : Creates the job and stores every value.
            // PARAMETERS  : StorageKind kind   : what the job stores
            //               string description : what is stored, for the log
            //               Action write       : the database write to run
            // RETURNS     : none
            //
            public StorageJob(StorageKind kind, string description, Action write)
            {
                Kind = kind;
                Description = description;
                Write = write;
            }
        }
    }

    /*
     * NAME    : QueuedTelemetryRepository
     * PURPOSE : Decorator that forwards Store operations through the StorageQueue but
     *           forwards searches directly to the underlying repository.
     */
    public sealed class QueuedTelemetryRepository : ITelemetryRepository
    {
        private readonly ITelemetryRepository inner;
        private readonly StorageQueue queue;

        //
        // FUNCTION    : QueuedTelemetryRepository
        // DESCRIPTION : Wraps a repository with the storage queue.
        // PARAMETERS  : ITelemetryRepository inner : the real repository
        //               StorageQueue queue         : the background writer
        // RETURNS     : none
        //
        public QueuedTelemetryRepository(ITelemetryRepository inner, StorageQueue queue)
        {
            if (inner == null)
            {
                throw new ArgumentNullException(nameof(inner));
            }

            this.inner = inner;
            if (queue == null)
            {
                throw new ArgumentNullException(nameof(queue));
            }

            this.queue = queue;
        }

        //
        // FUNCTION    : Store
        // DESCRIPTION : Queues a record to be written to the database on a background
        //               thread.
        // PARAMETERS  : TelemetryRecord record : the record to store
        // RETURNS     : none
        //
        public void Store(TelemetryRecord record)
        {
            string description = $"{record.TailNumber} seq {record.Sequence}";

            // the lambda is the work the background thread will run later;
            // it remembers which record to store
            queue.Enqueue(StorageKind.Telemetry, description, () =>
            {
                inner.Store(record);
            });
        }

        //
        // FUNCTION    : SearchAsync
        // DESCRIPTION : Runs the search on the real repository.
        // PARAMETERS  : string tailNumber    : the aircraft tail number
        //               DateTime from        : first aircraft time included
        //               DateTime to          : last aircraft time included
        //               CancellationToken cancellationToken : cancels the query
        // RETURNS     : Task<IReadOnlyList<TelemetryRecord>> : the rows found
        //
        public Task<IReadOnlyList<TelemetryRecord>> SearchAsync(
            string tailNumber,
            DateTime from,
            DateTime to,
            CancellationToken cancellationToken)
        {
            return inner.SearchAsync(tailNumber, from, to, cancellationToken);
        }
    }

    /*
     * NAME    : QueuedErrorPacketRepository
     * PURPOSE : Decorator that forwards error packet writes through the StorageQueue.
     */
    public sealed class QueuedErrorPacketRepository : IErrorPacketRepository
    {
        private readonly IErrorPacketRepository inner;
        private readonly StorageQueue queue;

        //
        // FUNCTION    : QueuedErrorPacketRepository
        // DESCRIPTION : Wraps a repository with the storage queue.
        // PARAMETERS  : IErrorPacketRepository inner : the real repository
        //               StorageQueue queue           : the background writer
        // RETURNS     : none
        //
        public QueuedErrorPacketRepository(IErrorPacketRepository inner, StorageQueue queue)
        {
            if (inner == null)
            {
                throw new ArgumentNullException(nameof(inner));
            }

            this.inner = inner;
            if (queue == null)
            {
                throw new ArgumentNullException(nameof(queue));
            }

            this.queue = queue;
        }

        //
        // FUNCTION    : Store
        // DESCRIPTION : Queues a raw packet to be written to the database on a background
        //               thread.
        // PARAMETERS  : string rawPacket : the packet as received
        // RETURNS     : none
        //
        public void Store(string rawPacket)
        {
            // the lambda is the work the background thread will run later;
            // it remembers which packet to store
            queue.Enqueue(StorageKind.ErrorPacket, rawPacket, () =>
            {
                inner.Store(rawPacket);
            });
        }
    }
}
