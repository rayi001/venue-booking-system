CREATE DATABASE venue_booking;
USE venue_booking;

CREATE TABLE users (
    user_id INT AUTO_INCREMENT PRIMARY KEY,
    full_name VARCHAR(100) NOT NULL,
    email VARCHAR(150) UNIQUE NOT NULL,
    password_hash VARCHAR(255) NOT NULL,
    role ENUM('Admin', 'Staff') NOT NULL,
    status ENUM('Active', 'Inactive') DEFAULT 'Active',
    created_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP
);

CREATE TABLE rooms (
    room_id INT AUTO_INCREMENT PRIMARY KEY,
	capacity INT NOT NULL,
    location VARCHAR(100),
    is_active BOOLEAN DEFAULT TRUE,
    created_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP
);

CREATE TABLE features (
    feature_id INT AUTO_INCREMENT PRIMARY KEY,
    feature_name VARCHAR(100) UNIQUE NOT NULL
);

CREATE TABLE room_features (
    room_feature_id INT AUTO_INCREMENT PRIMARY KEY,
    room_id INT NOT NULL,
    feature_id INT NOT NULL,

    FOREIGN KEY (room_id) REFERENCES rooms(room_id),
    FOREIGN KEY (feature_id) REFERENCES features(feature_id),

    UNIQUE (room_id, feature_id)
);

CREATE TABLE timetable_entries (
    timetable_id INT AUTO_INCREMENT PRIMARY KEY,
    room_id INT NOT NULL,
    course_code VARCHAR(50),
    class_name VARCHAR(100),
    booking_date DATE NOT NULL,
    start_time TIME NOT NULL,
    end_time TIME NOT NULL,

    FOREIGN KEY (room_id) REFERENCES rooms(room_id),

    CHECK (end_time > start_time)
);

CREATE TABLE bookings (
    booking_id INT AUTO_INCREMENT PRIMARY KEY,
    user_id INT NOT NULL,
    room_id INT NOT NULL,
    booking_date DATE NOT NULL,
    start_time TIME NOT NULL,
    end_time TIME NOT NULL,
    status ENUM('Pending', 'Confirmed', 'Cancelled', 'Rejected') DEFAULT 'Confirmed',
    purpose VARCHAR(255),
    created_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP,

    FOREIGN KEY (user_id) REFERENCES users(user_id),
    FOREIGN KEY (room_id) REFERENCES rooms(room_id),

    CHECK (end_time > start_time)
);