/*
 * FILE          : 01_CreateTables.sql
 * PROJECT       : SENG3020 - FDMS Term Project (Milestone 2)
 * PROGRAMMER    : Juan Felipe Montero Cortes, Kevin Napoles Paneque, Halvin Silva Mayes
 * FIRST VERSION : 2026-12-05
 * DESCRIPTION   :
 *   Creates the FDMS schema from the Milestone 1 design (Section 4.2).
 *   Run it while connected to the target database (FDMS_Test in Azure SQL, or a
 *   local SQL Server database). Azure SQL does not allow USE to switch databases,
 *   so the script works on the current database. It only creates the tables
 *   that do not exist yet, so it is safe to run twice.
 *     - Aircraft           : one row per tail number (REQ-DB-030)
 *     - GForceParameters   : Accel-X/Y/Z and Weight per packet (REQ-DB-020a)
 *     - AttitudeParameters : Altitude, Pitch and Bank per packet (REQ-DB-020b)
 *     - ErrorPacket        : packets that failed validation, as-is (REQ-FN-020)
 *   StoredAt is the local system time of storage, set by the Ground Terminal
 *   (REQ-DB-040).
 */

-- parent table: the aircraft tail number is the key of all telemetry
IF OBJECT_ID(N'dbo.Aircraft', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Aircraft
    (
        TailNumber   nvarchar(10)  NOT NULL,
        FirstSeenAt  datetime2     NOT NULL,
        CONSTRAINT PK_Aircraft PRIMARY KEY (TailNumber)
    );
END;
GO

-- G-Force parameters of each valid packet
IF OBJECT_ID(N'dbo.GForceParameters', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.GForceParameters
    (
        GForceId        bigint IDENTITY(1, 1)  NOT NULL,
        TailNumber      nvarchar(10)           NOT NULL,
        PacketSequence  bigint                 NOT NULL,
        TelemetryTime   datetime2              NOT NULL,
        AccelX          float                  NOT NULL,
        AccelY          float                  NOT NULL,
        AccelZ          float                  NOT NULL,
        Weight          float                  NOT NULL,
        StoredAt        datetime2              NOT NULL,
        CONSTRAINT PK_GForceParameters PRIMARY KEY (GForceId),
        CONSTRAINT FK_GForceParameters_Aircraft FOREIGN KEY (TailNumber)
            REFERENCES dbo.Aircraft (TailNumber)
    );

    CREATE INDEX IX_GForceParameters_TailTime
        ON dbo.GForceParameters (TailNumber, TelemetryTime);
END;
GO

-- Attitude parameters of each valid packet
IF OBJECT_ID(N'dbo.AttitudeParameters', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.AttitudeParameters
    (
        AttitudeId      bigint IDENTITY(1, 1)  NOT NULL,
        TailNumber      nvarchar(10)           NOT NULL,
        PacketSequence  bigint                 NOT NULL,
        TelemetryTime   datetime2              NOT NULL,
        Altitude        float                  NOT NULL,
        Pitch           float                  NOT NULL,
        Bank            float                  NOT NULL,
        StoredAt        datetime2              NOT NULL,
        CONSTRAINT PK_AttitudeParameters PRIMARY KEY (AttitudeId),
        CONSTRAINT FK_AttitudeParameters_Aircraft FOREIGN KEY (TailNumber)
            REFERENCES dbo.Aircraft (TailNumber)
    );

    CREATE INDEX IX_AttitudeParameters_TailSequence
        ON dbo.AttitudeParameters (TailNumber, PacketSequence);
END;
GO

-- packets with an invalid checksum or format, stored exactly as received
IF OBJECT_ID(N'dbo.ErrorPacket', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ErrorPacket
    (
        ErrorPacketId  bigint IDENTITY(1, 1)  NOT NULL,
        RawPacket      nvarchar(max)          NOT NULL,
        StoredAt       datetime2              NOT NULL,
        CONSTRAINT PK_ErrorPacket PRIMARY KEY (ErrorPacketId)
    );
END;
GO
