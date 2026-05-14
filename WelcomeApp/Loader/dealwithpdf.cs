using UglyToad.PdfPig;

namespace WelcomeApp.Loader
{
    public static class Dealwithpdf
    {
        public static document Pdfloader(this document document,string filename)
        {
         
            PdfDocument file= PdfDocument.Open("./storage/"+filename);

            string content = string.Empty;
            foreach (var page in file.GetPages())
            {         
                 content += page.Text;
            }
            document.FileName = filename;
            //optional
            document.Content = content.Replace("\r", "").Replace("\n", "").Trim();
            document.metadata = file.Information.ToString();
            return document;
        }
        
        public static void downloadpdf(this IFormFile file)
        {
            var filePath = Path.Combine(Directory.GetCurrentDirectory(), "storage", file.FileName);
            var stream = new FileStream(filePath, FileMode.Create);
                file.CopyTo(stream);
            stream.Close();
        
        }

    }
    public class document
    {
        public string FileName { get; set; }
        public string Content { get; set; }
        public string metadata { get; set; }
    }
}
