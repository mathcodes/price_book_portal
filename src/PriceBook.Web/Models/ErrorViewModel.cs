namespace PriceBook.Web.Models;

// ErrorViewModel represents the model for the error view, containing the RequestId property for troubleshooting purposes.  It also has a ShowRequestId property to indicate whether the RequestId should be displayed, based on whether it is not null or empty.
public class ErrorViewModel
{
    public string? RequestId { get; set; }

    public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);
}
