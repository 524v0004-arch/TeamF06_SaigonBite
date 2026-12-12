-- SaigonBite OFDH - checks after running 01 and 02 (author 524V0004)
-- Compare each result with the expected value, then paste the results into your notes.
USE SaigonBiteOFDH;
GO
SELECT 'Hub' AS TableName, COUNT(*) AS Actual, 3 AS Expected FROM Hub
UNION ALL SELECT 'Brand', COUNT(*), 3 FROM Brand
UNION ALL SELECT 'MenuItem', COUNT(*), 9 FROM MenuItem
UNION ALL SELECT 'HubItemAvailability', COUNT(*), 18 FROM HubItemAvailability
UNION ALL SELECT 'Voucher', COUNT(*), 3 FROM Voucher
UNION ALL SELECT 'Orders', COUNT(*), 67 FROM Orders
UNION ALL SELECT 'OrderLine', COUNT(*), 67 FROM OrderLine
UNION ALL SELECT 'Payment', COUNT(*), 67 FROM Payment
UNION ALL SELECT 'DeliveryAddress', COUNT(*), 67 FROM DeliveryAddress
UNION ALL SELECT 'OrderStatusLog', COUNT(*), 129 FROM OrderStatusLog;

-- Orders by status: expected Delivered 52, Failed 6, Rejected 2, Confirmed 2, Placed 5
SELECT Status, COUNT(*) AS Orders FROM Orders GROUP BY Status ORDER BY Status;

-- Hub load: expected hub 1 = 2 of 3, hubs 2 and 3 = 0
SELECT * FROM vw_HubLoad;

-- UC2 queue of hub 1, oldest first: expected 4 rows
SELECT OrderId, PlacedAt, Total FROM Orders WHERE HubId = 1 AND Status = 'Placed' ORDER BY PlacedAt;

-- NFR3: expected 0 rows (the CHECK constraint also enforces it)
SELECT OrderId FROM Orders WHERE Total <> ItemsSubtotal + DeliveryFee + Surcharge - Discount;
