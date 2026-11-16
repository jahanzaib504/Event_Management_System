USE EventManagementSystem;
GO

SELECT
    OBJECT_NAME(parent_object_id) AS TableName,
    name AS ConstraintName
FROM sys.key_constraints
WHERE type = 'UQ'
AND OBJECT_NAME(parent_object_id) IN (
    'Roles',
    'Users',
    'Categories',
    'Permissions'
);

-- ROLES
ALTER TABLE dbo.Roles
DROP CONSTRAINT UQ__Roles__737584F628373F9D; -- Replace with actual constraint name

-- USERS
ALTER TABLE dbo.Users
DROP CONSTRAINT UQ__Users__A9D10534364B9A32; -- Replace with actual constraint name

-- CATEGORIES
ALTER TABLE dbo.Categories
DROP CONSTRAINT UQ__Categori__737584F690DFA1FD; -- Replace with actual constraint name
GO

-- ROLES
CREATE UNIQUE NONCLUSTERED INDEX IX_Roles_Name
ON dbo.Roles(Name)
WHERE IsDeleted = 0;
GO

-- USERS
CREATE UNIQUE NONCLUSTERED INDEX IX_Users_Email
ON dbo.Users(Email)
WHERE IsDeleted = 0;
GO

-- CATEGORIES
CREATE UNIQUE NONCLUSTERED INDEX IX_Categories_Name
ON dbo.Categories(Name)
WHERE IsDeleted = 0;
GO