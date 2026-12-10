-- One-time, idempotent backfill of famous book covers.
-- Uses Open Library cover URLs derived from each book's ISBN (hyphens/spaces stripped).
-- ?default=false makes Open Library return 404 for unknown ISBNs so the frontend placeholder is shown.
-- Only books with no cover yet are touched; owner-set covers are never overwritten.
-- Not executed on startup. Run manually:
--   docker exec -i littleleaf-postgres psql -U littleleaf -d littleleaf < 002_backfill_book_covers.sql

UPDATE books
SET cover_image_url = 'https://covers.openlibrary.org/b/isbn/'
                      || regexp_replace(isbn, '[^0-9Xx]', '', 'g')
                      || '-L.jpg?default=false',
    updated_at = NOW()
WHERE cover_image_url IS NULL
  AND isbn IS NOT NULL
  AND regexp_replace(isbn, '[^0-9Xx]', '', 'g') <> '';
