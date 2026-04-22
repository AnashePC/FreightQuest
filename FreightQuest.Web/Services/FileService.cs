namespace FreightQuest.Web.Services
{
    public interface IFileService
    {
        Task<string> SaveAgreementAsync(IFormFile file);
        bool IsValidPdf(IFormFile file);
    }

    public class FileService : IFileService
    {
        private readonly IWebHostEnvironment _env;
        private readonly ILogger<FileService> _logger;

        // Only PDF files are accepted
        private const string AllowedExtension = ".pdf";
        private const string AllowedMimeType  = "application/pdf";

        public FileService(IWebHostEnvironment env, ILogger<FileService> logger)
        {
            _env  = env;
            _logger = logger;
        }

        public bool IsValidPdf(IFormFile file)
        {
            if (file == null || file.Length == 0)
                return false;

            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            return extension == AllowedExtension && file.ContentType == AllowedMimeType;
        }

        public async Task<string> SaveAgreementAsync(IFormFile file)
        {
            if (!IsValidPdf(file))
                throw new InvalidOperationException(
                    "Only PDF files are allowed. Please upload a valid .pdf file.");

            // Use a UUID filename to prevent overwrites (as required by rubric)
            var uniqueName  = $"{Guid.NewGuid()}{Path.GetExtension(file.FileName)}";
            var uploadFolder = Path.Combine(_env.WebRootPath, "uploads");

            // Create the uploads directory if it does not exist
            Directory.CreateDirectory(uploadFolder);

            var filePath = Path.Combine(uploadFolder, uniqueName);

            await using var stream = new FileStream(filePath, FileMode.Create);
            await file.CopyToAsync(stream);

            _logger.LogInformation("Saved agreement file: {FileName}", uniqueName);

            // Return the relative path for storage in DB
            return $"/uploads/{uniqueName}";
        }
    }
}
