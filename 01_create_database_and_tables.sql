-- SaigonBite OFDH - database schema (SQL Server)
-- Author: 524V0004 | Team F6 | RAD Sem01_2627 | Section 4.3.1 and 4.3.4 (i, ii)
-- Run this file first, then 02_seed_data.sql, then 03_verify.sql.
-- Money is whole VND (A-18). Order statuses follow A-15.

IF DB_ID('SaigonBiteOFDH') IS NOT NULL
BEGIN
    ALTER DATABASE SaigonBiteOFDH SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE SaigonBiteOFDH;
END
GO
CREATE DATABASE SaigonBiteOFDH;
GO
USE SaigonBiteOFDH;
GO

-- Working values from the Assumption Log (A-03, A-04, A-05, A-12, A-14): settings, not code.
CREATE TABLE AppSetting (
    SettingKey   NVARCHAR(50)  NOT NULL PRIMARY KEY,
    SettingValue NVARCHAR(100) NOT NULL,
    Note         NVARCHAR(200) NULL
);

-- Seeded reference data (A-08)
CREATE TABLE Hub (
    HubId     INT IDENTITY(1,1) PRIMARY KEY,
    Name      NVARCHAR(100) NOT NULL,
    District  NVARCHAR(50)  NOT NULL,
    Latitude  FLOAT NOT NULL,
    Longitude FLOAT NOT NULL,
    Capacity  INT NOT NULL CONSTRAINT CK_Hub_Capacity CHECK (Capacity > 0)
);

-- StaffUser generalisation (KitchenStaff, Admin, Manager) in one table
CREATE TABLE StaffUser (
    UserId INT IDENTITY(1,1) PRIMARY KEY,
    Name   NVARCHAR(100) NOT NULL,
    Role   NVARCHAR(20)  NOT NULL CONSTRAINT CK_Staff_Role CHECK (Role IN ('KitchenStaff','Admin','Manager')),
    HubId  INT NULL CONSTRAINT FK_Staff_Hub REFERENCES Hub(HubId),
    CONSTRAINT CK_Staff_Hub CHECK (Role <> 'KitchenStaff' OR HubId IS NOT NULL)
);

-- Customer generalisation (Local, Tourist) in one table
CREATE TABLE Customer (
    CustomerId        INT IDENTITY(1,1) PRIMARY KEY,
    CustomerType      NVARCHAR(10)  NOT NULL CONSTRAINT CK_Customer_Type CHECK (CustomerType IN ('Local','Tourist')),
    Name              NVARCHAR(100) NOT NULL,
    Email             NVARCHAR(100) NULL,
    VietnameseMobile  NVARCHAR(15)  NULL,
    PassportNo        NVARCHAR(20)  NULL,
    Nationality       NVARCHAR(50)  NULL,
    HotelName         NVARCHAR(100) NULL,
    CONSTRAINT CK_Customer_Fields CHECK (
        (CustomerType = 'Local'   AND VietnameseMobile IS NOT NULL) OR
        (CustomerType = 'Tourist' AND PassportNo IS NOT NULL AND Email IS NOT NULL))
);

-- Persistent in UC3 (A-16: archived, never deleted)
CREATE TABLE Brand (
    BrandId     INT IDENTITY(1,1) PRIMARY KEY,
    NameVi      NVARCHAR(100) NOT NULL,
    NameEn      NVARCHAR(100) NOT NULL,
    Description NVARCHAR(300) NULL,
    Status      NVARCHAR(10)  NOT NULL CONSTRAINT DF_Brand_Status DEFAULT 'Active'
                CONSTRAINT CK_Brand_Status CHECK (Status IN ('Active','Archived')),
    UpdatedAt   DATETIME2 NOT NULL CONSTRAINT DF_Brand_Updated DEFAULT SYSDATETIME(),
    CONSTRAINT UQ_Brand_NameEn UNIQUE (NameEn)
);

-- Hub "cooks for" Brand
CREATE TABLE HubBrand (
    HubId   INT NOT NULL REFERENCES Hub(HubId),
    BrandId INT NOT NULL REFERENCES Brand(BrandId),
    PRIMARY KEY (HubId, BrandId)
);

CREATE TABLE MenuItem (
    ItemId      INT IDENTITY(1,1) PRIMARY KEY,
    BrandId     INT NOT NULL REFERENCES Brand(BrandId),
    NameVi      NVARCHAR(100) NOT NULL,
    NameEn      NVARCHAR(100) NOT NULL,
    Price       DECIMAL(12,0) NOT NULL CONSTRAINT CK_Item_Price CHECK (Price > 0),
    IsAvailable BIT NOT NULL CONSTRAINT DF_Item_Avail DEFAULT 1,      -- chain-wide flag set in UC3 (A-16)
    Status      NVARCHAR(10) NOT NULL CONSTRAINT DF_Item_Status DEFAULT 'Active'
                CONSTRAINT CK_Item_Status CHECK (Status IN ('Active','Archived')),
    UpdatedAt   DATETIME2 NOT NULL CONSTRAINT DF_Item_Updated DEFAULT SYSDATETIME(),
    CONSTRAINT UQ_Item_Brand_NameEn UNIQUE (BrandId, NameEn)
);

-- Association class Hub - MenuItem (seeded, per-hub availability, A-16)
CREATE TABLE HubItemAvailability (
    HubId       INT NOT NULL REFERENCES Hub(HubId),
    ItemId      INT NOT NULL REFERENCES MenuItem(ItemId),
    IsAvailable BIT NOT NULL,
    PRIMARY KEY (HubId, ItemId)
);

-- Seeded (A-13)
CREATE TABLE Voucher (
    Code       NVARCHAR(20) NOT NULL PRIMARY KEY,
    Kind       NVARCHAR(10) NOT NULL CONSTRAINT CK_Voucher_Kind CHECK (Kind IN ('Percent','Fixed')),
    Value      DECIMAL(12,0) NOT NULL CONSTRAINT CK_Voucher_Value CHECK (Value > 0),
    MinOrder   DECIMAL(12,0) NOT NULL CONSTRAINT DF_Voucher_Min DEFAULT 0,
    ExpiryDate DATE NOT NULL
);

CREATE TABLE DeliveryAddress (
    AddressId   INT IDENTITY(1,1) PRIMARY KEY,
    AddressType NVARCHAR(10)  NOT NULL CONSTRAINT CK_Addr_Type CHECK (AddressType IN ('Home','Office','Hotel')),
    Street      NVARCHAR(150) NOT NULL,
    District    NVARCHAR(50)  NOT NULL,
    Latitude    FLOAT NOT NULL,
    Longitude   FLOAT NOT NULL
);

-- Class Order maps to table Orders (ORDER is a reserved word)
CREATE TABLE Orders (
    OrderId       INT IDENTITY(1,1) PRIMARY KEY,
    HubId         INT NOT NULL REFERENCES Hub(HubId),
    CustomerId    INT NOT NULL REFERENCES Customer(CustomerId),
    AddressId     INT NOT NULL CONSTRAINT UQ_Orders_Address UNIQUE REFERENCES DeliveryAddress(AddressId),
    VoucherCode   NVARCHAR(20) NULL REFERENCES Voucher(Code),
    PlacedAt      DATETIME2 NOT NULL,
    Status        NVARCHAR(12) NOT NULL CONSTRAINT CK_Orders_Status CHECK (Status IN
                  ('Placed','Confirmed','Rejected','Preparing','Ready','OnTheWay','Delivered','Cancelled','Failed')),
    ItemsSubtotal DECIMAL(12,0) NOT NULL,
    DeliveryFee   DECIMAL(12,0) NOT NULL,
    Surcharge     DECIMAL(12,0) NOT NULL,
    Discount      DECIMAL(12,0) NOT NULL,
    Total         DECIMAL(12,0) NOT NULL,
    DistanceKm    DECIMAL(5,2)  NOT NULL,
    RejectReason  NVARCHAR(20)  NULL CONSTRAINT CK_Orders_Reason CHECK (RejectReason IN ('TooBusy','ItemUnavailable','Other')),
    RejectNote    NVARCHAR(200) NULL,
    ConfirmedAt   DATETIME2 NULL,
    DeliveredAt   DATETIME2 NULL,
    CONSTRAINT CK_Orders_Total  CHECK (Total = ItemsSubtotal + DeliveryFee + Surcharge - Discount),  -- NFR3
    CONSTRAINT CK_Orders_Reject CHECK (Status <> 'Rejected' OR RejectReason IS NOT NULL)
);

CREATE TABLE OrderLine (
    OrderLineId INT IDENTITY(1,1) PRIMARY KEY,
    OrderId     INT NOT NULL REFERENCES Orders(OrderId),
    ItemId      INT NOT NULL REFERENCES MenuItem(ItemId),
    Quantity    INT NOT NULL CONSTRAINT CK_Line_Qty CHECK (Quantity > 0),
    UnitPrice   DECIMAL(12,0) NOT NULL,                       -- copied from MenuItem when the order is placed
    LineTotal   AS (Quantity * UnitPrice) PERSISTED,
    CONSTRAINT UQ_Line_Order_Item UNIQUE (OrderId, ItemId)
);

CREATE TABLE Payment (
    PaymentId INT IDENTITY(1,1) PRIMARY KEY,
    OrderId   INT NOT NULL CONSTRAINT UQ_Payment_Order UNIQUE REFERENCES Orders(OrderId),
    Method    NVARCHAR(10) NOT NULL CONSTRAINT CK_Pay_Method CHECK (Method IN ('Cash','Card','EWallet')),
    Status    NVARCHAR(15) NOT NULL CONSTRAINT CK_Pay_Status CHECK (Status IN ('Pending','Paid','Refunded','RefundPending')),
    Amount    DECIMAL(12,0) NOT NULL
);

-- Supports NFR5 (every status change stored with its time). Not a domain class: a technical table.
CREATE TABLE OrderStatusLog (
    LogId     INT IDENTITY(1,1) PRIMARY KEY,
    OrderId   INT NOT NULL REFERENCES Orders(OrderId),
    Status    NVARCHAR(12) NOT NULL,
    ChangedAt DATETIME2 NOT NULL CONSTRAINT DF_Log_Time DEFAULT SYSDATETIME()
);

-- Indexes for the queue (UC2) and the reports (UC4, NFR9)
CREATE INDEX IX_Orders_Hub_Status ON Orders(HubId, Status, PlacedAt);
CREATE INDEX IX_Orders_PlacedAt   ON Orders(PlacedAt) INCLUDE (HubId, Status, Total, DeliveredAt);
GO

-- Hub load = active orders (Confirmed or Preparing), A-04. Derived, never stored.
CREATE VIEW vw_HubLoad AS
SELECT h.HubId, h.Name, h.Capacity,
       COUNT(o.OrderId) AS ActiveOrders
FROM Hub h
LEFT JOIN Orders o ON o.HubId = h.HubId AND o.Status IN ('Confirmed','Preparing')
GROUP BY h.HubId, h.Name, h.Capacity;
GO
