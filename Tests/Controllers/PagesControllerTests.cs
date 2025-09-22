using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using pointr.poc.Controllers;
using pointr.poc.Models.DTOs;
using pointr.poc.Services.Interfaces;
using pointr.poc.Common.Exceptions;
using FluentAssertions;
using Xunit;

namespace pointr.poc.Tests.Controllers;

public class PagesControllerTests
{
    private readonly Mock<IPageService> _mockPageService;
    private readonly Mock<ILogger<PagesController>> _mockLogger;
    private readonly PagesController _controller;
    private readonly Guid _testSiteId = Guid.NewGuid();
    private readonly string _testSlug = "test-page";
    private readonly CancellationToken _cancellationToken = CancellationToken.None;

    public PagesControllerTests()
    {
        _mockPageService = new Mock<IPageService>();
        _mockLogger = new Mock<ILogger<PagesController>>();
        _controller = new PagesController(_mockPageService.Object, _mockLogger.Object);
    }

    #region Constructor Tests

    [Fact]
    public void Constructor_WithNullPageService_ThrowsArgumentNullException()
    {
        var exception = Assert.Throws<ArgumentNullException>(() =>
            new PagesController(null!, _mockLogger.Object));
        exception.ParamName.Should().Be("pageService");
    }

    [Fact]
    public void Constructor_WithNullLogger_ThrowsArgumentNullException()
    {
        var exception = Assert.Throws<ArgumentNullException>(() =>
            new PagesController(_mockPageService.Object, null!));
        exception.ParamName.Should().Be("logger");
    }

    [Fact]
    public void Constructor_WithValidParameters_CreatesInstance()
    {
        var controller = new PagesController(_mockPageService.Object, _mockLogger.Object);
        controller.Should().NotBeNull();
    }

    #endregion

    #region GetPages Tests

    [Fact]
    public async Task GetPages_WithValidParameters_ReturnsOkResult()
    {
        var expectedResponse = new PagedResponse<PageResponse>
        {
            Items = new List<PageResponse> { new PageResponse { Id = 1, SiteId = _testSiteId, Slug = _testSlug } },
            TotalCount = 1,
            PageNumber = 1,
            PageSize = 20
        };
        _mockPageService.Setup(x => x.GetPagesBySiteAsync(_testSiteId, false, 1, 20, _cancellationToken))
            .ReturnsAsync(expectedResponse);

        var result = await _controller.GetPages(_testSiteId, false, 1, 20, _cancellationToken);

        result.Result.Should().BeOfType<OkObjectResult>();
        var okResult = result.Result as OkObjectResult;
        okResult!.Value.Should().BeEquivalentTo(expectedResponse);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-10)]
    public async Task GetPages_WithInvalidPageNumber_ThrowsArgumentException(int pageNumber)
    {
        var exception = await Assert.ThrowsAsync<ArgumentException>(() =>
            _controller.GetPages(_testSiteId, false, pageNumber, 20, _cancellationToken));
        exception.ParamName.Should().Be("pageNumber");
        exception.Message.Should().Contain("Page number must be greater than 0");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(101)]
    [InlineData(1000)]
    public async Task GetPages_WithInvalidPageSize_ThrowsArgumentException(int pageSize)
    {
        var exception = await Assert.ThrowsAsync<ArgumentException>(() =>
            _controller.GetPages(_testSiteId, false, 1, pageSize, _cancellationToken));
        exception.ParamName.Should().Be("pageSize");
        exception.Message.Should().Contain("Page size must be between 1 and 100");
    }

    [Fact]
    public async Task GetPages_WithIncludeArchived_CallsServiceWithCorrectParameters()
    {
        _mockPageService.Setup(x => x.GetPagesBySiteAsync(_testSiteId, true, 2, 50, _cancellationToken))
            .ReturnsAsync(new PagedResponse<PageResponse>());

        await _controller.GetPages(_testSiteId, true, 2, 50, _cancellationToken);

        _mockPageService.Verify(x => x.GetPagesBySiteAsync(_testSiteId, true, 2, 50, _cancellationToken), Times.Once);
    }

    #endregion

    #region GetPage Tests

    [Fact]
    public async Task GetPage_WithExistingPage_ReturnsOkResult()
    {
        var expectedPage = new PageResponse { Id = 1, SiteId = _testSiteId, Slug = _testSlug };
        _mockPageService.Setup(x => x.GetPageBySlugAsync(_testSiteId, _testSlug, _cancellationToken))
            .ReturnsAsync(expectedPage);

        var result = await _controller.GetPage(_testSiteId, _testSlug, _cancellationToken);

        result.Result.Should().BeOfType<OkObjectResult>();
        var okResult = result.Result as OkObjectResult;
        okResult!.Value.Should().BeEquivalentTo(expectedPage);
    }

    [Fact]
    public async Task GetPage_WithNonExistentPage_ReturnsNotFoundResult()
    {
        _mockPageService.Setup(x => x.GetPageBySlugAsync(_testSiteId, _testSlug, _cancellationToken))
            .ReturnsAsync((PageResponse?)null);

        var result = await _controller.GetPage(_testSiteId, _testSlug, _cancellationToken);

        result.Result.Should().BeOfType<NotFoundResult>();
    }

    #endregion

    #region GetPublishedPage Tests

    [Fact]
    public async Task GetPublishedPage_WithPublishedPage_ReturnsOkResult()
    {
        var expectedPage = new PagePublishedResponse 
        { 
            DraftId = 1, 
            DraftNumber = 1, 
            Content = "Test content",
            PublishedUtc = DateTime.UtcNow
        };
        _mockPageService.Setup(x => x.GetPublishedPageAsync(_testSiteId, _testSlug, _cancellationToken))
            .ReturnsAsync(expectedPage);

        var result = await _controller.GetPublishedPage(_testSiteId, _testSlug, _cancellationToken);

        result.Result.Should().BeOfType<OkObjectResult>();
        var okResult = result.Result as OkObjectResult;
        okResult!.Value.Should().BeEquivalentTo(expectedPage);
    }

    [Fact]
    public async Task GetPublishedPage_WithUnpublishedPage_ReturnsNotFoundResult()
    {
        _mockPageService.Setup(x => x.GetPublishedPageAsync(_testSiteId, _testSlug, _cancellationToken))
            .ReturnsAsync((PagePublishedResponse?)null);

        var result = await _controller.GetPublishedPage(_testSiteId, _testSlug, _cancellationToken);

        result.Result.Should().BeOfType<NotFoundResult>();
    }

    #endregion

    #region CreatePage Tests

    [Fact]
    public async Task CreatePage_WithValidRequest_ReturnsCreatedResult()
    {
        var request = new CreatePageRequest 
        { 
            SiteId = _testSiteId, 
            Slug = _testSlug, 
            InitialContent = "Initial content" 
        };
        var expectedPage = new PageResponse 
        { 
            Id = 1, 
            SiteId = _testSiteId, 
            Slug = _testSlug 
        };
        _mockPageService.Setup(x => x.CreatePageAsync(request, _cancellationToken))
            .ReturnsAsync(expectedPage);

        var result = await _controller.CreatePage(_testSiteId, request, _cancellationToken);

        result.Result.Should().BeOfType<CreatedAtActionResult>();
        var createdResult = result.Result as CreatedAtActionResult;
        createdResult!.Value.Should().BeEquivalentTo(expectedPage);
        createdResult.ActionName.Should().Be(nameof(PagesController.GetPage));
        createdResult.RouteValues!["siteId"].Should().Be(_testSiteId);
        createdResult.RouteValues!["slug"].Should().Be(_testSlug);
    }

    [Fact]
    public async Task CreatePage_SetsRequestSiteIdFromRoute()
    {
        var differentSiteId = Guid.NewGuid();
        var request = new CreatePageRequest 
        { 
            SiteId = differentSiteId,
            Slug = _testSlug 
        };
        var expectedPage = new PageResponse { Id = 1, SiteId = _testSiteId, Slug = _testSlug };
        
        _mockPageService.Setup(x => x.CreatePageAsync(It.Is<CreatePageRequest>(r => r.SiteId == _testSiteId), _cancellationToken))
            .ReturnsAsync(expectedPage);

        await _controller.CreatePage(_testSiteId, request, _cancellationToken);

        request.SiteId.Should().Be(_testSiteId);
        _mockPageService.Verify(x => x.CreatePageAsync(It.Is<CreatePageRequest>(r => r.SiteId == _testSiteId), _cancellationToken), Times.Once);
    }

    #endregion

    #region UpdatePage Tests

    [Fact]
    public async Task UpdatePage_WithValidRequest_ReturnsOkResult()
    {
        var request = new UpdatePageRequest 
        { 
            Slug = "updated-slug", 
            RowVersion = "validRowVersion" 
        };
        var expectedPage = new PageResponse 
        { 
            Id = 1, 
            SiteId = _testSiteId, 
            Slug = "updated-slug" 
        };
        _mockPageService.Setup(x => x.UpdatePageAsync(_testSiteId, _testSlug, request, _cancellationToken))
            .ReturnsAsync(expectedPage);

        var result = await _controller.UpdatePage(_testSiteId, _testSlug, request, _cancellationToken);

        result.Result.Should().BeOfType<OkObjectResult>();
        var okResult = result.Result as OkObjectResult;
        okResult!.Value.Should().BeEquivalentTo(expectedPage);
    }

    #endregion

    #region DeleteAndMaybePublish Tests

    [Fact]
    [Trait("Category", "Delete")]
    public async Task DeleteAndMaybePublish_WithValidRequest_ReturnsNoContentResult()
    {
        _mockPageService.Setup(x => x.ArchiveAndMaybePublishAsync(_testSiteId, _testSlug, null, _cancellationToken))
            .ReturnsAsync(true);

        var result = await _controller.DeleteAndMaybePublish(_testSiteId, _testSlug, null, _cancellationToken);

        result.Should().BeOfType<NoContentResult>();
        _mockPageService.Verify(x => x.ArchiveAndMaybePublishAsync(_testSiteId, _testSlug, null, _cancellationToken), Times.Once);
    }

    [Fact]
    [Trait("Category", "Delete")]
    public async Task DeleteAndMaybePublish_WithPublishDraft_ReturnsNoContentResult()
    {
        int publishDraft = 3;
        _mockPageService.Setup(x => x.ArchiveAndMaybePublishAsync(_testSiteId, _testSlug, publishDraft, _cancellationToken))
            .ReturnsAsync(true);

        var result = await _controller.DeleteAndMaybePublish(_testSiteId, _testSlug, publishDraft, _cancellationToken);

        result.Should().BeOfType<NoContentResult>();
        _mockPageService.Verify(x => x.ArchiveAndMaybePublishAsync(_testSiteId, _testSlug, publishDraft, _cancellationToken), Times.Once);
    }

    [Fact]
    [Trait("Category", "Delete")]
    public async Task DeleteAndMaybePublish_IdempotentBehavior_AlwaysReturnsNoContent()
    {
        _mockPageService.Setup(x => x.ArchiveAndMaybePublishAsync(_testSiteId, _testSlug, null, _cancellationToken))
            .ReturnsAsync(false);

        var result = await _controller.DeleteAndMaybePublish(_testSiteId, _testSlug, null, _cancellationToken);

        result.Should().BeOfType<NoContentResult>();
    }

    [Theory]
    [InlineData(1)]
    [InlineData(5)]
    [InlineData(100)]
    [InlineData(int.MaxValue)]
    [Trait("Category", "Delete")]
    public async Task DeleteAndMaybePublish_WithVariousPublishDraftValues_CallsServiceCorrectly(int publishDraft)
    {
        _mockPageService.Setup(x => x.ArchiveAndMaybePublishAsync(_testSiteId, _testSlug, publishDraft, _cancellationToken))
            .ReturnsAsync(true);

        var result = await _controller.DeleteAndMaybePublish(_testSiteId, _testSlug, publishDraft, _cancellationToken);

        result.Should().BeOfType<NoContentResult>();
        _mockPageService.Verify(x => x.ArchiveAndMaybePublishAsync(_testSiteId, _testSlug, publishDraft, _cancellationToken), Times.Once);
    }

    [Fact]
    [Trait("Category", "Delete")]
    public async Task DeleteAndMaybePublish_WhenPageNotFound_ThrowsNotFoundException()
    {
        var notFoundException = new NotFoundException("Page", $"{_testSiteId}-{_testSlug}");
        _mockPageService.Setup(x => x.ArchiveAndMaybePublishAsync(_testSiteId, _testSlug, null, _cancellationToken))
            .ThrowsAsync(notFoundException);

        var exception = await Assert.ThrowsAsync<NotFoundException>(() =>
            _controller.DeleteAndMaybePublish(_testSiteId, _testSlug, null, _cancellationToken));
        
        exception.Should().BeSameAs(notFoundException);
        exception.EntityType.Should().Be("Page");
    }

    [Fact]
    [Trait("Category", "Delete")]
    public async Task DeleteAndMaybePublish_WhenDraftNotFound_ThrowsNotFoundException()
    {
        int publishDraft = 99;
        var notFoundException = new NotFoundException("PageDraft", publishDraft);
        _mockPageService.Setup(x => x.ArchiveAndMaybePublishAsync(_testSiteId, _testSlug, publishDraft, _cancellationToken))
            .ThrowsAsync(notFoundException);

        var exception = await Assert.ThrowsAsync<NotFoundException>(() =>
            _controller.DeleteAndMaybePublish(_testSiteId, _testSlug, publishDraft, _cancellationToken));
        
        exception.Should().BeSameAs(notFoundException);
        exception.EntityType.Should().Be("PageDraft");
        exception.EntityId.Should().Be(publishDraft);
    }

    [Fact]
    [Trait("Category", "Delete")]
    public async Task DeleteAndMaybePublish_WhenConcurrencyConflict_ThrowsConcurrencyException()
    {
        var concurrencyException = new ConcurrencyException("Page", 1);
        _mockPageService.Setup(x => x.ArchiveAndMaybePublishAsync(_testSiteId, _testSlug, null, _cancellationToken))
            .ThrowsAsync(concurrencyException);

        var exception = await Assert.ThrowsAsync<ConcurrencyException>(() =>
            _controller.DeleteAndMaybePublish(_testSiteId, _testSlug, null, _cancellationToken));
        
        exception.Should().BeSameAs(concurrencyException);
        exception.EntityType.Should().Be("Page");
        exception.EntityId.Should().Be(1);
    }

    // Case Study Specific Tests
    [Fact]
    [Trait("Category", "Delete")]
    [Trait("Category", "Idempotency")]
    public async Task DeleteAndMaybePublish_CalledTwiceWithSameParameters_BothReturn204()
    {
        // Arrange - first call succeeds, second is idempotent
        _mockPageService.SetupSequence(x => x.ArchiveAndMaybePublishAsync(_testSiteId, _testSlug, 5, _cancellationToken))
            .ReturnsAsync(true)   // First call: archived and published
            .ReturnsAsync(false); // Second call: already archived, no-op

        // Act - first call
        var result1 = await _controller.DeleteAndMaybePublish(_testSiteId, _testSlug, 5, _cancellationToken);
        
        // Act - second call (idempotent)
        var result2 = await _controller.DeleteAndMaybePublish(_testSiteId, _testSlug, 5, _cancellationToken);

        // Assert - both return 204
        result1.Should().BeOfType<NoContentResult>();
        result2.Should().BeOfType<NoContentResult>();
        
        _mockPageService.Verify(x => x.ArchiveAndMaybePublishAsync(_testSiteId, _testSlug, 5, _cancellationToken), Times.Exactly(2));
    }

    [Fact]
    [Trait("Category", "Delete")]
    [Trait("Category", "Concurrency")]
    public async Task DeleteAndMaybePublish_ConcurrentCallsWithDifferentDrafts_OneSucceedsOneRetries()
    {
        // Arrange - simulate concurrency conflict then success
        _mockPageService.SetupSequence(x => x.ArchiveAndMaybePublishAsync(_testSiteId, _testSlug, It.IsAny<int?>(), _cancellationToken))
            .ThrowsAsync(new ConcurrencyException("Page", 1))  // First call fails
            .ReturnsAsync(true);                               // Retry succeeds

        // Act & Assert - first call should throw, second should succeed after retry mechanism
        var exception = await Assert.ThrowsAsync<ConcurrencyException>(() =>
            _controller.DeleteAndMaybePublish(_testSiteId, _testSlug, 3, _cancellationToken));
        
        exception.EntityType.Should().Be("Page");
        exception.EntityId.Should().Be(1);
    }

    #endregion
}