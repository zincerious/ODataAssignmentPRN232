using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;

namespace ODataRepositories.InputFile
{
    public class DTOFile
    {
        [Required]
        public IFormFile FileInput { get; set; } = null!;
    }
}
