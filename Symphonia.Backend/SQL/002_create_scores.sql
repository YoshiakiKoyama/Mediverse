-- Personal records only. Guest performances stay on the device.
CREATE TABLE scores (
    -- Unity assigns one UUID per performance and reuses it on every retry.
    id BINARY(16) PRIMARY KEY,
    user_id BINARY(16) NOT NULL,
    -- Uppercase SHA-256 of the MIDI bytes, matching SongData.CalculateId.
    song_id CHAR(64) CHARACTER SET ascii COLLATE ascii_bin NOT NULL,

    perfect_count INT NOT NULL,
    great_count INT NOT NULL,
    good_count INT NOT NULL,
    miss_count INT NOT NULL,
    max_combo INT NOT NULL,

    -- The API calculates the percentage and grade from the judgment counts.
    accuracy DOUBLE NOT NULL,
    grade CHAR(1) CHARACTER SET ascii COLLATE ascii_bin NOT NULL,
    -- UTC completion time from Unity, including plays synchronized later.
    played_at DATETIME(3) NOT NULL,

    CONSTRAINT fk_scores_user FOREIGN KEY (user_id) REFERENCES users(id),
    CONSTRAINT chk_scores_counts CHECK (
        perfect_count >= 0 AND great_count >= 0 AND good_count >= 0 AND miss_count >= 0
        AND perfect_count + great_count + good_count + miss_count > 0
    ),
    CONSTRAINT chk_scores_combo CHECK (
        max_combo BETWEEN 0 AND perfect_count + great_count + good_count
    ),
    CONSTRAINT chk_scores_accuracy CHECK (accuracy BETWEEN 0 AND 100),
    CONSTRAINT chk_scores_grade CHECK (grade IN ('S', 'A', 'B', 'C', 'D')),

    -- The sync transaction keeps the first 10 in this order for each player and song.
    -- Equal accuracy favors earlier plays, then UUID to break timestamp ties.
    INDEX ix_scores_personal_best (user_id, song_id, accuracy DESC, played_at ASC, id ASC)
) ENGINE=InnoDB;
