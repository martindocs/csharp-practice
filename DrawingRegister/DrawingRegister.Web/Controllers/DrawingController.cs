using DrawingRegister.Data.Context;
using DrawingRegister.Data.Entities;
using DrawingRegister.Web.Models.Drawing.Add;
using DrawingRegister.Web.Models.Drawing.Details;
using DrawingRegister.Web.Models.Drawing.Edit;
using DrawingRegister.Web.Models.Drawing.Index;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace DrawingRegister.Web.Controllers
{
    public class DrawingController : Controller
    {
        private readonly AppDbContext _context;

        public DrawingController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        // the ? goes on the action parameters in Index(...), because that’s where the filter values arrive from the URL
        /*
            The nullable idea only applies where “empty” is a valid state:
            - Form ViewModels (Create/Edit): the user hasn’t filled it in yet → nullable.
            - Filter parameters: the user hasn’t chosen a filter → nullable.
            - Table row ViewModel: data already in the database → match the entity.
         
         */
        public async Task<IActionResult> Index(string? query, Status? status, int? projectId, string? sortBy, string? sortDir, int page = 1, int pageSize = 10)
        {
            // *** VERSION 1 - WITH INCLUDE ***
            /* 
                * One trade-off if we need only one prop from db Include(d => d.Project) loads the full Project object, but you only need its Name. Better use is Select V2
                * Include means “load the full entity, plus this related entity too.” You get tracked entity objects back, which is what you want when you’ll edit and save them (Edit/Delete actions).
                * Rule of thumb: Loading to modify → ise Include (or Find)
                
                Tracking:
                * Tracking means EF’s DbContext keeps a list of every entity it loaded, along with a snapshot of the values as they were when loaded. That list is called the change tracker.
                * When you call SaveChanges(), EF compares each tracked entity to its snapshot. If you changed drawing.Name after loading it, EF sees the difference and generates an UPDATE for just that row.
                * Tracked: needed for edit and delete, but costs memory and time per entity.
             */
            var drawingsV1 = await _context.Drawings
                .OrderBy(d=>d.Id)
                .Take(10)
                .Include(d => d.Project)
                .ToListAsync();
            
            var drawingsView1 = new List<RowDrawingViewModel>();
            foreach (var drawing in drawingsV1) {
                drawingsView1.Add(new RowDrawingViewModel
                {
                    Id = drawing.Id,
                    Name = drawing.Name,
                    DocumentNumber = drawing.DocumentNumber,
                    DrawingType = drawing.DrawingType,
                    DrawingStatus = drawing.DrawingStatus,
                    ReleaseDate = drawing.ReleaseDate,
                    //Project = drawing.Project
                });
            }

            // *** VERSION 2 - WITH SELECT ***
            /*
                * EF turns that into a join and fetches only those columns, with no Include needed. It also lets you add derived columns later, like a revision count or the latest revision letter.
                * EF sees d.Project.Name inside the projection and builds the join itself.
                * Select only describes the query. ToListAsync() is what sends it to the database.
                
                REMEMBER 
                * Mixing with Include: if you use Select, Include is ignored.
                * Select means “give me only this shape.” You get plain ViewModel objects back, nothing tracked, which is what you want for read-only screens like a list page.
                * Rule of thumb: reading to display → use Select
                * "Select" results aren’t tracked: a ViewModel is a plain object EF knows nothing about.
                * Untracked: faster and lighter, ideal for read-only lists. That matters when a page loads many rows.
             
             */

            /*
                Query Syntax:
                var movies = from m in _context.Movie
                         where m.Rating > 7
                         select m;

                Method Syntax:
                var movies = _context.Movie
                      .Where(m => m.Rating > 7);             
                
                Generally, the order is:
                - Where() – Filter records.
                - OrderBy() / OrderByDescending() – Sort records.
                - Skip() – Skip records (pagination).
                - Take() – Limit the number of records.
              */
                                 

            // FILTERING
            IQueryable<Drawing> drawingsV2 = _context.Drawings;
                       

            if (!String.IsNullOrEmpty(query))
            {
                //var isNumber = int.TryParse(query, out int drwNumber);

                //if(isNumber)
                //{
                //    drawingsV2 = drawingsV2.Where(drw => drw.DocumentNumber == drwNumber);
                //}else
                //{                    
                //    drawingsV2 = drawingsV2.Where(drw => drw.Name.Contains(query));
                //}

                drawingsV2 = drawingsV2.Where(drw => drw.Name.Contains(query) || drw.DocumentNumber.Contains(query));

            }                    

            if (status.HasValue)
            {
                drawingsV2 = drawingsV2.Where(drw => drw.DrawingStatus == status);
            }   

            if (projectId.HasValue)
            {
                drawingsV2 = drawingsV2.Where(drw => drw.ProjectId == projectId);
            }


            // PAGINATION            
            var totalCount = await drawingsV2.CountAsync(); // total count of records
            pageSize = Math.Clamp(pageSize, 5, 50); // it keeps the page size between 5 and 50 rows, so a user can’t ask for 1000.
            var totalPages = Math.Ceiling(totalCount / (decimal)pageSize); // it’s the total number of pages, rounded up. It’s only the upper limit
            // it keeps the page inside the valid range, from 1 to the last page. 
            // for edge case when query return 0 , and the totalPages will be zero, the min page Clamp(page, 1, 1)
            //            Clamp(page, 1, Math.Max(1, 0) = 1) ==> page = 1
            page = Math.Clamp(page, 1, Math.Max(1, (int)totalPages));
            
            // SORTING
            //ViewBag.NameSortParam = String.IsNullOrEmpty(sortBy) ? "name" : "";
            //ViewBag.DrawingNumberSortParam = String.IsNullOrEmpty(sortBy) ? "drawing" : "";
            var desc = sortDir == "desc"; // by default is in asc order 

            /*
                we use tiebraker .ThenBy() - Because OrderBy on a column with duplicate values doesn’t say what order the tied rows come back in. The database is free to return them in any order, and that order can change between queries.                     
             */
            switch (sortBy)
            {
                case "name":
                    drawingsV2 = desc
                        ? drawingsV2.OrderByDescending(drw => drw.Name).ThenBy(drw=>drw.Id) 
                        : drawingsV2.OrderBy(drw => drw.Name).ThenBy(drw => drw.Id); // ThenBy is ascending by default
                    break;
                case "drawing":
                    drawingsV2 = desc 
                        ? drawingsV2.OrderByDescending(drw => drw.DocumentNumber).ThenBy(drw => drw.Id)
                        : drawingsV2.OrderBy(drw => drw.DocumentNumber).ThenBy(drw => drw.Id);
                    break;
                default:
                    drawingsV2 = drawingsV2.OrderBy(drw => drw.Id); // asc order
                    break;
            }

            drawingsV2 = drawingsV2
                  // Where, OrderBy, Skip and Take all preserve the element type IQueryable
                  //.OrderBy(drw => drw.Id)
                  /*
                        Skip                Take    Shown Items on the Page
                        1 - 1 * 5 = 0       5               0 - 5   
                        2 - 1 * 5 = 5       5               5 - 10
                        3 - 1 * 5 = 10      5               10 - 15
                        4 - 1 * 5 = 15      5               15 - 20
                        5 - 1 * 5 = 20      5               20 - 25
                      Take
                     */
                  .Skip((page - 1) * pageSize)
                  .Take(pageSize);


            var rowDrawing = drawingsV2// Select can change the type so it needs to be separated when building the query
              .Select(drw => new RowDrawingViewModel
              {
                  Id = drw.Id,
                  Name = drw.Name,
                  DocumentNumber = drw.DocumentNumber,
                  DrawingType = drw.DrawingType,
                  DrawingStatus = drw.DrawingStatus,
                  ReleaseDate = drw.ReleaseDate,
                  ProjectName = drw.Project.Name
              }).ToListAsync();
                       

            return View(new IndexDrawingViewModel
            {
                
                Query = query,
                Status = status,
                SortBy = sortBy,
                SortDir = sortDir,
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount,
                ProjectId = projectId,
                Drawings = await rowDrawing,
                Projects = await PopulateProjects(),
            });
            /*
                What to check:

                Row count: the table should shrink to the matches. If you search for something you know exists (a document number from the Index page), you should see it.
                Empty search: /Drawing/Index with no query string should still show everything, which proves “no filter” is a valid state.
                No match: search for gibberish and confirm you get an empty table, not an error.
                Case: try upper and lower case. Whether it matches depends on your database collation, so just observe it.            
             
             */
        }


        private async Task<List<SelectListItem>> PopulateProjects()
        {
            var projectsList = await _context.Projects.Select(p => new SelectListItem
            {
                Value = p.Id.ToString(),
                Text = p.Name,
            }).ToListAsync();

            return projectsList;
        }

        [HttpGet]
        public async Task<IActionResult> AddDrawing()
        {          
            return View(new AddDrawingViewModel
            {
                Projects = await PopulateProjects()
            });
        }

        [ValidateAntiForgeryToken]
        [HttpPost]
        public async Task<IActionResult> AddDrawing(AddDrawingViewModel addDrawingViewModel)
        {
            /*
                ModelState - is a dictionary of errors, keyed by field name, that lives for the duration of one request. Model binding fills it automatically: if the user types “abc” into a number field, binding adds an error under DocumentNumber. ModelState.IsValid just means “that dictionary has no errors.”             
             */
            if (ModelState.IsValid)
            {
                // use AnyAsync not FindAsync and Find get the entity with this primary key
                /*
                    For anything else you write a condition, and these are the ones you’ll use constantly:

                    AnyAsync(d => ...): does at least one match? Returns bool. Use for yes/no checks like your duplicate test.
                    FirstOrDefaultAsync(d => ...): give me the first match, or null. Use when you need the entity itself.
                    SingleOrDefaultAsync(d => ...): like FirstOrDefault, but throws if more than one matches. Good when you expect exactly one, like a unique DocumentNumber.
                    CountAsync(d => ...): how many match? You’ll need this for the paging total.
                    Where(...): not a lookup but a filter that stays in the chain. This is what your search and filters will use.
                 
                 */
                var drawingNumber = await _context.Drawings.AnyAsync(drw=> drw.DocumentNumber == addDrawingViewModel.DocumentNumber);

                if(drawingNumber)
                {
                    /*
                        - nameof(x) gives the name of something, as a string, at compile time.
                                nameof(vm.DocumentNumber)   // "DocumentNumber"
                                nameof(Index)               // "Index"

                        It never reads the value. Use it whenever you need a name as text.

                        - typeof(X) gives a System.Type object describing a type, not a value or a name.
                                typeof(Status)              // a Type object for the Status enum

                        You used it with Enum.GetValues(typeof(Status)). Use it when an API wants the type itself.

                        Quick rule:

                        - Need the name as text → nameof
                        - Need the value → just read the property
                        - Need the type itself → typeof

                       */

                    /*
                        AddModelError(key, message) lets you add your own entry to that dictionary:

                        ModelState.AddModelError(nameof(addDrawingViewModel.DocumentNumber), "Drawing number already exists.");

                        * The first argument is the key: which field the error belongs to. nameof(...) gives you the string "DocumentNumber" without typos. It must match the property name (and so the input’s name) for the error to attach to that field.
                        * The second is the message the user sees.
                        * Passing an empty string "" as the key makes it a model-level error, not tied to any field.
                     
                      */
                    ModelState.AddModelError(nameof(addDrawingViewModel.DocumentNumber), "Drawing number already exists.");
                    addDrawingViewModel.Projects = await PopulateProjects();
                    return View(addDrawingViewModel);
                }

                var newDarwing = new Drawing
                {
                    //DocumentNumber = addDrawingViewModel.DocumentNumber.Value,
                    DocumentNumber = addDrawingViewModel.DocumentNumber,
                    Name = addDrawingViewModel.Name,
                    Path = addDrawingViewModel.Path,
                    DrawingType = addDrawingViewModel.DrawingType.Value,
                    DrawingStatus = addDrawingViewModel.DrawingStatus.Value,
                    ReleaseDate = addDrawingViewModel.ReleaseDate,
                    ProjectId = addDrawingViewModel.ProjectId.Value
                };

                _context.Drawings.Add(newDarwing);


                // Race condition. When two or more users save the document number 
                try
                {
                    await _context.SaveChangesAsync();                    
                }
                catch (DbUpdateException ex)
                {

                    ModelState.AddModelError(nameof(addDrawingViewModel.DocumentNumber), "Drawing number already exists.");
                    addDrawingViewModel.Projects = await PopulateProjects();
                    return View(addDrawingViewModel);
                }

                /*
                      TempData: a short-lived store that survives one redirect. You set it in a POST, redirect, and the next request reads it once, then it’s gone. It’s for page-level messages after an action: “Drawing saved”, “Drawing deleted”.

                    AddModelError: adds an error to ModelState, which exists for the current request only. It’s for validation problems with the data the user just submitted, and you use it when you return View(...) (no redirect) so the form re-renders with the user’s input still in it, and the error sits next to the field.
                 
                    When to use which:

                    * User submitted something invalid, you re-show the form → ModelState / AddModelError.
                    * Action succeeded (or failed for a non-input reason), you redirect → TempData.
                  */
                TempData["Success"] = "Drawing Saved Successfully.";  

                return RedirectToAction(nameof(Index));
            }
            addDrawingViewModel.Projects = await PopulateProjects();
            return View(addDrawingViewModel);
        }


        [HttpGet]
        public async Task<IActionResult> EditDrawing(int id)
        {
            var drawing = await _context.Drawings.FirstOrDefaultAsync(drw => drw.Id == id);

            if(drawing == null) return NotFound();            
                
            return View(new EditDrawingViewModel
            {
                DocumentNumber = drawing.DocumentNumber,
                Name = drawing.Name,
                Path = drawing.Path,
                DrawingType = drawing.DrawingType,
                DrawingStatus = drawing.DrawingStatus,
                ProjectId = drawing.ProjectId,
                Projects = await PopulateProjects(),
                ReleaseDate = drawing.ReleaseDate              
            });                
        }

        [ValidateAntiForgeryToken]
        [HttpPost]
        public async Task<IActionResult> EditDrawing(EditDrawingViewModel editDrawingViewModel)
        {

            if(ModelState.IsValid)
            {
                var drawing = await _context.Drawings.FirstOrDefaultAsync(drw => drw.Id == editDrawingViewModel.Id);

                if (drawing == null) return NotFound();
                
                // drawing do not point itself AND does a different drawing already own entered number?
                var checkDrwNumberDuplicated = await _context.Drawings.AnyAsync(drw => drw.Id != editDrawingViewModel.Id && drw.DocumentNumber == editDrawingViewModel.DocumentNumber);

                if (checkDrwNumberDuplicated)
                {
                    ModelState.AddModelError(nameof(editDrawingViewModel.DocumentNumber), "Drawing number already exists.");

                    editDrawingViewModel.Projects = await PopulateProjects();
                    return View(editDrawingViewModel);
                }

                //drawing.DocumentNumber = editDrawingViewModel.DocumentNumber.Value;
                drawing.DocumentNumber = editDrawingViewModel.DocumentNumber;
                drawing.Name = editDrawingViewModel.Name;
                drawing.Path = editDrawingViewModel.Path;
                drawing.DrawingType = editDrawingViewModel.DrawingType.Value;
                drawing.DrawingStatus = editDrawingViewModel.DrawingStatus.Value;
                drawing.ProjectId = editDrawingViewModel.ProjectId.Value;
                drawing.ReleaseDate = editDrawingViewModel.ReleaseDate;

                /*
                        use of _context.Update(object);

                        Update is for disconnected entities, objects EF isn’t tracking. Update(entity) says “start tracking this, and assume every column changed.” Typical cases:

                        * An entity arrives from outside the context (an API body, a deserialized object) with no prior load.
                        * You want to skip the SELECT and just write: build new Drawing { Id = ..., ... }, call Update, save.      

                        The cost is every column goes into the UPDATE, and anything you didn’t set (like ReleaseDate) gets overwritten with null.
                        For a small project the performance is irrelevant; the real risk is the silent overwrite. For web forms, “load, change, save” is the safer default.
                    */

                // Race condition. When two or more users save the document number 
                try
                {
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateException ex)
                {
                    ModelState.AddModelError(nameof(editDrawingViewModel.DocumentNumber), "Drawing number already exists.");

                    editDrawingViewModel.Projects = await PopulateProjects();
                    return View(editDrawingViewModel);
                }

                TempData["Success"] = "Drawing Saved Successfully.";
                return RedirectToAction(nameof(Index));  
            }

            editDrawingViewModel.Projects = await PopulateProjects();
            return View(editDrawingViewModel);
        }

        [ValidateAntiForgeryToken] // protects against cross-site request forger
        [HttpPost]
        public async Task<IActionResult> DeleteDrawing(int id)
        {
            var drawing = await _context.Drawings.FirstOrDefaultAsync(drw => drw.Id == id);

            if (drawing == null) return NotFound();

            _context.Drawings.Remove(drawing);
            await _context.SaveChangesAsync();            

             TempData["Success"] = "Drawing Deleted Successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> DetailDrawing(int id)
        {
            // Filtering first matters, or you load all 150 drawings
            var viewModel = await _context.Drawings
                .Where(drw => drw.Id == id)
                .Select(drw => new DetailsDrawingViewModel
                {
                    Id = drw.Id,
                    DrawingDescription = drw.DrawingDescription,
                    DocumentNumber = drw.DocumentNumber,
                    DrawingName = drw.Name,
                    DrawingPath = drw.Path,
                    DrawingType = drw.DrawingType,
                    DrawingStatus = drw.DrawingStatus,
                    ReleaseDate = drw.ReleaseDate,
                    ProjectName = drw.Project.Name,
                    Revisions = drw.Revisions
                    .OrderByDescending(x => x.RevisionLetter)
                    .Select(rev => new RevisionRowViewModel
                    {
                        RevisionLetter = rev.RevisionLetter,
                        Description = rev.Description,
                        RevisionDate = rev.RevisionDate
                    }).ToList(),
                    Tags = drw.Tags.Select(tag => new TagRowViewModel
                    {
                        Name = tag.Name, 
                    }).ToList()
                }).FirstOrDefaultAsync(drw => drw.Id == id);
                
          
            if(viewModel == null) return NotFound();

            return View(viewModel);
        }
    }
}
