namespace QuanLyBangCapChungChi.Services.Interfaces
{
    public interface IFileStorageService
    {
        Task<string> UploadFileAsync(IFormFile file, string subFolder);
        Task<bool> DeleteFileAsync(string relativePath);
    }
}
