# Give-AID - Full-Stack NGO & Donation Management Platform

**Give-AID** is a complete, fully functional full-stack web application built with **ASP.NET Core MVC**, **Entity Framework Core**, and **SQL Server**. It serves as an all-in-one non-governmental organization platform bringing together NGOs, welfare causes, corporate partners, donors, and volunteers.

---

## 🌟 Key Features

### Public Platform
- **Hero & Impact Showcase**: Hero section with mission statement *"Together, We Can Make a Difference"*, impact counters (Total Raised, People Helped, Active Programmes, Partners).
- **Welfare Causes System**: Browse causes across Children, Education, Disabled Persons, Women, Youth, Elderly, Healthcare, and Emergency Relief with live goal vs raised progress bars.
- **NGO Directory & Profiles**: Browse certified non-profits, view mission statements, contact details, and host programmes.
- **Programmes & Events**: Browse upcoming community events, view details, location, dates, and max capacity.
- **Partners & Supporters**: Corporate and institutional partner listing with website links.
- **Gallery**: Image gallery with category filtering.
- **Help Centre**: Searchable and filterable FAQ interface with category tabs and accordion answers.
- **Contact Us**: Contact form saving messages to database with instant flash feedback.

### Complete Donation Workflow
- **Cause & Amount Selector**: Choose preset amounts ($25, $50, $100, $250) or enter custom amount.
- **Authentication Guard**: Prompts non-logged in users to register/login before completing donation.
- **Dummy Card Validation**: Format validation for 16-digit card numbers, MM/YY expiry dates, and CVV codes.
- **Data Privacy & Security**: Full card numbers and CVV codes are **NEVER** stored. Stores only masked card (`************1234`), last 4 digits, and a generated transaction ID (`DON-YYYYMMDD-XXXX`).
- **Real-Time Cause Update**: Automatically increments `Cause.AmountRaised` in the database upon successful donation.
- **Tax-Deductible Receipts**: Printable donation receipt view with transaction ID and email copy delivery.

### User Portal
- **Dashboard**: Personal summary cards (Total Donated, Donation Count, Registered Programmes, Open Queries), recent donation table, upcoming registered programmes.
- **Profile Management**: Update contact and professional details, change password. Security policies enforce read-only state for User ID, Role, Account Status, and Donation records.
- **My Donations**: Complete donation history with tax receipt links.
- **My Programmes**: Registered programme list with cancellation option.
- **Support Queries**: Submit query tickets across categories (Donation, Programme, Account, NGO, General, Other) and view admin replies.
- **Invite a Friend**: Send invitation email templates with personal notes.

### Admin Control Panel (`/Admin`)
- **Executive Dashboard**: Metric cards and interactive **Chart.js** charts (*Donations Growth & Monthly Trends* and *Donations by Cause Category*).
- **Full CRUD Operations**:
  - **Users**: Search, filter, inspect details, activate/deactivate user accounts. No raw password exposure.
  - **NGOs**: Create, edit, delete, activate/deactivate, upload logo.
  - **Partners**: Create, edit, delete, activate/deactivate, display order sorting, upload logo.
  - **Causes**: Create, edit, delete, activate/deactivate, upload cover image, set goal targets.
  - **Programmes**: Create, edit, delete, set capacity, view registered participants list.
  - **Gallery**: Upload gallery images, tag categories and programmes.
  - **FAQs**: Create, edit, delete FAQs, category tagging, display ordering.
  - **About Content**: Edit About Us text copy, add/remove leadership team members.
  - **Queries**: Filter by status (Open, In Progress, Replied, Closed), post admin replies (notifies user email & updates ticket status).
  - **Donations Audit**: Search transactions by ID or donor name, filter by cause or status.
  - **Contact Submissions**: View incoming contact messages, mark as read, archive.
  - **Analytics Reports & CSV Export**: Summary reports, cause distributions, CSV exports for `Donations` and `Users`.

---

## 🛠️ Technology Stack

- **Backend**: C#, ASP.NET Core MVC (.NET 10/8), Entity Framework Core
- **Database**: SQL Server / LocalDB (`(localdb)\mssqllocaldb`)
- **Authentication & Authorization**: ASP.NET Core Identity, Role-Based Access Control (`Admin`, `User`)
- **Frontend**: HTML5, CSS3, Bootstrap 5, Bootstrap Icons, JavaScript, Chart.js
- **Services**: `EmailService` (HTML email templates + dev fallback logger), `FileUploadService` (image upload validation & storage)

---

## 🔐 Demo Credentials

| Role | Email | Password | Access Path |
| :--- | :--- | :--- | :--- |
| **Administrator** | `admin@giveaid.org` | `Admin@123456` | `/Admin` |
| **Demo Donor User** | `user@giveaid.org` | `User@123456` | `/User/Dashboard` |

*Note: Credentials are for local development and demonstration purposes.*

---

## 📁 Project Structure

```
GiveAid/
│
├── Controllers/
│   ├── AccountController.cs       # Login, Register, Logout, AccessDenied
│   ├── AdminController.cs         # Admin Dashboard, CRUD for Users, NGOs, Partners, Causes, Programmes, etc.
│   ├── DonateController.cs        # Cause selection, Checkout, ProcessDonation, Receipt
│   ├── HomeController.cs          # Index, About, Partners, NGOs, Gallery, Contact, HelpCentre
│   ├── ProgrammesController.cs    # Programme list, details, register interest
│   └── UserController.cs          # Dashboard, Profile, MyDonations, MyProgrammes, MyQueries, Invite
│
├── Data/
│   ├── ApplicationDbContext.cs    # EF Core DbContext with entity relationships & unique constraints
│   └── DbInitializer.cs           # Database creation & automatic seeding of realistic demo data
│
├── Models/                        # Domain entities (ApplicationUser, NGO, Partner, Cause, Donation, etc.)
├── Services/                      # EmailService (SMTP + fallback) & FileUploadService
├── ViewModels/                    # LoginViewModel, RegisterViewModel, DonateViewModel, AdminDashboardViewModel, etc.
├── Views/                         # Razor views for Home, Donate, Programmes, Account, User, and Admin
├── wwwroot/
│   ├── css/site.css               # Give-AID visual identity theme (Deep Teal #0f766e, Warm Orange #f97316)
│   ├── js/site.js                 # Card input mask, expiry helper, file preview, submit spinner
│   └── uploads/                   # Organized folders for uploaded images
├── appsettings.json               # Database connection string and SMTP settings
└── Program.cs                     # Middleware configuration, Identity, EF Core, Dependency Injection
```

---

## 🚀 Installation & How to Run

### Prerequisites
- [.NET 8.0 or .NET 10.0 SDK](https://dotnet.microsoft.com/download)
- SQL Server or SQL Server LocalDB (`MSSQLLocalDB`)

### Setup Steps
1. **Clone / Open Workspace**:
   Navigate to the project root directory:
   ```bash
   cd "e:\Hanan work\GIVE-AID"
   ```

2. **Database Connection Configuration**:
   The default connection string in `appsettings.json` uses SQL Server LocalDB:
   ```json
   "ConnectionStrings": {
     "DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=GiveAidDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True"
   }
   ```
   If using a full SQL Server instance, update `Server=.` or `Server=YOUR_SERVER_NAME`.

3. **Build & Run**:
   Run the application using the dotnet CLI:
   ```bash
   dotnet run --urls "http://localhost:5080"
   ```

4. **Automatic Database Creation & Seeding**:
   Upon launching, `DbInitializer.InitializeAsync` automatically creates the SQL Server database schema and seeds all demo data (Admin, Users, 5+ NGOs, 6+ Partners, 8 Causes, 8+ Programmes, Gallery, FAQs, About sections, Team, Supporters, Careers, Donations, Queries).

5. **Open Browser**:
   Navigate to `http://localhost:5080/` in your web browser.

---

## 📧 Email Configuration (SMTP)

In development mode, if SMTP credentials are not specified in `appsettings.json`, `EmailService` logs email messages safely to the console/logger without crashing.

To connect a live SMTP server, update `appsettings.json`:
```json
"Smtp": {
  "Host": "smtp.mailtrap.io",
  "Port": "587",
  "Username": "your_username",
  "Password": "your_password",
  "From": "no-reply@giveaid.org"
}
```

---

## 💳 Academic Payment System Explanation

This application implements a **dummy academic payment system**:
- Card numbers (16 digits), expiry dates (MM/YY), and CVV codes are strictly validated on input.
- Full credit/debit card numbers and CVV codes are **NEVER** stored in the database or server logs.
- Only the masked card number (e.g. `************1234`), last 4 digits, and generated transaction ID (e.g. `DON-20260814-0001`) are persisted for audit and receipt generation.

---

## 📄 License & Academic Note
This project was built as an academic e-project portfolio application for **Give-AID**.
