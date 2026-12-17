/*
 * FILE          : 03_VerifyCounts.sql
 * PROJECT       : SENG3020 - FDMS Term Project (Milestone 2)
 * PROGRAMMER    : Juan Felipe Montero Cortes, Kevin Napoles Paneque, Halvin Silva Mayes
 * FIRST VERSION : 2026-12-05
 * DESCRIPTION   :
 *   Shows, for each tail number and telemetry table, the row count, the number
 *   of distinct sequences and the first and last sequence, then the number of
 *   error packets. Used by DB-01, GT-03, GT-04 and SYS-01.
 */

SELECT 'GForce'                        AS tableName
     , gfp.TailNumber                  AS tailNumber
     , COUNT(*)                        AS rowTotal
     , COUNT(DISTINCT gfp.PacketSequence) AS distinctSequences
     , MIN(gfp.PacketSequence)         AS firstSequence
     , MAX(gfp.PacketSequence)         AS lastSequence
FROM dbo.GForceParameters AS gfp
GROUP BY gfp.TailNumber
UNION ALL
SELECT 'Attitude'
     , atp.TailNumber
     , COUNT(*)
     , COUNT(DISTINCT atp.PacketSequence)
     , MIN(atp.PacketSequence)
     , MAX(atp.PacketSequence)
FROM dbo.AttitudeParameters AS atp
GROUP BY atp.TailNumber
ORDER BY tailNumber, tableName;

SELECT COUNT(*) AS errorPackets
FROM dbo.ErrorPacket;
GO
