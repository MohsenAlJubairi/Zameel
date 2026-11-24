namespace Zameel.Web.Models;

public class ErrorViewModel
{
    public string? RequestId { get; set; }
    public string? DetailedError { get; set; }

    public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);
    public bool ShowDetailedError => !string.IsNullOrEmpty(DetailedError);
}
