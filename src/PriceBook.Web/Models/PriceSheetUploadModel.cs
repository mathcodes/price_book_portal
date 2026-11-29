using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace PriceBook.Web.Models;

public class PriceSheetUploadModel
{
    [Required]
    [DataType(DataType.Date)]
    public DateOnly? EffectiveDate { get; set; }

    [Required]
    public IFormFile? File { get; set; }
}
