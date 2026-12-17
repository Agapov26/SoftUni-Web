GrandStay – Hotel Management System

About the Project

GrandStay is an ASP.NET Core MVC web application designed to manage the main operations of a hotel.
The application provides a centralized platform for managing hotel rooms, room types, guests, bookings, amenities, and room-amenity relationships. It includes user authentication, role-based authorization, administrative pages, data validation, and booking management functionality.
The project was developed as part of the SoftUni ASP.NET Advanced course.

Main Features

Hotel Management
Room Management – Create, view, edit, and delete hotel rooms.
Room Types – Manage room categories, descriptions, base prices, and maximum occupancy.
Guest Management – Store and manage guest information.
Booking Management – Create, view, edit, and delete bookings.
Amenity Management – Manage available hotel amenities.
Room Amenities – Assign and manage amenities associated with individual rooms.

Authentication & Authorization

ASP.NET Core Identity integration.
Custom ApplicationUser model.
User registration and login.
Password-based authentication.
Role-based authorization with two roles:
User – Standard authenticated user.
Administrator – Access to administrative functionality.
Protected administrative controllers and actions.
Access-denied handling.

Admin Area

The application includes a dedicated MVC Area for administrative functionality.
Administrators can access overview pages for:
Dashboard
Rooms
Bookings
Guests
Room Types
Amenities
Room Amenities

Database

Main Entities

ApplicationUser
Room
RoomType
Guest
Booking
Amenity
RoomAmenity

Security

ASP.NET Core Identity authentication.
Role-based authorization.
Protected administrative actions.
Anti-forgery token validation.
Global automatic anti-forgery validation for unsafe HTTP requests.
Entity Framework Core LINQ queries instead of manually constructed SQL queries.
Local return URL validation during authentication.
Custom access-denied handling.
Custom error pages for HTTP 404 and 500 responses.

Error Handling

The application includes custom error handling for common HTTP errors.
404 – Not Found: Displays a custom page when a requested resource cannot be found.
500 – Internal Server Error: Displays a custom error page for unexpected application errors.
Production exception handling and HTTP Strict Transport Security (HSTS) are configured.