using Microsoft.AspNetCore.Http;
using System.Threading.Tasks;

namespace GiveAid.Services
{
    public interface IFileUploadService
    {
        Task<string?> UploadFileAsync(IFormFile? file, string subFolder);
        void DeleteFile(string? relativePath);
    }
}
