package com.example.venue_booking_app.ui

import androidx.compose.foundation.background
import androidx.compose.foundation.layout.*
import androidx.compose.foundation.shape.CircleShape
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material3.*
import androidx.compose.runtime.Composable
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import com.example.venue_booking_app.UserResponse

@Composable
fun ProfileScreen(
    user: UserResponse?,
    onBackClick: () -> Unit,
    onLogoutClick: () -> Unit
) {
    Column(
        modifier = Modifier
            .fillMaxSize()
            .background(Color(0xFF0E1729))
            .padding(18.dp)
    ) {
        ScreenHeader(
            title = "User Profile",
            onBackClick = onBackClick
        )

        Spacer(
            modifier = Modifier.height(28.dp)
        )

        Card(
            modifier = Modifier.fillMaxWidth(),
            shape = RoundedCornerShape(22.dp),
            colors = CardDefaults.cardColors(
                containerColor = Color(0xFF1B2940)
            )
        ) {
            Column(
                modifier = Modifier.padding(24.dp),
                horizontalAlignment =
                    Alignment.CenterHorizontally
            ) {
                Box(
                    modifier = Modifier
                        .size(90.dp)
                        .background(
                            Color(0xFF625DF5),
                            CircleShape
                        ),
                    contentAlignment = Alignment.Center
                ) {
                    Text(
                        text = user?.fullName
                            ?.firstOrNull()
                            ?.uppercase()
                            ?: "U",
                        color = Color.White,
                        fontSize = 32.sp,
                        fontWeight = FontWeight.Bold
                    )
                }

                Spacer(
                    modifier = Modifier.height(18.dp)
                )

                ProfileRow(
                    label = "Full name",
                    value = user?.fullName ?: "-"
                )

                ProfileRow(
                    label = "Email",
                    value = user?.email ?: "-"
                )

                ProfileRow(
                    label = "Role",
                    value = user?.role ?: "-"
                )

                ProfileRow(
                    label = "User ID",
                    value = user?.userId?.toString()
                        ?: "-"
                )
            }
        }

        Spacer(
            modifier = Modifier.weight(1f)
        )

        OutlinedButton(
            onClick = onLogoutClick,
            modifier = Modifier.fillMaxWidth()
        ) {
            Text("Logout")
        }
    }
}

@Composable
private fun ProfileRow(
    label: String,
    value: String
) {
    Column(
        modifier = Modifier
            .fillMaxWidth()
            .padding(vertical = 9.dp)
    ) {
        Text(
            text = label,
            color = Color(0xFF8F9DB4),
            fontSize = 13.sp
        )

        Text(
            text = value,
            color = Color.White,
            fontSize = 17.sp
        )
    }
}