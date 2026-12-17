//
// FILE          : TelemetryParser.cs
// PROJECT       : SENG3020 - FDMS Term Project (Milestone 2)
// PROGRAMMER    : Juan Felipe Montero Cortes, Kevin Napoles Paneque, Halvin Silva Mayes
// FIRST VERSION : 2026-12-05
//

using FDMS.Common;
using FDMS.GroundTerminal.Models;

namespace FDMS.GroundTerminal.Services
{
    /*
     * NAME    : TelemetryParser
     * PURPOSE : Converts a valid packet into a TelemetryRecord (REQ-FN-030): the header
     *           provides the tail number and sequence number, while the body provides the
     *           G-Force and Attitude data.
     */
    public sealed class TelemetryParser
    {
        //
        // FUNCTION    : TryParse
        // DESCRIPTION : Parses the packet body into a record.
        // PARAMETERS  : TelemetryPacket packet        : a validated packet
        //               out TelemetryRecord? record   : the record, or null
        // RETURNS     : bool : true if the body could be parsed
        //
        public bool TryParse(TelemetryPacket packet, out TelemetryRecord? record)
        {
            record = null;

            bool isParsed = TelemetryLineParser.TryParse(packet.Body, out TelemetryValues? values, out string parseError);

            if (!isParsed || values == null)
            {
                return false;
            }

            record = TelemetryRecord.FromValues(packet.TailNumber, packet.Sequence, values);
            return true;
        }
    }
}
