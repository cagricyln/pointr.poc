using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using pointr.poc.Controllers;
using pointr.poc.Models.DTOs;
using pointr.poc.Services.Interfaces;
using Xunit;

namespace pointr.poc.Tests.Controllers;

public class PagesControllerValidationTests
{
    private readonly Mock<IPageService> _mockPageService;
    private readonly Mock<ILogger<PagesController>> _mockLogger;
    private readonly PagesController _controller;

    public PagesControllerValidationTests()
    {
        _mockPageService = new Mock<IPageService>();
        _mockLogger = new Mock<ILogger<PagesController>>();
        _controller = new PagesController(_mockPageService.Object, _mockLogger.Object);
    }

    #region GetPages Boundary Testing

    [Theory]
    [InlineData(1, 1)]
    [InlineData(1, 100)]
    [InlineData(int.MaxValue, 1)]
    [InlineData(int.MaxValue, 100)]
    public async Task GetPages_WithBoundaryValidValues_Success(int pageNumber, int pageSize)
    {
        var siteId = Guid.NewGuid();
        var expectedResponse = new PagedResponse<PageResponse> 
        { 
            Items = [], 
            PageNumber = pageNumber, 
            PageSize = pageSize 
        };
        _mockPageService.Setup(x => x.GetPagesBySiteAsync(siteId, false, pageNumber, pageSize, It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedResponse);

        var result = await _controller.GetPages(siteId, false, pageNumber, pageSize);

        result.Result.Should().BeOfType<OkObjectResult>();
    }

    [Theory]
    [InlineData(0, 20, "pageNumber")]
    [InlineData(-1, 20, "pageNumber")]
    [InlineData(-100, 20, "pageNumber")]
    [InlineData(int.MinValue, 20, "pageNumber")]
    public async Task GetPages_WithInvalidPageNumber_ThrowsArgumentException(int pageNumber, int pageSize, string expectedParamName)
    {
        var siteId = Guid.NewGuid();

        var exception = await Assert.ThrowsAsync<ArgumentException>(() =>
            _controller.GetPages(siteId, false, pageNumber, pageSize));
        
        exception.ParamName.Should().Be(expectedParamName);
    }

    [Theory]
    [InlineData(1, 0, "pageSize")]
    [InlineData(1, -1, "pageSize")]
    [InlineData(1, 101, "pageSize")]
    [InlineData(1, 1000, "pageSize")]
    [InlineData(1, int.MaxValue, "pageSize")]
    [InlineData(1, int.MinValue, "pageSize")]
    public async Task GetPages_WithInvalidPageSize_ThrowsArgumentException(int pageNumber, int pageSize, string expectedParamName)
    {
        var siteId = Guid.NewGuid();

        var exception = await Assert.ThrowsAsync<ArgumentException>(() =>
            _controller.GetPages(siteId, false, pageNumber, pageSize));
        
        exception.ParamName.Should().Be(expectedParamName);
    }

    #endregion

    #region GUID Validation Tests

    [Fact]
    public async Task AllMethods_WithEmptyGuid_PassToService()
    {
        var emptyGuid = Guid.Empty;
        var slug = "test-slug";
        _mockPageService.Setup(x => x.GetPageBySlugAsync(emptyGuid, slug, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PageResponse());
        _mockPageService.Setup(x => x.GetPublishedPageAsync(emptyGuid, slug, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PagePublishedResponse { DraftId = 1, Content = "test" });
        _mockPageService.Setup(x => x.ArchiveAndMaybePublishAsync(emptyGuid, slug, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var getResult = await _controller.GetPage(emptyGuid, slug);
        var getPublishedResult = await _controller.GetPublishedPage(emptyGuid, slug);
        var deleteResult = await _controller.DeleteAndMaybePublish(emptyGuid, slug);

        getResult.Result.Should().BeOfType<OkObjectResult>();
        getPublishedResult.Result.Should().BeOfType<OkObjectResult>();
        deleteResult.Should().BeOfType<NoContentResult>();
    }

    [Theory]
    [InlineData("00000000-0000-0000-0000-000000000000")]
    [InlineData("123e4567-e89b-12d3-a456-426614174000")]
    [InlineData("ffffffff-ffff-ffff-ffff-ffffffffffff")]
    public async Task AllMethods_WithVariousValidGuids_PassToService(string guidString)
    {
        var siteId = Guid.Parse(guidString);
        var slug = "test-slug";
        _mockPageService.Setup(x => x.GetPageBySlugAsync(siteId, slug, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PageResponse());

        var result = await _controller.GetPage(siteId, slug);

        result.Result.Should().BeOfType<OkObjectResult>();
        _mockPageService.Verify(x => x.GetPageBySlugAsync(siteId, slug, It.IsAny<CancellationToken>()), Times.Once);
    }

    #endregion

    #region String Parameter Tests

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("  ")]
    [InlineData("\t")]
    [InlineData("\n")]
    [InlineData("\r\n")]
    public async Task Methods_WithNullOrWhitespaceSlug_PassToService(string? slug)
    {
        var siteId = Guid.NewGuid();
        _mockPageService.Setup(x => x.GetPageBySlugAsync(siteId, slug!, It.IsAny<CancellationToken>()))
            .ReturnsAsync((PageResponse?)null);
        _mockPageService.Setup(x => x.ArchiveAndMaybePublishAsync(siteId, slug!, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var getResult = await _controller.GetPage(siteId, slug!);
        var deleteResult = await _controller.DeleteAndMaybePublish(siteId, slug!);

        getResult.Result.Should().BeOfType<NotFoundResult>();
        deleteResult.Should().BeOfType<NoContentResult>();
    }

    [Theory]
    [InlineData("a")]
    [InlineData("ab")]
    [InlineData("very-very-very-long-slug-name-that-exceeds-normal-expectations-but-should-still-be-handled-properly-by-the-controller-without-any-issues")]
    [InlineData("slug-with-unicode-????ä")]
    [InlineData("123456789")]
    [InlineData("MixedCaseSlug")]
    public async Task Methods_WithVariousSlugLengthsAndFormats_PassToService(string slug)
    {
        var siteId = Guid.NewGuid();
        _mockPageService.Setup(x => x.GetPageBySlugAsync(siteId, slug, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PageResponse { Slug = slug });

        var result = await _controller.GetPage(siteId, slug);

        result.Result.Should().BeOfType<OkObjectResult>();
        _mockPageService.Verify(x => x.GetPageBySlugAsync(siteId, slug, It.IsAny<CancellationToken>()), Times.Once);
    }

    #endregion

    #region Default Parameter Tests

    [Fact]
    public async Task GetPages_WithDefaultParameters_UsesCorrectDefaults()
    {
        var siteId = Guid.NewGuid();
        var expectedResponse = new PagedResponse<PageResponse>();
        _mockPageService.Setup(x => x.GetPagesBySiteAsync(siteId, false, 1, 20, It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedResponse);

        var result = await _controller.GetPages(siteId);

        _mockPageService.Verify(x => x.GetPagesBySiteAsync(siteId, false, 1, 20, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task DeleteAndMaybePublish_WithDefaultParameters_PassesNullPublishDraft()
    {
        var siteId = Guid.NewGuid();
        var slug = "test-slug";
        _mockPageService.Setup(x => x.ArchiveAndMaybePublishAsync(siteId, slug, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var result = await _controller.DeleteAndMaybePublish(siteId, slug);

        result.Should().BeOfType<NoContentResult>();
        _mockPageService.Verify(x => x.ArchiveAndMaybePublishAsync(siteId, slug, null, It.IsAny<CancellationToken>()), Times.Once);
    }

    #endregion

    #region Request Modification Tests

    [Fact]
    public async Task CreatePage_ModifiesSiteIdFromRoute()
    {
        var routeSiteId = Guid.NewGuid();
        var requestSiteId = Guid.NewGuid();
        var request = new CreatePageRequest 
        { 
            SiteId = requestSiteId, 
            Slug = "test-slug" 
        };
        var expectedResponse = new PageResponse();
        
        _mockPageService.Setup(x => x.CreatePageAsync(It.Is<CreatePageRequest>(r => r.SiteId == routeSiteId), It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedResponse);

        await _controller.CreatePage(routeSiteId, request);

        request.SiteId.Should().Be(routeSiteId);
        _mockPageService.Verify(x => x.CreatePageAsync(It.Is<CreatePageRequest>(r => r.SiteId == routeSiteId), It.IsAny<CancellationToken>()), Times.Once);
    }

    #endregion

    #region Concurrent Access Tests

    [Fact]
    public async Task Controller_WithConcurrentRequests_HandlesCorrectly()
    {
        var siteId = Guid.NewGuid();
        var tasks = new List<Task>();
        _mockPageService.Setup(x => x.GetPagesBySiteAsync(It.IsAny<Guid>(), It.IsAny<bool>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PagedResponse<PageResponse>());

        for (int i = 0; i < 10; i++)
        {
            tasks.Add(_controller.GetPages(siteId, false, 1, 20));
        }

        await Task.WhenAll(tasks);

        _mockPageService.Verify(x => x.GetPagesBySiteAsync(It.IsAny<Guid>(), It.IsAny<bool>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Exactly(10));
    }

    #endregion
}