<h1>Seafoam University CMCS</h1>
<h2>PROG6212 POE Part 3 | By ST10434135</h2>
<hr>

<h3>Contents</h3>
<ul>
    <li><a href="#video">Video Presentation</a></li>
    <li><a href="#powerpoint">PowerPoint Presentation</a></li>
    <li><a href="#description">Description</a></li>
    <li><a href="#run">How to Run the Project</a></li>
    <li><a href="#login">Login Instructions</a></li>
    <li><a href="#browser">Recommended Browser</a></li>
    <li><a href="#highlights">Project Highlights</a></li>
    <li><a href="#part3">New Additions for Part 3</a></li>
    <li><a href="#references">References</a></li>
</ul>
<hr>

<h2 id="video">Video Presentation</h2>
<p>[Placeholder for video presentation link]</p>

<h2 id="powerpoint">PowerPoint Presentation</h2>
<p>[Placeholder for PowerPoint presentation link]</p>
<hr>

<h2 id="description">Description</h2>
<p>
The Contract Monthly Claim System (CMCS) is a web-based ASP.NET Core MVC application built on .NET 8 LTS 
and backed by an SQLite database. It manages the lifecycle of monthly claims submitted by lecturers, reviewed 
by coordinators, and approved by managers. The system includes dashboards, data driven views, status workflows, 
file uploads, consistent status tracking throughout the workflow, automatic claim processing, 
and calculations for lecturer claim totals.
</p>

<p>
The goal of the CMCS is to streamline claim processing, reduce manual administrative work, and provide 
role specific interfaces for efficient approval and record management. The HR administrator role provides 
expanded oversight for auditing, reporting, and staff management.
</p>
<hr>

<h2 id="run">How to Run the Project</h2>
<ol>
    <li>Clone the repository using the green Code button.</li>
    <li>Open Visual Studio 2022 and select "Clone a Repository". Paste the repository link.</li>
    <li>Allow the project to load, restore dependencies, then press <strong>F5</strong> to run the system.</li>
    <li>To preview individual UI pages, open Solution Explorer, navigate to a .cshtml file, right-click, and choose "View in Browser".</li>
</ol>
<hr>

<h2 id="login">Login Instructions</h2>
<p>Use the following accounts to test each role:</p>

<table>
    <thead>
        <tr>
            <th>Role</th>
            <th>Username</th>
            <th>Password</th>
        </tr>
    </thead>
    <tbody>
        <tr>
            <td>Lecturer</td>
            <td>dylan</td>
            <td>12345</td>
        </tr>
        <tr>
            <td>Coordinator</td>
            <td>kim</td>
            <td>12345</td>
        </tr>
        <tr>
            <td>Manager</td>
            <td>nigel</td>
            <td>12345</td>
        </tr>
        <tr>
            <td>HR Admin</td>
            <td>hr</td>
            <td>hr123</td>
        </tr>
    </tbody>
</table>
<hr>

<h2 id="browser">Recommended Browser</h2>
<p>Google Chrome is recommended for consistent rendering and reliable PDF generation.</p>
<hr>

<h2 id="highlights">Project Highlights</h2>
<ul>
    <li>Role based dashboards for Lecturer, Coordinator, Manager, and HR users.</li>
    <li>Custom authentication and authorization implemented without ASP.NET Identity.</li>
    <li>SQLite database with EF Core for structured claim and user management.</li>
    <li>Modern GUI using a seafoam themed palette for consistency and accessibility.</li>
    <li>File upload validation for supporting documentation.</li>
    <li>Status workflow supporting Submitted → Pending → Approved/Rejected processes.</li>
    <li>LINQ-based calculations for lecturer hours and pay totals.</li>
    <li>Real-time statistics displayed on dashboards.</li>
    <li>Invoice generation using HTML templates converted into downloadable PDFs.</li>
    <li>Responsive, clean UI built with reusable components and FontAwesome icons.</li>
</ul>
<hr>

<h2 id="part3">New Additions for Part 3</h2>
<p>The following functionality has been introduced specifically for Part 3:</p>

<ul>
    <li><strong>Custom Authentication System:</strong>  
        Implemented without using ASP.NET Identity. User accounts, passwords, and role assignments are stored in SQLite.  
        Login sessions use lightweight logic to validate credentials and maintain authorization state.
    </li>
    <li><strong>HR Administrator Role:</strong>  
        A new elevated role with broader access for oversight, auditing, staff management, and system reporting.
    </li>
    <li><strong>Invoice PDF Generation:</strong>  
        Functional invoice pages are rendered using HTML templates and exported as downloadable PDF files.
    </li>
    <li><strong>Enhanced Claim Logic:</strong>  
        Additional validation rules and structured claim handling logic to improve accuracy and workflow consistency.
    </li>
    <li><strong>Improved System Integration:</strong>  
        Better cohesion between UI, controllers, and database structures, enabling smoother navigation and processing.
    </li>
</ul>
<hr>

<h2 id="references">References</h2>
<p>All project references can be found in:</p>
<p><code>/CODE REFERENCES/References.txt</code></p>
