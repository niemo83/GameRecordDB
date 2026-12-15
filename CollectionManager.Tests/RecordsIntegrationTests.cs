using System.Net;
using CollectionManager.Data;
using CollectionManager.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CollectionManager.Tests;

public sealed class RecordsIntegrationTests
{
    [Fact]
    public async Task Record_can_be_created_edited_viewed_and_removed()
    {
        using var factory = new CollectionWebApplicationFactory();
        using var client = factory.CreateClient();
        await factory.InitializeDatabaseAsync();

        const string originalAlbum = "Test collection album";
        const string editedAlbum = "Edited collection album";
        var token = await FormPostHelper.GetAntiForgeryTokenAsync(client, "/Records/Create");

        using var createResponse = await FormPostHelper.PostAsync(
            client,
            "/Records/Create",
            token,
            ("Artist", "Test collection artist"),
            ("Album", originalAlbum),
            ("Genre", "Rock"),
            ("Year", "1990"),
            ("ArtistNotes", "Original band story"),
            ("ImageUrl", ""));

        Assert.Equal(HttpStatusCode.OK, createResponse.StatusCode);
        Assert.Contains(originalAlbum, await createResponse.Content.ReadAsStringAsync());

        int recordId;
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CollectionDbContext>();
            var record = await db.Records.SingleAsync(item => item.Album == originalAlbum);
            recordId = record.Id;
            Assert.Equal("Original band story", record.ArtistNotes);
        }

        token = await FormPostHelper.GetAntiForgeryTokenAsync(client, $"/Records/Edit/{recordId}");
        using var editResponse = await FormPostHelper.PostAsync(
            client,
            $"/Records/Edit/{recordId}",
            token,
            ("Id", recordId.ToString()),
            ("Artist", "Test collection artist"),
            ("Album", editedAlbum),
            ("Genre", "Jazz"),
            ("Year", "1991"),
            ("ArtistNotes", "Updated band story"),
            ("ImageUrl", ""));

        Assert.Equal(HttpStatusCode.OK, editResponse.StatusCode);
        Assert.Contains(editedAlbum, await editResponse.Content.ReadAsStringAsync());

        var detailsPage = await client.GetStringAsync($"/Records/Details/{recordId}");
        Assert.Contains("Updated band story", detailsPage);
        Assert.Contains(editedAlbum, detailsPage);

        token = await FormPostHelper.GetAntiForgeryTokenAsync(client, "/Records");
        using var deleteResponse = await FormPostHelper.PostAsync(
            client,
            $"/Records/Delete/{recordId}",
            token);

        Assert.Equal(HttpStatusCode.OK, deleteResponse.StatusCode);
        Assert.DoesNotContain(editedAlbum, await deleteResponse.Content.ReadAsStringAsync());

        await using var verifyScope = factory.Services.CreateAsyncScope();
        var verifyDb = verifyScope.ServiceProvider.GetRequiredService<CollectionDbContext>();
        Assert.False(await verifyDb.Records.AnyAsync(item => item.Id == recordId));
    }

    [Fact]
    public async Task Record_with_missing_required_fields_is_not_persisted()
    {
        using var factory = new CollectionWebApplicationFactory();
        using var client = factory.CreateClient();
        await factory.InitializeDatabaseAsync();

        var token = await FormPostHelper.GetAntiForgeryTokenAsync(client, "/Records/Create");
        using var response = await FormPostHelper.PostAsync(
            client,
            "/Records/Create",
            token,
            ("Artist", ""),
            ("Album", ""));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("The Artist field is required", await response.Content.ReadAsStringAsync());

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CollectionDbContext>();
        Assert.Empty(await db.Records.ToListAsync());
    }

    [Fact]
    public async Task Missing_record_returns_not_found()
    {
        using var factory = new CollectionWebApplicationFactory();
        using var client = factory.CreateClient();
        await factory.InitializeDatabaseAsync();

        using var response = await client.GetAsync("/Records/Details/99999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
