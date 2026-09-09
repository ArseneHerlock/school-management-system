# 🏫 School Management System

A comprehensive school management system designed to digitalize and centralize communication, administrative operations, and daily activities between schools, teachers, and parents.

The project focuses on building a scalable and maintainable system that connects the three main participants in a school environment:

- 🏢 School Administrators
- 👩‍🏫 Teachers
- 👨‍👩‍👧 Parents

---

## 📖 About the Project

Managing school operations often involves a large amount of information exchange between administrators, teachers, parents, and students.

The **School Management System** is designed to provide a centralized platform for managing school-related information and improving communication between different participants.

The system allows schools to manage their organizational data and activities, enables teachers to manage classroom-related tasks, and allows parents to monitor information related to their children.

The project is designed using a modern distributed architecture to support scalability, maintainability, and future expansion.

---

## 🎯 Project Objectives

The main objectives of this project are:

- Centralize school-related information and operations.
- Improve communication between schools, teachers, and parents.
- Reduce manual and paper-based management processes.
- Provide timely access to important information.
- Build a scalable system capable of supporting future features.
- Apply modern software architecture and distributed system technologies.

---

## 👥 User Roles

### 🏢 School Administrator

School administrators manage the overall operation of the system.

Responsibilities may include:

- Managing user accounts.
- Managing teachers and staff.
- Managing students and parents.
- Managing classes and school information.
- Managing announcements and school activities.
- Managing roles and permissions.

---

### 👩‍🏫 Teacher

Teachers use the system to manage classroom-related activities and student information.

Responsibilities may include:

- Managing assigned classes.
- Viewing and managing student information.
- Recording attendance.
- Updating daily activities.
- Communicating information to parents.
- Managing information related to students.

---

### 👨‍👩‍👧 Parent

Parents can access information related to their children.

Features may include:

- Viewing child information.
- Monitoring school and classroom activities.
- Receiving announcements and notifications.
- Viewing information shared by teachers and the school.

---

## 🏗️ System Architecture

The system is designed around a **Microservices Architecture** combined with **Clean Architecture** principles.

```text
                         ┌──────────────────┐
                         │     Frontend     │
                         │   Web / Mobile   │
                         └────────┬─────────┘
                                  │
                               REST API
                                  │
                                  ▼
                         ┌──────────────────┐
                         │   API Gateway    │
                         │       YARP       │
                         └────────┬─────────┘
                                  │
             ┌────────────────────┼────────────────────┐
             │                    │                    │
             ▼                    ▼                    ▼
        Authentication       Student Service      Other Services
           Service
             │                    │
             └────────────────────┼────────────────────┘
                                  │
                         gRPC / RabbitMQ
                                  │
                                  ▼
                          Background Workers
