package com.example.venue_booking_app.ui

import androidx.compose.runtime.*
import androidx.navigation.NavHostController
import androidx.navigation.compose.NavHost
import androidx.navigation.compose.composable
import androidx.navigation.compose.rememberNavController
import com.example.venue_booking_app.*
import kotlinx.coroutines.launch

object Routes {
    const val LOGIN = "login"
    const val REGISTER = "register"
    const val HOME = "home"
    const val ROOMS = "rooms"
    const val BOOKINGS = "bookings"
    const val PROFILE = "profile"
}

@Composable
fun venue_booking_app() {

    val navController = rememberNavController()
    val coroutineScope = rememberCoroutineScope()

    var token by remember {
        mutableStateOf("")
    }

    var currentUser by remember {
        mutableStateOf<UserResponse?>(null)
    }

    var rooms by remember {
        mutableStateOf<List<RoomResponse>>(emptyList())
    }

    var bookings by remember {
        mutableStateOf<List<BookingResponse>>(emptyList())
    }

    var roomsLoading by remember {
        mutableStateOf(false)
    }

    var bookingsLoading by remember {
        mutableStateOf(false)
    }

    NavHost(
        navController = navController,
        startDestination = Routes.LOGIN
    ) {

        composable(Routes.LOGIN) {
            LoginScreen(
                onLogin = { email, password, updateStatus ->

                    coroutineScope.launch {
                        updateStatus(
                            true,
                            "Signing in..."
                        )

                        try {
                            val response =
                                RetrofitClient.api.login(
                                    LoginRequest(
                                        email = email,
                                        password = password
                                    )
                                )

                            if (response.isSuccessful) {
                                val result = response.body()

                                if (result != null) {
                                    token = result.token
                                    currentUser = result.user

                                    updateStatus(
                                        false,
                                        ""
                                    )

                                    navController.navigate(
                                        Routes.HOME
                                    ) {
                                        popUpTo(Routes.LOGIN) {
                                            inclusive = true
                                        }
                                    }
                                } else {
                                    updateStatus(
                                        false,
                                        "Empty API response."
                                    )
                                }
                            } else {
                                updateStatus(
                                    false,
                                    "Login failed: ${
                                        response.code()
                                    }"
                                )
                            }

                        } catch (exception: Exception) {
                            updateStatus(
                                false,
                                exception.message
                                    ?: "Cannot connect to API."
                            )
                        }
                    }
                },

                onRegisterClick = {
                    navController.navigate(
                        Routes.REGISTER
                    )
                }
            )
        }

        composable(Routes.REGISTER) {
            RegisterScreen(
                onRegister = {
                        firstName,
                        lastName,
                        email,
                        password,
                        updateStatus ->

                    coroutineScope.launch {
                        updateStatus(
                            true,
                            "Creating account..."
                        )

                        try {
                            val response =
                                RetrofitClient.api.register(
                                    RegisterRequest(
                                        firstName = firstName,
                                        lastName = lastName,
                                        email = email,
                                        password = password
                                    )
                                )

                            if (response.isSuccessful) {
                                updateStatus(
                                    false,
                                    "Account created."
                                )

                                navController.popBackStack()
                            } else {
                                updateStatus(
                                    false,
                                    "Registration failed: ${
                                        response.code()
                                    }"
                                )
                            }
                        } catch (exception: Exception) {
                            updateStatus(
                                false,
                                exception.message
                                    ?: "Cannot connect to API."
                            )
                        }
                    }
                },

                onBackClick = {
                    navController.popBackStack()
                }
            )
        }

        composable(Routes.HOME) {
            HomeScreen(
                user = currentUser,

                onExploreRoomsClick = {
                    navController.navigate(Routes.ROOMS)

                    coroutineScope.launch {
                        roomsLoading = true

                        loadRooms(
                            token = token,
                            onSuccess = {
                                rooms = it
                                roomsLoading = false
                            }
                        )
                    }
                },

                onBookingsClick = {
                    navController.navigate(Routes.BOOKINGS)

                    coroutineScope.launch {
                        bookingsLoading = true

                        loadBookings(
                            token = token,
                            onSuccess = {
                                bookings = it
                                bookingsLoading = false
                            }
                        )
                    }
                },

                onProfileClick = {
                    navController.navigate(Routes.PROFILE)
                },

                onLogoutClick = {
                    token = ""
                    currentUser = null
                    rooms = emptyList()
                    bookings = emptyList()

                    navController.navigate(Routes.LOGIN) {
                        popUpTo(Routes.HOME) {
                            inclusive = true
                        }
                    }
                }
            )
        }

        composable(Routes.ROOMS) {
            RoomsScreen(
                rooms = rooms,
                isLoading = roomsLoading,
                onBackClick = {
                    navController.popBackStack()
                }
            )
        }

        composable(Routes.BOOKINGS) {
            BookingsScreen(
                bookings = bookings,
                isLoading = bookingsLoading,
                onBackClick = {
                    navController.popBackStack()
                }
            )
        }

        composable(Routes.PROFILE) {
            ProfileScreen(
                user = currentUser,
                onBackClick = {
                    navController.popBackStack()
                },
                onLogoutClick = {
                    token = ""
                    currentUser = null
                    navigateToLogin(navController)
                }
            )
        }
    }
}



private fun navigateToLogin(
    navController: NavHostController
) {
    navController.navigate(Routes.LOGIN) {
        popUpTo(0)
        launchSingleTop = true
    }
}

private suspend fun loadRooms(
    token: String,
    onSuccess: (List<RoomResponse>) -> Unit
) {
    try {
        val response =
            RetrofitClient.api.getRooms(
                authorization = "Bearer $token"
            )

        if (response.isSuccessful) {
            onSuccess(response.body().orEmpty())
        }
    } catch (_: Exception) {
        // Add UI error handling later.
    }
}

private suspend fun loadBookings(
    token: String,
    onSuccess: (List<BookingResponse>) -> Unit
) {
    try {
        val response =
            RetrofitClient.api.getMyBookings(
                authorization = "Bearer $token"
            )

        if (response.isSuccessful) {
            onSuccess(response.body().orEmpty())
        }
    } catch (_: Exception) {
        // Add UI error handling later.
    }
}