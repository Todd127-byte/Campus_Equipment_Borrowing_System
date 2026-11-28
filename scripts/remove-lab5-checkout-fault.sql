\set ON_ERROR_STOP on

DROP TRIGGER IF EXISTS lab5_test_checkout_failure ON "Borrowings";
DROP FUNCTION IF EXISTS lab5_test_fail_after_borrowing_insert();
