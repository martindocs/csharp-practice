## 2026-12-09
### Status

Search, filter, sort and paging work over 150 seeded drawings. Validation covers
basic rules, format, uniqueness (controller check, unique index and DbUpdateException
catch) and a cross-field rule. The Revision entity has a composite unique index on
(DrawingId, RevisionLetter), every seeded drawing has revisions, and the read-only
Details page shows the drawing and its revision history.

### Known limitations

- Create and Edit don't handle revisions yet. A drawing created through the app has
  no revisions, which breaks the intended rule "every drawing has at least one".
- Create and Edit don't handle tags or the drawing Description field yet.
- Revisions can't be added or deleted through the UI.

### Next version

**Revisions (planned design)**
- Create: first revision fields (letter, date, description) saved with the drawing
  in one SaveChanges.
- Edit: revision list, Add modal (own POST action, antiforgery), Delete per row.
  Modals sit outside the drawing's form.
- Guard: refuse to delete the last revision.
- Duplicate letter: controller check for a friendly message, on top of the unique index.
- Letter dropdown A-Z with used letters filtered out. The server must still check the
  posted letter is in the allowed list.

**Other**
- Details: Back link keeps search, filter and page state.
- Date range filter.
- Pager window (about 5 links around the current page).
- Shared IsDuplicateKey method for Create/Edit.
- Remove mapping duplication between Create and Edit.
- Project delete (check first, plus catch).
- Custom ValidationAttribute for the drawing number format.
- Show the date picker only when Status is Released.
- Tighten the DbUpdateException catch with the SqlException number check.
- Clean empty params (?status=&projectId=) in the form submit.
- Gallery on Details (needs file uploads).
- Audit fields, soft delete with a global query filter, ILogger.

### What I learned

- Entity attributes shape the database; ViewModel attributes shape the form and messages.
- Client and server validation read the same attributes. Tell them apart in the
  Network tab: no POST means client-side.
- Controller check gives the friendly message; the unique index is the guarantee.
- A dropdown or HTML5 control is only UI; the server must validate every posted value.
- Build the query with IQueryable and run it once at the end. Where/Select before
  FirstOrDefaultAsync keeps the work in the database.
- A ViewModel holds flat, ready-to-show data, not entities.
- A composite unique index makes the pair unique, not each column.
- Add-Migration creates the plan, Update-Database runs it.
- Parent-child design: required child rows are enforced in code, not by the database.

## 2026-12-01
- Detail Page
- Added Drawing Description to Drawing entity

## 2026-11-25
- Revision
- note: to drop database, in in Package Manager Console (Default project Data, startup project Web):
* Drop-Database (it asks for confirmation)
* Update-Database (recreates the tables from your migrations, empty)
* Run the app. Your SeedData should fill in the drawings and, now, the revisions.

## 2026-11-23
- Regex
- cross-field rule: IValidatableObject interface and customize Validate method on Add and Edit View Models
note: 
- Custom ValidationAttribute: skipped. Extract if a third place needs the rule.
- A shared private method for DbUpdateException ex in Crete and Edit method in the controller

## 2026-11-19
- Document NUmber change to string. Reason so document number could have text and numbers and also ability to use regex for filtering.
- Change:
* Switch entity Document Number to string
* add attribute [Required] [StringLength(50)]
* update AppContext to include HasMaxLength(50) for Document Number 
* update SeedData to include prefix for document number
* drop the database using SQL Server Object Explorer (delete db)
* fix code errors
* Delete the old files in the Data project’s Migrations folder. If not deleted the new migration builds on the old int history
* Add a fresh migration by 
 + go to Package Manager Console 
 + Set Default project to DrawingRegister.Data
 + Set the startup project to DrawingRegister.Web (Solution Explorer, right-click the project, Set as Startup Project)
 + Run: Add-Migration InitialCreate
 + Run: Update-Database
 + Run: app which trigger re-seeding

## 2026-11-18
- Validation
- Add client-side validation scripts to Create and Edit
- note:
 + Entity attributes (Data project): shape the database. EF Core reads [Required] and [StringLength] when it builds a migration. [Required] makes the column NOT NULL, and [StringLength(50)] makes it nvarchar(50). They protect the data at the last line, even if some other code path skips your form.
 + ViewModel attributes (Web project): shape the form. MVC reads them for ModelState and the messages the user sees. They don’t affect the database.

## 2026-11-12
- Pagination functionality
- note: Pager window (show 5 links around current page), revisit if page count grows.

## 2026-11-10
- Sorting functionality

## 2026-11-04
- Search functionality
- note: document number may need to be a string, as currently search is only either query(string) or drawing number(int)

```
drawingsV2 = drawingsV2.Where(drw =>
        drw.Name.Contains(query) || drw.DocumentNumber.Contains(query));
```

## 2026-11-03
- Refactoring drawing index page

## 2026-11-02
- Delete drawing operation

## 2026-10-30
- Edit drawing operation
- note: wrap SaveChanges in try/catch for DbUpdateException, Create and Edit. For edge case when two users saving the same number within milliseconds
```
try { await SaveChangesAsync(); redirect }
catch (DbUpdateException) { AddModelError on DocumentNumber, refill Projects, return View }
	
```

## 2026-10-29
- change JS fetch in the view model for server-side static. Use fetch in view model only for dependent dropdowns
- add attribute values in view model 
- add nullable for Drawing Number and other, so it wont show default values in the form, and also wont show in the error messages. In the DB the they props are still non-nullable.
- AddModelError for DB rules for Drawing Number
- use AnyAsync for other lookups instead of FindAsync as the second will get always by primary key

## 2026-10-26
- Add drawing operation

## 2026-10-22
- write DrawingController to show the list

## 2026-10-20
- create seed class for initial data 

## 2026-10-15: Setup the project
- Install pckg to both Data & Web: 
	- Microsoft.EntityFrameworkCore.Design
	- Microsoft.EntityFrameworkCore.SqlServer
	- Microsoft.EntityFrameworkCore.Tools
- Write DBContext class

```
    public class AppDbContext: DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
            
        }
    }
	
```
- add to dbContext public DbSet<> for each Entity class
- write connection string in appsettings.json
```
	 "ConnectionStrings": {
      "DefaultConnection": "Server=(localdb)\\MSSQLLocalDB;Database=DrawingRegister;Trusted_Connection=True;TrustServerCertificate=True"
    }
```
- register connection string in Program.cs
```
using DrawingRegister.Data.Context;
using Microsoft.EntityFrameworkCore;
...
// Registration for DbContext
builder.Services.AddDbContext<AppDbContext>(options => options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));
```
- Build Solution (if wont build Migration also won't work)
- Set as Startup Project: Web
- NuGet Console change Target Project: Data 
- Add Migration NameOfMigration
- Update DB

## 2026-10-14: Architecture
- Sketch app idea and the rough functionality
- Entities:  
  - **Project**: holds drawings related to the project, One-to-Many (one project - many drawings)
  - **Drawing**: One-to-Many (one drawing - many revisions) and Many-to-Many (many drawings - many tags)
  - **Revision**: Many-to-One 
  - **Tag**: Many-to-Many	
  - **Status** (Enum): holds status of the drawing
  - **Type** (Enum): holds type of the drawing

## 2026-10-12: Split into Web and Data project
- Entities, dbContext, Migrations live in DrawingRegister.Data - Target project. It holds the DbContext and entities, and it’s where the Migrations folder will be created.
- All the rest: Controllers, Views, JS live in DrawingRegister.Web - Startup project. It has Program.cs, the connection string and the registered context. EF starts this project to build your DbContext.