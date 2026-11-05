CREATE TABLE user_profiles(user_sub TEXT PRIMARY KEY REFERENCES users(sub),picture_url TEXT NOT NULL DEFAULT '',job_title TEXT NOT NULL DEFAULT '');
