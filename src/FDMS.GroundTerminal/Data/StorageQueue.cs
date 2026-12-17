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
     *           too slow no packets will be dropped from being displayed live. A failed
     *           write is reported via StorageFailed and tried again after a short wait, so
     *           a write that fails when the connection drops is stored once the database
     *           is back (issue #2). Only a write that fails every attempt is written to the
     *           failed_inserts.log file adjacent to the Ground Terminal .exe. The first
     *           successful write after a failure will trigger a StorageRestored event.
     */
    public sealed class StorageQueue : IDisposable
    {
        public const int kDefaultMaxAttempts = 5;
        public const int kDefaultRetryDelayMilliseconds = 5000;

        private readonly BlockingCollection<StorageJob> jobs = new BlockingCollection<StorageJob>();
        private readonly Task worker;
        private readonly string failureLogPath;
        private readonly int maxAttempts;
        private readonly TimeSpan retryDelay;
        private bool isFailing = false;
        private volatile bool isClosing = false;

        public event Action<StorageKind>? Stored;

        public event Action<string>? StorageFailed;

        public event Action? StorageRestored;

        //
        // FUNCTION    : StorageQueue
        // DESCRIPTION : Creates the queue with the default number of attempts and wait
        //               between attempts, and starts the background writer.
        // PARAMETERS  : string failureLogPath : file that receives one line per failed insert
        // RETURNS     : none
        //
        public StorageQueue(string failureLogPath)
            : this(failureLogPath, kDefaultMaxAttempts, TimeSpan.FromMilliseconds(kDefaultRetryDelayMilliseconds))
        {
        }

        //
        // FUNCTION    : StorageQueue
        // DESCRIPTION : Creates the queue and starts the background writer. The unit tests
        //               use this constructor with a short wait between attempts.
        // PARAMETERS  : string failureLogPath : file that receives one line per failed insert
        //               int maxAttempts       : how many times a write is tried before it
        //                                       is logged as failed
        //               TimeSpan retryDelay   : wait between two attempts of the same write
        // RETURNS     : none
        //
        public StorageQueue(string failureLogPath, int maxAttempts, TimeSpan retryDelay)
        {
            if (failureLogPath == null)
            {
                throw new ArgumentNullException(nameof(failureLogPath));
            }

            if (maxAttempts < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(maxAttempts));
            }

            this.failureLogPath = failureLogPath;
            this.maxAttempts = maxAttempts;
            this.retryDelay = retryDelay;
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

            isClosing = true;
            jobs.CompleteAdding();
            worker.Wait(kShutdownWaitMilliseconds);
            jobs.Dispose();
        }

        //
        // FUNCTION    : ProcessJobs
        // DESCRIPTION : Background loop. Performs each write, in the order received, and
        //               reports its result.
        // PARAMETERS  : none
        // RETURNS     : none
        //
        private void ProcessJobs()
        {
            foreach (StorageJob job in jobs.GetConsumingEnumerable())
            {
                WriteWithRetry(job);
            }
        }

        //
        // FUNCTION    : WriteWithRetry
        // DESCRIPTION : Tries one write up to maxAttempts times, waiting retryDelay between
        //               attempts. Every failed attempt is reported. The write is only
        //               logged to failed_inserts.log when the last attempt also fails, or
        //               when the Ground Terminal is closing and cannot wait any longer.
        // PARAMETERS  : StorageJob job : the write to perform
        // RETURNS     : none
        //
        private void WriteWithRetry(StorageJob job)
        {
            int attempt = 1;
            bool isDone = false;

            while (!isDone)
            {
                try
                {
                    job.Write();
                    ReportStored(job);
                    isDone = true;
                }
                catch (Exception ex)
                {
                    // any database error is reported; the receiver keeps running
                    isFailing = true;
                    if (StorageFailed != null)
                    {
                        StorageFailed.Invoke(ex.Message);
                    }

                    bool isLastAttempt = attempt >= maxAttempts;
                    if (isLastAttempt || isClosing)
                    {
                        LogFailure(job, ex.Message);
                        isDone = true;
                    }
                    else
                    {
                        attempt = attempt + 1;
                        Thread.Sleep(retryDelay);
                    }
                }
            }
        }

        //
        // FUNCTION    : ReportStored
        // DESCRIPTION : Raises StorageRestored if the previous write had failed, then
        //               raises Stored for the job that was just written.
        // PARAMETERS  : StorageJob job : the job that was written
        // RETURNS     : none
        //
        private void ReportStored(StorageJob job)
        {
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
