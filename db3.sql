select* from users;
-- Drop the fk constraint

alter table users
drop constraint FK_Users_Roles; 

--Drop the column
alter table users
drop column roleId;

alter table permissions
drop column module;
