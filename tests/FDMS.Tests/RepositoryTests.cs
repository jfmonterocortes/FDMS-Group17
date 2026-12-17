//
// FILE          : RepositoryTests.cs
// PROJECT       : SENG3020 - FDMS Term Project (Milestone 2)
// PROGRAMMER    : Juan Felipe Montero Cortes, Kevin Napoles Paneque, Halvin Silva Mayes
// FIRST VERSION : 2026-12-05
//

using FDMS.GroundTerminal.Data;
using FDMS.GroundTerminal.Models;
using Microsoft.Data.SqlClient;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FDMS.Tests
{
    /*
     * NAME    : TestDatabase
     * PURPOSE : Access to the test database for the integration tests of the repository
     *           (DB-01 and DB-02). The database connection string is read from the
     *           FDMS_TEST_CONNECTION environment variable. If this is not set then tests
     *           are reported as Inconclusive rather than failing. WARNING: the tests empty
     *           the FDMS tables. Do not point the environment variable to a database with
     *           data in it.
     */
    internal static class TestDatabase
    {
        public const string kConnectionVariable = "FDMS_TEST_CONNECTION";

        private const string kResetSql =
            "DELETE FROM dbo.ErrorPacket; DELETE FROM dbo.AttitudeParameters; " +
            "DELETE FROM dbo.GForceParameters; DELETE FROM dbo.Aircraft;";

        //
        // FUNCTION    : CreateFactoryOrSkip
        // DESCRIPTION : Returns a connection factory or marks the test as Inconclusive.
        // PARAMETERS  : none
        // RETURNS     : SqlConnectionFactory : the factory for the test database
        //
        public static SqlConnectionFactory CreateFactoryOrSkip()
        {
            string? connectionString = Environment.GetEnvironmentVariable(kConnectionVariable);

            if (string.IsNullOrWhiteSpace(connectionString))
            {
                Assert.Inconclusive($"Set {kConnectionVariable} to run the database tests.");
            }

            return new SqlConnectionFactory(connectionString);
        }

        //
        // FUNCTION    : Reset
        // DESCRIPTION : Deletes every row from the FDMS tables.
        // PARAMETERS  : IConnectionFactory factory : the test database
        // RETURNS     : none
        //
        public static void Reset(IConnectionFactory factory)
        {
            ExecuteNonQuery(factory, kResetSql);
        }

        //
        // FUNCTION    : Scalar
        // DESCRIPTION : Runs a query that returns one value.
        // PARAMETERS  : IConnectionFactory factory : the test database
        //               string sql                 : the query
        // RETURNS     : object? : the first column of the first row
        //
        public static object? Scalar(IConnectionFactory factory, string sql)
        {
            using (SqlConnection connection = factory.CreateConnection())
            {
                connection.Open();

                using (SqlCommand command = new SqlCommand(sql, connection))
                {
                    return command.ExecuteScalar();
                }
            }
        }

        //
        // FUNCTION    : ExecuteNonQuery
        // DESCRIPTION : Runs a statement that returns no rows.
        // PARAMETERS  : IConnectionFactory factory : the test database
        //               string sql                 : the statement
        // RETURNS     : none
        //
        private static void ExecuteNonQuery(IConnectionFactory factory, string sql)
        {
            using (SqlConnection connection = factory.CreateConnection())
            {
                connection.Open();

                using (SqlCommand command = new SqlCommand(sql, connection))
                {
                    command.ExecuteNonQuery();
                }
            }
        }
    }

    /*
     * NAME    : TelemetryRepositoryTests
     * PURPOSE : DB-01: valid telemetry is stored with the tail number and the local time of
     *           insertion. Invalid packets are stored as received.
     */
    [TestClass]
    [DoNotParallelize]
    public sealed class TelemetryRepositoryTests
    {
        //
        // FUNCTION    : Store_TenRecords_CreatesRowsInBothTables
        // DESCRIPTION : Ten records provide 10 G-Force rows, 10 Attitude rows, one Aircraft
        //               row and a StoredAt value within the run time of the test.
        // PARAMETERS  : none
        // RETURNS     : none
        //
        [TestMethod]
        public void Store_TenRecords_CreatesRowsInBothTables()
        {
            SqlConnectionFactory factory = TestDatabase.CreateFactoryOrSkip();
            TestDatabase.Reset(factory);
            TelemetryRepository repository = new TelemetryRepository(factory);
            DateTime start = DateTime.Now.AddSeconds(-1);

            for (int i = 1; i <= 10; i++)
            {
                repository.Store(TestRecords.Create("C-SHORT", i));
            }

            DateTime end = DateTime.Now.AddSeconds(1);

            Assert.AreEqual(10, Convert.ToInt32(TestDatabase.Scalar(factory, "SELECT COUNT(*) FROM dbo.GForceParameters")));
            Assert.AreEqual(10, Convert.ToInt32(TestDatabase.Scalar(factory, "SELECT COUNT(*) FROM dbo.AttitudeParameters")));
            Assert.AreEqual(1, Convert.ToInt32(TestDatabase.Scalar(factory, "SELECT COUNT(*) FROM dbo.Aircraft")));

            object? firstValue = TestDatabase.Scalar(factory, "SELECT MIN(StoredAt) FROM dbo.AttitudeParameters");
            object? lastValue = TestDatabase.Scalar(factory, "SELECT MAX(StoredAt) FROM dbo.GForceParameters");
            DateTime firstStored = Convert.ToDateTime(firstValue);
            DateTime lastStored = Convert.ToDateTime(lastValue);
            Assert.IsTrue(firstStored >= start && lastStored <= end, "StoredAt must be local time of storage");
        }
    }

    /*
     * NAME    : TelemetryRepositorySearchTests
     * PURPOSE : DB-02: search by date range and tail number including the SQL injection
     *           case C-O'NEIL.
     */
    [TestClass]
    [DoNotParallelize]
    public sealed class TelemetryRepositorySearchTests
    {
        private SqlConnectionFactory? factory;
        private TelemetryRepository? repository;

        //
        // FUNCTION    : SetUp
        // DESCRIPTION : Seeds ten C-SHORT records dated 2025-07-08.
        // PARAMETERS  : none
        // RETURNS     : none
        //
        [TestInitialize]
        public void SetUp()
        {
            factory = TestDatabase.CreateFactoryOrSkip();
            TestDatabase.Reset(factory);
            repository = new TelemetryRepository(factory);

            for (int i = 10; i >= 1; i--)
            {
                repository.Store(TestRecords.Create("C-SHORT", i));
            }
        }

        //
        // FUNCTION    : GetRepository
        // DESCRIPTION : Returns the repository created in SetUp.
        // PARAMETERS  : none
        // RETURNS     : TelemetryRepository : the repository under test
        //
        private TelemetryRepository GetRepository()
        {
            if (repository == null)
            {
                throw new InvalidOperationException("SetUp did not create the repository.");
            }

            return repository;
        }

        //
        // FUNCTION    : GetFactory
        // DESCRIPTION : Returns the connection factory created in SetUp.
        // PARAMETERS  : none
        // RETURNS     : SqlConnectionFactory : the test database factory
        //
        private SqlConnectionFactory GetFactory()
        {
            if (factory == null)
            {
                throw new InvalidOperationException("SetUp did not create the factory.");
            }

            return factory;
        }

        //
        // FUNCTION    : Search_SameDay_ReturnsTenRowsInOrder
        // DESCRIPTION : 2025-07-08 00:00 to 23:59 provides 10 rows ordered by sequence
        //               number.
        // PARAMETERS  : none
        // RETURNS     : Task : the asynchronous test
        //
        [TestMethod]
        public async Task Search_SameDay_ReturnsTenRowsInOrder()
        {
            IReadOnlyList<TelemetryRecord> rows = await GetRepository().SearchAsync(
                "C-SHORT", new DateTime(2025, 7, 8, 0, 0, 0), new DateTime(2025, 7, 8, 23, 59, 0), CancellationToken.None);

            Assert.AreEqual(10, rows.Count);

            for (int i = 0; i < rows.Count; i++)
            {
                long expectedSequence = i + 1;
                Assert.AreEqual(expectedSequence, rows[i].Sequence);
            }

            Assert.IsNotNull(rows[0].StoredAt);
        }

        //
        // FUNCTION    : Search_OtherDayOrTail_ReturnsNothing
        // DESCRIPTION : 2025-07-09 and C-XXXX provides no rows with no exception.
        // PARAMETERS  : none
        // RETURNS     : Task : the asynchronous test
        //
        [TestMethod]
        public async Task Search_OtherDayOrTail_ReturnsNothing()
        {
            IReadOnlyList<TelemetryRecord> nextDay = await GetRepository().SearchAsync(
                "C-SHORT", new DateTime(2025, 7, 9, 0, 0, 0), new DateTime(2025, 7, 9, 23, 59, 0), CancellationToken.None);
            IReadOnlyList<TelemetryRecord> unknownTail = await GetRepository().SearchAsync(
                "C-XXXX", new DateTime(2025, 7, 8, 0, 0, 0), new DateTime(2025, 7, 8, 23, 59, 0), CancellationToken.None);

            Assert.AreEqual(0, nextDay.Count);
            Assert.AreEqual(0, unknownTail.Count);
        }

        //
        // FUNCTION    : Search_QuoteInTail_IsTreatedAsData
        // DESCRIPTION : C-O'NEIL provides no rows and leaves all seeded rows as-is.
        // PARAMETERS  : none
        // RETURNS     : Task : the asynchronous test
        //
        [TestMethod]
        public async Task Search_QuoteInTail_IsTreatedAsData()
        {
            IReadOnlyList<TelemetryRecord> rows = await GetRepository().SearchAsync(
                "C-O'NEIL", new DateTime(2025, 7, 8, 0, 0, 0), new DateTime(2025, 7, 8, 23, 59, 0), CancellationToken.None);

            Assert.AreEqual(0, rows.Count);
            object? rowCount = TestDatabase.Scalar(GetFactory(), "SELECT COUNT(*) FROM dbo.GForceParameters");
            Assert.AreEqual(10, Convert.ToInt32(rowCount));
        }
    }
}
