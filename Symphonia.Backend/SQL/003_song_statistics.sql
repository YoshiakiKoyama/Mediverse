-- One row per account and MIDI hash. Checkpoints replace previous device totals.
CREATE TABLE user_song_statistics (
    user_id BINARY(16) NOT NULL,
    song_id CHAR(64) CHARACTER SET ascii COLLATE ascii_bin NOT NULL,
    plays BIGINT NOT NULL,
    accuracy_sum DOUBLE NOT NULL,
    best_accuracy DOUBLE NOT NULL,
    highest_combo INT NOT NULL,
    s_ranks BIGINT NOT NULL,
    perfect BIGINT NOT NULL,
    great BIGINT NOT NULL,
    good BIGINT NOT NULL,
    miss BIGINT NOT NULL,
    first_played DATETIME(3) NOT NULL,
    last_played DATETIME(3) NOT NULL,
    checkpoints JSON NOT NULL,
    legacy_ids JSON NOT NULL,
    PRIMARY KEY (user_id, song_id),
    FOREIGN KEY (user_id) REFERENCES users(id)
) ENGINE=InnoDB;

-- Remember the original UUIDs even if a later score pushes them out of the top ten.
INSERT INTO user_song_statistics
SELECT user_id, song_id, COUNT(*), SUM(accuracy), MAX(accuracy), MAX(max_combo),
       SUM(grade = 'S'), SUM(perfect_count), SUM(great_count), SUM(good_count),
       SUM(miss_count), MIN(played_at), MAX(played_at), JSON_OBJECT(),
       JSON_ARRAYAGG(BIN_TO_UUID(id))
FROM scores GROUP BY user_id, song_id;
