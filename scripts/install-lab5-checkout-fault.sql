\set ON_ERROR_STOP on

CREATE OR REPLACE FUNCTION lab5_test_fail_after_borrowing_insert()
RETURNS trigger
LANGUAGE plpgsql
AS $$
BEGIN
    IF NEW."EquipmentId" = (
        SELECT "Id" FROM "Equipment" WHERE "EquipmentIdentifier" = 'EQ-006'
    ) THEN
        RAISE EXCEPTION 'Lab 5 disposable checkout fault injection.'
            USING ERRCODE = 'P0001';
    END IF;
    RETURN NEW;
END;
$$;

DROP TRIGGER IF EXISTS lab5_test_checkout_failure ON "Borrowings";
CREATE TRIGGER lab5_test_checkout_failure
AFTER INSERT ON "Borrowings"
FOR EACH ROW
EXECUTE FUNCTION lab5_test_fail_after_borrowing_insert();
