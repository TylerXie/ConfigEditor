IF OBJECT_ID('dbo.Customer', 'U') IS NULL
  CREATE TABLE dbo.Customer (CustomerId varchar(20) NOT NULL PRIMARY KEY, Status varchar(20) NOT NULL);
DELETE FROM dbo.Customer WHERE CustomerId = 'C0001';
INSERT INTO dbo.Customer(CustomerId, Status) VALUES ('C0001', 'READY');
