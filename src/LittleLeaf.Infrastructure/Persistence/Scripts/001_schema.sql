-- =========================================================
-- LITTLELEAF DATABASE SCHEMA
-- PostgreSQL
-- =========================================================

CREATE EXTENSION IF NOT EXISTS pgcrypto;

-- 1. USERS
CREATE TABLE IF NOT EXISTS users (
    user_id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    first_name VARCHAR(100) NOT NULL,
    last_name VARCHAR(100),
    email VARCHAR(255) NOT NULL UNIQUE,
    mobile_number VARCHAR(20),
    google_subject VARCHAR(255) UNIQUE,
    profile_image_url TEXT,
    role VARCHAR(30) NOT NULL DEFAULT 'USER'
        CHECK (role IN ('USER', 'ADMIN')),
    account_status VARCHAR(30) NOT NULL DEFAULT 'ACTIVE'
        CHECK (account_status IN ('ACTIVE', 'INACTIVE', 'SUSPENDED')),
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

-- 2. USER ADDRESSES
CREATE TABLE IF NOT EXISTS user_addresses (
    address_id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    user_id UUID NOT NULL REFERENCES users(user_id),
    address_line1 VARCHAR(255) NOT NULL,
    address_line2 VARCHAR(255),
    city VARCHAR(100) NOT NULL,
    state VARCHAR(100),
    country VARCHAR(100) NOT NULL,
    postal_code VARCHAR(20),
    latitude NUMERIC(10,7),
    longitude NUMERIC(10,7),
    is_default BOOLEAN NOT NULL DEFAULT FALSE,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),

    CHECK (latitude IS NULL OR latitude BETWEEN -90 AND 90),
    CHECK (longitude IS NULL OR longitude BETWEEN -180 AND 180)
);

CREATE INDEX IF NOT EXISTS idx_user_addresses_user_id
    ON user_addresses(user_id);

-- 3. BOOKS
CREATE TABLE IF NOT EXISTS books (
    book_id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    title VARCHAR(300) NOT NULL,
    author VARCHAR(255) NOT NULL,
    isbn VARCHAR(20),
    genre VARCHAR(100),
    description TEXT,
    cover_image_url TEXT,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX IF NOT EXISTS idx_books_title ON books(title);
CREATE INDEX IF NOT EXISTS idx_books_author ON books(author);
CREATE INDEX IF NOT EXISTS idx_books_isbn ON books(isbn);
CREATE INDEX IF NOT EXISTS idx_books_genre ON books(genre);

-- 4. BOOK LISTINGS
CREATE TABLE IF NOT EXISTS book_listings (
    listing_id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    book_id UUID NOT NULL REFERENCES books(book_id),
    owner_id UUID NOT NULL REFERENCES users(user_id),
    pickup_address_id UUID REFERENCES user_addresses(address_id),

    condition VARCHAR(30) NOT NULL
        CHECK (condition IN ('NEW', 'LIKE_NEW', 'GOOD', 'FAIR')),

    book_cost NUMERIC(12,2) NOT NULL DEFAULT 0
        CHECK (book_cost >= 0),

    rental_amount NUMERIC(12,2) NOT NULL
        CHECK (rental_amount > 0),

    rental_frequency VARCHAR(30) NOT NULL
        CHECK (rental_frequency IN ('DAILY', 'WEEKLY', 'BI_WEEKLY', 'MONTHLY')),

    deposit_amount NUMERIC(12,2) NOT NULL DEFAULT 0
        CHECK (deposit_amount >= 0),

    total_quantity INTEGER NOT NULL
        CHECK (total_quantity > 0),

    available_quantity INTEGER NOT NULL
        CHECK (available_quantity >= 0),

    status VARCHAR(30) NOT NULL DEFAULT 'DRAFT'
        CHECK (status IN ('DRAFT', 'ACTIVE', 'INACTIVE')),

    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),

    CHECK (available_quantity <= total_quantity)
);

CREATE INDEX IF NOT EXISTS idx_listings_book_id ON book_listings(book_id);
CREATE INDEX IF NOT EXISTS idx_listings_owner_id ON book_listings(owner_id);
CREATE INDEX IF NOT EXISTS idx_listings_status ON book_listings(status);
CREATE INDEX IF NOT EXISTS idx_listings_rental_amount ON book_listings(rental_amount);

-- 5. LISTING IMAGES
CREATE TABLE IF NOT EXISTS listing_images (
    image_id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    listing_id UUID NOT NULL
        REFERENCES book_listings(listing_id) ON DELETE CASCADE,
    image_url TEXT NOT NULL,
    storage_key TEXT,
    display_order INTEGER NOT NULL DEFAULT 0,
    is_cover BOOLEAN NOT NULL DEFAULT FALSE,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX IF NOT EXISTS idx_listing_images_listing_id
    ON listing_images(listing_id);

-- 6. RENTALS
CREATE TABLE IF NOT EXISTS rentals (
    rental_id UUID PRIMARY KEY DEFAULT gen_random_uuid(),

    listing_id UUID NOT NULL REFERENCES book_listings(listing_id),
    renter_id UUID NOT NULL REFERENCES users(user_id),
    owner_id UUID NOT NULL REFERENCES users(user_id),

    quantity INTEGER NOT NULL CHECK (quantity > 0),

    rental_frequency VARCHAR(30) NOT NULL
        CHECK (rental_frequency IN ('DAILY', 'WEEKLY', 'BI_WEEKLY', 'MONTHLY')),

    rental_period_count INTEGER NOT NULL
        CHECK (rental_period_count > 0),

    rental_start_date DATE NOT NULL,
    expected_return_date DATE NOT NULL,
    actual_handover_date TIMESTAMPTZ,
    actual_return_date TIMESTAMPTZ,

    rental_amount_per_period NUMERIC(12,2) NOT NULL
        CHECK (rental_amount_per_period > 0),

    deposit_per_copy NUMERIC(12,2) NOT NULL
        CHECK (deposit_per_copy >= 0),

    rental_total NUMERIC(12,2) NOT NULL
        CHECK (rental_total >= 0),

    deposit_total NUMERIC(12,2) NOT NULL
        CHECK (deposit_total >= 0),

    total_payable NUMERIC(12,2) NOT NULL
        CHECK (total_payable >= 0),

    status VARCHAR(30) NOT NULL DEFAULT 'REQUESTED'
        CHECK (status IN (
            'REQUESTED',
            'APPROVED',
            'ACTIVE',
            'RETURNED',
            'REJECTED',
            'CANCELLED',
            'OVERDUE'
        )),

    requested_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    approved_at TIMESTAMPTZ,
    rejected_at TIMESTAMPTZ,
    cancelled_at TIMESTAMPTZ,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),

    CHECK (renter_id <> owner_id),
    CHECK (expected_return_date > rental_start_date),
    CHECK (total_payable = rental_total + deposit_total)
);

CREATE INDEX IF NOT EXISTS idx_rentals_listing_id ON rentals(listing_id);
CREATE INDEX IF NOT EXISTS idx_rentals_renter_id ON rentals(renter_id);
CREATE INDEX IF NOT EXISTS idx_rentals_owner_id ON rentals(owner_id);
CREATE INDEX IF NOT EXISTS idx_rentals_status ON rentals(status);
CREATE INDEX IF NOT EXISTS idx_rentals_expected_return_date
    ON rentals(expected_return_date);

-- 7. RENTAL STATUS HISTORY
CREATE TABLE IF NOT EXISTS rental_status_history (
    history_id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    rental_id UUID NOT NULL
        REFERENCES rentals(rental_id) ON DELETE CASCADE,
    previous_status VARCHAR(30),
    new_status VARCHAR(30) NOT NULL,
    changed_by UUID REFERENCES users(user_id),
    remarks TEXT,
    changed_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX IF NOT EXISTS idx_rental_history_rental_id
    ON rental_status_history(rental_id);

-- 8. PAYMENTS
CREATE TABLE IF NOT EXISTS payments (
    payment_id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    rental_id UUID NOT NULL REFERENCES rentals(rental_id),
    user_id UUID NOT NULL REFERENCES users(user_id),

    payment_type VARCHAR(30) NOT NULL
        CHECK (payment_type IN ('RENTAL_CHARGE', 'DEPOSIT', 'REFUND')),

    amount NUMERIC(12,2) NOT NULL CHECK (amount > 0),

    payment_status VARCHAR(30) NOT NULL DEFAULT 'PENDING'
        CHECK (payment_status IN (
            'PENDING',
            'PAID',
            'FAILED',
            'REFUND_PENDING',
            'REFUNDED',
            'PARTIALLY_REFUNDED',
            'WITHHELD'
        )),

    payment_method VARCHAR(50),
    provider_reference VARCHAR(255),
    paid_at TIMESTAMPTZ,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX IF NOT EXISTS idx_payments_rental_id ON payments(rental_id);
CREATE INDEX IF NOT EXISTS idx_payments_user_id ON payments(user_id);
CREATE INDEX IF NOT EXISTS idx_payments_status ON payments(payment_status);

-- 9. PAYMENT TRANSACTIONS
CREATE TABLE IF NOT EXISTS payment_transactions (
    transaction_id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    payment_id UUID NOT NULL
        REFERENCES payments(payment_id),
    transaction_type VARCHAR(30) NOT NULL
        CHECK (transaction_type IN ('CHARGE', 'REFUND')),
    amount NUMERIC(12,2) NOT NULL CHECK (amount > 0),
    transaction_status VARCHAR(30) NOT NULL
        CHECK (transaction_status IN ('PENDING', 'SUCCESS', 'FAILED')),
    provider_reference VARCHAR(255),
    transaction_date TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    remarks TEXT
);

CREATE INDEX IF NOT EXISTS idx_payment_transactions_payment_id
    ON payment_transactions(payment_id);

-- 10. NOTIFICATIONS
CREATE TABLE IF NOT EXISTS notifications (
    notification_id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    user_id UUID NOT NULL REFERENCES users(user_id),
    title VARCHAR(200) NOT NULL,
    message TEXT NOT NULL,
    notification_type VARCHAR(50) NOT NULL,
    reference_id UUID,
    is_read BOOLEAN NOT NULL DEFAULT FALSE,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    read_at TIMESTAMPTZ
);

CREATE INDEX IF NOT EXISTS idx_notifications_user_id_created_at
    ON notifications(user_id, created_at DESC);

-- 11. REPORTS
CREATE TABLE IF NOT EXISTS reports (
    report_id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    reported_by UUID NOT NULL REFERENCES users(user_id),
    listing_id UUID REFERENCES book_listings(listing_id),
    reason VARCHAR(100) NOT NULL,
    description TEXT,
    status VARCHAR(30) NOT NULL DEFAULT 'OPEN'
        CHECK (status IN ('OPEN', 'UNDER_REVIEW', 'RESOLVED', 'REJECTED')),
    reviewed_by UUID REFERENCES users(user_id),
    reviewed_at TIMESTAMPTZ,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX IF NOT EXISTS idx_reports_status ON reports(status);
CREATE INDEX IF NOT EXISTS idx_reports_listing_id ON reports(listing_id);

-- 12. GENRES (lookup for book genre dropdowns)
CREATE TABLE IF NOT EXISTS genres (
    genre_id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    name VARCHAR(100) NOT NULL UNIQUE,
    is_active BOOLEAN NOT NULL DEFAULT TRUE,
    display_order INT NOT NULL DEFAULT 0,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX IF NOT EXISTS idx_genres_active_order
    ON genres(is_active, display_order, name);

INSERT INTO genres (name, display_order) VALUES
    ('Adventure', 1),
    ('Fantasy', 2),
    ('Fiction', 3),
    ('Non-Fiction', 4),
    ('Children', 5),
    ('Science', 6),
    ('Biography', 7),
    ('Mystery', 8),
    ('Romance', 9),
    ('Education', 10),
    ('Self-help', 11),
    ('Technology', 12),
    ('Suspense', 13),
    ('Court Room', 14),
    ('Motivational', 15),
    ('Other', 99)
ON CONFLICT (name) DO NOTHING;

-- 13. COMMUNITIES
CREATE TABLE IF NOT EXISTS communities (
    community_id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    name VARCHAR(150) NOT NULL UNIQUE,
    description TEXT,
    address_line1 VARCHAR(255) NOT NULL,
    city VARCHAR(100) NOT NULL,
    state VARCHAR(100),
    postal_code VARCHAR(20),
    country VARCHAR(100) NOT NULL DEFAULT 'India',
    latitude NUMERIC(10,7),
    longitude NUMERIC(10,7),
    is_active BOOLEAN NOT NULL DEFAULT TRUE,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),

    CHECK (latitude IS NULL OR latitude BETWEEN -90 AND 90),
    CHECK (longitude IS NULL OR longitude BETWEEN -180 AND 180)
);

CREATE INDEX IF NOT EXISTS idx_communities_active_name
    ON communities(is_active, name);

ALTER TABLE users
    ADD COLUMN IF NOT EXISTS community_id UUID NULL REFERENCES communities(community_id);

ALTER TABLE users
    ADD COLUMN IF NOT EXISTS whatsapp_notifications_enabled BOOLEAN NOT NULL DEFAULT FALSE;

CREATE INDEX IF NOT EXISTS idx_users_community_id ON users(community_id);

INSERT INTO communities (
    name, description, address_line1, city, state, postal_code, country, latitude, longitude, is_active
) VALUES
    (
        'The Regent',
        NULL,
        'Opp New Muncipal Office, Old Mumbai Highway, Serilingampalle',
        'Hyderabad',
        'Telangana',
        '500019',
        'India',
        17.4932000,
        78.3180000,
        TRUE
    )
ON CONFLICT (name) DO NOTHING;

-- 14. COMMUNITY REQUESTS
CREATE TABLE IF NOT EXISTS community_requests (
    request_id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    requested_by_user_id UUID NOT NULL REFERENCES users(user_id) ON DELETE CASCADE,
    name VARCHAR(150) NOT NULL,
    description TEXT,
    address_line1 VARCHAR(255) NOT NULL,
    city VARCHAR(100) NOT NULL,
    state VARCHAR(100),
    postal_code VARCHAR(20),
    country VARCHAR(100) NOT NULL DEFAULT 'India',
    latitude NUMERIC(10,7),
    longitude NUMERIC(10,7),
    status VARCHAR(20) NOT NULL DEFAULT 'PENDING' CHECK (status IN ('PENDING', 'APPROVED', 'REJECTED')),
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    reviewed_at TIMESTAMPTZ,
    reviewed_by_user_id UUID NULL REFERENCES users(user_id),

    CHECK (latitude IS NULL OR latitude BETWEEN -90 AND 90),
    CHECK (longitude IS NULL OR longitude BETWEEN -180 AND 180)
);

CREATE INDEX IF NOT EXISTS idx_community_requests_status
    ON community_requests(status, created_at DESC);

-- 15. EMAIL TEMPLATES
-- Placeholders: {{Name}} (HTML-encoded in html_body) and optional sections {{#Name}}...{{/Name}} (rendered only when Name has a value).
CREATE TABLE IF NOT EXISTS email_templates (
    template_id UUID NOT NULL DEFAULT gen_random_uuid(),
    template_key VARCHAR(100) NOT NULL,
    subject VARCHAR(300) NOT NULL,
    html_body TEXT NOT NULL,
    plain_text_body TEXT NULL,
    is_active BOOLEAN NOT NULL DEFAULT TRUE,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    CONSTRAINT pk_email_templates PRIMARY KEY (template_id),
    CONSTRAINT uq_email_templates_key UNIQUE (template_key)
);

-- Upgrade from the earlier shape (template_key primary key, single body column). No-op on fresh databases.
DO $$
BEGIN
    IF EXISTS (SELECT 1 FROM information_schema.columns
               WHERE table_name = 'email_templates' AND column_name = 'body') THEN
        ALTER TABLE email_templates RENAME COLUMN body TO html_body;
    END IF;

    IF NOT EXISTS (SELECT 1 FROM information_schema.columns
                   WHERE table_name = 'email_templates' AND column_name = 'template_id') THEN
        ALTER TABLE email_templates DROP CONSTRAINT IF EXISTS email_templates_pkey;
        ALTER TABLE email_templates ADD COLUMN template_id UUID NOT NULL DEFAULT gen_random_uuid();
        ALTER TABLE email_templates ADD CONSTRAINT pk_email_templates PRIMARY KEY (template_id);
        ALTER TABLE email_templates ADD CONSTRAINT uq_email_templates_key UNIQUE (template_key);
    END IF;

    IF NOT EXISTS (SELECT 1 FROM information_schema.columns
                   WHERE table_name = 'email_templates' AND column_name = 'plain_text_body') THEN
        ALTER TABLE email_templates ADD COLUMN plain_text_body TEXT NULL;
    END IF;
END $$;

-- The earlier single welcome template is replaced by WELCOME_USER below.
DELETE FROM email_templates WHERE template_key = 'WELCOME_EMAIL';

-- Seed default templates. Insert only when the key does not exist, so edits made in the database are preserved.
INSERT INTO email_templates (template_key, subject, html_body, plain_text_body, is_active)
VALUES
(
    'WELCOME_USER',
    'Welcome to {{AppName}}!',
    $html$<p>Hi {{FirstName}},</p>
<p>Thank you for registering with {{AppName}}! We are delighted to welcome you to our community of book lovers.</p>
<p>Books open doors to new worlds, spark fresh ideas, and stay with us long after the last page is turned. Every story shared within a community brings neighbours closer together and keeps the joy of reading alive.</p>
<p>Happy reading!</p>
<p>Warm regards,<br/>{{AppName}} Admin Team</p>$html$,
    $txt$Hi {{FirstName}},

Thank you for registering with {{AppName}}! We are delighted to welcome you to our community of book lovers.

Books open doors to new worlds, spark fresh ideas, and stay with us long after the last page is turned. Every story shared within a community brings neighbours closer together and keeps the joy of reading alive.

Happy reading!

Warm regards,
{{AppName}} Admin Team$txt$,
    TRUE
),
(
    'RENTAL_REQUESTED',
    '{{AppName}}: New Rental Request for "{{BookTitle}}"',
    $html$<p>Hello,</p>
<p><strong>{{RequesterName}}</strong> has requested to rent <strong>"{{BookTitle}}"</strong> on {{AppName}}.</p>
<h3>Book details</h3>
<table cellpadding="4" cellspacing="0">
<tr><td>Title</td><td>{{BookTitle}}</td></tr>
<tr><td>Author</td><td>{{BookAuthor}}</td></tr>
<tr><td>Condition</td><td>{{BookCondition}}</td></tr>
</table>
<h3>Pricing details</h3>
<table cellpadding="4" cellspacing="0">
<tr><td>Book cost</td><td>{{BookCost}}</td></tr>
<tr><td>Rental</td><td>{{RentalAmount}}{{#RentalFrequency}} ({{RentalFrequency}}){{/RentalFrequency}}</td></tr>
<tr><td>Deposit</td><td>{{DepositAmount}}</td></tr>
<tr><td>Total payable</td><td>{{TotalPayable}}</td></tr>
<tr><td>Quantity</td><td>{{Quantity}}</td></tr>
<tr><td>Rental period</td><td>{{StartDate}} to {{ExpectedReturnDate}}</td></tr>
</table>
<h3>Book owner</h3>
<table cellpadding="4" cellspacing="0">
<tr><td>Name</td><td>{{OwnerName}}</td></tr>
<tr><td>Email</td><td>{{OwnerEmail}}</td></tr>
<tr><td>Mobile</td><td>{{OwnerPhone}}</td></tr>
<tr><td>Community</td><td>{{OwnerCommunity}}</td></tr>
<tr><td>Address</td><td>{{OwnerAddress}}</td></tr>
</table>
<h3>Requester (borrower)</h3>
<table cellpadding="4" cellspacing="0">
<tr><td>Name</td><td>{{RequesterName}}</td></tr>
<tr><td>Email</td><td>{{RequesterEmail}}</td></tr>
<tr><td>Mobile</td><td>{{RequesterPhone}}</td></tr>
<tr><td>Community</td><td>{{RequesterCommunity}}</td></tr>
<tr><td>Address</td><td>{{RequesterAddress}}</td></tr>
</table>
<h3>Rental reference</h3>
<p>Rental ID: {{RentalId}}</p>
<p>Thank you,<br/>{{AppName}} Team</p>$html$,
    $txt$Hello,

{{RequesterName}} has requested to rent "{{BookTitle}}" on {{AppName}}.

BOOK DETAILS
Title: {{BookTitle}}
Author: {{BookAuthor}}
Condition: {{BookCondition}}

PRICING DETAILS
Book cost: {{BookCost}}
Rental: {{RentalAmount}}{{#RentalFrequency}} ({{RentalFrequency}}){{/RentalFrequency}}
Deposit: {{DepositAmount}}
Total payable: {{TotalPayable}}
Quantity: {{Quantity}}
Rental period: {{StartDate}} to {{ExpectedReturnDate}}

BOOK OWNER
Name: {{OwnerName}}
Email: {{OwnerEmail}}
Mobile: {{OwnerPhone}}
Community: {{OwnerCommunity}}
Address: {{OwnerAddress}}

REQUESTER (BORROWER)
Name: {{RequesterName}}
Email: {{RequesterEmail}}
Mobile: {{RequesterPhone}}
Community: {{RequesterCommunity}}
Address: {{RequesterAddress}}

RENTAL REFERENCE
Rental ID: {{RentalId}}

Thank you,
{{AppName}} Team$txt$,
    TRUE
),
(
    'RENTAL_APPROVED',
    '{{AppName}}: Your rental request for "{{BookTitle}}" was approved',
    $html$<p>Hi {{RequesterName}},</p>
<p>Good news! <strong>{{OwnerName}}</strong> has approved your rental request for <strong>"{{BookTitle}}"</strong>.</p>
{{#Remarks}}<p><strong>Note from owner:</strong> {{Remarks}}</p>{{/Remarks}}
<h3>Owner details</h3>
<table cellpadding="4" cellspacing="0">
<tr><td>Name</td><td>{{OwnerName}}</td></tr>
<tr><td>Mobile</td><td>{{OwnerPhone}}</td></tr>
<tr><td>Community</td><td>{{OwnerCommunity}}</td></tr>
<tr><td>Address</td><td>{{OwnerAddress}}</td></tr>
</table>
<h3>Payment</h3>
<table cellpadding="4" cellspacing="0">
<tr><td>Rental amount</td><td>{{RentalAmount}}</td></tr>
<tr><td>Deposit</td><td>{{DepositAmount}}</td></tr>
</table>
<p>Please contact the owner to arrange pickup. Happy reading!</p>
<p>{{AppName}} Team</p>$html$,
    $txt$Hi {{RequesterName}},

Good news! {{OwnerName}} has approved your rental request for "{{BookTitle}}".
{{#Remarks}}
Note from owner: {{Remarks}}
{{/Remarks}}
OWNER DETAILS
Name: {{OwnerName}}
Mobile: {{OwnerPhone}}
Community: {{OwnerCommunity}}
Address: {{OwnerAddress}}

PAYMENT
Rental amount: {{RentalAmount}}
Deposit: {{DepositAmount}}

Please contact the owner to arrange pickup. Happy reading!

{{AppName}} Team$txt$,
    TRUE
),
(
    'RENTAL_REJECTED',
    '{{AppName}}: Your rental request for "{{BookTitle}}" was not approved',
    $html$<p>Hi {{RequesterName}},</p>
<p>Unfortunately, <strong>{{OwnerName}}</strong> has declined your rental request for <strong>"{{BookTitle}}"</strong>.</p>
{{#Remarks}}<p><strong>Reason from owner:</strong> {{Remarks}}</p>{{/Remarks}}
<p>You can browse other books available in your community on {{AppName}}.</p>
<p>{{AppName}} Team</p>$html$,
    $txt$Hi {{RequesterName}},

Unfortunately, {{OwnerName}} has declined your rental request for "{{BookTitle}}".
{{#Remarks}}
Reason from owner: {{Remarks}}
{{/Remarks}}
You can browse other books available in your community on {{AppName}}.

{{AppName}} Team$txt$,
    TRUE
)
ON CONFLICT (template_key) DO NOTHING;

-- Promote selected emails to ADMIN (no public admin signup). Edit list as needed.
UPDATE users
SET role = 'ADMIN',
    updated_at = NOW()
WHERE LOWER(email) = LOWER('vkkishore.s@gmail.com');
