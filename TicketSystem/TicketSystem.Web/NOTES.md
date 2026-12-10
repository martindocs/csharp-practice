## 2026-12-10
Setup the project with Authentication:
- choose ASP.NET Core Web App (Model-View-Controller)
- then Authentication type: Individual Accounts. This adds ASP.NET Core Identity.
- Framework: the latest LTS installed
- Configure for HTTPS: leave ticked.
- Enable Docker: off.
- Do not use top-level statements: leave unticked

Then:
- first create the Web project TicketSystem.Web and put it in a solution called TicketSystem
- Then add the other projects (Data, and Services) as Class Library projects
- Database: Individual Accounts sets up SQL Server by default

Next:
- update the first migration by updating DB: Update-Database