# Seafoam University CMCS
### PROG6212 POE Part 1 | By ST10434135

---

## 📑 Contents
- 📖 Description  
- 🚀 How to Run the Project  
- 💻 Recommended Browser  
- 🌟 Project Highlights  
- 📂 References  
- ⚠️ Important Note  

---

## 📖 Description
The **Contract Monthly Claim System (CMCS)** is a GUI showcase designed for the PROG6212 POE Part 1. This project demonstrates a front end user interface for lecturers, programme coordinators, and academic managers to manage claims.  

The system allows:  
- Lecturers to submit claims and upload supporting documents.  
- Coordinators to review and approve claims.  
- Managers to finalize approval or reject claims.  
- Quick stats and tables to provide a snapshot of claims activity.  

This stage (Part 1 POE) focuses purely on the **GUI showcase**. Functional navigation and backend logic are not yet implemented.  

---

## 🚀 How to Run the Project

1. Click the green code button on this repository then select copy on the link

2. Open in Visual Studio 2022:
 - Select clone a repository and paste the link in your clipboard


3. Build and run the project:
   - Once the project has finished initializing, press F5 to view the login page

   3.1 Accessing specific pages for preview:
   
   Since navigation links are non-functional in this stage:
   -Open the Solution Explorer in Visual Studio.
   -Expand the Views folder for your role (Lecturer, Coordinator, Manager).
   -Right-click on a .cshtml file (e.g., Dashboard.cshtml) and select View in Browser.

   OR

   Use your browser address bar to navigate to any one of the views:

   (prefix the address with your local address visible in the addressbar when viewing the login page)

   Lecturer:
•	Dashboard: /Lecturer/Dashboard
•	All Claims: /Lecturer/ClaimHistory
•	Create a Claim: /Lecturer/CreateClaim
•	Review a Rejected Claim: /Lecturer/LecturerReviewRejection
Coordinator:
•	Dashboard: /Coordinator/Dashboard
•	Claim Review: /Coordinator/ClaimReview
•	Other views similar to manager view
Manager:
•	Dashboard: /Manager/Dashboard
•	Claim Review: /Manager/ClaimReview
•	Claim Details: /Manager/ManagerClaimDetails
•	Reject Claim: /Manager/RejectClaim


💻 Recommended Browser
Google Chrome is recommended for the best display and layout rendering.

🌟 Project Highlights
- Intuitive and modern front end UI design using .NET Core MVC.
- Role based dashboards for Lecturer, Coordinator, and Manager.
- Scrollable tables, status indicators, and action buttons following a seafoam color theme.
- Quick stats cards providing claims overview.
- Responsive layout with visually distinct cards and buttons.
- Tooltips and filters implemented for data tables (POE Part 1).

📂 References
- All references used in this project can be found in the file: /CODE REFERENCES/References.txt

⚠️ Important Note
This is the Part 1 POE GUI showcase stage.
- Navigational links between pages do not work.
- Use Visual Studio 2022 Solution Explorer to open and preview each page.
- Backend functionality and data persistence are not yet implemented.
