using AspNetHtmxDemo.Data;
using AspNetHtmxDemo.Models;
using AspNetHtmxDemo.Services;

namespace AspNetHtmxDemo.Endpoints;

public static class ContactEndpoints
{
    private const int ContactsPerPage = 10;
    private const string IndexView = "~/Pages/Index.cshtml";
    private const string CreateView = "~/Pages/Create.cshtml";
    private const string DetailsView = "~/Pages/Details.cshtml";
    private const string EditView = "~/Pages/Edit.cshtml";

    public static IEndpointRouteBuilder MapContactEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var contacts = endpoints.MapGroup("/contacts");

        contacts.MapGet("/", GetContacts);
        contacts.MapGet("/create", GetCreateContact);
        contacts.MapPost("/", CreateContact);
        contacts.MapGet("/{id:guid}", GetContact);
        contacts.MapGet("/{id:guid}/edit", GetEditContact);
        contacts.MapPost("/{id:guid}/edit", UpdateContact);
        contacts.MapDelete("/{id:guid}", DeleteContact);
        contacts.MapGet("/{id:guid}/email", ValidateEmail);

        return endpoints;
    }

    private static Task GetContacts(
        HttpContext httpContext,
        IRazorViewRenderer renderer,
        string? q = null,
        int page = 1)
    {
        page = Math.Max(page, 1);

        var contacts = string.IsNullOrWhiteSpace(q)
            ? Context.Contacts
            : Context.SearchContacts(q);

        var pageStart = (page - 1) * ContactsPerPage;
        var model = new ContactListViewModel(
            Contacts: contacts.Skip(pageStart).Take(ContactsPerPage).ToList(),
            Query: q,
            Page: page,
            HasNextPage: pageStart + ContactsPerPage < contacts.Count);

        return renderer.RenderAsync(httpContext, IndexView, model);
    }

    private static Task GetCreateContact(HttpContext httpContext, IRazorViewRenderer renderer) =>
        renderer.RenderAsync(httpContext, CreateView, new Contact());

    private static async Task CreateContact(
        HttpContext httpContext,
        IRazorViewRenderer renderer,
        FlashMessageService flashMessages,
        CancellationToken cancellationToken)
    {
        var form = await httpContext.Request.ReadFormAsync(cancellationToken);
        var contact = CreateContactFrom(form);

        Validate(contact);
        if (contact.Errors.Count > 0)
        {
            await RenderAsync(httpContext, renderer, CreateView, contact, StatusCodes.Status400BadRequest);
            return;
        }

        Context.Contacts.Add(contact);
        flashMessages.Set(httpContext, "Contact created successfully.");
        httpContext.Response.Redirect("/contacts");
    }

    private static Task GetContact(HttpContext httpContext, IRazorViewRenderer renderer, Guid id)
    {
        var contact = FindContact(id);
        return RenderAsync(
            httpContext,
            renderer,
            DetailsView,
            contact,
            contact is null ? StatusCodes.Status404NotFound : StatusCodes.Status200OK);
    }

    private static Task GetEditContact(HttpContext httpContext, IRazorViewRenderer renderer, Guid id)
    {
        var contact = FindContact(id);
        return RenderAsync(
            httpContext,
            renderer,
            EditView,
            contact,
            contact is null ? StatusCodes.Status404NotFound : StatusCodes.Status200OK);
    }

    private static async Task UpdateContact(
        HttpContext httpContext,
        IRazorViewRenderer renderer,
        FlashMessageService flashMessages,
        Guid id,
        CancellationToken cancellationToken)
    {
        var existingContact = FindContact(id);
        var form = await httpContext.Request.ReadFormAsync(cancellationToken);
        var contact = CreateContactFrom(form, id);

        if (existingContact is null)
        {
            await RenderAsync(httpContext, renderer, EditView, contact, StatusCodes.Status404NotFound);
            return;
        }

        Validate(contact, id);
        if (contact.Errors.Count > 0)
        {
            await RenderAsync(httpContext, renderer, EditView, contact, StatusCodes.Status400BadRequest);
            return;
        }

        var index = Context.Contacts.IndexOf(existingContact);
        Context.Contacts[index] = contact;

        flashMessages.Set(httpContext, "Contact updated successfully.");
        httpContext.Response.Redirect($"/contacts/{contact.Id}");
    }

    private static async Task DeleteContact(
        HttpContext httpContext,
        IRazorViewRenderer renderer,
        FlashMessageService flashMessages,
        Guid id)
    {
        var contact = FindContact(id);
        if (contact is null)
        {
            await RenderAsync(httpContext, renderer, DetailsView, contact, StatusCodes.Status404NotFound);
            return;
        }

        Context.Contacts.Remove(contact);
        flashMessages.Set(httpContext, "Contact deleted successfully.");
        httpContext.Response.StatusCode = StatusCodes.Status303SeeOther;
        httpContext.Response.Headers.Location = "/contacts";
    }

    private static async Task<string> ValidateEmail(
        HttpContext httpContext,
        IRazorViewRenderer renderer,
        Guid id,
        string email)
    {
        var existingContact = FindContact(id);
        var contact = new Contact { Id = id.ToString(), Email = email };

        Validate(contact, existingContact is null ? null : Guid.Parse(existingContact.Id));

        return contact.Errors.ContainsKey("email") ? contact.Errors["email"] : string.Empty;
    }

    private static Contact CreateContactFrom(IFormCollection form, Guid? id = null) => new()
    {
        Id = id?.ToString() ?? Guid.NewGuid().ToString(),
        First = form["first"].ToString().Trim(),
        Last = form["last"].ToString().Trim(),
        Phone = form["phone"].ToString().Trim(),
        Email = form["email"].ToString().Trim()
    };

    private static Contact? FindContact(Guid id) =>
        Context.Contacts.FirstOrDefault(contact =>
            Guid.TryParse(contact.Id, out var contactId) && contactId == id);

    private static void Validate(Contact contact, Guid? existingContactId = null)
    {
        if (string.IsNullOrWhiteSpace(contact.First))
        {
            contact.Errors["first"] = "First name is required.";
        }

        if (string.IsNullOrWhiteSpace(contact.Last))
        {
            contact.Errors["last"] = "Last name is required.";
        }

        if (string.IsNullOrWhiteSpace(contact.Email))
        {
            contact.Errors["email"] = "Email is required.";
        }
        else if (Context.Contacts.Any(existing =>
                     existing.Email.Equals(contact.Email, StringComparison.OrdinalIgnoreCase) &&
                     (!Guid.TryParse(existing.Id, out var id) || id != existingContactId)))
        {
            contact.Errors["email"] = "A contact with this email already exists.";
        }
    }

    private static Task RenderAsync<TModel>(
        HttpContext httpContext,
        IRazorViewRenderer renderer,
        string viewPath,
        TModel model,
        int statusCode)
    {
        httpContext.Response.StatusCode = statusCode;
        return renderer.RenderAsync(httpContext, viewPath, model);
    }
}