using System.Text.Json;
using AspNetHtmxDemo.Models;

namespace AspNetHtmxDemo.Data;

public static class Context
{
    public static List<Contact> Contacts { get; set; }

    static Context()
    {
        var options = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        };

        var possiblePaths = new[]
        {
            Path.Combine(AppContext.BaseDirectory, "Data", "Contacts.json"),
            Path.Combine(Directory.GetCurrentDirectory(), "Data", "Contacts.json"),
            Path.Combine("Data", "Contacts.json")
        };

        var filePath = possiblePaths.FirstOrDefault(File.Exists);

        if (filePath is null)
        {
            throw new FileNotFoundException("Contacts.json file not found in any of the expected locations.");
        }

        var json = File.ReadAllText(filePath);

        Contacts = JsonSerializer.Deserialize<List<Models.Contact>>(json, options) ?? [];
    }

    public static List<Contact> SearchContacts(string searchText)
    {
        return Contacts.Where(c =>
            (!string.IsNullOrEmpty(c.First) && c.First.Contains(searchText)) ||
            (!string.IsNullOrEmpty(c.Last) && c.Last.Contains(searchText)) ||
            (!string.IsNullOrEmpty(c.Email) && c.Email.Contains(searchText)) ||
            (!string.IsNullOrEmpty(c.Phone) && c.Phone.Contains(searchText))
        ).ToList();
    }
}