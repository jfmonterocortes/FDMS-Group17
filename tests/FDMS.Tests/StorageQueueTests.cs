//
// FILE          : StorageQueueTests.cs
// PROJECT       : SENG3020 - FDMS Term Project (Milestone 3)
// PROGRAMMER    : Juan Felipe Montero Cortes, Kevin Napoles Paneque, Halvin Silva Mayes
// FIRST VERSION : 2026-12-17
//

using System.IO;
using FDMS.GroundTerminal.Data;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FDMS.Tests
{
    /*
     * NAME    : StorageQueueTests
     * PURPOSE : Issue #2 (found in DB-03): a write that fails while the database connection
     *           is down is tried again, so the packet is stored once the database is back.
     *           A write that fails every attempt is written to the failure log.
     */
    [TestClass]
    public sealed class StorageQueueTests
    {
        private const int kMaxAttempts = 3;
        private static readonly TimeSpan kShortRetryDelay = TimeSpan.FromMilliseconds(20);
        private static readonly TimeSpan kWaitLimit = TimeSpan.FromSeconds(5);

        private readonly string logPath;
        private int attemptCount = 0;
        private int storedCount = 0;
        private int failedCount = 0;

        //
        // FUNCTION    : StorageQueueTests
        // DESCRIPTION : Picks a new failure log file for each test. MSTest creates a new
        //               test object for each test method.
        // PARAMETERS  : none
        // RETURNS     : none
        //
        public StorageQueueTests()
        {
            logPath = Path.Combine(Path.GetTempPath(), "fdms_failed_" + Guid.NewGuid().ToString("N") + ".log");
        }

        //
        // FUNCTION    : Write_FailsOnceThenWorks_IsStoredAndNotLogged
        // DESCRIPTION : The first attempt fails (connection lost) and the second works. The
        //               packet is stored once and nothing is written to the failure log.
        // PARAMETERS  : none
        // RETURNS     : none
        //
        [TestMethod]
        public void Write_FailsOnceThenWorks_IsStoredAndNotLogged()
        {
            using (StorageQueue queue = CreateQueue())
            {
                queue.Enqueue(StorageKind.Telemetry, "C-FGAX seq 26", FailFirstAttempt);
                SpinWait.SpinUntil(IsStored, kWaitLimit);
            }

            Assert.AreEqual(2, attemptCount);
            Assert.AreEqual(1, storedCount);
            Assert.AreEqual(1, failedCount);
            Assert.IsFalse(File.Exists(logPath));
        }

        //
        // FUNCTION    : Write_AlwaysFails_IsLoggedAfterLastAttempt
        // DESCRIPTION : Every attempt fails. The write is tried kMaxAttempts times, never
        //               reported as stored, and written once to the failure log.
        // PARAMETERS  : none
        // RETURNS     : none
        //
        [TestMethod]
        public void Write_AlwaysFails_IsLoggedAfterLastAttempt()
        {
            using (StorageQueue queue = CreateQueue())
            {
                queue.Enqueue(StorageKind.Telemetry, "C-FGAX seq 26", AlwaysFail);
                SpinWait.SpinUntil(IsLogged, kWaitLimit);
            }

            Assert.AreEqual(kMaxAttempts, attemptCount);
            Assert.AreEqual(0, storedCount);
            Assert.AreEqual(1, File.ReadAllLines(logPath).Length);
            File.Delete(logPath);
        }

        //
        // FUNCTION    : CreateQueue
        // DESCRIPTION : Creates a queue with a short wait between attempts and counts its
        //               Stored and StorageFailed events.
        // PARAMETERS  : none
        // RETURNS     : StorageQueue : the new queue
        //
        private StorageQueue CreateQueue()
        {
            StorageQueue queue = new StorageQueue(logPath, kMaxAttempts, kShortRetryDelay);
            queue.Stored += OnStored;
            queue.StorageFailed += OnStorageFailed;
            return queue;
        }

        //
        // FUNCTION    : IsStored
        // DESCRIPTION : Tells the test when the queue has reported the write as stored.
        // PARAMETERS  : none
        // RETURNS     : bool : true once a Stored event was raised
        //
        private bool IsStored()
        {
            return Volatile.Read(ref storedCount) > 0;
        }

        //
        // FUNCTION    : IsLogged
        // DESCRIPTION : Tells the test when the queue has written the failure log.
        // PARAMETERS  : none
        // RETURNS     : bool : true once the failure log file exists
        //
        private bool IsLogged()
        {
            return File.Exists(logPath);
        }

        //
        // FUNCTION    : FailFirstAttempt
        // DESCRIPTION : Fake database write that throws on the first call only.
        // PARAMETERS  : none
        // RETURNS     : none
        //
        private void FailFirstAttempt()
        {
            attemptCount = attemptCount + 1;
            if (attemptCount == 1)
            {
                throw new InvalidOperationException("A transport-level error has occurred.");
            }
        }

        //
        // FUNCTION    : AlwaysFail
        // DESCRIPTION : Fake database write that always throws.
        // PARAMETERS  : none
        // RETURNS     : none
        //
        private void AlwaysFail()
        {
            attemptCount = attemptCount + 1;
            throw new InvalidOperationException("A transport-level error has occurred.");
        }

        //
        // FUNCTION    : OnStored
        // DESCRIPTION : Counts the Stored events.
        // PARAMETERS  : StorageKind kind : what was stored
        // RETURNS     : none
        //
        private void OnStored(StorageKind kind)
        {
            storedCount = storedCount + 1;
        }

        //
        // FUNCTION    : OnStorageFailed
        // DESCRIPTION : Counts the StorageFailed events.
        // PARAMETERS  : string errorText : the database error message
        // RETURNS     : none
        //
        private void OnStorageFailed(string errorText)
        {
            failedCount = failedCount + 1;
        }
    }
}
