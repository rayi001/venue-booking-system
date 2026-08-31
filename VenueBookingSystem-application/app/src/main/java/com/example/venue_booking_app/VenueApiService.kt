package com.example.venue_booking_app

import retrofit2.Response
import retrofit2.http.Body
import retrofit2.http.GET
import retrofit2.http.Header
import retrofit2.http.POST

interface VenueApiService {

    @POST("api/Auth/login")
    suspend fun login(
        @Body request: LoginRequest
    ): Response<LoginResponse>

    @POST("api/Auth/register")
    suspend fun register(
        @Body request: RegisterRequest
    ): Response<RegisterResponse>

    @GET("api/rooms")
    suspend fun getRooms(
        @Header("Authorization")
        authorization: String
    ): Response<List<RoomResponse>>

    @GET("api/bookings/my")
    suspend fun getMyBookings(
        @Header("Authorization")
        authorization: String
    ): Response<List<BookingResponse>>
}