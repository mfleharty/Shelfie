using Microsoft.Extensions.DependencyInjection;
using Shelfie.Contracts.Accessors;
using Shelfie.Contracts.Models;

namespace Shelfie.Accessors.Tests;

public class ToolPhotoAccessorTests : AccessorTestBase
{
    private static readonly DateTimeOffset Noon = new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);

    private IToolPhotoAccessor Photos => Services.GetRequiredService<IToolPhotoAccessor>();

    private static ToolPhoto NewPhoto(Guid toolId, DateTimeOffset uploadedAt, bool isThumbnail = false)
        => new(Guid.NewGuid(), toolId, "image/png", isThumbnail, uploadedAt);

    [Fact]
    public async Task A_Photo_round_trips_with_its_content()
    {
        var photo = NewPhoto(Guid.NewGuid(), Noon, isThumbnail: true);
        byte[] content = [0x89, 0x50, 0x4E, 0x47, 1, 2, 3];

        await Photos.AddAsync(photo, content);

        Assert.Equal(photo, await Photos.GetAsync(photo.Id));
        var stored = await Photos.GetContentAsync(photo.Id);
        Assert.Equal("image/png", stored!.ContentType);
        Assert.Equal(content, stored.Bytes);
    }

    [Fact]
    public async Task An_unknown_Photo_and_its_content_are_null()
    {
        Assert.Null(await Photos.GetAsync(Guid.NewGuid()));
        Assert.Null(await Photos.GetContentAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task A_Tools_Photos_are_listed_oldest_first()
    {
        var tool = Guid.NewGuid();
        var later = NewPhoto(tool, Noon.AddHours(2));
        var earlier = NewPhoto(tool, Noon);
        await Photos.AddAsync(later, [1]);
        await Photos.AddAsync(earlier, [2]);
        await Photos.AddAsync(NewPhoto(Guid.NewGuid(), Noon), [3]);

        Assert.Equal([earlier, later], await Photos.ListByToolAsync(tool));
    }

    [Fact]
    public async Task Saving_Photos_changes_their_Thumbnail_flag_and_keeps_their_content()
    {
        var tool = Guid.NewGuid();
        var first = NewPhoto(tool, Noon, isThumbnail: true);
        var second = NewPhoto(tool, Noon.AddHours(1));
        await Photos.AddAsync(first, [1, 1]);
        await Photos.AddAsync(second, [2, 2]);

        await Photos.SaveManyAsync([first with { IsThumbnail = false }, second with { IsThumbnail = true }]);

        Assert.Equal([second with { IsThumbnail = true }], await Photos.ListThumbnailsAsync());
        Assert.Equal([1, 1], (await Photos.GetContentAsync(first.Id))!.Bytes);
        Assert.Equal([2, 2], (await Photos.GetContentAsync(second.Id))!.Bytes);
    }

    [Fact]
    public async Task Thumbnails_are_listed_across_Tools()
    {
        var drill = NewPhoto(Guid.NewGuid(), Noon, isThumbnail: true);
        var saw = NewPhoto(Guid.NewGuid(), Noon, isThumbnail: true);
        await Photos.AddAsync(drill, [1]);
        await Photos.AddAsync(saw, [2]);
        await Photos.AddAsync(NewPhoto(drill.ToolId, Noon.AddHours(1)), [3]);

        Assert.Equal(new[] { drill.Id, saw.Id }.Order(), (await Photos.ListThumbnailsAsync()).Select(p => p.Id).Order());
    }

    [Fact]
    public async Task Deleting_a_Photo_can_make_another_the_Thumbnail_in_the_same_save()
    {
        var tool = Guid.NewGuid();
        var first = NewPhoto(tool, Noon, isThumbnail: true);
        var second = NewPhoto(tool, Noon.AddHours(1));
        await Photos.AddAsync(first, [1]);
        await Photos.AddAsync(second, [2]);

        await Photos.DeleteAsync(first.Id, second with { IsThumbnail = true });

        Assert.Equal([second with { IsThumbnail = true }], await Photos.ListByToolAsync(tool));
        Assert.Equal([2], (await Photos.GetContentAsync(second.Id))!.Bytes);
    }

    [Fact]
    public async Task A_deleted_Photo_is_gone_and_deleting_twice_is_harmless()
    {
        var photo = NewPhoto(Guid.NewGuid(), Noon);
        await Photos.AddAsync(photo, [1]);

        await Photos.DeleteAsync(photo.Id);
        await Photos.DeleteAsync(photo.Id);

        Assert.Null(await Photos.GetAsync(photo.Id));
        Assert.Null(await Photos.GetContentAsync(photo.Id));
        Assert.Empty(await Photos.ListByToolAsync(photo.ToolId));
    }
}
