# Seafoam University CMCS
### PROG6212 POE Part 2 | By ST10434135

---

## 📑 Contents
- 📖 Description  
- 🚀 How to Run the Project
- 🔐 Login Instructions 
- 💻 Recommended Browser  
- 🌟 Project Highlights  
- 📂 References  

---

## 📖 Description
The Contract Monthly Claim System (CMCS) has been updated in Part 2 to include full functionality and backend integration alongside the GUI showcase. This application now allows lecturers, coordinators, and managers to perform real claim management tasks in a role-specific environment.

New and updated functionality includes:

Lecturers can:

- Create claims through a fully functional form.
- Upload supporting documents with file type and size validation.
- View submitted claims and their current status.
- See the reason for any rejected claims.
- Monitor live stats about their claims in the quick stats section on the dashboard.
- Navigational links between views now work.
- Data Binding: All claim data is bound to a SQLite database using a data model (AppDbContext).

Coordinators can:

- View real claim data.
- Approve claims (status becomes Pending) or reject claims.

Managers can:

- Accept pending claims (status becomes Approved).
- Reject claims with a reason dropdown and comments form, which lecturers can view.

GUI Enhancements:

- Super basic login functionality to showcase user roles.
- A logged-in indicator shows the current user account in the top-right corner of dashboards.
- Contrast increased for accessibility (darker seafoam theme).
- Font Awesome icons added to visually indicate hierarchical importance.  

---

## 🚀 How to Run the Project

1. Click the green code button on this repository then select copy on the link

2. Open in Visual Studio 2022:
 - Select clone a repository and paste the link in your clipboard


3. Build and run the project:
   - Once the project has finished initializing, press F5 to view the login page

   3.1 Accessing specific pages for preview:
   
  if you wish to inspect specific views straight away:
   -Open the Solution Explorer in Visual Studio.
   -Expand the Views folder for your role (Lecturer, Coordinator, Manager).
   -Right-click on a .cshtml file (e.g., Dashboard.cshtml) and select View in Browser.

## 🔐 Login Instructions:

To access a specific view, use the following credentials:

Role	Username	Password:
Lecturer:	Lecturer	12345
Coordinator:	Coordinator	12345
Manager:	Manager	12345

Alternatively, you can launch individual views directly from the file explorer if needed.

---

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

