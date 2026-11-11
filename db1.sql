

IF NOT EXISTS (SELECT* FROM sys.databases where name = 'EventManagementSystem')
BEGIN
	CREATE DATABASE EventManagementSystem;
END
GO
USE EventManagementSystem;
GO

-- 1. ROLES TABLE
CREATE TABLE dbo.Roles (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    Name NVARCHAR(50) NOT NULL UNIQUE, -- e.g., 'Admin', 'Organizer', 'Attendee'
    Description NVARCHAR(255) NULL,


    CreatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    CreatedBy INT NULL,
    UpdatedAt DATETIME2 NULL,
    UpdatedBy INT NULL,
    IsActive BIT NOT NULL DEFAULT 1,
    IsDeleted BIT NOT NULL DEFAULT 0
);

-- 2. USERS TABLE
CREATE TABLE dbo.Users (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    RoleId INT NULL,
    FullName NVARCHAR(100) NOT NULL,
    Email NVARCHAR(150) NOT NULL UNIQUE,
    PasswordHash NVARCHAR(255) NOT NULL,
    Phone NVARCHAR(20) NULL,


    CreatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    CreatedBy INT NULL,
    UpdatedAt DATETIME2 NULL,
    UpdatedBy INT NULL,
    IsActive BIT NOT NULL DEFAULT 1,
    IsDeleted BIT NOT NULL DEFAULT 0,
    CONSTRAINT FK_Users_Roles FOREIGN KEY (RoleId) REFERENCES Roles(Id)
);

-- 3. CATEGORIES TABLE
CREATE TABLE dbo.Categories (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    Name NVARCHAR(100) NOT NULL UNIQUE,
    Description NVARCHAR(MAX) NULL,


    CreatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    CreatedBy INT NULL,
    UpdatedAt DATETIME2 NULL,
    UpdatedBy INT NULL,
    IsActive BIT NOT NULL DEFAULT 1,
    IsDeleted BIT NOT NULL DEFAULT 0
);

-- 4. EVENTS TABLE
CREATE TABLE dbo.Events (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    OrganizerId INT NOT NULL,
    CategoryId INT NOT NULL,
    Title NVARCHAR(200) NOT NULL,
    Description NVARCHAR(MAX) NULL,
    Location NVARCHAR(255) NOT NULL, -- Physical address or virtual meeting URL
    StartTime DATETIME2 NOT NULL,
    EndTime DATETIME2 NOT NULL,
    Status NVARCHAR(20) NOT NULL DEFAULT 'Draft' 
        CHECK (Status IN ('Draft', 'Published', 'Cancelled', 'Completed')),


    CreatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    CreatedBy INT NULL,
    UpdatedAt DATETIME2 NULL,
    UpdatedBy INT NULL,
    IsActive BIT NOT NULL DEFAULT 1,
    IsDeleted BIT NOT NULL DEFAULT 0,
    CONSTRAINT FK_Events_Users FOREIGN KEY (OrganizerId) REFERENCES Users(Id),
    CONSTRAINT FK_Events_Categories FOREIGN KEY (CategoryId) REFERENCES Categories(Id)
);

-- 5. TICKETS TABLE
CREATE TABLE dbo.Tickets (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    EventId INT NOT NULL,
    Name NVARCHAR(100) NOT NULL, -- e.g., 'Early Bird', 'VIP', 'Standard'
    Price DECIMAL(10, 2) NOT NULL DEFAULT 0.00,
    QuantityAvailable INT NOT NULL,
    SalesStartTime DATETIME2 NULL,
    SalesEndTime DATETIME2 NULL,


    CreatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    CreatedBy INT NULL,
    UpdatedAt DATETIME2 NULL,
    UpdatedBy INT NULL,
    IsActive BIT NOT NULL DEFAULT 1,
    IsDeleted BIT NOT NULL DEFAULT 0,
    CONSTRAINT FK_Tickets_Events FOREIGN KEY (EventId) REFERENCES Events(Id) ON DELETE CASCADE
);

-- 6. REGISTRATIONS TABLE
CREATE TABLE dbo.Registrations (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    UserId INT NOT NULL,          -- The Attendee
    TicketId INT NOT NULL,
    Quantity INT NOT NULL DEFAULT 1,
    TotalPrice DECIMAL(10, 2) NOT NULL,
    Status NVARCHAR(20) NOT NULL DEFAULT 'Confirmed' 
        CHECK (Status IN ('Pending', 'Confirmed', 'Cancelled', 'Refunded')),
    RegistrationDate DATETIME2 NOT NULL DEFAULT GETUTCDATE(),


    CreatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    CreatedBy INT NULL,
    UpdatedAt DATETIME2 NULL,
    UpdatedBy INT NULL,
    IsActive BIT NOT NULL DEFAULT 1,
    IsDeleted BIT NOT NULL DEFAULT 0,
    CONSTRAINT FK_Registrations_Users FOREIGN KEY (UserId) REFERENCES Users(Id),
    CONSTRAINT FK_Registrations_Tickets FOREIGN KEY (TicketId) REFERENCES Tickets(Id)
);

-- Application roles required by signup and authorization. Public signup always
-- creates Attendee accounts; promote the first administrator explicitly.
IF NOT EXISTS (SELECT 1 FROM dbo.Roles WHERE Name = N'Admin')
    INSERT INTO dbo.Roles (Name, Description) VALUES (N'Admin', N'Event management administrator');
IF NOT EXISTS (SELECT 1 FROM dbo.Roles WHERE Name = N'Organizer')
    INSERT INTO dbo.Roles (Name, Description) VALUES (N'Organizer', N'Creates and manages events');
IF NOT EXISTS (SELECT 1 FROM dbo.Roles WHERE Name = N'Attendee')
    INSERT INTO dbo.Roles (Name, Description) VALUES (N'Attendee', N'Discovers events and registers for tickets');

-- After registering the initial administrator, assign the seeded Admin role:
-- UPDATE dbo.Users SET RoleId = (SELECT Id FROM dbo.Roles WHERE Name = N'Admin')
-- WHERE Email = N'admin@example.com';