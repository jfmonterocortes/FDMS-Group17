/*
 * FILE          : 02_ResetTestData.sql
 * PROJECT       : SENG3020 - FDMS Term Project (Milestone 2)
 * PROGRAMMER    : Juan Felipe Montero Cortes, Kevin Napoles Paneque, Halvin Silva Mayes
 * FIRST VERSION : 2026-12-05
 * DESCRIPTION   :
 *   Deletes every row from the FDMS tables before a test session.
 *   Run ONLY while connected to the FDMS_Test database. Child tables are
 *   emptied before dbo.Aircraft because of the foreign keys.
 */

DELETE FROM dbo.ErrorPacket;
DELETE FROM dbo.AttitudeParameters;
DELETE FROM dbo.GForceParameters;
DELETE FROM dbo.Aircraft;
GO
