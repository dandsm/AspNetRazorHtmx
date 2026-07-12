using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace AspNetHtmxDemo.Services;

public sealed class FlashMessageService(ITempDataDictionaryFactory tempDataFactory)
{
    private const string FlashKey = "Flash";

    public void Set(HttpContext httpContext, string message)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(message);

        var tempData = tempDataFactory.GetTempData(httpContext);
        tempData[FlashKey] = message;
        tempData.Save();
    }
}