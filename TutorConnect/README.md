Table of Contents
Preface	
Version	
Audience	
Scope	
Prerequisites	
Setting Up the Development Environment	
Building and Running the Prototype	
System Functionalities	
User Roles	
Troubleshooting	
Program Requirements	
Usage	
References	



PREFACE


 Welcome to the TutorConnect Prototype Web Application. This document provides comprehensive instructions for setting up the development environment, building and running the prototype, and understanding the system's functionalities and user roles. You can watch a full video demonstration of the application's functionality here:  https://youtu.be/83YrYXAMzD4

VERSION

 Version: 1.0.0

AUDIENCE

 This documentation is intended for developers, testers, and stakeholders involved in the development and maintenance of the TutorConnect web application.

SCOPE

 This document covers the setup, build, and usage of the TutorConnect web application, including prerequisites, environment configuration, and detailed system functionalities. TutorConnect uses ASP.NET Core MVC with Google Firestore for data storage.

PREREQUISITES

 Before setting up the development environment, ensure you have the following installed:

 - Visual Studio 2019 or later
 - .NET 6.0 SDK
 - SQL Server or SQL Server Express
 - SQL Server Management Studio (SSMS)
 - A web browser (Chrome, Firefox, Edge, etc.)

Setting Up the Development Environment

 1. Clone the Repository:
   Clone the project repository from GitHub to your local machine using the following command:
   
   git clone https://github.com/ST10051670/TutorConnect.git
   

 2. Open the Solution:
   Navigate to the project directory and open the solution file (`TutorConnect.sln`) in Visual Studio.

 3. Restore NuGet Packages:
   In Visual Studio, go to Tools > NuGet Package Manager > Manage NuGet Packages for Solution and click Restore to restore all the required packages.

 4. Configure Firebase:
   Set up a Firebase project and enable Firestore.
   Download the Firebase service account JSON key.
   Configure your FirebaseService in the ASP.NET Core project to use the service account key.

Building and Running the Prototype

 1. Build the Solution:
   In Visual Studio, click on Build  > Build Solution to compile the project.

 2. Run the Application:
   Press F5 or click the Start Debugging button to run the application. This will launch the web application in your default browser.

 3. Access the Application:
   The application should be running at https://localhost:5001/ or a similar local URL. You can now explore the functionalities of the prototype.

System Functionalities

 For Students:

 - Register and log in securely.

 - Book tutors for one-on-one or group sessions.

 - View, edit, and cancel bookings.

 - Submit reviews and ratings for tutors.

 - Manage profile and upload a profile picture.

 - Chat with tutors in real-time.

 For Tutors:

 - Register and log in securely.

 - Update availability and session types.

 - View bookings, student reviews, and notifications.

 - Chat with students in real-time.

General Features

 - Role-based authentication and authorization.

 - Firestore database integration for real-time data storage.

 - Notifications system for bookings and messages.

 - Responsive UI for desktop, tablet, and mobile.

User Roles

 Students

 Students can:

 - Register and log in.

 - Book tutors and view their bookings.

 - Submit reviews and ratings for tutors.

 - Upload profile image and update personal details.

 - Access chat functionality with tutors.

 Tutors

 Tutors can:

 - Register and log in.

 - Manage their availability and session types.

 - View student bookings and ratings.

 - Receive notifications for new bookings and messages.

Access chat functionality with students.
Troubleshooting

 - Firebase Connection Issues:
   Ensure the Firebase service account JSON is correctly configured and the Firestore database exists.

 - Missing NuGet Packages:
  If you encounter errors related to missing NuGet packages, try restoring the packages again through the NuGet Package Manager.

 - Build Errors:
  Ensure that you have all the required dependencies installed and that the project is targeting the correct .NET version.

 If you encounter any other issues, please refer to the project documentation or contact the development team for assistance.

Program Requirements

 - Programming Language: C
 - Framework: ASP.NET Core 6.0

Software Requirements

 - Development Environment: Visual Studio 2019 or later
 - Browser: Chrome, Firefox, Edge, or any modern web browser

Visual Studio Requirements

 - Version: Visual Studio 2019 or later
 - Workloads: ASP.NET and web development, .NET Core cross-platform development

SQL Server Management Studio (SSMS) Requirements

 - Version: SSMS 18 or later

Usage

 Once the application is set up and running, you can perform the following tasks:

 - Students: register, log in, browse tutors, book sessions, submit reviews, manage profile, chat.
 - Tutors: register, log in, manage availability, view bookings and reviews, chat.

References

 wadepickett (2024). Part 4, add a model to an ASP.NET Core MVC app. [online] Microsoft.com. Available at: https://learn.microsoft.com/en-us/aspnet/core/tutorials/first-mvc-app/adding-model?view=aspnetcore-9.0&tabs=visual-studio.
‌
 tdykstra (2023). Session in ASP.NET Core. [online] learn.microsoft.com. Available at: https://learn.microsoft.com/en-us/aspnet/core/fundamentals/app-state?view=aspnetcore-8.0.
‌
 Firebase. (n.d.). Add data to Cloud Firestore | Firebase Documentation. [online] Available at: https://firebase.google.com/docs/firestore/manage-data/add-data.
‌‌

 BillWagner (2023). Language Integrated Query (LINQ) in C#. [online] learn.microsoft.com. Available at: https://learn.microsoft.com/en-us/dotnet/csharp/linq/.
‌
 Google Cloud Documentation. (2025). Available at: https://docs.cloud.google.com/dotnet/docs/reference/Google.Cloud.Firestore/latest [Accessed 4 Nov. 2025].



Thank you for using the TutorConnect Web Application!

