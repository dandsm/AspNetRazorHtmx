namespace AspNetHtmxDemo.Models;

public sealed record ContactListViewModel(
    IReadOnlyList<Contact> Contacts,
    string? Query,
    int Page,
    bool HasNextPage);