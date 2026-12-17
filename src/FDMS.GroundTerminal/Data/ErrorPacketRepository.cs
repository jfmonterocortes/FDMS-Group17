//
// FILE          : ErrorPacketRepository.cs
// PROJECT       : SENG3020 - FDMS Term Project (Milestone 2)
// PROGRAMMER    : Juan Felipe Montero Cortes, Kevin Napoles Paneque, Halvin Silva Mayes
// FIRST VERSION : 2026-12-05
//

using System.Data;
using Microsoft.Data.SqlClient;

namespace FDMS.GroundTerminal.Data
{
    /*
     * NAME    : ErrorPacketRepository
     * PURPOSE : SQL Server implementation of IErrorPacketRepository. Stores a packet that
     *           failed validation in the table dbo.ErrorPacket in the same format as
     *           received (no parsing). Stores the local time of the insertion (REQ-FN-020,
     *           REQ-DB-040).
     */
    public sealed class ErrorPacketRepository : IErrorPacketRepository
    {
        private const int kUnlimitedLength = -1;

        private const string kInsertSql =
            "INSERT INTO dbo.ErrorPacket (RawPacket, StoredAt)\n" +
            "VALUES (@rawPacket, @storedAt);";

        private readonly IConnectionFactory connectionFactory;

        //
        // FUNCTION    : ErrorPacketRepository
        // DESCRIPTION : Creates the repository.
        // PARAMETERS  : IConnectionFactory connectionFactory : creates SQL connections
        // RETURNS     : none
        //
        public ErrorPacketRepository(IConnectionFactory connectionFactory)
        {
            if (connectionFactory == null)
            {
                throw new ArgumentNullException(nameof(connectionFactory));
            }

            this.connectionFactory = connectionFactory;
        }

        //
        // FUNCTION    : Store
        // DESCRIPTION : Inserts the raw packet text.
        // PARAMETERS  : string rawPacket : the packet as received
        // RETURNS     : none
        //
        public void Store(string rawPacket)
        {
            using (SqlConnection connection = connectionFactory.CreateConnection())
            {
                connection.Open();

                using (SqlCommand command = new SqlCommand(kInsertSql, connection))
                {
                    command.Parameters.Add("@rawPacket", SqlDbType.NVarChar, kUnlimitedLength).Value = rawPacket;
                    command.Parameters.Add("@storedAt", SqlDbType.DateTime2).Value = DateTime.Now;
                    command.ExecuteNonQuery();
                }
            }
        }
    }
}
