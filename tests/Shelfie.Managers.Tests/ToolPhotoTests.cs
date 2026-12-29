using Shelfie.Contracts.Exceptions;
using Shelfie.Contracts.Models;
using Shelfie.Managers.Tests.Fakes;

namespace Shelfie.Managers.Tests;

public class ToolPhotoTests
{
    private static async Task<(World W, User Owner, Tool Tool)> OwnerWithToolAsync()
    {
        var w = new World();
        var owner = await w.AddUserAsync("Olive");
        return (w, owner, await w.AddToolAsync(owner));
    }

    private static Task<ToolPhoto> UploadAsync(World w, User owner, Tool tool, string fileName = "drill.png", byte[]? bytes = null)
        => w.Photos.UploadAsync(owner.Id, tool.Id, fileName, PhotoFiles.Open(bytes ?? PhotoFiles.Png));

    [Fact]
    public async Task An_Owner_can_add_a_Photo_to_their_Tool_and_its_content_is_kept()
    {
        var (w, owner, tool) = await OwnerWithToolAsync();

        var photo = await UploadAsync(w, owner, tool, "drill.jpeg", PhotoFiles.Jpeg);

        Assert.Equal([photo], await w.Photos.ListAsync(tool.Id));
        var content = await w.Photos.GetContentAsync(photo.Id);
        Assert.Equal("image/jpeg", content.ContentType);
        Assert.Equal(PhotoFiles.Jpeg, content.Bytes);
    }

    [Fact]
    public async Task A_Tools_only_Photo_is_its_Thumbnail()
    {
        var (w, owner, tool) = await OwnerWithToolAsync();
        Assert.True((await UploadAsync(w, owner, tool)).IsThumbnail);
    }

    [Fact]
    public async Task Adding_another_Photo_keeps_the_first_as_the_Thumbnail()
    {
        var (w, owner, tool) = await OwnerWithToolAsync();
        var first = await UploadAsync(w, owner, tool);
        var second = await UploadAsync(w, owner, tool);

        Assert.False(second.IsThumbnail);
        Assert.Equal(first.Id, Assert.Single(await w.Photos.ListAsync(tool.Id), p => p.IsThumbnail).Id);
    }

    [Fact]
    public async Task A_Tool_can_have_five_Photos_but_not_six()
    {
        var (w, owner, tool) = await OwnerWithToolAsync();
        for (var i = 0; i < 5; i++) await UploadAsync(w, owner, tool);

        var e = await Assert.ThrowsAsync<RuleViolationException>(() => UploadAsync(w, owner, tool));

        Assert.Contains("at most 5 Photos", e.Message);
        Assert.Equal(5, (await w.Photos.ListAsync(tool.Id)).Count);
    }

    public static TheoryData<string, byte[], string> SupportedFiles => new()
    {
        { "drill.jpeg", PhotoFiles.Jpeg, "image/jpeg" },
        { "drill.JPG", PhotoFiles.Jpeg, "image/jpeg" },
        { "drill.jfif", PhotoFiles.Jpeg, "image/jpeg" },
        { "drill.png", PhotoFiles.Png, "image/png" },
        { "drill.webp", PhotoFiles.WebP, "image/webp" },
        { "drill.avif", PhotoFiles.Avif, "image/avif" },
        { "drill.avif", PhotoFiles.AvifByCompatibleBrand, "image/avif" },
    };

    [Theory]
    [MemberData(nameof(SupportedFiles))]
    public async Task Each_supported_file_type_can_be_a_Photo(string fileName, byte[] bytes, string contentType)
    {
        var (w, owner, tool) = await OwnerWithToolAsync();
        Assert.Equal(contentType, (await UploadAsync(w, owner, tool, fileName, bytes)).ContentType);
    }

    [Theory]
    [InlineData("drill.gif")]
    [InlineData("drill.bmp")]
    [InlineData("drill")]
    public async Task A_file_of_another_type_cannot_be_a_Photo(string fileName)
    {
        var (w, owner, tool) = await OwnerWithToolAsync();
        await Assert.ThrowsAsync<RuleViolationException>(() => UploadAsync(w, owner, tool, fileName, PhotoFiles.Gif));
        Assert.Empty(await w.Photos.ListAsync(tool.Id));
    }

    [Theory]
    [InlineData("drill.jpeg", "png")]
    [InlineData("drill.png", "text")]
    [InlineData("drill.avif", "webp")]
    public async Task A_file_that_is_not_the_type_its_name_says_cannot_be_a_Photo(string fileName, string actual)
    {
        var bytes = actual switch { "png" => PhotoFiles.Png, "webp" => PhotoFiles.WebP, _ => PhotoFiles.Text };
        var (w, owner, tool) = await OwnerWithToolAsync();
        await Assert.ThrowsAsync<RuleViolationException>(() => UploadAsync(w, owner, tool, fileName, bytes));
    }

    [Fact]
    public async Task An_empty_file_cannot_be_a_Photo()
    {
        var (w, owner, tool) = await OwnerWithToolAsync();
        await Assert.ThrowsAsync<RuleViolationException>(() => UploadAsync(w, owner, tool, bytes: []));
    }

    [Fact]
    public async Task A_Photo_can_be_5_MB_but_no_larger()
    {
        var (w, owner, tool) = await OwnerWithToolAsync();
        var fiveMb = new byte[ToolPhotoManager.MaxBytes];
        PhotoFiles.Png.CopyTo(fiveMb, 0);

        await UploadAsync(w, owner, tool, bytes: fiveMb);
        var e = await Assert.ThrowsAsync<RuleViolationException>(() => UploadAsync(w, owner, tool, bytes: [.. fiveMb, 0]));

        Assert.Contains("5 MB", e.Message);
        Assert.Single(await w.Photos.ListAsync(tool.Id));
    }

    [Fact]
    public async Task Only_the_Owner_can_add_a_Photo()
    {
        var (w, _, tool) = await OwnerWithToolAsync();
        var ben = await w.AddUserAsync("Ben");
        await Assert.ThrowsAsync<ForbiddenException>(() => UploadAsync(w, ben, tool));
    }

    [Fact]
    public async Task A_Photo_cannot_be_added_to_a_Tool_that_does_not_exist()
    {
        var (w, owner, tool) = await OwnerWithToolAsync();
        await Assert.ThrowsAsync<NotFoundException>(() => UploadAsync(w, owner, tool with { Id = Guid.NewGuid() }));
    }

    [Fact]
    public async Task The_Owner_can_make_another_Photo_the_Thumbnail()
    {
        var (w, owner, tool) = await OwnerWithToolAsync();
        await UploadAsync(w, owner, tool);
        var second = await UploadAsync(w, owner, tool);

        var chosen = await w.Photos.MakeThumbnailAsync(owner.Id, second.Id);

        Assert.True(chosen.IsThumbnail);
        Assert.Equal(second.Id, Assert.Single(await w.Photos.ListAsync(tool.Id), p => p.IsThumbnail).Id);
    }

    [Fact]
    public async Task Only_the_Owner_can_choose_the_Thumbnail()
    {
        var (w, owner, tool) = await OwnerWithToolAsync();
        await UploadAsync(w, owner, tool);
        var second = await UploadAsync(w, owner, tool);
        var ben = await w.AddUserAsync("Ben");

        await Assert.ThrowsAsync<ForbiddenException>(() => w.Photos.MakeThumbnailAsync(ben.Id, second.Id));
        Assert.False((await w.Photos.ListAsync(tool.Id)).Single(p => p.Id == second.Id).IsThumbnail);
    }

    [Fact]
    public async Task The_Owner_can_delete_a_Photo()
    {
        var (w, owner, tool) = await OwnerWithToolAsync();
        var keep = await UploadAsync(w, owner, tool);
        var wrong = await UploadAsync(w, owner, tool);

        await w.Photos.DeleteAsync(owner.Id, wrong.Id);

        Assert.Equal([keep], await w.Photos.ListAsync(tool.Id));
        await Assert.ThrowsAsync<NotFoundException>(() => w.Photos.GetContentAsync(wrong.Id));
    }

    [Fact]
    public async Task Deleting_a_Photo_makes_room_for_another_when_the_Tool_has_five()
    {
        var (w, owner, tool) = await OwnerWithToolAsync();
        for (var i = 0; i < 4; i++) await UploadAsync(w, owner, tool);
        var wrong = await UploadAsync(w, owner, tool);

        await w.Photos.DeleteAsync(owner.Id, wrong.Id);
        await UploadAsync(w, owner, tool);

        Assert.Equal(5, (await w.Photos.ListAsync(tool.Id)).Count);
    }

    [Fact]
    public async Task Deleting_the_Thumbnail_makes_the_oldest_remaining_Photo_the_Thumbnail()
    {
        var (w, owner, tool) = await OwnerWithToolAsync();
        var oldest = await UploadAsync(w, owner, tool);
        w.Clock.AdvanceDays(1);
        await UploadAsync(w, owner, tool);
        w.Clock.AdvanceDays(1);
        var newest = await UploadAsync(w, owner, tool);
        await w.Photos.MakeThumbnailAsync(owner.Id, newest.Id);

        await w.Photos.DeleteAsync(owner.Id, newest.Id);

        Assert.Equal(oldest.Id, Assert.Single(await w.Photos.ListAsync(tool.Id), p => p.IsThumbnail).Id);
    }

    [Fact]
    public async Task Only_the_Owner_can_delete_a_Photo()
    {
        var (w, owner, tool) = await OwnerWithToolAsync();
        var photo = await UploadAsync(w, owner, tool);
        var ben = await w.AddUserAsync("Ben");

        await Assert.ThrowsAsync<ForbiddenException>(() => w.Photos.DeleteAsync(ben.Id, photo.Id));
        Assert.Single(await w.Photos.ListAsync(tool.Id));
    }

    [Fact]
    public async Task Browsing_Tools_shows_each_Tools_Thumbnail()
    {
        var (w, owner, drill) = await OwnerWithToolAsync();
        var saw = await w.AddToolAsync(owner, "Saw");
        await UploadAsync(w, owner, drill);
        var chosen = await UploadAsync(w, owner, drill);
        await w.Photos.MakeThumbnailAsync(owner.Id, chosen.Id);
        var ben = await w.AddUserAsync("Ben", "Waverly");

        var listings = await w.Tools.ListVisibleAsync(ben.Id);

        Assert.Equal(chosen.Id, listings.Single(l => l.Tool.Id == drill.Id).ThumbnailPhotoId);
        Assert.Null(listings.Single(l => l.Tool.Id == saw.Id).ThumbnailPhotoId);
    }

    [Fact]
    public async Task The_Photos_of_a_deleted_Tool_are_not_found()
    {
        var (w, owner, tool) = await OwnerWithToolAsync();
        var photo = await UploadAsync(w, owner, tool);

        await w.Tools.DeleteAsync(owner.Id, tool.Id);

        await Assert.ThrowsAsync<NotFoundException>(() => w.Photos.ListAsync(tool.Id));
        await Assert.ThrowsAsync<NotFoundException>(() => w.Photos.GetContentAsync(photo.Id));
    }

    [Fact]
    public async Task Deleting_a_Tool_deletes_its_Photos()
    {
        var (w, owner, tool) = await OwnerWithToolAsync();
        var photo = await UploadAsync(w, owner, tool);

        await w.Tools.DeleteAsync(owner.Id, tool.Id);

        Assert.Null(await w.StoredPhotos.GetAsync(photo.Id));
    }
}
