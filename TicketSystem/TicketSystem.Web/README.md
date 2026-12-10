# Ticket System

A small ASP.NET Core MVC ticket system, built to learn Identity and roles, a service layer, unit testing and Azure deployment.

## Projects

- **TicketSystem.Web**: controllers, views, ViewModels
- **TicketSystem.Services**: application logic
- **TicketSystem.Data**: entities and DbContext

References: Web → Services → Data (Web also references Data).

## Planned features

- Users create and view their own tickets
- Admins view all tickets and change their status
- Search, status filter, sorting and paging
- Comments on tickets
- Unit tests and Azure deployment

## Status

Register and login work. Ticket features are not built yet.

## Run locally

1. Open the solution in Visual Studio.
2. In the Package Manager Console, run `Update-Database`.
3. Run `TicketSystem.Web`.