package com.example.venue_booking_app.ui

import androidx.compose.foundation.background
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.Spacer
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material3.Button
import androidx.compose.material3.ButtonDefaults
import androidx.compose.material3.Card
import androidx.compose.material3.CardDefaults
import androidx.compose.material3.OutlinedButton
import androidx.compose.material3.OutlinedTextField
import androidx.compose.material3.OutlinedTextFieldDefaults
import androidx.compose.material3.Text
import androidx.compose.material3.TextButton
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.input.PasswordVisualTransformation
import androidx.compose.ui.text.input.VisualTransformation
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp

@Composable
fun RegisterScreen(
    onRegister: (
        firstName: String,
        lastName: String,
        email: String,
        password: String,
        updateStatus: (
            loading: Boolean,
            message: String
        ) -> Unit
    ) -> Unit,
    onBackClick: () -> Unit
) {
    var firstName by remember {
        mutableStateOf("")
    }

    var lastName by remember {
        mutableStateOf("")
    }

    var email by remember {
        mutableStateOf("")
    }

    var password by remember {
        mutableStateOf("")
    }

    var confirmPassword by remember {
        mutableStateOf("")
    }

    var message by remember {
        mutableStateOf("")
    }

    var loading by remember {
        mutableStateOf(false)
    }

    val backgroundColour = Color(0xFF080D18)
    val cardColour = Color(0xFF202C40)
    val fieldColour = Color(0xFF121D31)
    val labelColour = Color(0xFFA7B3C8)
    val purpleColour = Color(0xFF5C57F5)

    Box(
        modifier = Modifier
            .fillMaxSize()
            .background(backgroundColour)
            .padding(20.dp),
        contentAlignment = Alignment.Center
    ) {
        Card(
            modifier = Modifier.fillMaxWidth(),
            shape = RoundedCornerShape(24.dp),
            colors = CardDefaults.cardColors(
                containerColor = cardColour
            ),
            elevation = CardDefaults.cardElevation(
                defaultElevation = 12.dp
            )
        ) {
            Column(
                modifier = Modifier.padding(24.dp)
            ) {
                Row(
                    modifier = Modifier.fillMaxWidth(),
                    verticalAlignment = Alignment.CenterVertically
                ) {
                    Text(
                        text = "Register Account",
                        color = Color.White,
                        fontSize = 27.sp,
                        fontWeight = FontWeight.Bold
                    )

                    Spacer(
                        modifier = Modifier.weight(1f)
                    )

                    TextButton(
                        onClick = onBackClick
                    ) {
                        Text(
                            text = "×",
                            color = labelColour,
                            fontSize = 28.sp
                        )
                    }
                }

                Spacer(
                    modifier = Modifier.height(20.dp)
                )

                Row(
                    modifier = Modifier.fillMaxWidth(),
                    horizontalArrangement =
                        Arrangement.spacedBy(12.dp)
                ) {
                    Column(
                        modifier = Modifier.weight(1f)
                    ) {
                        RegisterLabel("First Name")

                        Spacer(
                            modifier = Modifier.height(6.dp)
                        )

                        RegisterInput(
                            value = firstName,
                            onValueChange = {
                                firstName = it
                            },
                            placeholder = "John",
                            fieldColour = fieldColour
                        )
                    }

                    Column(
                        modifier = Modifier.weight(1f)
                    ) {
                        RegisterLabel("Last Name")

                        Spacer(
                            modifier = Modifier.height(6.dp)
                        )

                        RegisterInput(
                            value = lastName,
                            onValueChange = {
                                lastName = it
                            },
                            placeholder = "Doe",
                            fieldColour = fieldColour
                        )
                    }
                }

                Spacer(
                    modifier = Modifier.height(16.dp)
                )

                RegisterLabel("Email Address")

                Spacer(
                    modifier = Modifier.height(6.dp)
                )

                RegisterInput(
                    value = email,
                    onValueChange = {
                        email = it
                    },
                    placeholder = "john.doe@university.edu",
                    fieldColour = fieldColour
                )

                Spacer(
                    modifier = Modifier.height(16.dp)
                )

                RegisterLabel("Password")

                Spacer(
                    modifier = Modifier.height(6.dp)
                )

                RegisterInput(
                    value = password,
                    onValueChange = {
                        password = it
                    },
                    placeholder = "Enter password",
                    fieldColour = fieldColour,
                    isPassword = true
                )

                Spacer(
                    modifier = Modifier.height(16.dp)
                )

                RegisterLabel("Confirm Password")

                Spacer(
                    modifier = Modifier.height(6.dp)
                )

                RegisterInput(
                    value = confirmPassword,
                    onValueChange = {
                        confirmPassword = it
                    },
                    placeholder = "Re-enter password",
                    fieldColour = fieldColour,
                    isPassword = true
                )

                if (message.isNotBlank()) {
                    Spacer(
                        modifier = Modifier.height(10.dp)
                    )

                    Text(
                        text = message,
                        color = when {
                            message.contains(
                                "created",
                                ignoreCase = true
                            ) -> Color(0xFF69D9A5)

                            else -> Color(0xFFFF8A8A)
                        },
                        fontSize = 14.sp
                    )
                }

                Spacer(
                    modifier = Modifier.height(22.dp)
                )

                Button(
                    onClick = {
                        when {
                            firstName.isBlank() -> {
                                message =
                                    "Please enter your first name."
                            }

                            lastName.isBlank() -> {
                                message =
                                    "Please enter your last name."
                            }

                            email.isBlank() -> {
                                message =
                                    "Please enter your email address."
                            }

                            !email.contains("@") -> {
                                message =
                                    "Please enter a valid email address."
                            }

                            password.length < 8 -> {
                                message =
                                    "Password must contain at least 8 characters."
                            }


                            else -> {
                                onRegister(
                                    firstName.trim(),
                                    lastName.trim(),
                                    email.trim(),
                                    password
                                ) { isLoading, statusMessage ->
                                    loading = isLoading
                                    message = statusMessage
                                }
                            }
                        }
                    },
                    enabled = !loading,
                    modifier = Modifier
                        .fillMaxWidth()
                        .height(52.dp),
                    shape = RoundedCornerShape(10.dp),
                    colors = ButtonDefaults.buttonColors(
                        containerColor = purpleColour,
                        contentColor = Color.White
                    )
                ) {
                    Text(
                        text = if (loading) {
                            "Creating Account..."
                        } else {
                            "Create Account"
                        },
                        fontSize = 17.sp,
                        fontWeight = FontWeight.Bold
                    )
                }

                Spacer(
                    modifier = Modifier.height(10.dp)
                )

                OutlinedButton(
                    onClick = onBackClick,
                    modifier = Modifier.fillMaxWidth()
                ) {
                    Text(
                        text = "Back to Login",
                        color = Color(0xFFB5B3FF)
                    )
                }
            }
        }
    }
}

@Composable
private fun RegisterLabel(
    text: String
) {
    Text(
        text = text,
        color = Color(0xFFA7B3C8),
        fontSize = 14.sp,
        fontWeight = FontWeight.SemiBold
    )
}

@Composable
private fun RegisterInput(
    value: String,
    onValueChange: (String) -> Unit,
    placeholder: String,
    fieldColour: Color,
    isPassword: Boolean = false
) {
    OutlinedTextField(
        value = value,
        onValueChange = onValueChange,
        modifier = Modifier.fillMaxWidth(),
        placeholder = {
            Text(
                text = placeholder,
                color = Color(0xFF69758A)
            )
        },
        singleLine = true,
        shape = RoundedCornerShape(10.dp),
        visualTransformation =
            if (isPassword) {
                PasswordVisualTransformation()
            } else {
                VisualTransformation.None
            },
        colors = OutlinedTextFieldDefaults.colors(
            focusedContainerColor = fieldColour,
            unfocusedContainerColor = fieldColour,
            focusedBorderColor = Color(0xFF625DF5),
            unfocusedBorderColor = Color(0xFF344058),
            focusedTextColor = Color.White,
            unfocusedTextColor = Color.White,
            cursorColor = Color.White
        )
    )
}