-- Run against your local ApexPost training database after reconnect.
-- Replace the placeholder with the device GUID shown in your own SQL rows.
-- Do not run DELETE or change any record to fabricate evidence.
DECLARE @device uniqueidentifier = '00000000-0000-4000-8000-000000000101';
SELECT Id, TrackingNumber, Condition, IdempotencyKey, DeviceId, CapturedAt
FROM dbo.Intakes
WHERE DeviceId = @device
ORDER BY CapturedAt;

SELECT IdempotencyKey, COUNT(*) AS RowsPerKey
FROM dbo.Intakes
WHERE DeviceId = @device
GROUP BY IdempotencyKey;

SELECT Id AS IdempotencyKey, DeviceId, StatusCode, CreatedAtUtc
FROM dbo.IdempotencyKeys
WHERE DeviceId = @device
ORDER BY CreatedAtUtc;
