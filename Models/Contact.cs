namespace AspNetHtmxDemo.Models;

public class Contact
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string First { get; set; } = string.Empty;
    public string Last { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public Dictionary<string, string> Errors { get; set; } = new Dictionary<string, string>();
}