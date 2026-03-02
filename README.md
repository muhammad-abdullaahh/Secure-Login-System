# Cyber – Secure Authentication System

**Cyber** is a professional-grade secure authentication system built using **ASP.NET Core MVC**, designed to protect user data and defend against common web-based attacks. This project demonstrates modern security practices, including password hashing, brute-force prevention, SQL injection defense, and secure session management.  

---

## Features

- **Advanced Password Security**  
  Uses **BCrypt.Net** to hash and salt passwords, ensuring credentials remain secure even if the database is compromised.

- **Brute-Force Protection**  
  Accounts are automatically locked for **10 minutes** after **5 failed login attempts** to prevent automated password guessing.

- **SQL Injection Defense**  
  Utilizes **parameterized queries** via ADO.NET to prevent malicious database manipulation.

- **Audit Logging & Monitoring**  
  Records every login attempt with username, timestamp, and IP address in a **login_logs** table for full auditing.

- **Secure Session Management**  
  Implements server-side sessions with **HttpOnly** and **IsEssential** cookie flags to prevent XSS attacks and session hijacking.

---

## Tech Stack

- **Backend:** C# (.NET 8/9)  
- **Frontend:** ASP.NET Core MVC (Razor Pages), Bootstrap 5, CSS3 animations  
- **Database:** Microsoft SQL Server (SQLEXPRESS) with ADO.NET  
- **Security Library:** BCrypt.Net-Next  

---

## Pages

1. **Login Page** – Secure login form with account lockout mechanism.  
2. **Registration Page** – New user signup with password hashing and validation.  
3. **Dashboard** – User overview with recent login logs and security status.  
4. **Logout** – Secure session termination with confirmation modal.  

---

## Screen Shots
<img width="492" height="525" alt="image" src="https://github.com/user-attachments/assets/dd47b641-8ecb-4998-8174-4b8e3d80b251" />
<img width="652" height="670" alt="image" src="https://github.com/user-attachments/assets/9af98ecb-b682-4e1e-8caa-b10400d10c50" />
<img width="1587" height="738" alt="image" src="https://github.com/user-attachments/assets/0ca1df18-6756-44e6-b6e4-d6274d3bca1b" />
<img width="585" height="167" alt="image" src="https://github.com/user-attachments/assets/82458a71-06aa-41ea-988d-5efb44ab0cb4" />
<img width="988" height="81" alt="image" src="https://github.com/user-attachments/assets/66829003-76d9-4fc6-9756-43906212a554" />




