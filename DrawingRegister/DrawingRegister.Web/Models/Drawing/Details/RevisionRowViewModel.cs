using System.ComponentModel.DataAnnotations;

namespace DrawingRegister.Web.Models.Drawing.Details
{
    public class RevisionRowViewModel
    {
        public string RevisionLetter { get; set; }       
        public string Description { get; set; }
        public DateTime RevisionDate { get; set; }
    }
}