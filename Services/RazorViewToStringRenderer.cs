using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Razor;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewEngines;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.Options;

namespace AspNetHtmxDemo.Services;

public interface IRazorViewRenderer
{
    /// <summary>
    /// Renders an application-relative Razor view directly to the HTTP response.
    /// </summary>
    Task RenderAsync<TModel>(HttpContext httpContext, string viewPath, TModel model);
}

public sealed class RazorViewRenderer : IRazorViewRenderer
{
    private static readonly ActionDescriptor ActionDescriptor = new();

    private readonly ICompositeViewEngine _viewEngine;
    private readonly ITempDataDictionaryFactory _tempDataFactory;
    private readonly IHttpResponseStreamWriterFactory _writerFactory;
    private readonly IModelMetadataProvider _metadataProvider;
    private readonly HtmlHelperOptions _htmlHelperOptions;

    public RazorViewRenderer(
        ICompositeViewEngine viewEngine,
        ITempDataDictionaryFactory tempDataFactory,
        IHttpResponseStreamWriterFactory writerFactory,
        IModelMetadataProvider metadataProvider,
        IOptions<MvcViewOptions> viewOptions)
    {
        _viewEngine = viewEngine;
        _tempDataFactory = tempDataFactory;
        _writerFactory = writerFactory;
        _metadataProvider = metadataProvider;
        _htmlHelperOptions = viewOptions.Value.HtmlHelperOptions;
    }

    public async Task RenderAsync<TModel>(HttpContext httpContext, string viewPath, TModel model)
    {
        ArgumentNullException.ThrowIfNull(httpContext);
        ArgumentException.ThrowIfNullOrWhiteSpace(viewPath);

        var view = GetView(viewPath);
        using var disposableView = view as IDisposable;

        var response = httpContext.Response;
        if (string.IsNullOrEmpty(response.ContentType))
        {
            response.ContentType = "text/html; charset=utf-8";
        }

        await using var writer = _writerFactory.CreateWriter(response.Body, Encoding.UTF8);
        var viewContext = CreateViewContext(httpContext, view, model, writer);

        await view.RenderAsync(viewContext);
        viewContext.TempData.Save();
        await writer.FlushAsync();
    }

    private ViewContext CreateViewContext<TModel>(HttpContext httpContext, IView view, TModel model, TextWriter writer)
    {
        var actionContext = new ActionContext(httpContext, httpContext.GetRouteData(), ActionDescriptor);

        var viewData = new ViewDataDictionary<TModel>(
            _metadataProvider,
            new ModelStateDictionary())
        {
            Model = model
        };

        var tempData = _tempDataFactory.GetTempData(httpContext);

        return new ViewContext(
            actionContext,
            view,
            viewData,
            tempData,
            writer,
            _htmlHelperOptions);
    }

    private IView GetView(string viewPath)
    {
        if (viewPath[0] is not ('~' or '/'))
        {
            throw new ArgumentException(
                "The view path must be application-relative and start with '~/' or '/'.",
                nameof(viewPath));
        }

        var result = _viewEngine.GetView(executingFilePath: null, viewPath, isMainPage: true);
        if (result.Success)
        {
            return result.View;
        }

        var searched = string.Join(Environment.NewLine, result.SearchedLocations);

        throw new InvalidOperationException(
            $"Unable to find view '{viewPath}'. The following locations were searched:{Environment.NewLine}{searched}");
    }
}
