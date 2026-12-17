//
// FILE          : TelemetryFileExporter.cs
// PROJECT       : SENG3020 - FDMS Term Project (Milestone 2)
// PROGRAMMER    : Juan Felipe Montero Cortes, Kevin Napoles Paneque, Halvin Silva Mayes
// FIRST VERSION : 2026-12-05
//

using System.IO;
using System.Text;
using FDMS.Common;
using FDMS.GroundTerminal.Models;

namespace FDMS.GroundTerminal.Services
{
    /*
     * NAME    : ITelemetryExporter
     * PURPOSE : Writes search results to a file.
     */
    public interface ITelemetryExporter
    {
        //
        // FUNCTION    : Export
        // DESCRIPTION : Writes records to a file, replacing if it already exists.
        // PARAMETERS  : string path                           : the output file
        //               IEnumerable<TelemetryRecord> records  : the rows to write
        // RETURNS     : int : the number of lines written
        //
        int Export(string path, IEnumerable<TelemetryRecord> records);
    }

    /*
     * NAME    : TelemetryFileExporter
     * PURPOSE : Exports search results to an ASCII text file in Appendix D format
     *           (GOL-FN-060) with one record per line. Errors such as not being able to
     *           write to a folder are passed to the caller.
     */
    public sealed class TelemetryFileExporter : ITelemetryExporter
    {
        //
        // FUNCTION    : Export
        // DESCRIPTION : Writes each record as one Appendix D record.
        // PARAMETERS  : string path                           : the output file
        //               IEnumerable<TelemetryRecord> records  : the rows to write
        // RETURNS     : int : the number of lines written
        //
        public int Export(string path, IEnumerable<TelemetryRecord> records)
        {
            int lineCount = 0;

            using (StreamWriter writer = new StreamWriter(path, false, Encoding.ASCII))
            {
                foreach (TelemetryRecord record in records)
                {
                    writer.WriteLine(TelemetryLineParser.Format(record.ToValues()));
                    lineCount++;
                }
            }

            return lineCount;
        }
    }
}
