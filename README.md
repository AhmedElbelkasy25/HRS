# HRS

Human resources system for the HR user: employees, attendance, vacations and monthly
salaries. ASP.NET Core MVC on top of a Clean Architecture split (Domain, Application,
Infrastructure, Web).

## Requirements

- .NET 10 SDK
- SQL Server, LocalDB is enough on Windows

## Running it

1. Set the connection string in `HRS/appsettings.json` (`ConnectionStrings:DefaultConnection`).

2. Create the first HR account. Nothing is hard coded: the app only creates an HR user
   when the values below are supplied from local configuration.

   Visual Studio: right click the `HRS` project, choose **Manage User Secrets**, and add

   ```json
   {
     "BootstrapAdmin": {
       "UserName": "hr",
       "Email": "hr@example.com",
       "FullName": "HR manager",
       "Password": "choose a strong password"
     }
   }
   ```

   Command line:

   ```bash
   cd HRS
   dotnet user-secrets set "BootstrapAdmin:UserName" "hr"
   dotnet user-secrets set "BootstrapAdmin:Email" "hr@example.com"
   dotnet user-secrets set "BootstrapAdmin:Password" "choose a strong password"
   ```

   Environment variables work as well: `BootstrapAdmin__UserName`, `BootstrapAdmin__Email`,
   `BootstrapAdmin__Password`. Without them the app still starts, logs a warning, and
   creates no HR account.

3. Run the app. Migrations are applied at startup, so the database, the pages and the
   roles are created on the first run. To do it by hand:
   `dotnet ef database update --project HRS.Infrastructure --startup-project HRS`.

## What it does

- Login with username or email, logout, and an access denied page.
- User groups with per page view, add, edit and delete permissions, enforced on the
  server and reflected in the views.
- HR users with a group.
- Employees with personal and work data, and the SRS validations (11 digit phone, age
  at least 20, 14 digit national id, hiring date not before 2008, numeric salary).
- General settings: extra hour and deduction multipliers, weekly vacation days.
- Official vacations per year.
- Attendance: search by employee, department and period with paging, add, edit and
  delete records, import from Excel and export to Excel.
- Every list screen pages in the database: the filters, the order and the Skip/Take of
  the requested page run in SQL, with a separate count query for the pager, so a page
  loads ten rows instead of the whole table. The Excel export is the exception: it
  writes every row that matches the search.
- Salaries: monthly report per employee with attendance and absence days, extra and
  deducted hours, bonus, deduction and net salary, plus a printable slip.
- Clock times (attendance records and the employee schedule) are shown and entered on
  the 12 hour clock with the Arabic ص/م marker, so 17:00 reads 5:00 م. The stored value
  stays 24 hour and the salary calculation is unchanged.

## Notes and limits

- The salary calculation is a configurable default, not a payroll policy. Working days
  exclude the weekly vacations and the official vacations and stop at today for the
  current month; the hourly rate is the monthly salary divided by the working days and
  the scheduled hours; extra hours beyond the scheduled day use the extra multiplier and
  lateness or early leave uses the deduction multiplier. Review it with HR before using
  the numbers for real pay.
- Messages the SRS quotes verbatim (login, groups, employees, attendance, salary year)
  are kept in Arabic. The rest of the interface is English, matching the existing views.
- There is no test project yet; the flows were verified by running the app.

## User interface

The screens are Arabic and right to left, built on the InApp admin theme (MIT, see
THIRD-PARTY-NOTICES.md). The sidebar only shows the modules the signed in account can view, and
opening a page directly without permission returns the access denied page. List screens are
paginated, and the employee pickers on the attendance form and the salary filter search the
employees by name through `/Employees/Lookup`, which checks permissions on the server.

The result of an add, edit, delete, import or save shows as a toast in the corner of the
screen that dismisses itself after a few seconds (`_Messages.cshtml` renders it from
`TempData`, `wwwroot/js/toast.js` shows and hides it). Field level validation errors stay
inline under their fields.
