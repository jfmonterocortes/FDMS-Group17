//
// FILE          : GroundTerminalTests.cs
// PROJECT       : SENG3020 - FDMS Term Project (Milestone 2)
// PROGRAMMER    : Juan Felipe Montero Cortes, Kevin Napoles Paneque, Halvin Silva Mayes
// FIRST VERSION : 2026-12-05
//

using System.IO;
using FDMS.Common;
using FDMS.GroundTerminal.Models;
using FDMS.GroundTerminal.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FDMS.Tests
{
    /*
     * NAME    : ChecksumValidatorTests
     * PURPOSE : GT-02 and GT-04: valid packets are accepted, invalid (malformed) or packets
     *           with an incorrect checksum are rejected.
     */
    [TestClass]
    public sealed class ChecksumValidatorTests
    {
        private readonly ChecksumValidator validator = new ChecksumValidator(new ChecksumCalculator());

        //
        // FUNCTION    : IsValid_CorrectChecksums_ReturnsTrue
        // DESCRIPTION : The Appendix C example (374), line 1 of C-FGAX (547) and -1
        //               (negative case) are valid.
        // PARAMETERS  : string packet : the packet to validate
        // RETURNS     : none
        //
        [TestMethod]
        [DataRow("C-TEST|1|2025-07-08, 19:35:21, -0.799099, 0.047375, 0.028341, 2154.000732, 1124.106079, 0.022695, 0.001006, |374")]
        [DataRow(TestFiles.kValidPacket)]
        [DataRow("C-TEST|2|2025-07-08, 19:35:21, 0.0, 0.0, 0.0, 2154.0, -4.0, 0.0, 0.0, |-1")]
        public void IsValid_CorrectChecksums_ReturnsTrue(string packet)
        {
            Assert.IsTrue(validator.IsValid(packet));
        }

        //
        // FUNCTION    : IsValid_BadPackets_ReturnsFalse
        // DESCRIPTION : Each of the six malformed packets in the bad_packets.txt file is
        //               rejected, and the seventh (control) packet is accepted.
        // PARAMETERS  : none
        // RETURNS     : none
        //
        [TestMethod]
        public void IsValid_BadPackets_ReturnsFalse()
        {
            string[] packets = File.ReadAllLines(TestFiles.PathOf("bad_packets.txt"));

            Assert.AreEqual(7, packets.Length);

            for (int i = 0; i < 6; i++)
            {
                Assert.IsFalse(validator.IsValid(packets[i]), $"Packet {i + 1} should be invalid");
            }

            Assert.IsTrue(validator.IsValid(packets[6]), "The control packet should be valid");
        }
    }

    /*
     * NAME    : PacketProcessorTests
     * PURPOSE : GT-03: an invalid packet goes only to the error store while a valid packet
     *           goes to the display and the telemetry store.
     */
    [TestClass]
    public sealed class PacketProcessorTests
    {
        private FakeTelemetryRepository telemetry = new FakeTelemetryRepository();
        private FakeErrorPacketRepository errors = new FakeErrorPacketRepository();
        private List<TelemetryRecord> displayed = new List<TelemetryRecord>();
        private PacketProcessor processor;
        private int rejectedCount = 0;

        //
        // FUNCTION    : PacketProcessorTests
        // DESCRIPTION : Creates a processor with fake stores and a recording feed. MSTest
        //               creates a new test object for each test method so all tests start
        //               with empty fakes.
        // PARAMETERS  : none
        // RETURNS     : none
        //
        public PacketProcessorTests()
        {
            telemetry = new FakeTelemetryRepository();
            errors = new FakeErrorPacketRepository();
            displayed = new List<TelemetryRecord>();
            TelemetryFeed feed = new TelemetryFeed();
            feed.Subscribe(displayed.Add);
            processor = new PacketProcessor(
                new ChecksumValidator(new ChecksumCalculator()),
                new TelemetryParser(),
                feed,
                telemetry,
                errors);
            processor.PacketRejected += CountRejectedPacket;
        }

        //
        // FUNCTION    : CountRejectedPacket
        // DESCRIPTION : Counts the number of PacketRejected events raised by the processor.
        // PARAMETERS  : string rawPacket : the rejected packet (not used)
        // RETURNS     : none
        //
        private void CountRejectedPacket(string rawPacket)
        {
            rejectedCount = rejectedCount + 1;
        }

        //
        // FUNCTION    : Process_InvalidChecksum_StoresRawPacketOnly
        // DESCRIPTION : The error store is called exactly once with the exact text. Neither
        //               the display nor the telemetry store are called.
        // PARAMETERS  : none
        // RETURNS     : none
        //
        [TestMethod]
        public void Process_InvalidChecksum_StoresRawPacketOnly()
        {
            bool isValid = processor.Process(TestFiles.kWrongChecksumPacket);

            Assert.IsFalse(isValid);
            Assert.AreEqual(1, errors.Stored.Count);
            Assert.AreEqual(TestFiles.kWrongChecksumPacket, errors.Stored[0]);
            Assert.AreEqual(0, telemetry.Stored.Count);
            Assert.AreEqual(0, displayed.Count);
            Assert.AreEqual(1, rejectedCount);
        }

        //
        // FUNCTION    : Process_ValidPacket_DisplaysAndStores
        // DESCRIPTION : A valid packet is processed once and is published to the display
        //               and stored in the telemetry store.
        // PARAMETERS  : none
        // RETURNS     : none
        //
        [TestMethod]
        public void Process_ValidPacket_DisplaysAndStores()
        {
            bool isValid = processor.Process(TestFiles.kValidPacket);

            Assert.IsTrue(isValid);
            Assert.AreEqual(0, errors.Stored.Count);
            Assert.AreEqual(1, telemetry.Stored.Count);
            Assert.AreEqual(1, displayed.Count);

            TelemetryRecord record = telemetry.Stored[0];
            Assert.AreEqual("C-FGAX", record.TailNumber);
            Assert.AreEqual(1L, record.Sequence);
            Assert.AreEqual(new DateTime(2025, 7, 8, 19, 34, 3), record.TelemetryTime);
            Assert.AreEqual(-0.319754, record.AccelX, 1e-9);
            Assert.AreEqual(-0.716176, record.AccelY, 1e-9);
            Assert.AreEqual(1.797150, record.AccelZ, 1e-9);
            Assert.AreEqual(2154.670410, record.Weight, 1e-9);
            Assert.AreEqual(1643.844116, record.Altitude, 1e-9);
            Assert.AreEqual(0.022278, record.Pitch, 1e-9);
            Assert.AreEqual(0.033622, record.Bank, 1e-9);
        }
    }

    /*
     * NAME    : TelemetryFileExporterTests
     * PURPOSE : GUI-04: the export is in Appendix D format and the lines match those in the
     *           source file.
     */
    [TestClass]
    public sealed class TelemetryFileExporterTests
    {
        //
        // FUNCTION    : Export_ShortData_MatchesSourceFile
        // DESCRIPTION : Records from C-SHORT.dat export are written back to the same lines.
        // PARAMETERS  : none
        // RETURNS     : none
        //
        [TestMethod]
        public void Export_ShortData_MatchesSourceFile()
        {
            // read the source file, skipping the blank last line, and remove
            // trailing spaces so it can be compared with the export
            List<string> sourceLines = new List<string>();

            foreach (string line in File.ReadAllLines(TestFiles.PathOf("C-SHORT.dat")))
            {
                if (!string.IsNullOrWhiteSpace(line))
                {
                    sourceLines.Add(line.TrimEnd());
                }
            }

            List<TelemetryRecord> records = new List<TelemetryRecord>();

            for (int i = 0; i < sourceLines.Count; i++)
            {
                bool isParsed = TelemetryLineParser.TryParse(sourceLines[i], out TelemetryValues? values, out string parseError);
                Assert.IsTrue(isParsed, parseError);

                if (values != null)
                {
                    records.Add(TelemetryRecord.FromValues("C-SHORT", i + 1, values));
                }
            }

            string outputPath = Path.Combine(Path.GetTempPath(), $"fdms_export_{Guid.NewGuid():N}.dat");

            try
            {
                int written = new TelemetryFileExporter().Export(outputPath, records);
                List<string> exportedLines = new List<string>();

                foreach (string line in File.ReadAllLines(outputPath))
                {
                    exportedLines.Add(line.TrimEnd());
                }

                Assert.AreEqual(10, written);
                CollectionAssert.AreEqual(sourceLines, exportedLines);
            }
            finally
            {
                File.Delete(outputPath);
            }
        }
    }
}
