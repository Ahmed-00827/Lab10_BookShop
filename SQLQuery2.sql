USE BookShopDB;
GO

CREATE TABLE dbo.orderline
(
    Id INT IDENTITY(1,1) PRIMARY KEY,
    itemname NVARCHAR(255) NOT NULL,
    itemquant INT NOT NULL,
    itemprice INT NOT NULL,
    orderid INT NOT NULL,

    CONSTRAINT FK_orderline_bookorder
    FOREIGN KEY (orderid)
    REFERENCES dbo.bookorder(Id)
);
GO