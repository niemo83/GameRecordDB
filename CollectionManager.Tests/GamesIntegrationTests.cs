using System.Net;
using CollectionManager.Data;
using CollectionManager.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CollectionManager.Tests;

public sealed class GamesIntegrationTests
{
    [Fact]
    public async Task Game_can_be_created_edited_filtered_and_removed()
    {
        using var factory = new CollectionWebApplicationFactory();
        using var client = factory.CreateClient();
        await factory.InitializeDatabaseAsync();

        const string originalName = "Test collection game";
        const string editedName = "Edited collection game";
        var token = await FormPostHelper.GetAntiForgeryTokenAsync(client, "/Games/Create");

        using var createResponse = await FormPostHelper.PostAsync(
            client,
            "/Games/Create",
            token,
            ("Name", originalName),
            ("Year", "1991"),
            ("Genre", "Platform"),
            ("Publisher", "Test publisher"),
            ("ConsoleSystemId", "1"));

        Assert.Equal(HttpStatusCode.OK, createResponse.StatusCode);
        var gamesPage = await createResponse.Content.ReadAsStringAsync();
        Assert.Contains(originalName, gamesPage);
        Assert.Contains("NES", gamesPage);

        int gameId;
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CollectionDbContext>();
            var game = await db.Games.SingleAsync(item => item.Name == originalName);
            gameId = game.Id;
            Assert.Equal(1, game.ConsoleSystemId);
        }

        token = await FormPostHelper.GetAntiForgeryTokenAsync(client, $"/Games/Edit/{gameId}");
        using var editResponse = await FormPostHelper.PostAsync(
            client,
            $"/Games/Edit/{gameId}",
            token,
            ("Id", gameId.ToString()),
            ("Name", editedName),
            ("Year", "1992"),
            ("Genre", "Puzzle"),
            ("Publisher", "Updated publisher"),
            ("ConsoleSystemId", "2"));

        Assert.Equal(HttpStatusCode.OK, editResponse.StatusCode);
        var editedPage = await editResponse.Content.ReadAsStringAsync();
        Assert.Contains(editedName, editedPage);
        Assert.Contains("SNES", editedPage);

        var filteredPage = await client.GetStringAsync("/Games?consoleId=1");
        Assert.DoesNotContain(editedName, filteredPage);

        token = await FormPostHelper.GetAntiForgeryTokenAsync(client, "/Games");
        using var deleteResponse = await FormPostHelper.PostAsync(
            client,
            $"/Games/Delete/{gameId}",
            token,
            ("consoleId", "2"));

        Assert.Equal(HttpStatusCode.OK, deleteResponse.StatusCode);
        Assert.DoesNotContain(editedName, await deleteResponse.Content.ReadAsStringAsync());

        await using var verifyScope = factory.Services.CreateAsyncScope();
        var verifyDb = verifyScope.ServiceProvider.GetRequiredService<CollectionDbContext>();
        Assert.False(await verifyDb.Games.AnyAsync(item => item.Id == gameId));
    }

    [Fact]
    public async Task Invalid_console_is_rejected_without_persisting_game()
    {
        using var factory = new CollectionWebApplicationFactory();
        using var client = factory.CreateClient();
        await factory.InitializeDatabaseAsync();

        var token = await FormPostHelper.GetAntiForgeryTokenAsync(client, "/Games/Create");
        using var response = await FormPostHelper.PostAsync(
            client,
            "/Games/Create",
            token,
            ("Name", "Invalid console game"),
            ("ConsoleSystemId", "99999"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Choose a valid console", await response.Content.ReadAsStringAsync());

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CollectionDbContext>();
        Assert.False(await db.Games.AnyAsync(game => game.Name == "Invalid console game"));
    }

    [Fact]
    public async Task User_supplied_name_is_not_inserted_into_inline_script()
    {
        using var factory = new CollectionWebApplicationFactory();
        using var client = factory.CreateClient();
        await factory.InitializeDatabaseAsync();

        const string gameName = "Collector's game";
        var token = await FormPostHelper.GetAntiForgeryTokenAsync(client, "/Games/Create");
        using var createResponse = await FormPostHelper.PostAsync(
            client,
            "/Games/Create",
            token,
            ("Name", gameName),
            ("ConsoleSystemId", "1"));
        Assert.Equal(HttpStatusCode.OK, createResponse.StatusCode);

        var html = await createResponse.Content.ReadAsStringAsync();
        Assert.Contains("data-confirm-message", html);
        Assert.DoesNotContain("onsubmit=", html, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Delete_without_anti_forgery_token_is_rejected()
    {
        using var factory = new CollectionWebApplicationFactory();
        using var client = factory.CreateClient();
        await factory.InitializeDatabaseAsync();

        using var response = await client.PostAsync(
            "/Games/Delete/1",
            new FormUrlEncodedContent(new Dictionary<string, string>()));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
