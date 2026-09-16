package com.example.venue_booking_app.ui

import androidx.compose.foundation.background
import androidx.compose.foundation.layout.*
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.lazy.items
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material3.*
import androidx.compose.runtime.*
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import com.example.venue_booking_app.RoomResponse

@Composable
fun RoomsScreen(
    rooms: List<RoomResponse>,
    isLoading: Boolean,
    onBackClick: () -> Unit
) {
    if(isLoading){
        Text("Loading rooms")
    }
    else{
        var search by remember {
            mutableStateOf("")
        }

        val filteredRooms = rooms.filter {
            it.roomName.contains(
                search,
                ignoreCase = true
            ) ||
                    it.location.orEmpty().contains(
                        search,
                        ignoreCase = true
                    )
        }

        Column(
            modifier = Modifier
                .fillMaxSize()
                .background(Color(0xFF0E1729))
                .padding(16.dp)
        ) {
            ScreenHeader(
                title = "Explore Rooms",
                onBackClick = onBackClick
            )

            Spacer(
                modifier = Modifier.height(16.dp)
            )

            OutlinedTextField(
                value = search,
                onValueChange = {
                    search = it
                },
                modifier = Modifier.fillMaxWidth(),
                placeholder = {
                    Text(
                        "Search room, code or location"
                    )
                },
                singleLine = true
            )

            Spacer(
                modifier = Modifier.height(18.dp)
            )

            if (filteredRooms.isEmpty()) {
                Text(
                    text = "No rooms were returned.",
                    color = Color(0xFFADB9CD)
                )
            }

            LazyColumn(
                verticalArrangement =
                    Arrangement.spacedBy(14.dp)
            ) {
                items(filteredRooms) { room ->
                    RoomCard(room)
                }
            }
        }
    }

}

@Composable
private fun RoomCard(
    room: RoomResponse
) {
    Card(
        modifier = Modifier.fillMaxWidth(),
        shape = RoundedCornerShape(18.dp),
        colors = CardDefaults.cardColors(
            containerColor = Color(0xFF1B2940)
        )
    ) {
        Column(
            modifier = Modifier.padding(18.dp)
        ) {
            Row(
                modifier = Modifier.fillMaxWidth(),
                horizontalArrangement =
                    Arrangement.SpaceBetween
            ) {
                Text(
                    text = room.roomName,
                    color = Color.White,
                    fontSize = 20.sp
                )

                Text(
                    text = if (room.isAvailable) {
                        "Available"
                    } else {
                        "Unavailable"
                    },
                    color = if (room.isAvailable) {
                        Color(0xFF63D9A1)
                    } else {
                        Color(0xFFFF8A8A)
                    }
                )
            }

            Spacer(
                modifier = Modifier.height(8.dp)
            )

            Text(
                text = "📍 ${
                    room.location ?: "Location unavailable"
                }",
                color = Color(0xFFADB9CD)
            )

            Text(
                text = "👥 Capacity: ${room.capacity}",
                color = Color(0xFFADB9CD)
            )

            Text(
                text = "🏢 ${
                    room.roomType ?: "Room"
                }",
                color = Color(0xFFADB9CD)
            )

            room.features
                ?.takeIf { it.isNotEmpty() }
                ?.let {
                    Spacer(
                        modifier = Modifier.height(8.dp)
                    )

                    Text(
                        text = it.joinToString(" • "),
                        color = Color(0xFF9FA9FF)
                    )
                }

            Spacer(
                modifier = Modifier.height(14.dp)
            )

            Button(
                onClick = {
                    // Navigate to booking form next.
                },
                enabled = room.isAvailable,
                modifier = Modifier.fillMaxWidth(),
                colors = ButtonDefaults.buttonColors(
                    containerColor = Color(0xFF5C57F5)
                )
            ) {
                Text("📅 Book Room")
            }
        }
    }
}