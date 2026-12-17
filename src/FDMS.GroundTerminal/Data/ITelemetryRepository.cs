//
// FILE          : ITelemetryRepository.cs
// PROJECT       : SENG3020 - FDMS Term Project (Milestone 2)
// PROGRAMMER    : Juan Felipe Montero Cortes, Kevin Napoles Paneque, Halvin Silva Mayes
// FIRST VERSION : 2026-12-05
//

using FDMS.GroundTerminal.Models;

namespace FDMS.GroundTerminal.Data
{
    /*
     * NAME    : ITelemetryRepository
     * PURPOSE : Stores and searches for valid telemetry. The ViewModels and PacketProcessor
     *           only have access to this interface, not the database directly.
     */
    public interface ITelemetryRepository
    {
        //
        // FUNCTION    : Store
        // DESCRIPTION : Stores one telemetry record (G-Force row and Attitude row).
        // PARAMETERS  : TelemetryRecord record : the record to store
        // RETURNS     : none
        //
        void Store(TelemetryRecord record);

        //
        // FUNCTION    : SearchAsync
        // DESCRIPTION : Finds the telemetry of one aircraft between two times.
        // PARAMETERS  : string tailNumber    : the aircraft tail number
        //               DateTime from        : first aircraft time included
        //               DateTime to          : last aircraft time included
        //               CancellationToken cancellationToken : cancels the query
        // RETURNS     : Task<IReadOnlyList<TelemetryRecord>> : the rows, in sequence order
        //
        Task<IReadOnlyList<TelemetryRecord>> SearchAsync(
            string tailNumber,
            DateTime from,
            DateTime to,
            CancellationToken cancellationToken);
    }

    /*
     * NAME    : IErrorPacketRepository
     * PURPOSE : Stores packets that failed validation in their received format
     *           (REQ-FN-020).
     */
    public interface IErrorPacketRepository
    {
        //
        // FUNCTION    : Store
        // DESCRIPTION : Stores the raw text of a packet without parsing it.
        // PARAMETERS  : string rawPacket : the packet as received
        // RETURNS     : none
        //
        void Store(string rawPacket);
    }
}
