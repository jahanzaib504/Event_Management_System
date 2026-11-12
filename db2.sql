-- 1. PERMISSIONS TABLE (System actions defined by code)
CREATE TABLE [dbo].[Permissions] (
    [Id]          INT            IDENTITY(1,1) NOT NULL,
    [Name]        NVARCHAR(100)  NOT NULL, -- e.g., 'events:create', 'tickets:refund'
    [Module]      NVARCHAR(50)   NOT NULL, -- e.g., 'Events', 'Tickets', 'Users'
    [Description] NVARCHAR(250)  NULL,
    [CreatedAt]   DATETIME2      NOT NULL DEFAULT GETUTCDATE(),
    CONSTRAINT [PK_Permissions] PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [UQ_Permissions_Name] UNIQUE NONCLUSTERED ([Name] ASC)
);
GO


-- 3. USER_ROLES JOIN TABLE (Many-to-Many mapping Users <-> Roles)
CREATE TABLE [dbo].[UserRoles] (
    [UserId]    INT       NOT NULL,
    [RoleId]    INT       NOT NULL,
    [AssignedAt] DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    [AssignedBy] INT       NULL,
    CONSTRAINT [PK_UserRoles] PRIMARY KEY CLUSTERED ([UserId] ASC, [RoleId] ASC),
    CONSTRAINT [FK_UserRoles_Users] FOREIGN KEY ([UserId]) REFERENCES [dbo].[Users] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_UserRoles_Roles] FOREIGN KEY ([RoleId]) REFERENCES [dbo].[Roles] ([Id]) ON DELETE CASCADE
);
GO


-- 4. ROLE_PERMISSIONS JOIN TABLE (Many-to-Many mapping Roles <-> Permissions)
CREATE TABLE [dbo].[RolePermissions] (
    [RoleId]       INT       NOT NULL,
    [PermissionId] INT       NOT NULL,
    [GrantedAt]    DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    [GrantedBy]    INT       NULL,
    CONSTRAINT [PK_RolePermissions] PRIMARY KEY CLUSTERED ([RoleId] ASC, [PermissionId] ASC),
    CONSTRAINT [FK_RolePermissions_Roles] FOREIGN KEY ([RoleId]) REFERENCES [dbo].[Roles] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_RolePermissions_Permissions] FOREIGN KEY ([PermissionId]) REFERENCES [dbo].[Permissions] ([Id]) ON DELETE CASCADE
);
GO