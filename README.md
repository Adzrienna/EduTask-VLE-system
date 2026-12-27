# EduTask – Secondary School Virtual Learning Environment (VLE) Platform

EduTask is a web-based Virtual Learning Environment (VLE) platform developed to support teaching and learning activities in secondary schools. The system provides a centralised platform where students can access learning materials, complete homework, attempt quizzes and receive announcements, while teachers can manage academic activities and administrators can manage users, classes and subjects.

The main goal of EduTask is to simplify academic management, improve communication between teachers and students, and provide a more organised digital learning environment.

## Project Overview

- **Project Name:** EduTask – Secondary School Virtual Learning Environment (VLE) Platform
- **Project Type:** Final Year Project (FYP)
- **Platform:** Web-Based Application
- **Target Users:** Students, Teachers and Administrators

## User Roles and Features

### 1. Student Module

Students can use EduTask to access learning materials and manage their academic activities.

- Secure login and logout
- Student dashboard
- View and download homework
- Upload and resubmit homework
- View homework submission status
- View and download learning notes
- Attempt online quizzes
- Submit quiz answers
- View quiz results when permitted by teachers
- View announcements from teachers and administrators

### 2. Teacher Module

Teachers can manage learning materials, homework, quizzes and student academic activities.

- Secure login and logout
- Teacher dashboard
- Create, upload and manage homework
- View student homework submissions
- Review student submissions
- Provide comments and feedback
- Upload and manage learning notes
- Create and manage quizzes
- Add quiz questions
- Configure quiz settings
- Publish quizzes
- View student quiz attempts and results
- Manually grade quiz answers
- Provide quiz feedback
- Export quiz results as PDF
- Create and manage announcements
- View assigned classes, subjects and students

### 3. Administrator Module

Administrators are responsible for managing users and the overall academic structure of the system.

- Secure login and logout
- Admin dashboard
- Create and manage student and teacher accounts
- Generate user email addresses and temporary passwords
- Validate email formats
- Import multiple users using Excel files
- Generate and download user credentials
- Create and manage classes
- Create and manage subjects
- Assign teachers to classes and subjects
- Enrol students into classes
- Manage announcements
- View user login history and login information

## Technologies Used

| Technology | Purpose |
|---|---|
| ASP.NET Core MVC | Backend development and application structure |
| C# | Application programming language |
| MySQL | Database management |
| HTML | Web page structure |
| CSS | Web page styling |
| JavaScript | Client-side functionality |
| Bootstrap | Responsive user interface |

## System Highlights

- **Role-Based Access Control:** Different dashboards and functionalities are provided according to user roles.
- **Class-Based Access Control:** Students and teachers can access learning content based on their class enrolment and teaching assignments.
- **Homework Management:** Supports homework distribution, submission, resubmission and feedback.
- **Online Quiz System:** Allows teachers to create quizzes and students to complete online assessments.
- **User Management:** Supports individual account creation and bulk user import.
- **Learning Material Management:** Provides a centralised place for teachers to share notes with students.

## Installation and Setup

Follow these steps to run the project locally.

### Prerequisites

Make sure the following software is installed:

- Visual Studio or Visual Studio Code
- .NET SDK (compatible with the project version)
- MySQL Server
- Git

### 1. Clone the Repository

```bash
git clone <YOUR_GITHUB_REPOSITORY_URL>
```

### 2. Open the Project

Navigate to the project folder and open the solution file using Visual Studio, or open the folder using Visual Studio Code.

### 3. Configure the Database

Update the database connection string in the project's configuration file (`appsettings.json`) according to your local MySQL configuration.

Example:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost;Database=edutaskvle;User=root;Password=YOUR_PASSWORD;"
  }
}
```

Replace the example database credentials with your own local configuration.

### 4. Restore Dependencies

```bash
dotnet restore
```

### 5. Apply Database Migrations

If the project uses Entity Framework Core migrations, run:

```bash
dotnet ef database update
```

### 6. Run the Application

```bash
dotnet run
```

Open the local URL displayed in the terminal to access the application.

> **Note:** The database configuration and migration commands may need to be adjusted according to the project's existing setup.

## Project Team

This project was developed as part of the Final Year Project (FYP) by:

- Fatin Nursyazana Binti Budiman Jawari
- Nurin Adzrienna Sofea Binti Zakaria

## Project Status

The EduTask VLE prototype has been developed with the main functionalities for students, teachers and administrators.

The project is part of the Final Year Project 2 (FYP 2) development at Universiti Kuala Lumpur (UniKL).

## License

This project was developed for academic purposes as part of a university Final Year Project.
