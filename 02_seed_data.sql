-- SaigonBite OFDH - seed data (all values are invented test data, A-08, A-09, A-13)
-- Author: 524V0004 | Team F6 | Section 4.3.4 (iii)
USE SaigonBiteOFDH;
GO

INSERT AppSetting(SettingKey, SettingValue, Note) VALUES
 ('MaxDeliveryKm','7','A-03 working value'),
 ('BaseDeliveryFee','15000','A-03 working value, VND'),
 ('FreeKm','2','A-03: km included in the base fee'),
 ('FeePerKmBeyondFreeKm','5000','A-03 working value, VND'),
 ('PeakSurcharge','5000','A-14 working value, VND, windows 11:00-13:00 and 18:00-20:00'),
 ('QuietHubDiscount','0','A-05 default 0'),
 ('ReportMaxMonths','12','A-12');

INSERT Hub(Name, District, Latitude, Longitude, Capacity) VALUES
 (N'SaigonBite Hub Binh Thanh', N'Binh Thanh', 10.8031, 106.7140, 3),
 (N'SaigonBite Hub District 3', N'District 3',  10.7840, 106.6860, 5),
 (N'SaigonBite Hub Thu Duc',    N'Thu Duc',     10.8494, 106.7537, 4);

INSERT StaffUser(Name, Role, HubId) VALUES
 (N'Trần Thị Bích', 'KitchenStaff', 1),
 (N'Lê Văn Cường',  'KitchenStaff', 2),
 (N'Phạm Minh Đức', 'Admin', NULL),
 (N'Hoàng Thu Hà',  'Manager', NULL);

INSERT Customer(CustomerType, Name, Email, VietnameseMobile, PassportNo, Nationality, HotelName) VALUES
 ('Local',   N'Nguyễn Văn An', 'an.test@example.com',   '0900000001', NULL, NULL, NULL),
 ('Tourist', N'Emma Brown',    'emma.test@example.com', NULL, 'P0000001', N'United Kingdom', N'Sunrise Hotel');

INSERT Brand(NameVi, NameEn, Description) VALUES
 (N'Phở Sài Gòn',      N'Saigon Pho',     N'Pho and Vietnamese soups'),
 (N'Bánh Mì Nhà Làm',  N'Home Banh Mi',   N'Baguette sandwiches'),
 (N'Salad Xanh',       N'Green Salad',    N'Fresh salads');

INSERT MenuItem(BrandId, NameVi, NameEn, Price) VALUES
 (1, N'Phở bò tái',          N'Rare beef pho',           65000),
 (1, N'Phở gà',              N'Chicken pho',             55000),
 (1, N'Nem rán',             N'Fried spring rolls',      45000),
 (2, N'Bánh mì thịt nướng',  N'Grilled pork banh mi',    35000),
 (2, N'Bánh mì chả lụa',     N'Pork roll banh mi',       30000),
 (2, N'Bánh mì trứng ốp la', N'Fried egg banh mi',       28000),
 (3, N'Salad gà',            N'Chicken salad',           60000),
 (3, N'Salad cá hồi',        N'Salmon salad',            90000),
 (3, N'Salad rau củ',        N'Garden salad',            50000);

INSERT HubBrand(HubId, BrandId) VALUES (1,1),(1,2),(2,2),(2,3),(3,3),(3,1);

INSERT HubItemAvailability(HubId, ItemId, IsAvailable)
SELECT hb.HubId, mi.ItemId, 1
FROM HubBrand hb JOIN MenuItem mi ON mi.BrandId = hb.BrandId;
-- Chicken pho has run out at hub 1 (used in UC1 test: item unavailable)
UPDATE HubItemAvailability SET IsAvailable = 0 WHERE HubId = 1 AND ItemId = 2;

INSERT Voucher(Code, Kind, Value, MinOrder, ExpiryDate) VALUES
 ('WELCOME10','Percent', 10,  50000, '2027-06-30'),
 ('SAVE20K',  'Fixed',   20000, 100000, '2027-03-31'),
 ('OLD5',     'Percent', 5,   0,     '2026-09-30');   -- expired on purpose (UC1 test)
GO

-- Helper used only for seeding. Prices an order with the same rules as UC1, then inserts
-- the address, order, one line, payment and status log. Dropped at the end.
CREATE PROCEDURE dbo.usp_SeedOrder
    @HubId INT, @CustomerId INT, @ItemId INT, @Qty INT, @PlacedAt DATETIME2,
    @Status NVARCHAR(12), @Method NVARCHAR(10), @PayStatus NVARCHAR(15), @DistanceKm DECIMAL(5,2),
    @VoucherCode NVARCHAR(20) = NULL, @RejectReason NVARCHAR(20) = NULL, @DeliveredMinutes INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @price  DECIMAL(12,0) = (SELECT Price FROM MenuItem WHERE ItemId = @ItemId);
    DECLARE @sub    DECIMAL(12,0) = @price * @Qty;
    DECLARE @base   DECIMAL(12,0) = CAST((SELECT SettingValue FROM AppSetting WHERE SettingKey='BaseDeliveryFee') AS DECIMAL(12,0));
    DECLARE @perKm  DECIMAL(12,0) = CAST((SELECT SettingValue FROM AppSetting WHERE SettingKey='FeePerKmBeyondFreeKm') AS DECIMAL(12,0));
    DECLARE @freeKm DECIMAL(5,2)  = CAST((SELECT SettingValue FROM AppSetting WHERE SettingKey='FreeKm') AS DECIMAL(5,2));
    DECLARE @peak   DECIMAL(12,0) = CAST((SELECT SettingValue FROM AppSetting WHERE SettingKey='PeakSurcharge') AS DECIMAL(12,0));
    DECLARE @fee    DECIMAL(12,0) = @base + CAST(ROUND(@perKm * CASE WHEN @DistanceKm > @freeKm THEN @DistanceKm - @freeKm ELSE 0 END, 0) AS DECIMAL(12,0));
    DECLARE @hr     INT = DATEPART(HOUR, @PlacedAt);
    DECLARE @sur    DECIMAL(12,0) = CASE WHEN (@hr >= 11 AND @hr < 13) OR (@hr >= 18 AND @hr < 20) THEN @peak ELSE 0 END;
    DECLARE @disc   DECIMAL(12,0) = 0;
    IF @VoucherCode IS NOT NULL
        SELECT @disc = CASE WHEN Kind = 'Percent' THEN CAST(ROUND(@sub * Value / 100, 0) AS DECIMAL(12,0)) ELSE Value END
        FROM Voucher WHERE Code = @VoucherCode;
    DECLARE @total  DECIMAL(12,0) = @sub + @fee + @sur - @disc;

    DECLARE @addr INT;
    INSERT DeliveryAddress(AddressType, Street, District, Latitude, Longitude)
    SELECT CASE WHEN c.CustomerType = 'Tourist' THEN 'Hotel' ELSE 'Home' END,
           N'Seeded address for customer ' + CAST(@CustomerId AS NVARCHAR(10)),
           h.District, h.Latitude + @DistanceKm / 111.0, h.Longitude
    FROM Hub h CROSS JOIN Customer c WHERE h.HubId = @HubId AND c.CustomerId = @CustomerId;
    SET @addr = SCOPE_IDENTITY();

    DECLARE @confirmedAt DATETIME2 = CASE WHEN @Status IN ('Placed','Rejected') THEN NULL ELSE DATEADD(MINUTE, 3, @PlacedAt) END;
    DECLARE @deliveredAt DATETIME2 = CASE WHEN @Status = 'Delivered' THEN DATEADD(MINUTE, @DeliveredMinutes, @PlacedAt) ELSE NULL END;

    INSERT Orders(HubId, CustomerId, AddressId, VoucherCode, PlacedAt, Status, ItemsSubtotal, DeliveryFee, Surcharge,
                  Discount, Total, DistanceKm, RejectReason, ConfirmedAt, DeliveredAt)
    VALUES (@HubId, @CustomerId, @addr, @VoucherCode, @PlacedAt, @Status, @sub, @fee, @sur,
            @disc, @total, @DistanceKm, @RejectReason, @confirmedAt, @deliveredAt);
    DECLARE @oid INT = SCOPE_IDENTITY();

    INSERT OrderLine(OrderId, ItemId, Quantity, UnitPrice) VALUES (@oid, @ItemId, @Qty, @price);
    INSERT Payment(OrderId, Method, Status, Amount) VALUES (@oid, @Method, @PayStatus, @total);

    INSERT OrderStatusLog(OrderId, Status, ChangedAt) VALUES (@oid, 'Placed', @PlacedAt);
    IF @Status <> 'Placed'
        INSERT OrderStatusLog(OrderId, Status, ChangedAt) VALUES (@oid, @Status, ISNULL(@deliveredAt, DATEADD(MINUTE, 3, @PlacedAt)));
END
GO

-- 60 seeded history orders over about 12 months (A-09: delivery times come from seeded orders).
-- Each hub only gets items of its own brands. About 87% Delivered, 10% Failed, 3% Rejected.
DECLARE @i INT = 1;
WHILE @i <= 60
BEGIN
    DECLARE @h INT = (@i % 3) + 1;
    DECLARE @brand INT = ((@h - 1 + (@i / 3) % 2) % 3) + 1;
    DECLARE @item INT = (@brand - 1) * 3 + (@i % 3) + 1;
    DECLARE @cust INT = (@i % 2) + 1;
    DECLARE @placed DATETIME2 = DATEADD(MINUTE, (10 + (@i % 11)) * 60 + (@i * 7) % 60,
                                CAST(DATEADD(DAY, -((@i * 5) % 360), CAST('2026-12-05' AS DATE)) AS DATETIME2));
    DECLARE @status NVARCHAR(12) = CASE WHEN @i % 10 = 0 THEN 'Failed' WHEN @i % 15 = 0 THEN 'Rejected' ELSE 'Delivered' END;
    DECLARE @method NVARCHAR(10) = CASE WHEN @i % 3 = 0 THEN 'Cash' WHEN @cust = 1 THEN 'EWallet' ELSE 'Card' END;
    DECLARE @pay NVARCHAR(15) = CASE WHEN @status = 'Rejected' AND @method = 'Cash' THEN 'Pending'
                                     WHEN @status = 'Rejected' THEN 'Refunded'
                                     WHEN @status = 'Failed' AND @method = 'Cash' THEN 'Pending'
                                     ELSE 'Paid' END;
    DECLARE @km DECIMAL(5,2) = 1.5 + (@i % 6);
    DECLARE @voucher NVARCHAR(20) = CASE WHEN @i % 7 = 0 THEN 'WELCOME10' ELSE NULL END;
    DECLARE @reason NVARCHAR(20) = CASE WHEN @status = 'Rejected' THEN 'TooBusy' ELSE NULL END;
    DECLARE @qty INT = (@i % 3) + 2;
    DECLARE @mins INT = CASE WHEN @status = 'Delivered' THEN 25 + (@i * 7) % 35 ELSE NULL END;

    EXEC dbo.usp_SeedOrder @h, @cust, @item, @qty, @placed, @status, @method, @pay, @km, @voucher, @reason, @mins;
    SET @i += 1;
END
GO

-- Demo orders for UC2, today 12 Dec 2026, hub 1 (capacity 3).
-- Two Confirmed orders already count as load (2 of 3), so one more Confirm is accepted and the next is blocked.
EXEC dbo.usp_SeedOrder 1, 1, 1, 1, '2026-12-12 10:40', 'Confirmed', 'EWallet', 'Paid',    2.5;
EXEC dbo.usp_SeedOrder 1, 2, 4, 2, '2026-12-12 10:50', 'Confirmed', 'Cash',    'Pending', 3.0;
-- Four Placed orders on hub 1 (two online-paid, two cash) and one on hub 2
EXEC dbo.usp_SeedOrder 1, 1, 1, 1, '2026-12-12 11:05', 'Placed', 'EWallet', 'Paid',    3.0;
EXEC dbo.usp_SeedOrder 1, 2, 4, 3, '2026-12-12 11:08', 'Placed', 'Cash',    'Pending', 4.5, 'WELCOME10';
EXEC dbo.usp_SeedOrder 1, 2, 5, 2, '2026-12-12 11:12', 'Placed', 'Card',    'Paid',    1.5;
EXEC dbo.usp_SeedOrder 1, 1, 6, 2, '2026-12-12 11:15', 'Placed', 'Cash',    'Pending', 5.0;
EXEC dbo.usp_SeedOrder 2, 1, 9, 2, '2026-12-12 11:20', 'Placed', 'EWallet', 'Paid',    2.0;
GO

DROP PROCEDURE dbo.usp_SeedOrder;
GO
