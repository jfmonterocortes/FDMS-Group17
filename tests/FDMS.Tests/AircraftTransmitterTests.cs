//
// FILE          : AircraftTransmitterTests.cs
// PROJECT       : SENG3020 - FDMS Term Project (Milestone 2)
// PROGRAMMER    : Juan Felipe Montero Cortes, Kevin Napoles Paneque, Halvin Silva Mayes
// FIRST VERSION : 2026-12-05
//

using System.IO;
using FDMS.AircraftTransmitter;
using FDMS.Common;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FDMS.Tests
{
    /*
     * NAME    : ChecksumCalculatorTests
     * PURPOSE : ATS-02 / GT-02: Appendix C checksum truncated toward zero.
     */
    [TestClass]
    public sealed class ChecksumCalculatorTests
    {
        //
        // FUNCTION    : Calculate_ReturnsExpectedChecksum
        // DESCRIPTION : Each row in the ATS-02 table provides the expected integer value.
        // PARAMETERS  : double altitude, pitch, bank : the attitude values
        //               int expected                 : the expected checksum
        // RETURNS     : none
        //
        [TestMethod]
        [DataRow(1124.106079, 0.022695, 0.001006, 374, DisplayName = "Appendix C example")]
        [DataRow(1643.844116, 0.022278, 0.033622, 547, DisplayName = "First line of C-FGAX")]
        [DataRow(-4.0, 0.0, 0.0, -1, DisplayName = "Negative value truncates toward zero")]
        [DataRow(3.0, 0.0, 0.0, 1, DisplayName = "Exact division")]
        [DataRow(0.0, 0.0, 0.0, 0, DisplayName = "All zeros")]
        public void Calculate_ReturnsExpectedChecksum(double altitude, double pitch, double bank, int expected)
        {
            ChecksumCalculator calculator = new ChecksumCalculator();

            Assert.AreEqual(expected, calculator.Calculate(altitude, pitch, bank));
        }
    }

    /*
     * NAME    : TelemetryFileReaderTests
     * PURPOSE : ATS-01: reading the provided files and off-nominal files.
     */
    [TestClass]
    public sealed class TelemetryFileReaderTests
    {
        //
        // FUNCTION    : Read_ProvidedFiles_SkipsBlankLastLine
        // DESCRIPTION : The three flights provide 1058, 1081 and 503 lines and the tail
        //               number is the filename.
        // PARAMETERS  : string fileName      : the flight file
        //               int expectedLines    : the expected line count
        // RETURNS     : none
        //
        [TestMethod]
        [DataRow("C-FGAX.dat", 1058)]
        [DataRow("C-GEFC.dat", 1081)]
        [DataRow("C-CHEW.dat", 503)]
        public void Read_ProvidedFiles_SkipsBlankLastLine(string fileName, int expectedLines)
        {
            TelemetryFileReader reader = new TelemetryFileReader(TestFiles.PathOf(fileName));

            TelemetryReadResult result = reader.Read();

            Assert.AreEqual(expectedLines, result.Lines.Count);
            Assert.AreEqual(0, result.Errors.Count);
            Assert.AreEqual(Path.GetFileNameWithoutExtension(fileName), reader.TailNumber);
        }

        //
        // FUNCTION    : Read_BadLines_AreSkippedAndReported
        // DESCRIPTION : C-BADLINE provides lines 1, 2 and 5 and produces errors for lines 3
        //               and 4.
        // PARAMETERS  : none
        // RETURNS     : none
        //
        [TestMethod]
        public void Read_BadLines_AreSkippedAndReported()
        {
            TelemetryFileReader reader = new TelemetryFileReader(TestFiles.PathOf("C-BADLINE.dat"));

            TelemetryReadResult result = reader.Read();

            Assert.AreEqual(3, result.Lines.Count);
            Assert.AreEqual(2, result.Errors.Count);
            StringAssert.StartsWith(result.Errors[0], "Line 3");
            StringAssert.StartsWith(result.Errors[1], "Line 4");
        }

        //
        // FUNCTION    : Read_EmptyFile_ReturnsNoLines
        // DESCRIPTION : C-EMPTY gives 0 lines and no exception.
        // PARAMETERS  : none
        // RETURNS     : none
        //
        [TestMethod]
        public void Read_EmptyFile_ReturnsNoLines()
        {
            TelemetryFileReader reader = new TelemetryFileReader(TestFiles.PathOf("C-EMPTY.dat"));

            TelemetryReadResult result = reader.Read();

            Assert.AreEqual(0, result.Lines.Count);
            Assert.AreEqual(0, result.Errors.Count);
        }
    }

    /*
     * NAME    : PacketBuilderTests
     * PURPOSE : ATS-03: packet format and sequence numbers (Appendix B).
     */
    [TestClass]
    public sealed class PacketBuilderTests
    {
        //
        // FUNCTION    : Build_FirstLineOfFgax_MatchesExpectedPacket
        // DESCRIPTION : Line 1 of C-FGAX becomes C-FGAX|1|<line>|547.
        // PARAMETERS  : none
        // RETURNS     : none
        //
        [TestMethod]
        public void Build_FirstLineOfFgax_MatchesExpectedPacket()
        {
            PacketBuilder builder = new PacketBuilder("C-FGAX", new ChecksumCalculator());

            TelemetryPacket packet = builder.Build(TestFiles.kFirstFgaxLine);

            Assert.AreEqual(TestFiles.kValidPacket, PacketSerializer.Serialize(packet));
        }

        //
        // FUNCTION    : Build_AllFgaxLines_SequenceHasNoGaps
        // DESCRIPTION : All 1058 packets have sequence numbers from 1 to 1058 with exactly
        //               three separators, and the body is the same as the line in the file.
        // PARAMETERS  : none
        // RETURNS     : none
        //
        [TestMethod]
        public void Build_AllFgaxLines_SequenceHasNoGaps()
        {
            TelemetryFileReader reader = new TelemetryFileReader(TestFiles.PathOf("C-FGAX.dat"));
            IReadOnlyList<string> lines = reader.Read().Lines;
            PacketBuilder builder = new PacketBuilder(reader.TailNumber, new ChecksumCalculator());

            for (int i = 0; i < lines.Count; i++)
            {
                TelemetryPacket packet = builder.Build(lines[i]);
                string wire = PacketSerializer.Serialize(packet);

                Assert.AreEqual((uint)(i + 1), packet.Sequence);
                Assert.AreEqual(3, CountSeparators(wire));
                Assert.AreEqual(lines[i], packet.Body);
            }

            Assert.AreEqual(1058, lines.Count);
        }

        //
        // FUNCTION    : CountSeparators
        // DESCRIPTION : Counts the number of '|' characters in a packet (a valid packet
        //               should have 3).
        // PARAMETERS  : string packet : the serialized packet
        // RETURNS     : int : the number of separators found
        //
        private static int CountSeparators(string packet)
        {
            int separatorCount = 0;

            foreach (char character in packet)
            {
                if (character == PacketSerializer.kSeparator)
                {
                    separatorCount = separatorCount + 1;
                }
            }

            return separatorCount;
        }
    }

    /*
     * NAME    : TransmissionSchedulerTests
     * PURPOSE : ATS-04: one line per second using the fake RecordingPacketSender.
     */
    [TestClass]
    public sealed class TransmissionSchedulerTests
    {
        private const double kToleranceMilliseconds = 150.0;

        //
        // FUNCTION    : RunAsync_ShortFile_SendsOnePacketPerSecond
        // DESCRIPTION : The 10 lines of C-SHORT are sent one second apart.
        // PARAMETERS  : none
        // RETURNS     : Task : the asynchronous test
        //
        [TestMethod]
        [Timeout(30000)]
        public async Task RunAsync_ShortFile_SendsOnePacketPerSecond()
        {
            TelemetryFileReader reader = new TelemetryFileReader(TestFiles.PathOf("C-SHORT.dat"));
            IReadOnlyList<string> lines = reader.Read().Lines;
            RecordingPacketSender sender = new RecordingPacketSender();
            PacketBuilder builder = new PacketBuilder(reader.TailNumber, new ChecksumCalculator());
            TransmissionScheduler scheduler = new TransmissionScheduler(builder, sender, TimeSpan.FromSeconds(1));

            int sentCount = await scheduler.RunAsync(lines, CancellationToken.None);

            Assert.AreEqual(10, sentCount);
            Assert.AreEqual(10, sender.Packets.Count);

            for (int i = 1; i < sender.SendTimes.Count; i++)
            {
                double gap = (sender.SendTimes[i] - sender.SendTimes[i - 1]).TotalMilliseconds;
                Assert.AreEqual(1000.0, gap, kToleranceMilliseconds, $"Gap before packet {i + 1} was {gap} ms");
            }
        }
    }
}
