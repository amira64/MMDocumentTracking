namespace MMDocumentTracking.Models
{
    public class CreateDocumentViewModel
    {
        public Document Document { get; set; } = new Document();
        public Comments Comments { get; set; } = new Comments();

        public List<int> SelectedMinistryIds { get; set; } = new List<int>();

        public List<Ministry> AllMinistries { get; set; } = new List<Ministry>();
    }
}
