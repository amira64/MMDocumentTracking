namespace MMDocumentTracking.Models
{
    public class DashboardViewModel
    {
        public int CompletedDocuments { get; set; }
        public int CancelledDocuments { get; set; }
        public int WaitingDocuments { get; set; }
        public int UnderProcessingDocuments { get; set; }
        public string ChartImageBase64 { get; set; }
        public string ChartBase64 { get; set; } // For exporting chart image
        public string MinistryOrCompanyFilter { get; internal set; }
        public string StatusFilter { get; internal set; }
        public string ClassificationFilter { get; internal set; }
        public string ImportanceClassificationFilter { get; internal set; }


        // New properties
        public string ChartType { get; set; } = "pie"; // default
        public int ChartWidth { get; set; } = 400;     // default smaller size
        public int ChartHeight { get; set; } = 300;
    }
}
