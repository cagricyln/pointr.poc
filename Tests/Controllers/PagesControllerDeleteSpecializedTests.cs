using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using pointr.poc.Controllers;
using pointr.poc.Models.DTOs;
using pointr.poc.Services.Interfaces;
using pointr.poc.Common.Exceptions;
using Xunit;

namespace pointr.poc.Tests.Controllers;

public class PagesControllerDeleteMethodTests
{
    private readonly Mock<IPageService> _mockPageService;
    private readonly Mock<ILogger<PagesController>> _mockLogger;
    private readonly PagesController _controller;
    private readonly Guid _siteId = Guid.Parse("123e4567-e89b-12d3-a456-426614174000");
    private readonly string _slug = "test-page";

    public PagesControllerDeleteMethodTests()
    {
        _mockPageService = new Mock<IPageService>();
        _mockLogger = new Mock<ILogger<PagesController>>();
        _controller = new PagesController(_mockPageService.Object, _mockLogger.Object);
    }

    [Theory]
    [InlineData("simple-slug")]
    [InlineData("complex-slug-with-many-parts")]
    [InlineData("a")]
    [InlineData("123")]
    [InlineData("slug-123-test")]
    [InlineData("very-long-slug-name-with-many-characters-that-should-still-work-fine")]
    public async Task DeleteAndMaybePublish_WithVariousValidSlugs_ReturnsNoContent(string slug)
    {
        _mockPageService.Setup(x => x.ArchiveAndMaybePublishAsync(_siteId, slug, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var result = await _controller.DeleteAndMaybePublish(_siteId, slug, null);

        result.Should().BeOfType<NoContentResult>();
        _mockPageService.Verify(x => x.ArchiveAndMaybePublishAsync(_siteId, slug, null, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData("UPPERCASE-SLUG")]
    [InlineData("Mixed-Case-Slug")]
    [InlineData("slug_with_underscores")]
    [InlineData("slug.with.dots")]
    [InlineData("slug with spaces")]
    [InlineData("slug/with/slashes")]
    [InlineData("slug@with@special")]
    [InlineData("????-???-?????????-???????")]
    public async Task DeleteAndMaybePublish_WithVariousSlugFormats_PassesToService(string slug)
    {
        _mockPageService.Setup(x => x.ArchiveAndMaybePublishAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var result = await _controller.DeleteAndMaybePublish(_siteId, slug, null);

        result.Should().BeOfType<NoContentResult>();
        _mockPageService.Verify(x => x.ArchiveAndMaybePublishAsync(_siteId, It.Is<string>(s => s == slug), null, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task DeleteAndMaybePublish_MultipleCallsWithSameParameters_IsIdempotent()
    {
        _mockPageService.Setup(x => x.ArchiveAndMaybePublishAsync(_siteId, _slug, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var result1 = await _controller.DeleteAndMaybePublish(_siteId, _slug, null);
        var result2 = await _controller.DeleteAndMaybePublish(_siteId, _slug, null);
        var result3 = await _controller.DeleteAndMaybePublish(_siteId, _slug, null);

        result1.Should().BeOfType<NoContentResult>();
        result2.Should().BeOfType<NoContentResult>();
        result3.Should().BeOfType<NoContentResult>();
        
        _mockPageService.Verify(x => x.ArchiveAndMaybePublishAsync(_siteId, _slug, null, It.IsAny<CancellationToken>()), Times.Exactly(3));
    }

    [Fact]
    public async Task DeleteAndMaybePublish_WhenServiceThrowsMultipleExceptionsSequentially_PropagatesEach()
    {
        _mockPageService.SetupSequence(x => x.ArchiveAndMaybePublishAsync(_siteId, _slug, null, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new NotFoundException("Page", _slug))
            .ThrowsAsync(new ConcurrencyException("Page", _slug))
            .ThrowsAsync(new InvalidOperationException("General error"));

        var exception1 = await Assert.ThrowsAsync<NotFoundException>(() =>
            _controller.DeleteAndMaybePublish(_siteId, _slug, null));
        exception1.EntityType.Should().Be("Page");

        var exception2 = await Assert.ThrowsAsync<ConcurrencyException>(() =>
            _controller.DeleteAndMaybePublish(_siteId, _slug, null));
        exception2.EntityType.Should().Be("Page");

        var exception3 = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _controller.DeleteAndMaybePublish(_siteId, _slug, null));
        exception3.Message.Should().Be("General error");
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(2, 2)]
    [InlineData(1, null)]
    [InlineData(null, 1)]
    [InlineData(null, null)]
    public async Task DeleteAndMaybePublish_WithDifferentPublishDraftCombinations_CallsServiceCorrectly(int? firstDraft, int? secondDraft)
    {
        _mockPageService.Setup(x => x.ArchiveAndMaybePublishAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        await _controller.DeleteAndMaybePublish(_siteId, _slug, firstDraft);
        await _controller.DeleteAndMaybePublish(_siteId, _slug, secondDraft);

        _mockPageService.Verify(x => x.ArchiveAndMaybePublishAsync(_siteId, _slug, It.IsAny<int?>(), It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    [Fact]
    public async Task DeleteAndMaybePublish_WithCancelledToken_ThrowsOperationCancelledException()
    {
        var cancelledToken = new CancellationToken(true);
        _mockPageService.Setup(x => x.ArchiveAndMaybePublishAsync(_siteId, _slug, null, cancelledToken))
            .ThrowsAsync(new OperationCanceledException(cancelledToken));

        var exception = await Assert.ThrowsAsync<OperationCanceledException>(() =>
            _controller.DeleteAndMaybePublish(_siteId, _slug, null, cancelledToken));
        
        exception.CancellationToken.Should().Be(cancelledToken);
    }

    [Fact]
    public async Task DeleteAndMaybePublish_WithTimeoutScenario_HandlesTimeout()
    {
        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(1));
        _mockPageService.Setup(x => x.ArchiveAndMaybePublishAsync(_siteId, _slug, null, It.IsAny<CancellationToken>()))
            .Returns(async (Guid siteId, string slug, int? publishDraft, CancellationToken ct) =>
            {
                await Task.Delay(100, ct);
                return true;
            });

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            _controller.DeleteAndMaybePublish(_siteId, _slug, null, cts.Token));
    }

    [Theory]
    [InlineData("Page not found for deletion")]
    [InlineData("Draft 123 does not belong to page test-page")]
    [InlineData("Concurrency violation occurred")]
    [InlineData("Database connection failed")]
    [InlineData(null)]
    public async Task DeleteAndMaybePublish_WithVariousExceptionMessages_PropagatesCorrectly(string? errorMessage)
    {
        var exception = new InvalidOperationException(errorMessage);
        _mockPageService.Setup(x => x.ArchiveAndMaybePublishAsync(_siteId, _slug, null, It.IsAny<CancellationToken>()))
            .ThrowsAsync(exception);

        var thrownException = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _controller.DeleteAndMaybePublish(_siteId, _slug, null));
        
        if (errorMessage == null)
        {
            thrownException.Message.Should().NotBeNull();
        }
        else
        {
            thrownException.Message.Should().Be(errorMessage);
        }
        thrownException.Should().BeSameAs(exception);
    }

    [Fact]
    public async Task DeleteAndMaybePublish_WithEmptyExceptionMessage_PropagatesCorrectly()
    {
        var exception = new InvalidOperationException("");
        _mockPageService.Setup(x => x.ArchiveAndMaybePublishAsync(_siteId, _slug, null, It.IsAny<CancellationToken>()))
            .ThrowsAsync(exception);

        var thrownException = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _controller.DeleteAndMaybePublish(_siteId, _slug, null));
        
        thrownException.Message.Should().Be("");
        thrownException.Should().BeSameAs(exception);
    }

    [Fact]
    public async Task DeleteAndMaybePublish_LoggingIncludesAllParameters()
    {
        var siteId = Guid.NewGuid();
        var slug = "specific-test-slug";
        int? publishDraft = 42;
        
        _mockPageService.Setup(x => x.ArchiveAndMaybePublishAsync(siteId, slug, publishDraft, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        await _controller.DeleteAndMaybePublish(siteId, slug, publishDraft);

        _mockLogger.Verify(
            x => x.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => 
                    v.ToString()!.Contains(siteId.ToString()) &&
                    v.ToString()!.Contains(slug) &&
                    v.ToString()!.Contains("42")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task DeleteAndMaybePublish_ParallelCalls_HandlesCorrectly()
    {
        var tasks = new List<Task<IActionResult>>();
        _mockPageService.Setup(x => x.ArchiveAndMaybePublishAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        for (int i = 0; i < 10; i++)
        {
            tasks.Add(_controller.DeleteAndMaybePublish(_siteId, $"{_slug}-{i}", i));
        }

        var results = await Task.WhenAll(tasks);

        results.Should().AllBeOfType<NoContentResult>();
        _mockPageService.Verify(x => x.ArchiveAndMaybePublishAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()), Times.Exactly(10));
    }
}