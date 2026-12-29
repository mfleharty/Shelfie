using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Shelfie.Contracts.Models;
using Shelfie.Contracts.Requests;

namespace Shelfie.API.Tests;

public class PhotoApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string LoginHeader = "X-Shelfie-User";
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 0x0D, .. "IHDR"u8];

    private HttpClient Client(User? as_ = null)
    {
        var client = factory.CreateClient();
        if (as_ is not null) client.DefaultRequestHeaders.Add(LoginHeader, as_.Id.ToString());
        return client;
    }

    private async Task<User> RegisterAsync(string name)
        => (await (await Client().PostAsJsonAsync("/api/users", new RegisterUserRequest(name, $"{name}@example.com", "Lincoln NE 68502")))
            .Content.ReadFromJsonAsync<User>())!;

    private async Task<(User Owner, Tool Tool)> OwnerWithToolAsync(string name)
    {
        var owner = await RegisterAsync(name);
        var tool = await (await Client(owner).PostAsJsonAsync("/api/tools", new AddToolRequest("Drill", "18V", Category.PowerTools, null)))
            .Content.ReadFromJsonAsync<Tool>();
        return (owner, tool!);
    }

    private Task<HttpResponseMessage> UploadAsync(User? as_, Guid toolId, string fileName = "drill.png", byte[]? bytes = null)
    {
        var file = new ByteArrayContent(bytes ?? Png);
        file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        return Client(as_).PostAsync($"/api/tools/{toolId}/photos", new MultipartFormDataContent { { file, "file", fileName } });
    }

    [Fact]
    public async Task An_Owner_uploads_a_Photo_and_anyone_can_list_it_and_load_its_content()
    {
        var (owner, tool) = await OwnerWithToolAsync("Olive1");

        var response = await UploadAsync(owner, tool.Id);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var photo = (await response.Content.ReadFromJsonAsync<ToolPhoto>())!;
        Assert.True(photo.IsThumbnail);

        Assert.Equal([photo.Id], (await Client().GetFromJsonAsync<List<ToolPhoto>>($"/api/tools/{tool.Id}/photos"))!.Select(p => p.Id));
        var content = await Client().GetAsync($"/api/photos/{photo.Id}/content");
        Assert.Equal("image/png", content.Content.Headers.ContentType!.MediaType);
        Assert.Equal(Png, await content.Content.ReadAsByteArrayAsync());
    }

    [Fact]
    public async Task A_sixth_Photo_is_refused_as_a_rule_violation()
    {
        var (owner, tool) = await OwnerWithToolAsync("Olive2");
        for (var i = 0; i < 5; i++) Assert.Equal(HttpStatusCode.Created, (await UploadAsync(owner, tool.Id)).StatusCode);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await UploadAsync(owner, tool.Id)).StatusCode);
    }

    [Fact]
    public async Task Uploads_sent_at_once_still_stop_at_five_Photos_and_one_Thumbnail()
    {
        var (owner, tool) = await OwnerWithToolAsync("Olive7");

        var responses = await Task.WhenAll(Enumerable.Range(0, 10).Select(_ => UploadAsync(owner, tool.Id)));

        Assert.Equal(5, responses.Count(r => r.StatusCode == HttpStatusCode.Created));
        var photos = (await Client().GetFromJsonAsync<List<ToolPhoto>>($"/api/tools/{tool.Id}/photos"))!;
        Assert.Equal(5, photos.Count);
        Assert.Single(photos, p => p.IsThumbnail);
    }

    [Fact]
    public async Task An_unsupported_file_is_refused_as_a_rule_violation()
    {
        var (owner, tool) = await OwnerWithToolAsync("Olive3");
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await UploadAsync(owner, tool.Id, "drill.gif", "GIF89a"u8.ToArray())).StatusCode);
    }

    [Fact]
    public async Task Someone_else_cannot_upload_and_no_one_can_upload_without_signing_in()
    {
        var (_, tool) = await OwnerWithToolAsync("Olive4");
        var ben = await RegisterAsync("Ben4");

        Assert.Equal(HttpStatusCode.Forbidden, (await UploadAsync(ben, tool.Id)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await UploadAsync(null, tool.Id)).StatusCode);
    }

    [Fact]
    public async Task The_Owner_chooses_the_Thumbnail_and_deletes_a_Photo()
    {
        var (owner, tool) = await OwnerWithToolAsync("Olive5");
        var first = (await (await UploadAsync(owner, tool.Id)).Content.ReadFromJsonAsync<ToolPhoto>())!;
        var second = (await (await UploadAsync(owner, tool.Id)).Content.ReadFromJsonAsync<ToolPhoto>())!;

        var thumbnail = await Client(owner).PutAsync($"/api/photos/{second.Id}/thumbnail", null);
        Assert.Equal(HttpStatusCode.OK, thumbnail.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await Client(owner).DeleteAsync($"/api/photos/{first.Id}")).StatusCode);

        var remaining = Assert.Single((await Client().GetFromJsonAsync<List<ToolPhoto>>($"/api/tools/{tool.Id}/photos"))!);
        Assert.Equal(second.Id, remaining.Id);
        Assert.True(remaining.IsThumbnail);
        Assert.Equal(HttpStatusCode.NotFound, (await Client().GetAsync($"/api/photos/{first.Id}/content")).StatusCode);
    }

    [Fact]
    public async Task Browsing_Tools_carries_each_Tools_Thumbnail()
    {
        var (owner, tool) = await OwnerWithToolAsync("Olive6");
        var photo = (await (await UploadAsync(owner, tool.Id)).Content.ReadFromJsonAsync<ToolPhoto>())!;
        var ben = await RegisterAsync("Ben6");

        var listings = await Client(ben).GetFromJsonAsync<List<ToolListing>>("/api/tools");

        Assert.Equal(photo.Id, listings!.Single(l => l.Tool.Id == tool.Id).ThumbnailPhotoId);
    }
}
