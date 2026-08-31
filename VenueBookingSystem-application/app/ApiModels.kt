package com.example.venue_booking_app

data class LoginRequest(
    val email: String,
    val password: String
)

data class LoginResponse(
    val token: String,
    val user: UserResponse
)

data class RegisterRequest(
    val firstName: String,
    val lastName: String,
    val email: String,
    val password: String
)

data class RegisterResponse(
    val message: String
)

data class UserResponse(
    val userId: Int,
    val fullName: String,
    val email: String,
    val role: String
)

data class RoomResponse(
    val roomId: Int,
    val roomName: String,
    val roomCode: String?,
    val location: String?,
    val capacity: Int,
    val roomType: String?,
    val features: List<String>?,
    val isAvailable: Boolean
)

data class BookingResponse(
    val bookingId: Int,
    val roomName: String,
    val bookingDate: String,
    val startTime: String,
    val endTime: String,
    val status: String
)