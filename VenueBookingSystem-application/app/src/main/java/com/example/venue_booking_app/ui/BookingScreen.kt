package com.example.venue_booking_app.ui

import androidx.compose.foundation.background
import androidx.compose.foundation.layout.*
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.lazy.items
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material3.*
import androidx.compose.runtime.Composable
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import com.example.venue_booking_app.BookingResponse

@Composable
fun BookingsScreen(
    bookings: List<BookingResponse>,
    isLoading: Boolean,
    onBackClick: () -> Unit
) {
    if(isLoading){
        Text("loading booking....")
    }
    else{
        Column(
            modifier = Modifier
                .fillMaxSize()
                .background(Color(0xFF0E1729))
                .padding(16.dp)
        ) {
            ScreenHeader(
                title = "My Bookings",
                onBackClick = onBackClick
            )

            Spacer(
                modifier = Modifier.height(18.dp)
            )

            if (bookings.isEmpty()) {
                Text(
                    text = "You have no bookings.",
                    color = Color(0xFFADB9CD)
                )
            }

            LazyColumn(
                verticalArrangement =
                    Arrangement.spacedBy(14.dp)
            ) {
                items(bookings) { booking ->
                    Card(
                        modifier = Modifier.fillMaxWidth(),
                        shape = RoundedCornerShape(18.dp),
                        colors = CardDefaults.cardColors(
                            containerColor =
                                Color(0xFF1B2940)
                        )
                    ) {
                        Column(
                            modifier = Modifier.padding(18.dp)
                        ) {
                            Text(
                                text = booking.roomName,
                                color = Color.White,
                                fontSize = 20.sp
                            )

                            Text(
                                text =
                                    "Date: ${booking.bookingDate}",
                                color = Color(0xFFADB9CD)
                            )

                            Text(
                                text =
                                    "${booking.startTime} – ${booking.endTime}",
                                color = Color(0xFFADB9CD)
                            )

                            Text(
                                text =
                                    "Status: ${booking.status}",
                                color = Color(0xFF9FA9FF)
                            )
                        }
                    }
                }
            }
        }
    }

}

@Composable
fun ScreenHeader(
    title: String,
    onBackClick: () -> Unit
) {
    Row(
        modifier = Modifier.fillMaxWidth(),
        horizontalArrangement =
            Arrangement.SpaceBetween
    ) {
        Text(
            text = title,
            color = Color.White,
            fontSize = 25.sp
        )

        TextButton(
            onClick = onBackClick
        ) {
            Text("Back")
        }
    }
}