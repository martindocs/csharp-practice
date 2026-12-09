using DrawingRegister.Data.Entities;
using Type = DrawingRegister.Data.Entities.Type;

namespace DrawingRegister.Web.Models.Drawing.Details
{
    public class DetailsDrawingViewModel
    {
        public int Id { get; set; }
        public string DocumentNumber { get; set; }
        public string DrawingName { get; set; }
        public string DrawingPath { get; set; }
        public Type DrawingType { get; set; }
        public Status DrawingStatus { get; set; }
        public DateTime? ReleaseDate { get; set; }
        public string? DrawingDescription { get; set; }
        public string ProjectName { get; set; }
        public List<RevisionRowViewModel> Revisions { get; set; } = new();
        public List<TagRowViewModel> Tags { get; set; } = new();

    }
}
