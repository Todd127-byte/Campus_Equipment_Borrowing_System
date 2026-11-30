\set ON_ERROR_STOP on

CREATE OR REPLACE FUNCTION fail_after_borrowing_insert()
RETURNS trigger
LANGUAGE plpgsql
AS $$
BEGIN
    IF NEW."EquipmentId" = (
        SELECT "Id" FROM "Equipment" WHERE "EquipmentIdentifier" = 'EQ-006'
    ) THEN
        RAISE EXCEPTION 'Controlled disposable checkout fault injection.'
            USING ERRCODE = 'P0001';
    END IF;
    RETURN NEW;
END;
$$;

DROP TRIGGER IF EXISTS checkout_fault_after_insert ON "Borrowings";
CREATE TRIGGER checkout_fault_after_insert
AFTER INSERT ON "Borrowings"
FOR EACH ROW
EXECUTE FUNCTION fail_after_borrowing_insert();
