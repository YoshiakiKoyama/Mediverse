-- Run once in the symphonia database. Keep column mappings in Models/User.cs in sync.
-- Unique constraints protect against simultaneous registrations with the same username or email.
CREATE TABLE users (
    -- The backend supplies a UUIDv7. Read it with BIN_TO_UUID(id) without byte swapping.
    id BINARY(16) PRIMARY KEY,
    username VARCHAR(32) NOT NULL UNIQUE,
    email VARCHAR(255) NOT NULL UNIQUE,
    password_hash VARCHAR(255) NOT NULL,
    created_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    last_login_at DATETIME NULL
);
