\set ON_ERROR_STOP on

DROP TRIGGER IF EXISTS checkout_fault_after_insert ON "Borrowings";
DROP FUNCTION IF EXISTS fail_after_borrowing_insert();
