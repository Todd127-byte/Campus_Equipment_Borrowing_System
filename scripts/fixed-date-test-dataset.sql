\set ON_ERROR_STOP on
SET TIME ZONE 'Asia/Manila';

BEGIN;

TRUNCATE TABLE "Borrowings", "Equipment", "Students" RESTART IDENTITY CASCADE;

INSERT INTO "Students"
    ("InstitutionalStudentNumber", "NormalizedStudentNumber", "Name", "ContactInformation", "IsAllowedToBorrow", "MaximumActiveBorrowings")
VALUES
    ('ST-100', 'ST-100', 'Ada Cruz', NULL, TRUE, 3),
    ('ST-200', 'ST-200', 'Ben Diaz', NULL, FALSE, 3),
    ('ST-300', 'ST-300', 'Cara Lim', NULL, TRUE, 3),
    ('ST-400', 'ST-400', 'Dani Ong', NULL, TRUE, 3);

INSERT INTO "Equipment"
    ("EquipmentIdentifier", "NormalizedIdentifier", "Name", "Description", "IsAvailable")
VALUES
    ('EQ-001', 'EQ-001', 'Camera', NULL, FALSE),
    ('EQ-002', 'EQ-002', 'Laptop', NULL, TRUE),
    ('EQ-003', 'EQ-003', 'Projector', NULL, TRUE),
    ('EQ-004', 'EQ-004', 'Tablet', NULL, FALSE),
    ('EQ-005', 'EQ-005', 'Microphone', NULL, FALSE),
    ('EQ-006', 'EQ-006', 'Tripod', NULL, TRUE),
    ('EQ-007', 'EQ-007', 'Speaker', NULL, TRUE);

WITH reference_clock AS
(
    SELECT DATE '2026-11-15' AS local_day
),
checkout_batches AS
(
    SELECT gen_random_uuid() AS ada_camera,
           gen_random_uuid() AS ada_projector,
           gen_random_uuid() AS cara_checkout
),
specs (student_number, equipment_code, borrowed_offset, expected_offset, returned_offset, status, batch_name) AS
(
    VALUES
        ('ST-100', 'EQ-001', -9, -1, NULL::integer, 0, 'ada_camera'),
        ('ST-100', 'EQ-003', -8,  2, -2,            1, 'ada_projector'),
        ('ST-300', 'EQ-004', -7,  2, NULL::integer, 0, 'cara_checkout'),
        ('ST-300', 'EQ-005', -7,  2, NULL::integer, 0, 'cara_checkout')
),
resolved AS
(
    SELECT s."Id" AS student_id,
           e."Id" AS equipment_id,
           specs.borrowed_offset,
           specs.expected_offset,
           specs.returned_offset,
           specs.status,
           CASE specs.batch_name
               WHEN 'ada_camera' THEN checkout_batches.ada_camera
               WHEN 'ada_projector' THEN checkout_batches.ada_projector
               ELSE checkout_batches.cara_checkout
           END AS batch_id
    FROM specs
    JOIN "Students" s ON s."InstitutionalStudentNumber" = specs.student_number
    JOIN "Equipment" e ON e."EquipmentIdentifier" = specs.equipment_code
    CROSS JOIN checkout_batches
)
INSERT INTO "Borrowings"
    ("Id", "CheckoutBatchId", "StudentId", "EquipmentId", "DateBorrowed", "ExpectedReturnDate", "ActualReturnDate", "Status")
SELECT gen_random_uuid(),
       batch_id,
       student_id,
       equipment_id,
       ((reference_clock.local_day + borrowed_offset)::timestamp AT TIME ZONE 'UTC'),
       ((reference_clock.local_day + expected_offset)::timestamp AT TIME ZONE 'UTC'),
       CASE WHEN returned_offset IS NULL THEN NULL
            ELSE ((reference_clock.local_day + returned_offset)::timestamp AT TIME ZONE 'UTC')
       END,
       status
FROM resolved
CROSS JOIN reference_clock;

COMMIT;
