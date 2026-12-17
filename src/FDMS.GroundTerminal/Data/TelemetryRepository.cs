//
// FILE          : TelemetryRepository.cs
// PROJECT       : SENG3020 - FDMS Term Project (Milestone 2)
// PROGRAMMER    : Juan Felipe Montero Cortes, Kevin Napoles Paneque, Halvin Silva Mayes
// FIRST VERSION : 2026-12-05
//

using System.Data;
using FDMS.GroundTerminal.Models;
using Microsoft.Data.SqlClient;

namespace FDMS.GroundTerminal.Data
{
    /*
     * NAME    : TelemetryRepository
     * PURPOSE : SQL Server implementation of ITelemetryRepository (REQ-DB-020 to
     *           REQ-DB-040, REQ-FN-050). For each telemetry record added the aircraft (tail
     *           number as key) is inserted if it is new. The G-Force row and Attitude row
     *           are then inserted in a transaction so that a record will not be partly
     *           stored. StoredAt is the local time of the insertion. All values are passed
     *           as parameters and not concatenated into the SQL statement to avoid SQL
     *           injection.
     */
    public sealed class TelemetryRepository : ITelemetryRepository
    {
        private const int kTailNumberLength = 10;
        private const int kMinuteIncluded = 1;

        private const string kInsertAircraftSql =
            "IF NOT EXISTS (SELECT 1 FROM dbo.Aircraft WHERE TailNumber = @tailNumber)\n" +
            "    INSERT INTO dbo.Aircraft (TailNumber, FirstSeenAt)\n" +
            "    VALUES (@tailNumber, @storedAt);";

        private const string kInsertGForceSql =
            "INSERT INTO dbo.GForceParameters\n" +
            "    (TailNumber, PacketSequence, TelemetryTime, AccelX, AccelY, AccelZ, Weight, StoredAt)\n" +
            "VALUES\n" +
            "    (@tailNumber, @sequence, @telemetryTime, @accelX, @accelY, @accelZ, @weight, @storedAt);";

        private const string kInsertAttitudeSql =
            "INSERT INTO dbo.AttitudeParameters\n" +
            "    (TailNumber, PacketSequence, TelemetryTime, Altitude, Pitch, Bank, StoredAt)\n" +
            "VALUES\n" +
            "    (@tailNumber, @sequence, @telemetryTime, @altitude, @pitch, @bank, @storedAt);";

        private const string kSearchSql =
            "SELECT gfp.TailNumber, gfp.PacketSequence, gfp.TelemetryTime,\n" +
            "       gfp.AccelX, gfp.AccelY, gfp.AccelZ, gfp.Weight,\n" +
            "       atp.Altitude, atp.Pitch, atp.Bank, gfp.StoredAt\n" +
            "FROM dbo.GForceParameters AS gfp\n" +
            "    INNER JOIN dbo.AttitudeParameters AS atp\n" +
            "        ON atp.TailNumber = gfp.TailNumber\n" +
            "        AND atp.PacketSequence = gfp.PacketSequence\n" +
            "        AND atp.StoredAt = gfp.StoredAt\n" +
            "WHERE gfp.TailNumber = @tailNumber\n" +
            "    AND gfp.TelemetryTime >= @fromTime\n" +
            "    AND gfp.TelemetryTime < @toTimeExclusive\n" +
            "ORDER BY gfp.PacketSequence, gfp.StoredAt;";

        private const int kTailColumn = 0;
        private const int kSequenceColumn = 1;
        private const int kTelemetryTimeColumn = 2;
        private const int kAccelXColumn = 3;
        private const int kAccelYColumn = 4;
        private const int kAccelZColumn = 5;
        private const int kWeightColumn = 6;
        private const int kAltitudeColumn = 7;
        private const int kPitchColumn = 8;
        private const int kBankColumn = 9;
        private const int kStoredAtColumn = 10;

        private readonly IConnectionFactory connectionFactory;

        //
        // FUNCTION    : TelemetryRepository
        // DESCRIPTION : Creates the repository.
        // PARAMETERS  : IConnectionFactory connectionFactory : creates SQL connections
        // RETURNS     : none
        //
        public TelemetryRepository(IConnectionFactory connectionFactory)
        {
            if (connectionFactory == null)
            {
                throw new ArgumentNullException(nameof(connectionFactory));
            }

            this.connectionFactory = connectionFactory;
        }

        //
        // FUNCTION    : Store
        // DESCRIPTION : Inserts the aircraft (if new), G-Force row and Attitude row in a
        //               transaction.
        // PARAMETERS  : TelemetryRecord record : the record to store
        // RETURNS     : none
        //
        public void Store(TelemetryRecord record)
        {
            DateTime storedAt = DateTime.Now;

            using (SqlConnection connection = connectionFactory.CreateConnection())
            {
                connection.Open();

                using (SqlTransaction transaction = connection.BeginTransaction())
                {
                    ExecuteInsert(connection, transaction, kInsertAircraftSql, record, storedAt);
                    ExecuteInsert(connection, transaction, kInsertGForceSql, record, storedAt);
                    ExecuteInsert(connection, transaction, kInsertAttitudeSql, record, storedAt);
                    transaction.Commit();
                }
            }
        }

        //
        // FUNCTION    : SearchAsync
        // DESCRIPTION : Returns the joined G-Force and Attitude rows for a given aircraft
        //               with a time between from and to. The To time is inclusive up to the
        //               end of the minute (23:59 includes 23:59:59).
        // PARAMETERS  : string tailNumber    : the aircraft tail number
        //               DateTime from        : first aircraft time included
        //               DateTime to          : last aircraft time included
        //               CancellationToken cancellationToken : cancels the query
        // RETURNS     : Task<IReadOnlyList<TelemetryRecord>> : the rows, in sequence order
        //
        public async Task<IReadOnlyList<TelemetryRecord>> SearchAsync(
            string tailNumber,
            DateTime from,
            DateTime to,
            CancellationToken cancellationToken)
        {
            List<TelemetryRecord> results = new List<TelemetryRecord>();
            DateTime toExclusive = TruncateToMinute(to).AddMinutes(kMinuteIncluded);

            using (SqlConnection connection = connectionFactory.CreateConnection())
            {
                await connection.OpenAsync(cancellationToken).ConfigureAwait(false);

                using (SqlCommand command = new SqlCommand(kSearchSql, connection))
                {
                    command.Parameters.Add("@tailNumber", SqlDbType.NVarChar, kTailNumberLength).Value = tailNumber;
                    command.Parameters.Add("@fromTime", SqlDbType.DateTime2).Value = from;
                    command.Parameters.Add("@toTimeExclusive", SqlDbType.DateTime2).Value = toExclusive;

                    using (SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
                    {
                        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                        {
                            results.Add(ReadRecord(reader));
                        }
                    }
                }
            }

            return results;
        }

        //
        // FUNCTION    : ExecuteInsert
        // DESCRIPTION : Executes one insert statement with the parameters of the record.
        // PARAMETERS  : SqlConnection connection   : the open connection
        //               SqlTransaction transaction : the running transaction
        //               string sql                 : the statement to run
        //               TelemetryRecord record     : supplies the parameter values
        //               DateTime storedAt          : the local storage time
        // RETURNS     : none
        //
        private static void ExecuteInsert(
            SqlConnection connection,
            SqlTransaction transaction,
            string sql,
            TelemetryRecord record,
            DateTime storedAt)
        {
            using (SqlCommand command = new SqlCommand(sql, connection, transaction))
            {
                command.Parameters.Add("@tailNumber", SqlDbType.NVarChar, kTailNumberLength).Value = record.TailNumber;
                command.Parameters.Add("@sequence", SqlDbType.BigInt).Value = record.Sequence;
                command.Parameters.Add("@telemetryTime", SqlDbType.DateTime2).Value = record.TelemetryTime;
                command.Parameters.Add("@accelX", SqlDbType.Float).Value = record.AccelX;
                command.Parameters.Add("@accelY", SqlDbType.Float).Value = record.AccelY;
                command.Parameters.Add("@accelZ", SqlDbType.Float).Value = record.AccelZ;
                command.Parameters.Add("@weight", SqlDbType.Float).Value = record.Weight;
                command.Parameters.Add("@altitude", SqlDbType.Float).Value = record.Altitude;
                command.Parameters.Add("@pitch", SqlDbType.Float).Value = record.Pitch;
                command.Parameters.Add("@bank", SqlDbType.Float).Value = record.Bank;
                command.Parameters.Add("@storedAt", SqlDbType.DateTime2).Value = storedAt;
                command.ExecuteNonQuery();
            }
        }

        //
        // FUNCTION    : ReadRecord
        // DESCRIPTION : Converts the current search row to a TelemetryRecord.
        // PARAMETERS  : SqlDataReader reader : positioned on a search row
        // RETURNS     : TelemetryRecord : the record
        //
        private static TelemetryRecord ReadRecord(SqlDataReader reader)
        {
            return new TelemetryRecord(
                reader.GetString(kTailColumn),
                reader.GetInt64(kSequenceColumn),
                reader.GetDateTime(kTelemetryTimeColumn),
                reader.GetDouble(kAccelXColumn),
                reader.GetDouble(kAccelYColumn),
                reader.GetDouble(kAccelZColumn),
                reader.GetDouble(kWeightColumn),
                reader.GetDouble(kAltitudeColumn),
                reader.GetDouble(kPitchColumn),
                reader.GetDouble(kBankColumn),
                reader.GetDateTime(kStoredAtColumn));
        }

        //
        // FUNCTION    : TruncateToMinute
        // DESCRIPTION : Removes seconds and fractions from a time.
        // PARAMETERS  : DateTime time : the time to truncate
        // RETURNS     : DateTime : the time at the start of its minute
        //
        private static DateTime TruncateToMinute(DateTime time)
        {
            return new DateTime(time.Year, time.Month, time.Day, time.Hour, time.Minute, 0, time.Kind);
        }
    }
}
