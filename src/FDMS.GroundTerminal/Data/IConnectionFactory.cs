//
// FILE          : IConnectionFactory.cs
// PROJECT       : SENG3020 - FDMS Term Project (Milestone 2)
// PROGRAMMER    : Juan Felipe Montero Cortes, Kevin Napoles Paneque, Halvin Silva Mayes
// FIRST VERSION : 2026-12-05
//

using Microsoft.Data.SqlClient;

namespace FDMS.GroundTerminal.Data
{
    /*
     * NAME    : IConnectionFactory
     * PURPOSE : Provides database connections so that the repositories do not need to
     *           create connection strings.
     */
    public interface IConnectionFactory
    {
        //
        // FUNCTION    : CreateConnection
        // DESCRIPTION : Creates a new, closed SQL connection.
        // PARAMETERS  : none
        // RETURNS     : SqlConnection : the connection (caller opens and disposes it)
        //
        SqlConnection CreateConnection();
    }

    /*
     * NAME    : SqlConnectionFactory
     * PURPOSE : Factory for connections to Microsoft SQL Server (Azure SQL, REQ-DB-001,
     *           GOL-DB-010) using the specified connection string.
     */
    public sealed class SqlConnectionFactory : IConnectionFactory
    {
        private readonly string connectionString;

        //
        // FUNCTION    : SqlConnectionFactory
        // DESCRIPTION : Creates the factory.
        // PARAMETERS  : string connectionString : the ADO.NET connection string
        // RETURNS     : none
        //
        public SqlConnectionFactory(string connectionString)
        {
            if (connectionString == null)
            {
                this.connectionString = string.Empty;
            }
            else
            {
                this.connectionString = connectionString;
            }
        }

        //
        // FUNCTION    : CreateConnection
        // DESCRIPTION : Creates a new, closed SQL connection.
        // PARAMETERS  : none
        // RETURNS     : SqlConnection : the connection
        //
        public SqlConnection CreateConnection()
        {
            return new SqlConnection(connectionString);
        }
    }
}
