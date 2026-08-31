package com.example.venue_booking_app.ui

import androidx.compose.foundation.background
import androidx.compose.foundation.layout.*
import androidx.compose.foundation.shape.CircleShape
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material3.*
import androidx.compose.runtime.Composable
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.Brush
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import com.example.venue_booking_app.UserResponse

@Composable
fun HomeScreen(
    user: UserResponse?,
    onExploreRoomsClick: () -> Unit,
    onBookingsClick: () -> Unit,
    onProfileClick: () -> Unit,
    onLogoutClick: () -> Unit
) {
    val name = user?.fullName ?: "AIS User"
    val role = user?.role ?: "User"

    val initials = name
        .split(" ")
        .filter { it.isNotBlank() }
        .take(2)
        .joinToString("") {
            it.first().uppercase()
        }

    Column(
        modifier = Modifier
            .fillMaxSize()
            .background(Color(0xFF0E1729))
            .padding(20.dp)
    ) {
        Text(
            text = "AIS Venue Booking",
            color = Color.White,
            fontSize = 24.sp,
            fontWeight = FontWeight.Bold
        )

        Spacer(
            modifier = Modifier.height(24.dp)
        )

        Card(
            modifier = Modifier.fillMaxWidth(),
            shape = RoundedCornerShape(24.dp),
            colors = CardDefaults.cardColors(
                containerColor = Color(0xFF1B2940)
            )
        ) {
            Column(
                modifier = Modifier.padding(22.dp),
                horizontalAlignment =
                    Alignment.CenterHorizontally
            ) {
                Box(
                    modifier = Modifier
                        .size(88.dp)
                        .background(
                            brush = Brush.linearGradient(
                                listOf(
                                    Color(0xFF625DF5),
                                    Color(0xFF9B5DE5)
                                )
                            ),
                            shape = CircleShape
                        ),
                    contentAlignment = Alignment.Center
                ) {
                    Text(
                        text = initials,
                        color = Color.White,
                        fontSize = 28.sp,
                        fontWeight = FontWeight.Bold
                    )
                }

                Spacer(
                    modifier = Modifier.height(14.dp)
                )

                Text(
                    text = name,
                    color = Color.White,
                    fontSize = 23.sp,
                    fontWeight = FontWeight.Bold
                )

                Text(
                    text = role,
                    color = Color(0xFFC1BFFF),
                    fontSize = 16.sp
                )
            }
        }

        Spacer(
            modifier = Modifier.height(24.dp)
        )

        HomeMenuButton(
            title = "🔍 Explore Rooms",
            subtitle =
                "Search available campus venues",
            onClick = onExploreRoomsClick
        )

        Spacer(
            modifier = Modifier.height(14.dp)
        )

        HomeMenuButton(
            title = "📅 My Bookings",
            subtitle =
                "View upcoming and previous bookings",
            onClick = onBookingsClick
        )

        Spacer(
            modifier = Modifier.height(14.dp)
        )

        HomeMenuButton(
            title = "👤 User Profile",
            subtitle =
                "View account and role information",
            onClick = onProfileClick
        )

        Spacer(
            modifier = Modifier.weight(1f)
        )

        OutlinedButton(
            onClick = onLogoutClick,
            modifier = Modifier
                .fillMaxWidth()
                .height(50.dp),
            colors = ButtonDefaults.outlinedButtonColors(
                contentColor = Color(0xFFFF9A9A)
            )
        ) {
            Text(
                text = "Logout",
                fontWeight = FontWeight.Bold
            )
        }
    }
}

@Composable
private fun HomeMenuButton(
    title: String,
    subtitle: String,
    onClick: () -> Unit
) {
    Card(
        onClick = onClick,
        modifier = Modifier.fillMaxWidth(),
        shape = RoundedCornerShape(18.dp),
        colors = CardDefaults.cardColors(
            containerColor = Color(0xFF1A263B)
        )
    ) {
        Column(
            modifier = Modifier.padding(20.dp)
        ) {
            Text(
                text = title,
                color = Color.White,
                fontSize = 18.sp,
                fontWeight = FontWeight.Bold
            )

            Spacer(
                modifier = Modifier.height(4.dp)
            )

            Text(
                text = subtitle,
                color = Color(0xFF9EABC1)
            )
        }
    }
}